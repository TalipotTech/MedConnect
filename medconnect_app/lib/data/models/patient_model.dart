import 'package:json_annotation/json_annotation.dart';

part 'patient_model.g.dart';

@JsonSerializable()
class PatientModel {
  final int id;
  /// Readable patient ID, e.g. "SUH-000012".
  final String? patientCode;
  final int? userId;
  final String phone;
  final String? fullName;
  final String? dateOfBirth; // Backend sends string in format "1985-06-15"
  final int? age;
  final String? gender;
  final String? bloodGroup;
  final String? emergencyContact;
  final DateTime createdAt;

  PatientModel({
    required this.id,
    this.patientCode,
    this.userId,
    required this.phone,
    this.fullName,
    this.dateOfBirth,
    this.age,
    this.gender,
    this.bloodGroup,
    this.emergencyContact,
    required this.createdAt,
  });

  factory PatientModel.fromJson(Map<String, dynamic> json) =>
      _$PatientModelFromJson(json);

  Map<String, dynamic> toJson() => _$PatientModelToJson(this);
}

@JsonSerializable()
class PatientCreateRequest {
  final String phone;
  final String? fullName;
  final String? dateOfBirth; // Send as string "YYYY-MM-DD"
  final String? gender;
  final String? bloodGroup;
  final String? emergencyContact;

  PatientCreateRequest({
    required this.phone,
    required this.fullName,
    this.dateOfBirth,
    this.gender,
    this.bloodGroup,
    this.emergencyContact,
  });

  factory PatientCreateRequest.fromJson(Map<String, dynamic> json) =>
      _$PatientCreateRequestFromJson(json);

  Map<String, dynamic> toJson() => _$PatientCreateRequestToJson(this);
}
