import 'package:json_annotation/json_annotation.dart';
import 'diagnosis_models.dart';

part 'comparison_models.g.dart';

// ============================================================================
// Request Models
// ============================================================================

@JsonSerializable()
class DualModelComparisonRequest {
  @JsonKey(name: 'diagnosisVersionId')
  final int diagnosisVersionId;

  DualModelComparisonRequest({
    required this.diagnosisVersionId,
  });

  factory DualModelComparisonRequest.fromJson(Map<String, dynamic> json) =>
      _$DualModelComparisonRequestFromJson(json);

  Map<String, dynamic> toJson() => _$DualModelComparisonRequestToJson(this);
}

// ============================================================================
// Response Models
// ============================================================================

@JsonSerializable()
class DualModelComparisonResponse {
  @JsonKey(name: 'comparisonId')
  final String comparisonId;

  @JsonKey(name: 'diagnosisVersionId')
  final int diagnosisVersionId;

  @JsonKey(name: 'geminiSuggestions')
  final AiDiagnosisSuggestions? geminiSuggestions;

  @JsonKey(name: 'claudeSuggestions')
  final AiDiagnosisSuggestions? claudeSuggestions;

  @JsonKey(name: 'comparisonAnalysis')
  final ComparisonAnalysis? comparisonAnalysis;

  @JsonKey(name: 'agreementScore')
  final double agreementScore;

  @JsonKey(name: 'comparisonStatus')
  final String comparisonStatus;

  @JsonKey(name: 'createdAt')
  final DateTime createdAt;

  DualModelComparisonResponse({
    required this.comparisonId,
    required this.diagnosisVersionId,
    this.geminiSuggestions,
    this.claudeSuggestions,
    this.comparisonAnalysis,
    required this.agreementScore,
    required this.comparisonStatus,
    required this.createdAt,
  });

  factory DualModelComparisonResponse.fromJson(Map<String, dynamic> json) =>
      _$DualModelComparisonResponseFromJson(json);

  Map<String, dynamic> toJson() => _$DualModelComparisonResponseToJson(this);
}

// ============================================================================
// Comparison Analysis Models
// ============================================================================

@JsonSerializable()
class ComparisonAnalysis {
  @JsonKey(name: 'consensus_diagnoses')
  final List<ConsensusDiagnosis> consensusDiagnoses;

  @JsonKey(name: 'disagreement_areas')
  final List<DisagreementArea> disagreementAreas;

  @JsonKey(name: 'medicine_consensus')
  final List<MedicineConsensus> medicineConsensus;

  @JsonKey(name: 'test_consensus')
  final List<TestConsensus> testConsensus;

  @JsonKey(name: 'overall_agreement_score')
  final double overallAgreementScore;

  @JsonKey(name: 'confidence_comparison')
  final ConfidenceComparison? confidenceComparison;

  @JsonKey(name: 'recommendation_summary')
  final String? recommendationSummary;

  @JsonKey(name: 'clinical_decision_support')
  final String? clinicalDecisionSupport;

  ComparisonAnalysis({
    required this.consensusDiagnoses,
    required this.disagreementAreas,
    required this.medicineConsensus,
    required this.testConsensus,
    required this.overallAgreementScore,
    this.confidenceComparison,
    this.recommendationSummary,
    this.clinicalDecisionSupport,
  });

  factory ComparisonAnalysis.fromJson(Map<String, dynamic> json) =>
      _$ComparisonAnalysisFromJson(json);

  Map<String, dynamic> toJson() => _$ComparisonAnalysisToJson(this);
}

@JsonSerializable()
class ConsensusDiagnosis {
  @JsonKey(name: 'diagnosis_name')
  final String diagnosisName;

  @JsonKey(name: 'icd_10_code')
  final String? icd10Code;

  @JsonKey(name: 'gemini_confidence')
  final String? geminiConfidence;

  @JsonKey(name: 'claude_confidence')
  final String? claudeConfidence;

  @JsonKey(name: 'consensus_strength')
  final String consensusStrength;

  @JsonKey(name: 'combined_reasoning')
  final String? combinedReasoning;

