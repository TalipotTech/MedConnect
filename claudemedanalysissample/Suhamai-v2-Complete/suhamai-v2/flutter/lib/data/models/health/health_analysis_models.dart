import 'package:flutter/material.dart';

// ============================================
// HEALTH ANALYSIS MODELS
// ============================================

class PatientHealthAnalysis {
  final String patientId;
  final DateTime analyzedAt;
  final String summary;
  final List<String> conditions;
  final List<Medication> currentMedications;
  final List<HealthAlert> alerts;
  final HealthRecommendations recommendations;
  final List<DrugInteraction> drugInteractions;

  PatientHealthAnalysis({
    required this.patientId,
    required this.analyzedAt,
    required this.summary,
    required this.conditions,
    required this.currentMedications,
    required this.alerts,
    required this.recommendations,
    required this.drugInteractions,
  });

  factory PatientHealthAnalysis.fromJson(Map<String, dynamic> json) {
    return PatientHealthAnalysis(
      patientId: json['patientId'] ?? '',
      analyzedAt: DateTime.parse(json['analyzedAt'] ?? DateTime.now().toIso8601String()),
      summary: json['summary'] ?? '',
      conditions: List<String>.from(json['conditions'] ?? []),
      currentMedications: (json['currentMedications'] as List?)
          ?.map((m) => Medication.fromJson(m))
          .toList() ?? [],
      alerts: (json['alerts'] as List?)
          ?.map((a) => HealthAlert.fromJson(a))
          .toList() ?? [],
      recommendations: HealthRecommendations.fromJson(
          json['recommendations'] ?? {}),
      drugInteractions: (json['drugInteractions'] as List?)
          ?.map((i) => DrugInteraction.fromJson(i))
          .toList() ?? [],
    );
  }

  List<HealthAlert> get criticalAlerts =>
      alerts.where((a) => a.severity == AlertSeverity.critical).toList();

  List<HealthAlert> get highAlerts =>
      alerts.where((a) => a.severity == AlertSeverity.high).toList();

  bool get hasUrgentAlerts =>
      alerts.any((a) => a.severity == AlertSeverity.critical || 
                        a.severity == AlertSeverity.high);
}

// ============================================
// HEALTH ALERT
// ============================================

enum AlertSeverity { critical, high, medium, low }

enum AlertType {
  abnormalValue,
  drugInteraction,
  followUp,
  conditionWarning,
  missedMedication,
  preventiveCare,
}

class HealthAlert {
  final String id;
  final AlertType type;
  final AlertSeverity severity;
  final String title;
  final String message;
  final String? actionLabel;
  final String? actionRoute;
  final String? relatedCondition;
  final double? confidence;
  final DateTime createdAt;
  bool isRead;
  bool isDismissed;

  HealthAlert({
    required this.id,
    required this.type,
    required this.severity,
    required this.title,
    required this.message,
    this.actionLabel,
    this.actionRoute,
    this.relatedCondition,
    this.confidence,
    required this.createdAt,
    this.isRead = false,
    this.isDismissed = false,
  });

  factory HealthAlert.fromJson(Map<String, dynamic> json) {
    return HealthAlert(
      id: json['id'] ?? '',
      type: _parseAlertType(json['type']),
      severity: _parseAlertSeverity(json['severity']),
      title: json['title'] ?? '',
      message: json['message'] ?? '',
      actionLabel: json['actionLabel'],
      actionRoute: json['actionRoute'],
      relatedCondition: json['relatedCondition'],
      confidence: json['confidence']?.toDouble(),
      createdAt: DateTime.parse(json['createdAt'] ?? DateTime.now().toIso8601String()),
      isRead: json['isRead'] ?? false,
      isDismissed: json['isDismissed'] ?? false,
    );
  }

  static AlertType _parseAlertType(String? type) {
    switch (type) {
      case 'abnormal_value': return AlertType.abnormalValue;
      case 'drug_interaction': return AlertType.drugInteraction;
      case 'follow_up': return AlertType.followUp;
      case 'condition_warning': return AlertType.conditionWarning;
      case 'missed_medication': return AlertType.missedMedication;
      case 'preventive_care': return AlertType.preventiveCare;
      default: return AlertType.conditionWarning;
    }
  }

  static AlertSeverity _parseAlertSeverity(String? severity) {
    switch (severity) {
      case 'critical': return AlertSeverity.critical;
      case 'high': return AlertSeverity.high;
      case 'medium': return AlertSeverity.medium;
      case 'low': return AlertSeverity.low;
      default: return AlertSeverity.medium;
    }
  }

