import 'dart:typed_data';
import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:camera/camera.dart';
import 'package:image_picker/image_picker.dart';
import 'package:permission_handler/permission_handler.dart';
import 'package:go_router/go_router.dart';
import '../../data/repositories/prescription_repository.dart';
import '../../core/services/app_logger.dart';
import 'prescription_detail_screen.dart';

class PrescriptionScanScreen extends ConsumerStatefulWidget {
  final int patientId;
  final int? consultationId;
  final int? doctorId;

  const PrescriptionScanScreen({
    super.key,
    required this.patientId,
    this.consultationId,
    this.doctorId,
  });

  @override
  ConsumerState<PrescriptionScanScreen> createState() =>
      _PrescriptionScanScreenState();
}

class _PrescriptionScanScreenState
    extends ConsumerState<PrescriptionScanScreen> {
  CameraController? _cameraController;
  List<CameraDescription>? _cameras;
  bool _isInitializing = true;
  XFile? _capturedImage;
  Uint8List? _imageBytes;
  bool _isUploading = false;
  final ImagePicker _imagePicker = ImagePicker();
  String? _cameraError;
  final AppLogger _logger = AppLogger();

  @override
  void initState() {
    super.initState();
    _logger.logLifecycle('PrescriptionScanScreen', 'initState');
    _logger.logEvent(
      className: 'PrescriptionScanScreen',
      event: 'Screen Opened',
      data: {
        'patientId': widget.patientId,
        'consultationId': widget.consultationId,
        'doctorId': widget.doctorId,
      },
    );
    _initializeCamera();
  }

  @override
  void dispose() {
    _logger.logLifecycle('PrescriptionScanScreen', 'dispose');
    _cameraController?.dispose();
    super.dispose();
  }

  Future<void> _initializeCamera() async {
    _logger.logEvent(
      className: 'PrescriptionScanScreen',
      event: 'Camera Initialization',
      detail: 'Starting',
    );
    
    try {
      setState(() {
        _isInitializing = true;
        _cameraError = null;
      });

      if (!kIsWeb) {
        final status = await Permission.camera.request();
        if (!status.isGranted) {
          _logger.logEvent(
            className: 'PrescriptionScanScreen',
            event: 'Camera Permission',
            detail: 'Denied',
          );
          setState(() {
            _isInitializing = false;
            _cameraError = 'Camera permission denied';
          });
          return;
        }
        _logger.logEvent(
          className: 'PrescriptionScanScreen',
          event: 'Camera Permission',
          detail: 'Granted',
        );
      }

      _cameras = await availableCameras();
      
      if (_cameras == null || _cameras!.isEmpty) {
        _logger.logEvent(
          className: 'PrescriptionScanScreen',
          event: 'Camera Initialization',
          detail: 'No cameras found',
        );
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
      
      _logger.logEvent(
        className: 'PrescriptionScanScreen',
        event: 'Camera Initialization',
        detail: 'Success',
        data: {'camera': _cameras!.first.name},
      );
      
      if (mounted) {
        setState(() {
          _isInitializing = false;
        });
      }
    } catch (e) {
      _logger.logEvent(
        className: 'PrescriptionScanScreen',
        event: 'Camera Initialization',
        detail: 'Failed: $e',
      );
      if (mounted) {
        setState(() {
          _isInitializing = false;
          _cameraError = 'Camera initialization failed: ${e.toString()}';
        });
      }
    }
  }

  Future<void> _pickFromGallery() async {
    _logger.logButtonTap('PrescriptionScanScreen', 'Gallery Button');
    try {
      final XFile? image = await _imagePicker.pickImage(
        source: ImageSource.gallery,
        imageQuality: 85,
      );
      if (image != null) {
        _logger.logEvent(
          className: 'PrescriptionScanScreen',
          event: 'Image Selected',
          detail: 'From Gallery',
          data: {'path': image.path},
        );
        if (kIsWeb) {
          final bytes = await image.readAsBytes();
          setState(() {
            _capturedImage = image;
            _imageBytes = bytes;
          });
        } else {
          setState(() {
            _capturedImage = image;
          });
        }
      }
    } catch (e) {
      _logger.error('Failed to pick image from gallery', e);
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Failed to pick image: $e')),
        );
      }
    }
  }

  Future<void> _captureImage() async {
    _logger.logButtonTap('PrescriptionScanScreen', 'Capture Button');
    try {
      final XFile image = await _cameraController!.takePicture();
      _logger.logEvent(
        className: 'PrescriptionScanScreen',
        event: 'Image Captured',
        detail: 'From Camera',
        data: {'path': image.path},
      );
      if (kIsWeb) {
        final bytes = await image.readAsBytes();
        setState(() {
          _capturedImage = image;
          _imageBytes = bytes;
        });
      } else {
        setState(() {
          _capturedImage = image;
        });
      }
    } catch (e) {
      _logger.error('Failed to capture image', e);
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Failed to capture image: $e')),
        );
      }
    }
  }

  Future<void> _uploadPrescription() async {
    if (_capturedImage == null) return;

    _logger.logButtonTap('PrescriptionScanScreen', 'Upload/Scan Button');
    _logger.logEvent(
      className: 'PrescriptionScanScreen',
      event: 'Upload Started',
      data: {
        'patientId': widget.patientId,
        'consultationId': widget.consultationId,
        'doctorId': widget.doctorId,
      },
    );

    setState(() {
      _isUploading = true;
    });

    try {
      final repository = ref.read(prescriptionRepositoryProvider);
      final response = await repository.scanPrescription(
        consultationId: widget.consultationId ?? 1,
        patientId: widget.patientId,
        doctorId: widget.doctorId ?? 1,
        imageFile: _capturedImage!,
      );

      _logger.logEvent(
        className: 'PrescriptionScanScreen',
        event: 'Upload Success',
        data: {
          'prescriptionId': response.prescriptionId,
          'medicineCount': response.medicineCount,
          'ocrConfidence': response.ocrConfidence,
        },
      );

      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(
              'Prescription scanned successfully! Found ${response.medicineCount} medicines.',
            ),
            backgroundColor: Colors.green,
            duration: const Duration(seconds: 2),
          ),
        );
        
        // Navigate to prescription detail screen
        await Navigator.pushReplacement(
          context,
          MaterialPageRoute(
            builder: (context) => PrescriptionDetailScreen(
              prescriptionId: response.prescriptionId,
            ),
          ),
        );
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
      _imageBytes = null;
    });
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Scan Prescription'),
        elevation: 0,
      ),
      body: _capturedImage != null 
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
                Icons.description_outlined,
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
                  Colors.black.withValues(alpha: 0.7),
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
                const SizedBox(width: 48),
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
          child: kIsWeb && _imageBytes != null
              ? Image.memory(
                  _imageBytes!,
                  fit: BoxFit.contain,
                )
              : Image.network(
                  _capturedImage!.path,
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
                    Colors.black.withValues(alpha: 0.7),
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
                    onPressed: _uploadPrescription,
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
