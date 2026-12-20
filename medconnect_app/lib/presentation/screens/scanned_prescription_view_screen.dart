import 'package:flutter/gestures.dart' show DragStartBehavior;
import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../data/models/prescription_models.dart';
import '../../data/repositories/prescription_repository.dart';
import '../../core/constants/api_constants.dart';
import '../../core/network/api_error.dart';
import 'medicine_info_dialog.dart';
import '../widgets/scan_quality.dart';

class ScannedPrescriptionViewScreen extends ConsumerStatefulWidget {
  final String prescriptionId;

  const ScannedPrescriptionViewScreen({
    super.key,
    required this.prescriptionId,
  });

  @override
  ConsumerState<ScannedPrescriptionViewScreen> createState() =>
      _ScannedPrescriptionViewScreenState();
}

class _ScannedPrescriptionViewScreenState
    extends ConsumerState<ScannedPrescriptionViewScreen> {
  late Future<PrescriptionDetailResponse> _prescriptionFuture;
  final TransformationController _transformationController = TransformationController();
  bool _isSelectionMode = false;
  Rect? _selectedRegion;
  bool _isRefining = false;
  bool _showRefinementHistory = false;
  Offset? _selectionStart;
  Offset? _selectionEnd;
  String? _dragHandle; // 'move', 'tl', 'tr', 'bl', 'br' for top-left, top-right, bottom-left, bottom-right
  String _refinementMessage = 'Refining with advanced scanning...';
  // The selection is drawn over the image area; the API crops in image pixels, so it is
  // converted using the image's own size and the area's size before it is sent.
  final GlobalKey _imageAreaKey = GlobalKey();
  Size? _imageSize;
  String? _watchedImageUrl;

  @override
  void initState() {
    super.initState();
    _loadPrescription();
  }

  @override
  void dispose() {
    _transformationController.dispose();
    super.dispose();
  }

  void _loadPrescription() {
    final repository = ref.read(prescriptionRepositoryProvider);
    setState(() {
      _prescriptionFuture = repository.getPrescriptionByMongoId(widget.prescriptionId);
    });
  }

  String _getProxyImageUrl(String imageUrl) {
    // Extract the image ID from the GCS URL
    final imageId = imageUrl.split('/').last;
    // Use local API endpoint for image proxy
    final baseUrlWithoutApi = ApiConstants.apiOrigin; // suffix-only strip (Railway host starts with "api")
    return '$baseUrlWithoutApi/api/images/prescription/$imageId';
  }

  String _refinementTime(dynamic timestamp) {
    final when = DateTime.tryParse(timestamp?.toString() ?? '')?.toLocal();
    return when == null ? 'No timestamp' : DateFormat('d MMM yyyy, HH:mm').format(when);
  }

  void _watchImageSize(String url) {
    if (_watchedImageUrl == url) return;
    _watchedImageUrl = url;
    NetworkImage(url).resolve(const ImageConfiguration()).addListener(
      ImageStreamListener((info, _) {
        _imageSize = Size(info.image.width.toDouble(), info.image.height.toDouble());
      }),
    );
  }

  /// Converts a region drawn over the image area into image pixels, allowing for the
  /// BoxFit.contain letterbox and any zoom or pan in the viewer.
  Rect _regionInImagePixels(Rect drawn) {
    final image = _imageSize;
    final box = (_imageAreaKey.currentContext?.findRenderObject() as RenderBox?)?.size;
    if (image == null || box == null || box.isEmpty) return drawn;
    final fitted = applyBoxFit(BoxFit.contain, image, box);
    final shown = Alignment.center.inscribe(fitted.destination, Offset.zero & box);
    final scene = Rect.fromPoints(
      _transformationController.toScene(drawn.topLeft),
      _transformationController.toScene(drawn.bottomRight),
    ).intersect(shown);
    if (scene.isEmpty) return Rect.zero;
    final scale = image.width / shown.width;
    return Rect.fromLTWH(
      (scene.left - shown.left) * scale,
      (scene.top - shown.top) * scale,
      scene.width * scale,
      scene.height * scale,
    );
  }

  String _getRefinementImageUrl(String imageUrl) {
    // Extract the image ID from the GCS URL
    final imageId = imageUrl.split('/').last;
    // Use local API endpoint for refinement image proxy
    final baseUrlWithoutApi = ApiConstants.apiOrigin; // suffix-only strip (Railway host starts with "api")
    return '$baseUrlWithoutApi/api/images/refinement/$imageId';
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Scanned Prescription'),
        actions: [
          IconButton(
            icon: const Icon(Icons.chat),
            onPressed: () {
              _prescriptionFuture.then((prescription) {
                final medicineNames = prescription.extractedData.medicines
                    .map((m) => m.name)
                    .toList();
                context.push(
                  '/chat',
                  extra: {
                    'prescriptionId': widget.prescriptionId,
                    'medicineNames': medicineNames,
                  },
                );
              });
            },
            tooltip: 'Chat about this prescription',
          ),
        ],
      ),
      body: FutureBuilder<PrescriptionDetailResponse>(
        future: _prescriptionFuture,
        builder: (context, snapshot) {
          if (snapshot.connectionState == ConnectionState.waiting) {
            return const Center(child: CircularProgressIndicator());
          }

          if (snapshot.hasError) {
            return Center(
              child: Column(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  Icon(Icons.error_outline, size: 64, color: Colors.red[300]),
                  const SizedBox(height: 16),
                  Text(
                    'Error loading prescription',
                    style: Theme.of(context).textTheme.titleMedium,
                  ),
                  const SizedBox(height: 8),
                  Text(
                    snapshot.error.toString(),
                    style: Theme.of(context).textTheme.bodySmall,
                    textAlign: TextAlign.center,
                  ),
                  const SizedBox(height: 16),
                  ElevatedButton(
                    onPressed: _loadPrescription,
                    child: const Text('Retry'),
                  ),
                ],
              ),
            );
          }

          final prescription = snapshot.data!;
          final medicines = prescription.extractedData.medicines;

          return SingleChildScrollView(
            // While a region is being selected, the drag draws the box instead of scrolling the page.
            physics: _isSelectionMode ? const NeverScrollableScrollPhysics() : null,
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                // Other scans of the same prescription, with quality markers and Compare
                PrescriptionRescansCard(
                  key: ValueKey(widget.prescriptionId),
                  prescriptionId: widget.prescriptionId,
                ),

                // Prescription Image with Zoom and Selection
                Card(
                  elevation: 2,
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      Padding(
                        padding: const EdgeInsets.all(12),
                        // Wrap, so on a phone the buttons move under the title instead of
                        // running off the edge (Rescan and Select Region were unreachable).
                        child: Wrap(
                          alignment: WrapAlignment.spaceBetween,
                          crossAxisAlignment: WrapCrossAlignment.center,
                          children: [
                            const Text(
                              'Prescription Image',
                              style: TextStyle(
                                fontSize: 18,
                                fontWeight: FontWeight.bold,
                              ),
                            ),
                            Row(
                              mainAxisSize: MainAxisSize.min,
                              children: [
                                IconButton(
                                  icon: const Icon(Icons.zoom_in),
                                  onPressed: () {
                                    final currentScale = _transformationController.value.getMaxScaleOnAxis();
                                    final newScale = (currentScale * 1.2).clamp(1.0, 4.0);
                                    _transformationController.value = Matrix4.identity()..scale(newScale);
                                  },
                                  tooltip: 'Zoom In',
                                ),
                                IconButton(
                                  icon: const Icon(Icons.zoom_out),
                                  onPressed: () {
                                    final currentScale = _transformationController.value.getMaxScaleOnAxis();
                                    final newScale = (currentScale / 1.2).clamp(1.0, 4.0);
                                    _transformationController.value = Matrix4.identity()..scale(newScale);
                                  },
                                  tooltip: 'Zoom Out',
                                ),
                                IconButton(
                                  icon: const Icon(Icons.fit_screen),
                                  onPressed: () {
                                    _transformationController.value = Matrix4.identity();
                                  },
                                  tooltip: 'Reset Zoom',
                                ),
                                IconButton(
                                  icon: const Icon(Icons.refresh),
                                  onPressed: _refineWholeImage,
                                  tooltip: 'Rescan Whole Prescription',
                                  color: Colors.blue,
                                ),
                                IconButton(
                                  icon: Icon(_isSelectionMode ? Icons.check_box : Icons.crop),
                                  onPressed: () {
                                    setState(() {
                                      _isSelectionMode = !_isSelectionMode;
                                      if (!_isSelectionMode) {
                                        _selectedRegion = null;
                                      }
                                    });
                                  },
                                  tooltip: _isSelectionMode ? 'Cancel Selection' : 'Select Region',
                                  color: _isSelectionMode ? Colors.green : null,
                                ),
                                if (prescription.ocrData.refinementHistory != null &&
                                    prescription.ocrData.refinementHistory!.isNotEmpty)
                                  IconButton(
                                    icon: const Icon(Icons.history),
                                    onPressed: () {
                                      setState(() {
                                        _showRefinementHistory = !_showRefinementHistory;
                                      });
                                    },
                                    tooltip: 'Refinement History',
                                  ),
                              ],
                            ),
                          ],
                        ),
                      ),
                      Builder(builder: (context) {
                        _watchImageSize(_getProxyImageUrl(prescription.imageUrl));
                        return const SizedBox.shrink();
                      }),
                      Stack(
                        key: _imageAreaKey,
                        children: [
                          InteractiveViewer(
                            transformationController: _transformationController,
                            minScale: 1.0,
                            maxScale: 4.0,
                            child: Image.network(
                              _getProxyImageUrl(prescription.imageUrl),
                              fit: BoxFit.contain,
                              errorBuilder: (context, error, stackTrace) {
                                return Container(
                                  height: 200,
                                  color: Colors.grey[300],
                                  child: const Center(
                                    child: Icon(Icons.image_not_supported, size: 50),
                                  ),
                                );
                              },
                            ),
                          ),
                          if (_isSelectionMode)
                            Positioned.fill(
                              child: GestureDetector(
                                // Start the box where the finger went down, not after the drag slop.
                                dragStartBehavior: DragStartBehavior.down,
                                onPanStart: (details) {
                                  final pos = details.localPosition;
                                  
                                  if (_selectedRegion != null) {
                                    // Check if tapping on a corner handle or inside the box
                                    final handleSize = 20.0;
                                    
                                    if ((pos - _selectedRegion!.topLeft).distance < handleSize) {
                                      _dragHandle = 'tl';
                                    } else if ((pos - _selectedRegion!.topRight).distance < handleSize) {
                                      _dragHandle = 'tr';
                                    } else if ((pos - _selectedRegion!.bottomLeft).distance < handleSize) {
                                      _dragHandle = 'bl';
                                    } else if ((pos - _selectedRegion!.bottomRight).distance < handleSize) {
                                      _dragHandle = 'br';
                                    } else if (_selectedRegion!.contains(pos)) {
                                      _dragHandle = 'move';
                                    } else {
                                      // Start new selection
                                      _dragHandle = null;
                                      _selectionStart = pos;
                                      _selectionEnd = pos;
                                      _selectedRegion = null;
                                    }
                                  } else {
                                    // Start new selection
                                    _selectionStart = pos;
                                    _selectionEnd = pos;
                                    _dragHandle = null;
                                  }
                                  setState(() {});
                                },
                                onPanUpdate: (details) {
                                  setState(() {
                                    final pos = details.localPosition;
                                    
                                    if (_dragHandle == 'move' && _selectedRegion != null) {
                                      // Move the entire selection
                                      final delta = details.delta;
                                      _selectedRegion = _selectedRegion!.shift(delta);
                                    } else if (_dragHandle != null && _selectedRegion != null) {
                                      // Resize from corner
                                      double left = _selectedRegion!.left;
                                      double top = _selectedRegion!.top;
                                      double right = _selectedRegion!.right;
                                      double bottom = _selectedRegion!.bottom;
                                      
                                      if (_dragHandle!.contains('t')) top = pos.dy;
                                      if (_dragHandle!.contains('b')) bottom = pos.dy;
                                      if (_dragHandle!.contains('l')) left = pos.dx;
                                      if (_dragHandle!.contains('r')) right = pos.dx;
                                      
                                      // Ensure minimum size
                                      if (right - left > 50 && bottom - top > 50) {
                                        _selectedRegion = Rect.fromLTRB(left, top, right, bottom);
                                      }
                                    } else if (_selectionStart != null) {
                                      // Drawing new selection
                                      _selectionEnd = pos;
                                      _selectedRegion = Rect.fromPoints(_selectionStart!, _selectionEnd!);
                                    }
                                  });
                                },
                                onPanEnd: (details) {
                                  setState(() {
                                    _dragHandle = null;
                                    _selectionStart = null;
                                    _selectionEnd = null;
                                  });
                                },
                                child: CustomPaint(
                                  painter: SelectionPainter(
                                    selectedRegion: _selectedRegion,
                                    isDrawing: _selectionStart != null && _selectionEnd != null,
                                  ),
                                  child: Container(
                                    color: Colors.black.withOpacity(0.3),
                                    child: _selectedRegion == null
                                        ? Center(
                                            child: Container(
                                              padding: const EdgeInsets.all(16),
                                              decoration: BoxDecoration(
                                                color: Colors.white,
                                                borderRadius: BorderRadius.circular(8),
                                              ),
                                              child: const Column(
                                                mainAxisSize: MainAxisSize.min,
                                                children: [
                                                  Icon(Icons.touch_app, size: 32, color: Colors.blue),
                                                  SizedBox(height: 8),
                                                  Text(
                                                    'Drag to select region',
                                                    style: TextStyle(fontWeight: FontWeight.bold),
                                                  ),
                                                  Text(
                                                    'Drag corners to resize',
                                                    style: TextStyle(fontSize: 12, color: Colors.grey),
                                                  ),
                                                ],
                                              ),
                                            ),
                                          )
                                        : null,
                                  ),
                                ),
                              ),
                            ),
                          if (_isRefining)
                            Positioned.fill(
                              child: Container(
                                color: Colors.black54,
                                child: Center(
                                  child: Column(
                                    mainAxisAlignment: MainAxisAlignment.center,
                                    children: [
                                      const CircularProgressIndicator(color: Colors.white),
                                      const SizedBox(height: 16),
                                      Text(
                                        _refinementMessage,
                                        style: const TextStyle(color: Colors.white, fontSize: 16),
                                      ),
                                    ],
                                  ),
                                ),
                              ),
                            ),
                        ],
                      ),
                      if (_selectedRegion != null && _isSelectionMode)
                        Container(
                          padding: const EdgeInsets.all(12),
                          color: Colors.green[50],
                          child: Column(
                            children: [
                              // Single "Refine Selection" button
                              SizedBox(
                                width: double.infinity,
                                child: ElevatedButton.icon(
                                  onPressed: _isRefining ? null : () => _refineSelectedRegion(prescription),
                                  icon: const Icon(Icons.crop, size: 20),
                                  label: const Text(
                                    'Refine Selection with Advanced Scanning',
                                    style: TextStyle(fontSize: 14),
                                  ),
                                  style: ElevatedButton.styleFrom(
                                    backgroundColor: Colors.green,
                                    foregroundColor: Colors.white,
                                    padding: const EdgeInsets.symmetric(vertical: 14),
                                  ),
                                ),
                              ),
                              const SizedBox(height: 8),
                              SizedBox(
                                width: double.infinity,
                                child: ElevatedButton.icon(
                                  onPressed: () {
                                    setState(() {
                                      _selectedRegion = null;
                                      _isSelectionMode = false;
                                    });
                                  },
                                  icon: const Icon(Icons.cancel),
                                  label: const Text('Cancel Selection'),
                                  style: ElevatedButton.styleFrom(
                                    backgroundColor: Colors.grey,
                                    foregroundColor: Colors.white,
                                  ),
                                ),
                              ),
                            ],
                          ),
                        ),
                    ],
                  ),
                ),
                const SizedBox(height: 16),

                // Refinement History Section
                if (_showRefinementHistory &&
                    prescription.ocrData.refinementHistory != null &&
                    prescription.ocrData.refinementHistory!.isNotEmpty) ...[
                  Card(
                    elevation: 2,
                    child: Padding(
                      padding: const EdgeInsets.all(16),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Row(
                            children: [
                              const Icon(Icons.history, color: Colors.purple),
                              const SizedBox(width: 8),
                              const Text(
                                'Refinement History',
                                style: TextStyle(
                                  fontSize: 18,
                                  fontWeight: FontWeight.bold,
                                ),
                              ),
                              const Spacer(),
                              IconButton(
                                icon: const Icon(Icons.close),
                                onPressed: () {
                                  setState(() {
                                    _showRefinementHistory = false;
                                  });
                                },
                              ),
                            ],
                          ),
                          const SizedBox(height: 12),
                          // Newest first, and open, so the latest result is what you see.
                          ...prescription.ocrData.refinementHistory!.asMap().entries.toList().reversed.map((entry) {
                            final index = entry.key;
                            final refinement = entry.value;
                            final isSelectionRefinement = refinement['refinementType'] == 'selection';
                            final refinementTypeLabel = isSelectionRefinement ? 'Selection' : 'Whole Image';
                            
                            return Card(
                              margin: const EdgeInsets.only(bottom: 12),
                              color: isSelectionRefinement ? Colors.green[50] : Colors.purple[50],
                              child: ExpansionTile(
                                initiallyExpanded: index == prescription.ocrData.refinementHistory!.length - 1,
                                leading: CircleAvatar(
                                  backgroundColor: isSelectionRefinement ? Colors.green : Colors.purple,
                                  child: Icon(
                                    isSelectionRefinement ? Icons.crop : Icons.image,
                                    color: Colors.white,
                                    size: 20,
                                  ),
                                ),
                                title: Row(
                                  children: [
                                    Text(
                                      'Refinement ${index + 1}',
                                      style: const TextStyle(fontWeight: FontWeight.bold),
                                    ),
                                    const SizedBox(width: 8),
                                    Container(
                                      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                                      decoration: BoxDecoration(
                                        color: isSelectionRefinement ? Colors.green : Colors.purple,
                                        borderRadius: BorderRadius.circular(12),
                                      ),
                                      child: Text(
                                        refinementTypeLabel,
                                        style: const TextStyle(
                                          color: Colors.white,
                                          fontSize: 10,
                                          fontWeight: FontWeight.w600,
                                        ),
                                      ),
                                    ),
                                  ],
                                ),
                                subtitle: Text(
                                  _refinementTime(refinement['timestamp']),
                                  style: const TextStyle(fontSize: 12),
                                ),
                                children: [
                                  Padding(
                                    padding: const EdgeInsets.all(16),
                                    child: Column(
                                      crossAxisAlignment: CrossAxisAlignment.start,
                                      children: [
                                        // Show cropped image for selection refinements
                                        if (isSelectionRefinement && refinement['croppedImageUrl'] != null) ...[
                                          const Text(
                                            'Selected Region:',
                                            style: TextStyle(fontWeight: FontWeight.w600),
                                          ),
                                          const SizedBox(height: 8),
                                          Center(
                                            child: Container(
                                              constraints: const BoxConstraints(
                                                maxWidth: 300,
                                                maxHeight: 200,
                                              ),
                                              decoration: BoxDecoration(
                                                border: Border.all(color: Colors.green, width: 2),
                                                borderRadius: BorderRadius.circular(8),
                                              ),
                                              child: ClipRRect(
                                                borderRadius: BorderRadius.circular(6),
                                                child: Image.network(
                                                  _getRefinementImageUrl(refinement['croppedImageUrl']),
                                                  fit: BoxFit.contain,
                                                  errorBuilder: (context, error, stackTrace) {
                                                    return Container(
                                                      padding: const EdgeInsets.all(16),
                                                      child: const Column(
                                                        mainAxisSize: MainAxisSize.min,
                                                        children: [
                                                          Icon(Icons.broken_image, size: 32, color: Colors.grey),
                                                          SizedBox(height: 8),
                                                          Text('Image not available', style: TextStyle(fontSize: 12)),
                                                        ],
                                                      ),
                                                    );
                                                  },
                                                ),
                                              ),
                                            ),
                                          ),
                                          const SizedBox(height: 12),
                                          // Show region coordinates
                                          if (refinement['region'] != null) ...[
                                            Container(
                                              padding: const EdgeInsets.all(8),
                                              decoration: BoxDecoration(
                                                color: Colors.green[100],
                                                borderRadius: BorderRadius.circular(6),
                                              ),
                                              child: Row(
                                                mainAxisSize: MainAxisSize.min,
                                                children: [
                                                  const Icon(Icons.location_on, size: 16, color: Colors.green),
                                                  const SizedBox(width: 4),
                                                  Text(
                                                    'Region: (${refinement['region']['x']?.toStringAsFixed(0)}, ${refinement['region']['y']?.toStringAsFixed(0)}) - ${refinement['region']['width']?.toStringAsFixed(0)}×${refinement['region']['height']?.toStringAsFixed(0)}',
                                                    style: const TextStyle(fontSize: 11),
                                                  ),
                                                ],
                                              ),
                                            ),
                                            const SizedBox(height: 12),
                                          ],
                                        ],
                                        const _InfoRow('Read by:', 'Advanced scanning'),
                                        const SizedBox(height: 8),
                                        if (((refinement['extractedMedicines'] as List?) ?? []).isEmpty)
                                          Text(
                                            isSelectionRefinement
                                                ? 'No medicines were read in this area. Try selecting the medicine lines with a little space around them.'
                                                : 'No medicines were read in this rescan.',
                                            style: TextStyle(fontSize: 13, color: Colors.orange[900]),
                                          )
                                        else ...[
                                          const Text(
                                            'Extracted Medicines:',
                                            style: TextStyle(fontWeight: FontWeight.w600),
                                          ),
                                          const SizedBox(height: 8),
                                          ...((refinement['extractedMedicines'] as List?) ?? []).map((med) {
                                            return Padding(
                                              padding: const EdgeInsets.only(left: 12, bottom: 4),
                                              child: Row(
                                                children: [
                                                  Icon(Icons.medication, size: 16, color: isSelectionRefinement ? Colors.green : Colors.purple),
                                                  const SizedBox(width: 8),
                                                  Expanded(
                                                    child: Text(
                                                      '${med['brandName'] ?? med['drugName']} - ${med['dosage'] ?? 'N/A'}',
                                                      style: const TextStyle(fontSize: 14),
                                                    ),
                                                  ),
                                                ],
                                              ),
                                            );
                                          }).toList(),
                                        ],
                                        if (refinement['notes'] != null) ...[
                                          const SizedBox(height: 8),
                                          Container(
                                            padding: const EdgeInsets.all(8),
                                            decoration: BoxDecoration(
                                              color: Colors.white,
                                              borderRadius: BorderRadius.circular(6),
                                            ),
                                            child: Text(
                                              refinement['notes'],
                                              style: const TextStyle(fontSize: 13, fontStyle: FontStyle.italic),
                                            ),
                                          ),
                                        ],
                                      ],
                                    ),
                                  ),
                                ],
                              ),
                            );
                          }).toList(),
                        ],
                      ),
                    ),
                  ),
                  const SizedBox(height: 16),
                ],

                // Patient Information
                // Enhanced Prescription Information Card
                Card(
                  elevation: 2,
                  child: Padding(
                    padding: const EdgeInsets.all(16),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        const Text(
                          'Prescription Information',
                          style: TextStyle(
                            fontSize: 18,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                        const SizedBox(height: 12),
                        
                        // Document Type Badge
                        if (prescription.ocrData.documentType != null) ...[
                          Container(
                            padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                            decoration: BoxDecoration(
                              color: Colors.blue.shade50,
                              borderRadius: BorderRadius.circular(20),
                              border: Border.all(color: Colors.blue.shade200),
                            ),
                            child: Row(
                              mainAxisSize: MainAxisSize.min,
                              children: [
                                Icon(Icons.description, size: 16, color: Colors.blue.shade700),
                                const SizedBox(width: 6),
                                Text(
                                  prescription.ocrData.documentType!,
                                  style: TextStyle(
                                    fontSize: 13,
                                    fontWeight: FontWeight.w600,
                                    color: Colors.blue.shade700,
                                  ),
                                ),
                              ],
                            ),
                          ),
                          const SizedBox(height: 12),
                        ],
                        
                        // Doctor Information Section
                        if (prescription.ocrData.doctorInfo != null) ...[
                          _SectionHeader('Doctor Information'),
                          _InfoRow('Name:', prescription.ocrData.doctorInfo?.name ?? 'Unknown'),
                          if (prescription.ocrData.doctorInfo?.hospitalName != null)
                            _InfoRow('Hospital:', prescription.ocrData.doctorInfo!.hospitalName!),
                          if (prescription.ocrData.doctorInfo?.department != null)
                            _InfoRow('Department:', prescription.ocrData.doctorInfo!.department!),
                          const SizedBox(height: 12),
                        ] else ...[
                          _InfoRow('Doctor:', prescription.doctorName),
                        ],
                        
                        // Patient Information Section  
                        if (prescription.ocrData.patientInfo != null) ...[
                          _SectionHeader('Patient Information'),
                          _InfoRow('Name:', prescription.ocrData.patientInfo?.name ?? 'Unknown'),
                          if (prescription.ocrData.patientInfo?.age != null)
                            _InfoRow('Age:', '${prescription.ocrData.patientInfo!.age} years'),
                          if (prescription.ocrData.patientInfo?.gender != null)
                            _InfoRow('Gender:', prescription.ocrData.patientInfo!.gender!),
                          if (prescription.ocrData.patientInfo?.dateOfVisit != null)
                            _InfoRow('Visit Date:', prescription.ocrData.patientInfo!.dateOfVisit!),
                          const SizedBox(height: 12),
                        ] else ...[
                          _InfoRow('Patient:', prescription.patientName),
                          if (prescription.consultationDate != null)
                            _InfoRow('Date:', prescription.consultationDate!),
                        ],

                        // Vitals written on the prescription (e.g. "BP-140/90")
                        if (prescription.ocrData.vitals?.entries.isNotEmpty ?? false) ...[
                          const _SectionHeader('Vitals'),
                          ...prescription.ocrData.vitals!.entries
                              .map((e) => _InfoRow('${e.key}:', e.value)),
                          const SizedBox(height: 12),
                        ],

                        // Diagnosis Section
                        if (prescription.ocrData.diagnosisList != null && 
                            prescription.ocrData.diagnosisList!.isNotEmpty) ...[
                          _SectionHeader('Diagnosis'),
                          ...prescription.ocrData.diagnosisList!.map((diag) => 
                            Padding(
                              padding: const EdgeInsets.only(left: 12, bottom: 4),
                              child: Row(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  const Text('• ', style: TextStyle(fontSize: 15)),
                                  Expanded(child: Text(diag, style: const TextStyle(fontSize: 15))),
                                ],
                              ),
                            ),
                          ).toList(),
                          const SizedBox(height: 12),
                        ],
                        
                        // Lab Tests Requested
                        if (prescription.ocrData.labTestsRequested != null &&
                            prescription.ocrData.labTestsRequested!.isNotEmpty) ...[
                          _SectionHeader('Lab Tests Requested'),
                          ...prescription.ocrData.labTestsRequested!.map((test) =>
                            Padding(
                              padding: const EdgeInsets.only(left: 12, bottom: 4),
                              child: Row(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  const Icon(Icons.biotech, size: 14, color: Colors.grey),
                                  const SizedBox(width: 6),
                                  Expanded(child: Text(test, style: const TextStyle(fontSize: 14))),
                                ],
                              ),
                            ),
                          ).toList(),
                          const SizedBox(height: 12),
                        ],
                        
                        // OCR Quality Badge
                        if (prescription.ocrData.ocrQuality != null) ...[
                          Row(
                            children: [
                              Icon(
                                Icons.verified,
                                size: 16,
                                color: prescription.ocrData.ocrQuality == 'Good' 
                                    ? Colors.green 
                                    : Colors.orange,
                              ),
                              const SizedBox(width: 6),
                              Text(
                                'OCR Quality: ${prescription.ocrData.ocrQuality}',
                                style: TextStyle(
                                  fontSize: 12,
                                  color: Colors.grey[600],
                                  fontStyle: FontStyle.italic,
                                ),
                              ),
                            ],
                          ),
                          const SizedBox(height: 8),
                        ],
                        
                        _InfoRow('Status:', prescription.status),
                      ],
                    ),
                  ),
                ),
                const SizedBox(height: 16),

                // Medicines List
                Card(
                  elevation: 2,
                  child: Padding(
                    padding: const EdgeInsets.all(16),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Row(
                          mainAxisAlignment: MainAxisAlignment.spaceBetween,
                          children: [
                            const Text(
                              'Medicines',
                              style: TextStyle(
                                fontSize: 18,
                                fontWeight: FontWeight.bold,
                              ),
                            ),
                            Container(
                              padding: const EdgeInsets.symmetric(
                                horizontal: 12,
                                vertical: 6,
                              ),
                              decoration: BoxDecoration(
                                color: Theme.of(context)
                                    .primaryColor
                                    .withOpacity(0.1),
                                borderRadius: BorderRadius.circular(20),
                              ),
                              child: Text(
                                '${medicines.length} items',
                                style: TextStyle(
                                  color: Theme.of(context).primaryColor,
                                  fontWeight: FontWeight.bold,
                                ),
                              ),
                            ),
                          ],
                        ),
                        const SizedBox(height: 16),
                        if (medicines.isEmpty)
                          const Center(
                            child: Padding(
                              padding: EdgeInsets.all(20),
                              child: Text('No medicines found'),
                            ),
                          )
                        else
                          ...medicines.asMap().entries.map((entry) {
                            final index = entry.key;
                            final medicine = entry.value;
                            final medicineName = medicine.drugName ?? medicine.brandName ?? 'Unknown Medicine';
                            
                            // Parse patient age from ocrData if available
                            int? patientAge;
                            if (prescription.ocrData.patientAge != null) {
                              try {
                                patientAge = int.tryParse(prescription.ocrData.patientAge!);
                              } catch (e) {
                                patientAge = null;
                              }
                            }
                            
                            return _MedicineCard(
                              index: index + 1,
                              medicine: medicine,
                              onTap: () {
                                // Navigate to medicine info dialog with toggle
                                Navigator.push(
                                  context,
                                  MaterialPageRoute(
                                    builder: (context) => MedicineInfoDialog(
                                      medicineName: medicineName,
                                      patientAge: patientAge,
                                    ),
                                  ),
                                );
                              },
                            );
                          }).toList(),
                      ],
                    ),
                  ),
                ),
                const SizedBox(height: 16),

                // Medicines Breakdown (Meta Information)
                if (medicines.isNotEmpty && prescription.ocrData.confidenceNotes != null) ...[
                  Card(
                    elevation: 2,
                    child: Padding(
                      padding: const EdgeInsets.all(16),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Row(
                            children: [
                              Icon(Icons.info_outline, size: 20, color: Colors.blue[700]),
                              const SizedBox(width: 8),
                              const Text(
                                'Medicines Breakdown',
                                style: TextStyle(
                                  fontSize: 18,
                                  fontWeight: FontWeight.bold,
                                ),
                              ),
                            ],
                          ),
                          const SizedBox(height: 12),
                          Container(
                            padding: const EdgeInsets.all(12),
                            decoration: BoxDecoration(
                              color: Colors.blue[50],
                              borderRadius: BorderRadius.circular(8),
                              border: Border.all(color: Colors.blue[200]!),
                            ),
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: medicines.asMap().entries.map((entry) {
                                final index = entry.key + 1;
                                final medicine = entry.value;
                                final brandName = medicine.brandName ?? medicine.drugName ?? 'Unknown';
                                final genericName = medicine.drugName;
                                final strength = medicine.strength;
                                final duration = medicine.duration;
                                final instructions = medicine.instructions;
                                final form = medicine.form;
                                
                                return Padding(
                                  padding: const EdgeInsets.only(bottom: 12),
                                  child: Column(
                                    crossAxisAlignment: CrossAxisAlignment.start,
                                    children: [
                                      Text(
                                        'Line $index: $brandName${strength != null ? " $strength" : ""}${duration != null ? " ($duration)" : ""}',
                                        style: const TextStyle(
                                          fontWeight: FontWeight.w600,
                                          fontSize: 14,
                                        ),
                                      ),
                                      const SizedBox(height: 4),
                                      Text(
                                        _generateMedicineExplanation(
                                          brandName,
                                          genericName,
                                          form,
                                          strength,
                                          instructions,
                                          prescription.ocrData.department,
                                        ),
                                        style: TextStyle(
                                          fontSize: 13,
                                          color: Colors.grey[700],
                                          height: 1.4,
                                        ),
                                      ),
                                      if (index < medicines.length)
                                        Padding(
                                          padding: const EdgeInsets.only(top: 8),
                                          child: Divider(height: 1, color: Colors.blue[200]),
                                        ),
                                    ],
                                  ),
                                );
                              }).toList(),
                            ),
                          ),
                          if (prescription.ocrData.confidenceNotes != null) ...[
                            const SizedBox(height: 12),
                            Row(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Icon(Icons.lightbulb_outline, size: 16, color: Colors.orange[700]),
                                const SizedBox(width: 6),
                                Expanded(
                                  child: Text(
                                    prescription.ocrData.confidenceNotes!,
                                    style: TextStyle(
                                      fontSize: 12,
                                      color: Colors.orange[900],
                                      fontStyle: FontStyle.italic,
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
                  const SizedBox(height: 16),
                ],

                // Additional Instructions
                if (prescription.extractedData.additionalInstructions != null ||
                    prescription.extractedData.dietAdvice != null ||
                    prescription.extractedData.followUpInstructions != null) ...[
                  Card(
                    elevation: 2,
                    child: Padding(
                      padding: const EdgeInsets.all(16),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          const Text(
                            'Additional Information',
                            style: TextStyle(
                              fontSize: 18,
                              fontWeight: FontWeight.bold,
                            ),
                          ),
                          const SizedBox(height: 12),
                          if (prescription.extractedData.additionalInstructions !=
                              null)
                            _InfoSection('Instructions',
                                prescription.extractedData.additionalInstructions!),
                          if (prescription.extractedData.dietAdvice != null)
                            _InfoSection(
                                'Diet Advice', prescription.extractedData.dietAdvice!),
                          if (prescription.extractedData.followUpInstructions !=
                              null)
                            _InfoSection('Follow-up',
                                prescription.extractedData.followUpInstructions!),
                        ],
                      ),
                    ),
                  ),
                  const SizedBox(height: 16),
                ],

                // Action Buttons
                Row(
                  children: [
                    Expanded(
                      child: ElevatedButton.icon(
                        onPressed: () {
                          final medicineNames = medicines.map((m) => m.name).toList();
                          context.push(
                            '/chat',
                            extra: {
                              'prescriptionId': widget.prescriptionId.toString(),
                              'medicineNames': medicineNames,
                            },
                          );
                        },
                        icon: const Icon(Icons.chat),
                        label: const Text('Ask About Medicines'),
                        style: ElevatedButton.styleFrom(
                          padding: const EdgeInsets.all(16),
                        ),
                      ),
                    ),
                  ],
                ),
              ],
            ),
          );
        },
      ),
    );
  }

  Future<void> _refineWholeImage() async {
    setState(() {
      _isRefining = true;
      _refinementMessage = 'Rescanning whole prescription with advanced scanning...';
    });

    try {
      final repository = ref.read(prescriptionRepositoryProvider);
      final result = await repository.refinePrescriptionOcr(
        prescriptionId: widget.prescriptionId,
        region: null, // null means whole image
        useGeminiPro: true,
      );

      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Whole image refinement completed!'),
            backgroundColor: Colors.green,
            duration: Duration(seconds: 2),
          ),
        );

        // Reload prescription to show refined data
        _loadPrescription();

        setState(() {
          _isRefining = false;
          _isSelectionMode = false;
          _selectedRegion = null;
        });
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(friendlyApiError(e, fallback: "We couldn't refine this prescription. Please try again.")),
            backgroundColor: Colors.red,
            duration: const Duration(seconds: 5),
          ),
        );

        setState(() {
          _isRefining = false;
        });
      }
    }
  }

  Future<void> _refineSelectedRegion(PrescriptionDetailResponse prescription) async {
    if (_selectedRegion == null) return;

    setState(() {
      _isRefining = true;
      _refinementMessage = 'Refining selected region with advanced scanning...';
    });

    try {
      final repository = ref.read(prescriptionRepositoryProvider);
      final result = await repository.refinePrescriptionOcr(
        prescriptionId: widget.prescriptionId,
        region: _regionInImagePixels(_selectedRegion!),
        useGeminiPro: true,
      );

      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Refinement completed with advanced scanning!'),
            backgroundColor: Colors.green,
            duration: Duration(seconds: 2),
          ),
        );

        // Reload prescription to show refined data
        _loadPrescription();

        setState(() {
          _isRefining = false;
          _isSelectionMode = false;
          _selectedRegion = null;
        });
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(friendlyApiError(e, fallback: "We couldn't refine this prescription. Please try again.")),
            backgroundColor: Colors.red,
            duration: const Duration(seconds: 5),
          ),
        );

        setState(() {
          _isRefining = false;
        });
      }
    }
  }

  String _generateMedicineExplanation(
    String brandName,
    String? genericName,
    String? form,
    String? strength,
    String? instructions,
    String? department,
  ) {
    final buffer = StringBuffer();
    
    // Handle special cases
    if (brandName.toLowerCase().contains('physio')) {
      return 'Likely "Physiotherapy Exercises" for rehabilitation.';
    }
    
    // Add generic name if different from brand
    if (genericName != null && genericName.isNotEmpty && genericName.toLowerCase() != brandName.toLowerCase()) {
      buffer.write('$genericName');
    }
    
    // Add form
    if (form != null && form.isNotEmpty) {
      if (buffer.isNotEmpty) buffer.write(' - ');
      buffer.write(form);
    }
    
    // Add strength explanation
    if (strength != null && strength.isNotEmpty) {
      if (buffer.isNotEmpty) buffer.write('. ');
      buffer.write('Strength: $strength');
    }
    
    // Add context-aware description
    if (genericName != null) {
      final contextInfo = _getMedicineContext(genericName, brandName, department);
      if (contextInfo.isNotEmpty) {
        if (buffer.isNotEmpty) buffer.write('. ');
        buffer.write(contextInfo);
      }
    }
    
    // Add instructions
    if (instructions != null && instructions.isNotEmpty) {
      if (buffer.isNotEmpty) buffer.write('. ');
      buffer.write(instructions);
    }
    
    return buffer.isEmpty ? 'Prescribed medication.' : buffer.toString();
  }
  
  String _getMedicineContext(String? genericName, String brandName, String? department) {
    if (genericName == null) return '';
    
    final generic = genericName.toLowerCase();
    final brand = brandName.toLowerCase();
    final dept = department?.toLowerCase() ?? '';
    
    // Common medicines with context
    if (generic.contains('gabapentin') || brand.contains('gabanerv')) {
      return 'Common in $dept for nerve pain (neuropathy)';
    }
    if (generic.contains('vitamin d') || brand.contains('uprise')) {
      return 'Vitamin D supplement for bone health';
    }
    if (generic.contains('tizanidine') || brand.contains('tizan')) {
      return 'Muscle relaxant, typically taken at bedtime (HS)';
    }
    if (generic.contains('lansoprazole') || brand.contains('lanzol')) {
      return 'PPI for gastric protection, often given with pain medications';
    }
    if (generic.contains('paracetamol') || generic.contains('acetaminophen')) {
      return 'Pain reliever and fever reducer';
    }
    if (generic.contains('ibuprofen')) {
      return 'NSAID for pain and inflammation';
    }
    if (generic.contains('amoxicillin')) {
      return 'Antibiotic for bacterial infections';
    }
    if (generic.contains('pantoprazole')) {
      return 'Proton pump inhibitor for acid reduction';
    }
    if (generic.contains('metformin')) {
      return 'First-line medication for type 2 diabetes';
    }
    
    // Department-specific context
    if (dept.contains('ortho')) {
      return 'Prescribed for musculoskeletal condition';
    }
    if (dept.contains('cardio')) {
      return 'For cardiovascular health';
    }
    if (dept.contains('gastro')) {
      return 'For digestive system treatment';
    }
    
    return '';
  }
}

