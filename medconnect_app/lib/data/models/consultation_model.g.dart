// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'consultation_model.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ConsultationModel _$ConsultationModelFromJson(Map<String, dynamic> json) =>
    ConsultationModel(
      id: (json['id'] as num).toInt(),
      patientId: (json['patient_id'] as num).toInt(),
      doctorId: (json['doctor_id'] as num).toInt(),
      consultationDate: DateTime.parse(json['consultation_date'] as String),
      originalImageUrl: json['original_image_url'] as String?,
      mongoDocumentId: json['mongo_document_id'] as String?,
      isShared: json['is_shared'] as bool,
      createdAt: DateTime.parse(json['created_at'] as String),
      extractedData: json['extracted_data'] == null
          ? null
          : ExtractedConsultationData.fromJson(
              json['extracted_data'] as Map<String, dynamic>),
    );

Map<String, dynamic> _$ConsultationModelToJson(ConsultationModel instance) =>
    <String, dynamic>{
      'id': instance.id,
      'patient_id': instance.patientId,
      'doctor_id': instance.doctorId,
      'consultation_date': instance.consultationDate.toIso8601String(),
      'original_image_url': instance.originalImageUrl,
      'mongo_document_id': instance.mongoDocumentId,
      'is_shared': instance.isShared,
      'created_at': instance.createdAt.toIso8601String(),
      'extracted_data': instance.extractedData,
    };

ExtractedConsultationData _$ExtractedConsultationDataFromJson(
        Map<String, dynamic> json) =>
    ExtractedConsultationData(
      chiefComplaint: json['chief_complaint'] as String?,
      symptoms: (json['symptoms'] as List<dynamic>?)
          ?.map((e) => SymptomDetail.fromJson(e as Map<String, dynamic>))
          .toList(),
      vitalSigns: json['vital_signs'] == null
          ? null
          : VitalSigns.fromJson(json['vital_signs'] as Map<String, dynamic>),
      diagnosis: json['diagnosis'] == null
          ? null
          : DiagnosisDetail.fromJson(json['diagnosis'] as Map<String, dynamic>),
      advice: json['advice'] as String?,
      followUp: json['follow_up'] as Map<String, dynamic>?,
    );

Map<String, dynamic> _$ExtractedConsultationDataToJson(
        ExtractedConsultationData instance) =>
    <String, dynamic>{
      'chief_complaint': instance.chiefComplaint,
      'symptoms': instance.symptoms,
      'vital_signs': instance.vitalSigns,
      'diagnosis': instance.diagnosis,
      'advice': instance.advice,
      'follow_up': instance.followUp,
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
      temperature: json['temperature'] as Map<String, dynamic>?,
      bloodPressure: json['blood_pressure'] as Map<String, dynamic>?,
      pulse: json['pulse'] as Map<String, dynamic>?,
      weight: json['weight'] as Map<String, dynamic>?,
    );

Map<String, dynamic> _$VitalSignsToJson(VitalSigns instance) =>
    <String, dynamic>{
      'temperature': instance.temperature,
      'blood_pressure': instance.bloodPressure,
      'pulse': instance.pulse,
      'weight': instance.weight,
    };

DiagnosisDetail _$DiagnosisDetailFromJson(Map<String, dynamic> json) =>
    DiagnosisDetail(
      primary: json['primary'] as String?,
      secondary: (json['secondary'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      icdCodes: (json['icd_codes'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
    );

Map<String, dynamic> _$DiagnosisDetailToJson(DiagnosisDetail instance) =>
    <String, dynamic>{
      'primary': instance.primary,
      'secondary': instance.secondary,
      'icd_codes': instance.icdCodes,
    };
