import 'dart:io';
import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:image_picker/image_picker.dart';
import '../../core/network/api_client.dart';
import '../../core/constants/api_constants.dart';
import '../models/consultation_model.dart';
import '../models/consultation_models.dart';

// Consultation Repository Provider
final consultationRepositoryProvider = Provider<ConsultationRepository>((ref) {
  return ConsultationRepository();
});

class ConsultationRepository {
  final ApiClient _apiClient = ApiClient();

  Future<ConsultationModel> createConsultation({
    required int patientId,
    required XFile imageFile,
  }) async {
    try {
      final response = await _apiClient.uploadFile(
        ApiConstants.consultations,
        imageFile,
        'image',
        data: {
          'patient_id': patientId,
        },
        onSendProgress: (sent, total) {
          // TODO: Use proper logging instead of print
          // Upload progress: ${(sent / total * 100).toStringAsFixed(0)}%
        },
      );

      return ConsultationModel.fromJson(response.data);
    } catch (e) {
      rethrow;
    }
  }

  Future<List<ConsultationModel>> getPatientConsultations({
    required int patientId,
    int limit = 20,
    int offset = 0,
  }) async {
    try {
      final response = await _apiClient.get(
        ApiConstants.patientConsultations(patientId),
        queryParameters: {
          'limit': limit,
          'offset': offset,
        },
      );

      final List<dynamic> data = response.data;
      return data.map((json) => ConsultationModel.fromJson(json)).toList();
    } catch (e) {
      rethrow;
    }
  }

  Future<ConsultationModel> getConsultationById(int id) async {
    try {
      final response = await _apiClient.get(
        ApiConstants.consultationById(id),
      );
      return ConsultationModel.fromJson(response.data);
    } catch (e) {
      rethrow;
    }
  }

  // New methods for consultation capture flow
  Future<ConsultationDetailResponse> uploadConsultation({
    required int patientId,
    required XFile imageFile,
  }) async {
    try {
      final response = await _apiClient.uploadFile(
        '${ApiConstants.consultations}/upload',
        imageFile,
        'image',
        data: {
          'patientId': patientId,
        },
      );
      return ConsultationDetailResponse.fromJson(response.data);
    } catch (e) {
      rethrow;
    }
  }

  /// Uploads several page photos as one consultation; the API reads them together.
  Future<ConsultationDetailResponse> uploadConsultationPages({
    required int patientId,
    required List<XFile> pages,
  }) async {
    final form = FormData();
    form.fields.add(MapEntry('patientId', '$patientId'));
    for (final page in pages) {
      final file = kIsWeb
          ? MultipartFile.fromBytes(await page.readAsBytes(), filename: page.name)
          : await MultipartFile.fromFile(page.path, filename: page.name);
      form.files.add(MapEntry('images', file));
    }
    final response = await _apiClient.post(
      '${ApiConstants.consultations}/upload',
      data: form,
      options: Options(
        receiveTimeout: ApiConstants.fileUploadTimeout,
        sendTimeout: ApiConstants.fileUploadTimeout,
      ),
    );
    return ConsultationDetailResponse.fromJson(response.data);
  }

  Future<ConsultationDetailResponse> getConsultationDetails(int consultationId) async {
    try {
      final response = await _apiClient.get(
        '${ApiConstants.consultations}/$consultationId/details',
      );
      return ConsultationDetailResponse.fromJson(response.data);
    } catch (e) {
      rethrow;
    }
  }
}
