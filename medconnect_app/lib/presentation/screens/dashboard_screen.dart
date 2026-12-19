import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../core/providers/auth_provider.dart';
import '../widgets/app_layout.dart';
import '../widgets/breadcrumbs.dart';

class DashboardScreen extends ConsumerWidget {
  const DashboardScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final authState = ref.watch(authStateProvider);
    final user = authState.user;

    return AppLayout(
      breadcrumbs: const [
        BreadcrumbItem(
          label: 'Dashboard',
          icon: Icons.dashboard,
        ),
      ],
      child: SingleChildScrollView(
        padding: const EdgeInsets.all(16.0),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            // Welcome Card
            Card(
              child: Padding(
                padding: const EdgeInsets.all(20.0),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      'Welcome, ${user?.phone ?? ""}',
                      style: Theme.of(context).textTheme.headlineSmall,
                    ),
                    const SizedBox(height: 8),
                    Text(
                      'Role: ${user?.role}',
                      style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                            color: Colors.grey[600],
                          ),
                    ),
                  ],
                ),
              ),
            ),
            
            const SizedBox(height: 24),
            
            // Quick Actions
            Text(
              'Quick Actions',
              style: Theme.of(context).textTheme.titleLarge?.copyWith(
                    fontWeight: FontWeight.bold,
                  ),
            ),
            
            const SizedBox(height: 16),
            
            // Action Buttons Grid
            GridView.count(
              crossAxisCount: 2,
              shrinkWrap: true,
              physics: const NeverScrollableScrollPhysics(),
              mainAxisSpacing: 16,
              crossAxisSpacing: 16,
              children: [
                _ActionCard(
                  icon: Icons.camera_alt,
                  title: 'New Consultation',
                  subtitle: 'Capture & upload',
                  color: Colors.green,
                  onTap: () => context.go('/patient/select'),
                ),
                _ActionCard(
                  icon: Icons.psychology,
                  title: 'AI Diagnosis',
                  subtitle: 'Multi-image + AI',
                  color: Colors.deepPurple,
                  onTap: () => context.go('/patient/select?action=ai-diagnosis'),
                ),
                _ActionCard(
                  icon: Icons.people,
                  title: 'My Patients',
                  subtitle: 'View all patients',
                  color: Colors.orange,
                  onTap: () => context.go('/patients'),
                ),
                _ActionCard(
                  icon: Icons.description,
                  title: 'Prescriptions',
                  subtitle: 'Scan & manage',
                  color: Colors.teal,
                  onTap: () => context.go('/patient/select?action=prescription'),
                ),
                _ActionCard(
                  icon: Icons.biotech,
                  title: 'Lab Results',
                  subtitle: 'Upload & view',
                  color: Colors.deepPurple,
                  onTap: () => context.go('/patient/select?action=labresult'),
                ),
                _ActionCard(
                  icon: Icons.history,
                  title: 'History',
                  subtitle: 'View consultations',
                  color: Colors.purple,
                  onTap: () => context.go('/patients'),
                ),
                _ActionCard(
                  icon: Icons.document_scanner,
                  title: 'Scan Rx (Provider)',
                  subtitle: 'Pharmacy/Lab scan',
                  color: Colors.orange,
                  onTap: () => context.go('/prescription/provider-scan'),
                ),
                _ActionCard(
                  icon: Icons.camera_alt,
                  title: 'My Prescriptions',
                  subtitle: 'Patient self-scan',
                  color: Colors.green,
                  onTap: () => context.go('/prescription/patient-scan'),
                ),
                _ActionCard(
                  icon: Icons.medical_information,
                  title: 'Medicine Info',
                  subtitle: 'Drug information',
                  color: Colors.blue,
                  onTap: () => context.go('/prescription/medicine-info/Paracetamol'),
                ),
                _ActionCard(
                  icon: Icons.chat_bubble,
                  title: 'Ask AI',
                  subtitle: 'Medicine chatbot',
                  color: Colors.pink,
                  onTap: () => context.go('/prescription/chat'),
                ),
                if (user?.role.toLowerCase() == 'admin')
                  _ActionCard(
                    icon: Icons.bug_report,
                    title: 'Error Log',
                    subtitle: 'Errors users hit',
                    color: Colors.red,
                    onTap: () => context.push('/admin/error-logs'),
                  ),
              ],
            ),
            
            const SizedBox(height: 24),
            
            // Recent Activity
            Text(
              'Recent Activity',
              style: Theme.of(context).textTheme.titleLarge?.copyWith(
                    fontWeight: FontWeight.bold,
                  ),
            ),
            
            const SizedBox(height: 16),
            
            const Card(
              child: Padding(
                padding: EdgeInsets.all(20.0),
                child: Center(
                  child: Text('No recent activity'),
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _ActionCard extends StatelessWidget {
  final IconData icon;
  final String title;
  final String subtitle;
  final Color color;
  final VoidCallback onTap;

  const _ActionCard({
    required this.icon,
    required this.title,
    required this.subtitle,
    required this.color,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return Card(
      elevation: 2,
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(12),
        child: Padding(
          padding: const EdgeInsets.all(14.0),
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            mainAxisSize: MainAxisSize.min,
            children: [
              Icon(
                icon,
                size: 48,
                color: color,
              ),
              const SizedBox(height: 12),
              Text(
                title,
                style: Theme.of(context).textTheme.titleMedium?.copyWith(
                      fontWeight: FontWeight.bold,
                    ),
                textAlign: TextAlign.center,
              ),
              const SizedBox(height: 4),
              Text(
                subtitle,
                style: Theme.of(context).textTheme.bodySmall?.copyWith(
                      color: Colors.grey[600],
                    ),
                textAlign: TextAlign.center,
              ),
            ],
          ),
        ),
      ),
    );
  }
}
