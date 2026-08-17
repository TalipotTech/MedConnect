import '../../core/network/api_client.dart';
import '../../core/constants/api_constants.dart';
import '../models/patient_model.dart';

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
    } catch (e) {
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
