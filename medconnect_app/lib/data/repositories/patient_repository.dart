import 'package:dio/dio.dart';
import '../../core/network/api_client.dart';
import '../../core/constants/api_constants.dart';
import '../models/patient_model.dart';
import '../models/patient_lookup_models.dart';

/// Thrown by [PatientRepository.createPatient] when the phone is already registered.
class PatientAlreadyExistsException implements Exception {
  final PatientModel? existing;
  PatientAlreadyExistsException(this.existing);

  @override
  String toString() => 'A patient with this phone number is already registered';
}

class PatientRepository {
  final ApiClient _apiClient = ApiClient();

  Future<List<PatientModel>> searchPatients({
    String? query,
    String? phone,
    int limit = 20,
    int offset = 0,
  }) async {
    try {
      final response = await _apiClient.get(
        ApiConstants.patientSearch,
        queryParameters: {
          if (query != null) 'query': query,
          if (phone != null) 'phone': phone,
          'limit': limit,
          'offset': offset,
        },
      );

      final List<dynamic> data = response.data;
      return data.map((json) => PatientModel.fromJson(json)).toList();
    } catch (e) {
      rethrow;
    }
  }

  Future<PatientModel> getPatientById(int id) async {
    try {
      final response = await _apiClient.get(ApiConstants.patientById(id));
      return PatientModel.fromJson(response.data);
    } catch (e) {
      rethrow;
    }
  }

  Future<PatientModel> createPatient(PatientCreateRequest request) async {
    try {
      final response = await _apiClient.post(
        ApiConstants.patients,
        data: request.toJson(),
      );
      return PatientModel.fromJson(response.data);
    } on DioException catch (e) {
      if (e.response?.statusCode == 409) {
        final data = e.response?.data;
        final existing = data is Map && data['patient'] is Map
            ? PatientModel.fromJson(Map<String, dynamic>.from(data['patient'] as Map))
            : null;
        throw PatientAlreadyExistsException(existing);
      }
      rethrow;
    }
  }

  /// Everything known about a phone number across facilities (doctor's patient dashboard).
  Future<PatientLookupResult> lookupByPhone(String phone) async {
    final response = await _apiClient.get(
      ApiConstants.patientLookup,
      queryParameters: {'phone': phone},
    );
    return PatientLookupResult.fromJson(Map<String, dynamic>.from(response.data as Map));
  }

  /// The registered patient for [phone]; registers one when there is none, filling name,
  /// gender and date of birth from prescriptions scanned anywhere (left empty when unknown).
  /// [created] is true when a new registration was made.
  Future<({PatientModel patient, bool created})> findOrRegisterByPhone(String phone) async {
    final lookup = await lookupByPhone(phone);
    if (lookup.patient != null) return (patient: lookup.patient!, created: false);

    final s = lookup.suggested;
    final name = s?.fullName?.trim();
    const placeholders = {'', 'unknown', 'n/a', 'na', 'patient'};
    try {
      final patient = await createPatient(PatientCreateRequest(
        phone: phone,
        fullName: name == null || placeholders.contains(name.toLowerCase()) ? null : name,
        gender: s?.gender == 'Male' || s?.gender == 'Female' ? s!.gender : null,
        dateOfBirth: s?.estimatedDateOfBirth,
      ));
      return (patient: patient, created: true);
    } on PatientAlreadyExistsException catch (e) {
      if (e.existing != null) return (patient: e.existing!, created: false);
      rethrow;
    }
  }

  Future<PatientModel> updatePatient(int id, Map<String, dynamic> data) async {
    try {
      final response = await _apiClient.put(
        ApiConstants.patientById(id),
        data: data,
      );
      return PatientModel.fromJson(response.data);
    } catch (e) {
      rethrow;
    }
  }

  // TODO: Implement this endpoint in backend
  // Future<Map<String, dynamic>> getPatientMedicalInfo(int patientId) async {
  //   try {
  //     final response = await _apiClient.get(
  //       ApiConstants.patientMedicalInfo(patientId),
  //     );
  //     return response.data;
  //   } catch (e) {
  //     rethrow;
  //   }
  // }

  // TODO: Implement this endpoint in backend
  // Future<void> updatePatientMedicalInfo(
  //   int patientId,
  //   Map<String, dynamic> data,
  // ) async {
  //   try {
  //     await _apiClient.put(
  //       ApiConstants.patientMedicalInfo(patientId),
  //       data: data,
  //     );
  //   } catch (e) {
  //     rethrow;
  //   }
  // }
}
