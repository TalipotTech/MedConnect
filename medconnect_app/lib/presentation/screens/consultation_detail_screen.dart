import 'package:flutter/material.dart';
import 'dart:convert';
import 'dart:io';
import 'dart:typed_data';
import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:go_router/go_router.dart';
import 'package:dio/dio.dart';
import 'package:image_picker/image_picker.dart';
import '../../core/network/api_client.dart';
import '../../core/constants/api_constants.dart';
import '../widgets/app_layout.dart';
import '../widgets/breadcrumbs.dart';
import '../../data/repositories/diagnosis_repository.dart';
import '../../data/models/diagnosis_models.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../data/models/patient_lookup_models.dart';
import '../../data/models/patient_model.dart';
import '../../data/repositories/patient_repository.dart';
import 'doctor/patient_lookup_screen.dart' show CreatePatientArgs, isPlaceholderName;
import '../widgets/extraction_compare.dart';
import '../../core/network/api_error.dart';

class ConsultationDetailScreen extends StatefulWidget {
  final int consultationId;
  final Map<String, dynamic>? consultation;

  const ConsultationDetailScreen({
    super.key,
    required this.consultationId,
    this.consultation,
  });

  @override
  State<ConsultationDetailScreen> createState() => _ConsultationDetailScreenState();
}

class _ConsultationDetailScreenState extends State<ConsultationDetailScreen> {
  final ApiClient _apiClient = ApiClient();
  Map<String, dynamic>? _consultation;
  Map<String, dynamic>? _extractedData;
  String? _userRole;
  bool _isLoading = false;
  bool _isLoadingConsultation = false;
  bool _isRefining = false;
  bool _extractedDataExpanded = true;
  bool _tokenUsageExpanded = false;
  bool _logsExpanded = false;
  bool _refinementExpanded = false;
  bool _historyExpanded = false;
  Map<String, dynamic>? _tokenUsage;
  List<String> _processingLogs = [];
  bool _autoRefineEnabled = false;
  bool _wasAutoRefined = false;
  double _confidenceThreshold = 0.7; // 70% threshold
  List<Map<String, dynamic>> _refinementHistory = [];
  Map<String, dynamic>? _selectedRefinement;

  // The first reading, kept so a rescan can be compared with it and the main view restored.
  Map<String, dynamic>? _originalExtractedData;
  String? _mainViewLabel; // what the main view shows when it isn't the first reading

  // AI summary and suggestions at the top (made once, then stored)
  Map<String, dynamic>? _aiSummary;
  bool _summaryLoading = false;
  bool _summaryRequested = false;
  bool _summaryStale = false;
  String? _summaryError;

  // Zoom and region selection
  final TransformationController _transformationController = TransformationController();
  final GlobalKey _imageKey = GlobalKey();
  bool _isSelectingRegion = false;
  Offset? _selectionStart;
  Offset? _selectionEnd;
  bool _isExtractingRegion = false;
  Size? _originalImageSize;  // Actual image size from file

  // Pages of the consultation (several photos can be read as one consultation)
  int _pageIndex = 0;
  Size? _pageImageSize; // upright pixel size of the page shown, as decoded for display
  String? _watchedPageUrl;

  // The patient's registered details (filled in here when the scan doesn't have them)
  PatientModel? _patient;
  List<Map<String, dynamic>> _regionExtractionHistory = [];
  bool _regionHistoryExpanded = false;
  Map<String, dynamic>? _selectedRegionExtraction;
  bool _regionConfirmed = false;

  @override
  void initState() {
    super.initState();
    _loadUserRole();
    _consultation = widget.consultation;
    if (_consultation == null) {
      _loadConsultation();
    } else {
      _loadExtractedData();
    }
  }

  Future<void> _loadUserRole() async {
    try {
      // Get user role from API or local storage
      // Updated to use /auth/profile endpoint
      final response = await _apiClient.get('/auth/profile');
      if (response.statusCode == 200) {
        setState(() {
          _userRole = response.data['role']?.toString().toLowerCase();
        });
      }
    } catch (e) {
      print('Failed to load user role: $e');
      // Default to non-admin if fails
      setState(() => _userRole = 'doctor');
    }
  }

  bool get _isAdmin => _userRole == 'admin' || _userRole == 'administrator';
  bool get _canViewRawJson => _isAdmin; // Can extend this for other roles

  Future<void> _loadConsultation() async {
    setState(() => _isLoadingConsultation = true);
    try {
      final response = await _apiClient.get('/consultations/${widget.consultationId}/details');
      if (response.statusCode == 200) {
        setState(() {
          _consultation = response.data;
          _isLoadingConsultation = false;
        });
        _loadExtractedData();
        _loadPatient();
      }
    } catch (e) {
      setState(() => _isLoadingConsultation = false);
    }
  }

  List<String> get _pages {
    final list = (_consultation?['pageImageUrls'] as List?)?.whereType<String>().toList() ?? const <String>[];
    return list.isNotEmpty ? list : [_consultation!['originalImageUrl'] as String];
  }

  String get _currentPageUrl {
    final pages = _pages;
    return pages[_pageIndex.clamp(0, pages.length - 1)];
  }

  void _showPage(int index) {
    if (index == _pageIndex) return;
    setState(() {
      _pageIndex = index;
      _pageImageSize = null;
      _selectionStart = null;
      _selectionEnd = null;
      _regionConfirmed = false;
      _transformationController.value = Matrix4.identity();
    });
  }

  void _watchPageSize(String url) {
    if (_watchedPageUrl == url) return;
    _watchedPageUrl = url;
    NetworkImage(url).resolve(const ImageConfiguration()).addListener(
      ImageStreamListener((info, _) {
        if (_watchedPageUrl == url) {
          _pageImageSize = Size(info.image.width.toDouble(), info.image.height.toDouble());
        }
      }),
    );
  }

  /// The drawn box (in the image widget's own coordinates) in upright image pixels, allowing for
  /// the BoxFit.contain letterbox. Null when the sizes aren't known yet.
  Rect? _selectionInImagePixels() {
    final image = _pageImageSize;
    final box = (_imageKey.currentContext?.findRenderObject() as RenderBox?)?.size;
    if (image == null || box == null || box.isEmpty || _selectionStart == null || _selectionEnd == null) {
      return null;
    }
    final fitted = applyBoxFit(BoxFit.contain, image, box);
    final shown = Alignment.center.inscribe(fitted.destination, Offset.zero & box);
    final drawn = Rect.fromPoints(_selectionStart!, _selectionEnd!).intersect(shown);
    if (drawn.isEmpty) return null;
    final scale = image.width / shown.width;
    return Rect.fromLTWH(
      (drawn.left - shown.left) * scale,
      (drawn.top - shown.top) * scale,
      drawn.width * scale,
      drawn.height * scale,
    );
  }

  Future<void> _loadPatient() async {
    final id = (_consultation?['patientId'] as num?)?.toInt();
    if (id == null) return;
    try {
      final patient = await PatientRepository().getPatientById(id);
      if (mounted) setState(() => _patient = patient);
    } catch (_) {
      // The card then offers to add the details; nothing else depends on it.
    }
  }

  bool get _patientDetailsMissing {
    final p = _patient;
    if (p == null) return false;
    return isPlaceholderName(p.fullName) || (p.age == null && p.dateOfBirth == null) || (p.gender?.isEmpty ?? true);
  }

  Future<void> _editPatientDetails() async {
    final p = _patient;
    if (p == null) return;
    final info = _extractedData?['patient_info'];
    PatientSuggestion? suggestion;
    if (info is Map) {
      final name = info['name']?.toString();
      final gender = info['gender']?.toString();
      suggestion = PatientSuggestion(
        fullName: isPlaceholderName(name) ? null : name,
        gender: (gender == null || gender.isEmpty) ? null : gender,
        age: int.tryParse(info['age']?.toString() ?? ''),
        source: 'consultation scan',
      );
    }
    final updated = await context.push<PatientModel>(
      '/patient/create',
      extra: CreatePatientArgs(phone: p.phone, suggestion: suggestion, existing: p),
    );
    if (updated != null && mounted) setState(() => _patient = updated);
  }

