import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../../config/theme/app_colors.dart';
import '../../../data/repositories/health_analysis_repository.dart';
import '../../../providers/health_analysis_provider.dart';
import '../widgets/health_analysis_widgets.dart';

/// Scan Result Screen
/// Displays results after scanning a medical document
class ScanResultScreen extends ConsumerWidget {
  final DocumentAnalysisResponse response;

  const ScanResultScreen({
    super.key,
    required this.response,
  });

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final analysis = response.analysis;
    final ocr = response.ocrResult;

    return Scaffold(
      backgroundColor: AppColors.backgroundLight,
      appBar: AppBar(
        title: const Text('Scan Results'),
        backgroundColor: Colors.white,
        elevation: 0,
        actions: [
          TextButton(
            onPressed: () => context.go('/patient'),
            child: const Text('Done'),
          ),
        ],
      ),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          // Success Banner
          Container(
            padding: const EdgeInsets.all(16),
            decoration: BoxDecoration(
              gradient: LinearGradient(
                colors: [
                  AppColors.success.withOpacity(0.1),
                  AppColors.healthTeal.withOpacity(0.1),
                ],
              ),
              borderRadius: BorderRadius.circular(16),
              border: Border.all(color: AppColors.success.withOpacity(0.3)),
            ),
            child: Row(
              children: [
                Container(
                  width: 48,
                  height: 48,
                  decoration: BoxDecoration(
                    color: AppColors.success.withOpacity(0.1),
                    borderRadius: BorderRadius.circular(12),
                  ),
                  child: Icon(
                    Icons.check_circle,
                    color: AppColors.success,
                    size: 28,
                  ),
                ),
                const SizedBox(width: 12),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      const Text(
                        'Document Analyzed Successfully',
                        style: TextStyle(
                          fontWeight: FontWeight.w600,
                          fontSize: 16,
                        ),
                      ),
                      if (ocr?.confidence != null)
                        Text(
                          'Confidence: ${(ocr!.confidence! * 100).toStringAsFixed(1)}%',
                          style: TextStyle(
                            color: AppColors.textMuted,
                            fontSize: 13,
                          ),
                        ),
                    ],
                  ),
                ),
              ],
            ),
          ),
          const SizedBox(height: 20),

          // Diagnosis Section
          if (analysis?.diagnoses.isNotEmpty ?? false) ...[
            _SectionHeader(
              icon: Icons.medical_information,
              title: 'Diagnosis',
              color: AppColors.primaryBlue,
            ),
            const SizedBox(height: 12),
            ...analysis!.diagnoses.map((diagnosis) => _DiagnosisCard(
                  diagnosis: diagnosis,
                )),
            const SizedBox(height: 20),
          ],

          // Medications Section
          if (analysis?.medications.isNotEmpty ?? false) ...[
            _SectionHeader(
              icon: Icons.medication,
              title: 'Medications',
              color: AppColors.pharmacyColor,
            ),
            const SizedBox(height: 12),
            ...analysis!.medications.map((med) => MedicationCard(
                  medication: med,
                  onTap: () {
                    // Open medicine info / chat
                    context.push('/medicine/${med.name}');
                  },
                )),
            const SizedBox(height: 20),
          ],

          // Lab Results Section
          if (analysis?.labResults.isNotEmpty ?? false) ...[
            _SectionHeader(
              icon: Icons.science,
              title: 'Lab Results',
              color: AppColors.labColor,
            ),
            const SizedBox(height: 12),
            ...analysis!.labResults.map((result) => _LabResultCard(
                  result: result,
                )),
            const SizedBox(height: 20),
          ],

          // Key Findings Section
          if (analysis?.keyFindings.isNotEmpty ?? false) ...[
            _SectionHeader(
              icon: Icons.lightbulb_outline,
              title: 'Key Findings',
              color: AppColors.aiPurple,
            ),
            const SizedBox(height: 12),
            Container(
              padding: const EdgeInsets.all(16),
              decoration: BoxDecoration(
                color: Colors.white,
                borderRadius: BorderRadius.circular(16),
                border: Border.all(color: AppColors.borderLight),
              ),
              child: Column(
                children: analysis!.keyFindings.map((finding) => Padding(
                      padding: const EdgeInsets.only(bottom: 8),
                      child: Row(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Icon(
                            Icons.arrow_right,
                            color: AppColors.aiPurple,
                            size: 20,
                          ),
                          const SizedBox(width: 8),
                          Expanded(
                            child: Text(
                              finding,
                              style: TextStyle(
                                color: AppColors.textBody,
                                fontSize: 14,
                                height: 1.4,
                              ),
                            ),
                          ),
                        ],
                      ),
                    )).toList(),
              ),
            ),
            const SizedBox(height: 20),
          ],

          // Concerns Section
          if (analysis?.concerns.isNotEmpty ?? false) ...[
            _SectionHeader(
              icon: Icons.warning_amber,
              title: 'Points of Concern',
              color: AppColors.warning,
            ),
            const SizedBox(height: 12),
            Container(
              padding: const EdgeInsets.all(16),
              decoration: BoxDecoration(
                color: AppColors.warning.withOpacity(0.05),
                borderRadius: BorderRadius.circular(16),
                border: Border.all(color: AppColors.warning.withOpacity(0.2)),
              ),
              child: Column(
                children: analysis!.concerns.map((concern) => Padding(
                      padding: const EdgeInsets.only(bottom: 8),
                      child: Row(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Icon(
                            Icons.error_outline,
                            color: AppColors.warning,
                            size: 20,
                          ),
                          const SizedBox(width: 8),
                          Expanded(
                            child: Text(
                              concern,
                              style: TextStyle(
                                color: AppColors.textBody,
                                fontSize: 14,
                                height: 1.4,
                              ),
                            ),
                          ),
                        ],
                      ),
                    )).toList(),
              ),
            ),
            const SizedBox(height: 20),
          ],

          // Follow-up Instructions
          if (analysis?.followUpInstructions != null) ...[
            _SectionHeader(
              icon: Icons.event,
              title: 'Follow-up Instructions',
              color: AppColors.healthTeal,
            ),
            const SizedBox(height: 12),
            Container(
              padding: const EdgeInsets.all(16),
              decoration: BoxDecoration(
                color: AppColors.healthTeal.withOpacity(0.1),
                borderRadius: BorderRadius.circular(16),
                border: Border.all(color: AppColors.healthTeal.withOpacity(0.3)),
              ),
              child: Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Icon(
                    Icons.calendar_today,
                    color: AppColors.healthTeal,
                    size: 20,
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    child: Text(
                      analysis!.followUpInstructions!,
                      style: TextStyle(
                        color: AppColors.textBody,
                        fontSize: 14,
                        height: 1.4,
                      ),
                    ),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 20),
          ],

          // Disclaimer
          const MedicalDisclaimerBanner(),
          const SizedBox(height: 20),

          // Action Buttons
          Row(
            children: [
              Expanded(
                child: OutlinedButton.icon(
                  onPressed: () {
                    // View full health analysis
                    context.push('/health-analysis');
                  },
                  icon: const Icon(Icons.analytics),
                  label: const Text('Full Analysis'),
                  style: OutlinedButton.styleFrom(
                    padding: const EdgeInsets.symmetric(vertical: 14),
                    shape: RoundedRectangleBorder(
                      borderRadius: BorderRadius.circular(12),
                    ),
                  ),
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: ElevatedButton.icon(
                  onPressed: () {
                    // Scan another document
                    context.go('/scan');
                  },
                  icon: const Icon(Icons.qr_code_scanner),
                  label: const Text('Scan More'),
                  style: ElevatedButton.styleFrom(
                    backgroundColor: AppColors.primaryBlue,
                    foregroundColor: Colors.white,
                    padding: const EdgeInsets.symmetric(vertical: 14),
                    shape: RoundedRectangleBorder(
                      borderRadius: BorderRadius.circular(12),
                    ),
                  ),
                ),
              ),
            ],
          ),
          const SizedBox(height: 20),
        ],
      ),
    );
  }
}

