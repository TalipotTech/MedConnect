// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'patient_models.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

CreatePatientRequest _$CreatePatientRequestFromJson(
        Map<String, dynamic> json) =>
    CreatePatientRequest(
      phone: json['phone'] as String,
      fullName: json['fullName'] as String?,
      dateOfBirth: json['dateOfBirth'] as String?,
      gender: json['gender'] as String?,
      bloodGroup: json['bloodGroup'] as String?,
      emergencyContact: json['emergencyContact'] as String?,
      latitude: (json['latitude'] as num?)?.toDouble(),
      longitude: (json['longitude'] as num?)?.toDouble(),
    );

Map<String, dynamic> _$CreatePatientRequestToJson(
        CreatePatientRequest instance) =>
    <String, dynamic>{
      'phone': instance.phone,
      'fullName': instance.fullName,
      'dateOfBirth': instance.dateOfBirth,
      'gender': instance.gender,
      'bloodGroup': instance.bloodGroup,
      'emergencyContact': instance.emergencyContact,
      'latitude': instance.latitude,
      'longitude': instance.longitude,
    };

PatientResponse _$PatientResponseFromJson(Map<String, dynamic> json) =>
    PatientResponse(
      id: (json['id'] as num).toInt(),
      userId: (json['userId'] as num?)?.toInt(),
      phone: json['phone'] as String,
      fullName: json['fullName'] as String?,
      dateOfBirth: json['dateOfBirth'] as String?,
      age: (json['age'] as num?)?.toInt(),
      gender: json['gender'] as String?,
      bloodGroup: json['bloodGroup'] as String?,
      emergencyContact: json['emergencyContact'] as String?,
      location: json['location'] == null
          ? null
          : LocationDto.fromJson(json['location'] as Map<String, dynamic>),
      createdAt: DateTime.parse(json['createdAt'] as String),
    );

Map<String, dynamic> _$PatientResponseToJson(PatientResponse instance) =>
    <String, dynamic>{
      'id': instance.id,
      'userId': instance.userId,
      'phone': instance.phone,
      'fullName': instance.fullName,
      'dateOfBirth': instance.dateOfBirth,
      'age': instance.age,
      'gender': instance.gender,
      'bloodGroup': instance.bloodGroup,
      'emergencyContact': instance.emergencyContact,
      'location': instance.location,
      'createdAt': instance.createdAt.toIso8601String(),
    };

LocationDto _$LocationDtoFromJson(Map<String, dynamic> json) => LocationDto(
      latitude: (json['latitude'] as num).toDouble(),
      longitude: (json['longitude'] as num).toDouble(),
    );

Map<String, dynamic> _$LocationDtoToJson(LocationDto instance) =>
    <String, dynamic>{
      'latitude': instance.latitude,
      'longitude': instance.longitude,
    };