  Widget _buildPatientDetailsCard() {
    final p = _patient;
    if (p == null) return const SizedBox.shrink();
    final missing = _patientDetailsMissing;
    final ageText = p.age != null ? '${p.age} years' : (p.dateOfBirth ?? '—');
    return Card(
      color: missing ? Colors.orange[50] : null,
      margin: const EdgeInsets.only(bottom: 12),
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Icon(Icons.badge, color: missing ? Colors.orange[800] : Colors.blue),
                const SizedBox(width: 8),
                const Expanded(
                  child: Text('Patient details', style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
                ),
                TextButton.icon(
                  onPressed: _editPatientDetails,
                  icon: Icon(missing ? Icons.edit_note : Icons.edit, size: 18),
                  label: Text(missing ? 'Add details' : 'Edit'),
                ),
              ],
            ),
            if (missing)
              Padding(
                padding: const EdgeInsets.only(bottom: 6),
                child: Text(
                  "Some of the patient's details aren't recorded and weren't on the page. Add them so the record is complete.",
                  style: TextStyle(fontSize: 13, color: Colors.orange[900]),
                ),
              ),
            Text('Name: ${isPlaceholderName(p.fullName) ? '—' : p.fullName}'),
            Text('Age: $ageText'),
            Text('Gender: ${(p.gender?.isEmpty ?? true) ? '—' : p.gender}'),
            Text('Phone: ${p.phone}'),
          ],
        ),
      ),
    );
  }

  Map<String, dynamic>? _mapOf(String key) {
    final v = _extractedData?[key];
    return v is Map ? Map<String, dynamic>.from(v) : null;
  }

  static String _clean(dynamic v) {
    final t = v?.toString().trim() ?? '';
    return t == 'null' ? '' : t;
  }

  static String _normalName(String name) => name.toLowerCase().replaceAll(RegExp(r'[^a-z]'), '');

  /// What the document itself says: the facility that issued it, the patient's ID and name there,
  /// and the doctors. Patients bring papers from many places, so this is kept with each record.
  Widget _buildSourceDocumentCard() {
    final doc = _mapOf('source_document') ?? const <String, dynamic>{};
    final info = _mapOf('patient_info') ?? const <String, dynamic>{};
    final nameOnDoc = _clean(info['name']);
    final ageSex = [
      // A bare number is years; an infant's age keeps its unit ("9 days").
      if (_clean(info['age']).isNotEmpty)
        int.tryParse(_clean(info['age'])) != null ? '${_clean(info['age'])} years' : _clean(info['age']),
      if (_clean(info['gender']).isNotEmpty) _clean(info['gender']),
    ].join(' · ');
    final rows = <MapEntry<String, String>>[
      MapEntry('Document', _clean(doc['document_title'])),
      MapEntry('Facility', _clean(doc['facility_name'])),
      MapEntry('Address', _clean(doc['facility_address'])),
      MapEntry('Patient ID there', _clean(doc['facility_patient_id'])),
      MapEntry('Name on document', nameOnDoc),
      MapEntry('Age / sex', ageSex),
      MapEntry('Date', _clean(doc['document_date']).isNotEmpty ? _clean(doc['document_date']) : _clean(info['date_of_visit'])),
      MapEntry('Referred by', _clean(doc['referring_doctor'])),
      MapEntry('Reported by', _clean(doc['reporting_doctor'])),
    ].where((e) => e.value.isNotEmpty).toList();
    if (rows.isEmpty) return const SizedBox.shrink();

    final registered = _patient?.fullName ?? '';
    final nameDiffers = nameOnDoc.isNotEmpty &&
        registered.isNotEmpty &&
        !isPlaceholderName(registered) &&
        _normalName(nameOnDoc) != _normalName(registered);

    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Row(
              children: [
                Icon(Icons.local_hospital, color: Colors.teal),
                SizedBox(width: 8),
                Expanded(
                  child: Text('From this document', style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
                ),
              ],
            ),
            const SizedBox(height: 8),
            if (nameDiffers)
              Container(
                width: double.infinity,
                margin: const EdgeInsets.only(bottom: 8),
                padding: const EdgeInsets.all(8),
                decoration: BoxDecoration(
                  color: Colors.orange[50],
                  borderRadius: BorderRadius.circular(6),
                  border: Border.all(color: Colors.orange.shade200),
                ),
                child: Text(
                  'The name on this document ($nameOnDoc) is different from the registered patient ($registered). '
                  'Check it belongs to this patient.',
                  style: TextStyle(fontSize: 13, color: Colors.orange[900]),
                ),
              ),
            for (final row in rows)
              Padding(
                padding: const EdgeInsets.only(bottom: 4),
                child: Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    SizedBox(
                      width: 128,
                      child: Text(row.key, style: TextStyle(fontSize: 13, color: Colors.grey[700])),
                    ),
                    Expanded(child: Text(row.value, style: const TextStyle(fontSize: 13))),
                  ],
                ),
              ),
          ],
        ),
      ),
    );
  }

  /// Shows the stored AI summary; the first time a record is opened, makes one automatically.
  Future<void> _loadAiSummary({bool regenerate = false}) async {
    if (!regenerate && _summaryRequested) return;
    _summaryRequested = true;
    setState(() {
      _summaryLoading = true;
      _summaryError = null;
    });
    try {
      Map<String, dynamic>? summary;
      if (!regenerate) {
        final existing = await _apiClient.get('/consultations/${widget.consultationId}/ai-summary');
        if (existing.data is Map) summary = Map<String, dynamic>.from(existing.data as Map);
      }
      if (summary == null) {
        final made = await _apiClient.post(
          '/consultations/${widget.consultationId}/ai-summary',
          options: Options(receiveTimeout: const Duration(minutes: 3)),
        );
        if (made.data is Map) summary = Map<String, dynamic>.from(made.data as Map);
      }
      if (mounted) {
        setState(() {
          _aiSummary = summary;
          _summaryStale = false;
          _summaryLoading = false;
        });
      }
    } catch (e) {
      final forbidden = e is DioException && e.response?.statusCode == 403;
      if (mounted) {
        setState(() {
          _summaryLoading = false;
          // Roles without access simply don't see the card.
          _summaryError = forbidden ? null : friendlyApiError(e, fallback: 'The AI summary could not be made. Try again.');
          if (forbidden) _summaryRequested = true;
        });
      }
    }
  }

  Widget _buildAiSummaryCard() {
    if (!_summaryRequested || (_aiSummary == null && !_summaryLoading && _summaryError == null)) {
      return const SizedBox.shrink();
    }
    final doc = _aiSummary;
    final s = doc?['summary'] is Map ? Map<String, dynamic>.from(doc!['summary'] as Map) : const <String, dynamic>{};
    List<Map<String, dynamic>> maps(String key) => (s[key] as List? ?? const [])
        .whereType<Map>()
        .map((m) => Map<String, dynamic>.from(m))
        .toList();
    List<String> strings(String key) =>
        (s[key] as List? ?? const []).map(_clean).where((t) => t.isNotEmpty).toList();

    final diagnoses = maps('likely_diagnoses').where((d) => _clean(d['name']).isNotEmpty).toList();
    final treatment = strings('treatment_suggestions');
    final tests = maps('tests_to_consider').where((t) => _clean(t['name']).isNotEmpty).toList();
    final redFlags = strings('red_flags');
    final followUp = _clean(s['follow_up']);
    final otherRecords = (doc?['other_records'] as List? ?? const [])
        .whereType<Map>()
        .map((r) => [_clean(r['title']), _clean(r['facility']), _clean(r['date'])].where((t) => t.isNotEmpty).join(' · '))
        .where((t) => t.isNotEmpty)
        .toList();

    Widget heading(String text, IconData icon, Color color) => Padding(
          padding: const EdgeInsets.only(top: 12, bottom: 4),
          child: Row(
            children: [
              Icon(icon, size: 16, color: color),
              const SizedBox(width: 6),
              Text(text, style: TextStyle(fontSize: 13, fontWeight: FontWeight.bold, color: color)),
            ],
          ),
        );
    Widget bullet(String text, {String? detail}) => Padding(
          padding: const EdgeInsets.only(left: 4, bottom: 4),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text('• $text', style: const TextStyle(fontSize: 13)),
              if (detail != null && detail.isNotEmpty)
                Padding(
                  padding: const EdgeInsets.only(left: 10),
                  child: Text(detail, style: TextStyle(fontSize: 12, color: Colors.grey[700])),
                ),
            ],
          ),
        );

    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      color: Colors.indigo.shade50,
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                const Icon(Icons.auto_awesome, color: Colors.indigo),
                const SizedBox(width: 8),
                const Expanded(
                  child: Text('AI summary & suggestions',
                      style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold, color: Colors.indigo)),
                ),
                if (!_summaryLoading && doc != null)
                  TextButton.icon(
                    onPressed: () => _loadAiSummary(regenerate: true),
                    icon: const Icon(Icons.refresh, size: 18),
                    label: const Text('Update'),
                  ),
              ],
            ),
            if (_summaryLoading)
              const Padding(
                padding: EdgeInsets.symmetric(vertical: 12),
                child: Row(
                  children: [
                    SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2)),
                    SizedBox(width: 12),
                    Expanded(child: Text('Preparing the summary and suggestions…')),
                  ],
                ),
              )
            else if (_summaryError != null && doc == null) ...[
              const SizedBox(height: 6),
              Text(_summaryError!, style: TextStyle(color: Colors.red[800], fontSize: 13)),
              TextButton(onPressed: () => _loadAiSummary(regenerate: true), child: const Text('Try again')),
            ] else if (doc != null) ...[
              if (_summaryStale)
                Container(
                  width: double.infinity,
                  margin: const EdgeInsets.only(top: 6),
                  padding: const EdgeInsets.all(8),
                  decoration: BoxDecoration(
                    color: Colors.amber.shade100,
                    borderRadius: BorderRadius.circular(6),
                  ),
                  child: const Text('Made before the latest rescan. Tap Update to include it.',
                      style: TextStyle(fontSize: 12)),
                ),
              if (_summaryError != null)
                Padding(
                  padding: const EdgeInsets.only(top: 6),
                  child: Text(_summaryError!, style: TextStyle(color: Colors.red[800], fontSize: 12)),
                ),
              const SizedBox(height: 6),
              if (_clean(s['case_summary']).isNotEmpty)
                Text(_clean(s['case_summary']), style: const TextStyle(fontSize: 14, height: 1.35)),
              if (redFlags.isNotEmpty)
                Container(
                  width: double.infinity,
                  margin: const EdgeInsets.only(top: 10),
                  padding: const EdgeInsets.all(8),
                  decoration: BoxDecoration(
                    color: Colors.red.shade50,
                    borderRadius: BorderRadius.circular(6),
                    border: Border.all(color: Colors.red.shade200),
                  ),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text('Red flags',
                          style: TextStyle(fontWeight: FontWeight.bold, color: Colors.red[800], fontSize: 13)),
                      for (final flag in redFlags)
                        Text('• $flag', style: TextStyle(fontSize: 13, color: Colors.red[900])),
                    ],
                  ),
                ),
              if (diagnoses.isNotEmpty) ...[
                heading('Likely diagnosis', Icons.medical_services, Colors.indigo),
                for (final d in diagnoses)
                  bullet(
                    (d['confidence'] is num)
                        ? '${_clean(d['name'])} — ${((d['confidence'] as num) * 100).round()}%'
                        : _clean(d['name']),
                    detail: _clean(d['reasoning']),
                  ),
              ],
              if (treatment.isNotEmpty) ...[
                heading('Suggested further treatment', Icons.healing, Colors.green.shade800),
                for (final t in treatment) bullet(t),
              ],
              if (tests.isNotEmpty) ...[
                heading('Tests to consider', Icons.biotech, Colors.teal.shade800),
                for (final t in tests)
                  bullet(
                    _clean(t['priority']).isEmpty ? _clean(t['name']) : '${_clean(t['name'])} (${_clean(t['priority'])})',
                    detail: _clean(t['reason']),
                  ),
              ],
              if (followUp.isNotEmpty) ...[
                heading('Follow up', Icons.event, Colors.blueGrey.shade700),
                Text(followUp, style: const TextStyle(fontSize: 13)),
              ],
              const SizedBox(height: 10),
              Text(
                [
                  doc['used_advanced_rescan'] == true ? 'Based on the advanced rescan of this record' : 'Based on this record',
                  if (otherRecords.isNotEmpty) 'and ${otherRecords.length} other record${otherRecords.length == 1 ? '' : 's'}: ${otherRecords.join('; ')}',
                ].join(' '),
                style: TextStyle(fontSize: 11, color: Colors.grey[700]),
              ),
              const SizedBox(height: 4),
              Text(
                'AI suggestions for reference only. The treating doctor makes the diagnosis and treatment decisions.',
                style: TextStyle(fontSize: 11, fontStyle: FontStyle.italic, color: Colors.grey[700]),
              ),
            ],
          ],
        ),
      ),
    );
  }

  Widget _buildPageChips() {
    final pages = _pages;
    return Padding(
      padding: const EdgeInsets.fromLTRB(8, 8, 8, 4),
      child: Wrap(
        spacing: 8,
        runSpacing: 4,
        children: [
          for (var i = 0; i < pages.length; i++)
            ChoiceChip(
              label: Text('Page ${i + 1}'),
              selected: i == _pageIndex,
              onSelected: _isExtractingRegion ? null : (_) => _showPage(i),
            ),
        ],
      ),
    );
  }

  Future<void> _loadExtractedData() async {
    setState(() => _isLoading = true);
    try {
      final response = await _apiClient.get('/consultations/${widget.consultationId}/extracted-data');
      if (response.statusCode == 200) {
        print('Raw response data type: ${response.data.runtimeType}');
        print('Raw response data: ${response.data}');
        
        setState(() {
          var data = response.data;
          
          // Handle if response is an array (take first element)
          if (data is List && data.isNotEmpty) {
            data = data[0];
            print('Extracted first element from array: $data');
          }
          
          // The response contains the full OCR extraction document with metadata
          // Store token usage and other metadata separately
          if (data is Map<String, dynamic>) {
            // Extract token usage if available (camelCase from region extraction)
            if (data.containsKey('tokenUsage')) {
              _tokenUsage = Map<String, dynamic>.from(data['tokenUsage'] as Map);
              print('Token usage extracted: $_tokenUsage');
            }
            
            // Extract the nested extracted_data field (snake_case from MongoDB)
            if (data.containsKey('extracted_data')) {
              _extractedData = Map<String, dynamic>.from(data['extracted_data'] as Map);
              print('Using nested extracted_data field (snake_case)');
            } 
            // Fallback to camelCase for region extraction responses
            else if (data.containsKey('extractedData')) {
              _extractedData = Map<String, dynamic>.from(data['extractedData'] as Map);
              print('Using nested extractedData field (camelCase)');
            } 
            else {
              _extractedData = data;
              print('Using root data');
            }
          } else {
            _extractedData = data;
          }
          
          print('Final _extractedData: $_extractedData');
          _originalExtractedData = _extractedData;
          _mainViewLabel = null;
          _isLoading = false;
        });

        _loadAiSummary();

        // Load region extraction history
        await _loadRegionExtractionHistory();
        
        // Check if auto-refinement is enabled and confidence is low
        if (_autoRefineEnabled && !_wasAutoRefined) {
          final confidence = _consultation?['confidenceScore'] ?? 1.0;
          if (confidence < _confidenceThreshold) {
            _processingLogs.add('⚠️ Low confidence detected: ${(confidence * 100).toStringAsFixed(1)}%');
            _processingLogs.add('🔄 Refining automatically with advanced scanning...');
            await _refineWithPro();
            setState(() => _wasAutoRefined = true);
          }
        }
      }
    } catch (e) {
      print('Error loading extracted data: $e');
      setState(() => _isLoading = false);
    }
  }
  
  Future<void> _loadRegionExtractionHistory() async {
    try {
      final response = await _apiClient.get('/ocrrefinement/region-history/${widget.consultationId}');
      if (response.statusCode == 200) {
        setState(() {
          _regionExtractionHistory = List<Map<String, dynamic>>.from(response.data);
        });
      }
    } catch (e) {
      print('Failed to load region extraction history: $e');
    }
  }
  
  String _getProxyImageUrl(String imageUrl) {
    final imageId = imageUrl.split('/').last;
    return '${ApiConstants.apiOrigin}/api/images/consultation/$imageId';
  }

  @override
  Widget build(BuildContext context) {
    if (_isLoadingConsultation || _consultation == null) {
      return AppLayout(
        breadcrumbs: [
          const BreadcrumbItem(
            label: 'Dashboard',
            route: '/dashboard',
            icon: Icons.dashboard,
          ),
          BreadcrumbItem(
            label: 'Consultation #${widget.consultationId}',
            icon: Icons.medical_services,
          ),
        ],
        child: const Center(child: CircularProgressIndicator()),
      );
    }

    final imageUrl = _currentPageUrl;
    _watchPageSize(_getProxyImageUrl(imageUrl));
    
    return AppLayout(
      breadcrumbs: [
        const BreadcrumbItem(
          label: 'Dashboard',
          route: '/dashboard',
          icon: Icons.dashboard,
        ),
        const BreadcrumbItem(
          label: 'Patients',
          route: '/patients',
          icon: Icons.people,
        ),
        BreadcrumbItem(
          label: 'Consultation #${widget.consultationId}',
          icon: Icons.medical_services,
        ),
      ],
      child: ListView(
        // While an area is being selected, the drag draws the box instead of scrolling the page.
        physics: _isSelectingRegion ? const NeverScrollableScrollPhysics() : null,
        padding: const EdgeInsets.all(16),
        children: [
          _buildAiSummaryCard(),
          _buildPatientDetailsCard(),
          _buildSourceDocumentCard(),
          Card(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                if (_pages.length > 1) _buildPageChips(),
                Stack(
                  children: [
                    Container(
                      constraints: const BoxConstraints(maxHeight: 400),
                      color: Colors.black,
                      child: Stack(
                        children: [
                          InteractiveViewer(
                            transformationController: _transformationController,
                            minScale: 0.5,
                            maxScale: 5.0,
                            panEnabled: !_isSelectingRegion,
                            scaleEnabled: !_isSelectingRegion,
                            child: Listener(
                              behavior: HitTestBehavior.opaque,
                              onPointerDown: _isSelectingRegion ? (event) {
                                setState(() {
                                  _selectionStart = event.localPosition;
                                  _selectionEnd = event.localPosition;
                                });
                                print('Selection started at: ${event.localPosition}');
                              } : null,
                              onPointerMove: _isSelectingRegion ? (event) {
                                if (_selectionStart != null) {
                                  setState(() {
                                    _selectionEnd = event.localPosition;
                                  });
                                }
                              } : null,
                              onPointerUp: _isSelectingRegion ? (event) {
                                if (_selectionStart != null && _selectionEnd != null) {
                                  print('Selection ended. Start: $_selectionStart, End: $_selectionEnd');
                                  // Don't extract yet, just show confirm button
                                }
                              } : null,
                              child: Image.network(
                                key: _imageKey,
                                _getProxyImageUrl(imageUrl),
                                fit: BoxFit.contain,
                                loadingBuilder: (context, child, loadingProgress) {
                                  if (loadingProgress == null) return child;
                                  return Center(
                                    child: CircularProgressIndicator(
                                      value: loadingProgress.expectedTotalBytes != null
                                          ? loadingProgress.cumulativeBytesLoaded /
                                              loadingProgress.expectedTotalBytes!
                                          : null,
                                    ),
                                  );
                                },
                                errorBuilder: (context, error, stackTrace) {
                                  print('Image load error: $error');
                                  return Container(
                                    height: 200,
                                    color: Colors.grey[300],
                                    child: Column(
                                      mainAxisAlignment: MainAxisAlignment.center,
                                      children: [
                                        const Icon(Icons.broken_image, size: 64, color: Colors.grey),
                                        const SizedBox(height: 8),
                                        Text('Failed to load image', style: TextStyle(color: Colors.grey[600])),
                                        const SizedBox(height: 4),
                                        Text(imageUrl, style: const TextStyle(fontSize: 10)),
                                      ],
                                    ),
                                  );
                                },
                              ),
                            ),
                          ),
                          if (_isSelectingRegion && _selectionStart != null && _selectionEnd != null)
                            Positioned.fill(
                              child: CustomPaint(
                                painter: SelectionPainter(_selectionStart!, _selectionEnd!),
                              ),
                            ),
                        ],
                      ),
                    ),
                    // Zoom and selection controls
                    Positioned(
                      top: 8,
                      right: 8,
                      child: Column(
                        children: [
                          // Zoom controls
                          Container(
                            decoration: BoxDecoration(
                              color: Colors.black87,
                              borderRadius: BorderRadius.circular(8),
                            ),
                            child: Column(
                              children: [
                                IconButton(
                                  icon: const Icon(Icons.add, color: Colors.white),
                                  tooltip: 'Zoom In',
                                  onPressed: () {
                                    final matrix = Matrix4.copy(_transformationController.value);
                                    matrix.scale(1.2);
                                    _transformationController.value = matrix;
                                  },
                                ),
                                IconButton(
                                  icon: const Icon(Icons.remove, color: Colors.white),
                                  tooltip: 'Zoom Out',
                                  onPressed: () {
                                    final matrix = Matrix4.copy(_transformationController.value);
                                    matrix.scale(0.8);
                                    _transformationController.value = matrix;
                                  },
                                ),
                                IconButton(
                                  icon: const Icon(Icons.refresh, color: Colors.white),
                                  tooltip: 'Reset Zoom',
                                  onPressed: () {
                                    _transformationController.value = Matrix4.identity();
                                  },
                                ),
                              ],
                            ),
                          ),
                          const SizedBox(height: 8),
                          // Region selection toggle
                          Container(
                            decoration: BoxDecoration(
                              color: _isSelectingRegion ? Colors.orange : Colors.black87,
                              borderRadius: BorderRadius.circular(8),
                            ),
                            child: IconButton(
                              icon: Icon(
                                _isSelectingRegion ? Icons.cancel : Icons.crop,
                                color: Colors.white,
                              ),
                              tooltip: _isSelectingRegion ? 'Cancel Selection' : 'Select Region',
                              onPressed: () {
                                setState(() {
                                  _isSelectingRegion = !_isSelectingRegion;
                                  if (!_isSelectingRegion) {
                                    _selectionStart = null;
                                    _selectionEnd = null;
                                    _regionConfirmed = false;
                                  }
                                });
                              },
                            ),
                          ),
                        ],
                      ),
                    ),
                    if (_isSelectingRegion)
                      Positioned(
                        top: 8,
                        left: 8,
                        child: Container(
                          padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                          decoration: BoxDecoration(
                            color: Colors.orange,
                            borderRadius: BorderRadius.circular(8),
                          ),
                          child: const Text(
                            '🔍 Draw a rectangle to select region',
                            style: TextStyle(color: Colors.white, fontSize: 12, fontWeight: FontWeight.bold),
                          ),
                        ),
                      ),
                    // Confirm and Extract buttons
                    if (_isSelectingRegion && _selectionStart != null && _selectionEnd != null && !_isExtractingRegion)
                      Positioned(
                        bottom: 16,
                        left: 8,
                        right: 8,
                        child: Center(
                          // Wrap, so the two buttons stack instead of running off a narrow screen.
                          child: Wrap(
                            alignment: WrapAlignment.center,
                            spacing: 8,
                            runSpacing: 8,
                            children: [
                              if (!_regionConfirmed) ...[
                                ElevatedButton.icon(
                                  onPressed: () {
                                    setState(() {
                                      _regionConfirmed = true;
                                    });
                                  },
                                  icon: const Icon(Icons.check_circle),
                                  label: const Text('Confirm Selection'),
                                  style: ElevatedButton.styleFrom(
                                    backgroundColor: Colors.green,
                                    foregroundColor: Colors.white,
                                    padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
                                  ),
                                ),
                                ElevatedButton.icon(
                                  onPressed: () {
                                    setState(() {
                                      _selectionStart = null;
                                      _selectionEnd = null;
                                      _regionConfirmed = false;
                                    });
                                  },
                                  icon: const Icon(Icons.cancel),
                                  label: const Text('Cancel'),
                                  style: ElevatedButton.styleFrom(
                                    backgroundColor: Colors.red,
                                    foregroundColor: Colors.white,
                                    padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
                                  ),
                                ),
                              ] else ...[
                                ElevatedButton.icon(
                                  onPressed: () async {
                                    await _extractSelectedRegion();
                                  },
                                  icon: const Icon(Icons.auto_awesome),
                                  label: const Text('Scan selected area'),
                                  style: ElevatedButton.styleFrom(
                                    backgroundColor: Colors.purple,
                                    foregroundColor: Colors.white,
                                    padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
                                  ),
                                ),
                                ElevatedButton.icon(
                                  onPressed: () {
                                    setState(() {
                                      _selectionStart = null;
                                      _selectionEnd = null;
                                      _regionConfirmed = false;
                                    });
                                  },
                                  icon: const Icon(Icons.refresh),
                                  label: const Text('Redraw'),
                                  style: ElevatedButton.styleFrom(
                                    backgroundColor: Colors.orange,
                                    foregroundColor: Colors.white,
                                    padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
                                  ),
                                ),
                              ],
                            ],
                          ),
                        ),
                      ),
                    if (_isExtractingRegion)
                      Positioned.fill(
                        child: Container(
                          color: Colors.black54,
                          child: const Center(
                            child: Column(
                              mainAxisSize: MainAxisSize.min,
                              children: [
                                CircularProgressIndicator(color: Colors.white),
                                SizedBox(height: 16),
                                Text(
                                  'Extracting selected region...',
                                  style: TextStyle(color: Colors.white, fontSize: 16),
                                ),
                              ],
                            ),
                          ),
                        ),
                      ),
                  ],
                ),
                Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text('Uploaded by: ${_consultation!['doctorName'] ?? 'Unknown'}'),
                      Text('Patient: ${_consultation!['patientName'] ?? 'Unknown'}'),
                      Text('Confidence: ${((_consultation!['confidenceScore'] ?? 0) * 100).toStringAsFixed(1)}%'),
                      const SizedBox(height: 8),
                      if (_consultation!['summaryTags'] != null)
                        Wrap(
                          spacing: 6,
                          children: (_consultation!['summaryTags'] as List)
                              .map((tag) => Chip(label: Text(tag), backgroundColor: Colors.blue[50]))
                              .toList(),
                        ),
                      const SizedBox(height: 12),
                      // AI Diagnosis Section
                      Container(
                        padding: const EdgeInsets.all(12),
                        decoration: BoxDecoration(
                          color: Colors.deepPurple.withOpacity(0.1),
                          borderRadius: BorderRadius.circular(8),
                          border: Border.all(color: Colors.deepPurple.withOpacity(0.3)),
                        ),
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Row(
                              children: [
                                Icon(Icons.psychology, color: Colors.deepPurple, size: 20),
                                const SizedBox(width: 8),
                                const Text(
                                  'AI Diagnosis',
                                  style: TextStyle(
                                    fontSize: 14,
                                    fontWeight: FontWeight.bold,
                                    color: Colors.deepPurple,
                                  ),
                                ),
                              ],
                            ),
                            const SizedBox(height: 12),
                            if (_extractedData != null) ...[
                              // If OCR data exists, show both options
                              Row(
                                children: [
                                  Expanded(
                                    child: ElevatedButton.icon(
                                      onPressed: () => _analyzeExistingData(),
                                      icon: const Icon(Icons.auto_awesome, size: 18),
                                      label: const Text(
                                        'Analyze Existing',
                                        style: TextStyle(fontSize: 12),
                                      ),
                                      style: ElevatedButton.styleFrom(
                                        backgroundColor: Colors.green,
                                        foregroundColor: Colors.white,
                                        padding: const EdgeInsets.symmetric(vertical: 10),
                                      ),
                                    ),
                                  ),
                                  const SizedBox(width: 8),
                                  Expanded(
                                    child: OutlinedButton.icon(
                                      onPressed: () => _captureMoreImages(),
                                      icon: const Icon(Icons.add_a_photo, size: 18),
                                      label: const Text(
                                        'Capture More',
                                        style: TextStyle(fontSize: 12),
                                      ),
                                      style: OutlinedButton.styleFrom(
                                        foregroundColor: Colors.deepPurple,
                                        side: const BorderSide(color: Colors.deepPurple),
                                        padding: const EdgeInsets.symmetric(vertical: 10),
                                      ),
                                    ),
                                  ),
                                ],
                              ),
                            ] else ...[
                              // If no OCR data, only show capture option
                              SizedBox(
                                width: double.infinity,
                                child: ElevatedButton.icon(
                                  onPressed: () => _captureMoreImages(),
                                  icon: const Icon(Icons.camera_alt),
                                  label: const Text('Capture Images for AI Diagnosis'),
                                  style: ElevatedButton.styleFrom(
                                    backgroundColor: Colors.deepPurple,
                                    foregroundColor: Colors.white,
                                    padding: const EdgeInsets.symmetric(vertical: 12),
                                  ),
                                ),
                              ),
                            ],
                          ],
                        ),
                      ),
                    ],
                  ),
                ),
              ],
            ),
          ),
          const SizedBox(height: 16),
          if (_isLoading)
            const Center(child: CircularProgressIndicator())
          else if (_extractedData != null) ...[
            _buildExtractedDataPanel(),
            const SizedBox(height: 12),
            _buildTokenUsagePanel(),
            const SizedBox(height: 12),
            _buildProcessingLogsPanel(),
            const SizedBox(height: 12),
            _buildRefinementPanel(),
            const SizedBox(height: 12),
            _buildRefinementHistoryPanel(),
            const SizedBox(height: 12),
            _buildRegionExtractionHistoryPanel(),
          ],
        ],
      ),
    );
  }

  Widget _buildExtractedDataPanel() {
    return Card(
      child: ExpansionTile(
        title: const Text('Extracted Medical Data', style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
        initiallyExpanded: _extractedDataExpanded,
        onExpansionChanged: (expanded) => setState(() => _extractedDataExpanded = expanded),
        children: [
          Container(
            color: Colors.grey[50],
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                if (_mainViewLabel != null)
                  Container(
                    margin: const EdgeInsets.only(bottom: 12),
                    padding: const EdgeInsets.fromLTRB(10, 6, 4, 6),
                    decoration: BoxDecoration(
                      color: Colors.purple.shade50,
                      borderRadius: BorderRadius.circular(8),
                      border: Border.all(color: Colors.purple.shade200),
                    ),
                    child: Row(
                      children: [
                        const Icon(Icons.swap_horiz, size: 18, color: Colors.purple),
                        const SizedBox(width: 8),
                        Expanded(
                          child: Text('Showing: $_mainViewLabel',
                              style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600)),
                        ),
                        TextButton(
                          onPressed: () => setState(() {
                            _extractedData = _originalExtractedData;
                            _mainViewLabel = null;
                          }),
                          child: const Text('Back to original'),
                        ),
                      ],
                    ),
                  ),
                // User-friendly formatted view
                _buildFormattedDataView(),
                
                // Raw JSON view
                const SizedBox(height: 16),
                const Divider(),
                ExpansionTile(
                  title: const Row(
                    children: [
                      Icon(Icons.code, size: 16),
                      SizedBox(width: 8),
                      Text('Raw JSON Data', style: TextStyle(fontSize: 14)),
                    ],
                  ),
                    children: [
                      Container(
                        constraints: const BoxConstraints(maxHeight: 300),
                        decoration: BoxDecoration(
                          color: Colors.white,
                          border: Border.all(color: Colors.grey[300]!),
                          borderRadius: BorderRadius.circular(8),
                        ),
                        child: SingleChildScrollView(
                          padding: const EdgeInsets.all(12),
                          child: SelectableText(
                            _formatJson(_extractedData),
                            style: const TextStyle(
                              fontFamily: 'Courier',
                              fontSize: 11,
                              height: 1.4,
                            ),
                          ),
                        ),
                      ),
                      const SizedBox(height: 8),
                      Row(
                        mainAxisAlignment: MainAxisAlignment.end,
                        children: [
                          TextButton.icon(
                            icon: const Icon(Icons.copy, size: 16),
                            label: const Text('Copy JSON'),
                            onPressed: () {
                              ScaffoldMessenger.of(context).showSnackBar(
                                const SnackBar(content: Text('JSON copied to clipboard')),
                              );
                            },
                          ),
                        ],
                      ),
                    ],
                  ),
              ],
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildFormattedDataView() {
    if (_extractedData == null) {
      return const Text('No data available');
    }

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        // Patient Info (from OCR response)
        if (_extractedData!['patient_info'] != null && _extractedData!['patient_info'] is Map)
          _buildPatientInfoSection(Map<String, dynamic>.from(_extractedData!['patient_info'])),

        // Chief Complaint
        if (_extractedData!['chief_complaint'] != null)
          _buildDataSection(
            'Chief Complaint',
            _extractedData!['chief_complaint'],
            Icons.report_problem,
            Colors.red,
          ),

        // History of Present Illness
        if (_extractedData!['history_of_present_illness'] != null)
          _buildDataSection(
            'History of Present Illness',
            _extractedData!['history_of_present_illness'],
            Icons.history,
            Colors.orange,
          ),

        // Clinical Notes
        if (_extractedData!['clinical_notes'] != null)
          _buildDataSection(
            'Clinical Notes',
            _extractedData!['clinical_notes'],
            Icons.notes,
            Colors.blue,
          ),

        // Symptoms (handle both List and array formats)
        if (_extractedData!['symptoms'] != null && 
            _extractedData!['symptoms'] is List && 
            (_extractedData!['symptoms'] as List).isNotEmpty &&
            (_extractedData!['symptoms'] as List).first != null)
          _buildListSection(
            'Symptoms',
            _readableList(_extractedData!['symptoms']),
            Icons.sick,
            Colors.purple,
          ),

        // Vital Signs (handle both 'vitals' and 'vital_signs' keys)
        if (_extractedData!['vitals'] != null && _extractedData!['vitals'] is Map)
          _buildVitalSignsSection(Map<String, dynamic>.from(_extractedData!['vitals']))
        else if (_extractedData!['vital_signs'] != null && _extractedData!['vital_signs'] is Map)
          _buildVitalSignsSection(Map<String, dynamic>.from(_extractedData!['vital_signs'])),

        // Physical Examination
        if (_extractedData!['physical_examination'] != null)
          _buildDataSection(
            'Physical Examination',
            _extractedData!['physical_examination'],
            Icons.accessibility_new,
            Colors.teal,
          ),

        // Diagnosis (handle both List and Map formats)
        if (_extractedData!['diagnosis'] != null)
          if (_extractedData!['diagnosis'] is Map)
            _buildDiagnosisSection(Map<String, dynamic>.from(_extractedData!['diagnosis']))
          else if (_extractedData!['diagnosis'] is List && (_extractedData!['diagnosis'] as List).isNotEmpty && (_extractedData!['diagnosis'] as List).first != null)
            _buildListSection(
              'Diagnosis',
              (_extractedData!['diagnosis'] as List).where((d) => d != null).map((d) => d.toString()).toList(),
              Icons.medical_information,
              Colors.indigo,
            ),

        // Follow Up
        if (_extractedData!['follow_up'] != null)
          _buildDataSection(
            'Follow Up',
            _extractedData!['follow_up'],
            Icons.event,
            Colors.green,
          ),
      ],
    );
  }

  Widget _buildPatientInfoSection(Map<String, dynamic> patientInfo) {
    final hasData = patientInfo.values.any((v) => v != null && v.toString().isNotEmpty);
    if (!hasData) return const SizedBox.shrink();

    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(8),
        border: Border.all(color: Colors.blue.withOpacity(0.3)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              const Icon(Icons.person, size: 20, color: Colors.blue),
              const SizedBox(width: 8),
              const Text(
                'Patient Information',
                style: TextStyle(
                  fontSize: 14,
                  fontWeight: FontWeight.bold,
                  color: Colors.blue,
                ),
              ),
            ],
          ),
          const SizedBox(height: 12),
          if (patientInfo['name'] != null && patientInfo['name'].toString().isNotEmpty)
            Padding(
              padding: const EdgeInsets.only(bottom: 8),
              child: Row(
                children: [
                  const Text('Name: ', style: TextStyle(fontWeight: FontWeight.w500)),
                  Text(patientInfo['name'].toString()),
                ],
              ),
            ),
          if (patientInfo['age'] != null && patientInfo['age'].toString() != 'null')
            Padding(
              padding: const EdgeInsets.only(bottom: 8),
              child: Row(
                children: [
                  const Text('Age: ', style: TextStyle(fontWeight: FontWeight.w500)),
                  Text(patientInfo['age'].toString()),
                ],
              ),
            ),
          if (patientInfo['gender'] != null && patientInfo['gender'].toString().isNotEmpty)
            Padding(
              padding: const EdgeInsets.only(bottom: 8),
              child: Row(
                children: [
                  const Text('Gender: ', style: TextStyle(fontWeight: FontWeight.w500)),
                  Text(patientInfo['gender'].toString()),
                ],
              ),
            ),
          if (patientInfo['date_of_visit'] != null && patientInfo['date_of_visit'].toString().isNotEmpty)
            Padding(
              padding: const EdgeInsets.only(bottom: 8),
              child: Row(
                children: [
                  const Text('Visit Date: ', style: TextStyle(fontWeight: FontWeight.w500)),
                  Text(patientInfo['date_of_visit'].toString()),
                ],
              ),
            ),
        ],
      ),
    );
  }

  Widget _buildDataSection(String title, dynamic content, IconData icon, Color color) {
    if (content == null || content.toString().isEmpty) return const SizedBox.shrink();

    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(8),
        border: Border.all(color: color.withOpacity(0.3)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Icon(icon, size: 20, color: color),
              const SizedBox(width: 8),
              Text(
                title,
                style: TextStyle(
                  fontSize: 14,
                  fontWeight: FontWeight.bold,
                  color: color,
                ),
              ),
            ],
          ),
          const SizedBox(height: 8),
          Text(
            content.toString(),
            style: const TextStyle(fontSize: 14, height: 1.5),
          ),
        ],
      ),
    );
  }

  Widget _buildListSection(String title, List<String> items, IconData icon, Color color) {
    if (items.isEmpty) return const SizedBox.shrink();

    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(8),
        border: Border.all(color: color.withOpacity(0.3)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Icon(icon, size: 20, color: color),
              const SizedBox(width: 8),
              Text(
                title,
                style: TextStyle(
                  fontSize: 14,
                  fontWeight: FontWeight.bold,
                  color: color,
                ),
              ),
            ],
          ),
          const SizedBox(height: 8),
          ...items.map((item) => Padding(
            padding: const EdgeInsets.only(bottom: 4),
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text('•  ', style: TextStyle(color: color, fontSize: 16)),
                Expanded(child: Text(item, style: const TextStyle(fontSize: 14))),
              ],
            ),
          )),
        ],
      ),
    );
  }

  /// The reader returns either plain strings or small objects ({value, unit},
  /// {systolic, diastolic}, {name, duration, severity}); show either as plain text.
  String _readable(dynamic v) {
    if (v == null) return '';
    if (v is List) return v.map(_readable).where((t) => t.isNotEmpty).join(', ');
    if (v is Map) {
      String part(String key) {
        final x = v[key];
        return (x == null || '$x'.trim().isEmpty || '$x' == 'null') ? '' : '$x'.trim();
      }
      if (part('systolic').isNotEmpty || part('diastolic').isNotEmpty) {
        final unit = part('unit');
        return '${part('systolic')}/${part('diastolic')}${unit.isEmpty ? '' : ' $unit'}';
      }
      if (v.containsKey('value')) {
        final value = part('value');
        if (value.isEmpty) return '';
        var unit = part('unit');
        if (unit == 'F' || unit == 'C') unit = '°$unit';
        return unit.isEmpty ? value : (unit.startsWith('°') ? '$value$unit' : '$value $unit');
      }
      if (v.containsKey('name')) {
        final name = part('name');
        if (name.isEmpty) return '';
        final extras = [
          if (part('duration').isNotEmpty) 'for ${part('duration')}',
          if (part('severity').isNotEmpty) part('severity'),
        ];
        return extras.isEmpty ? name : '$name (${extras.join(', ')})';
      }
      return v.values.map(_readable).where((t) => t.isNotEmpty).join(', ');
    }
    final text = v.toString().trim();
    return text == 'null' ? '' : text;
  }

  List<String> _readableList(dynamic list) =>
      (list as List).map(_readable).where((t) => t.isNotEmpty).toList();

  Widget _buildVitalSignsSection(Map<String, dynamic> vitals) {
    final hasData = vitals.values.any((v) => _readable(v).isNotEmpty);
    if (!hasData) return const SizedBox.shrink();

    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(8),
        border: Border.all(color: Colors.pink.withOpacity(0.3)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              const Icon(Icons.favorite, size: 20, color: Colors.pink),
              const SizedBox(width: 8),
              const Text(
                'Vital Signs',
                style: TextStyle(
                  fontSize: 14,
                  fontWeight: FontWeight.bold,
                  color: Colors.pink,
                ),
              ),
            ],
          ),
          const SizedBox(height: 12),
          Wrap(
            spacing: 16,
            runSpacing: 8,
            children: [
              if (_readable(vitals['blood_pressure']).isNotEmpty)
                _buildVitalChip('BP', vitals['blood_pressure'], Icons.speed),
              if (_readable(vitals['temperature']).isNotEmpty)
                _buildVitalChip('Temp', vitals['temperature'], Icons.thermostat),
              if (_readable(vitals['pulse']).isNotEmpty)
                _buildVitalChip('Pulse', vitals['pulse'], Icons.favorite),
              if (_readable(vitals['spo2']).isNotEmpty)
                _buildVitalChip('SpO2', vitals['spo2'], Icons.air),
              if (_readable(vitals['weight']).isNotEmpty)
                _buildVitalChip('Weight', vitals['weight'], Icons.monitor_weight),
              if (_readable(vitals['height']).isNotEmpty)
                _buildVitalChip('Height', vitals['height'], Icons.height),
            ],
          ),
        ],
      ),
    );
  }

  Widget _buildVitalChip(String label, dynamic value, IconData icon) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
      decoration: BoxDecoration(
        color: Colors.pink.shade50,
        borderRadius: BorderRadius.circular(20),
        border: Border.all(color: Colors.pink.shade200),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(icon, size: 14, color: Colors.pink.shade700),
          const SizedBox(width: 6),
          Text(
            '$label: ',
            style: TextStyle(
              fontSize: 12,
              fontWeight: FontWeight.bold,
              color: Colors.pink.shade700,
            ),
          ),
          Text(
            _readable(value),
            style: const TextStyle(fontSize: 12),
          ),
        ],
      ),
    );
  }

  Widget _buildDiagnosisSection(Map<String, dynamic> diagnosis) {
    final hasPrimary = diagnosis['primary'] != null;
    final hasSecondary = diagnosis['secondary'] != null && (diagnosis['secondary'] as List).isNotEmpty;
    final hasDifferential = diagnosis['differential'] != null && (diagnosis['differential'] as List).isNotEmpty;
    
    if (!hasPrimary && !hasSecondary && !hasDifferential) return const SizedBox.shrink();

    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(8),
        border: Border.all(color: Colors.indigo.withOpacity(0.3)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              const Icon(Icons.medical_services, size: 20, color: Colors.indigo),
              const SizedBox(width: 8),
              const Text(
                'Diagnosis',
                style: TextStyle(
                  fontSize: 14,
                  fontWeight: FontWeight.bold,
                  color: Colors.indigo,
                ),
              ),
            ],
          ),
          const SizedBox(height: 12),
          if (hasPrimary) ...[
            Text(
              'Primary: ${diagnosis['primary']}',
              style: const TextStyle(fontSize: 14, fontWeight: FontWeight.w500),
            ),
            const SizedBox(height: 8),
          ],
          if (hasSecondary) ...[
            const Text(
              'Secondary:',
              style: TextStyle(fontSize: 13, fontWeight: FontWeight.w500, color: Colors.grey),
            ),
            const SizedBox(height: 4),
            ...(diagnosis['secondary'] as List).map((item) => Padding(
              padding: const EdgeInsets.only(left: 16, bottom: 4),
              child: Text('• $item', style: const TextStyle(fontSize: 13)),
            )),
            const SizedBox(height: 8),
          ],
          if (hasDifferential) ...[
            const Text(
              'Differential:',
              style: TextStyle(fontSize: 13, fontWeight: FontWeight.w500, color: Colors.grey),
            ),
            const SizedBox(height: 4),
            ...(diagnosis['differential'] as List).map((item) => Padding(
              padding: const EdgeInsets.only(left: 16, bottom: 4),
              child: Text('• $item', style: const TextStyle(fontSize: 13)),
            )),
          ],
        ],
      ),
    );
  }

  Widget _buildTokenUsagePanel() {
    return Card(
      child: ExpansionTile(
        title: Row(
          children: [
            const Icon(Icons.analytics_outlined, size: 20),
            const SizedBox(width: 8),
            const Text('Token Usage & Cost', style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
          ],
        ),
        initiallyExpanded: _tokenUsageExpanded,
        onExpansionChanged: (expanded) {
          setState(() => _tokenUsageExpanded = expanded);
          if (expanded && _tokenUsage == null) {
            _loadTokenUsage();
          }
        },
        children: [
          if (_tokenUsage == null)
            const Padding(
              padding: EdgeInsets.all(16),
              child: Center(child: CircularProgressIndicator()),
            )
          else
            Padding(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  _buildUsageRow('Input Tokens', '${_tokenUsage!['inputTokens'] ?? 0}'),
                  _buildUsageRow('Output Tokens', '${_tokenUsage!['outputTokens'] ?? 0}'),
                  _buildUsageRow('Total Tokens', '${_tokenUsage!['totalTokens'] ?? 0}', bold: true),
                  const Divider(height: 20),
                  _buildUsageRow(
                    'Estimated Cost',
                    '\$${(_tokenUsage!['estimatedCostUSD'] ?? 0.0).toStringAsFixed(6)}',
                    bold: true,
                    color: Colors.green,
                  ),
                ],
              ),
            ),
        ],
      ),
    );
  }

  Widget _buildProcessingLogsPanel() {
    return Card(
      child: ExpansionTile(
        title: Row(
          children: [
            const Icon(Icons.description_outlined, size: 20),
            const SizedBox(width: 8),
            const Text('Processing Logs', style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
          ],
        ),
        initiallyExpanded: _logsExpanded,
        onExpansionChanged: (expanded) => setState(() => _logsExpanded = expanded),
        children: [
          Container(
            constraints: const BoxConstraints(maxHeight: 300),
            child: ListView.builder(
              shrinkWrap: true,
              itemCount: _processingLogs.length,
              itemBuilder: (context, index) {
                final log = _processingLogs[index];
                return ListTile(
                  dense: true,
                  leading: Icon(
                    log.contains('✅') ? Icons.check_circle : Icons.info,
                    size: 16,
                    color: log.contains('✅') ? Colors.green : Colors.blue,
                  ),
                  title: Text(log, style: const TextStyle(fontSize: 12, fontFamily: 'monospace')),
                );
              },
            ),
          ),
          if (_processingLogs.isEmpty)
            const Padding(
              padding: EdgeInsets.all(16),
              child: Text('No processing logs available', style: TextStyle(color: Colors.grey)),
            ),
        ],
      ),
    );
  }

  Widget _buildRefinementPanel() {
    final confidence = _consultation?['confidenceScore'] ?? 1.0;
    final confidencePercent = (confidence * 100).toStringAsFixed(1);
    final isLowConfidence = confidence < _confidenceThreshold;
    
    return Card(
      child: ExpansionTile(
        title: Row(
          children: [
            const Icon(Icons.auto_fix_high, size: 20),
            const SizedBox(width: 8),
            const Text('AI Refinement', style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
            if (_wasAutoRefined) ...[
              const SizedBox(width: 8),
              const Chip(
                label: Text('Auto-Refined', style: TextStyle(fontSize: 10)),
                backgroundColor: Colors.green,
                padding: EdgeInsets.zero,
              ),
            ],
          ],
        ),
        initiallyExpanded: _refinementExpanded,
        onExpansionChanged: (expanded) => setState(() => _refinementExpanded = expanded),
        children: [
          Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                // Confidence Score Display
                Container(
                  padding: const EdgeInsets.all(12),
                  decoration: BoxDecoration(
                    color: isLowConfidence ? Colors.orange.shade50 : Colors.green.shade50,
                    borderRadius: BorderRadius.circular(8),
                    border: Border.all(
                      color: isLowConfidence ? Colors.orange : Colors.green,
                      width: 1,
                    ),
                  ),
                  child: Row(
                    children: [
                      Icon(
                        isLowConfidence ? Icons.warning_amber : Icons.check_circle,
                        color: isLowConfidence ? Colors.orange : Colors.green,
                        size: 20,
                      ),
                      const SizedBox(width: 8),
                      Text(
                        'Confidence Score: $confidencePercent%',
                        style: TextStyle(
                          fontSize: 14,
                          fontWeight: FontWeight.bold,
                          color: isLowConfidence ? Colors.orange.shade900 : Colors.green.shade900,
                        ),
                      ),
                      if (isLowConfidence) ...[
                        const SizedBox(width: 8),
                        Text(
                          '(Below ${(_confidenceThreshold * 100).toStringAsFixed(0)}% threshold)',
                          style: TextStyle(fontSize: 12, color: Colors.orange.shade700),
                        ),
                      ],
                    ],
                  ),
                ),
                const SizedBox(height: 16),
                
                // Auto-Refinement Toggle
                Container(
                  padding: const EdgeInsets.all(12),
                  decoration: BoxDecoration(
                    color: Colors.blue.shade50,
                    borderRadius: BorderRadius.circular(8),
                  ),
                  child: Row(
                    children: [
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            const Text(
                              'Auto-Refinement Mode',
                              style: TextStyle(fontSize: 14, fontWeight: FontWeight.bold),
                            ),
                            const SizedBox(height: 4),
                            Text(
                              'Automatically refine with advanced scanning if confidence < ${(_confidenceThreshold * 100).toStringAsFixed(0)}%',
                              style: const TextStyle(fontSize: 12, color: Colors.grey),
                            ),
                          ],
                        ),
                      ),
                      Switch(
                        value: _autoRefineEnabled,
                        onChanged: (value) {
                          setState(() => _autoRefineEnabled = value);
                          if (value) {
                            ScaffoldMessenger.of(context).showSnackBar(
                              const SnackBar(
                                content: Text('Auto-refinement on: low-confidence results will be refined with advanced scanning'),
                                duration: Duration(seconds: 2),
                              ),
                            );
                          }
                        },
                      ),
                    ],
                  ),
                ),
                const SizedBox(height: 16),
                
                // Manual Refinement Section
                const Text(
                  'Manual Refinement:',
                  style: TextStyle(fontSize: 14, fontWeight: FontWeight.bold),
                ),
                const SizedBox(height: 8),
                const Text(
                  'Not satisfied with the extraction? Refine it with advanced scanning for more accurate results.',
                  style: TextStyle(fontSize: 14, color: Colors.grey),
                ),
                const SizedBox(height: 12),
                ElevatedButton.icon(
                  onPressed: _isRefining ? null : _refineWithPro,
                  icon: _isRefining 
                    ? const SizedBox(
                        width: 16,
                        height: 16,
                        child: CircularProgressIndicator(strokeWidth: 2),
                      )
                    : const Icon(Icons.psychology),
                  label: Text(_isRefining ? 'Refining...' : 'Refine with advanced scanning'),
                  style: ElevatedButton.styleFrom(
                    padding: const EdgeInsets.symmetric(vertical: 12),
                  ),
                ),
                const SizedBox(height: 8),
                const Text(
                  'Note: Advanced scanning costs more (about 4x)',
                  style: TextStyle(fontSize: 12, color: Colors.orange, fontStyle: FontStyle.italic),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildUsageRow(String label, String value, {bool bold = false, Color? color}) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 4),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          Text(
            label,
            style: TextStyle(
              fontSize: 14,
              fontWeight: bold ? FontWeight.bold : FontWeight.normal,
            ),
          ),
          Text(
            value,
            style: TextStyle(
              fontSize: 14,
              fontWeight: bold ? FontWeight.bold : FontWeight.normal,
              color: color,
            ),
          ),
        ],
      ),
    );
  }

  Future<void> _loadTokenUsage() async {
    // Token usage is already loaded in _loadExtractedData if available
    if (_tokenUsage != null) {
      setState(() {
        _processingLogs = [
          '✅ Image uploaded',
                    '✅ Processed medical document',
          '✅ Extracted ${_tokenUsage!['totalTokens']} tokens',
          '✅ Saved',
          '✅ Processing completed in ${(_consultation!['confidenceScore'] ?? 0) > 0.8 ? 'high' : 'medium'} confidence',
        ];
      });
      return;
    }
    
    try {
      final response = await _apiClient.get('/ocrrefinement/usage/${widget.consultationId}');
      if (response.statusCode == 200) {
        setState(() {
          _tokenUsage = Map<String, dynamic>.from(response.data as Map);
          _processingLogs = [
            '✅ Image uploaded',
                        '✅ Processed medical document',
            '✅ Extracted ${_tokenUsage!['totalTokens']} tokens',
            '✅ Saved',
            '✅ Processing completed in ${(_consultation!['confidenceScore'] ?? 0) > 0.8 ? 'high' : 'medium'} confidence',
          ];
        });
      }
    } catch (e) {
      print('Error loading token usage: $e');
    }
  }
  
  Future<void> _loadRefinementHistory() async {
    try {
      final response = await _apiClient.get('/ocrrefinement/history/${widget.consultationId}');
      if (response.statusCode == 200) {
        setState(() {
          _refinementHistory = List<Map<String, dynamic>>.from(response.data);
        });
      }
    } catch (e) {
      print('Error loading refinement history: $e');
    }
  }

  Widget _buildRefinementHistoryPanel() {
    return Card(
      child: ExpansionTile(
        title: Row(
          children: [
            const Icon(Icons.history, size: 20),
            const SizedBox(width: 8),
            const Text('Refinement History', style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
            if (_refinementHistory.isNotEmpty) ...[
              const SizedBox(width: 8),
              Chip(
                label: Text('${_refinementHistory.length}', style: const TextStyle(fontSize: 10)),
                backgroundColor: Colors.blue,
                padding: EdgeInsets.zero,
              ),
            ],
          ],
        ),
        initiallyExpanded: _historyExpanded,
        onExpansionChanged: (expanded) {
          setState(() => _historyExpanded = expanded);
          if (expanded && _refinementHistory.isEmpty) {
            _loadRefinementHistory();
          }
        },
        children: [
          if (_refinementHistory.isEmpty)
            const Padding(
              padding: EdgeInsets.all(16),
              child: Text('No refinements yet. Use "Refine with advanced scanning" to create refinements.', 
                style: TextStyle(color: Colors.grey)),
            )
          else
            Column(
              children: [
                Container(
                  padding: const EdgeInsets.all(12),
                  color: Colors.blue.shade50,
                  child: const Row(
                    children: [
                      Icon(Icons.info_outline, size: 16, color: Colors.blue),
                      SizedBox(width: 8),
                      Expanded(
                        child: Text(
                          'The original scan is kept. Tap a rescan to see what changed, with differences marked.',
                          style: TextStyle(fontSize: 12, color: Colors.blue),
                        ),
                      ),
                    ],
                  ),
                ),
                ListView.builder(
                  shrinkWrap: true,
                  physics: const NeverScrollableScrollPhysics(),
                  itemCount: _refinementHistory.length,
                  itemBuilder: (context, index) {
                    final refinement = _refinementHistory[index];
                    final isSelected = _selectedRefinement == refinement;
                    
                    return ListTile(
                      tileColor: isSelected ? Colors.green.shade50 : null,
                      leading: CircleAvatar(
                        backgroundColor: Colors.purple,
                        child: Text('${index + 1}', style: const TextStyle(color: Colors.white, fontSize: 12)),
                      ),
                      title: Text('Confidence ${(refinement['confidenceScore'] * 100).toStringAsFixed(1)}%'),
                      subtitle: Text(
                        '${DateTime.parse(refinement['createdAt']).toLocal().toString().substring(0, 19)}\n'
                        'By: ${refinement['refinedBy']} • ${refinement['processingTimeMs']}ms',
                        style: const TextStyle(fontSize: 11),
                      ),
                      trailing: isSelected
                          ? const Icon(Icons.check_circle, color: Colors.green)
                          : const Icon(Icons.compare_arrows),
                      onTap: () {
                        setState(() {
                          _selectedRefinement = isSelected ? null : refinement;
                        });
                      },
                    );
                  },
                ),
                if (_selectedRefinement != null) ...[
                  const Divider(),
                  Container(
                    padding: const EdgeInsets.fromLTRB(8, 8, 8, 16),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: [
                        Row(
                          children: [
                            const Expanded(
                              child: Text('Compared with the original scan',
                                  style: TextStyle(fontWeight: FontWeight.bold)),
                            ),
                            IconButton(
                              icon: const Icon(Icons.close, size: 20),
                              tooltip: 'Close',
                              onPressed: () => setState(() => _selectedRefinement = null),
                            ),
                          ],
                        ),
                        ExtractionCompareView(
                          left: _originalExtractedData ?? const <String, dynamic>{},
                          right: Map<String, dynamic>.from(_selectedRefinement!['refinedData'] as Map),
                          leftTitle: 'Original scan',
                          leftSubtitle:
                              'Confidence ${(((_consultation?['confidenceScore'] ?? 0) as num) * 100).toStringAsFixed(0)}%',
                          rightTitle: 'Advanced rescan',
                          rightSubtitle: '${_refinementTime(_selectedRefinement!)} · '
                              'Confidence ${(((_selectedRefinement!['confidenceScore'] ?? 0) as num) * 100).toStringAsFixed(0)}%',
                        ),
                        const SizedBox(height: 12),
                        Row(
                          children: [
                            Expanded(
                              child: ElevatedButton.icon(
                                  onPressed: () {
                                    final label = 'Advanced rescan of ${_refinementTime(_selectedRefinement!)}';
                                    setState(() {
                                      _extractedData = Map<String, dynamic>.from(_selectedRefinement!['refinedData'] as Map);
                                      _mainViewLabel = label;
                                      _extractedDataExpanded = true;
                                      _selectedRefinement = null;
                                    });
                                    ScaffoldMessenger.of(context).showSnackBar(
                                      const SnackBar(
                                        content: Text('Extracted Medical Data now shows this rescan. "Back to original" switches it back.'),
                                        duration: Duration(seconds: 3),
                                      ),
                                    );
                                  },
                                  icon: const Icon(Icons.swap_horiz, size: 16),
                                  label: const Text('Use this rescan in the main view', style: TextStyle(fontSize: 12)),
                                  style: ElevatedButton.styleFrom(
                                    backgroundColor: Colors.purple,
                                    foregroundColor: Colors.white,
                                    padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
                                  ),
                                ),
                            ),
                          ],
                        ),
                        // Raw JSON view
                        const SizedBox(height: 12),
                        ExpansionTile(
                          title: const Row(
                            children: [
                              Icon(Icons.code, size: 14),
                              SizedBox(width: 6),
                              Text('Raw JSON', style: TextStyle(fontSize: 13)),
                            ],
                          ),
                          children: [
                            Container(
                              constraints: const BoxConstraints(maxHeight: 250),
                              decoration: BoxDecoration(
                                color: Colors.white,
                                border: Border.all(color: Colors.grey[300]!),
                                borderRadius: BorderRadius.circular(8),
                              ),
                              child: SingleChildScrollView(
                                padding: const EdgeInsets.all(12),
                                child: SelectableText(
                                  _formatJson(_selectedRefinement!['refinedData']),
                                  style: const TextStyle(
                                    fontFamily: 'Courier',
                                    fontSize: 11,
                                    height: 1.4,
                                  ),
                                ),
                              ),
                            ),
                          ],
                        ),
                      ],
                    ),
                  ),
                ],
              ],
            ),
        ],
      ),
    );
  }

  Widget _buildRegionExtractionHistoryPanel() {
    return Card(
      child: ExpansionTile(
        title: Row(
          children: [
            const Icon(Icons.crop, size: 20),
            const SizedBox(width: 8),
            const Text('Region Extraction History', style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
            const SizedBox(width: 8),
            if (_regionExtractionHistory.isNotEmpty)
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                decoration: BoxDecoration(
                  color: Colors.purple,
                  borderRadius: BorderRadius.circular(12),
                ),
                child: Text(
                  '${_regionExtractionHistory.length}',
                  style: const TextStyle(color: Colors.white, fontSize: 12),
                ),
              ),
          ],
        ),
        initiallyExpanded: _regionHistoryExpanded,
        onExpansionChanged: (expanded) => setState(() => _regionHistoryExpanded = expanded),
        children: [
          if (_regionExtractionHistory.isEmpty)
            const Padding(
              padding: EdgeInsets.all(16),
              child: Text(
                'No region extractions yet. Use the crop tool to select and extract specific regions.',
                style: TextStyle(color: Colors.grey),
              ),
            )
          else
            ListView.builder(
              shrinkWrap: true,
              physics: const NeverScrollableScrollPhysics(),
              itemCount: _regionExtractionHistory.length,
              itemBuilder: (context, index) {
                final extraction = _regionExtractionHistory[index];
                final extractionTime = extraction['createdAt'] ?? extraction['timestamp'];
                final selectedTime = _selectedRegionExtraction?['createdAt'] ?? _selectedRegionExtraction?['timestamp'];
                final isSelected = _selectedRegionExtraction != null && selectedTime == extractionTime;
                
                return ListTile(
                  selected: isSelected,
                  leading: CircleAvatar(
                    backgroundColor: Colors.purple,
                    child: Text(
                      '${index + 1}',
                      style: const TextStyle(color: Colors.white, fontSize: 12),
                    ),
                  ),
                  title: Text(
                    'Region: ${extraction['region']['width']}x${extraction['region']['height']}',
                    style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 14),
                  ),
                  subtitle: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text('Position: (${extraction['region']['x']}, ${extraction['region']['y']})'),
                      Text('Extracted: ${_formatTimestamp(extraction['createdAt'] ?? extraction['timestamp'] ?? DateTime.now().toIso8601String())}'),
                      Text('Processing: ${extraction['processingTimeMs']}ms'),
                    ],
                  ),
                  trailing: isSelected
                      ? const Icon(Icons.check_circle, color: Colors.purple)
                      : null,
                  onTap: () {
                    setState(() {
                      _selectedRegionExtraction = extraction;
                    });
                  },
                );
              },
            ),
          if (_selectedRegionExtraction != null) ...[
            const Divider(),
            Container(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      const Text('Extracted Data:', style: TextStyle(fontWeight: FontWeight.bold)),
                      Row(
                        children: [
                          ElevatedButton.icon(
                            onPressed: () {
                              setState(() {
                                _extractedData = _selectedRegionExtraction!['extractedData'];
                                _mainViewLabel = 'Selected area scan of ${_formatTimestamp('${_selectedRegionExtraction!['createdAt'] ?? _selectedRegionExtraction!['timestamp']}')}';
                                _selectedRegionExtraction = null;
                              });
                              ScaffoldMessenger.of(context).showSnackBar(
                                const SnackBar(
                                  content: Text('📊 Viewing region extraction data above'),
                                  duration: Duration(seconds: 2),
                                ),
                              );
                            },
                            icon: const Icon(Icons.swap_horiz, size: 16),
                            label: const Text('Load Data', style: TextStyle(fontSize: 12)),
                            style: ElevatedButton.styleFrom(
                              backgroundColor: Colors.purple,
                              foregroundColor: Colors.white,
                              padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                            ),
                          ),
                          const SizedBox(width: 8),
                          IconButton(
                            icon: const Icon(Icons.close, size: 20),
                            onPressed: () => setState(() => _selectedRegionExtraction = null),
                          ),
                        ],
                      ),
                    ],
                  ),
                  const SizedBox(height: 12),
                  // Formatted view
                  _buildFormattedRefinementData(_selectedRegionExtraction!['extractedData']),
                  // Raw JSON view
                  const SizedBox(height: 12),
                  ExpansionTile(
                    title: const Row(
                      children: [
                        Icon(Icons.code, size: 14),
                        SizedBox(width: 6),
                        Text('Raw JSON', style: TextStyle(fontSize: 13)),
                      ],
                    ),
                    children: [
                      Container(
                        constraints: const BoxConstraints(maxHeight: 250),
                        decoration: BoxDecoration(
                          color: Colors.white,
                          border: Border.all(color: Colors.grey[300]!),
                          borderRadius: BorderRadius.circular(8),
                        ),
                        child: SingleChildScrollView(
                          padding: const EdgeInsets.all(12),
                          child: SelectableText(
                            _formatJson(_selectedRegionExtraction!['extractedData']),
                            style: const TextStyle(
                              fontFamily: 'Courier',
                              fontSize: 11,
                              height: 1.4,
                            ),
                          ),
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ],
        ],
      ),
    );
  }

  String _refinementTime(Map<String, dynamic> refinement) =>
      _formatTimestamp(DateTime.tryParse('${refinement['createdAt']}')?.toLocal().toIso8601String() ??
          '${refinement['createdAt']}');

  String _formatTimestamp(String timestamp) {
    try {
      final dt = DateTime.parse(timestamp);
      return '${dt.day}/${dt.month}/${dt.year} ${dt.hour}:${dt.minute.toString().padLeft(2, '0')}';
    } catch (e) {
      return timestamp;
    }
  }

  Future<void> _refineWithPro() async {
    setState(() => _isRefining = true);
    
    try {
      final response = await _apiClient.post('/ocrrefinement/refine', data: {
        'consultationId': widget.consultationId,
        'imageUrl': _consultation!['originalImageUrl'],
        'imageUrls': _pages,
      });
      
      if (response.statusCode == 200) {
        _processingLogs.add('✅ Refined with advanced scanning');
        _processingLogs.add('✅ Processing time: ${response.data['processingTimeMs']}ms');
        _processingLogs.add('📝 Saved to refinement history (ID: ${response.data['refinementId']})');
        
        // Reload refinement history
        await _loadRefinementHistory();
        if (_aiSummary != null && mounted) setState(() => _summaryStale = true);
        // An older record gets the document's own details from the rescan: show them.
        if (_mapOf('source_document') == null) await _loadExtractedData();
        
        if (mounted) {
          ScaffoldMessenger.of(context).showSnackBar(
            const SnackBar(
              content: Text('✅ Refinement saved! Original data preserved. View in Refinement History.'),
              backgroundColor: Colors.green,
              duration: Duration(seconds: 4),
            ),
          );
        }
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text('❌ Failed to refine: $e'),
            backgroundColor: Colors.red,
          ),
        );
      }
    } finally {
      setState(() => _isRefining = false);
    }
  }

  String _formatJson(dynamic json) {
    try {
      return const JsonEncoder.withIndent('  ').convert(json);
    } catch (e) {
      return json.toString();
    }
  }

  Widget _buildFormattedRefinementData(Map<String, dynamic> data) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        // Chief Complaint
        if (data['chief_complaint'] != null)
          _buildDataSection(
            'Chief Complaint',
            data['chief_complaint'],
            Icons.report_problem,
            Colors.red,
          ),

        // History of Present Illness
        if (data['history_of_present_illness'] != null)
          _buildDataSection(
            'History of Present Illness',
            data['history_of_present_illness'],
            Icons.history,
            Colors.orange,
          ),

        // Clinical Notes
        if (data['clinical_notes'] != null)
          _buildDataSection(
            'Clinical Notes',
            data['clinical_notes'],
            Icons.notes,
            Colors.blue,
          ),

        // Symptoms
        if (data['symptoms'] != null && data['symptoms'] is List && (data['symptoms'] as List).isNotEmpty)
          _buildListSection(
            'Symptoms',
            _readableList(data['symptoms']),
            Icons.sick,
            Colors.purple,
          ),

        // Vital Signs (a rescan names them 'vitals')
        if (data['vital_signs'] is Map)
          _buildVitalSignsSection(Map<String, dynamic>.from(data['vital_signs']))
        else if (data['vitals'] is Map)
          _buildVitalSignsSection(Map<String, dynamic>.from(data['vitals'])),

        // Physical Examination
        if (data['physical_examination'] != null)
          _buildDataSection(
            'Physical Examination',
            data['physical_examination'],
            Icons.accessibility_new,
            Colors.teal,
          ),

        // Diagnosis (a rescan gives a plain list)
        if (data['diagnosis'] is Map)
          _buildDiagnosisSection(Map<String, dynamic>.from(data['diagnosis']))
        else if (data['diagnosis'] is List && _readableList(data['diagnosis']).isNotEmpty)
          _buildListSection('Diagnosis', _readableList(data['diagnosis']), Icons.medical_information, Colors.indigo),

        // Follow Up
        if (data['follow_up'] != null)
          _buildDataSection(
            'Follow Up',
            data['follow_up'],
            Icons.event,
            Colors.green,
          ),
      ],
    );
  }

  Future<void> _extractSelectedRegion() async {
    if (_selectionStart == null || _selectionEnd == null) return;

    setState(() => _isExtractingRegion = true);

    try {
      final region = _selectionInImagePixels();
      if (region == null || region.width < 4 || region.height < 4) {
        setState(() => _isExtractingRegion = false);
        if (mounted) {
          ScaffoldMessenger.of(context).showSnackBar(const SnackBar(
            content: Text('Draw the box over the part of the page you want scanned, then try again.'),
          ));
        }
        return;
      }
      _processingLogs.add('📤 Scanning selected area: ${region.width.toInt()}×${region.height.toInt()} px on page ${_pageIndex + 1}');

      final response = await _apiClient.post('/ocrrefinement/extract-region', data: {
        'consultationId': widget.consultationId,
        'imageUrl': _currentPageUrl,
        'regionInImagePixels': true,
        'region': {
          'x': region.left.round(),
          'y': region.top.round(),
          'width': region.width.round(),
          'height': region.height.round(),
        },
      });

      if (response.statusCode == 200) {
        _processingLogs.add('✅ Selected area scanned');
        _processingLogs.add('💾 Saved to database (ID: ${response.data['extractionId']})');
        
        // Reload history from backend
        await _loadRegionExtractionHistory();
        
        setState(() {
          _regionHistoryExpanded = true;
          // Reset selection
          _selectionStart = null;
          _selectionEnd = null;
          _regionConfirmed = false;
          _isSelectingRegion = false;
        });
        
        // Show success message
        if (mounted) {
          ScaffoldMessenger.of(context).showSnackBar(
            SnackBar(
              content: Row(
                children: [
                  const Icon(Icons.check_circle, color: Colors.white),
                  const SizedBox(width: 8),
                  Expanded(
                    child: Column(
                      mainAxisSize: MainAxisSize.min,
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        const Text('Selected area scanned!', style: TextStyle(fontWeight: FontWeight.bold)),
                        Text('Size: ${response.data['region']['width']}x${response.data['region']['height']} | Position: (${response.data['region']['x']}, ${response.data['region']['y']})'),
                        Text('Processing time: ${response.data['processingTimeMs']}ms'),
                      ],
                    ),
                  ),
                ],
              ),
              backgroundColor: Colors.green,
              duration: const Duration(seconds: 4),
              action: SnackBarAction(
                label: 'View',
                textColor: Colors.white,
                onPressed: () {
                  setState(() {
                    _selectedRegionExtraction = _regionExtractionHistory.first;
                    _regionHistoryExpanded = true;
                  });
                },
              ),
            ),
          );
        }
      }
    } catch (e) {
      _processingLogs.add('❌ Failed to extract region: $e');
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text('❌ Failed to extract region: $e'),
            backgroundColor: Colors.red,
          ),
        );
      }
    } finally {
      setState(() {
        _isExtractingRegion = false;
        _isSelectingRegion = false;
        _selectionStart = null;
        _selectionEnd = null;
      });
    }
  }

  /// Analyze existing OCR data with AI (directly without capture screen)
  Future<void> _analyzeExistingData() async {
    final patientId = _consultation!['patientId'] as int?;
    if (patientId == null) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Patient information not available'),
          backgroundColor: Colors.orange,
        ),
      );
      return;
    }

    // Get original image URL
    final imageUrl = _consultation!['originalImageUrl'] as String?;
    if (imageUrl == null) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Original consultation image not found'),
          backgroundColor: Colors.orange,
        ),
      );
      return;
    }

    // Show loading dialog
    showDialog(
      context: context,
      barrierDismissible: false,
      builder: (context) => const Center(
        child: Card(
          child: Padding(
            padding: EdgeInsets.all(24),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                CircularProgressIndicator(),
                SizedBox(height: 16),
                Text('Analyzing existing consultation data with AI...'),
                SizedBox(height: 8),
                Text(
                  'This may take 30-60 seconds',
                  style: TextStyle(fontSize: 12, color: Colors.grey),
                ),
              ],
            ),
          ),
        ),
      ),
    );

    try {
      final diagnosisRepo = DiagnosisRepository();
      
      print('Step 1: Checking for existing diagnosis session for consultation ${widget.consultationId}');
      
      // Step 1: Check if diagnosis session already exists
      DiagnosisSessionResponse session;
      bool sessionExists = false;
      
      try {
        session = await diagnosisRepo.getDiagnosisSessionByConsultation(
          consultationId: widget.consultationId,
        );
        sessionExists = true;
        print('Step 1a: Found existing session ID = ${session.id}, version = ${session.currentVersion}');
        
        // Check if version 1 already exists
        if (session.currentVersion >= 1) {
          print('Step 1b: Version 1 already exists, navigating directly to it');
          if (mounted) {
            Navigator.of(context).pop(); // Close loading dialog
            context.go('/diagnosis/suggestions/${session.id}/1');
            return;
          }
        }
      } catch (e) {
        print('Step 1b: No existing session, creating new one');
        // Session doesn't exist, create it
        session = await diagnosisRepo.createDiagnosisSession(
          consultationId: widget.consultationId,
        );
        print('Step 1c: Created new session ID = ${session.id}');
      }
      
      print('Step 2: Downloading image from: ${_getProxyImageUrl(imageUrl)}');

      // Step 2: Download the existing image
      final response = await _apiClient.get(
        _getProxyImageUrl(imageUrl),
        options: Options(responseType: ResponseType.bytes),
      );
      
      print('Step 2 completed: Downloaded ${response.data.length} bytes');
      
      final imageBytes = response.data as List<int>;
      
      // Step 3: Create XFile (platform-specific)
      print('Step 3: Creating XFile');
      XFile xFile;
      File? tempFile;
      
      if (kIsWeb) {
        // For web, use XFile.fromData
        print('Step 3a: Using XFile.fromData for web platform');
        xFile = XFile.fromData(
          Uint8List.fromList(imageBytes),
          name: 'consultation_${widget.consultationId}.jpg',
          mimeType: 'image/jpeg',
        );
      } else {
        // For mobile/desktop, save to temp file
        print('Step 3b: Creating temp file for native platform');
        final tempDir = Directory.systemTemp;
        tempFile = File('${tempDir.path}/consultation_${widget.consultationId}.jpg');
        await tempFile.writeAsBytes(imageBytes);
        xFile = XFile(tempFile.path);
      }
      
      print('Step 3 completed: XFile created');

      // Step 4: Add diagnosis version with the image
      print('Step 4: Adding diagnosis version');
      final version = await diagnosisRepo.addDiagnosisVersion(
        sessionId: session.id,
        images: [xFile],
        doctorNotes: 'Analysis of existing consultation data',
      );
      
      print('Step 4 completed: Version ${version.versionNumber} created');

      // Step 5: Clean up temp file (only for native platforms)
      if (!kIsWeb && tempFile != null) {
        try {
          await tempFile.delete();
          print('Step 5: Temp file cleaned up');
        } catch (e) {
          print('Warning: Could not delete temp file: $e');
        }
      }

      // Step 6: Navigate to suggestions screen
      if (mounted) {
        Navigator.of(context).pop(); // Close loading dialog
        print('Step 6: Navigating to: /diagnosis/suggestions/${session.id}/${version.versionNumber}');
        context.go('/diagnosis/suggestions/${session.id}/${version.versionNumber}');
      }
    } on DioException catch (e) {
      print('DioException occurred: ${e.type}');
      print('Error message: ${e.message}');
      print('Response data: ${e.response?.data}');
      
      String errorMessage = 'Network error';
      if (e.type == DioExceptionType.connectionTimeout) {
        errorMessage = 'Connection timeout - please check your internet connection';
      } else if (e.type == DioExceptionType.receiveTimeout) {
        errorMessage = 'Request timeout - the server took too long to respond';
      } else if (e.response?.statusCode == 404) {
        errorMessage = 'Image not found - the consultation image may have been deleted';
      } else if (e.response?.statusCode == 401) {
        errorMessage = 'Authentication failed - please login again';
      } else if (e.response != null) {
        errorMessage = 'Server error (${e.response!.statusCode}): ${e.response!.data}';
      }
      
      if (mounted) {
        Navigator.of(context).pop(); // Close loading dialog
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const Text('Failed to analyze existing data', 
                  style: TextStyle(fontWeight: FontWeight.bold)),
                const SizedBox(height: 4),
                Text(errorMessage, style: const TextStyle(fontSize: 12)),
              ],
            ),
            backgroundColor: Colors.red,
            duration: const Duration(seconds: 7),
          ),
        );
      }
    } catch (e, stackTrace) {
      print('Unexpected error: $e');
      print('Stack trace: $stackTrace');
      
      if (mounted) {
        Navigator.of(context).pop(); // Close loading dialog
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const Text('Failed to analyze existing data', 
                  style: TextStyle(fontWeight: FontWeight.bold)),
                const SizedBox(height: 4),
                Text('Error: ${e.toString()}', 
                  style: const TextStyle(fontSize: 12)),
              ],
            ),
            backgroundColor: Colors.red,
            duration: const Duration(seconds: 7),
            action: SnackBarAction(
              label: 'View Details',
              textColor: Colors.white,
              onPressed: () {
                showDialog(
                  context: context,
                  builder: (context) => AlertDialog(
                    title: const Text('Error Details'),
                    content: SingleChildScrollView(
                      child: SelectableText('$e\n\n$stackTrace'),
                    ),
                    actions: [
                      TextButton(
                        onPressed: () => Navigator.pop(context),
                        child: const Text('Close'),
                      ),
                    ],
                  ),
                );
              },
            ),
          ),
        );
      }
    }
  }

  /// Navigate to enhanced capture screen to capture more images
  void _captureMoreImages() {
    final patientId = _consultation!['patientId'] as int?;
    if (patientId == null) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Patient information not available'),
          backgroundColor: Colors.orange,
        ),
      );
      return;
    }

    // Navigate using GoRouter
    context.go('/consultation/enhanced-capture/$patientId/${widget.consultationId}');
  }
}

// Custom painter for drawing selection rectangle
class SelectionPainter extends CustomPainter {
  final Offset start;
  final Offset end;

  SelectionPainter(this.start, this.end);

  @override
  void paint(Canvas canvas, Size size) {
    final paint = Paint()
      ..color = Colors.orange.withOpacity(0.3)
      ..style = PaintingStyle.fill;

    final borderPaint = Paint()
      ..color = Colors.orange
      ..style = PaintingStyle.stroke
      ..strokeWidth = 2.0;

    final rect = Rect.fromPoints(start, end);
    canvas.drawRect(rect, paint);
    canvas.drawRect(rect, borderPaint);
  }

  @override
  bool shouldRepaint(covariant CustomPainter oldDelegate) => true;
}
