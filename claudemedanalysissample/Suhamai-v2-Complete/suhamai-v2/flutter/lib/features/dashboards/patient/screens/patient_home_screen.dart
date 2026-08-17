import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../config/theme/app_colors.dart';
import '../../../../config/routes/app_router.dart';
import '../../../../providers/auth_provider.dart';
import '../widgets/health_alert_banner.dart';
import '../widgets/quick_action_card.dart';
import '../widgets/upcoming_appointment_card.dart';
import '../widgets/recent_prescription_card.dart';

/// Patient Home Screen - Dashboard for logged-in patients
class PatientHomeScreen extends ConsumerWidget {
  const PatientHomeScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final authState = ref.watch(authStateProvider);
    final userName = authState.user?.name ?? 'there';

    return Scaffold(
      backgroundColor: AppColors.backgroundLight,
      body: SafeArea(
        child: CustomScrollView(
          slivers: [
            // Header
            SliverToBoxAdapter(
              child: _buildHeader(context, userName),
            ),

            // Health Alert (if any)
            SliverToBoxAdapter(
              child: Padding(
                padding: const EdgeInsets.symmetric(horizontal: 16),
                child: HealthAlertBanner(
                  message: 'Your BP readings suggest you should consult a cardiologist.',
                  severity: AlertSeverity.warning,
                  onTap: () => context.push(AppRoutes.search),
                  actionText: 'Find Cardiologist',
                ),
              ),
            ),

            // Quick Actions
            SliverToBoxAdapter(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      'Quick Actions',
                      style: Theme.of(context).textTheme.titleMedium?.copyWith(
                        fontWeight: FontWeight.w600,
                      ),
                    ),
                    const SizedBox(height: 12),
                    Row(
                      children: [
                        Expanded(
                          child: QuickActionCard(
                            icon: Icons.qr_code_scanner,
                            label: 'Scan Rx',
                            color: AppColors.primaryBlue,
                            onTap: () => context.push(AppRoutes.scan),
                          ),
                        ),
                        const SizedBox(width: 12),
                        Expanded(
                          child: QuickActionCard(
                            icon: Icons.calendar_today,
                            label: 'Book Appt',
                            color: AppColors.aiPurple,
                            onTap: () => context.push(AppRoutes.search),
                          ),
                        ),
                        const SizedBox(width: 12),
                        Expanded(
                          child: QuickActionCard(
                            icon: Icons.upload_file,
                            label: 'Upload Doc',
                            color: AppColors.healthTeal,
                            onTap: () => context.push(AppRoutes.patientDocuments),
                          ),
                        ),
                      ],
                    ),
                  ],
                ),
              ),
            ),

