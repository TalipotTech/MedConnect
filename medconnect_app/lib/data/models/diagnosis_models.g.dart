// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'diagnosis_models.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreateDiagnosisSessionRequest _$CreateDiagnosisSessionRequestFromJson(
        Map<String, dynamic> json) =>
    CreateDiagnosisSessionRequest(
      consultationId: (json['consultationId'] as num).toInt(),
    );

Map<String, dynamic> _$CreateDiagnosisSessionRequestToJson(
        CreateDiagnosisSessionRequest instance) =>
    <String, dynamic>{
      'consultationId': instance.consultationId,
    };

DiagnosisSessionResponse _$DiagnosisSessionResponseFromJson(
        Map<String, dynamic> json) =>
    DiagnosisSessionResponse(
      id: (json['id'] as num).toInt(),
      consultationId: (json['consultationId'] as num).toInt(),
      mongoDocumentId: json['mongoDocumentId'] as String,
      currentVersion: (json['currentVersion'] as num).toInt(),
      status: json['status'] as String,
      isHipaaCompliant: json['isHipaaCompliant'] as bool,
      createdAt: DateTime.parse(json['createdAt'] as String),
      updatedAt: DateTime.parse(json['updatedAt'] as String),
    );

Map<String, dynamic> _$DiagnosisSessionResponseToJson(
        DiagnosisSessionResponse instance) =>
    <String, dynamic>{
      'id': instance.id,
      'consultationId': instance.consultationId,
      'mongoDocumentId': instance.mongoDocumentId,
      'currentVersion': instance.currentVersion,
      'status': instance.status,
      'isHipaaCompliant': instance.isHipaaCompliant,
      'createdAt': instance.createdAt.toIso8601String(),
      'updatedAt': instance.updatedAt.toIso8601String(),
    };

DiagnosisVersionResponse _$DiagnosisVersionResponseFromJson(
        Map<String, dynamic> json) =>
    DiagnosisVersionResponse(
      id: (json['id'] as num).toInt(),
      diagnosisSessionId: (json['diagnosisSessionId'] as num).toInt(),
      versionNumber: (json['versionNumber'] as num).toInt(),
      mongoDocumentId: json['mongoDocumentId'] as String,
      doctorNotes: json['doctorNotes'] as String?,
      imageCount: (json['imageCount'] as num).toInt(),
      aiModelUsed: json['aiModelUsed'] as String?,
      aiConfidence: (json['aiConfidence'] as num?)?.toDouble(),
      capturedImages: (json['capturedImages'] as List<dynamic>)
          .map((e) => CapturedImageData.fromJson(e as Map<String, dynamic>))
          .toList(),
      extractedData: ExtractedDiagnosisData.fromJson(
          json['extractedData'] as Map<String, dynamic>),
      aiSuggestions: json['aiSuggestions'] == null
          ? null
          : AiDiagnosisSuggestions.fromJson(
              json['aiSuggestions'] as Map<String, dynamic>),
      createdAt: DateTime.parse(json['createdAt'] as String),
    );

Map<String, dynamic> _$DiagnosisVersionResponseToJson(
        DiagnosisVersionResponse instance) =>
    <String, dynamic>{
      'id': instance.id,
      'diagnosisSessionId': instance.diagnosisSessionId,
      'versionNumber': instance.versionNumber,
      'mongoDocumentId': instance.mongoDocumentId,
      'doctorNotes': instance.doctorNotes,
      'imageCount': instance.imageCount,
      'aiModelUsed': instance.aiModelUsed,
      'aiConfidence': instance.aiConfidence,
      'capturedImages': instance.capturedImages,
      'extractedData': instance.extractedData,
      'aiSuggestions': instance.aiSuggestions,
      'createdAt': instance.createdAt.toIso8601String(),
    };

