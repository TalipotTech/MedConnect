import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../data/models/prescription_models.dart';
import '../../data/repositories/prescription_repository.dart';
import '../../core/providers/auth_provider.dart';
import '../../core/network/api_client.dart';
import '../../core/services/prescription_excel_export.dart';
import '../../core/services/prescription_pdf_export.dart';
import '../widgets/app_layout.dart';
import '../widgets/breadcrumbs.dart';
import '../widgets/scan_quality.dart';

class PharmacyPrescriptionListScreen extends ConsumerStatefulWidget {
  const PharmacyPrescriptionListScreen({super.key});

  @override
  ConsumerState<PharmacyPrescriptionListScreen> createState() => _PharmacyPrescriptionListScreenState();
}

class _PharmacyPrescriptionListScreenState extends ConsumerState<PharmacyPrescriptionListScreen> {
  List<ProviderPrescriptionListItem> _prescriptions = [];
  bool _isLoading = true;
  bool _exporting = false;
  String? _error;
  bool _savedOnly = true;
  int? _providerId;

  final _searchController = TextEditingController();
  String _searchQuery = '';

  // Scan-date filter, by calendar day in the phone's local time (inclusive).
  DateTimeRange? _dateRange;
  String _dateLabel = 'All dates';

  bool _newestFirst = true;

  List<ProviderPrescriptionListItem> get _visiblePrescriptions {
    final query = _searchQuery.trim().toLowerCase();
    return _prescriptions.where((p) {
      if (_savedOnly && p.status.toLowerCase() != 'saved') return false;
      if (query.isNotEmpty && !_matchesSearch(p, query)) return false;
      if (!_inDateRange(p.receivedAt)) return false;
      return true;
    }).toList()
      ..sort((a, b) => _newestFirst
          ? b.receivedAt.compareTo(a.receivedAt)
          : a.receivedAt.compareTo(b.receivedAt));
  }

  static DateTime _day(DateTime d) => DateTime(d.year, d.month, d.day);

  bool _inDateRange(DateTime scannedAt) {
    final range = _dateRange;
    if (range == null) return true;
    final day = _day(scannedAt.toLocal());
    return !day.isBefore(range.start) && !day.isAfter(range.end);
  }

  void _setDateFilter(DateTimeRange? range, String label) {
    setState(() {
      _dateRange = range == null
          ? null
          : DateTimeRange(start: _day(range.start), end: _day(range.end));
      _dateLabel = label;
    });
  }

  String _shortDate(DateTime d) => '${d.day}/${d.month}/${d.year}';

