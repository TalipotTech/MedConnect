import '../../core/network/api_client.dart';
import '../models/comparison_models.dart';

class ComparisonRepository {
  final ApiClient _apiClient;

  ComparisonRepository({ApiClient? apiClient})
      : _apiClient = apiClient ?? ApiClient();

  /// Run dual-model diagnosis comparison (Gemini + Claude)
  Future<DualModelComparisonResponse> runDualModelComparison({
    required int diagnosisVersionId,
  }) async {
    final request = DualModelComparisonRequest(
      diagnosisVersionId: diagnosisVersionId,
    );

    final response = await _apiClient.post(
      '/diagnosis-comparison/run',
      data: request.toJson(),
    );

    return DualModelComparisonResponse.fromJson(response.data);
  }

  /// Get comparison by version ID
  Future<DualModelComparisonResponse> getComparisonByVersion({
    required int versionId,
  }) async {
    final response = await _apiClient.get(
      '/diagnosis-comparison/version/$versionId',
    );

    return DualModelComparisonResponse.fromJson(response.data);
  }

  /// Get comparison by MongoDB comparison ID
  Future<DualModelComparisonResponse> getComparison({
    required String comparisonId,
  }) async {
    final response = await _apiClient.get(
      '/diagnosis-comparison/$comparisonId',
    );

    return DualModelComparisonResponse.fromJson(response.data);
  }

  /// Get all comparisons for a consultation
  Future<List<DualModelComparisonResponse>> getComparisonsByConsultation({
    required int consultationId,
  }) async {
    final response = await _apiClient.get(
      '/diagnosis-comparison/consultation/$consultationId',
    );

    final List<dynamic> data = response.data as List<dynamic>;
    return data.map((json) => DualModelComparisonResponse.fromJson(json)).toList();
  }
}
