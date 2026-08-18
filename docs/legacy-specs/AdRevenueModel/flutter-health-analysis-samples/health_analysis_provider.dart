import 'dart:io';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../data/models/health/health_analysis_models.dart';
import '../data/repositories/health_analysis_repository.dart';

// ============================================
// HEALTH ANALYSIS STATE
// ============================================

class HealthAnalysisState {
  final PatientHealthAnalysis? analysis;
  final bool isLoading;
  final String? error;
  final DateTime? lastUpdated;

  const HealthAnalysisState({
    this.analysis,
    this.isLoading = false,
    this.error,
    this.lastUpdated,
  });

  HealthAnalysisState copyWith({
    PatientHealthAnalysis? analysis,
    bool? isLoading,
    String? error,
    DateTime? lastUpdated,
  }) {
    return HealthAnalysisState(
      analysis: analysis ?? this.analysis,
      isLoading: isLoading ?? this.isLoading,
      error: error,
      lastUpdated: lastUpdated ?? this.lastUpdated,
    );
  }

  bool get hasAnalysis => analysis != null;
  bool get hasUrgentAlerts => analysis?.hasUrgentAlerts ?? false;
  List<HealthAlert> get alerts => analysis?.alerts ?? [];
  List<HealthAlert> get criticalAlerts => analysis?.criticalAlerts ?? [];
}

// ============================================
// HEALTH ANALYSIS NOTIFIER
// ============================================

class HealthAnalysisNotifier extends StateNotifier<HealthAnalysisState> {
  final HealthAnalysisRepository _repository;
  final String _patientId;

  HealthAnalysisNotifier(this._repository, this._patientId)
      : super(const HealthAnalysisState());

  /// Load patient health analysis
  Future<void> loadAnalysis({bool forceRefresh = false}) async {
    if (state.isLoading) return;

    state = state.copyWith(isLoading: true, error: null);

    try {
      final analysis = await _repository.getPatientAnalysis(
        patientId: _patientId,
        forceRefresh: forceRefresh,
      );

      state = state.copyWith(
        analysis: analysis,
        isLoading: false,
        lastUpdated: DateTime.now(),
      );
    } catch (e) {
      state = state.copyWith(
        isLoading: false,
        error: e.toString(),
      );
    }
  }

  /// Refresh analysis
  Future<void> refresh() => loadAnalysis(forceRefresh: true);

  /// Mark alert as read
  void markAlertAsRead(String alertId) {
    if (state.analysis == null) return;

    final updatedAlerts = state.analysis!.alerts.map((alert) {
      if (alert.id == alertId) {
        alert.isRead = true;
      }
      return alert;
    }).toList();

    state = state.copyWith(
      analysis: PatientHealthAnalysis(
        patientId: state.analysis!.patientId,
        analyzedAt: state.analysis!.analyzedAt,
        summary: state.analysis!.summary,
        conditions: state.analysis!.conditions,
        currentMedications: state.analysis!.currentMedications,
        alerts: updatedAlerts,
        recommendations: state.analysis!.recommendations,
        drugInteractions: state.analysis!.drugInteractions,
      ),
    );
  }

  /// Dismiss alert
  void dismissAlert(String alertId) {
    if (state.analysis == null) return;

    final updatedAlerts = state.analysis!.alerts.map((alert) {
      if (alert.id == alertId) {
        alert.isDismissed = true;
      }
      return alert;
    }).toList();

    state = state.copyWith(
      analysis: PatientHealthAnalysis(
        patientId: state.analysis!.patientId,
        analyzedAt: state.analysis!.analyzedAt,
        summary: state.analysis!.summary,
        conditions: state.analysis!.conditions,
        currentMedications: state.analysis!.currentMedications,
        alerts: updatedAlerts,
        recommendations: state.analysis!.recommendations,
        drugInteractions: state.analysis!.drugInteractions,
      ),
    );
  }
}

// ============================================
// DOCUMENT SCAN STATE
// ============================================

class DocumentScanState {
  final DocumentAnalysisResponse? result;
  final bool isScanning;
  final double? progress;
  final String? error;
  final String? currentStep; // 'uploading', 'ocr', 'analyzing'

  const DocumentScanState({
    this.result,
    this.isScanning = false,
    this.progress,
    this.error,
    this.currentStep,
  });

  DocumentScanState copyWith({
    DocumentAnalysisResponse? result,
    bool? isScanning,
    double? progress,
    String? error,
    String? currentStep,
  }) {
    return DocumentScanState(
      result: result ?? this.result,
      isScanning: isScanning ?? this.isScanning,
      progress: progress,
      error: error,
      currentStep: currentStep,
    );
  }

  bool get hasResult => result != null && result!.success;
}

// ============================================
// DOCUMENT SCAN NOTIFIER
// ============================================

class DocumentScanNotifier extends StateNotifier<DocumentScanState> {
  final HealthAnalysisRepository _repository;

  DocumentScanNotifier(this._repository) : super(const DocumentScanState());

