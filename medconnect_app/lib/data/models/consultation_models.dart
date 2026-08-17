import 'package:json_annotation/json_annotation.dart';

part 'consultation_models.g.dart';

@JsonSerializable()
class ConsultationDetailResponse {
  final int id;
  final int doctorId;
  final String? doctorName;
  final int patientId;
  final String? patientName;
  final String originalImageUrl;
  final String mongoDocumentId;
  final List<String> summaryTags;
  final double? confidenceScore;
  final DateTime createdAt;
  final ExtractedConsultationData? extractedData;

  ConsultationDetailResponse({
    required this.id,
    required this.doctorId,
    this.doctorName,
    required this.patientId,
    this.patientName,
    required this.originalImageUrl,
    required this.mongoDocumentId,
    required this.summaryTags,
    this.confidenceScore,
    required this.createdAt,
    this.extractedData,
  });

  factory ConsultationDetailResponse.fromJson(Map<String, dynamic> json) =>
      _$ConsultationDetailResponseFromJson(json);
  Map<String, dynamic> toJson() => _$ConsultationDetailResponseToJson(this);
}

@JsonSerializable()
class ExtractedConsultationData {
  final String? chiefComplaint;
  final String? historyOfPresentIllness;
  final List<SymptomDetail> symptoms;
  final VitalSigns? vitalSigns;
  final String? physicalExamination;
  final DiagnosisDetail? diagnosis;
  final String? clinicalNotes;
  final FollowUpDetail? followUp;

  ExtractedConsultationData({
    this.chiefComplaint,
    this.historyOfPresentIllness,
    this.symptoms = const [],
    this.vitalSigns,
    this.physicalExamination,
    this.diagnosis,
    this.clinicalNotes,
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

  SymptomDetail({
    required this.name,
    this.duration,
    this.severity,
  });

  factory SymptomDetail.fromJson(Map<String, dynamic> json) =>
      _$SymptomDetailFromJson(json);
  Map<String, dynamic> toJson() => _$SymptomDetailToJson(this);
}

@JsonSerializable()
class VitalSigns {
  final MeasurementValue? temperature;
  final BloodPressureValue? bloodPressure;
  final MeasurementValue? pulse;
  final MeasurementValue? spo2;
  final MeasurementValue? weight;
  final MeasurementValue? height;

  VitalSigns({
    this.temperature,
    this.bloodPressure,
    this.pulse,
    this.spo2,
    this.weight,
    this.height,
  });

  factory VitalSigns.fromJson(Map<String, dynamic> json) =>
      _$VitalSignsFromJson(json);
  Map<String, dynamic> toJson() => _$VitalSignsToJson(this);
}

@JsonSerializable()
class MeasurementValue {
  final double? value;
  final String? unit;

  MeasurementValue({
    this.value,
    this.unit,
  });

  factory MeasurementValue.fromJson(Map<String, dynamic> json) =>
      _$MeasurementValueFromJson(json);
  Map<String, dynamic> toJson() => _$MeasurementValueToJson(this);
}

@JsonSerializable()
class BloodPressureValue {
  final int? systolic;
  final int? diastolic;
  final String unit;

  BloodPressureValue({
    this.systolic,
    this.diastolic,
    this.unit = 'mmHg',
  });

  factory BloodPressureValue.fromJson(Map<String, dynamic> json) =>
      _$BloodPressureValueFromJson(json);
  Map<String, dynamic> toJson() => _$BloodPressureValueToJson(this);
}

@JsonSerializable()
class DiagnosisDetail {
  final String? primary;
  final List<String> secondary;
  final List<String> icdCodes;
  final List<String> differential;

  DiagnosisDetail({
    this.primary,
    this.secondary = const [],
    this.icdCodes = const [],
    this.differential = const [],
  });

  factory DiagnosisDetail.fromJson(Map<String, dynamic> json) =>
      _$DiagnosisDetailFromJson(json);
  Map<String, dynamic> toJson() => _$DiagnosisDetailToJson(this);
}

@JsonSerializable()
class FollowUpDetail {
  final bool required;
  final int? days;
  final String? notes;

  FollowUpDetail({
    required this.required,
    this.days,
    this.notes,
  });

  factory FollowUpDetail.fromJson(Map<String, dynamic> json) =>
      _$FollowUpDetailFromJson(json);
  Map<String, dynamic> toJson() => _$FollowUpDetailToJson(this);
}

@JsonSerializable()
class ConsultationListResponse {
  final int totalCount;
  final int pageSize;
  final int currentPage;
  final List<ConsultationSummary> consultations;

  ConsultationListResponse({
    required this.totalCount,
    required this.pageSize,
    required this.currentPage,
    required this.consultations,
  });

  factory ConsultationListResponse.fromJson(Map<String, dynamic> json) =>
      _$ConsultationListResponseFromJson(json);
  Map<String, dynamic> toJson() => _$ConsultationListResponseToJson(this);
}

@JsonSerializable()
class ConsultationSummary {
  final int id;
  final int doctorId;
  final String? doctorName;
  final int patientId;
  final String? patientName;
  final String originalImageUrl;
  final String mongoDocumentId;
  final List<String> summaryTags;
  final double? confidenceScore;
  final DateTime createdAt;

  ConsultationSummary({
    required this.id,
    required this.doctorId,
    this.doctorName,
    required this.patientId,
    this.patientName,
    required this.originalImageUrl,
    required this.mongoDocumentId,
    required this.summaryTags,
    this.confidenceScore,
    required this.createdAt,
  });

  factory ConsultationSummary.fromJson(Map<String, dynamic> json) =>
      _$ConsultationSummaryFromJson(json);
  Map<String, dynamic> toJson() => _$ConsultationSummaryToJson(this);
}
