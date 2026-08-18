import 'dart:io';
import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../datasources/remote/api_client.dart';
import '../../models/health/health_analysis_models.dart';

/// Health Analysis Repository
/// Handles API calls for medical document analysis and health recommendations
class HealthAnalysisRepository {
  final ApiClient _apiClient;

  HealthAnalysisRepository(this._apiClient);

  /// Analyze a single medical document (image)
  /// Returns OCR results + AI analysis
  Future<DocumentAnalysisResponse> analyzeDocument({
    required File imageFile,
    required String documentType, // prescription, lab_report, diagnosis, other
    DateTime? documentDate,
  }) async {
    try {
      final formData = FormData.fromMap({
        'image': await MultipartFile.fromFile(
          imageFile.path,
          filename: 'document.jpg',
        ),
        'documentType': documentType,
        if (documentDate != null) 
          'documentDate': documentDate.toIso8601String(),
      });

      final response = await _apiClient.post(
        '/api/v1/health-analysis/document',
        data: formData,
        options: Options(
          headers: {'Content-Type': 'multipart/form-data'},
        ),
      );

      return DocumentAnalysisResponse.fromJson(response.data);
    } on DioException catch (e) {
      throw _handleError(e);
    }
  }

  /// Analyze document from bytes (camera capture)
  Future<DocumentAnalysisResponse> analyzeDocumentBytes({
    required List<int> imageBytes,
    required String documentType,
    DateTime? documentDate,
  }) async {
    try {
      final formData = FormData.fromMap({
        'image': MultipartFile.fromBytes(
          imageBytes,
          filename: 'document.jpg',
          contentType: DioMediaType.parse('image/jpeg'),
        ),
        'documentType': documentType,
        if (documentDate != null) 
          'documentDate': documentDate.toIso8601String(),
      });

      final response = await _apiClient.post(
        '/api/v1/health-analysis/document',
        data: formData,
        options: Options(
          headers: {'Content-Type': 'multipart/form-data'},
        ),
      );

      return DocumentAnalysisResponse.fromJson(response.data);
    } on DioException catch (e) {
      throw _handleError(e);
    }
  }

  /// Get comprehensive health analysis for a patient
  Future<PatientHealthAnalysis> getPatientAnalysis({
    required String patientId,
    bool forceRefresh = false,
  }) async {
    try {
      final response = await _apiClient.get(
        '/api/v1/health-analysis/patient/$patientId',
        queryParameters: {'forceRefresh': forceRefresh},
      );

      final data = response.data;
      if (data['success'] == true && data['analysis'] != null) {
        return PatientHealthAnalysis.fromJson(data['analysis']);
      }
      
      throw HealthAnalysisException('Failed to get patient analysis');
    } on DioException catch (e) {
      throw _handleError(e);
    }
  }

  /// Check for drug interactions between medications
  Future<DrugInteractionResult> checkDrugInteractions({
    required List<Medication> medications,
  }) async {
    try {
      final response = await _apiClient.post(
        '/api/v1/health-analysis/drug-interactions',
        data: {
          'medications': medications.map((m) => m.toJson()).toList(),
        },
      );

      final data = response.data;
      if (data['success'] == true && data['result'] != null) {
        return DrugInteractionResult.fromJson(data['result']);
      }
      
      throw HealthAnalysisException('Failed to check drug interactions');
    } on DioException catch (e) {
      throw _handleError(e);
    }
  }

  /// Get recommended follow-up tests
  Future<List<TestRecommendation>> getRecommendedTests({
    required List<String> conditions,
    List<LabResult>? recentLabResults,
  }) async {
    try {
      final response = await _apiClient.post(
        '/api/v1/health-analysis/recommended-tests',
        data: {
          'conditions': conditions,
          if (recentLabResults != null)
            'recentLabResults': recentLabResults.map((r) => r.toJson()).toList(),
        },
      );

      final data = response.data;
      if (data['success'] == true) {
        return (data['recommendations'] as List?)
            ?.map((r) => TestRecommendation.fromJson(r))
            .toList() ?? [];
      }
      
      throw HealthAnalysisException('Failed to get test recommendations');
    } on DioException catch (e) {
      throw _handleError(e);
    }
  }

