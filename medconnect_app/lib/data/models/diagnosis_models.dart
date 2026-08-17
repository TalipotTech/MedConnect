import 'package:json_annotation/json_annotation.dart';

part 'diagnosis_models.g.dart';

// ============================================================================
// Request Models
// ============================================================================

@JsonSerializable()
class CreateDiagnosisSessionRequest {
  @JsonKey(name: 'consultationId')
  final int consultationId;

  CreateDiagnosisSessionRequest({
    required this.consultationId,
  });

  factory CreateDiagnosisSessionRequest.fromJson(Map<String, dynamic> json) =>
      _$CreateDiagnosisSessionRequestFromJson(json);

  Map<String, dynamic> toJson() => _$CreateDiagnosisSessionRequestToJson(this);
}

// ============================================================================
// Response Models
// ============================================================================

@JsonSerializable()
class DiagnosisSessionResponse {
  final int id;
  @JsonKey(name: 'consultationId')
  final int consultationId;
  @JsonKey(name: 'mongoDocumentId')
  final String mongoDocumentId;
  @JsonKey(name: 'currentVersion')
  final int currentVersion;
  final String status;
  @JsonKey(name: 'isHipaaCompliant')
  final bool isHipaaCompliant;
  @JsonKey(name: 'createdAt')
  final DateTime createdAt;
  @JsonKey(name: 'updatedAt')
  final DateTime updatedAt;

  DiagnosisSessionResponse({
    required this.id,
    required this.consultationId,
    required this.mongoDocumentId,
    required this.currentVersion,
    required this.status,
    required this.isHipaaCompliant,
    required this.createdAt,
    required this.updatedAt,
  });

  factory DiagnosisSessionResponse.fromJson(Map<String, dynamic> json) =>
      _$DiagnosisSessionResponseFromJson(json);

  Map<String, dynamic> toJson() => _$DiagnosisSessionResponseToJson(this);
}

@JsonSerializable()
class DiagnosisVersionResponse {
  final int id;
  @JsonKey(name: 'diagnosisSessionId')
  final int diagnosisSessionId;
  @JsonKey(name: 'versionNumber')
  final int versionNumber;
  @JsonKey(name: 'mongoDocumentId')
  final String mongoDocumentId;
  @JsonKey(name: 'doctorNotes')
  final String? doctorNotes;
  @JsonKey(name: 'imageCount')
  final int imageCount;
  @JsonKey(name: 'aiModelUsed')
  final String? aiModelUsed;
  @JsonKey(name: 'aiConfidence')
  final double? aiConfidence;
  @JsonKey(name: 'capturedImages')
  final List<CapturedImageData> capturedImages;
  @JsonKey(name: 'extractedData')
  final ExtractedDiagnosisData extractedData;
  @JsonKey(name: 'aiSuggestions')
  final AiDiagnosisSuggestions? aiSuggestions;
  @JsonKey(name: 'createdAt')
  final DateTime createdAt;

  DiagnosisVersionResponse({
    required this.id,
    required this.diagnosisSessionId,
    required this.versionNumber,
    required this.mongoDocumentId,
    this.doctorNotes,
    required this.imageCount,
    this.aiModelUsed,
    this.aiConfidence,
    required this.capturedImages,
    required this.extractedData,
    this.aiSuggestions,
    required this.createdAt,
  });

  factory DiagnosisVersionResponse.fromJson(Map<String, dynamic> json) =>
      _$DiagnosisVersionResponseFromJson(json);

  Map<String, dynamic> toJson() => _$DiagnosisVersionResponseToJson(this);
}

// ============================================================================
// Data Models
// ============================================================================

@JsonSerializable()
class CapturedImageData {
  @JsonKey(name: 'imageUrl')
  final String imageUrl;
  @JsonKey(name: 'imageType')
  final String imageType;
  @JsonKey(name: 'ocrResult')
  final OcrExtractionResult? ocrResult;
  @JsonKey(name: 'capturedAt')
  final DateTime capturedAt;

  CapturedImageData({
    required this.imageUrl,
    required this.imageType,
    this.ocrResult,
    required this.capturedAt,
  });

  factory CapturedImageData.fromJson(Map<String, dynamic> json) =>
      _$CapturedImageDataFromJson(json);

  Map<String, dynamic> toJson() => _$CapturedImageDataToJson(this);
}

@JsonSerializable()
class OcrExtractionResult {
  @JsonKey(name: 'rawText')
  final String? rawText;
  final double confidence;
  @JsonKey(name: 'modelUsed')
  final String? modelUsed;
  @JsonKey(name: 'extractedFields')
  final Map<String, dynamic> extractedFields;

  OcrExtractionResult({
    this.rawText,
    required this.confidence,
    this.modelUsed,
    required this.extractedFields,
  });

  factory OcrExtractionResult.fromJson(Map<String, dynamic> json) =>
      _$OcrExtractionResultFromJson(json);

  Map<String, dynamic> toJson() => _$OcrExtractionResultToJson(this);
}

@JsonSerializable()
class ExtractedDiagnosisData {
  final List<String> symptoms;
  final List<String> observations;
  @JsonKey(name: 'chiefComplaints')
  final List<String> chiefComplaints;
  @JsonKey(name: 'physicalExamination')
  final Map<String, String> physicalExamination;
  final Map<String, String> vitals;
  @JsonKey(name: 'preliminaryDiagnosis')
  final List<String> preliminaryDiagnosis;

