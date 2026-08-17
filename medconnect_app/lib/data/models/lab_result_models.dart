import 'package:json_annotation/json_annotation.dart';

part 'lab_result_models.g.dart';

// ============================================================================
// REQUEST/RESPONSE MODELS
// ============================================================================

@JsonSerializable()
class ScanLabResultResponse {
  final int labResultId;
  final String mongoDocumentId;
  final String imageUrl;
  final int testCount;
  final double ocrConfidence;

  ScanLabResultResponse({
    required this.labResultId,
    required this.mongoDocumentId,
    required this.imageUrl,
    required this.testCount,
    required this.ocrConfidence,
  });

  factory ScanLabResultResponse.fromJson(Map<String, dynamic> json) =>
      _$ScanLabResultResponseFromJson(json);
  Map<String, dynamic> toJson() => _$ScanLabResultResponseToJson(this);
}

@JsonSerializable()
class LabResultDetailResponse {
  final int id;
  final String? patientName;
  final String? labName;
  final String? resultType;
  final String? testDate;
  final String? uploadedAt;
  final String? imageUrl;
  final LabResultExtractedData? extractedData;

  LabResultDetailResponse({
    required this.id,
    this.patientName,
    this.labName,
    this.resultType,
    this.testDate,
    this.uploadedAt,
    this.imageUrl,
    this.extractedData,
  });

  factory LabResultDetailResponse.fromJson(Map<String, dynamic> json) =>
      _$LabResultDetailResponseFromJson(json);
  Map<String, dynamic> toJson() => _$LabResultDetailResponseToJson(this);
}

@JsonSerializable()
class LabResultSummary {
  final int id;
  final String? labName;
  final String resultType;
  final String? testDate;
  @JsonKey(name: 'parameterCount')
  final int? testCount;
  final int? abnormalCount;

  LabResultSummary({
    required this.id,
    this.labName,
    required this.resultType,
    this.testDate,
    this.testCount,
    this.abnormalCount,
  });

  factory LabResultSummary.fromJson(Map<String, dynamic> json) =>
      _$LabResultSummaryFromJson(json);
  Map<String, dynamic> toJson() => _$LabResultSummaryToJson(this);
}

// ============================================================================
// EXTRACTED DATA MODELS
// ============================================================================

@JsonSerializable()
class LabResultExtractedData {
  final String? patientName;
  final String? testDate;
  final String? labName;
  final List<TestParameter> parameters;

  LabResultExtractedData({
    this.patientName,
    this.testDate,
    this.labName,
    required this.parameters,
  });

  factory LabResultExtractedData.fromJson(Map<String, dynamic> json) =>
      _$LabResultExtractedDataFromJson(json);
  Map<String, dynamic> toJson() => _$LabResultExtractedDataToJson(this);
}

@JsonSerializable()
class TestParameter {
  @JsonKey(name: 'test_name')
  final String? testName;
  final String? value;
  final String? unit;
  @JsonKey(name: 'reference_range')
  final String? referenceRange;
  final String? flag;

  TestParameter({
    this.testName,
    this.value,
    this.unit,
    this.referenceRange,
    this.flag,
  });

  factory TestParameter.fromJson(Map<String, dynamic> json) =>
      _$TestParameterFromJson(json);
  Map<String, dynamic> toJson() => _$TestParameterToJson(this);

  bool get isAbnormal =>
      flag != null &&
      flag!.toLowerCase() != 'normal' &&
      flag!.toLowerCase() != 'n';
}
