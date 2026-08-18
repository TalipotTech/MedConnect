import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../../config/theme/app_colors.dart';
import '../../../providers/health_analysis_provider.dart';
import '../../../providers/auth_provider.dart';
import '../widgets/health_analysis_widgets.dart';

/// Health Analysis Screen
/// Displays comprehensive patient health analysis with AI-generated recommendations
class HealthAnalysisScreen extends ConsumerStatefulWidget {
  const HealthAnalysisScreen({super.key});

  @override
  ConsumerState<HealthAnalysisScreen> createState() => _HealthAnalysisScreenState();
}

class _HealthAnalysisScreenState extends ConsumerState<HealthAnalysisScreen>
    with SingleTickerProviderStateMixin {
  late TabController _tabController;

  @override
  void initState() {
    super.initState();
    _tabController = TabController(length: 4, vsync: this);
    
    // Load analysis on init
    WidgetsBinding.instance.addPostFrameCallback((_) {
      _loadAnalysis();
    });
  }

  @override
  void dispose() {
    _tabController.dispose();
    super.dispose();
  }

  void _loadAnalysis() {
    final user = ref.read(authProvider).user;
    if (user != null) {
      ref.read(healthAnalysisProvider(user.id).notifier).loadAnalysis();
    }
  }

  @override
  Widget build(BuildContext context) {
    final user = ref.watch(authProvider).user;
    if (user == null) {
      return const Scaffold(
        body: Center(child: Text('Please log in')),
      );
    }

    final analysisState = ref.watch(healthAnalysisProvider(user.id));

    return Scaffold(
      backgroundColor: AppColors.backgroundLight,
      appBar: AppBar(
        title: const Text('Health Analysis'),
        backgroundColor: Colors.white,
        elevation: 0,
        actions: [
          IconButton(
            onPressed: () {
              ref.read(healthAnalysisProvider(user.id).notifier).refresh();
            },
            icon: const Icon(Icons.refresh),
          ),
        ],
        bottom: TabBar(
          controller: _tabController,
          labelColor: AppColors.primaryBlue,
          unselectedLabelColor: AppColors.textMuted,
          indicatorColor: AppColors.primaryBlue,
          tabs: const [
            Tab(text: 'Overview'),
            Tab(text: 'Alerts'),
            Tab(text: 'Specialists'),
            Tab(text: 'Tests'),
          ],
        ),
      ),
      body: analysisState.isLoading
          ? const Center(child: CircularProgressIndicator())
          : analysisState.error != null
              ? _buildError(analysisState.error!)
              : analysisState.analysis == null
                  ? _buildEmpty()
                  : TabBarView(
                      controller: _tabController,
                      children: [
                        _OverviewTab(analysis: analysisState.analysis!),
                        _AlertsTab(
                          alerts: analysisState.analysis!.alerts,
                          onDismiss: (alertId) {
                            ref
                                .read(healthAnalysisProvider(user.id).notifier)
                                .dismissAlert(alertId);
                          },
                        ),
                        _SpecialistsTab(
                          specialists: analysisState
                              .analysis!.recommendations.specialists,
                        ),
                        _TestsTab(
                          tests: analysisState.analysis!.recommendations.tests,
                        ),
                      ],
                    ),
    );
  }

  Widget _buildError(String error) {
    return Center(
      child: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          Icon(Icons.error_outline, size: 64, color: AppColors.error),
          const SizedBox(height: 16),
          Text(
            'Failed to load analysis',
            style: TextStyle(
              fontSize: 18,
              fontWeight: FontWeight.w600,
              color: AppColors.textDark,
            ),
          ),
          const SizedBox(height: 8),
          Text(
            error,
            style: TextStyle(color: AppColors.textMuted),
            textAlign: TextAlign.center,
          ),
          const SizedBox(height: 24),
          ElevatedButton(
            onPressed: _loadAnalysis,
            child: const Text('Retry'),
          ),
        ],
      ),
    );
  }

  Widget _buildEmpty() {
    return Center(
      child: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          Icon(
            Icons.analytics_outlined,
            size: 64,
            color: AppColors.textMuted,
          ),
          const SizedBox(height: 16),
          Text(
            'No Health Analysis Yet',
            style: TextStyle(
              fontSize: 18,
              fontWeight: FontWeight.w600,
              color: AppColors.textDark,
            ),
          ),
          const SizedBox(height: 8),
          Text(
            'Upload medical documents to get\nAI-powered health insights',
            style: TextStyle(color: AppColors.textMuted),
            textAlign: TextAlign.center,
          ),
          const SizedBox(height: 24),
          ElevatedButton.icon(
            onPressed: () => context.push('/scan'),
            icon: const Icon(Icons.qr_code_scanner),
            label: const Text('Scan Document'),
            style: ElevatedButton.styleFrom(
              backgroundColor: AppColors.primaryBlue,
              foregroundColor: Colors.white,
            ),
          ),
        ],
      ),
    );
  }
}

