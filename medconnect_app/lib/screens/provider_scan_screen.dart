import 'dart:io';
import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:go_router/go_router.dart';
import 'dart:convert';
import '../core/network/api_client.dart';
import '../data/models/prescription_models.dart';

class ProviderScanScreen extends StatefulWidget {
  final String providerId;
  final String providerName;

  const ProviderScanScreen({
    Key? key,
    required this.providerId,
    required this.providerName,
  }) : super(key: key);

  @override
  State<ProviderScanScreen> createState() => _ProviderScanScreenState();
}

class _ProviderScanScreenState extends State<ProviderScanScreen> {
  final _formKey = GlobalKey<FormState>();
  final _patientPhoneController = TextEditingController();
  final _patientNameController = TextEditingController();
  final _doctorNameController = TextEditingController();
  final _clinicNameController = TextEditingController();
  final ImagePicker _picker = ImagePicker();
  // Lets us scroll the success card into view once it renders below the form.
  final _resultCardKey = GlobalKey();

  // Review step: after a scan the pharmacist checks the details (typed, else read from the image)
  // and saves them. The scan already created the record as "Created"; Save marks it "Saved".
  final _reviewPatientNameController = TextEditingController();
  final _reviewDoctorNameController = TextEditingController();
  final _reviewClinicNameController = TextEditingController();

  XFile? _selectedImage;
  bool _isUploading = false;
  bool _isSaving = false;
  bool _isSaved = false;
  Map<String, dynamic>? _scanResult;
  String _medicineForWhom = 'self'; // Default value

  bool get _isScanned => _scanResult != null;

  /// Vitals read from the prescription, e.g. "BP 140/90 mmHg", or null when none were written.
  String? get _scanVitals {
    final raw = (_scanResult?['ocrData'] as Map?)?['vitals'];
    if (raw is! Map) return null;
    final entries = PrescriptionVitals.fromJson(Map<String, dynamic>.from(raw)).entries;
    return entries.isEmpty ? null : entries.map((e) => '${e.key} ${e.value}').join(' · ');
  }

  @override
  void dispose() {
    _patientPhoneController.dispose();
    _patientNameController.dispose();
    _doctorNameController.dispose();
    _clinicNameController.dispose();
    _reviewPatientNameController.dispose();
    _reviewDoctorNameController.dispose();
    _reviewClinicNameController.dispose();
    super.dispose();
  }

  /// Fill the review fields from what the API stored (typed values win, else read from the image).
  void _prefillReview(Map<String, dynamic> data) {
    final details = data['providerDetails'] as Map<String, dynamic>?;
    final patientName = (details?['patientName'] ?? _patientNameController.text).toString();
    // "Unknown" is the API's placeholder for a patient record created without a name.
    _reviewPatientNameController.text = patientName == 'Unknown' ? '' : patientName;
    _reviewDoctorNameController.text = (details?['doctorName'] ?? '').toString();
    // The API already applied "typed, else readable OCR value" (placeholders dropped) — use it as-is.
    _reviewClinicNameController.text = (details?['clinicName'] ?? '').toString();
  }

  Future<void> _saveDetails() async {
    final id = _scanResult?['id'];
    if (id == null) return;
    setState(() => _isSaving = true);
    try {
      final response = await ApiClient().put(
        '/v1/prescription-scans/provider-scan/$id/details',
        data: {
          'providerId': widget.providerId,
          'patientName': _reviewPatientNameController.text.trim(),
          'doctorName': _reviewDoctorNameController.text.trim(),
          'clinicName': _reviewClinicNameController.text.trim(),
          'medicineForWhom': _medicineForWhom,
        },
      );
      if (response.statusCode == 200) {
        setState(() {
          _isSaving = false;
          _isSaved = true;
        });
        _showSuccess('Prescription saved');
      } else {
        throw Exception('Failed to save: ${response.data}');
      }
    } catch (e) {
      setState(() => _isSaving = false);
      _showError('Failed to save prescription: $e');
    }
  }

  Future<void> _pickImage(ImageSource source) async {
    try {
      final XFile? image = await _picker.pickImage(
        source: source,
        imageQuality: 85,
        maxWidth: 1920,
      );

      if (image != null) {
        setState(() {
          _selectedImage = image;
        });
      }
    } catch (e) {
      _showError('Failed to pick image: $e');
    }
  }