  /// Scan a document from file
  Future<void> scanDocument({
    required File imageFile,
    required String documentType,
    DateTime? documentDate,
  }) async {
    if (state.isScanning) return;

    state = state.copyWith(
      isScanning: true,
      error: null,
      currentStep: 'uploading',
      progress: 0.1,
    );

    try {
      state = state.copyWith(currentStep: 'ocr', progress: 0.3);

      final result = await _repository.analyzeDocument(
        imageFile: imageFile,
        documentType: documentType,
        documentDate: documentDate,
      );

      state = state.copyWith(currentStep: 'analyzing', progress: 0.7);

      // Small delay to show progress
      await Future.delayed(const Duration(milliseconds: 500));

      state = state.copyWith(
        result: result,
        isScanning: false,
        progress: 1.0,
        currentStep: 'complete',
      );
    } catch (e) {
      state = state.copyWith(
        isScanning: false,
        error: e.toString(),
        currentStep: null,
        progress: null,
      );
    }
  }

  /// Scan a document from bytes (camera capture)
  Future<void> scanDocumentBytes({
    required List<int> imageBytes,
    required String documentType,
    DateTime? documentDate,
  }) async {
    if (state.isScanning) return;

    state = state.copyWith(
      isScanning: true,
      error: null,
      currentStep: 'uploading',
      progress: 0.1,
    );

    try {
      state = state.copyWith(currentStep: 'ocr', progress: 0.3);

      final result = await _repository.analyzeDocumentBytes(
        imageBytes: imageBytes,
        documentType: documentType,
        documentDate: documentDate,
      );

      state = state.copyWith(currentStep: 'analyzing', progress: 0.7);

      await Future.delayed(const Duration(milliseconds: 500));

      state = state.copyWith(
        result: result,
        isScanning: false,
        progress: 1.0,
        currentStep: 'complete',
      );
    } catch (e) {
      state = state.copyWith(
        isScanning: false,
        error: e.toString(),
        currentStep: null,
        progress: null,
      );
    }
  }

  /// Clear scan result
  void clearResult() {
    state = const DocumentScanState();
  }
}

// ============================================
// DRUG INTERACTION CHECK STATE
// ============================================

class DrugInteractionCheckState {
  final DrugInteractionResult? result;
  final bool isChecking;
  final String? error;

  const DrugInteractionCheckState({
    this.result,
    this.isChecking = false,
    this.error,
  });

  DrugInteractionCheckState copyWith({
    DrugInteractionResult? result,
    bool? isChecking,
    String? error,
  }) {
    return DrugInteractionCheckState(
      result: result ?? this.result,
      isChecking: isChecking ?? this.isChecking,
      error: error,
    );
  }

  bool get hasInteractions => result?.hasInteractions ?? false;
}

class DrugInteractionNotifier extends StateNotifier<DrugInteractionCheckState> {
  final HealthAnalysisRepository _repository;

  DrugInteractionNotifier(this._repository)
      : super(const DrugInteractionCheckState());

  Future<void> checkInteractions(List<Medication> medications) async {
    if (state.isChecking) return;

    state = state.copyWith(isChecking: true, error: null);

    try {
      final result = await _repository.checkDrugInteractions(
        medications: medications,
      );

      state = state.copyWith(
        result: result,
        isChecking: false,
      );
    } catch (e) {
      state = state.copyWith(
        isChecking: false,
        error: e.toString(),
      );
    }
  }

  void clear() {
    state = const DrugInteractionCheckState();
  }
}

// ============================================
// PROVIDERS
// ============================================

/// Provider for patient health analysis
final healthAnalysisProvider = StateNotifierProvider.family<
    HealthAnalysisNotifier, HealthAnalysisState, String>(
  (ref, patientId) {
    final repository = ref.watch(healthAnalysisRepositoryProvider);
    return HealthAnalysisNotifier(repository, patientId);
  },
);

/// Provider for document scanning
final documentScanProvider =
    StateNotifierProvider<DocumentScanNotifier, DocumentScanState>(
  (ref) {
    final repository = ref.watch(healthAnalysisRepositoryProvider);
    return DocumentScanNotifier(repository);
  },
);

/// Provider for drug interaction checking
final drugInteractionProvider =
    StateNotifierProvider<DrugInteractionNotifier, DrugInteractionCheckState>(
  (ref) {
    final repository = ref.watch(healthAnalysisRepositoryProvider);
    return DrugInteractionNotifier(repository);
  },
);

/// Provider for health alerts only
final healthAlertsProvider = FutureProvider.family<List<HealthAlert>, String>(
  (ref, patientId) async {
    final repository = ref.watch(healthAnalysisRepositoryProvider);
    return repository.getHealthAlerts(patientId);
  },
);

/// Provider for specialist recommendations
final specialistRecommendationsProvider = FutureProvider.family<
    List<SpecialistRecommendation>, SpecialistRecommendationParams>(
  (ref, params) async {
    final repository = ref.watch(healthAnalysisRepositoryProvider);
    return repository.getSpecialistRecommendations(
      conditions: params.conditions,
      alerts: params.alerts,
    );
  },
);

/// Provider for test recommendations
final testRecommendationsProvider =
    FutureProvider.family<List<TestRecommendation>, TestRecommendationParams>(
  (ref, params) async {
    final repository = ref.watch(healthAnalysisRepositoryProvider);
    return repository.getRecommendedTests(
      conditions: params.conditions,
      recentLabResults: params.recentLabResults,
    );
  },
);

// ============================================
// PARAMETER CLASSES
// ============================================

class SpecialistRecommendationParams {
  final List<String> conditions;
  final List<HealthAlert>? alerts;

  SpecialistRecommendationParams({
    required this.conditions,
    this.alerts,
  });
}

class TestRecommendationParams {
  final List<String> conditions;
  final List<LabResult>? recentLabResults;

  TestRecommendationParams({
    required this.conditions,
    this.recentLabResults,
  });
}