// ============================================
// OVERVIEW TAB
// ============================================

class _OverviewTab extends StatelessWidget {
  final PatientHealthAnalysis analysis;

  const _OverviewTab({required this.analysis});

  @override
  Widget build(BuildContext context) {
    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        // Disclaimer
        const MedicalDisclaimerBanner(compact: true),
        const SizedBox(height: 16),

        // Summary Card
        Container(
          padding: const EdgeInsets.all(16),
          decoration: BoxDecoration(
            gradient: LinearGradient(
              begin: Alignment.topLeft,
              end: Alignment.bottomRight,
              colors: [
                AppColors.primaryBlue.withOpacity(0.1),
                AppColors.aiPurple.withOpacity(0.1),
              ],
            ),
            borderRadius: BorderRadius.circular(16),
          ),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Icon(Icons.auto_awesome, color: AppColors.aiPurple, size: 20),
                  const SizedBox(width: 8),
                  const Text(
                    'AI Health Summary',
                    style: TextStyle(
                      fontWeight: FontWeight.w600,
                      fontSize: 16,
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 12),
              Text(
                analysis.summary,
                style: TextStyle(
                  color: AppColors.textBody,
                  fontSize: 14,
                  height: 1.5,
                ),
              ),
            ],
          ),
        ),
        const SizedBox(height: 20),

        // Quick Stats
        Row(
          children: [
            Expanded(
              child: _QuickStatCard(
                icon: Icons.warning_amber,
                label: 'Alerts',
                value: '${analysis.alerts.length}',
                color: analysis.hasUrgentAlerts
                    ? AppColors.error
                    : AppColors.warning,
              ),
            ),
            const SizedBox(width: 12),
            Expanded(
              child: _QuickStatCard(
                icon: Icons.medication,
                label: 'Medications',
                value: '${analysis.currentMedications.length}',
                color: AppColors.primaryBlue,
              ),
            ),
          ],
        ),
        const SizedBox(height: 12),
        Row(
          children: [
            Expanded(
              child: _QuickStatCard(
                icon: Icons.medical_services,
                label: 'Specialists',
                value: '${analysis.recommendations.specialists.length}',
                color: AppColors.doctorColor,
              ),
            ),
            const SizedBox(width: 12),
            Expanded(
              child: _QuickStatCard(
                icon: Icons.science,
                label: 'Tests',
                value: '${analysis.recommendations.tests.length}',
                color: AppColors.labColor,
              ),
            ),
          ],
        ),
        const SizedBox(height: 20),

        // Conditions
        if (analysis.conditions.isNotEmpty) ...[
          const Text(
            'Identified Conditions',
            style: TextStyle(
              fontWeight: FontWeight.w600,
              fontSize: 16,
            ),
          ),
          const SizedBox(height: 12),
          Wrap(
            spacing: 8,
            runSpacing: 8,
            children: analysis.conditions.map((condition) {
              return Container(
                padding: const EdgeInsets.symmetric(
                  horizontal: 12,
                  vertical: 8,
                ),
                decoration: BoxDecoration(
                  color: AppColors.primaryBlue.withOpacity(0.1),
                  borderRadius: BorderRadius.circular(20),
                ),
                child: Text(
                  condition,
                  style: TextStyle(
                    color: AppColors.primaryBlue,
                    fontSize: 13,
                    fontWeight: FontWeight.w500,
                  ),
                ),
              );
            }).toList(),
          ),
          const SizedBox(height: 20),
        ],

