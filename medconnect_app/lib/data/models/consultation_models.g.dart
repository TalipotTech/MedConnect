// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'consultation_models.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ConsultationDetailResponse _$ConsultationDetailResponseFromJson(
        Map<String, dynamic> json) =>
    ConsultationDetailResponse(
      id: (json['id'] as num).toInt(),
      doctorId: (json['doctorId'] as num).toInt(),
      doctorName: json['doctorName'] as String?,
      patientId: (json['patientId'] as num).toInt(),
      patientName: json['patientName'] as String?,
      originalImageUrl: json['originalImageUrl'] as String,
      mongoDocumentId: json['mongoDocumentId'] as String,
      summaryTags: (json['summaryTags'] as List<dynamic>)
          .map((e) => e as String)
          .toList(),
      confidenceScore: (json['confidenceScore'] as num?)?.toDouble(),
      createdAt: DateTime.parse(json['createdAt'] as String),
      extractedData: json['extractedData'] == null
          ? null
          : ExtractedConsultationData.fromJson(
              json['extractedData'] as Map<String, dynamic>),
    );

Map<String, dynamic> _$ConsultationDetailResponseToJson(
        ConsultationDetailResponse instance) =>
    <String, dynamic>{
      'id': instance.id,
      'doctorId': instance.doctorId,
      'doctorName': instance.doctorName,
      'patientId': instance.patientId,
      'patientName': instance.patientName,
      'originalImageUrl': instance.originalImageUrl,
      'mongoDocumentId': instance.mongoDocumentId,
      'summaryTags': instance.summaryTags,
      'confidenceScore': instance.confidenceScore,
      'createdAt': instance.createdAt.toIso8601String(),
      'extractedData': instance.extractedData,
    };

ExtractedConsultationData _$ExtractedConsultationDataFromJson(
        Map<String, dynamic> json) =>
    ExtractedConsultationData(
      chiefComplaint: json['chiefComplaint'] as String?,
      historyOfPresentIllness: json['historyOfPresentIllness'] as String?,
      symptoms: (json['symptoms'] as List<dynamic>?)
              ?.map((e) => SymptomDetail.fromJson(e as Map<String, dynamic>))
              .toList() ??
          const [],
      vitalSigns: json['vitalSigns'] == null
          ? null
          : VitalSigns.fromJson(json['vitalSigns'] as Map<String, dynamic>),
      physicalExamination: json['physicalExamination'] as String?,
      diagnosis: json['diagnosis'] == null
          ? null
          : DiagnosisDetail.fromJson(json['diagnosis'] as Map<String, dynamic>),
      clinicalNotes: json['clinicalNotes'] as String?,
      followUp: json['followUp'] == null
          ? null
          : FollowUpDetail.fromJson(json['followUp'] as Map<String, dynamic>),
    );

Map<String, dynamic> _$ExtractedConsultationDataToJson(
        ExtractedConsultationData instance) =>
    <String, dynamic>{
      'chiefComplaint': instance.chiefComplaint,
      'historyOfPresentIllness': instance.historyOfPresentIllness,
      'symptoms': instance.symptoms,
      'vitalSigns': instance.vitalSigns,
      'physicalExamination': instance.physicalExamination,
      'diagnosis': instance.diagnosis,
      'clinicalNotes': instance.clinicalNotes,
      'followUp': instance.followUp,
    };

SymptomDetail _$SymptomDetailFromJson(Map<String, dynamic> json) =>
    SymptomDetail(
      name: json['name'] as String,
      duration: json['duration'] as String?,
      severity: json['severity'] as String?,
    );

Map<String, dynamic> _$SymptomDetailToJson(SymptomDetail instance) =>
    <String, dynamic>{
      'name': instance.name,
      'duration': instance.duration,
      'severity': instance.severity,
    };

VitalSigns _$VitalSignsFromJson(Map<String, dynamic> json) => VitalSigns(
      temperature: json['temperature'] == null
          ? null
          : MeasurementValue.fromJson(
              json['temperature'] as Map<String, dynamic>),
      bloodPressure: json['bloodPressure'] == null
          ? null
          : BloodPressureValue.fromJson(
              json['bloodPressure'] as Map<String, dynamic>),
      pulse: json['pulse'] == null
          ? null
          : MeasurementValue.fromJson(json['pulse'] as Map<String, dynamic>),
      spo2: json['spo2'] == null
          ? null
          : MeasurementValue.fromJson(json['spo2'] as Map<String, dynamic>),
      weight: json['weight'] == null
          ? null
          : MeasurementValue.fromJson(json['weight'] as Map<String, dynamic>),
      height: json['height'] == null
          ? null
          : MeasurementValue.fromJson(json['height'] as Map<String, dynamic>),
    );

