import 'dart:async';
import 'package:flutter_riverpod/flutter_riverpod.dart';

/// Health Alert Model - AI-generated health alerts based on document analysis
class HealthAlert {
  final String id;
  final String title;
  final String message;
  final AlertSeverity severity;
  final AlertType type;
  final String? actionText;
  final String? actionRoute;
  final Map<String, dynamic>? actionParams;
  final DateTime createdAt;
  final bool isRead;
  final bool isDismissed;
  final List<String>? relatedDocumentIds;
  final Map<String, dynamic>? analysisData;

  HealthAlert({
    required this.id,
    required this.title,
    required this.message,
    required this.severity,
    required this.type,
    this.actionText,
    this.actionRoute,
    this.actionParams,
    required this.createdAt,
    this.isRead = false,
    this.isDismissed = false,
    this.relatedDocumentIds,
    this.analysisData,
  });

  factory HealthAlert.fromJson(Map<String, dynamic> json) {
    return HealthAlert(
      id: json['id'] as String,
      title: json['title'] as String,
      message: json['message'] as String,
      severity: AlertSeverity.fromString(json['severity'] as String),
      type: AlertType.fromString(json['type'] as String),
      actionText: json['actionText'] as String?,
      actionRoute: json['actionRoute'] as String?,
      actionParams: json['actionParams'] as Map<String, dynamic>?,
      createdAt: DateTime.parse(json['createdAt'] as String),
      isRead: json['isRead'] as bool? ?? false,
      isDismissed: json['isDismissed'] as bool? ?? false,
      relatedDocumentIds: (json['relatedDocumentIds'] as List<dynamic>?)?.cast<String>(),
      analysisData: json['analysisData'] as Map<String, dynamic>?,
    );
  }

  HealthAlert copyWith({
    bool? isRead,
    bool? isDismissed,
  }) {
    return HealthAlert(
      id: id,
      title: title,
      message: message,
      severity: severity,
      type: type,
      actionText: actionText,
      actionRoute: actionRoute,
      actionParams: actionParams,
      createdAt: createdAt,
      isRead: isRead ?? this.isRead,
      isDismissed: isDismissed ?? this.isDismissed,
      relatedDocumentIds: relatedDocumentIds,
      analysisData: analysisData,
    );
  }
}

/// Alert Severity
enum AlertSeverity {
  info,
  warning,
  critical;

  static AlertSeverity fromString(String value) {
    switch (value.toLowerCase()) {
      case 'critical':
        return AlertSeverity.critical;
      case 'warning':
        return AlertSeverity.warning;
      default:
        return AlertSeverity.info;
    }
  }

  String get displayName {
    switch (this) {
      case AlertSeverity.critical:
        return 'Critical';
      case AlertSeverity.warning:
        return 'Warning';
      case AlertSeverity.info:
        return 'Info';
    }
  }
}

/// Alert Type
enum AlertType {
  consultation,     // Suggest consulting a doctor
  medication,       // Medication reminder or warning
  labTest,          // Lab test recommendation
  followUp,         // Follow-up reminder
  lifestyle,        // Lifestyle recommendation
  emergency,        // Emergency alert
  general;          // General health tip

  static AlertType fromString(String value) {
    switch (value.toLowerCase()) {
      case 'consultation':
        return AlertType.consultation;
      case 'medication':
        return AlertType.medication;
      case 'labtest':
      case 'lab_test':
        return AlertType.labTest;
      case 'followup':
      case 'follow_up':
        return AlertType.followUp;
      case 'lifestyle':
        return AlertType.lifestyle;
      case 'emergency':
        return AlertType.emergency;
      default:
        return AlertType.general;
    }
  }

  String get icon {
    switch (this) {
      case AlertType.consultation:
        return '👨‍⚕️';
      case AlertType.medication:
        return '💊';
      case AlertType.labTest:
        return '🔬';
      case AlertType.followUp:
        return '📅';
      case AlertType.lifestyle:
        return '🏃';
      case AlertType.emergency:
        return '🚨';
      case AlertType.general:
        return 'ℹ️';
    }
  }
}

/// Medical Document Model
class MedicalDocument {
  final String id;
  final String fileName;
  final DocumentType type;
  final String url;
  final String? thumbnailUrl;
  final DateTime uploadedAt;
  final bool isAnalyzed;
  final DocumentAnalysis? analysis;
  final Map<String, dynamic>? metadata;

  MedicalDocument({
    required this.id,
    required this.fileName,
    required this.type,
    required this.url,
    this.thumbnailUrl,
    required this.uploadedAt,
    this.isAnalyzed = false,
    this.analysis,
    this.metadata,
  });

  factory MedicalDocument.fromJson(Map<String, dynamic> json) {
    return MedicalDocument(
      id: json['id'] as String,
      fileName: json['fileName'] as String,
      type: DocumentType.fromString(json['type'] as String),
      url: json['url'] as String,
      thumbnailUrl: json['thumbnailUrl'] as String?,
      uploadedAt: DateTime.parse(json['uploadedAt'] as String),
      isAnalyzed: json['isAnalyzed'] as bool? ?? false,
      analysis: json['analysis'] != null 
          ? DocumentAnalysis.fromJson(json['analysis'] as Map<String, dynamic>)
          : null,
      metadata: json['metadata'] as Map<String, dynamic>?,
    );
  }
}