  ConsensusDiagnosis({
    required this.diagnosisName,
    this.icd10Code,
    this.geminiConfidence,
    this.claudeConfidence,
    required this.consensusStrength,
    this.combinedReasoning,
  });

  factory ConsensusDiagnosis.fromJson(Map<String, dynamic> json) =>
      _$ConsensusDiagnosisFromJson(json);

  Map<String, dynamic> toJson() => _$ConsensusDiagnosisToJson(this);
}

@JsonSerializable()
class DisagreementArea {
  @JsonKey(name: 'area_type')
  final String areaType;

  @JsonKey(name: 'gemini_suggestion')
  final String? geminiSuggestion;

  @JsonKey(name: 'claude_suggestion')
  final String? claudeSuggestion;

  @JsonKey(name: 'clinical_significance')
  final String clinicalSignificance;

  @JsonKey(name: 'resolution_guidance')
  final String? resolutionGuidance;

  DisagreementArea({
    required this.areaType,
    this.geminiSuggestion,
    this.claudeSuggestion,
    required this.clinicalSignificance,
    this.resolutionGuidance,
  });

  factory DisagreementArea.fromJson(Map<String, dynamic> json) =>
      _$DisagreementAreaFromJson(json);

  Map<String, dynamic> toJson() => _$DisagreementAreaToJson(this);
}

@JsonSerializable()
class MedicineConsensus {
  @JsonKey(name: 'medicine_name')
  final String medicineName;

  @JsonKey(name: 'generic_name')
  final String? genericName;

  @JsonKey(name: 'both_models_agree')
  final bool bothModelsAgree;

  @JsonKey(name: 'gemini_dosage')
  final String? geminiDosage;

  @JsonKey(name: 'claude_dosage')
  final String? claudeDosage;

  @JsonKey(name: 'safety_score')
  final double safetyScore;

  @JsonKey(name: 'recommendation')
  final String? recommendation;

  MedicineConsensus({
    required this.medicineName,
    this.genericName,
    required this.bothModelsAgree,
    this.geminiDosage,
    this.claudeDosage,
    required this.safetyScore,
    this.recommendation,
  });

  factory MedicineConsensus.fromJson(Map<String, dynamic> json) =>
      _$MedicineConsensusFromJson(json);

  Map<String, dynamic> toJson() => _$MedicineConsensusToJson(this);
}

@JsonSerializable()
class TestConsensus {
  @JsonKey(name: 'test_name')
  final String testName;

  @JsonKey(name: 'both_models_agree')
  final bool bothModelsAgree;

  @JsonKey(name: 'gemini_priority')
  final String? geminiPriority;

  @JsonKey(name: 'claude_priority')
  final String? claudePriority;

  @JsonKey(name: 'clinical_utility')
  final String clinicalUtility;

  @JsonKey(name: 'recommendation')
  final String? recommendation;

  TestConsensus({
    required this.testName,
    required this.bothModelsAgree,
    this.geminiPriority,
    this.claudePriority,
    required this.clinicalUtility,
    this.recommendation,
  });

  factory TestConsensus.fromJson(Map<String, dynamic> json) =>
      _$TestConsensusFromJson(json);

  Map<String, dynamic> toJson() => _$TestConsensusToJson(this);
}

@JsonSerializable()
class ConfidenceComparison {
  @JsonKey(name: 'gemini_overall_confidence')
  final double geminiOverallConfidence;

  @JsonKey(name: 'claude_overall_confidence')
  final double claudeOverallConfidence;

  @JsonKey(name: 'confidence_delta')
  final double confidenceDelta;

  @JsonKey(name: 'higher_confidence_model')
  final String? higherConfidenceModel;

  @JsonKey(name: 'interpretation')
  final String? interpretation;

  ConfidenceComparison({
    required this.geminiOverallConfidence,
    required this.claudeOverallConfidence,
    required this.confidenceDelta,
    this.higherConfidenceModel,
    this.interpretation,
  });

  factory ConfidenceComparison.fromJson(Map<String, dynamic> json) =>
      _$ConfidenceComparisonFromJson(json);

  Map<String, dynamic> toJson() => _$ConfidenceComparisonToJson(this);
}