class _SectionHeader extends StatelessWidget {
  final String title;

  const _SectionHeader(this.title);

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 8, top: 4),
      child: Text(
        title,
        style: TextStyle(
          fontSize: 14,
          fontWeight: FontWeight.w600,
          color: Colors.grey[700],
          letterSpacing: 0.5,
        ),
      ),
    );
  }
}

class _InfoRow extends StatelessWidget {
  final String label;
  final String? value;

  const _InfoRow(this.label, this.value);

  @override
  Widget build(BuildContext context) {
    if (value == null) return const SizedBox.shrink();
    return Padding(
      padding: const EdgeInsets.only(bottom: 8),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          SizedBox(
            width: 80,
            child: Text(
              label,
              style: const TextStyle(
                fontWeight: FontWeight.w600,
                color: Colors.grey,
              ),
            ),
          ),
          Expanded(
            child: Text(
              value!,
              style: const TextStyle(fontSize: 15),
            ),
          ),
        ],
      ),
    );
  }
}

class _InfoSection extends StatelessWidget {
  final String title;
  final String content;

  const _InfoSection(this.title, this.content);

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            title,
            style: const TextStyle(
              fontWeight: FontWeight.w600,
              color: Colors.grey,
            ),
          ),
          const SizedBox(height: 4),
          Text(
            content,
            style: const TextStyle(fontSize: 15),
          ),
        ],
      ),
    );
  }
}

