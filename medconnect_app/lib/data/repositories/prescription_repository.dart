import 'package:flutter/material.dart' show Rect;
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:image_picker/image_picker.dart';
import '../../core/network/api_client.dart';
import '../../core/constants/api_constants.dart';
import '../../core/services/app_logger.dart';
import '../models/prescription_models.dart';
import '../models/enhanced_medicine_models.dart';

// Prescription Repository Provider
final prescriptionRepositoryProvider = Provider<PrescriptionRepository>((ref) {
  return PrescriptionRepository();
});

class PrescriptionRepository {
  final ApiClient _apiClient = ApiClient();

  /// Scan prescription image and extract data
  Future<ScanPrescriptionResponse> scanPrescription({
    required int consultationId,
    required int patientId,
    required int doctorId,
    required XFile imageFile,
  }) async {
    try {
      final response = await _apiClient.uploadFile(
        ApiConstants.scanPrescription,
        imageFile,
        'file',
        data: {
          'consultationId': consultationId.toString(),
          'patientId': patientId.toString(),
          'doctorId': doctorId.toString(),
        },
        onSendProgress: (sent, total) {
          // Upload progress can be handled here
        },
      );

      return ScanPrescriptionResponse.fromJson(response.data);
    } catch (e) {
      rethrow;
    }
  }

  /// Get prescription details by ID
  Future<PrescriptionDetailResponse> getPrescriptionById(int id) async {
    try {
      final response = await _apiClient.get(
        ApiConstants.prescriptionById(id),
      );
      return PrescriptionDetailResponse.fromJson(response.data);
    } catch (e) {
      rethrow;
    }
  }

  /// Get prescription details by MongoDB ID
  Future<PrescriptionDetailResponse> getPrescriptionByMongoId(String mongoId) async {
    try {
      final response = await _apiClient.get(
        ApiConstants.prescriptionByMongoId(mongoId),
      );
      
      final responseData = response.data;
      final data = responseData['data'] ?? responseData;
      
      return PrescriptionDetailResponse.fromJson(data);
    } catch (e) {
      rethrow;
    }
  }

  /// All scans of the same prescription (this one included), newest first, with quality markers.
  Future<List<ScanQualitySummary>> getRescans(String mongoId) async {
    final response = await _apiClient.get(ApiConstants.prescriptionRescans(mongoId));
    final List<dynamic> data = response.data['data'] ?? [];
    return data
        .map((json) => ScanQualitySummary.fromJson(json as Map<String, dynamic>))
        .toList();
  }

  /// Get all prescriptions for a patient
  Future<List<PrescriptionSummary>> getPatientPrescriptions(int patientId) async {
    try {
      final response = await _apiClient.get(
        ApiConstants.patientPrescriptions(patientId),
      );
      
      // API returns {success: true, count: X, data: [...]}
      final responseData = response.data;
      final List<dynamic> data = responseData['data'] ?? responseData;
      
      return data.map((json) {
        try {
          return PrescriptionSummary.fromJson(json);
        } catch (e, stackTrace) {
          // Phase 0.7 compile fix: AppLogger has no static error(...{context}); use the singleton.
          appLogger.error('Failed to parse prescription: $json', e, stackTrace);
          rethrow;
        }
      }).toList();
    } catch (e, stackTrace) {
      appLogger.error(
          'Failed to load patient prescriptions (patientId=$patientId)', e, stackTrace);
      rethrow;
    }
  }

  /// Get all prescriptions for a provider (pharmacy/lab)
  Future<List<ProviderPrescriptionListItem>> getProviderPrescriptions(String providerId) async {
    try {
      final response = await _apiClient.get(
        ApiConstants.providerPrescriptions(providerId),
      );
      
      // API returns {success: true, count: X, data: [...]}
      final responseData = response.data;
      final List<dynamic> data = responseData['data'] ?? responseData;
      
      // Return list items directly - they now come from SQL Server
      return data.map((json) => ProviderPrescriptionListItem.fromJson(json)).toList();
    } catch (e) {
      rethrow;
    }
  }

