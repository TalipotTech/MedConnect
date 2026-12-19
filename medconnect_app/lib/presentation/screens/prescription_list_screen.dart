import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../data/models/prescription_models.dart';
import '../../data/repositories/prescription_repository.dart';
import '../../data/repositories/doctor/doctor_prescription_repository.dart';
import '../../core/network/api_client.dart';
import '../../core/providers/auth_provider.dart';
import 'prescription_scan_screen.dart';

/// A row in the list: a scanned prescription, or a doctor's advanced scan (opened in the doctor
/// view, where it can be refined and its refined results are shown).
class _ListEntry {
  final PrescriptionSummary summary;
  final bool doctorScan;

  const _ListEntry(this.summary, {this.doctorScan = false});
}

class PrescriptionListScreen extends ConsumerStatefulWidget {
  final int patientId;
  final String patientName;

  const PrescriptionListScreen({
    super.key,
    required this.patientId,
    required this.patientName,
  });

  @override
  ConsumerState<PrescriptionListScreen> createState() => _PrescriptionListScreenState();
}

class _PrescriptionListScreenState extends ConsumerState<PrescriptionListScreen> {
  late Future<List<_ListEntry>> _prescriptionsFuture;

  bool get _isDoctor => ref.read(authStateProvider).user?.role.toLowerCase() == 'doctor';

  @override
  void initState() {
    super.initState();
    _loadPrescriptions();
  }

  void _loadPrescriptions() {
    setState(() {
      _prescriptionsFuture = _fetch();
    });
  }

  Future<List<_ListEntry>> _fetch() async {
    final repository = ref.read(prescriptionRepositoryProvider);
    final scanned = repository.getPatientPrescriptions(widget.patientId);
    // Doctors also see the patient's advanced scans, newest first, above the other prescriptions.
    // If they can't be loaded, the rest of the list still shows.
    final doctorScans = _isDoctor
        ? DoctorPrescriptionRepository(ApiClient())
            .getPatientScans(widget.patientId)
            .catchError((Object _) => <PrescriptionSummary>[])
        : Future.value(<PrescriptionSummary>[]);
    return [
      ...(await doctorScans).map((s) => _ListEntry(s, doctorScan: true)),
      ...(await scanned).map((s) => _ListEntry(s)),
    ];
  }

  Future<void> _scanNew() async {
    if (_isDoctor) {
      // Advanced scanning (with refine); the list reloads when the doctor comes back.
      await context.push('/doctor-prescription-scan/${widget.patientId}');
    } else {
      final result = await Navigator.push(
        context,
        MaterialPageRoute(builder: (context) => PrescriptionScanScreen(patientId: widget.patientId)),
      );
      if (result != true) return;
    }
    if (mounted) _loadPrescriptions();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text('Prescriptions - ${widget.patientName}'),
        elevation: 0,
      ),
      body: RefreshIndicator(
        onRefresh: () async {
          _loadPrescriptions();
        },
        child: FutureBuilder<List<_ListEntry>>(
          future: _prescriptionsFuture,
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
                      'Error loading prescriptions',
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
                      onPressed: _loadPrescriptions,
                      child: const Text('Retry'),
                    ),
                  ],
                ),
              );
            }

            final prescriptions = snapshot.data ?? [];

            if (prescriptions.isEmpty) {
              return Center(
                child: Column(
                  mainAxisAlignment: MainAxisAlignment.center,
                  children: [
                    Icon(Icons.description_outlined, size: 64, color: Colors.grey[400]),
                    const SizedBox(height: 16),
                    Text(
                      'No prescriptions found',
                      style: Theme.of(context).textTheme.titleMedium,
                    ),
                    const SizedBox(height: 8),
                    Text(
                      'Scan a prescription to get started',
                      style: Theme.of(context).textTheme.bodySmall,
                    ),
                  ],
                ),
              );
            }

            return ListView.builder(
              padding: const EdgeInsets.all(16),
              itemCount: prescriptions.length,
              itemBuilder: (context, index) {
                final entry = prescriptions[index];
                final prescription = entry.summary;
                return _PrescriptionCard(
                  prescription: prescription,
                  doctorScan: entry.doctorScan,
                  onTap: () async {
                    if (entry.doctorScan) {
                      await context.push('/doctor-prescription-view/${prescription.id}');
                      if (mounted) _loadPrescriptions();
                      return;
                    }
                    // PrescriptionSummary.id is the MongoDB ObjectId (String); open the
                    // scanned-prescription viewer like pharmacy_prescription_list_screen does.
                    // (Phase 0.7 compile fix — was passing a String to PrescriptionDetailScreen's int id.)
                    final result = await context.push('/prescription/view/${prescription.id}');
                    if (result == true) {
                      _loadPrescriptions();
                    }
                  },
                );
              },
            );
          },
        ),
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: _scanNew,
        icon: const Icon(Icons.camera_alt),
        label: const Text('Scan new prescription'),
      ),
    );
  }
}

class _PrescriptionCard extends StatelessWidget {
  final PrescriptionSummary prescription;
  final bool doctorScan;
  final VoidCallback onTap;

  const _PrescriptionCard({
    required this.prescription,
    required this.onTap,
    this.doctorScan = false,
  });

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

  @override
  Widget build(BuildContext context) {
    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(12),
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                    decoration: BoxDecoration(
                      color: _getStatusColor(prescription.status).withOpacity(0.1),
                      borderRadius: BorderRadius.circular(16),
                    ),
                    child: Text(
                      _formatStatus(prescription.status),
                      style: TextStyle(
                        color: _getStatusColor(prescription.status),
                        fontWeight: FontWeight.bold,
                        fontSize: 12,
                      ),
                    ),
                  ),
                  if (doctorScan) ...[
                    const SizedBox(width: 8),
                    Container(
                      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                      decoration: BoxDecoration(
                        color: Colors.indigo.withValues(alpha: 0.1),
                        borderRadius: BorderRadius.circular(16),
                      ),
                      child: const Text(
                        'Advanced scan',
                        style: TextStyle(color: Colors.indigo, fontWeight: FontWeight.bold, fontSize: 12),
                      ),
                    ),
                  ],
                  const Spacer(),
                  Text(
                    prescription.consultationDate != null
                        ? _formatDate(prescription.consultationDate!)
                        : 'No date',
                    style: Theme.of(context).textTheme.bodySmall,
                  ),
                ],
              ),
              const SizedBox(height: 12),
              Row(
                children: [
                  const Icon(Icons.person, size: 20, color: Colors.grey),
                  const SizedBox(width: 8),
                  Expanded(
                    child: Text(
                      prescription.doctorName,
                      style: Theme.of(context).textTheme.titleMedium,
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 8),
              Row(
                children: [
                  const Icon(Icons.medication, size: 20, color: Colors.grey),
                  const SizedBox(width: 8),
                  Text(
                    '${prescription.medicineCount} medicine${prescription.medicineCount != 1 ? 's' : ''}',
                    style: Theme.of(context).textTheme.bodyMedium,
                  ),
                ],
              ),
              if (prescription.pharmacyName != null) ...[
                const SizedBox(height: 8),
                Row(
                  children: [
                    const Icon(Icons.local_pharmacy, size: 20, color: Colors.grey),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(
                        prescription.pharmacyName!,
                        style: Theme.of(context).textTheme.bodySmall,
                      ),
                    ),
                  ],
                ),
              ],
            ],
          ),
        ),
      ),
    );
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