class _MedicineCard extends StatelessWidget {
  final int index;
  final Medicine medicine;
  final VoidCallback onTap;

  const _MedicineCard({
    required this.index,
    required this.medicine,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    // Show brand name if available, fallback to generic
    final displayName = medicine.brandName ?? medicine.drugName ?? 'Unknown Medicine';
    final hasGenericName = medicine.drugName != null && medicine.brandName != null;
    final dosage = medicine.strength;
    final frequency = medicine.frequency;
    final duration = medicine.duration;
    final instructions = medicine.instructions;
    final timing = medicine.timing;
    final form = medicine.form;

    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(8),
        child: Padding(
          padding: const EdgeInsets.all(12),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Container(
                    width: 32,
                    height: 32,
                    decoration: BoxDecoration(
                      color: Theme.of(context).primaryColor.withOpacity(0.1),
                      borderRadius: BorderRadius.circular(16),
                    ),
                    child: Center(
                      child: Text(
                        '$index',
                        style: TextStyle(
                          color: Theme.of(context).primaryColor,
                          fontWeight: FontWeight.bold,
                        ),
                      ),
                    ),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          displayName,
                          style: const TextStyle(
                            fontSize: 16,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                        if (hasGenericName)
                          Text(
                            'Generic: ${medicine.drugName}',
                            style: TextStyle(
                              fontSize: 13,
                              color: Colors.grey[600],
                              fontStyle: FontStyle.italic,
                            ),
                          ),
                        if (form != null)
                          Text(
                            form,
                            style: TextStyle(
                              fontSize: 12,
                              color: Colors.grey[500],
                            ),
                          ),
                        if (dosage != null)
                          Text(
                            dosage,
                            style: TextStyle(
                              fontSize: 14,
                              color: Colors.grey[600],
                              fontWeight: FontWeight.w500,
                            ),
                          ),
                      ],
                    ),
                  ),
                  const Icon(Icons.chevron_right, color: Colors.grey),
                ],
              ),
              if (frequency != null || duration != null || timing != null) ...[
                const SizedBox(height: 8),
                Row(
                  children: [
                    if (frequency != null) ...[
                      const Icon(Icons.access_time, size: 16, color: Colors.grey),
                      const SizedBox(width: 4),
                      Text(
                        frequency,
                        style: TextStyle(fontSize: 13, color: Colors.grey[700]),
                      ),
                    ],
                    if (frequency != null && (duration != null || timing != null))
                      const SizedBox(width: 16),
                    if (duration != null) ...[
                      const Icon(Icons.calendar_today, size: 16, color: Colors.grey),
                      const SizedBox(width: 4),
                      Text(
                        duration,
                        style: TextStyle(fontSize: 13, color: Colors.grey[700]),
                      ),
                    ],
                    if (timing != null) ...[
                      if (duration != null) const SizedBox(width: 16),
                      const Icon(Icons.schedule, size: 16, color: Colors.grey),
                      const SizedBox(width: 4),
                      Text(
                        timing,
                        style: TextStyle(fontSize: 13, color: Colors.grey[700]),
                      ),
                    ],
                  ],
                ),
              ],
              if (instructions != null) ...[
                const SizedBox(height: 8),
                Container(
                  padding: const EdgeInsets.all(8),
                  decoration: BoxDecoration(
                    color: Colors.blue[50],
                    borderRadius: BorderRadius.circular(6),
                  ),
                  child: Row(
                    children: [
                      const Icon(Icons.info_outline, size: 16, color: Colors.blue),
                      const SizedBox(width: 8),
                      Expanded(
                        child: Text(
                          instructions,
                          style: const TextStyle(fontSize: 13),
                        ),
                      ),
                    ],
                  ),
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }
}

// Custom painter for selection overlay
class SelectionPainter extends CustomPainter {
  final Rect? selectedRegion;
  final bool isDrawing;

