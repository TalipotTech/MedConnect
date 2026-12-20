import 'package:flutter/gestures.dart' show DragStartBehavior;
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../../../data/repositories/doctor/doctor_prescription_repository.dart';
import '../../../../data/models/prescription_models.dart';
import '../../../../core/network/api_client.dart';
import '../../../../core/constants/api_constants.dart';
import '../../../../core/network/api_error.dart';
import '../../../widgets/refinement_results_card.dart';

/// Doctor-specific prescription view screen
/// Shows a prescription from advanced scanning.
/// Supports refinement (whole image or a region) and enhanced medicine details; the API picks the models.
class DoctorPrescriptionViewScreen extends ConsumerStatefulWidget {
  final String prescriptionId;

  const DoctorPrescriptionViewScreen({
    super.key,
    required this.prescriptionId,
  });

  @override
  ConsumerState<DoctorPrescriptionViewScreen> createState() =>
      _DoctorPrescriptionViewScreenState();
}

class _DoctorPrescriptionViewScreenState
    extends ConsumerState<DoctorPrescriptionViewScreen> {
  late Future<PrescriptionDetailResponse> _prescriptionFuture;
  final TransformationController _transformationController =
      TransformationController();
  bool _isSelectionMode = false;
  Rect? _selectedRegion;
  bool _isRefining = false;
  Offset? _selectionStart;
  Offset? _selectionEnd;
  // The image's own pixel size and the size of the box it is drawn in: the API crops in image
  // pixels, so a region drawn on screen is converted before it is sent.
  Size? _imageSize;
  Size? _imageBoxSize;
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
    final repository = DoctorPrescriptionRepository(ApiClient());
    setState(() {
      _prescriptionFuture = repository.getPrescriptionById(widget.prescriptionId);
    });
  }

  String _getProxyImageUrl(String imageUrl) {
    final imageId = imageUrl.split('/').last;
    final baseUrlWithoutApi = ApiConstants.apiOrigin; // suffix-only strip (Railway host starts with "api")
    return '$baseUrlWithoutApi/api/images/prescription/$imageId';
  }

  Future<void> _refineWholeImage() async {
    setState(() {
      _isRefining = true;
    });

    try {
      final repository = DoctorPrescriptionRepository(ApiClient());
      await repository.refinePrescription(
        prescriptionId: widget.prescriptionId,
        region: null, // null means whole image
      );

      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Prescription refined with advanced scanning'),
            backgroundColor: Colors.green,
          ),
        );

        _loadPrescription();
        setState(() {
          _isRefining = false;
          _selectedRegion = null;
        });
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(friendlyApiError(e, fallback: "We couldn't refine this prescription. Please try again.")),
            backgroundColor: Colors.red,
          ),
        );
        setState(() {
          _isRefining = false;
        });
      }
    }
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

  /// Converts a region drawn over the image viewer into image pixels, allowing for the
  /// BoxFit.contain letterbox and any zoom or pan in the viewer.
  RegionRect _regionInImagePixels(Rect drawn) {
    final image = _imageSize;
    final box = _imageBoxSize;
    if (image == null || box == null || box.isEmpty) {
      return RegionRect(x: drawn.left, y: drawn.top, width: drawn.width, height: drawn.height);
    }
    final fitted = applyBoxFit(BoxFit.contain, image, box);
    final shown = Alignment.center.inscribe(fitted.destination, Offset.zero & box);
    final scene = Rect.fromPoints(
      _transformationController.toScene(drawn.topLeft),
      _transformationController.toScene(drawn.bottomRight),
    ).intersect(shown);
    final scale = image.width / shown.width;
    return RegionRect(
      x: (scene.left - shown.left) * scale,
      y: (scene.top - shown.top) * scale,
      width: scene.width.clamp(0, double.infinity) * scale,
      height: scene.height.clamp(0, double.infinity) * scale,
    );
  }

  Future<void> _refineSelectedRegion() async {
    if (_selectedRegion == null) return;

    setState(() {
      _isRefining = true;
    });

    try {
      final repository = DoctorPrescriptionRepository(ApiClient());
      await repository.refinePrescription(
        prescriptionId: widget.prescriptionId,
        region: _regionInImagePixels(_selectedRegion!),
      );

      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Selected region refined with advanced scanning'),
            backgroundColor: Colors.green,
          ),
        );

        _loadPrescription();
        setState(() {
          _isRefining = false;
          _selectedRegion = null;
          _isSelectionMode = false;
        });
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(friendlyApiError(e, fallback: "We couldn't refine this prescription. Please try again.")),
            backgroundColor: Colors.red,
          ),
        );
        setState(() {
          _isRefining = false;
        });
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: const [
            Text('Prescription Details'),
            Text(
              'Advanced scanning',
              style: TextStyle(fontSize: 12, fontWeight: FontWeight.normal),
            ),
          ],
        ),
        actions: [
          if (!_isRefining)
            PopupMenuButton<String>(
              icon: const Icon(Icons.refresh),
              tooltip: 'Refine OCR',
              onSelected: (value) {
                if (value == 'whole') {
                  _refineWholeImage();
                } else if (value == 'region') {
                  setState(() {
                    _isSelectionMode = true;
                    _selectedRegion = null;
                  });
                }
              },
              itemBuilder: (context) => [
                const PopupMenuItem(
                  value: 'whole',
                  child: ListTile(
                    leading: Icon(Icons.refresh),
                    title: Text('Rescan Whole Image'),
                    subtitle: Text('Advanced scanning'),
                  ),
                ),
                const PopupMenuItem(
                  value: 'region',
                  child: ListTile(
                    leading: Icon(Icons.crop),
                    title: Text('Refine Selected Region'),
                    subtitle: Text('Select area to refine'),
                  ),
                ),
              ],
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
                  const Icon(Icons.error_outline, size: 64, color: Colors.red),
                  const SizedBox(height: 16),
                  Text('Error: ${snapshot.error}'),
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

          return SingleChildScrollView(
            // While a region is being selected, the drag draws the box instead of scrolling the page.
            physics: _isSelectionMode ? const NeverScrollableScrollPhysics() : null,
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                // Prescription Image with refinement overlay
                _buildPrescriptionImage(prescription),

                // Selection mode controls
                if (_isSelectionMode) _buildSelectionModeControls(),

                // Refinement status
                if (_isRefining) _buildRefinementStatus(),

                // Results of earlier refinements (kept apart from the original reading)
                if (prescription.ocrData.refinementHistory?.isNotEmpty ?? false)
                  RefinementResultsCard(history: prescription.ocrData.refinementHistory!),

                // Prescription Details
                _buildPrescriptionDetails(prescription),

                // Medicines List
                _buildMedicinesList(prescription),
              ],
            ),
          );
        },
      ),
    );
  }

  Widget _buildPrescriptionImage(PrescriptionDetailResponse prescription) {
    return Card(
      margin: const EdgeInsets.all(16),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Padding(
            padding: const EdgeInsets.all(12),
            child: Row(
              children: [
                const Icon(Icons.image, size: 20),
                const SizedBox(width: 8),
                const Text(
                  'Prescription Image',
                  style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
                ),
                const Spacer(),
                if (_isSelectionMode)
                  Chip(
                    label: const Text('SELECT REGION'),
                    backgroundColor: Colors.blue,
                    labelStyle: const TextStyle(color: Colors.white),
                  ),
              ],
            ),
          ),
          LayoutBuilder(
            builder: (context, constraints) {
              final imageUrl = _getProxyImageUrl(prescription.imageUrl);
              _watchImageSize(imageUrl);
              return Stack(
                children: [
                  InteractiveViewer(
                    transformationController: _transformationController,
                    minScale: 0.5,
                    maxScale: 4.0,
                    child: Image.network(
                      imageUrl,
                      fit: BoxFit.contain,
                      loadingBuilder: (context, child, loadingProgress) {
                        if (loadingProgress == null) return child;
                        return const Center(child: CircularProgressIndicator());
                      },
                    ),
                  ),
                  // In selection mode this layer sits over the viewer, so a drag draws a region
                  // instead of panning the image.
                  Positioned.fill(
                    child: Builder(builder: (context) {
                      final overlay = CustomPaint(
                        painter: _selectedRegion != null ? _SelectionPainter(_selectedRegion!) : null,
                        child: const SizedBox.expand(),
                      );
                      if (!_isSelectionMode) return IgnorePointer(child: overlay);
                      return GestureDetector(
                        behavior: HitTestBehavior.opaque,
                        // Start the box where the finger went down, not after the drag slop.
                        dragStartBehavior: DragStartBehavior.down,
                        onPanStart: _onPanStart,
                        onPanUpdate: _onPanUpdate,
                        onPanEnd: (details) {
                          final box = context.findRenderObject() as RenderBox?;
                          if (box != null) _imageBoxSize = box.size;
                          _onPanEnd(details);
                        },
                        child: overlay,
                      );
                    }),
                  ),
                ],
              );
            },
          ),
        ],
      ),
    );
  }

  void _onPanStart(DragStartDetails details) {
    setState(() {
      _selectionStart = details.localPosition;
      _selectionEnd = details.localPosition;
    });
  }

  void _onPanUpdate(DragUpdateDetails details) {
    setState(() {
      _selectionEnd = details.localPosition;
      if (_selectionStart != null) {
        _selectedRegion = Rect.fromPoints(_selectionStart!, _selectionEnd!);
      }
    });
  }

  void _onPanEnd(DragEndDetails details) {
    // Selection complete
  }

  Widget _buildSelectionModeControls() {
    return Container(
      margin: const EdgeInsets.symmetric(horizontal: 16),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: Colors.blue.shade50,
        borderRadius: BorderRadius.circular(8),
      ),
      child: Row(
        children: [
          const Icon(Icons.info_outline, color: Colors.blue),
          const SizedBox(width: 12),
          const Expanded(
            child: Text(
              'Drag to select a region on the prescription image',
              style: TextStyle(fontSize: 14),
            ),
          ),
          TextButton(
            onPressed: () {
              setState(() {
                _isSelectionMode = false;
                _selectedRegion = null;
              });
            },
            child: const Text('Cancel'),
          ),
          if (_selectedRegion != null)
            ElevatedButton(
              onPressed: _refineSelectedRegion,
              child: const Text('Refine'),
            ),
        ],
      ),
    );
  }

  Widget _buildRefinementStatus() {
    return Container(
      margin: const EdgeInsets.all(16),
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: Colors.orange.shade50,
        borderRadius: BorderRadius.circular(8),
      ),
      child: const Row(
        children: [
          CircularProgressIndicator(),
          SizedBox(width: 16),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  'Refining with advanced scanning...',
                  style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
                ),
                SizedBox(height: 4),
                Text(
                  'This may take a few seconds',
                  style: TextStyle(fontSize: 14, color: Colors.black54),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildPrescriptionDetails(PrescriptionDetailResponse prescription) {
    return Card(
      margin: const EdgeInsets.all(16),
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text(
              'Prescription Details',
              style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold),
            ),
            const Divider(),
            if (prescription.ocrData.doctorName != null)
              _InfoRow('Doctor', prescription.ocrData.doctorName),
            if (prescription.ocrData.patientName != null)
              _InfoRow('Patient', prescription.ocrData.patientName),
            if (prescription.ocrData.patientAge != null)
              _InfoRow('Age', prescription.ocrData.patientAge),
            if (prescription.ocrData.prescriptionDate != null)
              _InfoRow('Date', prescription.ocrData.prescriptionDate),
            if (prescription.ocrData.diagnosis != null)
              _InfoRow('Diagnosis', prescription.ocrData.diagnosis),
          ],
        ),
      ),
    );
  }

  Widget _buildMedicinesList(PrescriptionDetailResponse prescription) {
    return Card(
      margin: const EdgeInsets.all(16),
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                const Text(
                  'Medicines',
                  style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold),
                ),
                const SizedBox(width: 12),
                Chip(
                  label: Text('${prescription.medicines.length}'),
                  backgroundColor: Colors.blue,
                  labelStyle: const TextStyle(color: Colors.white),
                ),
              ],
            ),
            const Divider(),
            ...prescription.medicines.asMap().entries.map((entry) {
              final index = entry.key;
              final medicine = entry.value;
              return _MedicineCard(
                index: index,
                medicine: medicine,
                onTap: () {
                  // Navigate to enhanced medicine detail
                  context.push('/enhanced-medicine-detail', extra: {
                    'medicineName': medicine.name,
                    'patientAge': prescription.ocrData.patientAge != null
                        ? int.tryParse(prescription.ocrData.patientAge!)
                        : null,
                  });
                },
              );
            }).toList(),
          ],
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
            width: 100,
            child: Text(
              label,
              style: const TextStyle(
                fontWeight: FontWeight.w600,
                color: Colors.black54,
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

class _MedicineCard extends StatelessWidget {
  final int index;
  final MedicineDetail medicine;
  final VoidCallback onTap;

  const _MedicineCard({
    required this.index,
    required this.medicine,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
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
                  CircleAvatar(
                    backgroundColor: Colors.blue,
                    child: Text(
                      '${index + 1}',
                      style: const TextStyle(color: Colors.white),
                    ),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          medicine.name,
                          style: const TextStyle(
                            fontSize: 16,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                        if (medicine.genericName != null &&
                            medicine.genericName != medicine.name)
                          Text(
                            medicine.genericName!,
                            style: TextStyle(
                              fontSize: 13,
                              color: Colors.grey[600],
                              fontStyle: FontStyle.italic,
                            ),
                          ),
                      ],
                    ),
                  ),
                  const Icon(Icons.chevron_right),
                ],
              ),
              if (medicine.dosage != null ||
                  medicine.frequency != null ||
                  medicine.duration != null) ...[
                const SizedBox(height: 12),
                Wrap(
                  spacing: 8,
                  runSpacing: 8,
                  children: [
                    if (medicine.dosage != null)
                      _InfoChip(
                        icon: Icons.medication,
                        label: medicine.dosage!,
                        color: Colors.blue,
                      ),
                    if (medicine.frequency != null)
                      _InfoChip(
                        icon: Icons.schedule,
                        label: medicine.frequency!,
                        color: Colors.green,
                      ),
                    if (medicine.duration != null)
                      _InfoChip(
                        icon: Icons.calendar_today,
                        label: medicine.duration!,
                        color: Colors.orange,
                      ),
                  ],
                ),
              ],
              if (medicine.instructions != null) ...[
                const SizedBox(height: 8),
                Container(
                  padding: const EdgeInsets.all(8),
                  decoration: BoxDecoration(
                    color: Colors.amber.shade50,
                    borderRadius: BorderRadius.circular(4),
                  ),
                  child: Row(
                    children: [
                      const Icon(Icons.info_outline,
                          size: 16, color: Colors.orange),
                      const SizedBox(width: 8),
                      Expanded(
                        child: Text(
                          medicine.instructions!,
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

class _InfoChip extends StatelessWidget {
  final IconData icon;
  final String label;
  final Color color;

  const _InfoChip({
    required this.icon,
    required this.label,
    required this.color,
  });

  @override
  Widget build(BuildContext context) {
    return Chip(
      avatar: Icon(icon, size: 16, color: color),
      label: Text(label),
      backgroundColor: color.withOpacity(0.1),
      labelStyle: TextStyle(fontSize: 12, color: color),
      visualDensity: VisualDensity.compact,
    );
  }
}

class _SelectionPainter extends CustomPainter {
  final Rect rect;

  _SelectionPainter(this.rect);

  @override
  void paint(Canvas canvas, Size size) {
    final paint = Paint()
      ..color = Colors.blue.withOpacity(0.3)
      ..style = PaintingStyle.fill;

    final borderPaint = Paint()
      ..color = Colors.blue
      ..style = PaintingStyle.stroke
      ..strokeWidth = 2.0;

    canvas.drawRect(rect, paint);
    canvas.drawRect(rect, borderPaint);
  }

  @override
  bool shouldRepaint(_SelectionPainter oldDelegate) {
    return oldDelegate.rect != rect;
  }
}
