import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../data/models/prescription_models.dart';
import '../../data/repositories/prescription_repository.dart';

/// Gemini's own read-quality label ("High", "Good", "Fair", "Poor") as a coloured chip.
class ScanQualityBadge extends StatelessWidget {
  final String? quality;

  const ScanQualityBadge(this.quality, {super.key});

  static MaterialColor colorFor(String? quality) {
    switch (quality?.toLowerCase()) {
      case 'high':
      case 'excellent':
        return Colors.green;
      case 'good':
        return Colors.blue;
      case 'fair':
      case 'medium':
      case 'moderate':
        return Colors.orange;
      case 'poor':
      case 'low':
        return Colors.red;
      default:
        return Colors.grey;
    }
  }

  @override
  Widget build(BuildContext context) {
    final color = colorFor(quality);
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
      decoration: BoxDecoration(
        color: color.withValues(alpha: 0.12),
        borderRadius: BorderRadius.circular(12),
        border: Border.all(color: color.withValues(alpha: 0.5)),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(Icons.document_scanner_outlined, size: 12, color: color[800]),
          const SizedBox(width: 4),
          Text(
            quality == null || quality!.isEmpty ? 'Read: ?' : 'Read: $quality',
            style: TextStyle(fontSize: 11, fontWeight: FontWeight.w600, color: color[800]),
          ),
        ],
      ),
    );
  }
}

/// Small grey/amber pill, e.g. "2 scans" or "Most details".
class ScanInfoChip extends StatelessWidget {
  final String label;
  final IconData icon;
  final MaterialColor color;

  const ScanInfoChip(this.label, {super.key, required this.icon, this.color = Colors.blueGrey});

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
      decoration: BoxDecoration(
        color: color.withValues(alpha: 0.12),
        borderRadius: BorderRadius.circular(12),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(icon, size: 12, color: color[800]),
          const SizedBox(width: 4),
          Text(label, style: TextStyle(fontSize: 11, fontWeight: FontWeight.w600, color: color[800])),
        ],
      ),
    );
  }
}

/// On a prescription's details screen: every scan of the same prescription with its quality
/// markers, so the pharmacist can open the better one or compare two. Hidden when there is
/// only one scan (or the list cannot be loaded).
class PrescriptionRescansCard extends ConsumerStatefulWidget {
  final String prescriptionId;

  const PrescriptionRescansCard({super.key, required this.prescriptionId});

  @override
  ConsumerState<PrescriptionRescansCard> createState() => _PrescriptionRescansCardState();
}

class _PrescriptionRescansCardState extends ConsumerState<PrescriptionRescansCard> {
  late Future<List<ScanQualitySummary>> _future;

  @override
  void initState() {
    super.initState();
    _future = ref
        .read(prescriptionRepositoryProvider)
        .getRescans(widget.prescriptionId)
        .catchError((_) => <ScanQualitySummary>[]);
  }

  String _formatTime(DateTime t) {
    final hour = t.hour % 12 == 0 ? 12 : t.hour % 12;
    final amPm = t.hour < 12 ? 'AM' : 'PM';
    return '${t.day}/${t.month}/${t.year} $hour:${t.minute.toString().padLeft(2, '0')} $amPm';
  }

  @override
  Widget build(BuildContext context) {
    return FutureBuilder<List<ScanQualitySummary>>(
      future: _future,
      builder: (context, snapshot) {
        final scans = snapshot.data ?? const <ScanQualitySummary>[];
        if (scans.length < 2) return const SizedBox.shrink();

        return Card(
          color: Colors.amber.shade50,
          margin: const EdgeInsets.only(bottom: 16),
          child: Padding(
            padding: const EdgeInsets.all(12),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Row(
                  children: [
                    Icon(Icons.copy_all, color: Colors.amber.shade900),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(
                        'Scanned ${scans.length} times',
                        style: Theme.of(context).textTheme.titleMedium?.copyWith(
                              fontWeight: FontWeight.bold,
                              color: Colors.amber.shade900,
                            ),
                      ),
                    ),
                  ],
                ),
                const SizedBox(height: 4),
                Text(
                  'Each scan can read the page differently. Compare them to see what differs.',
                  style: TextStyle(fontSize: 12, color: Colors.grey[700]),
                ),
                const SizedBox(height: 8),
                for (var i = 0; i < scans.length; i++)
                  _buildScanRow(context, scans[i], scans.length - i, scans.length),
              ],
            ),
          ),
        );
      },
    );
  }

  Widget _buildScanRow(BuildContext context, ScanQualitySummary scan, int number, int total) {
    final isCurrent = scan.id == widget.prescriptionId;
    return Container(
      margin: const EdgeInsets.only(top: 6),
      padding: const EdgeInsets.all(10),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(8),
        border: Border.all(
          color: isCurrent ? Theme.of(context).primaryColor : Colors.grey.shade300,
          width: isCurrent ? 2 : 1,
        ),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Expanded(
                child: Text(
                  'Scan $number of $total · ${_formatTime(scan.scannedAt)}',
                  style: const TextStyle(fontWeight: FontWeight.w600, fontSize: 13),
                ),
              ),
              if (isCurrent)
                Text('Viewing',
                    style: TextStyle(fontSize: 11, color: Theme.of(context).primaryColor)),
            ],
          ),
          const SizedBox(height: 6),
          Wrap(
            spacing: 6,
            runSpacing: 4,
            children: [
              ScanQualityBadge(scan.ocrQuality),
              ScanInfoChip('${scan.detailsFound} details', icon: Icons.checklist),
              if (scan.mostDetails)
                const ScanInfoChip('Most details', icon: Icons.star, color: Colors.green),
            ],
          ),
          const SizedBox(height: 4),
          Text(
            '${scan.medicineCount} medicines · ${scan.diagnosisCount} diagnoses · ${scan.labTestCount} lab tests',
            style: TextStyle(fontSize: 12, color: Colors.grey[700]),
          ),
          if (!isCurrent)
            Padding(
              padding: const EdgeInsets.only(top: 6),
              child: Wrap(
                spacing: 8,
                children: [
                  OutlinedButton.icon(
                    onPressed: () => context.push(
                        '/prescription/compare/${widget.prescriptionId}/${scan.id}'),
                    icon: const Icon(Icons.compare_arrows, size: 18),
                    label: const Text('Compare'),
                    style: OutlinedButton.styleFrom(visualDensity: VisualDensity.compact),
                  ),
                  TextButton.icon(
                    onPressed: () => context.push('/prescription/view/${scan.id}'),
                    icon: const Icon(Icons.open_in_new, size: 18),
                    label: const Text('Open'),
                    style: TextButton.styleFrom(visualDensity: VisualDensity.compact),
                  ),
                ],
              ),
            ),
        ],
      ),
    );
  }
}