            // Upcoming Appointments
            SliverToBoxAdapter(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Text(
                          'Upcoming Appointments',
                          style: Theme.of(context).textTheme.titleMedium?.copyWith(
                            fontWeight: FontWeight.w600,
                          ),
                        ),
                        TextButton(
                          onPressed: () => context.push(AppRoutes.patientAppointments),
                          child: const Text('See All'),
                        ),
                      ],
                    ),
                    const SizedBox(height: 8),
                    const UpcomingAppointmentCard(
                      doctorName: 'Dr. Sharma',
                      specialty: 'General Physician',
                      dateTime: 'Tomorrow, 10:30 AM',
                      clinicName: 'Apollo Clinic, Kochi',
                      imageUrl: null,
                    ),
                  ],
                ),
              ),
            ),

            // Recent Prescriptions
            SliverToBoxAdapter(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Text(
                          'Recent Prescriptions',
                          style: Theme.of(context).textTheme.titleMedium?.copyWith(
                            fontWeight: FontWeight.w600,
                          ),
                        ),
                        TextButton(
                          onPressed: () => context.push(AppRoutes.patientPrescriptions),
                          child: const Text('See All'),
                        ),
                      ],
                    ),
                    const SizedBox(height: 8),
                    RecentPrescriptionCard(
                      doctorName: 'Dr. Patel',
                      date: 'Dec 20, 2025',
                      medicationCount: 3,
                      onTap: () => context.push('/prescription/123'),
                    ),
                    const SizedBox(height: 8),
                    RecentPrescriptionCard(
                      doctorName: 'Dr. Kumar',
                      date: 'Dec 15, 2025',
                      medicationCount: 2,
                      onTap: () => context.push('/prescription/124'),
                    ),
                  ],
                ),
              ),
            ),

            // My Documents
            SliverToBoxAdapter(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Text(
                          'My Documents',
                          style: Theme.of(context).textTheme.titleMedium?.copyWith(
                            fontWeight: FontWeight.w600,
                          ),
                        ),
                        TextButton(
                          onPressed: () => context.push(AppRoutes.patientDocuments),
                          child: const Text('See All'),
                        ),
                      ],
                    ),
                    const SizedBox(height: 8),
                    SizedBox(
                      height: 100,
                      child: ListView(
                        scrollDirection: Axis.horizontal,
                        children: [
                          _DocumentThumbnail(
                            label: 'Blood Report',
                            icon: Icons.bloodtype,
                            color: Colors.red,
                            onTap: () {},
                          ),
                          const SizedBox(width: 12),
                          _DocumentThumbnail(
                            label: 'X-Ray',
                            icon: Icons.medical_information,
                            color: Colors.blue,
                            onTap: () {},
                          ),
                          const SizedBox(width: 12),
                          _DocumentThumbnail(
                            label: 'ECG',
                            icon: Icons.monitor_heart,
                            color: Colors.pink,
                            onTap: () {},
                          ),
                          const SizedBox(width: 12),
                          _DocumentThumbnail(
                            label: 'Add New',
                            icon: Icons.add,
                            color: AppColors.textMuted,
                            isAdd: true,
                            onTap: () => context.push(AppRoutes.patientDocuments),
                          ),
                        ],
                      ),
                    ),
                  ],
                ),
              ),
            ),

            // Bottom padding
            const SliverToBoxAdapter(
              child: SizedBox(height: 100),
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildHeader(BuildContext context, String userName) {
    final hour = DateTime.now().hour;
    String greeting;
    if (hour < 12) {
      greeting = 'Good Morning';
    } else if (hour < 17) {
      greeting = 'Good Afternoon';
    } else {
      greeting = 'Good Evening';
    }

    return Container(
      padding: const EdgeInsets.all(16),
      decoration: const BoxDecoration(
        gradient: LinearGradient(
          begin: Alignment.topLeft,
          end: Alignment.bottomRight,
          colors: [Colors.white, AppColors.backgroundLight],
        ),
      ),
      child: Row(
        children: [
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  '$greeting, $userName! 👋',
                  style: Theme.of(context).textTheme.headlineMedium?.copyWith(
                    fontWeight: FontWeight.w700,
                  ),
                ),
                const SizedBox(height: 4),
                Text(
                  'How are you feeling today?',
                  style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                    color: AppColors.textMuted,
                  ),
                ),
              ],
            ),
          ),
          Row(
            children: [
              IconButton(
                onPressed: () {},
                icon: Stack(
                  children: [
                    const Icon(Icons.notifications_outlined),
                    Positioned(
                      right: 0,
                      top: 0,
                      child: Container(
                        width: 8,
                        height: 8,
                        decoration: const BoxDecoration(
                          color: Colors.red,
                          shape: BoxShape.circle,
                        ),
                      ),
                    ),
                  ],
                ),
              ),
              GestureDetector(
                onTap: () => context.push(AppRoutes.profile),
                child: const CircleAvatar(
                  radius: 20,
                  backgroundColor: AppColors.primaryBlue,
                  child: Icon(Icons.person, color: Colors.white, size: 24),
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }
}

/// Document Thumbnail Widget
class _DocumentThumbnail extends StatelessWidget {
  final String label;
  final IconData icon;
  final Color color;
  final bool isAdd;
  final VoidCallback onTap;

  const _DocumentThumbnail({
    required this.label,
    required this.icon,
    required this.color,
    this.isAdd = false,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      child: Container(
        width: 80,
        decoration: BoxDecoration(
          color: isAdd ? AppColors.backgroundLight : color.withOpacity(0.1),
          borderRadius: BorderRadius.circular(12),
          border: isAdd
              ? Border.all(color: AppColors.borderLight, style: BorderStyle.solid)
              : null,
        ),
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            Icon(
              icon,
              color: color,
              size: 32,
            ),
            const SizedBox(height: 8),
            Text(
              label,
              style: TextStyle(
                fontSize: 12,
                fontWeight: FontWeight.w500,
                color: isAdd ? AppColors.textMuted : color,
              ),
              textAlign: TextAlign.center,
              maxLines: 1,
              overflow: TextOverflow.ellipsis,
            ),
          ],
        ),
      ),
    );
  }
}
