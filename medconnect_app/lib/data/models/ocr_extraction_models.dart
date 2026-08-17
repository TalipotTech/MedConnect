import 'package:json_annotation/json_annotation.dart';

part 'ocr_extraction_models.g.dart';

/// Models for OCR extraction responses from MongoDB
/// These represent the raw OCR extraction data before it's mapped to domain models

@JsonSerializable()
class OcrExtractionResponse {
  @JsonKey(name: 'id')
  final String id;
  
  @JsonKey(name: 'region')
  final ExtractionRegion region;
  
  @JsonKey(name: 'modelUsed')
  final String modelUsed;
  
  @JsonKey(name: 'confidenceScore')
  final double confidenceScore;
  
  @JsonKey(name: 'processingTimeMs')
  final int processingTimeMs;
  
  @JsonKey(name: 'extractedBy')
  final String extractedBy;
  
  @JsonKey(name: 'notes')
  final String? notes;
  
  @JsonKey(name: 'createdAt')
  final DateTime createdAt;
  
  @JsonKey(name: 'tokenUsage')
  final TokenUsage tokenUsage;
  
  @JsonKey(name: 'extractedData')
  final Map<String, dynamic> extractedData;

  OcrExtractionResponse({
    required this.id,
    required this.region,
    required this.modelUsed,
    required this.confidenceScore,
    required this.processingTimeMs,
    required this.extractedBy,
    this.notes,
    required this.createdAt,
    required this.tokenUsage,
    required this.extractedData,
  });

  factory OcrExtractionResponse.fromJson(Map<String, dynamic> json) =>
      _$OcrExtractionResponseFromJson(json);
  
  Map<String, dynamic> toJson() => _$OcrExtractionResponseToJson(this);
}

@JsonSerializable()
class ExtractionRegion {
  @JsonKey(name: 'x')
  final int x;
  
  @JsonKey(name: 'y')
  final int y;
  
  @JsonKey(name: 'width')
  final int width;
  
  @JsonKey(name: 'height')
  final int height;

  ExtractionRegion({
    required this.x,
    required this.y,
    required this.width,
    required this.height,
  });

  factory ExtractionRegion.fromJson(Map<String, dynamic> json) =>
      _$ExtractionRegionFromJson(json);
  
  Map<String, dynamic> toJson() => _$ExtractionRegionToJson(this);
}

@JsonSerializable()
class TokenUsage {
  @JsonKey(name: 'inputTokens')
  final int inputTokens;
  
  @JsonKey(name: 'outputTokens')
  final int outputTokens;
  
  @JsonKey(name: 'totalTokens')
  final int totalTokens;
  
  @JsonKey(name: 'estimatedCostUSD')
  final double estimatedCostUSD;

  TokenUsage({
    required this.inputTokens,
    required this.outputTokens,
    required this.totalTokens,
    required this.estimatedCostUSD,
  });

  factory TokenUsage.fromJson(Map<String, dynamic> json) =>
      _$TokenUsageFromJson(json);
  
  Map<String, dynamic> toJson() => _$TokenUsageToJson(this);
}

/// Consultation-specific extracted data
@JsonSerializable()
class ConsultationExtractedData {
  @JsonKey(name: 'document_type')
  final String documentType;
  
  @JsonKey(name: 'ocr_confidence')
  final double? ocrConfidence;
  
  @JsonKey(name: 'patient_info')
  final PatientInfo? patientInfo;
  
  @JsonKey(name: 'vitals')
  final VitalsInfo? vitals;
  
  @JsonKey(name: 'chief_complaint')
  final String? chiefComplaint;
  
  @JsonKey(name: 'symptoms')
  final List<String>? symptoms;
  
  @JsonKey(name: 'diagnosis')
  final List<String>? diagnosis;
  
  @JsonKey(name: 'clinical_notes')
  final String? clinicalNotes;

  ConsultationExtractedData({
    required this.documentType,
    this.ocrConfidence,
    this.patientInfo,
    this.vitals,
    this.chiefComplaint,
    this.symptoms,
    this.diagnosis,
    this.clinicalNotes,
  });

  factory ConsultationExtractedData.fromJson(Map<String, dynamic> json) =>
      _$ConsultationExtractedDataFromJson(json);
  
  Map<String, dynamic> toJson() => _$ConsultationExtractedDataToJson(this);
}

@JsonSerializable()
class PatientInfo {
  @JsonKey(name: 'name')
  final String? name;
  
  @JsonKey(name: 'age')
  final dynamic age; // Can be int or String
  
  @JsonKey(name: 'gender')
  final String? gender;
  
  @JsonKey(name: 'date_of_visit')
  final String? dateOfVisit;

  PatientInfo({
    this.name,
    this.age,
    this.gender,
    this.dateOfVisit,
  });

  factory PatientInfo.fromJson(Map<String, dynamic> json) =>
      _$PatientInfoFromJson(json);
  
  Map<String, dynamic> toJson() => _$PatientInfoToJson(this);
}

@JsonSerializable()
class VitalsInfo {
  @JsonKey(name: 'blood_pressure')
  final String? bloodPressure;
  
  @JsonKey(name: 'temperature')
  final String? temperature;
  
  @JsonKey(name: 'pulse')
  final String? pulse;
  
  @JsonKey(name: 'weight')
  final String? weight;
  
  @JsonKey(name: 'spo2')
  final String? spo2;

  VitalsInfo({
    this.bloodPressure,
    this.temperature,
    this.pulse,
    this.weight,
    this.spo2,
  });

  factory VitalsInfo.fromJson(Map<String, dynamic> json) =>
      _$VitalsInfoFromJson(json);
  
  Map<String, dynamic> toJson() => _$VitalsInfoToJson(this);
}
