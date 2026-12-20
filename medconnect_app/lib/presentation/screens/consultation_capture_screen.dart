import 'dart:io';
import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:camera/camera.dart';
import 'package:go_router/go_router.dart';
import 'package:image_picker/image_picker.dart';
import 'package:permission_handler/permission_handler.dart';
import '../../core/network/api_error.dart';
import '../../data/repositories/consultation_repository.dart';
import '../widgets/app_layout.dart';
import '../widgets/breadcrumbs.dart';

/// New consultation: photograph or pick one or more pages of the consultation note. The pages are
/// read together as one consultation, then the result opens (with crop & refine).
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
  static const int _maxPages = 6;

  CameraController? _cameraController;
  List<CameraDescription>? _cameras;
  bool _isInitializing = true;
  bool _isUploading = false;
  final List<XFile> _pages = [];
  /// True while the camera is open to add another page (otherwise, with pages, the review shows).
  bool _addingPage = true;
  final ImagePicker _imagePicker = ImagePicker();
  String? _cameraError;

  bool get _cameraReady =>
      _cameraError == null && _cameraController != null && _cameraController!.value.isInitialized;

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
        setState(() => _isInitializing = false);
      }
    } catch (e) {
      if (mounted) {
        setState(() {
          _isInitializing = false;
          _cameraError = 'Camera not available on this device';
        });
      }
    }
  }

  void _showMessage(String text, {Color? color}) {
    if (!mounted) return;
    ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(text), backgroundColor: color));
  }

  void _addPages(List<XFile> images) {
    if (images.isEmpty) return;
    final room = _maxPages - _pages.length;
    setState(() {
      _pages.addAll(images.take(room));
      _addingPage = false;
    });
    if (images.length > room) {
      _showMessage('Up to $_maxPages pages per consultation. Only the first $room were added.');
    }
  }

  Future<void> _pickFromGallery() async {
    try {
      final images = await _imagePicker.pickMultiImage(imageQuality: 85);
      _addPages(images);
    } catch (e) {
      _showMessage("Couldn't open the gallery. Please try again.");
    }
  }

  Future<void> _captureImage() async {
    try {
      final image = await _cameraController!.takePicture();
      _addPages([image]);
    } catch (e) {
      _showMessage("Couldn't take the photo. Please try again.");
    }
  }

  void _removePage(int index) {
    setState(() {
      _pages.removeAt(index);
      if (_pages.isEmpty) _addingPage = true;
    });
  }

  Future<void> _uploadPages() async {
    if (_pages.isEmpty) return;
    setState(() => _isUploading = true);

    try {
      final result = await ref.read(consultationRepositoryProvider).uploadConsultationPages(
            patientId: widget.patientId,
            pages: List.of(_pages),
          );
      if (!mounted) return;
      _showMessage('Consultation saved. Showing what was read.', color: Colors.green);
      // Open the result, where it can be checked, refined and the patient's details filled in.
      context.pushReplacement('/consultation/details/${result.id}');
    } catch (e) {
      if (!mounted) return;
      setState(() => _isUploading = false);
      _showMessage(
        friendlyApiError(e, fallback: "We couldn't read the consultation. Please try again."),
        color: Colors.red,
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    return AppLayout(
      breadcrumbs: const [
        BreadcrumbItem(
          label: 'Dashboard',
          route: '/dashboard',
          icon: Icons.dashboard,
        ),
        BreadcrumbItem(
          label: 'Select Patient',
          route: '/patient/select',
          icon: Icons.person_search,
        ),
        BreadcrumbItem(
          label: 'Capture Consultation',
          icon: Icons.camera_alt,
        ),
      ],
      child: (_pages.isNotEmpty && !_addingPage) ? _buildReviewView() : _buildCaptureView(),
    );
  }

  Widget _buildCaptureView() {
    if (_isInitializing) {
      return const Center(child: CircularProgressIndicator());
    }

    if (!_cameraReady) {
      return Center(
        child: Padding(
          padding: const EdgeInsets.all(24.0),
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              const Icon(Icons.photo_library_outlined, size: 80, color: Colors.grey),
              const SizedBox(height: 16),
              const Text(
                'Add the consultation pages',
                style: TextStyle(fontSize: 18, fontWeight: FontWeight.w600),
              ),
              const SizedBox(height: 8),
              Text(
                'Pick one or more photos. Up to $_maxPages pages are read together as one consultation.',
                textAlign: TextAlign.center,
                style: TextStyle(color: Colors.grey[700]),
              ),
              const SizedBox(height: 24),
              ElevatedButton.icon(
                onPressed: _pickFromGallery,
                icon: const Icon(Icons.photo_library),
                label: const Text('Choose from Gallery'),
                style: ElevatedButton.styleFrom(
                  backgroundColor: Colors.green,
                  foregroundColor: Colors.white,
                  padding: const EdgeInsets.symmetric(horizontal: 32, vertical: 16),
                ),
              ),
              if (_cameraError != null && !kIsWeb) ...[
                const SizedBox(height: 12),
                TextButton.icon(
                  onPressed: _initializeCamera,
                  icon: const Icon(Icons.refresh),
                  label: const Text('Try the camera again'),
                ),
              ],
              if (_pages.isNotEmpty) ...[
                const SizedBox(height: 12),
                TextButton(
                  onPressed: () => setState(() => _addingPage = false),
                  child: Text('Back to ${_pages.length} page${_pages.length == 1 ? '' : 's'}'),
                ),
              ],
            ],
          ),
        ),
      );
    }

    return Stack(
      children: [
        SizedBox.expand(child: CameraPreview(_cameraController!)),
        Positioned(
          top: 12,
          left: 0,
          right: 0,
          child: Center(
            child: Container(
              padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
              decoration: BoxDecoration(
                color: Colors.black54,
                borderRadius: BorderRadius.circular(16),
              ),
              child: Text(
                _pages.isEmpty
                    ? 'Photograph page 1'
                    : 'Photograph page ${_pages.length + 1} (of up to $_maxPages)',
                style: const TextStyle(color: Colors.white),
              ),
            ),
          ),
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
                colors: [Colors.black.withValues(alpha: 0.7), Colors.transparent],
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
                _pages.isEmpty
                    ? const SizedBox(width: 48)
                    : TextButton(
                        onPressed: () => setState(() => _addingPage = false),
                        style: TextButton.styleFrom(foregroundColor: Colors.white),
                        child: Text('Done (${_pages.length})'),
                      ),
              ],
            ),
          ),
        ),
      ],
    );
  }

  Widget _pageImage(XFile page) => kIsWeb
      ? Image.network(page.path, fit: BoxFit.cover)
      : Image.file(File(page.path), fit: BoxFit.cover);

  Widget _buildReviewView() {
    final canAdd = _pages.length < _maxPages;
    return Stack(
      children: [
        Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Padding(
              padding: const EdgeInsets.fromLTRB(16, 16, 16, 4),
              child: Text(
                '${_pages.length} page${_pages.length == 1 ? '' : 's'} added',
                style: const TextStyle(fontSize: 18, fontWeight: FontWeight.w600),
              ),
            ),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 16),
              child: Text(
                'All pages are read together as one consultation. Remove a page with ✕.',
                style: TextStyle(color: Colors.grey[700]),
              ),
            ),
            Expanded(
              child: GridView.builder(
                padding: const EdgeInsets.all(16),
                gridDelegate: const SliverGridDelegateWithMaxCrossAxisExtent(
                  maxCrossAxisExtent: 220,
                  mainAxisSpacing: 12,
                  crossAxisSpacing: 12,
                  childAspectRatio: 3 / 4,
                ),
                itemCount: _pages.length,
                itemBuilder: (context, index) => ClipRRect(
                  borderRadius: BorderRadius.circular(8),
                  child: Stack(
                    fit: StackFit.expand,
                    children: [
                      Container(color: Colors.grey[200], child: _pageImage(_pages[index])),
                      Positioned(
                        left: 6,
                        top: 6,
                        child: Container(
                          padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                          decoration: BoxDecoration(
                            color: Colors.black54,
                            borderRadius: BorderRadius.circular(10),
                          ),
                          child: Text('Page ${index + 1}', style: const TextStyle(color: Colors.white, fontSize: 12)),
                        ),
                      ),
                      if (!_isUploading)
                        Positioned(
                          right: 4,
                          top: 4,
                          child: Material(
                            color: Colors.black54,
                            shape: const CircleBorder(),
                            child: IconButton(
                              iconSize: 18,
                              color: Colors.white,
                              tooltip: 'Remove page',
                              icon: const Icon(Icons.close),
                              onPressed: () => _removePage(index),
                            ),
                          ),
                        ),
                    ],
                  ),
                ),
              ),
            ),
            SafeArea(
              top: false,
              child: Padding(
                padding: const EdgeInsets.fromLTRB(16, 0, 16, 16),
                child: Wrap(
                  alignment: WrapAlignment.center,
                  spacing: 12,
                  runSpacing: 8,
                  children: [
                    OutlinedButton.icon(
                      onPressed: (_isUploading || !canAdd)
                          ? null
                          : (_cameraReady ? () => setState(() => _addingPage = true) : _pickFromGallery),
                      icon: const Icon(Icons.add_a_photo),
                      label: Text(canAdd ? 'Add page' : 'Page limit reached'),
                      style: OutlinedButton.styleFrom(
                        padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 14),
                      ),
                    ),
                    ElevatedButton.icon(
                      onPressed: _isUploading ? null : _uploadPages,
                      icon: const Icon(Icons.document_scanner),
                      label: Text('Scan ${_pages.length} page${_pages.length == 1 ? '' : 's'}'),
                      style: ElevatedButton.styleFrom(
                        backgroundColor: Colors.green,
                        foregroundColor: Colors.white,
                        padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 14),
                      ),
                    ),
                  ],
                ),
              ),
            ),
          ],
        ),
        if (_isUploading)
          Container(
            color: Colors.black54,
            child: Center(
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  const CircularProgressIndicator(color: Colors.white),
                  const SizedBox(height: 16),
                  Text(
                    'Reading ${_pages.length} page${_pages.length == 1 ? '' : 's'}...',
                    style: const TextStyle(color: Colors.white, fontSize: 16),
                  ),
                ],
              ),
            ),
          ),
      ],
    );
  }
}