  Future<void> _uploadPrescription() async {
    if (!_formKey.currentState!.validate()) return;
    if (_selectedImage == null) {
      _showError('Please select a prescription image');
      return;
    }

    setState(() {
      _isUploading = true;
      _scanResult = null;
    });

    try {
      final apiClient = ApiClient();
      final response = await apiClient.uploadFile(
        '/v1/prescription-scans/provider-scan',
        _selectedImage!,
        'image',
        data: {
          'providerId': widget.providerId,
          'patientPhone': _patientPhoneController.text,
          if (_patientNameController.text.isNotEmpty)
            'patientName': _patientNameController.text,
          if (_doctorNameController.text.isNotEmpty)
            'doctorName': _doctorNameController.text,
          if (_clinicNameController.text.isNotEmpty)
            'clinicName': _clinicNameController.text,
          'medicineForWhom': _medicineForWhom,
        },
      );

      if (response.statusCode == 200) {
        final data = response.data;
        setState(() {
          _scanResult = data['data'];
          _isUploading = false;
          _isSaved = false;
          _prefillReview(_scanResult!);
        });
        _showSuccess('Scanned — check the details and tap Save');
        _scrollToResult();
      } else {
        throw Exception('Failed to upload: ${response.data}');
      }
    } catch (e) {
      setState(() {
        _isUploading = false;
      });
      _showError('Failed to upload prescription: $e');
    }
  }

  /// The result card is added below the image card, usually off-screen; bring it into view
  /// after the frame that builds it.
  void _scrollToResult() {
    WidgetsBinding.instance.addPostFrameCallback((_) {
      final cardContext = _resultCardKey.currentContext;
      if (cardContext == null) return;
      Scrollable.ensureVisible(
        cardContext,
        duration: const Duration(milliseconds: 400),
        curve: Curves.easeOut,
        alignment: 1.0, // card's bottom edge at the bottom of the viewport
      );
    });
  }