  SelectionPainter({
    this.selectedRegion,
    this.isDrawing = false,
  });

  @override
  void paint(Canvas canvas, Size size) {
    if (selectedRegion == null) return;

    final paint = Paint()
      ..color = Colors.blue.withOpacity(0.2)
      ..style = PaintingStyle.fill;

    final borderPaint = Paint()
      ..color = Colors.blue
      ..style = PaintingStyle.stroke
      ..strokeWidth = 3.0;

    // Draw semi-transparent overlay
    canvas.drawRect(selectedRegion!, paint);
    
    // Draw border
    canvas.drawRect(selectedRegion!, borderPaint);

    // Draw corner handles
    final handlePaint = Paint()
      ..color = Colors.white
      ..style = PaintingStyle.fill;

    final handleBorderPaint = Paint()
      ..color = Colors.blue
      ..style = PaintingStyle.stroke
      ..strokeWidth = 2.0;

    const handleSize = 10.0;
    final corners = [
      Offset(selectedRegion!.left, selectedRegion!.top),
      Offset(selectedRegion!.right, selectedRegion!.top),
      Offset(selectedRegion!.left, selectedRegion!.bottom),
      Offset(selectedRegion!.right, selectedRegion!.bottom),
    ];

    for (final corner in corners) {
      canvas.drawCircle(corner, handleSize, handlePaint);
      canvas.drawCircle(corner, handleSize, handleBorderPaint);
    }

    // Draw center move icon if region is large enough
    if (selectedRegion!.width > 80 && selectedRegion!.height > 80) {
      final center = selectedRegion!.center;
      final iconPaint = Paint()
        ..color = Colors.blue
        ..style = PaintingStyle.stroke
        ..strokeWidth = 2.0;

      // Draw move icon (cross with arrows)
      const arrowSize = 12.0;
      canvas.drawLine(
        Offset(center.dx - arrowSize, center.dy),
        Offset(center.dx + arrowSize, center.dy),
        iconPaint,
      );
      canvas.drawLine(
        Offset(center.dx, center.dy - arrowSize),
        Offset(center.dx, center.dy + arrowSize),
        iconPaint,
      );
    }
  }

  @override
  bool shouldRepaint(SelectionPainter oldDelegate) {
    return oldDelegate.selectedRegion != selectedRegion ||
           oldDelegate.isDrawing != isDrawing;
  }
}
