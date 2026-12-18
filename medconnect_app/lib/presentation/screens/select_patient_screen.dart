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
                ElevatedButton.icon(
                  onPressed: () => context.push('/patient/create'),
                  icon: const Icon(Icons.add),
                  label: const Text('New Patient'),
                ),
              ],
            ),
          ),
          Expanded(
            child: patientsAsync.when(
        data: (patients) {
          if (patients.isEmpty) {
            return Center(
              child: Column(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  const Icon(Icons.people_outline, size: 64, color: Colors.grey),
                  const SizedBox(height: 16),
                  const Text('No patients found'),
                  const SizedBox(height: 16),
                  ElevatedButton.icon(
                    onPressed: () => context.push('/patient/create'),
                    icon: const Icon(Icons.add),
                    label: const Text('Create New Patient'),
                  ),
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
