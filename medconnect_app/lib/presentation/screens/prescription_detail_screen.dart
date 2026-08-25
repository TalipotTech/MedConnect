import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/constants/api_constants.dart';
import '../../data/models/prescription_models.dart';
import '../../data/repositories/prescription_repository.dart';
import '../widgets/app_layout.dart';
import '../widgets/breadcrumbs.dart';

class PrescriptionDetailScreen extends ConsumerStatefulWidget {
  final int prescriptionId;

  const PrescriptionDetailScreen({
    super.key,
    required this.prescriptionId,
  });

  @override
  ConsumerState<PrescriptionDetailScreen> createState() =>
      _PrescriptionDetailScreenState();
}

class _PrescriptionDetailScreenState
    extends ConsumerState<PrescriptionDetailScreen> {
  late Future<PrescriptionDetailResponse> _prescriptionFuture;

  @override
  void initState() {
    super.initState();
    _loadPrescription();
  }

  void _loadPrescription() {
    final repository = ref.read(prescriptionRepositoryProvider);
    setState(() {
      _prescriptionFuture = repository.getPrescriptionById(widget.prescriptionId);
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
          label: 'Prescriptions',
          route: '/prescriptions',
          icon: Icons.medication,
        ),
        BreadcrumbItem(
          label: 'Prescription #${widget.prescriptionId}',
          icon: Icons.description,
        ),
      ],
      child: Scaffold(
        appBar: AppBar(
          title: const Text('Prescription Details'),
          elevation: 0,
          actions: [
            IconButton(
              icon: const Icon(Icons.share),
              onPressed: () {
                // TODO: Implement share with pharmacy
                _showShareDialog(context);
              },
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
                  Icon(Icons.error_outline,
                      size: 64, color: Colors.red[300]),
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

          return SingleChildScrollView(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                // Prescription Image
                ClipRRect(
                  borderRadius: BorderRadius.circular(12),
                  child: Image.network(
                    ApiConstants.resolveMediaUrl(prescription.imageUrl),
                    fit: BoxFit.cover,
                    width: double.infinity,
                    height: 200,
                    loadingBuilder: (context, child, loadingProgress) {
                      if (loadingProgress == null) return child;
                      return Container(
                        height: 200,
                        color: Colors.grey[200],
                        child: Center(
                          child: CircularProgressIndicator(
                            value: loadingProgress.expectedTotalBytes != null
                                ? loadingProgress.cumulativeBytesLoaded /
                                    loadingProgress.expectedTotalBytes!
                                : null,
                          ),
                        ),
                      );
                    },
                    errorBuilder: (context, error, stackTrace) {
                      print('Image load error: $error');
                      print('Image URL: ${prescription.imageUrl}');
                      return Container(
                        height: 200,
                        color: Colors.grey[300],
                        child: Center(
                          child: Column(
                            mainAxisAlignment: MainAxisAlignment.center,
                            children: [
                              const Icon(Icons.broken_image, size: 64, color: Colors.grey),
                              const SizedBox(height: 8),
                              Text(
                                'Failed to load image',
                                style: Theme.of(context).textTheme.bodySmall,
                              ),
                            ],
                          ),
                        ),
                      );
                    },
                  ),
                ),
                const SizedBox(height: 24),

                // Patient & Doctor Info
                _InfoSection(
                  title: 'Patient',
                  value: prescription.patientName,
                  icon: Icons.person,
                ),
                const SizedBox(height: 12),
                _InfoSection(
                  title: 'Doctor',
                  value: prescription.doctorName,
                  icon: Icons.medical_services,
                ),
                if (prescription.consultationDate != null) ...[
                  const SizedBox(height: 12),
                  _InfoSection(
                    title: 'Date',
                    value: _formatDate(prescription.consultationDate!),
                    icon: Icons.calendar_today,
                  ),
                ],
                const SizedBox(height: 24),

                // Status
                Text(
                  'Status',
                  style: Theme.of(context).textTheme.titleMedium,
                ),
                const SizedBox(height: 8),
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
                  decoration: BoxDecoration(
                    color: _getStatusColor(prescription.status).withOpacity(0.1),
                    borderRadius: BorderRadius.circular(8),
                  ),
                  child: Text(
                    _formatStatus(prescription.status),
                    style: TextStyle(
                      color: _getStatusColor(prescription.status),
                      fontWeight: FontWeight.bold,
                    ),
                  ),
                ),
                const SizedBox(height: 24),

                // Medicines List
                Text(
                  'Medicines (${prescription.extractedData.medicines.length})',
                  style: Theme.of(context).textTheme.titleMedium,
                ),
                const SizedBox(height: 12),
                ...prescription.extractedData.medicines.map((medicine) {
                  return _MedicineCard(medicine: medicine);
                }).toList(),

                // Pharmacy Info (if shared)
                if (prescription.sharedWithPharmacy != null) ...[
                  const SizedBox(height: 24),
                  Card(
                    color: Colors.blue[50],
                    child: Padding(
                      padding: const EdgeInsets.all(16),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Row(
                            children: [
                              Icon(Icons.local_pharmacy, color: Colors.blue[700]),
                              const SizedBox(width: 8),
                              Text(
                                'Shared with Pharmacy',
                                style: Theme.of(context).textTheme.titleSmall?.copyWith(
                                      color: Colors.blue[900],
                                    ),
                              ),
                            ],
                          ),
                          const SizedBox(height: 8),
                          Text(prescription.sharedWithPharmacy!),
                          if (prescription.sharedAt != null) ...[
                            const SizedBox(height: 4),
                            Text(
                              'Shared on ${_formatDate(prescription.sharedAt!)}',
                              style: Theme.of(context).textTheme.bodySmall,
                            ),
                          ],
                          if (prescription.deliveryAddress != null) ...[
                            const SizedBox(height: 8),
                            Text(
                              'Delivery Address:',
                              style: Theme.of(context).textTheme.bodySmall?.copyWith(
                                    fontWeight: FontWeight.bold,
                                  ),
                            ),
                            Text(
                              prescription.deliveryAddress!,
                              style: Theme.of(context).textTheme.bodySmall,
                            ),
                          ],
                        ],
                      ),
                    ),
                  ),
                ],
              ],
            ),
          );
        },
      ),
      ),
    );
  }

  void _showShareDialog(BuildContext context) {
    // TODO: Implement pharmacy selection and sharing
    showDialog(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('Share with Pharmacy'),
        content: const Text('This feature will be implemented soon'),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context),
            child: const Text('OK'),
          ),
        ],
      ),
    );
  }

  Color _getStatusColor(String status) {
    switch (status.toLowerCase()) {
      case 'created':
        return Colors.blue;
      case 'sharedwithpharmacy':
        return Colors.orange;
      case 'filled':
        return Colors.green;
      case 'cancelled':
        return Colors.red;
      default:
        return Colors.grey;
    }
  }

  String _formatStatus(String status) {
    switch (status.toLowerCase()) {
      case 'created':
        return 'Created';
      case 'sharedwithpharmacy':
        return 'Shared with Pharmacy';
      case 'filled':
        return 'Filled';
      case 'cancelled':
        return 'Cancelled';
      default:
        return status;
    }
  }

  String _formatDate(String dateStr) {
    try {
      final date = DateTime.parse(dateStr);
      return '${date.day}/${date.month}/${date.year}';
    } catch (e) {
      return dateStr;
    }
  }
}