CapturedImageData _$CapturedImageDataFromJson(Map<String, dynamic> json) =>
    CapturedImageData(
      imageUrl: json['imageUrl'] as String,
      imageType: json['imageType'] as String,
      ocrResult: json['ocrResult'] == null
          ? null
          : OcrExtractionResult.fromJson(
              json['ocrResult'] as Map<String, dynamic>),
      capturedAt: DateTime.parse(json['capturedAt'] as String),
    );

Map<String, dynamic> _$CapturedImageDataToJson(CapturedImageData instance) =>
    <String, dynamic>{
      'imageUrl': instance.imageUrl,
      'imageType': instance.imageType,
      'ocrResult': instance.ocrResult,
      'capturedAt': instance.capturedAt.toIso8601String(),
    };

OcrExtractionResult _$OcrExtractionResultFromJson(Map<String, dynamic> json) =>
    OcrExtractionResult(
      rawText: json['rawText'] as String?,
      confidence: (json['confidence'] as num).toDouble(),
      modelUsed: json['modelUsed'] as String?,
      extractedFields: json['extractedFields'] as Map<String, dynamic>,
    );

Map<String, dynamic> _$OcrExtractionResultToJson(
        OcrExtractionResult instance) =>
    <String, dynamic>{
      'rawText': instance.rawText,
      'confidence': instance.confidence,
      'modelUsed': instance.modelUsed,
      'extractedFields': instance.extractedFields,
    };

ExtractedDiagnosisData _$ExtractedDiagnosisDataFromJson(
        Map<String, dynamic> json) =>
    ExtractedDiagnosisData(
      symptoms:
          (json['symptoms'] as List<dynamic>).map((e) => e as String).toList(),
      observations: (json['observations'] as List<dynamic>)
          .map((e) => e as String)
          .toList(),
      chiefComplaints: (json['chiefComplaints'] as List<dynamic>)
          .map((e) => e as String)
          .toList(),
      physicalExamination:
          Map<String, String>.from(json['physicalExamination'] as Map),
      vitals: Map<String, String>.from(json['vitals'] as Map),
      preliminaryDiagnosis: (json['preliminaryDiagnosis'] as List<dynamic>)
          .map((e) => e as String)
          .toList(),
    );

Map<String, dynamic> _$ExtractedDiagnosisDataToJson(
        ExtractedDiagnosisData instance) =>
    <String, dynamic>{
      'symptoms': instance.symptoms,
      'observations': instance.observations,
      'chiefComplaints': instance.chiefComplaints,
      'physicalExamination': instance.physicalExamination,
      'vitals': instance.vitals,
      'preliminaryDiagnosis': instance.preliminaryDiagnosis,
    };

AiDiagnosisSuggestions _$AiDiagnosisSuggestionsFromJson(
        Map<String, dynamic> json) =>
    AiDiagnosisSuggestions(
      modelUsed: json['model_used'] as String?,
      confidenceScore: (json['confidence_score'] as num).toDouble(),
      suggestedDiagnoses: (json['suggested_diagnoses'] as List<dynamic>)
          .map((e) => SuggestedDiagnosis.fromJson(e as Map<String, dynamic>))
          .toList(),
      recommendedMedicines: (json['recommended_medicines'] as List<dynamic>)
          .map((e) => RecommendedMedicine.fromJson(e as Map<String, dynamic>))
          .toList(),
      recommendedLabTests: (json['recommended_lab_tests'] as List<dynamic>)
          .map((e) => RecommendedLabTest.fromJson(e as Map<String, dynamic>))
          .toList(),
      recommendedProcedures: (json['recommended_procedures'] as List<dynamic>)
          .map((e) => RecommendedProcedure.fromJson(e as Map<String, dynamic>))
          .toList(),
      clinicalReasoning: json['clinical_reasoning'] as String?,
      redFlags:
          (json['red_flags'] as List<dynamic>).map((e) => e as String).toList(),
      followUpRecommendations: json['follow_up_recommendations'] as String?,
      generatedAt: DateTime.parse(json['generated_at'] as String),
    );