/// Document Type
enum DocumentType {
  prescription,
  labReport,
  xray,
  mri,
  ctScan,
  ecg,
  discharge,
  vaccination,
  insurance,
  other;

  static DocumentType fromString(String value) {
    switch (value.toLowerCase()) {
      case 'prescription':
        return DocumentType.prescription;
      case 'lab_report':
      case 'labreport':
        return DocumentType.labReport;
      case 'xray':
      case 'x-ray':
        return DocumentType.xray;
      case 'mri':
        return DocumentType.mri;
      case 'ct_scan':
      case 'ctscan':
        return DocumentType.ctScan;
      case 'ecg':
        return DocumentType.ecg;
      case 'discharge':
        return DocumentType.discharge;
      case 'vaccination':
        return DocumentType.vaccination;
      case 'insurance':
        return DocumentType.insurance;
      default:
        return DocumentType.other;
    }
  }

  String get displayName {
    switch (this) {
      case DocumentType.prescription:
        return 'Prescription';
      case DocumentType.labReport:
        return 'Lab Report';
      case DocumentType.xray:
        return 'X-Ray';
      case DocumentType.mri:
        return 'MRI';
      case DocumentType.ctScan:
        return 'CT Scan';
      case DocumentType.ecg:
        return 'ECG';
      case DocumentType.discharge:
        return 'Discharge Summary';
      case DocumentType.vaccination:
        return 'Vaccination Record';
      case DocumentType.insurance:
        return 'Insurance Document';
      case DocumentType.other:
        return 'Other';
    }
  }

  String get icon {
    switch (this) {
      case DocumentType.prescription:
        return '📋';
      case DocumentType.labReport:
        return '🔬';
      case DocumentType.xray:
        return '🩻';
      case DocumentType.mri:
      case DocumentType.ctScan:
        return '🧠';
      case DocumentType.ecg:
        return '💓';
      case DocumentType.discharge:
        return '🏥';
      case DocumentType.vaccination:
        return '💉';
      case DocumentType.insurance:
        return '📄';
      case DocumentType.other:
        return '📁';
    }
  }
}

/// Document Analysis Result
class DocumentAnalysis {
  final String documentId;
  final DateTime analyzedAt;
  final double confidence;
  final String summary;
  final List<String>? findings;
  final List<String>? recommendations;
  final List<HealthAlert>? alerts;
  final Map<String, dynamic>? extractedData;

  DocumentAnalysis({
    required this.documentId,
    required this.analyzedAt,
    required this.confidence,
    required this.summary,
    this.findings,
    this.recommendations,
    this.alerts,
    this.extractedData,
  });

  factory DocumentAnalysis.fromJson(Map<String, dynamic> json) {
    return DocumentAnalysis(
      documentId: json['documentId'] as String,
      analyzedAt: DateTime.parse(json['analyzedAt'] as String),
      confidence: (json['confidence'] as num).toDouble(),
      summary: json['summary'] as String,
      findings: (json['findings'] as List<dynamic>?)?.cast<String>(),
      recommendations: (json['recommendations'] as List<dynamic>?)?.cast<String>(),
      alerts: (json['alerts'] as List<dynamic>?)
          ?.map((a) => HealthAlert.fromJson(a as Map<String, dynamic>))
          .toList(),
      extractedData: json['extractedData'] as Map<String, dynamic>?,
    );
  }
}

/// AI Health Service
class AiHealthService {
  /// Analyze a medical document
  Future<DocumentAnalysis> analyzeDocument(MedicalDocument document) async {
    // TODO: Call backend API for AI analysis
    await Future.delayed(const Duration(seconds: 2));
    
    // Mock response
    return DocumentAnalysis(
      documentId: document.id,
      analyzedAt: DateTime.now(),
      confidence: 0.92,
      summary: 'Document analyzed successfully',
      findings: ['Blood pressure slightly elevated', 'Cholesterol within normal range'],
      recommendations: ['Consider lifestyle changes', 'Schedule follow-up in 3 months'],
      alerts: [
        HealthAlert(
          id: 'alert_${DateTime.now().millisecondsSinceEpoch}',
          title: 'Elevated Blood Pressure',
          message: 'Your recent readings suggest slightly elevated blood pressure. Consider consulting a cardiologist.',
          severity: AlertSeverity.warning,
          type: AlertType.consultation,
          actionText: 'Find Cardiologist',
          actionRoute: '/search',
          actionParams: {'specialty': 'Cardiology'},
          createdAt: DateTime.now(),
          relatedDocumentIds: [document.id],
        ),
      ],
    );
  }