class _InfoSection extends StatelessWidget {
  final String title;
  final String value;
  final IconData icon;

  const _InfoSection({
    required this.title,
    required this.value,
    required this.icon,
  });

  @override
  Widget build(BuildContext context) {
    return Row(
      children: [
        Icon(icon, size: 20, color: Colors.grey),
        const SizedBox(width: 8),
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                title,
                style: Theme.of(context).textTheme.bodySmall?.copyWith(
                      color: Colors.grey,
                    ),
              ),
              Text(
                value,
                style: Theme.of(context).textTheme.bodyLarge,
              ),
            ],
          ),
        ),
      ],
    );
  }
}

class _MedicineCard extends StatelessWidget {
  final Medicine medicine;

  const _MedicineCard({required this.medicine});

  @override
  Widget build(BuildContext context) {
    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Expanded(
                  child: Text(
                    medicine.drugName ?? 'Unknown Medicine',
                    style: Theme.of(context).textTheme.titleMedium,
                  ),
                ),
                if (medicine.strength != null && medicine.strength!.isNotEmpty)
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                    decoration: BoxDecoration(
                      color: Colors.blue[50],
                      borderRadius: BorderRadius.circular(4),
                    ),
                    child: Text(
                      medicine.strength!,
                      style: TextStyle(
                        color: Colors.blue[900],
                        fontSize: 12,
                        fontWeight: FontWeight.bold,
                      ),
                    ),
                  ),
              ],
            ),
            const SizedBox(height: 8),
            if (medicine.frequency != null && medicine.frequency!.isNotEmpty)
              _DetailRow(
                label: 'Frequency',
                value: medicine.frequency!,
                icon: Icons.schedule,
              ),
            if (medicine.duration != null && medicine.duration!.isNotEmpty)
              _DetailRow(
                label: 'Duration',
                value: medicine.duration!,
                icon: Icons.calendar_month,
              ),
            if (medicine.instructions != null && medicine.instructions!.isNotEmpty)
              _DetailRow(
                label: 'Instructions',
                value: medicine.instructions!,
                icon: Icons.info_outline,
              ),
          ],
        ),
      ),
    );
  }
}

class _DetailRow extends StatelessWidget {
  final String label;
  final String value;
  final IconData icon;

  const _DetailRow({
    required this.label,
    required this.value,
    required this.icon,
  });

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(top: 4),
      child: Row(
        children: [
          Icon(icon, size: 16, color: Colors.grey),
          const SizedBox(width: 8),
          Text(
            '$label: ',
            style: Theme.of(context).textTheme.bodySmall?.copyWith(
                  color: Colors.grey,
                ),
          ),
          Expanded(
            child: Text(
              value,
              style: Theme.of(context).textTheme.bodyMedium,
            ),
          ),
        ],
      ),
    );
  }
}
