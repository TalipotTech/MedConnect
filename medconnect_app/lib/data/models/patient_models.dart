import 'package:json_annotation/json_annotation.dart';

part 'patient_models.g.dart';

@JsonSerializable()
class CreatePatientRequest {
  final String phone;
  @JsonKey(name: 'fullName')
  final String? fullName;
  @JsonKey(name: 'dateOfBirth')
  final String? dateOfBirth; // YYYY-MM-DD format
  final String? gender;
  @JsonKey(name: 'bloodGroup')
  final String? bloodGroup;
  @JsonKey(name: 'emergencyContact')
  final String? emergencyContact;
  final double? latitude;
  final double? longitude;

  CreatePatientRequest({
    required this.phone,
    this.fullName,
    this.dateOfBirth,
    this.gender,
    this.bloodGroup,
    this.emergencyContact,
    this.latitude,
    this.longitude,
  });

  factory CreatePatientRequest.fromJson(Map<String, dynamic> json) =>
      _$CreatePatientRequestFromJson(json);
  Map<String, dynamic> toJson() => _$CreatePatientRequestToJson(this);
}

@JsonSerializable()
class PatientResponse {
  final int id;
  final int? userId;
  final String phone;
  final String? fullName;
  final String? dateOfBirth;
  final int? age;
  final String? gender;
  final String? bloodGroup;
  final String? emergencyContact;
  final LocationDto? location;
  final DateTime createdAt;

  PatientResponse({
    required this.id,
    this.userId,
    required this.phone,
    this.fullName,
    this.dateOfBirth,
    this.age,
    this.gender,
    this.bloodGroup,
    this.emergencyContact,
    this.location,
    required this.createdAt,
  });

  factory PatientResponse.fromJson(Map<String, dynamic> json) =>
      _$PatientResponseFromJson(json);
  Map<String, dynamic> toJson() => _$PatientResponseToJson(this);
}

@JsonSerializable()
class LocationDto {
  final double latitude;
  final double longitude;

  LocationDto({
    required this.latitude,
    required this.longitude,
  });

  factory LocationDto.fromJson(Map<String, dynamic> json) =>
      _$LocationDtoFromJson(json);
  Map<String, dynamic> toJson() => _$LocationDtoToJson(this);
}
