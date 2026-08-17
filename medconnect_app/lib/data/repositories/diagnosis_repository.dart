import 'dart:io';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:image_picker/image_picker.dart';
import 'package:dio/dio.dart';
import '../../core/network/api_client.dart';
import '../../core/constants/api_constants.dart';
import '../models/diagnosis_models.dart';

// Diagnosis Repository Provider
final diagnosisRepositoryProvider = Provider<DiagnosisRepository>((ref) {
  return DiagnosisRepository();
});

class DiagnosisRepository {
  final ApiClient _apiClient = ApiClient();

  /// Get existing diagnosis session by consultation ID
  Future<DiagnosisSessionResponse> getDiagnosisSessionByConsultation({
    required int consultationId,
  }) async {
    try {
      final response = await _apiClient.get(
        '/diagnosis/sessions/by-consultation/$consultationId',
      );

      return DiagnosisSessionResponse.fromJson(response.data);
    } catch (e) {
      rethrow;
    }
  }

  /// Create a new diagnosis session for a consultation
  Future<DiagnosisSessionResponse> createDiagnosisSession({
    required int consultationId,
  }) async {
    try {
      final request = CreateDiagnosisSessionRequest(
        consultationId: consultationId,
      );

      final response = await _apiClient.post(
        '/diagnosis/sessions',
        data: request.toJson(),
      );

      return DiagnosisSessionResponse.fromJson(response.data);
    } catch (e) {
      rethrow;
    }
  }

  /// Add a new diagnosis version with multiple images
  Future<DiagnosisVersionResponse> addDiagnosisVersion({
    required int sessionId,
    required List<XFile> images,
    String? doctorNotes,
  }) async {
    try {
      // Prepare multipart form data
      final formData = FormData();

      // Add doctor notes if provided
      if (doctorNotes != null && doctorNotes.isNotEmpty) {
        formData.fields.add(MapEntry('doctorNotes', doctorNotes));
      }

      // Add all images
      for (var image in images) {
        final bytes = await image.readAsBytes();
        final multipartFile = MultipartFile.fromBytes(
          bytes,
          filename: image.name,
        );
        formData.files.add(MapEntry('images', multipartFile));
      }

      final response = await _apiClient.post(
        '/diagnosis/sessions/$sessionId/versions',
        data: formData,
      );

      return DiagnosisVersionResponse.fromJson(response.data);
    } catch (e) {
      rethrow;
    }
  }

  /// Get diagnosis session by ID
  Future<DiagnosisSessionResponse> getDiagnosisSession(int sessionId) async {
    try {
      final response = await _apiClient.get(
        '/diagnosis/sessions/$sessionId',
      );
      return DiagnosisSessionResponse.fromJson(response.data);
    } catch (e) {
      rethrow;
    }
  }

  /// Get all versions for a diagnosis session
  Future<List<DiagnosisVersionResponse>> getAllVersions(int sessionId) async {
    try {
      final response = await _apiClient.get(
        '/diagnosis/sessions/$sessionId/versions',
      );

      final List<dynamic> data = response.data;
      return data
          .map((json) => DiagnosisVersionResponse.fromJson(json))
          .toList();
    } catch (e) {
      rethrow;
    }
  }

  /// Get specific version by version number
  Future<DiagnosisVersionResponse> getDiagnosisVersion({
    required int sessionId,
    required int versionNumber,
  }) async {
    try {
      final response = await _apiClient.get(
        '/diagnosis/sessions/$sessionId/versions/$versionNumber',
      );
      return DiagnosisVersionResponse.fromJson(response.data);
    } catch (e) {
      rethrow;
    }
  }

  /// Complete/finalize a diagnosis session
  Future<void> completeDiagnosisSession(int sessionId) async {
    try {
      await _apiClient.post(
        '/diagnosis/sessions/$sessionId/complete',
      );
    } catch (e) {
      rethrow;
    }
  }

  /// Get all diagnosis sessions for a consultation
  Future<List<DiagnosisSessionResponse>> getConsultationDiagnosisSessions(
      int consultationId) async {
    try {
      final response = await _apiClient.get(
        '/diagnosis/consultations/$consultationId/sessions',
      );

      final List<dynamic> data = response.data;
      return data
          .map((json) => DiagnosisSessionResponse.fromJson(json))
          .toList();
    } catch (e) {
      rethrow;
    }
  }
}
