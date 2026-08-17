// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'ocr_extraction_models.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

OcrExtractionResponse _$OcrExtractionResponseFromJson(
        Map<String, dynamic> json) =>
    OcrExtractionResponse(
      id: json['id'] as String,
      region: ExtractionRegion.fromJson(json['region'] as Map<String, dynamic>),
      modelUsed: json['modelUsed'] as String,
      confidenceScore: (json['confidenceScore'] as num).toDouble(),
      processingTimeMs: (json['processingTimeMs'] as num).toInt(),
      extractedBy: json['extractedBy'] as String,
      notes: json['notes'] as String?,
      createdAt: DateTime.parse(json['createdAt'] as String),
      tokenUsage:
          TokenUsage.fromJson(json['tokenUsage'] as Map<String, dynamic>),
      extractedData: json['extractedData'] as Map<String, dynamic>,
    );

Map<String, dynamic> _$OcrExtractionResponseToJson(
        OcrExtractionResponse instance) =>
    <String, dynamic>{
      'id': instance.id,
      'region': instance.region,
      'modelUsed': instance.modelUsed,
      'confidenceScore': instance.confidenceScore,
      'processingTimeMs': instance.processingTimeMs,
      'extractedBy': instance.extractedBy,
      'notes': instance.notes,
      'createdAt': instance.createdAt.toIso8601String(),
      'tokenUsage': instance.tokenUsage,
      'extractedData': instance.extractedData,
    };

ExtractionRegion _$ExtractionRegionFromJson(Map<String, dynamic> json) =>
    ExtractionRegion(
      x: (json['x'] as num).toInt(),
      y: (json['y'] as num).toInt(),
      width: (json['width'] as num).toInt(),
      height: (json['height'] as num).toInt(),
    );

Map<String, dynamic> _$ExtractionRegionToJson(ExtractionRegion instance) =>
    <String, dynamic>{
      'x': instance.x,
      'y': instance.y,
      'width': instance.width,
      'height': instance.height,
    };

TokenUsage _$TokenUsageFromJson(Map<String, dynamic> json) => TokenUsage(
      inputTokens: (json['inputTokens'] as num).toInt(),
      outputTokens: (json['outputTokens'] as num).toInt(),
      totalTokens: (json['totalTokens'] as num).toInt(),
      estimatedCostUSD: (json['estimatedCostUSD'] as num).toDouble(),
    );

Map<String, dynamic> _$TokenUsageToJson(TokenUsage instance) =>
    <String, dynamic>{
      'inputTokens': instance.inputTokens,
      'outputTokens': instance.outputTokens,
      'totalTokens': instance.totalTokens,
      'estimatedCostUSD': instance.estimatedCostUSD,
    };

ConsultationExtractedData _$ConsultationExtractedDataFromJson(
        Map<String, dynamic> json) =>
    ConsultationExtractedData(
      documentType: json['document_type'] as String,
      ocrConfidence: (json['ocr_confidence'] as num?)?.toDouble(),
      patientInfo: json['patient_info'] == null
          ? null
          : PatientInfo.fromJson(json['patient_info'] as Map<String, dynamic>),
      vitals: json['vitals'] == null
          ? null
          : VitalsInfo.fromJson(json['vitals'] as Map<String, dynamic>),
      chiefComplaint: json['chief_complaint'] as String?,
      symptoms: (json['symptoms'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      diagnosis: (json['diagnosis'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      clinicalNotes: json['clinical_notes'] as String?,
    );

Map<String, dynamic> _$ConsultationExtractedDataToJson(
        ConsultationExtractedData instance) =>
    <String, dynamic>{
      'document_type': instance.documentType,
      'ocr_confidence': instance.ocrConfidence,
      'patient_info': instance.patientInfo,
      'vitals': instance.vitals,
      'chief_complaint': instance.chiefComplaint,
      'symptoms': instance.symptoms,
      'diagnosis': instance.diagnosis,
      'clinical_notes': instance.clinicalNotes,
    };

PatientInfo _$PatientInfoFromJson(Map<String, dynamic> json) => PatientInfo(
      name: json['name'] as String?,
      age: json['age'],
      gender: json['gender'] as String?,
      dateOfVisit: json['date_of_visit'] as String?,
    );

Map<String, dynamic> _$PatientInfoToJson(PatientInfo instance) =>
    <String, dynamic>{
      'name': instance.name,
      'age': instance.age,
      'gender': instance.gender,
      'date_of_visit': instance.dateOfVisit,
    };

VitalsInfo _$VitalsInfoFromJson(Map<String, dynamic> json) => VitalsInfo(
      bloodPressure: json['blood_pressure'] as String?,
      temperature: json['temperature'] as String?,
      pulse: json['pulse'] as String?,
      weight: json['weight'] as String?,
      spo2: json['spo2'] as String?,
    );

Map<String, dynamic> _$VitalsInfoToJson(VitalsInfo instance) =>
    <String, dynamic>{
      'blood_pressure': instance.bloodPressure,
      'temperature': instance.temperature,
      'pulse': instance.pulse,
      'weight': instance.weight,
      'spo2': instance.spo2,
    };
