import 'package:dio/dio.dart';
import '../../../core/network/api_client.dart';
import '../../models/prescription_models.dart';

/// Doctor-specific prescription repository
/// Uses Gemini 2.5 for OCR extraction (Flash for scan, Pro for refinement)
/// Uses Claude Opus 4 for enhanced medicine analysis via existing endpoint
/// Separated from pharmacy prescription flow for better organization
class DoctorPrescriptionRepository {
  final ApiClient _apiClient;

  DoctorPrescriptionRepository(this._apiClient);

  /// Scan a patient's prescription (doctor workflow)
  /// Uses Gemini Flash 2.5 for initial OCR extraction
  Future<ScanPrescriptionResponse> scanPrescription({
    required int patientId,
    required String imagePath,
    int? consultationId,
  }) async {
    try {
      final formData = FormData.fromMap({
        'patientId': patientId,
        if (consultationId != null) 'consultationId': consultationId,
        'image': await MultipartFile.fromFile(imagePath),
      });

      final response = await _apiClient.post(
        '/doctor/prescriptions/scan',
        data: formData,
      );

      if (response.data['success'] == true) {
        return ScanPrescriptionResponse.fromJson(response.data['data']);
      } else {
        throw Exception(response.data['message'] ?? 'Failed to scan prescription');
      }
    } catch (e) {
      print('Error scanning prescription (doctor): $e');
      rethrow;
    }
  }

  /// Get a specific prescription by ID
  Future<PrescriptionDetailResponse> getPrescriptionById(String prescriptionId) async {
    try {
      final response = await _apiClient.get('/doctor/prescriptions/$prescriptionId');

      if (response.data['success'] == true) {
        return PrescriptionDetailResponse.fromJson(response.data['data']);
      } else {
        throw Exception(response.data['message'] ?? 'Failed to get prescription');
      }
    } catch (e) {
      print('Error getting prescription by ID: $e');
      rethrow;
    }
  }

  /// Get all prescriptions scanned by the logged-in doctor
  Future<List<ProviderPrescriptionListItem>> getMyPrescriptions() async {
    try {
      final response = await _apiClient.get('/doctor/prescriptions/my-scans');

      if (response.data['success'] == true) {
        final prescriptions = (response.data['data'] as List)
            .map((json) => ProviderPrescriptionListItem.fromJson(json))
            .toList();
        return prescriptions;
      } else {
        throw Exception(response.data['message'] ?? 'Failed to get prescriptions');
      }
    } catch (e) {
      print('Error getting doctor prescriptions: $e');
      rethrow;
    }
  }

  /// Doctor scans of one patient (any doctor), newest first, as list summaries.
  Future<List<PrescriptionSummary>> getPatientScans(int patientId) async {
    final response = await _apiClient.get('/doctor/prescriptions/patient/$patientId');
    final data = response.data is Map ? response.data['data'] : null;
    if (data is! List) return [];
    return data.whereType<Map>().map((json) {
      final name = json['doctorName']?.toString();
      return PrescriptionSummary(
        id: json['id'].toString(),
        doctorName: (name == null || name.isEmpty) ? 'Doctor scan' : name,
        consultationDate: (json['prescriptionDate'] ?? json['createdAt'])?.toString(),
        status: json['status']?.toString() ?? 'pending',
        medicineCount: (json['medicineCount'] as num?)?.toInt() ?? 0,
      );
    }).toList();
  }

  /// Refine prescription OCR (whole image or selected region)
  /// Uses Gemini Pro 2.5 for refinement (same as pharmacy workflow)
  Future<PrescriptionDetailResponse> refinePrescription({
    required String prescriptionId,
    RegionRect? region,
  }) async {
    try {
      final response = await _apiClient.post(
        '/doctor/prescriptions/$prescriptionId/refine',
        data: {
          if (region != null)
            'region': {
              'x': region.x,
              'y': region.y,
              'width': region.width,
              'height': region.height,
            },
        },
      );

      if (response.data['success'] == true) {
        return PrescriptionDetailResponse.fromJson(response.data['data']);
      } else {
        throw Exception(response.data['message'] ?? 'Failed to refine prescription');
      }
    } catch (e) {
      print('Error refining prescription: $e');
      rethrow;
    }
  }

  /// Get enhanced medicine information (integrates with existing feature)
  /// This is a redirect to the existing enhanced medicine endpoint
  Future<String> getEnhancedMedicineInfoUrl(String medicineName, {int? patientAge}) async {
    try {
      final queryParams = patientAge != null ? '?patientAge=$patientAge' : '';
      return '/api/v1/prescription-scans/medicine/$medicineName/enhanced$queryParams';
    } catch (e) {
      print('Error getting enhanced medicine info URL: $e');
      rethrow;
    }
  }
}

/// Region rectangle for refinement
class RegionRect {
  final double x;
  final double y;
  final double width;
  final double height;

  RegionRect({
    required this.x,
    required this.y,
    required this.width,
    required this.height,
  });
}
