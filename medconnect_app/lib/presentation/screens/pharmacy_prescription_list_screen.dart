import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../data/models/prescription_models.dart';
import '../../data/repositories/prescription_repository.dart';
import '../../core/providers/auth_provider.dart';
import '../widgets/app_layout.dart';
import '../widgets/breadcrumbs.dart';

class PharmacyPrescriptionListScreen extends ConsumerStatefulWidget {
  const PharmacyPrescriptionListScreen({super.key});

  @override
  ConsumerState<PharmacyPrescriptionListScreen> createState() => _PharmacyPrescriptionListScreenState();
}

class _PharmacyPrescriptionListScreenState extends ConsumerState<PharmacyPrescriptionListScreen> {
  List<ProviderPrescriptionListItem> _prescriptions = [];
  bool _isLoading = true;
  String? _error;
  bool _savedOnly = true;

  List<ProviderPrescriptionListItem> get _visiblePrescriptions => _savedOnly
      ? _prescriptions.where((p) => p.status.toLowerCase() == 'saved').toList()
      : _prescriptions;

  @override
  void initState() {
    super.initState();
    _loadPrescriptions();
  }

  Future<void> _loadPrescriptions() async {
    setState(() {
      _isLoading = true;
      _error = null;
    });

    try {
      final authState = ref.read(authProvider);
      var profileId = authState?.user?.profileId;

      // After an app restart or page reload the in-memory auth state is
      // empty while the stored token is still valid, so ask the API.
      if (profileId == null) {
        final user = await ref.read(authRepositoryProvider).getCurrentUser();
        profileId = user.profileId;
      }

      if (profileId == null) {
        throw Exception('User profile not found. Please login again.');
      }

      print('[Prescription List] Loading prescriptions for provider ID: $profileId');

      final repository = ref.read(prescriptionRepositoryProvider);
      final prescriptions = await repository.getProviderPrescriptions(profileId.toString());

      print('[Prescription List] Loaded ${prescriptions.length} prescriptions');

      setState(() {
        _prescriptions = prescriptions;
        _isLoading = false;
      });
    } catch (e) {
      print('[Prescription List] Error: $e');
      setState(() {
        _error = e.toString();
        _isLoading = false;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    return AppLayout(
      breadcrumbs: const [
        BreadcrumbItem(
          label: 'Pharmacy Dashboard',
          icon: Icons.local_pharmacy,
        ),
        BreadcrumbItem(
          label: 'Prescriptions',
          icon: Icons.receipt_long,
        ),
      ],
      child: SingleChildScrollView(
        padding: const EdgeInsets.all(16.0),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            // Header
            Row(
              children: [
                Icon(Icons.receipt_long, size: 32, color: Theme.of(context).primaryColor),
                const SizedBox(width: 16),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        _savedOnly ? 'Saved Prescriptions' : 'Scanned Prescriptions',
                        style: Theme.of(context).textTheme.headlineSmall,
                      ),
                      const SizedBox(height: 4),
                      Text(
                        '${_visiblePrescriptions.length} prescriptions found',
                        style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                              color: Colors.grey[600],
                            ),
                      ),
                    ],
                  ),
                ),
                IconButton(
                  icon: const Icon(Icons.refresh),
                  onPressed: _loadPrescriptions,
                  tooltip: 'Refresh',
                ),
              ],
            ),
            
            const SizedBox(height: 12),

            // Saved / All filter
            Wrap(
              spacing: 8,
              children: [
                ChoiceChip(
                  label: const Text('Saved'),
                  selected: _savedOnly,
                  onSelected: (_) => setState(() => _savedOnly = true),
                ),
                ChoiceChip(
                  label: const Text('All scans'),
                  selected: !_savedOnly,
                  onSelected: (_) => setState(() => _savedOnly = false),
                ),
              ],
            ),

            const SizedBox(height: 16),

            // Content
            if (_isLoading)
              const Center(
                child: Padding(
                  padding: EdgeInsets.all(32.0),
                  child: CircularProgressIndicator(),
                ),
              )
            else if (_error != null)
              Card(
                color: Colors.red[50],
                child: Padding(
                  padding: const EdgeInsets.all(16.0),
                  child: Column(
                    children: [
                      const Icon(Icons.error_outline, color: Colors.red, size: 48),
                      const SizedBox(height: 16),
                      Text(
                        'Error loading prescriptions',
                        style: Theme.of(context).textTheme.titleMedium,
                      ),
                      const SizedBox(height: 8),
                      Text(
                        _error!,
                        style: TextStyle(color: Colors.grey[700]),
                        textAlign: TextAlign.center,
                      ),
                      const SizedBox(height: 16),
                      ElevatedButton.icon(
                        onPressed: _loadPrescriptions,
                        icon: const Icon(Icons.refresh),
                        label: const Text('Retry'),
                      ),
                    ],
                  ),
                ),
              )
            else if (_visiblePrescriptions.isEmpty)
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(32.0),
                  child: Column(
                    children: [
                      Icon(Icons.info_outline, size: 64, color: Colors.blue[300]),
                      const SizedBox(height: 16),
                      Text(
                        _savedOnly && _prescriptions.isNotEmpty
                            ? 'No Saved Prescriptions'
                            : 'No Prescriptions Yet',
                        style: Theme.of(context).textTheme.titleLarge,
                      ),
                      const SizedBox(height: 8),
                      Text(
                        _savedOnly
                            ? 'Scan a prescription and tap Save to see it here'
                            : 'Scan a prescription to see it appear here',
                        style: TextStyle(color: Colors.grey[600]),
                        textAlign: TextAlign.center,
                      ),
                      const SizedBox(height: 16),
                      ElevatedButton.icon(
                        onPressed: () => context.go('/prescription/provider-scan'),
                        icon: const Icon(Icons.qr_code_scanner),
                        label: const Text('Scan Prescription'),
                      ),
                    ],
                  ),
                ),
              )
            else
              ListView.builder(
                shrinkWrap: true,
                physics: const NeverScrollableScrollPhysics(),
                itemCount: _visiblePrescriptions.length,
                itemBuilder: (context, index) {
                  final prescription = _visiblePrescriptions[index];
                  final medicineCount = prescription.medicineCount;
                  final patientName = prescription.patientName;
                  final doctorName = prescription.doctorName?.trim() ?? '';
                  final clinicName = prescription.clinicName?.trim() ?? '';
                  final isSaved = prescription.status.toLowerCase() == 'saved';
                  
                  return Card(
                    margin: const EdgeInsets.only(bottom: 12),
                    child: ListTile(
                      leading: CircleAvatar(
                        backgroundColor: Theme.of(context).primaryColor.withOpacity(0.1),
                        child: Icon(
                          Icons.receipt,
                          color: Theme.of(context).primaryColor,
                        ),
                      ),
                      title: Row(
                        children: [
                          Expanded(
                            child: Text(
                              patientName,
                              overflow: TextOverflow.ellipsis,
                            ),
                          ),
                          const SizedBox(width: 8),
                          _buildStatusChip(isSaved),
                        ],
                      ),
                      subtitle: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          const SizedBox(height: 4),
                          Text('Doctor: ${doctorName.isEmpty ? '-' : doctorName}'),
                          Text('Clinic: ${clinicName.isEmpty ? '-' : clinicName}'),
                          Text('Medicines: $medicineCount'),
                          Text(
                            'Scanned: ${_formatDateTime(prescription.receivedAt)}',
                            style: TextStyle(
                              fontSize: 12,
                              color: Colors.grey[600],
                            ),
                          ),
                          if (prescription.patientPhone != null)
                            Text(
                              'Phone: ${prescription.patientPhone}',
                              style: TextStyle(
                                fontSize: 12,
                                color: Colors.grey[600],
                              ),
                            ),
                        ],
                      ),
                      trailing: const Icon(Icons.arrow_forward_ios, size: 16),
                      onTap: () => context.push('/prescription/view/${prescription.id}'),
                    ),
                  );
                },
              ),
          ],
        ),
      ),
    );
  }

  Widget _buildStatusChip(bool isSaved) {
    final color = isSaved ? Colors.green : Colors.orange;
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
      decoration: BoxDecoration(
        color: color.withOpacity(0.12),
        borderRadius: BorderRadius.circular(12),
      ),
      child: Text(
        isSaved ? 'Saved' : 'Not saved',
        style: TextStyle(
          fontSize: 11,
          fontWeight: FontWeight.w600,
          color: isSaved ? Colors.green[800] : Colors.orange[800],
        ),
      ),
    );
  }

  String _formatDate(String date) {
    try {
      final DateTime parsedDate = DateTime.parse(date);
      return '${parsedDate.day}/${parsedDate.month}/${parsedDate.year} ${parsedDate.hour}:${parsedDate.minute.toString().padLeft(2, '0')}';
    } catch (e) {
      return date;
    }
  }

  String _formatDateTime(DateTime value) {
    // The API sends UTC; show the phone's local time.
    final dateTime = value.toLocal();
    return '${dateTime.day}/${dateTime.month}/${dateTime.year} ${dateTime.hour}:${dateTime.minute.toString().padLeft(2, '0')}';
  }
}