// ============================================
// HELPER WIDGETS
// ============================================

class _SectionHeader extends StatelessWidget {
  final IconData icon;
  final String title;
  final Color color;

  const _SectionHeader({
    required this.icon,
    required this.title,
    required this.color,
  });

  @override
  Widget build(BuildContext context) {
    return Row(
      children: [
        Icon(icon, color: color, size: 22),
        const SizedBox(width: 8),
        Text(
          title,
          style: TextStyle(
            fontWeight: FontWeight.w600,
            fontSize: 17,
            color: AppColors.textDark,
          ),
        ),
      ],
    );
  }
}

class _DiagnosisCard extends StatelessWidget {
  final String diagnosis;

  const _DiagnosisCard({required this.diagnosis});

  @override
  Widget build(BuildContext context) {
    return Container(
      margin: const EdgeInsets.only(bottom: 10),
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: AppColors.borderLight),
      ),
      child: Row(
        children: [
          Container(
            width: 44,
            height: 44,
            decoration: BoxDecoration(
              color: AppColors.primaryBlue.withOpacity(0.1),
              borderRadius: BorderRadius.circular(10),
            ),
            child: Icon(
              Icons.medical_information,
              color: AppColors.primaryBlue,
              size: 24,
            ),
          ),
          const SizedBox(width: 12),
          Expanded(
            child: Text(
              diagnosis,
              style: const TextStyle(
                fontWeight: FontWeight.w600,
                fontSize: 15,
              ),
            ),
          ),
          Icon(
            Icons.arrow_forward_ios,
            color: AppColors.textMuted,
            size: 16,
          ),
        ],
      ),
    );
  }
}

