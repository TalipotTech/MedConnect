import 'dart:io';
import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:camera/camera.dart';
import 'package:go_router/go_router.dart';
import 'package:image_picker/image_picker.dart';
import 'package:permission_handler/permission_handler.dart';
import '../../data/repositories/consultation_repository.dart';
import '../widgets/app_layout.dart';
import '../widgets/breadcrumbs.dart';

class ConsultationCaptureScreen extends ConsumerStatefulWidget {
  final int patientId;

  const ConsultationCaptureScreen({
    super.key,
    required this.patientId,
  });

  @override
  ConsumerState<ConsultationCaptureScreen> createState() =>
      _ConsultationCaptureScreenState();
}

class _ConsultationCaptureScreenState
    extends ConsumerState<ConsultationCaptureScreen> {
  CameraController? _cameraController;
  List<CameraDescription>? _cameras;
  bool _isInitializing = true;
  bool _isUploading = false;
  XFile? _capturedImage;
  final ImagePicker _imagePicker = ImagePicker();
  String? _cameraError;

  @override
  void initState() {
    super.initState();
    _initializeCamera();
  }

  @override
  void dispose() {
    _cameraController?.dispose();
    super.dispose();
  }

  Future<void> _initializeCamera() async {
    try {
      setState(() {
        _isInitializing = true;
        _cameraError = null;
      });

      // For web, camera permission is handled by browser
      if (!kIsWeb) {
        // Request camera permission for mobile
        final status = await Permission.camera.request();
        if (!status.isGranted) {
          setState(() {
            _isInitializing = false;
            _cameraError = 'Camera permission denied';
          });
          return;
        }
      }

      // Get available cameras
      _cameras = await availableCameras();
      
      if (_cameras == null || _cameras!.isEmpty) {
        setState(() {
          _isInitializing = false;
          _cameraError = 'No cameras found on this device';
        });
        return;
      }

      // Initialize camera controller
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
      );
      if (image != null) {
        setState(() {
          _capturedImage = image;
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
      final XFile image = await _cameraController!.takePicture();
      setState(() {
        _capturedImage = image;
      });
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Failed to capture image: $e')),
        );
      }
    }
  }

  Future<void> _uploadImage() async {
    if (_capturedImage == null) return;

    setState(() {
      _isUploading = true;
    });

    try {
      final consultationRepo = ref.read(consultationRepositoryProvider);
      final result = await consultationRepo.uploadConsultation(
        patientId: widget.patientId,
        imageFile: _capturedImage!,
      );

      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Consultation uploaded successfully!'),
            backgroundColor: Colors.green,
            duration: Duration(seconds: 2),
          ),
        );
        
        // Navigate back to dashboard after success
        context.go('/dashboard');
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text('Upload failed: ${e.toString()}'),
            backgroundColor: Colors.red,
            duration: const Duration(seconds: 5),
          ),
        );
        
        // Don't navigate away on error, allow retry
        setState(() {
          _isUploading = false;
        });
      }
    } finally {
      if (mounted && _isUploading) {
        setState(() {
          _isUploading = false;
        });
      }
    }
  }

  void _retakeImage() {
    setState(() {
      _capturedImage = null;
    });
  }

  @override
  Widget build(BuildContext context) {
    return AppLayout(
      breadcrumbs: [
        const BreadcrumbItem(
          label: 'Dashboard',
          route: '/dashboard',
          icon: Icons.dashboard,
        ),
        const BreadcrumbItem(
          label: 'Select Patient',
          route: '/patient/select',
          icon: Icons.person_search,
        ),
        const BreadcrumbItem(
          label: 'Capture Consultation',
          icon: Icons.camera_alt,
        ),
      ],
      child: _capturedImage != null 
          ? _buildPreviewView()
          : _buildCaptureView(),
    );
  }

  Widget _buildCaptureView() {
    if (_isInitializing) {
      return const Center(
        child: CircularProgressIndicator(),
      );
    }

    if (_cameraError != null || _cameraController == null || !_cameraController!.value.isInitialized) {
      return Center(
        child: Padding(
          padding: const EdgeInsets.all(24.0),
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              const Icon(
                Icons.camera_alt_outlined,
                size: 80,
                color: Colors.grey,
              ),
              const SizedBox(height: 24),
              Text(
                _cameraError ?? 'Camera not available',
                style: const TextStyle(
                  fontSize: 16,
                  fontWeight: FontWeight.w500,
                ),
                textAlign: TextAlign.center,
              ),
              const SizedBox(height: 32),
              
              // Option buttons
              ElevatedButton.icon(
                onPressed: _pickFromGallery,
                icon: const Icon(Icons.photo_library),
                label: const Text('Choose from Gallery'),
                style: ElevatedButton.styleFrom(
                  padding: const EdgeInsets.symmetric(horizontal: 32, vertical: 16),
                ),
              ),
              
              if (_cameraError != null) ...[
                const SizedBox(height: 16),
                TextButton.icon(
                  onPressed: _initializeCamera,
                  icon: const Icon(Icons.refresh),
                  label: const Text('Retry Camera'),
                ),
              ],
            ],
          ),
        ),
      );
    }

    return Stack(
      children: [
        SizedBox.expand(
          child: CameraPreview(_cameraController!),
        ),
        Positioned(
          bottom: 0,
          left: 0,
          right: 0,
          child: Container(
            padding: const EdgeInsets.all(24.0),
            decoration: BoxDecoration(
              gradient: LinearGradient(
                begin: Alignment.bottomCenter,
                end: Alignment.topCenter,
                colors: [
                  Colors.black.withOpacity(0.7),
                  Colors.transparent,
                ],
              ),
            ),
            child: Row(
              mainAxisAlignment: MainAxisAlignment.spaceEvenly,
              children: [
                IconButton(
                  onPressed: _pickFromGallery,
                  icon: const Icon(Icons.photo_library, color: Colors.white, size: 32),
                  tooltip: 'Gallery',
                ),
                FloatingActionButton.large(
                  onPressed: _captureImage,
                  backgroundColor: Colors.white,
                  child: const Icon(Icons.camera, size: 32, color: Colors.black),
                ),
                const SizedBox(width: 48), // Spacer for symmetry
              ],
            ),
          ),
        ),
      ],
    );
  }

  Widget _buildPreviewView() {
    return Stack(
      children: [
        SizedBox.expand(
          child: kIsWeb
              ? Image.network(
                  _capturedImage!.path,
                  fit: BoxFit.contain,
                )
              : Image.file(
                  File(_capturedImage!.path),
                  fit: BoxFit.contain,
                ),
        ),
        if (_isUploading)
          Container(
            color: Colors.black54,
            child: const Center(
              child: Column(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  CircularProgressIndicator(color: Colors.white),
                  SizedBox(height: 16),
                  Text(
                    'Processing with Gemini OCR...',
                    style: TextStyle(color: Colors.white, fontSize: 16),
                  ),
                ],
              ),
            ),
          ),
        if (!_isUploading)
          Positioned(
            bottom: 0,
            left: 0,
            right: 0,
            child: Container(
              padding: const EdgeInsets.all(24.0),
              decoration: BoxDecoration(
                gradient: LinearGradient(
                  begin: Alignment.bottomCenter,
                  end: Alignment.topCenter,
                  colors: [
                    Colors.black.withOpacity(0.7),
                    Colors.transparent,
                  ],
                ),
              ),
              child: Row(
                mainAxisAlignment: MainAxisAlignment.spaceEvenly,
                children: [
                  ElevatedButton.icon(
                    onPressed: _retakeImage,
                    style: ElevatedButton.styleFrom(
                      backgroundColor: Colors.white,
                      foregroundColor: Colors.black,
                      padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 16),
                    ),
                    icon: const Icon(Icons.refresh),
                    label: const Text('Retake'),
                  ),
                  ElevatedButton.icon(
                    onPressed: _uploadImage,
                    style: ElevatedButton.styleFrom(
                      backgroundColor: Colors.green,
                      padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 16),
                    ),
                    icon: const Icon(Icons.upload),
                    label: const Text('Upload & Process'),
                  ),
                ],
              ),
            ),
          ),
      ],
    );
  }
}
