// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'comparison_models.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

DualModelComparisonRequest _$DualModelComparisonRequestFromJson(
        Map<String, dynamic> json) =>
    DualModelComparisonRequest(
      diagnosisVersionId: (json['diagnosisVersionId'] as num).toInt(),
    );

Map<String, dynamic> _$DualModelComparisonRequestToJson(
        DualModelComparisonRequest instance) =>
    <String, dynamic>{
      'diagnosisVersionId': instance.diagnosisVersionId,
    };

DualModelComparisonResponse _$DualModelComparisonResponseFromJson(
        Map<String, dynamic> json) =>
    DualModelComparisonResponse(
      comparisonId: json['comparisonId'] as String,
      diagnosisVersionId: (json['diagnosisVersionId'] as num).toInt(),
      geminiSuggestions: json['geminiSuggestions'] == null
          ? null
          : AiDiagnosisSuggestions.fromJson(
              json['geminiSuggestions'] as Map<String, dynamic>),
      claudeSuggestions: json['claudeSuggestions'] == null
          ? null
          : AiDiagnosisSuggestions.fromJson(
              json['claudeSuggestions'] as Map<String, dynamic>),
      comparisonAnalysis: json['comparisonAnalysis'] == null
          ? null
          : ComparisonAnalysis.fromJson(
              json['comparisonAnalysis'] as Map<String, dynamic>),
      agreementScore: (json['agreementScore'] as num).toDouble(),
      comparisonStatus: json['comparisonStatus'] as String,
      createdAt: DateTime.parse(json['createdAt'] as String),
    );

Map<String, dynamic> _$DualModelComparisonResponseToJson(
        DualModelComparisonResponse instance) =>
    <String, dynamic>{
      'comparisonId': instance.comparisonId,
      'diagnosisVersionId': instance.diagnosisVersionId,
      'geminiSuggestions': instance.geminiSuggestions,
      'claudeSuggestions': instance.claudeSuggestions,
      'comparisonAnalysis': instance.comparisonAnalysis,
      'agreementScore': instance.agreementScore,
      'comparisonStatus': instance.comparisonStatus,
      'createdAt': instance.createdAt.toIso8601String(),
    };

ComparisonAnalysis _$ComparisonAnalysisFromJson(Map<String, dynamic> json) =>
    ComparisonAnalysis(
      consensusDiagnoses: (json['consensus_diagnoses'] as List<dynamic>)
          .map((e) => ConsensusDiagnosis.fromJson(e as Map<String, dynamic>))
          .toList(),
      disagreementAreas: (json['disagreement_areas'] as List<dynamic>)
          .map((e) => DisagreementArea.fromJson(e as Map<String, dynamic>))
          .toList(),
      medicineConsensus: (json['medicine_consensus'] as List<dynamic>)
          .map((e) => MedicineConsensus.fromJson(e as Map<String, dynamic>))
          .toList(),
      testConsensus: (json['test_consensus'] as List<dynamic>)
          .map((e) => TestConsensus.fromJson(e as Map<String, dynamic>))
          .toList(),
      overallAgreementScore:
          (json['overall_agreement_score'] as num).toDouble(),
      confidenceComparison: json['confidence_comparison'] == null
          ? null
          : ConfidenceComparison.fromJson(
              json['confidence_comparison'] as Map<String, dynamic>),
      recommendationSummary: json['recommendation_summary'] as String?,
      clinicalDecisionSupport: json['clinical_decision_support'] as String?,
    );

Map<String, dynamic> _$ComparisonAnalysisToJson(ComparisonAnalysis instance) =>
    <String, dynamic>{
      'consensus_diagnoses': instance.consensusDiagnoses,
      'disagreement_areas': instance.disagreementAreas,
      'medicine_consensus': instance.medicineConsensus,
      'test_consensus': instance.testConsensus,
      'overall_agreement_score': instance.overallAgreementScore,
      'confidence_comparison': instance.confidenceComparison,
      'recommendation_summary': instance.recommendationSummary,
      'clinical_decision_support': instance.clinicalDecisionSupport,
    };