class _LabResultCard extends StatelessWidget {
  final LabResult result;

  const _LabResultCard({required this.result});

  @override
  Widget build(BuildContext context) {
    return Container(
      margin: const EdgeInsets.only(bottom: 10),
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(
          color: result.isAbnormal
              ? result.statusColor.withOpacity(0.3)
              : AppColors.borderLight,
        ),
      ),
      child: Row(
        children: [
          Container(
            width: 44,
            height: 44,
            decoration: BoxDecoration(
              color: result.isAbnormal
                  ? result.statusColor.withOpacity(0.1)
                  : AppColors.labColor.withOpacity(0.1),
              borderRadius: BorderRadius.circular(10),
            ),
            child: Icon(
              result.isAbnormal ? Icons.warning_amber : Icons.science,
              color: result.isAbnormal ? result.statusColor : AppColors.labColor,
              size: 24,
            ),
          ),
          const SizedBox(width: 12),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  result.testName,
                  style: const TextStyle(
                    fontWeight: FontWeight.w600,
                    fontSize: 15,
                  ),
                ),
                const SizedBox(height: 2),
                Row(
                  children: [
                    Text(
                      '${result.value} ${result.unit ?? ''}',
                      style: TextStyle(
                        color: result.isAbnormal
                            ? result.statusColor
                            : AppColors.textBody,
                        fontSize: 14,
                        fontWeight:
                            result.isAbnormal ? FontWeight.w600 : FontWeight.normal,
                      ),
                    ),
                    if (result.normalRange != null) ...[
                      const SizedBox(width: 8),
                      Text(
                        '(Normal: ${result.normalRange})',
                        style: TextStyle(
                          color: AppColors.textMuted,
                          fontSize: 12,
                        ),
                      ),
                    ],
                  ],
                ),
              ],
            ),
          ),
          if (result.isAbnormal)
            Container(
              padding: const EdgeInsets.symmetric(
                horizontal: 8,
                vertical: 4,
              ),
              decoration: BoxDecoration(
                color: result.statusColor.withOpacity(0.1),
                borderRadius: BorderRadius.circular(12),
              ),
              child: Text(
                result.status.toUpperCase(),
                style: TextStyle(
                  color: result.statusColor,
                  fontSize: 10,
                  fontWeight: FontWeight.w600,
                ),
              ),
            ),
        ],
      ),
    );
  }
}
