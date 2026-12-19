import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../core/providers/patient_provider.dart';
import '../../data/models/patient_model.dart';
import 'prescription_list_screen.dart';
import 'lab_result_list_screen.dart';
import '../widgets/app_layout.dart';
import '../widgets/breadcrumbs.dart';

class SelectPatientScreen extends ConsumerWidget {
  const SelectPatientScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final patientsAsync = ref.watch(patientListProvider);
    final action = GoRouterState.of(context).uri.queryParameters['action'];

    return AppLayout(
      breadcrumbs: const [
        BreadcrumbItem(
          label: 'Dashboard',
          route: '/dashboard',
          icon: Icons.dashboard,
        ),
        BreadcrumbItem(
          label: 'Select Patient',
          icon: Icons.person_search,
        ),
      ],
      child: Column(
        children: [
          // Action Bar
          Container(
            padding: const EdgeInsets.all(16),
            decoration: BoxDecoration(
              color: Colors.grey[50],
              border: Border(
                bottom: BorderSide(color: Colors.grey[300]!),
              ),
            ),
            child: Row(
              children: [
                Expanded(
                  child: Text(
                    _getTitle(action),
                    style: Theme.of(context).textTheme.headlineSmall,
                  ),
                ),
                IconButton(
                  icon: const Icon(Icons.refresh),
                  onPressed: () {
                    ref.read(patientListProvider.notifier).loadPatients();
                  },
                ),
              ],
            ),
          ),
          // Phone entry: opens the patient, registering them first when the phone is new.
          _PhoneEntryBar(
            onPatient: (patient) => _handlePatientSelection(context, patient, action),
          ),
          Expanded(
            child: patientsAsync.when(
        data: (patients) {
          if (patients.isEmpty) {
            return const Center(
              child: Column(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  Icon(Icons.people_outline, size: 64, color: Colors.grey),
                  SizedBox(height: 16),
                  Text('No patients yet'),
                  SizedBox(height: 8),
                  Text('Enter the patient\'s phone number above to start.'),
                ],
              ),
            );
          }

          return ListView.builder(
            padding: const EdgeInsets.all(16.0),
            itemCount: patients.length,
            itemBuilder: (context, index) {
              final patient = patients[index];
              return _PatientCard(
                patient: patient,
                action: action,
                onTap: () {
                  _handlePatientSelection(context, patient, action);
                },
              );
            },
          );
        },
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (error, stack) => Center(
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              const Icon(Icons.error_outline, size: 64, color: Colors.red),
              const SizedBox(height: 16),
              Text('Error: $error'),
              const SizedBox(height: 16),
              ElevatedButton(
                onPressed: () {
                  ref.read(patientListProvider.notifier).loadPatients();
                },
                child: const Text('Retry'),
              ),
            ],
          ),
        ),
            ),
          ),
        ],
      ),
    );
  }

  String _getTitle(String? action) {
    switch (action) {
      case 'prescription':
        return 'Select Patient for Prescription';
      case 'doctor-scan':
        return 'Select Patient for Rx Scan (Enhanced)';
      case 'labresult':
        return 'Select Patient for Lab Result';
      case 'ai-diagnosis':
        return 'Select Patient for AI Diagnosis';
      default:
        return 'Select Patient for Consultation';
    }
  }

  void _handlePatientSelection(BuildContext context, PatientModel patient, String? action) {
    switch (action) {
      case 'prescription':
        Navigator.push(
          context,
          MaterialPageRoute(
            builder: (context) => PrescriptionListScreen(
              patientId: patient.id,
              patientName: patient.fullName ?? patient.phone,
            ),
          ),
        );
        break;
      case 'doctor-scan':
        // Navigate to doctor prescription scan screen (Gemini 2.5 OCR)
        context.push('/doctor-prescription-scan/${patient.id}');
        break;
      case 'labresult':
        Navigator.push(
          context,
          MaterialPageRoute(
            builder: (context) => LabResultListScreen(
              patientId: patient.id,
              patientName: patient.fullName ?? patient.phone,
            ),
          ),
        );
        break;
      case 'ai-diagnosis':
        // For AI diagnosis, we need to create a consultation first
        // For now, navigate with patientId and let the screen handle consultation creation
        context.push('/consultation/enhanced-capture/${patient.id}/0?create=true');
        break;
      default:
        context.push('/consultation/capture/${patient.id}');
        break;
    }
  }
}

/// Phone field for starting with any patient, registered or not. A new phone is registered
/// automatically, with name, gender and date of birth taken from scanned prescriptions.
class _PhoneEntryBar extends ConsumerStatefulWidget {
  final void Function(PatientModel patient) onPatient;

  const _PhoneEntryBar({required this.onPatient});

  @override
  ConsumerState<_PhoneEntryBar> createState() => _PhoneEntryBarState();
}