  /// Get health insights from all documents
  Future<List<HealthAlert>> getHealthInsights(List<MedicalDocument> documents) async {
    // TODO: Call backend API for comprehensive analysis
    await Future.delayed(const Duration(seconds: 1));
    
    // Mock insights
    return [
      HealthAlert(
        id: 'insight_1',
        title: 'Medication Reminder',
        message: 'Based on your prescription from Dec 20, you should continue taking Metformin for 2 more weeks.',
        severity: AlertSeverity.info,
        type: AlertType.medication,
        actionText: 'View Prescription',
        actionRoute: '/prescription/123',
        createdAt: DateTime.now(),
      ),
    ];
  }

  /// Check for drug interactions
  Future<List<HealthAlert>> checkDrugInteractions(List<String> medications) async {
    // TODO: Call backend API for interaction check
    await Future.delayed(const Duration(milliseconds: 500));
    return [];
  }
}

// ============================================
// HEALTH ALERTS STATE
// ============================================

class HealthAlertsState {
  final List<HealthAlert> alerts;
  final bool isLoading;
  final String? error;

  const HealthAlertsState({
    this.alerts = const [],
    this.isLoading = false,
    this.error,
  });

  HealthAlertsState copyWith({
    List<HealthAlert>? alerts,
    bool? isLoading,
    String? error,
  }) {
    return HealthAlertsState(
      alerts: alerts ?? this.alerts,
      isLoading: isLoading ?? this.isLoading,
      error: error,
    );
  }

  List<HealthAlert> get activeAlerts => 
      alerts.where((a) => !a.isDismissed).toList();

  List<HealthAlert> get criticalAlerts =>
      activeAlerts.where((a) => a.severity == AlertSeverity.critical).toList();

  int get unreadCount => alerts.where((a) => !a.isRead && !a.isDismissed).length;
}

class HealthAlertsNotifier extends StateNotifier<HealthAlertsState> {
  final AiHealthService _aiService;

  HealthAlertsNotifier(this._aiService) : super(const HealthAlertsState()) {
    loadAlerts();
  }

  Future<void> loadAlerts() async {
    state = state.copyWith(isLoading: true, error: null);
    
    try {
      // TODO: Fetch alerts from API
      await Future.delayed(const Duration(seconds: 1));
      
      // Mock alerts
      final alerts = [
        HealthAlert(
          id: '1',
          title: 'Schedule Follow-up',
          message: 'Your diabetes checkup is due. Based on your last visit, Dr. Patel recommended a follow-up within 3 months.',
          severity: AlertSeverity.warning,
          type: AlertType.followUp,
          actionText: 'Book Appointment',
          actionRoute: '/book-appointment/dr-patel',
          createdAt: DateTime.now().subtract(const Duration(hours: 2)),
        ),
        HealthAlert(
          id: '2',
          title: 'Medication Running Low',
          message: 'Based on your prescription, your Metformin supply should be running low. Consider ordering a refill.',
          severity: AlertSeverity.info,
          type: AlertType.medication,
          actionText: 'Find Pharmacy',
          actionRoute: '/search',
          actionParams: {'type': 'pharmacy'},
          createdAt: DateTime.now().subtract(const Duration(days: 1)),
        ),
      ];
      
      state = state.copyWith(
        alerts: alerts,
        isLoading: false,
      );
    } catch (e) {
      state = state.copyWith(
        isLoading: false,
        error: e.toString(),
      );
    }
  }

  void markAsRead(String alertId) {
    final updatedAlerts = state.alerts.map((a) {
      if (a.id == alertId) {
        return a.copyWith(isRead: true);
      }
      return a;
    }).toList();
    
    state = state.copyWith(alerts: updatedAlerts);
  }

  void dismissAlert(String alertId) {
    final updatedAlerts = state.alerts.map((a) {
      if (a.id == alertId) {
        return a.copyWith(isDismissed: true);
      }
      return a;
    }).toList();
    
    state = state.copyWith(alerts: updatedAlerts);
  }

  Future<void> analyzeDocument(MedicalDocument document) async {
    state = state.copyWith(isLoading: true);
    
    try {
      final analysis = await _aiService.analyzeDocument(document);
      
      if (analysis.alerts != null && analysis.alerts!.isNotEmpty) {
        state = state.copyWith(
          alerts: [...analysis.alerts!, ...state.alerts],
          isLoading: false,
        );
      } else {
        state = state.copyWith(isLoading: false);
      }
    } catch (e) {
      state = state.copyWith(
        isLoading: false,
        error: e.toString(),
      );
    }
  }
}

// ============================================
// PROVIDERS
// ============================================

final aiHealthServiceProvider = Provider<AiHealthService>((ref) {
  return AiHealthService();
});

final healthAlertsProvider = StateNotifierProvider<HealthAlertsNotifier, HealthAlertsState>((ref) {
  final service = ref.watch(aiHealthServiceProvider);
  return HealthAlertsNotifier(service);
});

final activeAlertsProvider = Provider<List<HealthAlert>>((ref) {
  return ref.watch(healthAlertsProvider).activeAlerts;
});

final unreadAlertsCountProvider = Provider<int>((ref) {
  return ref.watch(healthAlertsProvider).unreadCount;
});
