// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'patient_model.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

PatientModel _$PatientModelFromJson(Map<String, dynamic> json) => PatientModel(
      id: (json['id'] as num).toInt(),
      patientCode: json['patientCode'] as String?,
      userId: (json['userId'] as num?)?.toInt(),
      phone: json['phone'] as String,
      fullName: json['fullName'] as String?,
      dateOfBirth: json['dateOfBirth'] as String?,
      age: (json['age'] as num?)?.toInt(),
      gender: json['gender'] as String?,
      bloodGroup: json['bloodGroup'] as String?,
      emergencyContact: json['emergencyContact'] as String?,
      createdAt: DateTime.parse(json['createdAt'] as String),
    );

Map<String, dynamic> _$PatientModelToJson(PatientModel instance) =>
    <String, dynamic>{
      'id': instance.id,
      'patientCode': instance.patientCode,
      'userId': instance.userId,
      'phone': instance.phone,
      'fullName': instance.fullName,
      'dateOfBirth': instance.dateOfBirth,
      'age': instance.age,
      'gender': instance.gender,
      'bloodGroup': instance.bloodGroup,
      'emergencyContact': instance.emergencyContact,
      'createdAt': instance.createdAt.toIso8601String(),
    };

PatientCreateRequest _$PatientCreateRequestFromJson(
        Map<String, dynamic> json) =>
    PatientCreateRequest(
      phone: json['phone'] as String,
      fullName: json['fullName'] as String?,
      dateOfBirth: json['dateOfBirth'] as String?,
      gender: json['gender'] as String?,
      bloodGroup: json['bloodGroup'] as String?,
      emergencyContact: json['emergencyContact'] as String?,
    );

Map<String, dynamic> _$PatientCreateRequestToJson(
        PatientCreateRequest instance) =>
    <String, dynamic>{
      'phone': instance.phone,
      'fullName': instance.fullName,
      'dateOfBirth': instance.dateOfBirth,
      'gender': instance.gender,
      'bloodGroup': instance.bloodGroup,
      'emergencyContact': instance.emergencyContact,
    };
