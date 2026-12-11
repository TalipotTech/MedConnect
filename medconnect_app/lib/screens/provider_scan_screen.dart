import 'dart:io';
import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:go_router/go_router.dart';
import 'dart:convert';
import '../core/network/api_client.dart';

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

  XFile? _selectedImage;
  bool _isUploading = false;
  Map<String, dynamic>? _scanResult;
  String _medicineForWhom = 'self'; // Default value

  @override
  void dispose() {
    _patientPhoneController.dispose();
    _patientNameController.dispose();
    _doctorNameController.dispose();
    _clinicNameController.dispose();
    super.dispose();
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
        });
        _showSuccess('Prescription scanned successfully!');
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
                        onChanged: (value) {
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
                                onPressed: () => _pickImage(ImageSource.camera),
                                icon: const Icon(Icons.camera_alt),
                                label: const Text('Retake'),
                              ),
                            ),
                            const SizedBox(width: 8),
                            Expanded(
                              child: OutlinedButton.icon(
                                onPressed: () => _pickImage(ImageSource.gallery),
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

              // Scan Result (the Scan button is pinned in bottomNavigationBar below)
              if (_scanResult != null) ...[
                const SizedBox(height: 16),
                Card(
                  key: _resultCardKey,
                  color: Colors.green.shade50,
                  child: Padding(
                    padding: const EdgeInsets.all(16),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Row(
                          children: [
                            Icon(Icons.check_circle, color: Colors.green),
                            const SizedBox(width: 8),
                            Text(
                              'Scan Successful!',
                              style: Theme.of(context).textTheme.titleLarge?.copyWith(
                                color: Colors.green.shade900,
                              ),
                            ),
                          ],
                        ),
                        const Divider(),
                        _buildResultItem('Prescription ID', _scanResult!['id']),
                        _buildResultItem('Doctor', _scanResult!['ocrData']['doctorName'] ?? 'Not detected'),
                        _buildResultItem('Patient', _scanResult!['ocrData']['patientName'] ?? 'Not detected'),
                        _buildResultItem('Medicines', '${(_scanResult!['medicines'] as List).length} detected'),
                        const SizedBox(height: 16),
                        // Expanded halves so both buttons fit on narrow phones
                        // (fixed 24px padding pushed "Scan Another" off the edge at 375px).
                        Row(
                          children: [
                            Expanded(
                              child: ElevatedButton.icon(
                                onPressed: () {
                                  // Navigate to scanned prescription view
                                  final prescriptionId = _scanResult!['id'];
                                  context.push('/prescription/view/$prescriptionId');
                                },
                                icon: const Icon(Icons.visibility),
                                label: const Text('View Details'),
                                style: ElevatedButton.styleFrom(
                                  padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 12),
                                ),
                              ),
                            ),
                            const SizedBox(width: 8),
                            Expanded(
                              child: OutlinedButton.icon(
                                onPressed: _resetForm,
                                icon: const Icon(Icons.add),
                                label: const Text('Scan Another'),
                                style: OutlinedButton.styleFrom(
                                  padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 12),
                                ),
                              ),
                            ),
                          ],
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
      // Pinned so the primary action is always fully on screen (it used to sit at the end of the
      // scroll view, cut off at the bottom edge); SafeArea keeps it above Android's nav bar.
      bottomNavigationBar: SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(16, 8, 16, 12),
          child: ElevatedButton.icon(
            onPressed: _isUploading ? null : _uploadPrescription,
            icon: _isUploading
                ? const SizedBox(
                    width: 20,
                    height: 20,
                    child: CircularProgressIndicator(
                      strokeWidth: 2,
                      color: Colors.white,
                    ),
                  )
                : const Icon(Icons.cloud_upload),
            label: Text(_isUploading ? 'Uploading...' : 'Scan Prescription'),
            style: ElevatedButton.styleFrom(
              padding: const EdgeInsets.all(16),
              backgroundColor: Theme.of(context).colorScheme.primary,
              foregroundColor: Colors.white,
            ),
          ),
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