  /// Share prescription with pharmacy
  Future<SharePrescriptionResponse> sharePrescription({
    required int prescriptionId,
    required int pharmacyId,
    required String deliveryAddress,
  }) async {
    try {
      final request = SharePrescriptionRequest(
        prescriptionId: prescriptionId,
        pharmacyId: pharmacyId,
        deliveryAddress: deliveryAddress,
      );

      final response = await _apiClient.post(
        ApiConstants.sharePrescription,
        data: request.toJson(),
      );

      return SharePrescriptionResponse.fromJson(response.data);
    } catch (e) {
      rethrow;
    }
  }

  /// Get basic medicine information
  Future<Map<String, dynamic>> getBasicMedicineInfo(
    String medicineName, {
    int? patientAge,
  }) async {
    try {
      // Use ApiConstants method to build URL
      final url = ApiConstants.medicineInfo(medicineName);
      
      final response = await _apiClient.get(
        url,
        queryParameters: patientAge != null ? {'patientAge': patientAge} : null,
      );
      
      final responseData = response.data;
      final data = responseData['data'] ?? responseData;
      
      return data as Map<String, dynamic>;
    } catch (e) {
      rethrow;
    }
  }

  /// Get enhanced medicine information
  Future<EnhancedMedicineInfo> getEnhancedMedicineInfo(
    String medicineName, {
    int? patientAge,
  }) async {
    try {
      // Build URL for enhanced endpoint
      final url = '${ApiConstants.medicineInfo(medicineName)}/enhanced';
      
      final response = await _apiClient.get(
        url,
        queryParameters: patientAge != null ? {'patientAge': patientAge} : null,
      );
      
      final responseData = response.data;
      final data = responseData['data'] ?? responseData;
      
      return EnhancedMedicineInfo.fromJson(data);
    } catch (e) {
      rethrow;
    }
  }

  /// Get medicine information using specific AI model
  Future<Map<String, dynamic>> getMedicineInfoWithModel(
    String medicineName, {
    int? patientAge,
    String? model, // haiku, sonnet, opus, gemini-flash, gemini-pro
    bool forceRefresh = false, // Bypass cache and fetch fresh data
  }) async {
    try {
      // Use new multi-model endpoint
      final url = '/AiModels/medicine/$medicineName';
      
      final queryParams = <String, dynamic>{};
      if (patientAge != null) queryParams['patientAge'] = patientAge;
      if (model != null) queryParams['model'] = model;
      if (forceRefresh) queryParams['forceRefresh'] = true;
      
      final response = await _apiClient.get(
        url,
        queryParameters: queryParams.isNotEmpty ? queryParams : null,
      );
      
      final responseData = response.data;
      final data = responseData['data'] ?? responseData;
      
      return data as Map<String, dynamic>;
    } catch (e) {
      rethrow;
    }
  }

  /// Get available AI models
  Future<List<Map<String, dynamic>>> getAvailableModels() async {
    try {
      final response = await _apiClient.get('/AiModels/available');
      
      // Handle different response structures
      dynamic responseData = response.data;
      
      // If response is wrapped in a 'data' field
      if (responseData is Map && responseData.containsKey('data')) {
        responseData = responseData['data'];
      }
      
      // Ensure we have a list
      if (responseData is List) {
        return responseData.map((e) => e as Map<String, dynamic>).toList();
      }
      
      // If it's a single object, wrap it in a list
      if (responseData is Map) {
        return [responseData as Map<String, dynamic>];
      }
      
      // Default: return empty list
      return [];
    } catch (e) {
      rethrow;
    }
  }

  /// Refine prescription OCR on selected region or whole image (the API's configured pro model)
  Future<PrescriptionDetailResponse> refinePrescriptionOcr({
    required String prescriptionId,
    Rect? region, // null means whole image, Rect means selected region
    bool useGeminiPro = true,
  }) async {
    try {
      // Build request data
      Map<String, dynamic> requestData = {
        'useGeminiPro': useGeminiPro,
      };
      
      // Only include region if it's provided (selection refinement)
      if (region != null) {
        requestData['region'] = {
          'x': region.left,
          'y': region.top,
          'width': region.width,
          'height': region.height,
        };
      }
      
      final response = await _apiClient.post(
        '/Prescriptions/$prescriptionId/refine',
        data: requestData,
      );

      final responseData = response.data;
      final data = responseData['data'] ?? responseData;
      
      return PrescriptionDetailResponse.fromJson(data);
    } catch (e) {
      rethrow;
    }
  }
}
