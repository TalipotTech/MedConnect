import 'dart:io';
import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'dart:convert';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../core/network/api_client.dart';
import '../core/providers/auth_provider.dart';

class PatientScanScreen extends ConsumerStatefulWidget {
  final int patientId;
  final String token;

  const PatientScanScreen({
    Key? key,
    required this.patientId,
    required this.token,
  }) : super(key: key);

  @override
  ConsumerState<PatientScanScreen> createState() => _PatientScanScreenState();
}

class _PatientScanScreenState extends ConsumerState<PatientScanScreen> {
  final ImagePicker _picker = ImagePicker();
  
  XFile? _selectedImage;
  bool _isUploading = false;
  Map<String, dynamic>? _scanResult;
  List<dynamic> _providers = [];
  Set<String> _selectedProviders = {};
  bool _showShareSection = false;
  
  // Will be fetched from auth state
  late int _actualPatientId;
  late String _actualToken;

  @override
  void initState() {
    super.initState();
    _loadAuthData();
    _loadNearbyProviders();
  }
  
  Future<void> _loadAuthData() async {
    // Get actual auth data from provider and storage
    final authState = ref.read(authStateProvider);
    final token = await ApiClient().getAccessToken();
    
    setState(() {
      _actualPatientId = authState.user?.id ?? widget.patientId;
      _actualToken = token ?? widget.token;
    });
  }