  Future<void> _pickDateFilter() async {
    final today = _day(DateTime.now());
    DateTimeRange lastDays(int n) =>
        DateTimeRange(start: today.subtract(Duration(days: n - 1)), end: today);

    final choice = await showModalBottomSheet<String>(
      context: context,
      builder: (sheetContext) {
        Widget option(String value, String label, IconData icon) => ListTile(
              leading: Icon(icon),
              title: Text(label),
              trailing: _dateLabel == label ? const Icon(Icons.check, color: Colors.green) : null,
              onTap: () => Navigator.of(sheetContext).pop(value),
            );
        return SafeArea(
          child: SingleChildScrollView(
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                const ListTile(
                  title: Text('Filter by scan date', style: TextStyle(fontWeight: FontWeight.bold)),
                ),
                option('all', 'All dates', Icons.all_inclusive),
                option('today', 'Today', Icons.today),
                option('yesterday', 'Yesterday', Icons.history),
                option('7', 'Last 7 days', Icons.date_range),
                option('30', 'Last 30 days', Icons.calendar_month),
                option('custom', 'Pick dates...', Icons.edit_calendar),
              ],
            ),
          ),
        );
      },
    );

    switch (choice) {
      case 'all':
        _setDateFilter(null, 'All dates');
      case 'today':
        _setDateFilter(DateTimeRange(start: today, end: today), 'Today');
      case 'yesterday':
        final y = today.subtract(const Duration(days: 1));
        _setDateFilter(DateTimeRange(start: y, end: y), 'Yesterday');
      case '7':
        _setDateFilter(lastDays(7), 'Last 7 days');
      case '30':
        _setDateFilter(lastDays(30), 'Last 30 days');
      case 'custom':
        if (!mounted) return;
        final picked = await showDateRangePicker(
          context: context,
          firstDate: DateTime(2024),
          lastDate: today,
          initialDateRange: _dateRange,
          helpText: 'Scan date',
        );
        if (picked != null) {
          final label = _day(picked.start) == _day(picked.end)
              ? _shortDate(picked.start)
              : '${_shortDate(picked.start)} - ${_shortDate(picked.end)}';
          _setDateFilter(picked, label);
        }
    }
  }

  String _noMatchMessage() {
    final query = _searchQuery.trim();
    final what = [
      if (query.isNotEmpty) 'matching "$query"',
      if (_dateRange != null) 'scanned ${_dateLabel.toLowerCase().startsWith('last') || _dateLabel == 'Today' || _dateLabel == 'Yesterday' ? _dateLabel.toLowerCase() : 'on $_dateLabel'}',
    ].join(' and ');
    return 'No ${_savedOnly ? 'saved ' : ''}prescriptions $what.'
        '${_savedOnly ? ' Try All scans.' : ''}';
  }

  /// Patient, doctor or clinic name contains the text, or the patient phone
  /// contains the digits typed (spaces, dashes and a leading +91 are ignored).
  bool _matchesSearch(ProviderPrescriptionListItem p, String query) {
    final names = [p.patientName, p.doctorName ?? '', p.clinicName ?? ''];
    if (names.any((name) => name.toLowerCase().contains(query))) return true;

    var digits = query.replaceAll(RegExp(r'\D'), '');
    if (digits.isEmpty) return false;
    if (digits.length > 10 && digits.startsWith('91')) {
      digits = digits.substring(2);
    }
    final phone = (p.patientPhone ?? '').replaceAll(RegExp(r'\D'), '');
    return phone.contains(digits);
  }

  @override
  void initState() {
    super.initState();
    _loadPrescriptions();
  }

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  Future<void> _loadPrescriptions() async {
    setState(() {
      _isLoading = true;
      _error = null;
    });

    try {
      final authState = ref.read(authProvider);
      var profileId = authState?.user?.profileId;

      // After an app restart or page reload the in-memory auth state is
      // empty while the stored token is still valid, so ask the API.
      if (profileId == null) {
        final user = await ref.read(authRepositoryProvider).getCurrentUser();
        profileId = user.profileId;
      }

      if (profileId == null) {
        throw Exception('User profile not found. Please login again.');
      }

      _providerId = profileId;
      print('[Prescription List] Loading prescriptions for provider ID: $profileId');

      final repository = ref.read(prescriptionRepositoryProvider);
      final prescriptions = await repository.getProviderPrescriptions(profileId.toString());

      print('[Prescription List] Loaded ${prescriptions.length} prescriptions');

      setState(() {
        _prescriptions = prescriptions;
        _isLoading = false;
      });
    } catch (e) {
      print('[Prescription List] Error: $e');
      setState(() {
        _error = e.toString();
        _isLoading = false;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    return AppLayout(
      breadcrumbs: const [
        BreadcrumbItem(
          label: 'Pharmacy Dashboard',
          icon: Icons.local_pharmacy,
        ),
        BreadcrumbItem(
          label: 'Prescriptions',
          icon: Icons.receipt_long,
        ),
      ],
      child: SingleChildScrollView(
        padding: const EdgeInsets.all(16.0),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            // Header
            Row(
              children: [
                Icon(Icons.receipt_long, size: 32, color: Theme.of(context).primaryColor),
                const SizedBox(width: 16),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        _savedOnly ? 'Saved Prescriptions' : 'Scanned Prescriptions',
                        style: Theme.of(context).textTheme.headlineSmall,
                      ),
                      const SizedBox(height: 4),
                      Text(
                        '${_visiblePrescriptions.length} prescriptions found',
                        style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                              color: Colors.grey[600],
                            ),
                      ),
                    ],
                  ),
                ),
                _exporting
                    ? const Padding(
                        padding: EdgeInsets.all(12),
                        child: SizedBox(
                          width: 20,
                          height: 20,
                          child: CircularProgressIndicator(strokeWidth: 2),
                        ),
                      )
                    : PopupMenuButton<String>(
                        icon: const Icon(Icons.file_download_outlined),
                        tooltip: 'Export',
                        onSelected: _export,
                        itemBuilder: (context) => const [
                          PopupMenuItem(
                            value: 'excel',
                            child: ListTile(
                              leading: Icon(Icons.table_chart_outlined, color: Colors.green),
                              title: Text('Export to Excel'),
                              contentPadding: EdgeInsets.zero,
                            ),
                          ),
                          PopupMenuItem(
                            value: 'pdf',
                            child: ListTile(
                              leading: Icon(Icons.picture_as_pdf_outlined, color: Colors.red),
                              title: Text('Export to PDF'),
                              contentPadding: EdgeInsets.zero,
                            ),
                          ),
                        ],
                      ),
                IconButton(
                  icon: const Icon(Icons.refresh),
                  onPressed: _loadPrescriptions,
                  tooltip: 'Refresh',
                ),
              ],
            ),
            
            const SizedBox(height: 12),

            // Search by patient name
            TextField(
              controller: _searchController,
              onChanged: (value) => setState(() => _searchQuery = value),
              textCapitalization: TextCapitalization.words,
              decoration: InputDecoration(
                hintText: 'Patient, phone, doctor, clinic',
                prefixIcon: const Icon(Icons.search),
                suffixIcon: _searchQuery.isEmpty
                    ? null
                    : IconButton(
                        icon: const Icon(Icons.clear),
                        tooltip: 'Clear search',
                        onPressed: () {
                          _searchController.clear();
                          setState(() => _searchQuery = '');
                        },
                      ),
                border: const OutlineInputBorder(),
                isDense: true,
              ),
            ),

            const SizedBox(height: 12),

            // Saved / All filter
            Wrap(
              spacing: 8,
              children: [
                ChoiceChip(
                  label: const Text('Saved'),
                  selected: _savedOnly,
                  onSelected: (_) => setState(() => _savedOnly = true),
                ),
                ChoiceChip(
                  label: const Text('All scans'),
                  selected: !_savedOnly,
                  onSelected: (_) => setState(() => _savedOnly = false),
                ),
                InputChip(
                  avatar: const Icon(Icons.calendar_today, size: 18),
                  label: Text(_dateLabel),
                  selected: _dateRange != null,
                  showCheckmark: false,
                  onPressed: _pickDateFilter,
                  onDeleted: _dateRange == null ? null : () => _setDateFilter(null, 'All dates'),
                  deleteButtonTooltipMessage: 'Clear date filter',
                ),
                ActionChip(
                  avatar: Icon(
                    _newestFirst ? Icons.arrow_downward : Icons.arrow_upward,
                    size: 18,
                  ),
                  label: Text(_newestFirst ? 'Newest first' : 'Oldest first'),
                  tooltip: 'Sort by scan date',
                  onPressed: () => setState(() => _newestFirst = !_newestFirst),
                ),
              ],
            ),

            const SizedBox(height: 16),

            // Content
            if (_isLoading)
              const Center(
                child: Padding(
                  padding: EdgeInsets.all(32.0),
                  child: CircularProgressIndicator(),
                ),
              )
            else if (_error != null)
              Card(
                color: Colors.red[50],
                child: Padding(
                  padding: const EdgeInsets.all(16.0),
                  child: Column(
                    children: [
                      const Icon(Icons.error_outline, color: Colors.red, size: 48),
                      const SizedBox(height: 16),
                      Text(
                        'Error loading prescriptions',
                        style: Theme.of(context).textTheme.titleMedium,
                      ),
                      const SizedBox(height: 8),
                      Text(
                        _error!,
                        style: TextStyle(color: Colors.grey[700]),
                        textAlign: TextAlign.center,
                      ),
                      const SizedBox(height: 16),
                      ElevatedButton.icon(
                        onPressed: _loadPrescriptions,
                        icon: const Icon(Icons.refresh),
                        label: const Text('Retry'),
                      ),
                    ],
                  ),
                ),
              )
            else if (_visiblePrescriptions.isEmpty)
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(32.0),
                  child: Column(
                    children: [
                      Icon(Icons.info_outline, size: 64, color: Colors.blue[300]),
                      const SizedBox(height: 16),
                      Text(
                        _searchQuery.trim().isNotEmpty || _dateRange != null
                            ? 'No Matching Prescriptions'
                            : _savedOnly && _prescriptions.isNotEmpty
                                ? 'No Saved Prescriptions'
                                : 'No Prescriptions Yet',
                        style: Theme.of(context).textTheme.titleLarge,
                      ),
                      const SizedBox(height: 8),
                      Text(
                        _searchQuery.trim().isNotEmpty || _dateRange != null
                            ? _noMatchMessage()
                            : _savedOnly
                                ? 'Scan a prescription and tap Save to see it here'
                                : 'Scan a prescription to see it appear here',
                        style: TextStyle(color: Colors.grey[600]),
                        textAlign: TextAlign.center,
                      ),
                      const SizedBox(height: 16),
                      ElevatedButton.icon(
                        onPressed: () => context.go('/prescription/provider-scan'),
                        icon: const Icon(Icons.qr_code_scanner),
                        label: const Text('Scan Prescription'),
                      ),
                    ],
                  ),
                ),
              )
            else
              ListView.builder(
                shrinkWrap: true,
                physics: const NeverScrollableScrollPhysics(),
                itemCount: _visiblePrescriptions.length,
                itemBuilder: (context, index) {
                  final prescription = _visiblePrescriptions[index];
                  final medicineCount = prescription.medicineCount;
                  final patientName = prescription.patientName;
                  final doctorName = prescription.doctorName?.trim() ?? '';
                  final clinicName = prescription.clinicName?.trim() ?? '';
                  final isSaved = prescription.status.toLowerCase() == 'saved';
                  
                  return Card(
                    margin: const EdgeInsets.only(bottom: 12),
                    child: ListTile(
                      leading: CircleAvatar(
                        backgroundColor: Theme.of(context).primaryColor.withOpacity(0.1),
                        child: Icon(
                          Icons.receipt,
                          color: Theme.of(context).primaryColor,
                        ),
                      ),
                      title: Row(
                        children: [
                          Expanded(
                            child: Text(
                              patientName,
                              overflow: TextOverflow.ellipsis,
                            ),
                          ),
                          const SizedBox(width: 8),
                          _buildStatusChip(isSaved),
                        ],
                      ),
                      subtitle: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          const SizedBox(height: 4),
                          Text('Doctor: ${doctorName.isEmpty ? '-' : doctorName}'),
                          Text('Clinic: ${clinicName.isEmpty ? '-' : clinicName}'),
                          Text('Medicines: $medicineCount'),
                          Padding(
                            padding: const EdgeInsets.symmetric(vertical: 4),
                            child: Wrap(
                              spacing: 6,
                              runSpacing: 4,
                              children: [
                                ScanQualityBadge(prescription.ocrQuality),
                                if (prescription.scanCount > 1)
                                  ScanInfoChip('${prescription.scanCount} scans',
                                      icon: Icons.copy_all, color: Colors.amber),
                              ],
                            ),
                          ),
                          Text(
                            'Scanned: ${_formatDateTime(prescription.receivedAt)}',
                            style: TextStyle(
                              fontSize: 12,
                              color: Colors.grey[600],
                            ),
                          ),
                          if (prescription.patientPhone != null)
                            Text(
                              'Phone: ${prescription.patientPhone}',
                              style: TextStyle(
                                fontSize: 12,
                                color: Colors.grey[600],
                              ),
                            ),
                          if (!isSaved)
                            Padding(
                              padding: const EdgeInsets.only(top: 8),
                              child: OutlinedButton.icon(
                                onPressed: () => _showSaveSheet(prescription),
                                icon: const Icon(Icons.save_outlined, size: 18),
                                label: const Text('Review & Save'),
                                style: OutlinedButton.styleFrom(
                                  foregroundColor: Colors.green[700],
                                  side: BorderSide(color: Colors.green[400]!),
                                  visualDensity: VisualDensity.compact,
                                ),
                              ),
                            ),
                        ],
                      ),
                      trailing: const Icon(Icons.arrow_forward_ios, size: 16),
                      onTap: () => context.push('/prescription/view/${prescription.id}'),
                    ),
                  );
                },
              ),
          ],
        ),
      ),
    );
  }

  /// Lets the pharmacy confirm a scan that was never saved: same fields and
  /// endpoint as the review step on the scan screen.
  Future<void> _showSaveSheet(ProviderPrescriptionListItem prescription) async {
    final providerId = _providerId;
    if (providerId == null) return;

    String initial(String? value) {
      final v = value?.trim() ?? '';
      return v.toLowerCase() == 'unknown' ? '' : v;
    }

    final patientController = TextEditingController(text: initial(prescription.patientName));
    final doctorController = TextEditingController(text: initial(prescription.doctorName));
    final clinicController = TextEditingController(text: initial(prescription.clinicName));
    var isSaving = false;

    final saved = await showModalBottomSheet<bool>(
      context: context,
      isScrollControlled: true,
      builder: (sheetContext) => StatefulBuilder(
        builder: (sheetContext, setSheetState) {
          Future<void> save() async {
            setSheetState(() => isSaving = true);
            try {
              final response = await ApiClient().put(
                '/v1/prescription-scans/provider-scan/${prescription.id}/details',
                data: {
                  'providerId': providerId.toString(),
                  'patientName': patientController.text.trim(),
                  'doctorName': doctorController.text.trim(),
                  'clinicName': clinicController.text.trim(),
                },
              );
              if (response.statusCode != 200) {
                throw Exception('Failed to save: ${response.data}');
              }
              if (sheetContext.mounted) Navigator.of(sheetContext).pop(true);
            } catch (e) {
              setSheetState(() => isSaving = false);
              if (mounted) {
                ScaffoldMessenger.of(context).showSnackBar(
                  SnackBar(
                    content: Text('Failed to save prescription: $e'),
                    backgroundColor: Colors.red,
                  ),
                );
              }
            }
          }

          InputDecoration field(String label, IconData icon) => InputDecoration(
                labelText: label,
                prefixIcon: Icon(icon),
                border: const OutlineInputBorder(),
              );

          return Padding(
            padding: EdgeInsets.only(
              left: 16,
              right: 16,
              top: 16,
              bottom: MediaQuery.of(sheetContext).viewInsets.bottom + 16,
            ),
            child: SingleChildScrollView(
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Text(
                    'Check details and save',
                    style: Theme.of(sheetContext).textTheme.titleLarge,
                  ),
                  if (prescription.patientPhone != null) ...[
                    const SizedBox(height: 4),
                    Text(
                      'Patient phone: ${prescription.patientPhone}',
                      style: TextStyle(color: Colors.grey[600]),
                    ),
                  ],
                  const SizedBox(height: 16),
                  TextField(
                    controller: patientController,
                    enabled: !isSaving,
                    textCapitalization: TextCapitalization.words,
                    decoration: field('Patient Name', Icons.person),
                  ),
                  const SizedBox(height: 12),
                  TextField(
                    controller: doctorController,
                    enabled: !isSaving,
                    textCapitalization: TextCapitalization.words,
                    decoration: field('Doctor Name', Icons.medical_services),
                  ),
                  const SizedBox(height: 12),
                  TextField(
                    controller: clinicController,
                    enabled: !isSaving,
                    textCapitalization: TextCapitalization.words,
                    decoration: field('Clinic / Hospital', Icons.local_hospital),
                  ),
                  const SizedBox(height: 16),
                  Row(
                    children: [
                      Expanded(
                        child: OutlinedButton(
                          onPressed: isSaving ? null : () => Navigator.of(sheetContext).pop(false),
                          child: const Text('Cancel'),
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: ElevatedButton.icon(
                          onPressed: isSaving ? null : save,
                          icon: isSaving
                              ? const SizedBox(
                                  width: 18,
                                  height: 18,
                                  child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white),
                                )
                              : const Icon(Icons.save),
                          label: const Text('Save'),
                          style: ElevatedButton.styleFrom(
                            backgroundColor: Colors.green,
                            foregroundColor: Colors.white,
                          ),
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          );
        },
      ),
    );

    // The sheet is still animating closed when the future completes; free the
    // controllers once it is gone.
    Future.delayed(const Duration(milliseconds: 500), () {
      patientController.dispose();
      doctorController.dispose();
      clinicController.dispose();
    });

    if (saved == true && mounted) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Prescription saved'),
          backgroundColor: Colors.green,
        ),
      );
      await _loadPrescriptions();
    }
  }

  /// Exports exactly what the list shows now (search, Saved/All, date filter, sort).
  /// Plain-words description of the current filters, printed at the top of the PDF.
  String _filterSummary() {
    final parts = <String>[
      _savedOnly ? 'Saved only' : 'All scans',
      _dateRange == null ? 'All dates' : _dateLabel,
    ];
    final q = _searchQuery.trim();
    if (q.isNotEmpty) parts.add('Search: "$q"');
    parts.add(_newestFirst ? 'Newest first' : 'Oldest first');
    return parts.join(' - ');
  }

  Future<void> _export(String format) async {
    final items = _visiblePrescriptions;
    final messenger = ScaffoldMessenger.of(context);
    if (items.isEmpty) {
      messenger.showSnackBar(
        const SnackBar(content: Text('Nothing to export. Change the search or filters.')),
      );
      return;
    }
    setState(() => _exporting = true);
    try {
      final fileName = format == 'pdf'
          ? await exportPrescriptionsToPdf(items, filterSummary: _filterSummary())
          : await exportPrescriptionsToExcel(items);
      messenger.showSnackBar(
        SnackBar(content: Text('Exported ${items.length} prescriptions to $fileName')),
      );
    } catch (e) {
      messenger.showSnackBar(
        SnackBar(content: Text('Export failed: $e'), backgroundColor: Colors.red),
      );
    } finally {
      if (mounted) setState(() => _exporting = false);
    }
  }

  Widget _buildStatusChip(bool isSaved) {
    final color = isSaved ? Colors.green : Colors.orange;
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
      decoration: BoxDecoration(
        color: color.withOpacity(0.12),
        borderRadius: BorderRadius.circular(12),
      ),
      child: Text(
        isSaved ? 'Saved' : 'Not saved',
        style: TextStyle(
          fontSize: 11,
          fontWeight: FontWeight.w600,
          color: isSaved ? Colors.green[800] : Colors.orange[800],
        ),
      ),
    );
  }

  String _formatDate(String date) {
    try {
      final DateTime parsedDate = DateTime.parse(date);
      return '${parsedDate.day}/${parsedDate.month}/${parsedDate.year} ${parsedDate.hour}:${parsedDate.minute.toString().padLeft(2, '0')}';
    } catch (e) {
      return date;
    }
  }

  String _formatDateTime(DateTime value) {
    // The API sends UTC; show the phone's local time.
    final dateTime = value.toLocal();
    return '${dateTime.day}/${dateTime.month}/${dateTime.year} ${dateTime.hour}:${dateTime.minute.toString().padLeft(2, '0')}';
  }
}