        // Current Medications
        if (analysis.currentMedications.isNotEmpty) ...[
          const Text(
            'Current Medications',
            style: TextStyle(
              fontWeight: FontWeight.w600,
              fontSize: 16,
            ),
          ),
          const SizedBox(height: 12),
          ...analysis.currentMedications.map((med) => MedicationCard(
                medication: med,
                onTap: () {
                  // Navigate to medication details / chat
                },
              )),
        ],

        // Drug Interactions Warning
        if (analysis.drugInteractions.isNotEmpty) ...[
          const SizedBox(height: 20),
          Container(
            padding: const EdgeInsets.all(16),
            decoration: BoxDecoration(
              color: AppColors.error.withOpacity(0.1),
              borderRadius: BorderRadius.circular(16),
              border: Border.all(color: AppColors.error.withOpacity(0.3)),
            ),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Row(
                  children: [
                    Icon(Icons.warning, color: AppColors.error, size: 20),
                    const SizedBox(width: 8),
                    const Text(
                      'Drug Interaction Warnings',
                      style: TextStyle(
                        fontWeight: FontWeight.w600,
                        fontSize: 15,
                        color: Color(0xFFDC2626),
                      ),
                    ),
                  ],
                ),
                const SizedBox(height: 12),
                ...analysis.drugInteractions.map((interaction) =>
                    DrugInteractionCard(interaction: interaction)),
              ],
            ),
          ),
        ],

        // Lifestyle Recommendations
        if (analysis.recommendations.lifestyle.isNotEmpty) ...[
          const SizedBox(height: 20),
          const Text(
            'Lifestyle Recommendations',
            style: TextStyle(
              fontWeight: FontWeight.w600,
              fontSize: 16,
            ),
          ),
          const SizedBox(height: 12),
          ...analysis.recommendations.lifestyle.map((tip) => Padding(
                padding: const EdgeInsets.only(bottom: 8),
                child: Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Icon(
                      Icons.check_circle,
                      color: AppColors.success,
                      size: 20,
                    ),
                    const SizedBox(width: 10),
                    Expanded(
                      child: Text(
                        tip,
                        style: TextStyle(
                          color: AppColors.textBody,
                          fontSize: 14,
                          height: 1.4,
                        ),
                      ),
                    ),
                  ],
                ),
              )),
        ],

        const SizedBox(height: 20),
        const MedicalDisclaimerBanner(),
        const SizedBox(height: 20),
      ],
    );
  }
}

class _QuickStatCard extends StatelessWidget {
  final IconData icon;
  final String label;
  final String value;
  final Color color;

  const _QuickStatCard({
    required this.icon,
    required this.label,
    required this.value,
    required this.color,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: AppColors.borderLight),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Icon(icon, color: color, size: 24),
          const SizedBox(height: 12),
          Text(
            value,
            style: TextStyle(
              fontSize: 28,
              fontWeight: FontWeight.w700,
              color: color,
            ),
          ),
          Text(
            label,
            style: TextStyle(
              color: AppColors.textMuted,
              fontSize: 13,
            ),
          ),
        ],
      ),
    );
  }
}

// ============================================
// ALERTS TAB
// ============================================

class _AlertsTab extends StatelessWidget {
  final List<HealthAlert> alerts;
  final Function(String) onDismiss;

  const _AlertsTab({
    required this.alerts,
    required this.onDismiss,
  });