  Future<void> _loadNearbyProviders() async {
    try {
      // Mock providers for MVP - in production, fetch from API
      setState(() {
        _providers = [
          {'id': '1', 'name': 'Apollo Pharmacy - Jayanagar', 'type': 'Pharmacy', 'distance': '0.5 km'},
          {'id': '2', 'name': 'MedPlus - BTM Layout', 'type': 'Pharmacy', 'distance': '1.2 km'},
          {'id': '3', 'name': 'Diagnostic Center - Koramangala', 'type': 'Lab', 'distance': '2.1 km'},
        ];
      });
    } catch (e) {
      print('Failed to load providers: $e');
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
        '/v1/prescription-scans/patient-scan',
        _selectedImage!,
        'image',
      );

      if (response.statusCode == 200) {
        final data = response.data;
        setState(() {
          _scanResult = data['data'];
          _isUploading = false;
          _showShareSection = true;
        });
        _showSuccess('Prescription scanned successfully!');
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

  Future<void> _sharePrescription() async {
    if (_selectedProviders.isEmpty) {
      _showError('Please select at least one provider');
      return;
    }

    try {
      final apiClient = ApiClient();
      final response = await apiClient.post(
        '/v1/prescriptions/share',
        data: {
          'prescriptionId': _scanResult!['id'],
          'providerIds': _selectedProviders.toList(),
        },
      );

      if (response.statusCode == 200) {
        _showSuccess('Prescription shared successfully!');
        setState(() {
          _showShareSection = false;
          _selectedProviders.clear();
        });
      } else {
        throw Exception('Failed to share');
      }
    } catch (e) {
      _showError('Failed to share prescription: $e');
    }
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
      _showShareSection = false;
      _selectedProviders.clear();
    });
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('My Prescription'),
        backgroundColor: Theme.of(context).colorScheme.primary,
        foregroundColor: Colors.white,
        actions: [
          IconButton(
            icon: const Icon(Icons.history),
            onPressed: () {
              // Navigate to prescription history
            },
          ),
        ],
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            // Instructions Card
            Card(
              color: Colors.blue.shade50,
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      children: [
                        Icon(Icons.info_outline, color: Colors.blue.shade700),
                        const SizedBox(width: 8),
                        Text(
                          'Upload Your Prescription',
                          style: TextStyle(
                            fontWeight: FontWeight.bold,
                            color: Colors.blue.shade900,
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 8),
                    Text(
                      '• Take a clear photo of your prescription\n'
                      '• Ensure all text is visible and readable\n'
                      '• Share with nearby pharmacies/labs',
                      style: TextStyle(color: Colors.blue.shade900),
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
                  children: [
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
                      Icon(Icons.upload_file, size: 80, color: Colors.grey),
                      const SizedBox(height: 16),
                      Text(
                        'Upload Prescription',
                        style: Theme.of(context).textTheme.titleLarge,
                      ),
                      const SizedBox(height: 24),
                      ElevatedButton.icon(
                        onPressed: () => _pickImage(ImageSource.camera),
                        icon: const Icon(Icons.camera_alt),
                        label: const Text('Take Photo'),
                        style: ElevatedButton.styleFrom(
                          padding: const EdgeInsets.symmetric(
                            horizontal: 32,
                            vertical: 16,
                          ),
                        ),
                      ),
                      const SizedBox(height: 12),
                      OutlinedButton.icon(
                        onPressed: () => _pickImage(ImageSource.gallery),
                        icon: const Icon(Icons.photo_library),
                        label: const Text('Choose from Gallery'),
                        style: OutlinedButton.styleFrom(
                          padding: const EdgeInsets.symmetric(
                            horizontal: 32,
                            vertical: 16,
                          ),
                        ),
                      ),
                    ],
                  ],
                ),
              ),
            ),

            if (_selectedImage != null && _scanResult == null) ...[
              const SizedBox(height: 16),
              ElevatedButton.icon(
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
                label: Text(_isUploading ? 'Analyzing...' : 'Upload & Analyze'),
                style: ElevatedButton.styleFrom(
                  padding: const EdgeInsets.all(16),
                  backgroundColor: Theme.of(context).colorScheme.primary,
                  foregroundColor: Colors.white,
                ),
              ),
            ],

            // Scan Result
            if (_scanResult != null) ...[
              const SizedBox(height: 24),
              Card(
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
                            'Analysis Complete',
                            style: Theme.of(context).textTheme.titleLarge,
                          ),
                        ],
                      ),
                      const Divider(),
                      _buildResultItem('Doctor', _scanResult!['ocrData']['doctorName'] ?? 'Not detected'),
                      _buildResultItem('Date', _scanResult!['ocrData']['prescriptionDate']?.toString().substring(0, 10) ?? 'Not detected'),
                      _buildResultItem('Diagnosis', _scanResult!['ocrData']['diagnosis'] ?? 'Not specified'),
                      const SizedBox(height: 8),
                      Text(
                        'Medicines (${(_scanResult!['medicines'] as List).length}):',
                        style: const TextStyle(fontWeight: FontWeight.bold),
                      ),
                      ...(_scanResult!['medicines'] as List).map((med) =>
                        Padding(
                          padding: const EdgeInsets.symmetric(vertical: 4),
                          child: Row(
                            children: [
                              const Icon(Icons.medical_services, size: 16),
                              const SizedBox(width: 8),
                              Expanded(
                                child: Text('${med['name']} ${med['dosage'] ?? ''}'),
                              ),
                              if (med['aiEnriched'])
                                const Chip(
                                  label: Text('AI Enhanced', style: TextStyle(fontSize: 10)),
                                  backgroundColor: Colors.green,
                                  padding: EdgeInsets.zero,
                                ),
                            ],
                          ),
                        ),
                      ).toList(),
                    ],
                  ),
                ),
              ),
            ],

            // Share Section
            if (_showShareSection) ...[
              const SizedBox(height: 24),
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        'Share with Pharmacies/Labs',
                        style: Theme.of(context).textTheme.titleLarge,
                      ),
                      const SizedBox(height: 16),
                      ..._providers.map((provider) =>
                        CheckboxListTile(
                          title: Text(provider['name']),
                          subtitle: Text('${provider['type']} • ${provider['distance']}'),
                          value: _selectedProviders.contains(provider['id']),
                          onChanged: (bool? value) {
                            setState(() {
                              if (value == true) {
                                _selectedProviders.add(provider['id']);
                              } else {
                                _selectedProviders.remove(provider['id']);
                              }
                            });
                          },
                        ),
                      ).toList(),
                      const SizedBox(height: 16),
                      Row(
                        children: [
                          Expanded(
                            child: OutlinedButton(
                              onPressed: () {
                                setState(() {
                                  _showShareSection = false;
                                });
                              },
                              child: const Text('Skip for Now'),
                            ),
                          ),
                          const SizedBox(width: 8),
                          Expanded(
                            child: ElevatedButton.icon(
                              onPressed: _selectedProviders.isEmpty ? null : _sharePrescription,
                              icon: const Icon(Icons.share),
                              label: const Text('Share'),
                            ),
                          ),
                        ],
                      ),
                    ],
                  ),
                ),
              ),
            ],

            if (_scanResult != null && !_showShareSection) ...[
              const SizedBox(height: 16),
              Row(
                children: [
                  Expanded(
                    child: ElevatedButton.icon(
                      onPressed: _resetForm,
                      icon: const Icon(Icons.add),
                      label: const Text('Upload Another'),
                    ),
                  ),
                  const SizedBox(width: 8),
                  Expanded(
                    child: ElevatedButton.icon(
                      onPressed: () {
                        setState(() {
                          _showShareSection = true;
                        });
                      },
                      icon: const Icon(Icons.share),
                      label: const Text('Share'),
                    ),
                  ),
                ],
              ),
            ],
          ],
        ),
      ),
    );
  }

  Widget _buildResultItem(String label, String value) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 4),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          SizedBox(
            width: 100,
            child: Text(label, style: const TextStyle(fontWeight: FontWeight.w500)),
          ),
          Expanded(
            child: Text(
              value,
              style: TextStyle(color: Colors.grey[700]),
            ),
          ),
        ],
      ),
    );
  }
}