ConsensusDiagnosis _$ConsensusDiagnosisFromJson(Map<String, dynamic> json) =>
    ConsensusDiagnosis(
      diagnosisName: json['diagnosis_name'] as String,
      icd10Code: json['icd_10_code'] as String?,
      geminiConfidence: json['gemini_confidence'] as String?,
      claudeConfidence: json['claude_confidence'] as String?,
      consensusStrength: json['consensus_strength'] as String,
      combinedReasoning: json['combined_reasoning'] as String?,
    );

Map<String, dynamic> _$ConsensusDiagnosisToJson(ConsensusDiagnosis instance) =>
    <String, dynamic>{
      'diagnosis_name': instance.diagnosisName,
      'icd_10_code': instance.icd10Code,
      'gemini_confidence': instance.geminiConfidence,
      'claude_confidence': instance.claudeConfidence,
      'consensus_strength': instance.consensusStrength,
      'combined_reasoning': instance.combinedReasoning,
    };

DisagreementArea _$DisagreementAreaFromJson(Map<String, dynamic> json) =>
    DisagreementArea(
      areaType: json['area_type'] as String,
      geminiSuggestion: json['gemini_suggestion'] as String?,
      claudeSuggestion: json['claude_suggestion'] as String?,
      clinicalSignificance: json['clinical_significance'] as String,
      resolutionGuidance: json['resolution_guidance'] as String?,
    );

Map<String, dynamic> _$DisagreementAreaToJson(DisagreementArea instance) =>
    <String, dynamic>{
      'area_type': instance.areaType,
      'gemini_suggestion': instance.geminiSuggestion,
      'claude_suggestion': instance.claudeSuggestion,
      'clinical_significance': instance.clinicalSignificance,
      'resolution_guidance': instance.resolutionGuidance,
    };

MedicineConsensus _$MedicineConsensusFromJson(Map<String, dynamic> json) =>
    MedicineConsensus(
      medicineName: json['medicine_name'] as String,
      genericName: json['generic_name'] as String?,
      bothModelsAgree: json['both_models_agree'] as bool,
      geminiDosage: json['gemini_dosage'] as String?,
      claudeDosage: json['claude_dosage'] as String?,
      safetyScore: (json['safety_score'] as num).toDouble(),
      recommendation: json['recommendation'] as String?,
    );

Map<String, dynamic> _$MedicineConsensusToJson(MedicineConsensus instance) =>
    <String, dynamic>{
      'medicine_name': instance.medicineName,
      'generic_name': instance.genericName,
      'both_models_agree': instance.bothModelsAgree,
      'gemini_dosage': instance.geminiDosage,
      'claude_dosage': instance.claudeDosage,
      'safety_score': instance.safetyScore,
      'recommendation': instance.recommendation,
    };

TestConsensus _$TestConsensusFromJson(Map<String, dynamic> json) =>
    TestConsensus(
      testName: json['test_name'] as String,
      bothModelsAgree: json['both_models_agree'] as bool,
      geminiPriority: json['gemini_priority'] as String?,
      claudePriority: json['claude_priority'] as String?,
      clinicalUtility: json['clinical_utility'] as String,
      recommendation: json['recommendation'] as String?,
    );

Map<String, dynamic> _$TestConsensusToJson(TestConsensus instance) =>
    <String, dynamic>{
      'test_name': instance.testName,
      'both_models_agree': instance.bothModelsAgree,
      'gemini_priority': instance.geminiPriority,
      'claude_priority': instance.claudePriority,
      'clinical_utility': instance.clinicalUtility,
      'recommendation': instance.recommendation,
    };

ConfidenceComparison _$ConfidenceComparisonFromJson(
        Map<String, dynamic> json) =>
    ConfidenceComparison(
      geminiOverallConfidence:
          (json['gemini_overall_confidence'] as num).toDouble(),
      claudeOverallConfidence:
          (json['claude_overall_confidence'] as num).toDouble(),
      confidenceDelta: (json['confidence_delta'] as num).toDouble(),
      higherConfidenceModel: json['higher_confidence_model'] as String?,
      interpretation: json['interpretation'] as String?,
    );

Map<String, dynamic> _$ConfidenceComparisonToJson(
        ConfidenceComparison instance) =>
    <String, dynamic>{
      'gemini_overall_confidence': instance.geminiOverallConfidence,
      'claude_overall_confidence': instance.claudeOverallConfidence,
      'confidence_delta': instance.confidenceDelta,
      'higher_confidence_model': instance.higherConfidenceModel,
      'interpretation': instance.interpretation,
    };