  Color get severityColor {
    switch (severity) {
      case AlertSeverity.critical: return const Color(0xFFDC2626);
      case AlertSeverity.high: return const Color(0xFFF97316);
      case AlertSeverity.medium: return const Color(0xFFEAB308);
      case AlertSeverity.low: return const Color(0xFF22C55E);
    }
  }

  IconData get typeIcon {
    switch (type) {
      case AlertType.abnormalValue: return Icons.warning_amber;
      case AlertType.drugInteraction: return Icons.medication;
      case AlertType.followUp: return Icons.event;
      case AlertType.conditionWarning: return Icons.health_and_safety;
      case AlertType.missedMedication: return Icons.alarm_off;
      case AlertType.preventiveCare: return Icons.shield;
    }
  }

  String get severityLabel {
    switch (severity) {
      case AlertSeverity.critical: return 'Critical';
      case AlertSeverity.high: return 'High';
      case AlertSeverity.medium: return 'Medium';
      case AlertSeverity.low: return 'Low';
    }
  }
}

// ============================================
// HEALTH RECOMMENDATIONS
// ============================================

class HealthRecommendations {
  final List<SpecialistRecommendation> specialists;
  final List<TestRecommendation> tests;
  final List<String> lifestyle;
  final List<String> medicationNotes;

  HealthRecommendations({
    required this.specialists,
    required this.tests,
    required this.lifestyle,
    required this.medicationNotes,
  });

  factory HealthRecommendations.fromJson(Map<String, dynamic> json) {
    return HealthRecommendations(
      specialists: (json['specialists'] as List?)
          ?.map((s) => SpecialistRecommendation.fromJson(s))
          .toList() ?? [],
      tests: (json['tests'] as List?)
          ?.map((t) => TestRecommendation.fromJson(t))
          .toList() ?? [],
      lifestyle: List<String>.from(json['lifestyle'] ?? []),
      medicationNotes: List<String>.from(json['medicationNotes'] ?? []),
    );
  }

  bool get hasRecommendations =>
      specialists.isNotEmpty || tests.isNotEmpty || lifestyle.isNotEmpty;
}

class SpecialistRecommendation {
  final String specialistType;
  final String reason;
  final String urgency; // routine, soon, urgent
  final List<String> discussionPoints;

  SpecialistRecommendation({
    required this.specialistType,
    required this.reason,
    required this.urgency,
    required this.discussionPoints,
  });

  factory SpecialistRecommendation.fromJson(Map<String, dynamic> json) {
    return SpecialistRecommendation(
      specialistType: json['specialistType'] ?? '',
      reason: json['reason'] ?? '',
      urgency: json['urgency'] ?? 'routine',
      discussionPoints: List<String>.from(json['discussionPoints'] ?? []),
    );
  }

  Color get urgencyColor {
    switch (urgency) {
      case 'urgent': return const Color(0xFFDC2626);
      case 'soon': return const Color(0xFFF97316);
      default: return const Color(0xFF22C55E);
    }
  }

  String get urgencyLabel {
    switch (urgency) {
      case 'urgent': return 'Urgent';
      case 'soon': return 'Soon';
      default: return 'Routine';
    }
  }

  IconData get specialistIcon {
    final type = specialistType.toLowerCase();
    if (type.contains('cardio')) return Icons.favorite;
    if (type.contains('endo')) return Icons.monitor_weight;
    if (type.contains('neuro')) return Icons.psychology;
    if (type.contains('derma')) return Icons.face;
    if (type.contains('gastro')) return Icons.restaurant;
    if (type.contains('pulmo')) return Icons.air;
    if (type.contains('ortho')) return Icons.accessibility;
    if (type.contains('ophthal') || type.contains('eye')) return Icons.visibility;
    if (type.contains('ent')) return Icons.hearing;
    if (type.contains('nephro') || type.contains('kidney')) return Icons.water_drop;
    return Icons.medical_services;
  }
}

class TestRecommendation {
  final String testName;
  final String reason;
  final String urgency;
  final String? frequency;
  final String? relatedCondition;

  TestRecommendation({
    required this.testName,
    required this.reason,
    required this.urgency,
    this.frequency,
    this.relatedCondition,
  });

  factory TestRecommendation.fromJson(Map<String, dynamic> json) {
    return TestRecommendation(
      testName: json['testName'] ?? '',
      reason: json['reason'] ?? '',
      urgency: json['urgency'] ?? 'routine',
      frequency: json['frequency'],
      relatedCondition: json['relatedCondition'],
    );
  }

  Color get urgencyColor {
    switch (urgency) {
      case 'urgent': return const Color(0xFFDC2626);
      case 'soon': return const Color(0xFFF97316);
      default: return const Color(0xFF22C55E);
    }
  }
}