  void _showError(String message) {
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(content: Text(message), backgroundColor: Colors.red),
    );
  }

  void _showSuccess(String message) {
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(content: Text(message), backgroundColor: Colors.green),
    );
  }

  void _resetForm() {
    setState(() {
      _selectedImage = null;
      _scanResult = null;
      _isSaved = false;
      _reviewPatientNameController.clear();
      _reviewDoctorNameController.clear();
      _reviewClinicNameController.clear();
      _patientPhoneController.clear();
      _patientNameController.clear();
      _doctorNameController.clear();
      _clinicNameController.clear();
      _medicineForWhom = 'self';
    });
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text('Scan Prescription', style: TextStyle(fontSize: 18)),
            Text(widget.providerName, style: TextStyle(fontSize: 12, fontWeight: FontWeight.normal)),
          ],
        ),
        backgroundColor: Theme.of(context).colorScheme.primary,
        foregroundColor: Colors.white,
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Form(
          key: _formKey,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              // Patient Information Card
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        'Patient Information',
                        style: Theme.of(context).textTheme.titleLarge,
                      ),
                      const SizedBox(height: 16),
                      TextFormField(
                        controller: _patientPhoneController,
                        enabled: !_isScanned, // after a scan, edit in the review card
                        decoration: const InputDecoration(
                          labelText: 'Patient Phone *',
                          hintText: '10-digit mobile number',
                          prefixIcon: Icon(Icons.phone),
                          border: OutlineInputBorder(),
                        ),
                        keyboardType: TextInputType.phone,
                        validator: (value) {
                          if (value == null || value.isEmpty) {
                            return 'Please enter patient phone number';
                          }
                          if (value.length != 10) {
                            return 'Phone number must be 10 digits';
                          }
                          return null;
                        },
                      ),
                      const SizedBox(height: 16),
                      TextFormField(
                        controller: _patientNameController,
                        enabled: !_isScanned, // after a scan, edit in the review card
                        decoration: const InputDecoration(
                          labelText: 'Patient Name (Optional)',
                          hintText: 'Full name',
                          prefixIcon: Icon(Icons.person),
                          border: OutlineInputBorder(),
                        ),
                        textCapitalization: TextCapitalization.words,
                      ),
                      const SizedBox(height: 16),
                      TextFormField(
                        controller: _doctorNameController,
                        enabled: !_isScanned, // after a scan, edit in the review card
                        decoration: const InputDecoration(
                          labelText: 'Doctor Name (Optional)',
                          hintText: 'Prescribing doctor',
                          prefixIcon: Icon(Icons.medical_services),
                          border: OutlineInputBorder(),
                        ),
                        textCapitalization: TextCapitalization.words,
                      ),
                      const SizedBox(height: 16),
                      TextFormField(
                        controller: _clinicNameController,
                        enabled: !_isScanned, // after a scan, edit in the review card
                        decoration: const InputDecoration(
                          labelText: 'Clinic Name (Optional)',
                          hintText: 'Clinic or hospital',
                          prefixIcon: Icon(Icons.local_hospital),
                          border: OutlineInputBorder(),
                        ),
                        textCapitalization: TextCapitalization.words,
                      ),
                      const SizedBox(height: 16),
                      DropdownButtonFormField<String>(
                        value: _medicineForWhom,
                        decoration: const InputDecoration(
                          labelText: 'Medicine For',
                          prefixIcon: Icon(Icons.person_outline),
                          border: OutlineInputBorder(),
                        ),
                        items: const [
                          DropdownMenuItem(value: 'self', child: Text('Self')),
                          DropdownMenuItem(value: 'others', child: Text('Others')),
                        ],
                        onChanged: _isSaved
                            ? null
                            : (value) {
                                setState(() {
                                  _medicineForWhom = value ?? 'self';
                                });
                              },
                      ),
                    ],
                  ),
                ),
              ),

              const SizedBox(height: 16),

              // Image Selection Card
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        'Prescription Image',
                        style: Theme.of(context).textTheme.titleLarge,
                      ),
                      const SizedBox(height: 16),
                      if (_selectedImage != null) ...[
                        ClipRRect(
                          borderRadius: BorderRadius.circular(8),
                          child: kIsWeb
                              ? Image.network(
                                  _selectedImage!.path,
                                  height: 300,
                                  width: double.infinity,
                                  fit: BoxFit.cover,
                                )
                              : Image.file(
                                  File(_selectedImage!.path),
                                  height: 300,
                                  width: double.infinity,
                                  fit: BoxFit.cover,
                                ),
                        ),
                        const SizedBox(height: 16),
                        Row(
                          children: [
                            Expanded(
                              child: OutlinedButton.icon(
                                onPressed: _isScanned ? null : () => _pickImage(ImageSource.camera),
                                icon: const Icon(Icons.camera_alt),
                                label: const Text('Retake'),
                              ),
                            ),
                            const SizedBox(width: 8),
                            Expanded(
                              child: OutlinedButton.icon(
                                onPressed: _isScanned ? null : () => _pickImage(ImageSource.gallery),
                                icon: const Icon(Icons.photo_library),
                                label: const Text('Change'),
                              ),
                            ),
                          ],
                        ),
                      ] else ...[
                        Container(
                          height: 200,
                          decoration: BoxDecoration(
                            border: Border.all(color: Colors.grey),
                            borderRadius: BorderRadius.circular(8),
                          ),
                          child: Center(
                            child: Column(
                              mainAxisAlignment: MainAxisAlignment.center,
                              children: [
                                Icon(Icons.image, size: 64, color: Colors.grey),
                                const SizedBox(height: 16),
                                Text(
                                  'No image selected',
                                  style: TextStyle(color: Colors.grey[600]),
                                ),
                              ],
                            ),
                          ),
                        ),
                        const SizedBox(height: 16),
                        Row(
                          children: [
                            Expanded(
                              child: ElevatedButton.icon(
                                onPressed: () => _pickImage(ImageSource.camera),
                                icon: const Icon(Icons.camera_alt),
                                label: const Text('Take Photo'),
                                style: ElevatedButton.styleFrom(
                                  padding: const EdgeInsets.all(16),
                                ),
                              ),
                            ),
                            const SizedBox(width: 8),
                            Expanded(
                              child: ElevatedButton.icon(
                                onPressed: () => _pickImage(ImageSource.gallery),
                                icon: const Icon(Icons.photo_library),
                                label: const Text('From Gallery'),
                                style: ElevatedButton.styleFrom(
                                  padding: const EdgeInsets.all(16),
                                ),
                              ),
                            ),
                          ],
                        ),
                      ],
                    ],
                  ),
                ),
              ),

              // Review & save card (the primary action is pinned in bottomNavigationBar below)
              if (_scanResult != null) ...[
                const SizedBox(height: 16),
                Card(
                  key: _resultCardKey,
                  color: _isSaved ? Colors.green.shade50 : Colors.blue.shade50,
                  child: Padding(
                    padding: const EdgeInsets.all(16),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: [
                        Row(
                          children: [
                            Icon(
                              _isSaved ? Icons.check_circle : Icons.fact_check,
                              color: _isSaved ? Colors.green : Colors.blue,
                            ),
                            const SizedBox(width: 8),
                            Expanded(
                              child: Text(
                                _isSaved ? 'Prescription Saved' : 'Check details and save',
                                style: Theme.of(context).textTheme.titleLarge?.copyWith(
                                  color: _isSaved ? Colors.green.shade900 : Colors.blue.shade900,
                                ),
                              ),
                            ),
                          ],
                        ),
                        if (!_isSaved)
                          Padding(
                            padding: const EdgeInsets.only(top: 4),
                            child: Text(
                              'Filled in from the prescription where readable. Correct anything wrong, then tap Save.',
                              style: TextStyle(color: Colors.grey[700], fontSize: 13),
                            ),
                          ),
                        const Divider(height: 24),
                        _buildReviewField(_reviewPatientNameController, 'Patient Name', Icons.person),
                        _buildReviewField(_reviewDoctorNameController, 'Doctor Name', Icons.medical_services),
                        _buildReviewField(_reviewClinicNameController, 'Clinic / Hospital', Icons.local_hospital),
                        _buildResultItem('Patient Phone', _patientPhoneController.text),
                        if (_scanVitals != null) _buildResultItem('Vitals', _scanVitals!),
                        _buildResultItem('Medicines', '${(_scanResult!['medicines'] as List).length} detected'),
                        const SizedBox(height: 12),
                        OutlinedButton.icon(
                          onPressed: () {
                            // Navigate to scanned prescription view
                            final prescriptionId = _scanResult!['id'];
                            context.push('/prescription/view/$prescriptionId');
                          },
                          icon: const Icon(Icons.visibility),
                          label: const Text('View Details'),
                          style: OutlinedButton.styleFrom(
                            padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 12),
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
              ],
            ],
          ),
        ),
      ),
      // Pinned so the primary action is always fully on screen; SafeArea keeps it above Android's
      // nav bar. One button walks the flow: Scan Prescription -> Save Prescription -> Scan Another.
      bottomNavigationBar: SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(16, 8, 16, 12),
          child: _buildPrimaryAction(),
        ),
      ),
    );
  }

  Widget _buildPrimaryAction() {
    final busy = _isUploading || _isSaving;
    final String label;
    final IconData icon;
    final VoidCallback? onPressed;
    if (!_isScanned) {
      label = _isUploading ? 'Scanning...' : 'Scan Prescription';
      icon = Icons.cloud_upload;
      onPressed = busy ? null : _uploadPrescription;
    } else if (!_isSaved) {
      label = _isSaving ? 'Saving...' : 'Save Prescription';
      icon = Icons.save;
      onPressed = busy ? null : _saveDetails;
    } else {
      label = 'Scan Another';
      icon = Icons.add_a_photo;
      onPressed = _resetForm;
    }
    return ElevatedButton.icon(
      onPressed: onPressed,
      icon: busy
          ? const SizedBox(
              width: 20,
              height: 20,
              child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white),
            )
          : Icon(icon),
      label: Text(label),
      style: ElevatedButton.styleFrom(
        padding: const EdgeInsets.all(16),
        backgroundColor: _isScanned && !_isSaved
            ? Colors.green.shade700
            : Theme.of(context).colorScheme.primary,
        foregroundColor: Colors.white,
      ),
    );
  }

  Widget _buildReviewField(TextEditingController controller, String label, IconData icon) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: TextField(
        controller: controller,
        enabled: !_isSaved && !_isSaving,
        textCapitalization: TextCapitalization.words,
        decoration: InputDecoration(
          labelText: label,
          hintText: 'Not found on prescription',
          prefixIcon: Icon(icon),
          border: const OutlineInputBorder(),
          filled: true,
          fillColor: Colors.white,
          isDense: true,
        ),
      ),
    );
  }

  Widget _buildResultItem(String label, String value) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 4),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          Text(label, style: const TextStyle(fontWeight: FontWeight.w500)),
          Flexible(
            child: Text(
              value,
              textAlign: TextAlign.right,
              style: TextStyle(color: Colors.grey[700]),
            ),
          ),
        ],
      ),
    );
  }
}
