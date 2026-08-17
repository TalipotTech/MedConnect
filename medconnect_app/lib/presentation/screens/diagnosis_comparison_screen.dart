import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import '../../data/models/comparison_models.dart';
import '../../data/models/diagnosis_models.dart';
import '../../data/repositories/comparison_repository.dart';
import '../widgets/app_layout.dart';

class DiagnosisComparisonScreen extends StatefulWidget {
  final int versionId;

  const DiagnosisComparisonScreen({
    super.key,
    required this.versionId,
  });

  @override
  State<DiagnosisComparisonScreen> createState() =>
      _DiagnosisComparisonScreenState();
}

class _DiagnosisComparisonScreenState
    extends State<DiagnosisComparisonScreen> {
  final ComparisonRepository _repository = ComparisonRepository();
  
  DualModelComparisonResponse? _comparison;
  bool _isLoading = false;
  bool _isRunningComparison = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    _loadExistingComparison();
  }

  Future<void> _loadExistingComparison() async {
    setState(() {
      _isLoading = true;
      _error = null;
    });

    try {
      final comparison = await _repository.getComparisonByVersion(
        versionId: widget.versionId,
      );
      setState(() {
        _comparison = comparison;
        _isLoading = false;
      });
    } catch (e) {
      // No existing comparison found, that's okay
      setState(() {
        _isLoading = false;
      });
    }
  }

  Future<void> _runComparison() async {
    setState(() {
      _isRunningComparison = true;
      _error = null;
    });

    showDialog(
      context: context,
      barrierDismissible: false,
      builder: (context) => const AlertDialog(
        content: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            CircularProgressIndicator(),
            SizedBox(height: 16),
            Text('Running dual-model analysis...'),
            SizedBox(height: 8),
            Text(
              'This may take 60-90 seconds',
              style: TextStyle(fontSize: 12, color: Colors.grey),
            ),
          ],
        ),
      ),
    );

    try {
      final comparison = await _repository.runDualModelComparison(
        diagnosisVersionId: widget.versionId,
      );

      if (mounted) {
        Navigator.of(context).pop(); // Close dialog
        setState(() {
          _comparison = comparison;
          _isRunningComparison = false;
        });
      }
    } catch (e) {
      if (mounted) {
        Navigator.of(context).pop(); // Close dialog
        setState(() {
          _error = 'Failed to run comparison: ${e.toString()}';
          _isRunningComparison = false;
        });
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return AppLayout(
      child: Scaffold(
        appBar: AppBar(
          title: const Text('AI Model Comparison'),
          leading: IconButton(
            icon: const Icon(Icons.arrow_back),
            onPressed: () => context.pop(),
          ),
        ),
        body: _isLoading
            ? const Center(child: CircularProgressIndicator())
            : _buildContent(),
      ),
    );
  }

  Widget _buildContent() {
    if (_error != null) {
      return Center(
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            const Icon(Icons.error_outline, size: 48, color: Colors.red),
            const SizedBox(height: 16),
            Text(_error!, textAlign: TextAlign.center),
            const SizedBox(height: 16),
            ElevatedButton(
              onPressed: _runComparison,
              child: const Text('Try Again'),
            ),
          ],
        ),
      );
    }

    if (_comparison == null) {
      return _buildStartComparisonView();
    }

    return _buildComparisonResults();
  }

  Widget _buildStartComparisonView() {
    return Center(
      child: Card(
        margin: const EdgeInsets.all(24),
        child: Padding(
          padding: const EdgeInsets.all(32),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              const Icon(
                Icons.compare_arrows,
                size: 64,
                color: Colors.blue,
              ),
              const SizedBox(height: 24),
              const Text(
                'Dual-Model Clinical Decision Support',
                style: TextStyle(
                  fontSize: 24,
                  fontWeight: FontWeight.bold,
                ),
                textAlign: TextAlign.center,
              ),
              const SizedBox(height: 16),
              const Text(
                'Compare diagnosis suggestions from both Gemini 2.5 Flash and Claude 3.5 Sonnet',
                textAlign: TextAlign.center,
                style: TextStyle(fontSize: 16),
              ),
              const SizedBox(height: 8),
              const Text(
                'This provides consensus-based clinical decision support with:',
                textAlign: TextAlign.center,
                style: TextStyle(fontSize: 14, color: Colors.grey),
              ),
              const SizedBox(height: 16),
              const Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    children: [
                      Icon(Icons.check_circle, color: Colors.green, size: 20),
                      SizedBox(width: 8),
                      Text('Agreement score between models'),
                    ],
                  ),
                  SizedBox(height: 8),
                  Row(
                    children: [
                      Icon(Icons.check_circle, color: Colors.green, size: 20),
                      SizedBox(width: 8),
                      Text('Consensus diagnoses'),
                    ],
                  ),
                  SizedBox(height: 8),
                  Row(
                    children: [
                      Icon(Icons.check_circle, color: Colors.green, size: 20),
                      SizedBox(width: 8),
                      Text('Disagreement areas analysis'),
                    ],
                  ),
                  SizedBox(height: 8),
                  Row(
                    children: [
                      Icon(Icons.check_circle, color: Colors.green, size: 20),
                      SizedBox(width: 8),
                      Text('Medicine and test consensus'),
                    ],
                  ),
                ],
              ),
              const SizedBox(height: 32),
              ElevatedButton.icon(
                onPressed: _isRunningComparison ? null : _runComparison,
                icon: const Icon(Icons.play_arrow),
                label: const Text('Run Dual-Model Analysis'),
                style: ElevatedButton.styleFrom(
                  padding: const EdgeInsets.symmetric(
                    horizontal: 32,
                    vertical: 16,
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _buildComparisonResults() {
    final comparison = _comparison!;
    final analysis = comparison.comparisonAnalysis;

    return SingleChildScrollView(
      padding: const EdgeInsets.all(16),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          _buildAgreementScoreCard(comparison.agreementScore),
          const SizedBox(height: 16),
          
          if (analysis?.confidenceComparison != null)
            _buildConfidenceComparisonCard(analysis!.confidenceComparison!),
          const SizedBox(height: 16),
          
          if (analysis?.recommendationSummary != null)
            _buildSummaryCard(analysis!.recommendationSummary!),
          const SizedBox(height: 16),
          
          if (analysis?.clinicalDecisionSupport != null)
            _buildClinicalGuidanceCard(analysis!.clinicalDecisionSupport!),
          const SizedBox(height: 16),
          
          if (analysis?.consensusDiagnoses.isNotEmpty ?? false)
            _buildConsensusDiagnosesCard(analysis!.consensusDiagnoses),
          const SizedBox(height: 16),
          
          if (analysis?.disagreementAreas.isNotEmpty ?? false)
            _buildDisagreementAreasCard(analysis!.disagreementAreas),
          const SizedBox(height: 16),
          
          if (analysis?.medicineConsensus.isNotEmpty ?? false)
            _buildMedicineConsensusCard(analysis!.medicineConsensus),
          const SizedBox(height: 16),
          
          if (analysis?.testConsensus.isNotEmpty ?? false)
            _buildTestConsensusCard(analysis!.testConsensus),
          const SizedBox(height: 16),
          
          _buildDetailedComparisonSection(
            comparison.geminiSuggestions,
            comparison.claudeSuggestions,
          ),
        ],
      ),
    );
  }

  Widget _buildAgreementScoreCard(double score) {
    final percentage = (score * 100).toStringAsFixed(0);
    final Color scoreColor = score >= 0.7
        ? Colors.green
        : score >= 0.4
            ? Colors.orange
            : Colors.red;

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          children: [
            const Text(
              'Overall Agreement Score',
              style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold),
            ),
            const SizedBox(height: 16),
            Stack(
              alignment: Alignment.center,
              children: [
                SizedBox(
                  width: 120,
                  height: 120,
                  child: CircularProgressIndicator(
                    value: score,
                    strokeWidth: 12,
                    backgroundColor: Colors.grey[200],
                    valueColor: AlwaysStoppedAnimation<Color>(scoreColor),
                  ),
                ),
                Text(
                  '$percentage%',
                  style: TextStyle(
                    fontSize: 32,
                    fontWeight: FontWeight.bold,
                    color: scoreColor,
                  ),
                ),
              ],
            ),
            const SizedBox(height: 16),
            Text(
              score >= 0.7
                  ? 'High Agreement - Strong Consensus'
                  : score >= 0.4
                      ? 'Moderate Agreement - Review Carefully'
                      : 'Low Agreement - Further Evaluation Needed',
              textAlign: TextAlign.center,
              style: TextStyle(
                fontSize: 14,
                color: scoreColor,
                fontWeight: FontWeight.w500,
              ),
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildConfidenceComparisonCard(ConfidenceComparison confidence) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text(
              'Confidence Comparison',
              style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold),
            ),
            const SizedBox(height: 16),
            Row(
              children: [
                Expanded(
                  child: Column(
                    children: [
                      const Text('Gemini 2.5 Flash',
                          style: TextStyle(fontWeight: FontWeight.w500)),
                      const SizedBox(height: 8),
                      Text(
                        '${(confidence.geminiOverallConfidence * 100).toStringAsFixed(0)}%',
                        style: const TextStyle(
                          fontSize: 24,
                          fontWeight: FontWeight.bold,
                          color: Colors.blue,
                        ),
                      ),
                    ],
                  ),
                ),
                const Icon(Icons.compare_arrows, size: 32),
                Expanded(
                  child: Column(
                    children: [
                      const Text('Claude 3.5 Sonnet',
                          style: TextStyle(fontWeight: FontWeight.w500)),
                      const SizedBox(height: 8),
                      Text(
                        '${(confidence.claudeOverallConfidence * 100).toStringAsFixed(0)}%',
                        style: const TextStyle(
                          fontSize: 24,
                          fontWeight: FontWeight.bold,
                          color: Colors.purple,
                        ),
                      ),
                    ],
                  ),
                ),
              ],
            ),
            if (confidence.interpretation != null) ...[
              const SizedBox(height: 16),
              Container(
                padding: const EdgeInsets.all(12),
                decoration: BoxDecoration(
                  color: Colors.blue[50],
                  borderRadius: BorderRadius.circular(8),
                ),
                child: Text(confidence.interpretation!),
              ),
            ],
          ],
        ),
      ),
    );
  }

  Widget _buildSummaryCard(String summary) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Row(
              children: [
                Icon(Icons.summarize, color: Colors.blue),
                SizedBox(width: 8),
                Text(
                  'Summary',
                  style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold),
                ),
              ],
            ),
            const SizedBox(height: 12),
            Text(summary),
          ],
        ),
      ),
    );
  }

  Widget _buildClinicalGuidanceCard(String guidance) {
    return Card(
      color: Colors.amber[50],
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Row(
              children: [
                Icon(Icons.medical_services, color: Colors.orange),
                SizedBox(width: 8),
                Text(
                  'Clinical Decision Support',
                  style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold),
                ),
              ],
            ),
            const SizedBox(height: 12),
            Text(guidance),
          ],
        ),
      ),
    );
  }

  Widget _buildConsensusDiagnosesCard(List<ConsensusDiagnosis> diagnoses) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Row(
              children: [
                Icon(Icons.check_circle, color: Colors.green),
                SizedBox(width: 8),
                Text(
                  'Consensus Diagnoses',
                  style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold),
                ),
              ],
            ),
            const SizedBox(height: 12),
            ...diagnoses.map((dx) => _buildConsensusDiagnosisItem(dx)),
          ],
        ),
      ),
    );
  }

  Widget _buildConsensusDiagnosisItem(ConsensusDiagnosis diagnosis) {
    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: Colors.green[50],
        borderRadius: BorderRadius.circular(8),
        border: Border.all(color: Colors.green[200]!),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Expanded(
                child: Text(
                  diagnosis.diagnosisName,
                  style: const TextStyle(
                    fontSize: 16,
                    fontWeight: FontWeight.bold,
                  ),
                ),
              ),
              if (diagnosis.icd10Code != null)
                Chip(
                  label: Text(diagnosis.icd10Code!),
                  backgroundColor: Colors.blue[100],
                ),
            ],
          ),
          const SizedBox(height: 8),
          Row(
            children: [
              const Text('Gemini: ', style: TextStyle(fontWeight: FontWeight.w500)),
              Text(diagnosis.geminiConfidence ?? 'N/A'),
              const SizedBox(width: 16),
              const Text('Claude: ', style: TextStyle(fontWeight: FontWeight.w500)),
              Text(diagnosis.claudeConfidence ?? 'N/A'),
            ],
          ),
          const SizedBox(height: 4),
          Row(
            children: [
              const Text('Consensus: ', style: TextStyle(fontWeight: FontWeight.w500)),
              Text(
                diagnosis.consensusStrength.toUpperCase(),
                style: TextStyle(
                  color: diagnosis.consensusStrength == 'strong'
                      ? Colors.green
                      : diagnosis.consensusStrength == 'moderate'
                          ? Colors.orange
                          : Colors.red,
                  fontWeight: FontWeight.bold,
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }

  Widget _buildDisagreementAreasCard(List<DisagreementArea> disagreements) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Row(
              children: [
                Icon(Icons.warning, color: Colors.orange),
                SizedBox(width: 8),
                Text(
                  'Disagreement Areas',
                  style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold),
                ),
              ],
            ),
            const SizedBox(height: 12),
            ...disagreements.map((area) => _buildDisagreementItem(area)),
          ],
        ),
      ),
    );
  }

  Widget _buildDisagreementItem(DisagreementArea area) {
    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: Colors.orange[50],
        borderRadius: BorderRadius.circular(8),
        border: Border.all(color: Colors.orange[200]!),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            area.areaType.toUpperCase(),
            style: const TextStyle(
              fontSize: 12,
              fontWeight: FontWeight.bold,
              color: Colors.orange,
            ),
          ),
          const SizedBox(height: 8),
          if (area.geminiSuggestion != null) ...[
            const Text('🔵 Gemini:',
                style: TextStyle(fontWeight: FontWeight.w500)),
            Text(area.geminiSuggestion!),
            const SizedBox(height: 4),
          ],
          if (area.claudeSuggestion != null) ...[
            const Text('🟣 Claude:',
                style: TextStyle(fontWeight: FontWeight.w500)),
            Text(area.claudeSuggestion!),
            const SizedBox(height: 4),
          ],
          if (area.resolutionGuidance != null) ...[
            const SizedBox(height: 4),
            Text(
              '💡 ${area.resolutionGuidance}',
              style: const TextStyle(fontStyle: FontStyle.italic, fontSize: 12),
            ),
          ],
        ],
      ),
    );
  }

  Widget _buildMedicineConsensusCard(List<MedicineConsensus> medicines) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Row(
              children: [
                Icon(Icons.medication, color: Colors.blue),
                SizedBox(width: 8),
                Text(
                  'Medicine Consensus',
                  style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold),
                ),
              ],
            ),
            const SizedBox(height: 12),
            ...medicines.map((med) => _buildMedicineConsensusItem(med)),
          ],
        ),
      ),
    );
  }

  Widget _buildMedicineConsensusItem(MedicineConsensus medicine) {
    final agreementColor =
        medicine.bothModelsAgree ? Colors.green : Colors.orange;

    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: medicine.bothModelsAgree ? Colors.green[50] : Colors.orange[50],
        borderRadius: BorderRadius.circular(8),
        border: Border.all(color: agreementColor[200]!),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Icon(
                medicine.bothModelsAgree ? Icons.check_circle : Icons.info,
                color: agreementColor,
                size: 20,
              ),
              const SizedBox(width: 8),
              Expanded(
                child: Text(
                  medicine.medicineName,
                  style: const TextStyle(
                    fontSize: 16,
                    fontWeight: FontWeight.bold,
                  ),
                ),
              ),
            ],
          ),
          if (medicine.genericName != null) ...[
            const SizedBox(height: 4),
            Text(
              'Generic: ${medicine.genericName}',
              style: const TextStyle(fontSize: 12, color: Colors.grey),
            ),
          ],
          const SizedBox(height: 8),
          if (medicine.recommendation != null)
            Text(medicine.recommendation!,
                style: const TextStyle(fontSize: 14)),
          const SizedBox(height: 4),
          LinearProgressIndicator(
            value: medicine.safetyScore,
            backgroundColor: Colors.grey[200],
            valueColor: AlwaysStoppedAnimation<Color>(
              medicine.safetyScore >= 0.8 ? Colors.green : Colors.orange,
            ),
          ),
          const SizedBox(height: 4),
          Text(
            'Safety Score: ${(medicine.safetyScore * 100).toStringAsFixed(0)}%',
            style: const TextStyle(fontSize: 12),
          ),
        ],
      ),
    );
  }

  Widget _buildTestConsensusCard(List<TestConsensus> tests) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Row(
              children: [
                Icon(Icons.science, color: Colors.blue),
                SizedBox(width: 8),
                Text(
                  'Lab Test Consensus',
                  style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold),
                ),
              ],
            ),
            const SizedBox(height: 12),
            ...tests.map((test) => _buildTestConsensusItem(test)),
          ],
        ),
      ),
    );
  }

  Widget _buildTestConsensusItem(TestConsensus test) {
    final agreementColor =
        test.bothModelsAgree ? Colors.green : Colors.orange;

    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: test.bothModelsAgree ? Colors.green[50] : Colors.orange[50],
        borderRadius: BorderRadius.circular(8),
        border: Border.all(color: agreementColor[200]!),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Icon(
                test.bothModelsAgree ? Icons.check_circle : Icons.info,
                color: agreementColor,
                size: 20,
              ),
              const SizedBox(width: 8),
              Expanded(
                child: Text(
                  test.testName,
                  style: const TextStyle(
                    fontSize: 16,
                    fontWeight: FontWeight.bold,
                  ),
                ),
              ),
            ],
          ),
          const SizedBox(height: 8),
          if (test.recommendation != null)
            Text(test.recommendation!,
                style: const TextStyle(fontSize: 14)),
          const SizedBox(height: 4),
          Text(
            'Clinical Utility: ${test.clinicalUtility.toUpperCase()}',
            style: TextStyle(
              fontSize: 12,
              fontWeight: FontWeight.w500,
              color: test.clinicalUtility == 'high'
                  ? Colors.green
                  : Colors.orange,
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildDetailedComparisonSection(
    AiDiagnosisSuggestions? gemini,
    AiDiagnosisSuggestions? claude,
  ) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text(
              'Detailed Model Outputs',
              style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold),
            ),
            const SizedBox(height: 16),
            Row(
              children: [
                Expanded(
                  child: ElevatedButton.icon(
                    onPressed: gemini != null
                        ? () => _showModelDetails(context, 'Gemini 2.5 Flash', gemini)
                        : null,
                    icon: const Icon(Icons.visibility),
                    label: const Text('View Gemini Details'),
                    style: ElevatedButton.styleFrom(
                      backgroundColor: Colors.blue,
                    ),
                  ),
                ),
                const SizedBox(width: 16),
                Expanded(
                  child: ElevatedButton.icon(
                    onPressed: claude != null
                        ? () => _showModelDetails(context, 'Claude 3.5 Sonnet', claude)
                        : null,
                    icon: const Icon(Icons.visibility),
                    label: const Text('View Claude Details'),
                    style: ElevatedButton.styleFrom(
                      backgroundColor: Colors.purple,
                    ),
                  ),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }

  void _showModelDetails(
      BuildContext context, String modelName, AiDiagnosisSuggestions suggestions) {
    showDialog(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(modelName),
        content: SingleChildScrollView(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            mainAxisSize: MainAxisSize.min,
            children: [
              if (suggestions.clinicalReasoning != null) ...[
                const Text('Clinical Reasoning:',
                    style: TextStyle(fontWeight: FontWeight.bold)),
                Text(suggestions.clinicalReasoning!),
                const SizedBox(height: 16),
              ],
              Text(
                'Diagnoses: ${suggestions.suggestedDiagnoses.length}',
                style: const TextStyle(fontWeight: FontWeight.bold),
              ),
              Text(
                'Medicines: ${suggestions.recommendedMedicines.length}',
                style: const TextStyle(fontWeight: FontWeight.bold),
              ),
              Text(
                'Lab Tests: ${suggestions.recommendedLabTests.length}',
                style: const TextStyle(fontWeight: FontWeight.bold),
              ),
              Text(
                'Procedures: ${suggestions.recommendedProcedures.length}',
                style: const TextStyle(fontWeight: FontWeight.bold),
              ),
            ],
          ),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(context).pop(),
            child: const Text('Close'),
          ),
        ],
      ),
    );
  }
}