// ============================================
// MEDICATION
// ============================================

class Medication {
  final String name;
  final String? genericName;
  final String dosage;
  final String frequency;
  final String? duration;
  final String? instructions;
  final String? prescribedBy;
  final DateTime? prescribedDate;

  Medication({
    required this.name,
    this.genericName,
    required this.dosage,
    required this.frequency,
    this.duration,
    this.instructions,
    this.prescribedBy,
    this.prescribedDate,
  });

  factory Medication.fromJson(Map<String, dynamic> json) {
    return Medication(
      name: json['name'] ?? '',
      genericName: json['genericName'],
      dosage: json['dosage'] ?? '',
      frequency: json['frequency'] ?? '',
      duration: json['duration'],
      instructions: json['instructions'],
      prescribedBy: json['prescribedBy'],
      prescribedDate: json['prescribedDate'] != null
          ? DateTime.parse(json['prescribedDate'])
          : null,
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'name': name,
      'genericName': genericName,
      'dosage': dosage,
      'frequency': frequency,
      'duration': duration,
      'instructions': instructions,
      'prescribedBy': prescribedBy,
      'prescribedDate': prescribedDate?.toIso8601String(),
    };
  }
}

// ============================================
// DRUG INTERACTION
// ============================================

class DrugInteraction {
  final String drug1;
  final String drug2;
  final String severity; // mild, moderate, severe
  final String description;
  final String? recommendation;

  DrugInteraction({
    required this.drug1,
    required this.drug2,
    required this.severity,
    required this.description,
    this.recommendation,
  });

  factory DrugInteraction.fromJson(Map<String, dynamic> json) {
    return DrugInteraction(
      drug1: json['drug1'] ?? '',
      drug2: json['drug2'] ?? '',
      severity: json['severity'] ?? 'mild',
      description: json['description'] ?? '',
      recommendation: json['recommendation'],
    );
  }

  Color get severityColor {
    switch (severity) {
      case 'severe': return const Color(0xFFDC2626);
      case 'moderate': return const Color(0xFFF97316);
      default: return const Color(0xFFEAB308);
    }
  }
}

// ============================================
// LAB RESULT
// ============================================

class LabResult {
  final String testName;
  final String value;
  final String? unit;
  final String? normalRange;
  final String status; // normal, low, high, critical
  final DateTime date;

  LabResult({
    required this.testName,
    required this.value,
    this.unit,
    this.normalRange,
    required this.status,
    required this.date,
  });

  factory LabResult.fromJson(Map<String, dynamic> json) {
    return LabResult(
      testName: json['testName'] ?? '',
      value: json['value'] ?? '',
      unit: json['unit'],
      normalRange: json['normalRange'],
      status: json['status'] ?? 'normal',
      date: DateTime.parse(json['date'] ?? DateTime.now().toIso8601String()),
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'testName': testName,
      'value': value,
      'unit': unit,
      'normalRange': normalRange,
      'status': status,
      'date': date.toIso8601String(),
    };
  }

  bool get isAbnormal => status != 'normal';

  Color get statusColor {
    switch (status) {
      case 'critical': return const Color(0xFFDC2626);
      case 'high': return const Color(0xFFF97316);
      case 'low': return const Color(0xFFEAB308);
      default: return const Color(0xFF22C55E);
    }
  }
}

// ============================================
// DOCUMENT ANALYSIS RESULT
// ============================================

class DocumentAnalysisResult {
  final String? documentId;
  final List<String> diagnoses;
  final List<Medication> medications;
  final List<LabResult> labResults;
  final List<String> keyFindings;
  final List<String> concerns;
  final String? followUpInstructions;

  DocumentAnalysisResult({
    this.documentId,
    required this.diagnoses,
    required this.medications,
    required this.labResults,
    required this.keyFindings,
    required this.concerns,
    this.followUpInstructions,
  });

  factory DocumentAnalysisResult.fromJson(Map<String, dynamic> json) {
    return DocumentAnalysisResult(
      documentId: json['documentId'],
      diagnoses: List<String>.from(json['diagnoses'] ?? []),
      medications: (json['medications'] as List?)
          ?.map((m) => Medication.fromJson(m))
          .toList() ?? [],
      labResults: (json['labResults'] as List?)
          ?.map((l) => LabResult.fromJson(l))
          .toList() ?? [],
      keyFindings: List<String>.from(json['keyFindings'] ?? []),
      concerns: List<String>.from(json['concerns'] ?? []),
      followUpInstructions: json['followUpInstructions'],
    );
  }

  bool get hasConcerns => concerns.isNotEmpty;
}