Map<String, dynamic> _$AiDiagnosisSuggestionsToJson(
        AiDiagnosisSuggestions instance) =>
    <String, dynamic>{
      'model_used': instance.modelUsed,
      'confidence_score': instance.confidenceScore,
      'suggested_diagnoses': instance.suggestedDiagnoses,
      'recommended_medicines': instance.recommendedMedicines,
      'recommended_lab_tests': instance.recommendedLabTests,
      'recommended_procedures': instance.recommendedProcedures,
      'clinical_reasoning': instance.clinicalReasoning,
      'red_flags': instance.redFlags,
      'follow_up_recommendations': instance.followUpRecommendations,
      'generated_at': instance.generatedAt.toIso8601String(),
    };

SuggestedDiagnosis _$SuggestedDiagnosisFromJson(Map<String, dynamic> json) =>
    SuggestedDiagnosis(
      diagnosisName: json['diagnosis_name'] as String,
      icd10Code: json['icd_10_code'] as String?,
      confidence: (json['confidence'] as num).toDouble(),
      reasoning: json['reasoning'] as String?,
      differentialDiagnoses: (json['differential_diagnoses'] as List<dynamic>)
          .map((e) => e as String)
          .toList(),
    );

Map<String, dynamic> _$SuggestedDiagnosisToJson(SuggestedDiagnosis instance) =>
    <String, dynamic>{
      'diagnosis_name': instance.diagnosisName,
      'icd_10_code': instance.icd10Code,
      'confidence': instance.confidence,
      'reasoning': instance.reasoning,
      'differential_diagnoses': instance.differentialDiagnoses,
    };

RecommendedMedicine _$RecommendedMedicineFromJson(Map<String, dynamic> json) =>
    RecommendedMedicine(
      medicineName: json['medicine_name'] as String,
      genericName: json['generic_name'] as String?,
      dosage: json['dosage'] as String?,
      frequency: json['frequency'] as String?,
      duration: json['duration'] as String?,
      route: json['route'] as String?,
      rationale: json['rationale'] as String?,
      precautions: (json['precautions'] as List<dynamic>)
          .map((e) => e as String)
          .toList(),
      contraindications: (json['contraindications'] as List<dynamic>)
          .map((e) => e as String)
          .toList(),
    );

Map<String, dynamic> _$RecommendedMedicineToJson(
        RecommendedMedicine instance) =>
    <String, dynamic>{
      'medicine_name': instance.medicineName,
      'generic_name': instance.genericName,
      'dosage': instance.dosage,
      'frequency': instance.frequency,
      'duration': instance.duration,
      'route': instance.route,
      'rationale': instance.rationale,
      'precautions': instance.precautions,
      'contraindications': instance.contraindications,
    };

RecommendedLabTest _$RecommendedLabTestFromJson(Map<String, dynamic> json) =>
    RecommendedLabTest(
      testName: json['test_name'] as String,
      testType: json['test_type'] as String?,
      priority: json['priority'] as String,
      reason: json['reason'] as String?,
      expectedTurnaround: json['expected_turnaround'] as String?,
    );

Map<String, dynamic> _$RecommendedLabTestToJson(RecommendedLabTest instance) =>
    <String, dynamic>{
      'test_name': instance.testName,
      'test_type': instance.testType,
      'priority': instance.priority,
      'reason': instance.reason,
      'expected_turnaround': instance.expectedTurnaround,
    };

RecommendedProcedure _$RecommendedProcedureFromJson(
        Map<String, dynamic> json) =>
    RecommendedProcedure(
      procedureName: json['procedure_name'] as String,
      procedureType: json['procedure_type'] as String?,
      priority: json['priority'] as String,
      reason: json['reason'] as String?,
      specialistReferral: json['specialist_referral'] as String?,
    );

Map<String, dynamic> _$RecommendedProcedureToJson(
        RecommendedProcedure instance) =>
    <String, dynamic>{
      'procedure_name': instance.procedureName,
      'procedure_type': instance.procedureType,
      'priority': instance.priority,
      'reason': instance.reason,
      'specialist_referral': instance.specialistReferral,
    };