Map<String, dynamic> _$VitalSignsToJson(VitalSigns instance) =>
    <String, dynamic>{
      'temperature': instance.temperature,
      'bloodPressure': instance.bloodPressure,
      'pulse': instance.pulse,
      'spo2': instance.spo2,
      'weight': instance.weight,
      'height': instance.height,
    };

MeasurementValue _$MeasurementValueFromJson(Map<String, dynamic> json) =>
    MeasurementValue(
      value: (json['value'] as num?)?.toDouble(),
      unit: json['unit'] as String?,
    );

Map<String, dynamic> _$MeasurementValueToJson(MeasurementValue instance) =>
    <String, dynamic>{
      'value': instance.value,
      'unit': instance.unit,
    };

BloodPressureValue _$BloodPressureValueFromJson(Map<String, dynamic> json) =>
    BloodPressureValue(
      systolic: (json['systolic'] as num?)?.toInt(),
      diastolic: (json['diastolic'] as num?)?.toInt(),
      unit: json['unit'] as String? ?? 'mmHg',
    );

Map<String, dynamic> _$BloodPressureValueToJson(BloodPressureValue instance) =>
    <String, dynamic>{
      'systolic': instance.systolic,
      'diastolic': instance.diastolic,
      'unit': instance.unit,
    };

DiagnosisDetail _$DiagnosisDetailFromJson(Map<String, dynamic> json) =>
    DiagnosisDetail(
      primary: json['primary'] as String?,
      secondary: (json['secondary'] as List<dynamic>?)
              ?.map((e) => e as String)
              .toList() ??
          const [],
      icdCodes: (json['icdCodes'] as List<dynamic>?)
              ?.map((e) => e as String)
              .toList() ??
          const [],
      differential: (json['differential'] as List<dynamic>?)
              ?.map((e) => e as String)
              .toList() ??
          const [],
    );

Map<String, dynamic> _$DiagnosisDetailToJson(DiagnosisDetail instance) =>
    <String, dynamic>{
      'primary': instance.primary,
      'secondary': instance.secondary,
      'icdCodes': instance.icdCodes,
      'differential': instance.differential,
    };

FollowUpDetail _$FollowUpDetailFromJson(Map<String, dynamic> json) =>
    FollowUpDetail(
      required: json['required'] as bool,
      days: (json['days'] as num?)?.toInt(),
      notes: json['notes'] as String?,
    );

Map<String, dynamic> _$FollowUpDetailToJson(FollowUpDetail instance) =>
    <String, dynamic>{
      'required': instance.required,
      'days': instance.days,
      'notes': instance.notes,
    };

ConsultationListResponse _$ConsultationListResponseFromJson(
        Map<String, dynamic> json) =>
    ConsultationListResponse(
      totalCount: (json['totalCount'] as num).toInt(),
      pageSize: (json['pageSize'] as num).toInt(),
      currentPage: (json['currentPage'] as num).toInt(),
      consultations: (json['consultations'] as List<dynamic>)
          .map((e) => ConsultationSummary.fromJson(e as Map<String, dynamic>))
          .toList(),
    );

Map<String, dynamic> _$ConsultationListResponseToJson(
        ConsultationListResponse instance) =>
    <String, dynamic>{
      'totalCount': instance.totalCount,
      'pageSize': instance.pageSize,
      'currentPage': instance.currentPage,
      'consultations': instance.consultations,
    };

ConsultationSummary _$ConsultationSummaryFromJson(Map<String, dynamic> json) =>
    ConsultationSummary(
      id: (json['id'] as num).toInt(),
      doctorId: (json['doctorId'] as num).toInt(),
      doctorName: json['doctorName'] as String?,
      patientId: (json['patientId'] as num).toInt(),
      patientName: json['patientName'] as String?,
      originalImageUrl: json['originalImageUrl'] as String,
      mongoDocumentId: json['mongoDocumentId'] as String,
      summaryTags: (json['summaryTags'] as List<dynamic>)
          .map((e) => e as String)
          .toList(),
      confidenceScore: (json['confidenceScore'] as num?)?.toDouble(),
      createdAt: DateTime.parse(json['createdAt'] as String),
    );

Map<String, dynamic> _$ConsultationSummaryToJson(
        ConsultationSummary instance) =>
    <String, dynamic>{
      'id': instance.id,
      'doctorId': instance.doctorId,
      'doctorName': instance.doctorName,
      'patientId': instance.patientId,
      'patientName': instance.patientName,
      'originalImageUrl': instance.originalImageUrl,
      'mongoDocumentId': instance.mongoDocumentId,
      'summaryTags': instance.summaryTags,
      'confidenceScore': instance.confidenceScore,
      'createdAt': instance.createdAt.toIso8601String(),
    };
