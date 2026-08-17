import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:image_picker/image_picker.dart';
import '../../core/network/api_client.dart';
import '../../core/constants/api_constants.dart';
import '../models/lab_result_models.dart';

// Lab Result Repository Provider
final labResultRepositoryProvider = Provider<LabResultRepository>((ref) {
  return LabResultRepository();
});

class LabResultRepository {
  final ApiClient _apiClient = ApiClient();

  /// Scan lab result image and extract data
  Future<ScanLabResultResponse> scanLabResult({
    required int patientId,
    int? labId,
    required XFile imageFile,
  }) async {
    try {
      final data = {
        'patientId': patientId.toString(),
      };
      
      // Add labId only if provided
      if (labId != null) {
        data['labId'] = labId.toString();
      }

      final response = await _apiClient.uploadFile(
        ApiConstants.scanLabResult,
        imageFile,
        'file',
        data: data,
        onSendProgress: (sent, total) {
          // Upload progress can be handled here
        },
      );

      return ScanLabResultResponse.fromJson(response.data);
    } catch (e) {
      rethrow;
    }
  }

  /// Get lab result details by ID
  Future<LabResultDetailResponse> getLabResultById(int id) async {
    try {
      final response = await _apiClient.get(
        ApiConstants.labResultById(id),
      );
      return LabResultDetailResponse.fromJson(response.data);
    } catch (e) {
      rethrow;
    }
  }

  /// Get all lab results for a patient
  Future<List<LabResultSummary>> getPatientLabResults(int patientId) async {
    try {
      final response = await _apiClient.get(
        ApiConstants.patientLabResults(patientId),
      );
      
      final List<dynamic> data = response.data;
      return data.map((json) => LabResultSummary.fromJson(json)).toList();
    } catch (e) {
      rethrow;
    }
  }
}
