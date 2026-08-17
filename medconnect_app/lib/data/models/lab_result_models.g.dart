// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'lab_result_models.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ScanLabResultResponse _$ScanLabResultResponseFromJson(
        Map<String, dynamic> json) =>
    ScanLabResultResponse(
      labResultId: (json['labResultId'] as num).toInt(),
      mongoDocumentId: json['mongoDocumentId'] as String,
      imageUrl: json['imageUrl'] as String,
      testCount: (json['testCount'] as num).toInt(),
      ocrConfidence: (json['ocrConfidence'] as num).toDouble(),
    );

Map<String, dynamic> _$ScanLabResultResponseToJson(
        ScanLabResultResponse instance) =>
    <String, dynamic>{
      'labResultId': instance.labResultId,
      'mongoDocumentId': instance.mongoDocumentId,
      'imageUrl': instance.imageUrl,
      'testCount': instance.testCount,
      'ocrConfidence': instance.ocrConfidence,
    };

LabResultDetailResponse _$LabResultDetailResponseFromJson(
        Map<String, dynamic> json) =>
    LabResultDetailResponse(
      id: (json['id'] as num).toInt(),
      patientName: json['patientName'] as String?,
      labName: json['labName'] as String?,
      resultType: json['resultType'] as String?,
      testDate: json['testDate'] as String?,
      uploadedAt: json['uploadedAt'] as String?,
      imageUrl: json['imageUrl'] as String?,
      extractedData: json['extractedData'] == null
          ? null
          : LabResultExtractedData.fromJson(
              json['extractedData'] as Map<String, dynamic>),
    );

Map<String, dynamic> _$LabResultDetailResponseToJson(
        LabResultDetailResponse instance) =>
    <String, dynamic>{
      'id': instance.id,
      'patientName': instance.patientName,
      'labName': instance.labName,
      'resultType': instance.resultType,
      'testDate': instance.testDate,
      'uploadedAt': instance.uploadedAt,
      'imageUrl': instance.imageUrl,
      'extractedData': instance.extractedData,
    };

LabResultSummary _$LabResultSummaryFromJson(Map<String, dynamic> json) =>
    LabResultSummary(
      id: (json['id'] as num).toInt(),
      labName: json['labName'] as String?,
      resultType: json['resultType'] as String,
      testDate: json['testDate'] as String?,
      testCount: (json['parameterCount'] as num?)?.toInt(),
      abnormalCount: (json['abnormalCount'] as num?)?.toInt(),
    );

Map<String, dynamic> _$LabResultSummaryToJson(LabResultSummary instance) =>
    <String, dynamic>{
      'id': instance.id,
      'labName': instance.labName,
      'resultType': instance.resultType,
      'testDate': instance.testDate,
      'parameterCount': instance.testCount,
      'abnormalCount': instance.abnormalCount,
    };

LabResultExtractedData _$LabResultExtractedDataFromJson(
        Map<String, dynamic> json) =>
    LabResultExtractedData(
      patientName: json['patientName'] as String?,
      testDate: json['testDate'] as String?,
      labName: json['labName'] as String?,
      parameters: (json['parameters'] as List<dynamic>)
          .map((e) => TestParameter.fromJson(e as Map<String, dynamic>))
          .toList(),
    );

Map<String, dynamic> _$LabResultExtractedDataToJson(
        LabResultExtractedData instance) =>
    <String, dynamic>{
      'patientName': instance.patientName,
      'testDate': instance.testDate,
      'labName': instance.labName,
      'parameters': instance.parameters,
    };

TestParameter _$TestParameterFromJson(Map<String, dynamic> json) =>
    TestParameter(
      testName: json['test_name'] as String?,
      value: json['value'] as String?,
      unit: json['unit'] as String?,
      referenceRange: json['reference_range'] as String?,
      flag: json['flag'] as String?,
    );

Map<String, dynamic> _$TestParameterToJson(TestParameter instance) =>
    <String, dynamic>{
      'test_name': instance.testName,
      'value': instance.value,
      'unit': instance.unit,
      'reference_range': instance.referenceRange,
      'flag': instance.flag,
    };