  ExtractedDiagnosisData({
    required this.symptoms,
    required this.observations,
    required this.chiefComplaints,
    required this.physicalExamination,
    required this.vitals,
    required this.preliminaryDiagnosis,
  });

  factory ExtractedDiagnosisData.fromJson(Map<String, dynamic> json) =>
      _$ExtractedDiagnosisDataFromJson(json);

  Map<String, dynamic> toJson() => _$ExtractedDiagnosisDataToJson(this);
}

@JsonSerializable()
class AiDiagnosisSuggestions {
  @JsonKey(name: 'model_used')
  final String? modelUsed;
  @JsonKey(name: 'confidence_score')
  final double confidenceScore;
  @JsonKey(name: 'suggested_diagnoses')
  final List<SuggestedDiagnosis> suggestedDiagnoses;
  @JsonKey(name: 'recommended_medicines')
  final List<RecommendedMedicine> recommendedMedicines;
  @JsonKey(name: 'recommended_lab_tests')
  final List<RecommendedLabTest> recommendedLabTests;
  @JsonKey(name: 'recommended_procedures')
  final List<RecommendedProcedure> recommendedProcedures;
  @JsonKey(name: 'clinical_reasoning')
  final String? clinicalReasoning;
  @JsonKey(name: 'red_flags')
  final List<String> redFlags;
  @JsonKey(name: 'follow_up_recommendations')
  final String? followUpRecommendations;
  @JsonKey(name: 'generated_at')
  final DateTime generatedAt;

  AiDiagnosisSuggestions({
    this.modelUsed,
    required this.confidenceScore,
    required this.suggestedDiagnoses,
    required this.recommendedMedicines,
    required this.recommendedLabTests,
    required this.recommendedProcedures,
    this.clinicalReasoning,
    required this.redFlags,
    this.followUpRecommendations,
    required this.generatedAt,
  });

  factory AiDiagnosisSuggestions.fromJson(Map<String, dynamic> json) =>
      _$AiDiagnosisSuggestionsFromJson(json);

  Map<String, dynamic> toJson() => _$AiDiagnosisSuggestionsToJson(this);
}

@JsonSerializable()
class SuggestedDiagnosis {
  @JsonKey(name: 'diagnosis_name')
  final String diagnosisName;
  @JsonKey(name: 'icd_10_code')
  final String? icd10Code;
  final double confidence;
  final String? reasoning;
  @JsonKey(name: 'differential_diagnoses')
  final List<String> differentialDiagnoses;

  SuggestedDiagnosis({
    required this.diagnosisName,
    this.icd10Code,
    required this.confidence,
    this.reasoning,
    required this.differentialDiagnoses,
  });

  factory SuggestedDiagnosis.fromJson(Map<String, dynamic> json) =>
      _$SuggestedDiagnosisFromJson(json);

  Map<String, dynamic> toJson() => _$SuggestedDiagnosisToJson(this);
}

@JsonSerializable()
class RecommendedMedicine {
  @JsonKey(name: 'medicine_name')
  final String medicineName;
  @JsonKey(name: 'generic_name')
  final String? genericName;
  final String? dosage;
  final String? frequency;
  final String? duration;
  final String? route;
  final String? rationale;
  final List<String> precautions;
  final List<String> contraindications;

  RecommendedMedicine({
    required this.medicineName,
    this.genericName,
    this.dosage,
    this.frequency,
    this.duration,
    this.route,
    this.rationale,
    required this.precautions,
    required this.contraindications,
  });

  factory RecommendedMedicine.fromJson(Map<String, dynamic> json) =>
      _$RecommendedMedicineFromJson(json);

  Map<String, dynamic> toJson() => _$RecommendedMedicineToJson(this);
}

@JsonSerializable()
class RecommendedLabTest {
  @JsonKey(name: 'test_name')
  final String testName;
  @JsonKey(name: 'test_type')
  final String? testType;
  final String priority;
  final String? reason;
  @JsonKey(name: 'expected_turnaround')
  final String? expectedTurnaround;

  RecommendedLabTest({
    required this.testName,
    this.testType,
    required this.priority,
    this.reason,
    this.expectedTurnaround,
  });

  factory RecommendedLabTest.fromJson(Map<String, dynamic> json) =>
      _$RecommendedLabTestFromJson(json);

  Map<String, dynamic> toJson() => _$RecommendedLabTestToJson(this);
}

@JsonSerializable()
class RecommendedProcedure {
  @JsonKey(name: 'procedure_name')
  final String procedureName;
  @JsonKey(name: 'procedure_type')
  final String? procedureType;
  final String priority;
  final String? reason;
  @JsonKey(name: 'specialist_referral')
  final String? specialistReferral;

  RecommendedProcedure({
    required this.procedureName,
    this.procedureType,
    required this.priority,
    this.reason,
    this.specialistReferral,
  });

  factory RecommendedProcedure.fromJson(Map<String, dynamic> json) =>
      _$RecommendedProcedureFromJson(json);

  Map<String, dynamic> toJson() => _$RecommendedProcedureToJson(this);
}