class _PhoneEntryBarState extends ConsumerState<_PhoneEntryBar> {
  final _controller = TextEditingController();
  bool _busy = false;

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  Future<void> _start() async {
    final phone = _controller.text.replaceAll(RegExp(r'\D'), '');
    final messenger = ScaffoldMessenger.of(context);
    if (phone.length < 10) {
      messenger.showSnackBar(const SnackBar(content: Text('Enter a 10-digit phone number')));
      return;
    }
    FocusScope.of(context).unfocus();
    setState(() => _busy = true);
    try {
      final result = await ref.read(patientRepositoryProvider).findOrRegisterByPhone(phone);
      if (!mounted) return;
      final patient = result.patient;
      if (result.created) {
        ref.read(patientListProvider.notifier).loadPatients();
        final name = patient.fullName;
        messenger.showSnackBar(SnackBar(
          content: Text(name == null
              ? 'Registered new patient ${patient.patientCode ?? ''}'.trim()
              : 'Registered $name (${patient.patientCode ?? patient.phone}) from scanned records'),
        ));
      }
      _controller.clear();
      widget.onPatient(patient);
    } catch (e) {
      if (!mounted) return;
      messenger.showSnackBar(const SnackBar(
        content: Text('Could not open the patient. Check the connection and try again.'),
      ));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.fromLTRB(16, 12, 16, 0),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Expanded(
                child: TextField(
                  controller: _controller,
                  enabled: !_busy,
                  keyboardType: TextInputType.phone,
                  textInputAction: TextInputAction.go,
                  onSubmitted: (_) => _start(),
                  decoration: const InputDecoration(
                    hintText: 'Patient phone number',
                    prefixIcon: Icon(Icons.phone),
                    border: OutlineInputBorder(),
                    isDense: true,
                  ),
                ),
              ),
              const SizedBox(width: 8),
              _busy
                  ? const Padding(
                      padding: EdgeInsets.all(8),
                      child: SizedBox(
                        width: 24,
                        height: 24,
                        child: CircularProgressIndicator(strokeWidth: 2),
                      ),
                    )
                  : IconButton.filled(
                      onPressed: _start,
                      icon: const Icon(Icons.arrow_forward),
                      tooltip: 'Start',
                    ),
            ],
          ),
          const SizedBox(height: 4),
          Text(
            'New phone numbers are registered automatically. Or pick a patient below.',
            style: Theme.of(context).textTheme.bodySmall?.copyWith(color: Colors.grey[700]),
          ),
        ],
      ),
    );
  }
}

class _PatientCard extends StatelessWidget {
  final PatientModel patient;
  final String? action;
  final VoidCallback onTap;

  const _PatientCard({
    required this.patient,
    this.action,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(12),
        child: Padding(
          padding: const EdgeInsets.all(16.0),
          child: Row(
            children: [
              CircleAvatar(
                radius: 30,
                backgroundColor: Theme.of(context).primaryColor.withValues(alpha: 0.1),
                child: Text(
                  (patient.fullName ?? patient.phone).substring(0, 1).toUpperCase(),
                  style: TextStyle(
                    fontSize: 24,
                    fontWeight: FontWeight.bold,
                    color: Theme.of(context).primaryColor,
                  ),
                ),
              ),
              const SizedBox(width: 16),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      patient.fullName ?? patient.phone,
                      style: Theme.of(context).textTheme.titleMedium?.copyWith(
                            fontWeight: FontWeight.bold,
                          ),
                    ),
                    const SizedBox(height: 4),
                    Text(
                      patient.phone,
                      style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                            color: Colors.grey[600],
                          ),
                    ),
                    if (patient.dateOfBirth != null || patient.gender != null) ...[
                      const SizedBox(height: 4),
                      Row(
                        children: [
                          if (patient.gender != null) ...[
                            Icon(
                              patient.gender == 'Male'
                                  ? Icons.male
                                  : patient.gender == 'Female'
                                      ? Icons.female
                                      : Icons.person,
                              size: 16,
                              color: Colors.grey[600],
                            ),
                            const SizedBox(width: 4),
                          ],
                          if (patient.age != null)
                            Text(
                              '${patient.age} years',
                              style: Theme.of(context).textTheme.bodySmall,
                            ),
                          if (patient.bloodGroup != null) ...[
                            const SizedBox(width: 12),
                            Icon(Icons.bloodtype, size: 16, color: Colors.grey[600]),
                            const SizedBox(width: 4),
                            Text(
                              patient.bloodGroup!,
                              style: Theme.of(context).textTheme.bodySmall,
                            ),
                          ],
                        ],
                      ),
                    ],
                  ],
                ),
              ),
              _buildActionIcon(action),
              const SizedBox(width: 8),
              const Icon(Icons.arrow_forward_ios, size: 16),
            ],
          ),
        ),
      ),
    );
  }

  Widget _buildActionIcon(String? action) {
    switch (action) {
      case 'prescription':
        return CircleAvatar(
          radius: 16,
          backgroundColor: Colors.teal.withValues(alpha: 0.1),
          child: const Icon(Icons.medication, size: 16, color: Colors.teal),
        );
      case 'labresult':
        return CircleAvatar(
          radius: 16,
          backgroundColor: Colors.deepPurple.withValues(alpha: 0.1),
          child: const Icon(Icons.science, size: 16, color: Colors.deepPurple),
        );
      default:
        return CircleAvatar(
          radius: 16,
          backgroundColor: Colors.blue.withValues(alpha: 0.1),
          child: const Icon(Icons.medical_services, size: 16, color: Colors.blue),
        );
    }
  }
}
