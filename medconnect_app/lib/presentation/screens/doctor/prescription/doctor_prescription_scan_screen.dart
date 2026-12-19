import 'dart:io';
import 'dart:typed_data';
import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:camera/camera.dart';
import 'package:image_picker/image_picker.dart';
import 'package:permission_handler/permission_handler.dart';
import 'package:go_router/go_router.dart';
import 'package:dio/dio.dart';
import '../../../../data/repositories/doctor/doctor_prescription_repository.dart';
import '../../../../core/network/api_client.dart';

/// Doctor-specific prescription scanning screen
/// Advanced scanning: OCR by the API's configured Gemini model (same as pharmacy).
/// Enhanced medicine information uses the API's configured advanced model.
class DoctorPrescriptionScanScreen extends ConsumerStatefulWidget {
  final int patientId;
  final int? consultationId;

  const DoctorPrescriptionScanScreen({
    super.key,
    required this.patientId,
    this.consultationId,
  });

  @override
  ConsumerState<DoctorPrescriptionScanScreen> createState() =>
      _DoctorPrescriptionScanScreenState();
}

class _DoctorPrescriptionScanScreenState
    extends ConsumerState<DoctorPrescriptionScanScreen> {
  final _formKey = GlobalKey<FormState>();
  final _patientPhoneController = TextEditingController();
  final _patientNameController = TextEditingController();
  final _doctorNameController = TextEditingController();
  final _clinicNameController = TextEditingController();
  
  CameraController? _cameraController;
  List<CameraDescription>? _cameras;
  bool _isInitializing = true;
  XFile? _capturedImage;
  Uint8List? _imageBytes;
  bool _isUploading = false;
  bool _isLoadingProfile = true;
  final ImagePicker _imagePicker = ImagePicker();
  String? _cameraError;
  Map<String, dynamic>? _scanResult;
  String _medicineForWhom = 'self';

  @override
  void initState() {
    super.initState();
    _loadDoctorProfile();
    _loadPatientData();
    _initializeCamera();
  }

  @override
  void dispose() {
    _cameraController?.dispose();
    _patientPhoneController.dispose();
    _patientNameController.dispose();
    _doctorNameController.dispose();
    _clinicNameController.dispose();
    super.dispose();
  }

  /// Load doctor profile and auto-fill doctor name and clinic name
  Future<void> _loadDoctorProfile() async {
    try {
      final apiClient = ApiClient();
      final response = await apiClient.get('/auth/profile');
      
      if (response.statusCode == 200 && response.data != null) {
        final profileDetails = response.data['profileDetails'];
        
        if (profileDetails != null) {
          setState(() {
            _doctorNameController.text = profileDetails['fullName'] ?? '';
            _clinicNameController.text = profileDetails['clinicName'] ?? '';
            _isLoadingProfile = false;
          });
          return;
        }
      }
      
      // If profile loading fails, just mark as loaded
      setState(() {
        _isLoadingProfile = false;
      });
    } catch (e) {
      print('Error loading doctor profile: $e');
      setState(() {
        _isLoadingProfile = false;
      });
    }
  }

  /// Load patient data and auto-fill patient name and phone
  Future<void> _loadPatientData() async {
    try {
      final apiClient = ApiClient();
      final response = await apiClient.get('/patients/${widget.patientId}');
      
      if (response.statusCode == 200 && response.data != null) {
        final patientData = response.data;
        
        setState(() {
          _patientNameController.text = patientData['fullName'] ?? '';
          _patientPhoneController.text = patientData['phone'] ?? '';
        });
      }
    } catch (e) {
      print('Error loading patient data: $e');
      // Don't show error to user, let them fill manually
    }
  }

  Future<void> _initializeCamera() async {
    try {
      setState(() {
        _isInitializing = true;
        _cameraError = null;
      });

      if (!kIsWeb) {
        final status = await Permission.camera.request();
        if (!status.isGranted) {
          setState(() {
            _isInitializing = false;
            _cameraError = 'Camera permission denied';
          });
          return;
        }
      }

      _cameras = await availableCameras();

      if (_cameras == null || _cameras!.isEmpty) {
        setState(() {
          _isInitializing = false;
          _cameraError = 'No cameras found on this device';
        });
        return;
      }

      _cameraController = CameraController(
        _cameras!.first,
        ResolutionPreset.high,
        enableAudio: false,
      );

      await _cameraController!.initialize();

      if (mounted) {
        setState(() {
          _isInitializing = false;
        });
      }
    } catch (e) {
      if (mounted) {
        setState(() {
          _isInitializing = false;
          _cameraError = 'Camera initialization failed: ${e.toString()}';
        });
      }
    }
  }

  Future<void> _pickFromGallery() async {
    try {
      final XFile? image = await _imagePicker.pickImage(
        source: ImageSource.gallery,
        imageQuality: 85,
        maxWidth: 1920,
      );
      if (image != null) {
        final bytes = await image.readAsBytes();
        setState(() {
          _capturedImage = image;
          _imageBytes = bytes;
        });
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Failed to pick image: $e')),
        );
      }
    }
  }

  Future<void> _captureImage() async {
    try {
      // On web or when camera is not available, use image picker
      if (kIsWeb || _cameraController == null || !_cameraController!.value.isInitialized) {
        await _pickFromGallery();
        return;
      }

      final XFile image = await _cameraController!.takePicture();
      final bytes = await image.readAsBytes();
      setState(() {
        _capturedImage = image;
        _imageBytes = bytes;
      });
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Failed to capture image: $e')),
        );
      }
    }
  }

  Future<void> _uploadPrescription() async {
    if (!_formKey.currentState!.validate()) return;
    if (_capturedImage == null) {
      _showError('Please capture or select a prescription image');
      return;
    }

    setState(() {
      _isUploading = true;
      _scanResult = null;
    });

    try {
      final apiClient = ApiClient();
      
      // Backend only accepts: patientId, consultationId (optional), and image
      // Other fields are not needed as doctor info is from JWT token
      final response = await apiClient.uploadFile(
        '/doctor/prescriptions/scan',
        _capturedImage!,
        'image',
        data: {
          'patientId': widget.patientId.toString(),
          if (widget.consultationId != null)
            'consultationId': widget.consultationId.toString(),
        },
      );

      if (mounted) {
        if (response.statusCode == 200) {
          final data = response.data;
          setState(() {
            _scanResult = data['data'];
            _isUploading = false;
          });
          _showSuccess('Prescription scanned successfully');
        } else {
          throw Exception('Failed to upload: ${response.data}');
        }
      }
    } on DioException catch (e) {
      if (mounted) {
        setState(() {
          _isUploading = false;
        });
        
        // Handle authentication errors
        if (e.response?.statusCode == 401) {
          final errorData = e.response?.data;
          String errorMessage = 'Session expired. Please log in again.';
          
          // Check for specific "Invalid refresh token" error
          if (errorData is Map && errorData['error']?.toString().contains('Invalid refresh token') == true) {
            errorMessage = 'Your session has expired. Redirecting to login...';
          }
          
          _showError(errorMessage);
          
          // Wait a moment for user to see the message, then navigate to login
          await Future.delayed(const Duration(seconds: 2));
          if (mounted) {
            context.go('/login');
          }
        } else {
          _showError('Upload failed: ${e.message ?? e.toString()}');
        }
      }
    } catch (e) {
      if (mounted) {
        setState(() {
          _isUploading = false;
        });
        _showError('Upload failed: ${e.toString()}');
      }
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

  void _retakeImage() {
    setState(() {
      _capturedImage = null;
      _imageBytes = null;
    });
  }

  void _resetForm() {
    setState(() {
      _capturedImage = null;
      _imageBytes = null;
      _scanResult = null;
      _patientPhoneController.clear();
      _patientNameController.clear();
      _medicineForWhom = 'self';
      // Don't clear doctor and clinic names as they're auto-filled
    });
  }

  @override
  Widget build(BuildContext context) {
    if (_isLoadingProfile) {
      return Scaffold(
        appBar: AppBar(
          title: const Text('Scan Prescription'),
          elevation: 0,
        ),
        body: const Center(
          child: CircularProgressIndicator(),
        ),
      );
    }

    return Scaffold(
      appBar: AppBar(
        title: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: const [
            Text('Scan Prescription'),
            Text(
              'Advanced scanning',
              style: TextStyle(fontSize: 12, fontWeight: FontWeight.normal),
            ),
          ],
        ),
        elevation: 0,
        backgroundColor: Theme.of(context).colorScheme.primary,
        foregroundColor: Colors.white,
      ),
      body: _scanResult != null
          ? _buildSuccessView()
          : SingleChildScrollView(
              padding: const EdgeInsets.all(16),
              child: Form(
                key: _formKey,
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    _buildPatientInfoCard(),
                    const SizedBox(height: 16),
                    _buildDoctorInfoCard(),
                    const SizedBox(height: 16),
                    _buildImageSelectionCard(),
                    const SizedBox(height: 16),
                    _buildUploadButton(),
                  ],
                ),
              ),
            ),
    );
  }

  Widget _buildPatientInfoCard() {
    return Card(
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
              decoration: InputDecoration(
                labelText: 'Patient Phone *',
                hintText: '10-digit mobile number',
                prefixIcon: const Icon(Icons.phone),
                border: const OutlineInputBorder(),
                suffixIcon: _patientPhoneController.text.isNotEmpty
                    ? const Tooltip(
                        message: 'Auto-filled from patient record',
                        child: Icon(Icons.info_outline, size: 18, color: Colors.grey),
                      )
                    : null,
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
              decoration: InputDecoration(
                labelText: 'Patient Name',
                hintText: 'Auto-filled from patient record',
                prefixIcon: const Icon(Icons.person),
                border: const OutlineInputBorder(),
                suffixIcon: _patientNameController.text.isNotEmpty
                    ? const Tooltip(
                        message: 'Auto-filled from patient record',
                        child: Icon(Icons.info_outline, size: 18, color: Colors.grey),
                      )
                    : null,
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
    );
  }

  Widget _buildDoctorInfoCard() {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Text(
                  'Doctor Information',
                  style: Theme.of(context).textTheme.titleLarge,
                ),
                const SizedBox(width: 8),
                const Tooltip(
                  message: 'Auto-filled from your profile',
                  child: Icon(Icons.info_outline, size: 18, color: Colors.grey),
                ),
              ],
            ),
            const SizedBox(height: 16),
            TextFormField(
              controller: _doctorNameController,
              decoration: const InputDecoration(
                labelText: 'Doctor Name',
                hintText: 'Auto-filled from profile',
                prefixIcon: Icon(Icons.medical_services),
                border: OutlineInputBorder(),
              ),
              textCapitalization: TextCapitalization.words,
            ),
            const SizedBox(height: 16),
            TextFormField(
              controller: _clinicNameController,
              decoration: const InputDecoration(
                labelText: 'Clinic Name',
                hintText: 'Auto-filled from profile',
                prefixIcon: Icon(Icons.local_hospital),
                border: OutlineInputBorder(),
              ),
              textCapitalization: TextCapitalization.words,
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildImageSelectionCard() {
    return Card(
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
            if (_capturedImage != null) ...[
              ClipRRect(
                borderRadius: BorderRadius.circular(8),
                child: _imageBytes != null
                    ? Image.memory(
                        _imageBytes!,
                        height: 300,
                        width: double.infinity,
                        fit: BoxFit.cover,
                      )
                    : Image.file(
                        File(_capturedImage!.path),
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
                      onPressed: _captureImage,
                      icon: const Icon(Icons.camera_alt),
                      label: const Text('Retake'),
                    ),
                  ),
                  const SizedBox(width: 8),
                  Expanded(
                    child: OutlinedButton.icon(
                      onPressed: _pickFromGallery,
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
                      onPressed: _captureImage,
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
                      onPressed: _pickFromGallery,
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
    );
  }

  Widget _buildUploadButton() {
    return ElevatedButton.icon(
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
      label: Text(_isUploading ? 'Scanning...' : 'Scan Prescription'),
      style: ElevatedButton.styleFrom(
        padding: const EdgeInsets.all(16),
        backgroundColor: Theme.of(context).colorScheme.primary,
        foregroundColor: Colors.white,
      ),
    );
  }

  Widget _buildSuccessView() {
    return SingleChildScrollView(
      padding: const EdgeInsets.all(16),
      child: Column(
        children: [
          Card(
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
                  _buildResultItem('Prescription ID', _scanResult!['mongoDocumentId'] ?? _scanResult!['id']?.toString() ?? 'N/A'),
                  _buildResultItem('Doctor', _scanResult!['ocrData']?['doctorInfo']?['name'] ?? _doctorNameController.text),
                  _buildResultItem('Patient', _scanResult!['ocrData']?['patientInfo']?['name'] ?? _patientNameController.text),
                  _buildResultItem('Medicines', '${(_scanResult!['medicines'] as List?)?.length ?? 0} detected'),
                  const SizedBox(height: 16),
                  Row(
                    mainAxisAlignment: MainAxisAlignment.spaceEvenly,
                    children: [
                      ElevatedButton.icon(
                        onPressed: () {
                          // Navigate to scanned prescription view
                          final prescriptionId = _scanResult!['mongoDocumentId'] ?? _scanResult!['id']?.toString();
                          if (prescriptionId != null) {
                            context.pushReplacement('/doctor-prescription-view/$prescriptionId');
                          }
                        },
                        icon: const Icon(Icons.visibility),
                        label: const Text('View Details'),
                        style: ElevatedButton.styleFrom(
                          padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 12),
                        ),
                      ),
                      OutlinedButton.icon(
                        onPressed: _resetForm,
                        icon: const Icon(Icons.add),
                        label: const Text('Scan Another'),
                        style: OutlinedButton.styleFrom(
                          padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 12),
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ),
        ],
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
