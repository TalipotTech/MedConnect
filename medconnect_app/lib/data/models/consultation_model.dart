import 'package:json_annotation/json_annotation.dart';

part 'consultation_model.g.dart';

@JsonSerializable()
class ConsultationModel {
  final int id;
  @JsonKey(name: 'patient_id')
  final int patientId;
  @JsonKey(name: 'doctor_id')
  final int doctorId;
  @JsonKey(name: 'consultation_date')
  final DateTime consultationDate;
  @JsonKey(name: 'original_image_url')
  final String? originalImageUrl;
  @JsonKey(name: 'mongo_document_id')
  final String? mongoDocumentId;
  @JsonKey(name: 'is_shared')
  final bool isShared;
  @JsonKey(name: 'created_at')
  final DateTime createdAt;
  @JsonKey(name: 'extracted_data')
  final ExtractedConsultationData? extractedData;

  ConsultationModel({
    required this.id,
    required this.patientId,
    required this.doctorId,
    required this.consultationDate,
    this.originalImageUrl,
    this.mongoDocumentId,
    required this.isShared,
    required this.createdAt,
    this.extractedData,
  });

  factory ConsultationModel.fromJson(Map<String, dynamic> json) =>
      _$ConsultationModelFromJson(json);

  Map<String, dynamic> toJson() => _$ConsultationModelToJson(this);
}

@JsonSerializable()
class ExtractedConsultationData {
  @JsonKey(name: 'chief_complaint')
  final String? chiefComplaint;
  final List<SymptomDetail>? symptoms;
  @JsonKey(name: 'vital_signs')
  final VitalSigns? vitalSigns;
  final DiagnosisDetail? diagnosis;
  final String? advice;
  @JsonKey(name: 'follow_up')
  final Map<String, dynamic>? followUp;

  ExtractedConsultationData({
    this.chiefComplaint,
    this.symptoms,
    this.vitalSigns,
    this.diagnosis,
    this.advice,
    this.followUp,
  });

  factory ExtractedConsultationData.fromJson(Map<String, dynamic> json) =>
      _$ExtractedConsultationDataFromJson(json);

  Map<String, dynamic> toJson() => _$ExtractedConsultationDataToJson(this);
}

@JsonSerializable()
class SymptomDetail {
  final String name;
  final String? duration;
  final String? severity;

  SymptomDetail({required this.name, this.duration, this.severity});

  factory SymptomDetail.fromJson(Map<String, dynamic> json) =>
      _$SymptomDetailFromJson(json);

  Map<String, dynamic> toJson() => _$SymptomDetailToJson(this);
}

@JsonSerializable()
class VitalSigns {
  final Map<String, dynamic>? temperature;
  @JsonKey(name: 'blood_pressure')
  final Map<String, dynamic>? bloodPressure;
  final Map<String, dynamic>? pulse;
  final Map<String, dynamic>? weight;

  VitalSigns({
    this.temperature,
    this.bloodPressure,
    this.pulse,
    this.weight,
  });

  factory VitalSigns.fromJson(Map<String, dynamic> json) =>
      _$VitalSignsFromJson(json);

  Map<String, dynamic> toJson() => _$VitalSignsToJson(this);
}

@JsonSerializable()
class DiagnosisDetail {
  final String? primary;
  final List<String>? secondary;
  @JsonKey(name: 'icd_codes')
  final List<String>? icdCodes;

  DiagnosisDetail({this.primary, this.secondary, this.icdCodes});

  factory DiagnosisDetail.fromJson(Map<String, dynamic> json) =>
      _$DiagnosisDetailFromJson(json);

  Map<String, dynamic> toJson() => _$DiagnosisDetailToJson(this);
}