  /// Get specialist consultation recommendations
  Future<List<SpecialistRecommendation>> getSpecialistRecommendations({
    required List<String> conditions,
    List<HealthAlert>? alerts,
  }) async {
    try {
      final response = await _apiClient.post(
        '/api/v1/health-analysis/specialist-recommendations',
        data: {
          'conditions': conditions,
          if (alerts != null)
            'alerts': alerts.map((a) => {
              'type': a.type.name,
              'severity': a.severity.name,
              'title': a.title,
              'message': a.message,
            }).toList(),
        },
      );

      final data = response.data;
      if (data['success'] == true) {
        return (data['recommendations'] as List?)
            ?.map((r) => SpecialistRecommendation.fromJson(r))
            .toList() ?? [];
      }
      
      throw HealthAnalysisException('Failed to get specialist recommendations');
    } on DioException catch (e) {
      throw _handleError(e);
    }
  }

  /// Get health alerts for a patient
  Future<List<HealthAlert>> getHealthAlerts(String patientId) async {
    try {
      final response = await _apiClient.get(
        '/api/v1/health-analysis/alerts/$patientId',
      );

      final data = response.data;
      if (data['success'] == true) {
        return (data['alerts'] as List?)
            ?.map((a) => HealthAlert.fromJson(a))
            .toList() ?? [];
      }
      
      throw HealthAnalysisException('Failed to get health alerts');
    } on DioException catch (e) {
      throw _handleError(e);
    }
  }

  HealthAnalysisException _handleError(DioException e) {
    final message = e.response?.data?['error'] ?? 'An error occurred';
    return HealthAnalysisException(message);
  }
}

// ============================================
// RESPONSE MODELS
// ============================================

class DocumentAnalysisResponse {
  final bool success;
  final String? documentId;
  final OcrResult? ocrResult;
  final DocumentAnalysisResult? analysis;
  final String? disclaimer;
  final String? error;

  DocumentAnalysisResponse({
    required this.success,
    this.documentId,
    this.ocrResult,
    this.analysis,
    this.disclaimer,
    this.error,
  });

  factory DocumentAnalysisResponse.fromJson(Map<String, dynamic> json) {
    return DocumentAnalysisResponse(
      success: json['success'] ?? false,
      documentId: json['documentId'],
      ocrResult: json['ocrResult'] != null 
          ? OcrResult.fromJson(json['ocrResult']) 
          : null,
      analysis: json['analysis'] != null
          ? DocumentAnalysisResult.fromJson(json['analysis'])
          : null,
      disclaimer: json['disclaimer'],
      error: json['error'],
    );
  }
}

class OcrResult {
  final String? rawText;
  final double? confidence;
  final List<MedicationOcr>? medications;
  final String? diagnosis;

  OcrResult({
    this.rawText,
    this.confidence,
    this.medications,
    this.diagnosis,
  });

  factory OcrResult.fromJson(Map<String, dynamic> json) {
    return OcrResult(
      rawText: json['rawText'],
      confidence: json['confidence']?.toDouble(),
      medications: (json['medications'] as List?)
          ?.map((m) => MedicationOcr.fromJson(m))
          .toList(),
      diagnosis: json['diagnosis'],
    );
  }
}

class MedicationOcr {
  final String name;
  final String? dosage;
  final String? frequency;
  final String? duration;

  MedicationOcr({
    required this.name,
    this.dosage,
    this.frequency,
    this.duration,
  });

  factory MedicationOcr.fromJson(Map<String, dynamic> json) {
    return MedicationOcr(
      name: json['name'] ?? '',
      dosage: json['dosage'],
      frequency: json['frequency'],
      duration: json['duration'],
    );
  }
}

class DrugInteractionResult {
  final bool hasInteractions;
  final List<DrugInteraction> interactions;

  DrugInteractionResult({
    required this.hasInteractions,
    required this.interactions,
  });

  factory DrugInteractionResult.fromJson(Map<String, dynamic> json) {
    return DrugInteractionResult(
      hasInteractions: json['hasInteractions'] ?? false,
      interactions: (json['interactions'] as List?)
          ?.map((i) => DrugInteraction.fromJson(i))
          .toList() ?? [],
    );
  }
}

// ============================================
// EXCEPTION
// ============================================

class HealthAnalysisException implements Exception {
  final String message;
  HealthAnalysisException(this.message);

  @override
  String toString() => message;
}

// ============================================
// PROVIDER
// ============================================

final healthAnalysisRepositoryProvider = Provider<HealthAnalysisRepository>((ref) {
  final apiClient = ref.watch(apiClientProvider);
  return HealthAnalysisRepository(apiClient);
});