  @override
  Widget build(BuildContext context) {
    final activeAlerts = alerts.where((a) => !a.isDismissed).toList();

    if (activeAlerts.isEmpty) {
      return Center(
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            Icon(
              Icons.check_circle_outline,
              size: 64,
              color: AppColors.success,
            ),
            const SizedBox(height: 16),
            const Text(
              'No Active Alerts',
              style: TextStyle(
                fontSize: 18,
                fontWeight: FontWeight.w600,
              ),
            ),
            Text(
              'Your health indicators look good!',
              style: TextStyle(color: AppColors.textMuted),
            ),
          ],
        ),
      );
    }

    // Sort by severity
    activeAlerts.sort((a, b) {
      const order = {
        AlertSeverity.critical: 0,
        AlertSeverity.high: 1,
        AlertSeverity.medium: 2,
        AlertSeverity.low: 3,
      };
      return order[a.severity]!.compareTo(order[b.severity]!);
    });

    return ListView.builder(
      padding: const EdgeInsets.all(16),
      itemCount: activeAlerts.length + 1,
      itemBuilder: (context, index) {
        if (index == 0) {
          return const Padding(
            padding: EdgeInsets.only(bottom: 16),
            child: MedicalDisclaimerBanner(compact: true),
          );
        }

        final alert = activeAlerts[index - 1];
        return HealthAlertCard(
          alert: alert,
          onTap: () {
            // Navigate based on alert action
            if (alert.actionRoute != null) {
              context.push(alert.actionRoute!);
            }
          },
          onDismiss: () => onDismiss(alert.id),
        );
      },
    );
  }
}

// ============================================
// SPECIALISTS TAB
// ============================================

class _SpecialistsTab extends StatelessWidget {
  final List<SpecialistRecommendation> specialists;

  const _SpecialistsTab({required this.specialists});

  @override
  Widget build(BuildContext context) {
    if (specialists.isEmpty) {
      return Center(
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            Icon(
              Icons.medical_services_outlined,
              size: 64,
              color: AppColors.textMuted,
            ),
            const SizedBox(height: 16),
            const Text(
              'No Specialist Recommendations',
              style: TextStyle(
                fontSize: 18,
                fontWeight: FontWeight.w600,
              ),
            ),
            Text(
              'Based on your current health data',
              style: TextStyle(color: AppColors.textMuted),
            ),
          ],
        ),
      );
    }

    return ListView.builder(
      padding: const EdgeInsets.all(16),
      itemCount: specialists.length + 1,
      itemBuilder: (context, index) {
        if (index == 0) {
          return const Padding(
            padding: EdgeInsets.only(bottom: 16),
            child: MedicalDisclaimerBanner(compact: true),
          );
        }

        final specialist = specialists[index - 1];
        return SpecialistRecommendationCard(
          recommendation: specialist,
          onFindSpecialist: () {
            // Navigate to search for this specialist type
            context.push('/search?type=doctor&specialty=${specialist.specialistType}');
          },
        );
      },
    );
  }
}

// ============================================
// TESTS TAB
// ============================================

class _TestsTab extends StatelessWidget {
  final List<TestRecommendation> tests;

  const _TestsTab({required this.tests});

  @override
  Widget build(BuildContext context) {
    if (tests.isEmpty) {
      return Center(
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            Icon(
              Icons.science_outlined,
              size: 64,
              color: AppColors.textMuted,
            ),
            const SizedBox(height: 16),
            const Text(
              'No Test Recommendations',
              style: TextStyle(
                fontSize: 18,
                fontWeight: FontWeight.w600,
              ),
            ),
            Text(
              'Based on your current health data',
              style: TextStyle(color: AppColors.textMuted),
            ),
          ],
        ),
      );
    }

    return ListView.builder(
      padding: const EdgeInsets.all(16),
      itemCount: tests.length + 1,
      itemBuilder: (context, index) {
        if (index == 0) {
          return const Padding(
            padding: EdgeInsets.only(bottom: 16),
            child: MedicalDisclaimerBanner(compact: true),
          );
        }

        final test = tests[index - 1];
        return TestRecommendationCard(
          recommendation: test,
          onBookTest: () {
            // Navigate to book test
            context.push('/search?type=lab&test=${test.testName}');
          },
        );
      },
    );
  }
}
