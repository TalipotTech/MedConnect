import 'patient_model.dart';
import 'prescription_models.dart';

/// Everything known about one phone number across facilities (GET /patients/lookup?phone=).
class PatientLookupResult {
  final String phone;
  final PatientModel? patient;
  final PatientSuggestion? suggested;
  final PatientLatestVitals? latestVitals;
  final List<PatientHistoryItem> prescriptions;
  final List<PatientLabResultItem> labResults;
  final List<PatientConsultationItem> consultations;

  PatientLookupResult({
    required this.phone,
    this.patient,
    this.suggested,
    this.latestVitals,
    this.prescriptions = const [],
    this.labResults = const [],
    this.consultations = const [],
  });

  bool get hasAnyData =>
      patient != null || prescriptions.isNotEmpty || labResults.isNotEmpty || consultations.isNotEmpty;

  factory PatientLookupResult.fromJson(Map<String, dynamic> json) => PatientLookupResult(
        phone: json['phone'] as String? ?? '',
        patient: json['patient'] is Map
            ? PatientModel.fromJson(Map<String, dynamic>.from(json['patient'] as Map))
            : null,
        suggested: json['suggested'] is Map
            ? PatientSuggestion.fromJson(Map<String, dynamic>.from(json['suggested'] as Map))
            : null,
        latestVitals: json['latestVitals'] is Map
            ? PatientLatestVitals.fromJson(Map<String, dynamic>.from(json['latestVitals'] as Map))
            : null,
        prescriptions: _list(json['prescriptions'], PatientHistoryItem.fromJson),
        labResults: _list(json['labResults'], PatientLabResultItem.fromJson),
        consultations: _list(json['consultations'], PatientConsultationItem.fromJson),
      );
}

List<T> _list<T>(dynamic value, T Function(Map<String, dynamic>) fromJson) => value is List
    ? value.whereType<Map>().map((e) => fromJson(Map<String, dynamic>.from(e))).toList()
    : <T>[];

DateTime _date(dynamic value) => DateTime.tryParse(value as String? ?? '')?.toLocal() ?? DateTime(2000);

/// Demographics read from scans, used to pre-fill the patient form.
class PatientSuggestion {
  final String? fullName;
  final String? gender;
  final int? age;
  final String? ageOnDate;
  final String? estimatedDateOfBirth; // "YYYY-MM-DD"
  final String? source;

  PatientSuggestion({
    this.fullName,
    this.gender,
    this.age,
    this.ageOnDate,
    this.estimatedDateOfBirth,
    this.source,
  });

  factory PatientSuggestion.fromJson(Map<String, dynamic> json) => PatientSuggestion(
        fullName: json['fullName'] as String?,
        gender: json['gender'] as String?,
        age: (json['age'] as num?)?.toInt(),
        ageOnDate: json['ageOnDate'] as String?,
        estimatedDateOfBirth: json['estimatedDateOfBirth'] as String?,
        source: json['source'] as String?,
      );
}

class PatientLatestVitals {
  final PrescriptionVitals vitals;
  final String? visitDate;
  final DateTime scannedAt;
  final String? sourceName;

  PatientLatestVitals({required this.vitals, this.visitDate, required this.scannedAt, this.sourceName});

  factory PatientLatestVitals.fromJson(Map<String, dynamic> json) => PatientLatestVitals(
        vitals: PrescriptionVitals.fromJson(Map<String, dynamic>.from(json['vitals'] as Map? ?? {})),
        visitDate: json['visitDate'] as String?,
        scannedAt: _date(json['scannedAt']),
        sourceName: json['sourceName'] as String?,
      );
}

class PatientHistoryItem {
  final String id;

  /// "facility" (pharmacy scan), "self" (patient upload) or "doctor" (doctor scan).
  final String kind;
  final String sourceName;
  final DateTime scannedAt;
  final String? visitDate;
  final String? patientName;
  final String? doctorName;
  final String? clinicName;
  final List<String> diagnosis;
  final int medicineCount;
  final String? ocrQuality;
  final bool hasVitals;

  PatientHistoryItem({
    required this.id,
    required this.kind,
    required this.sourceName,
    required this.scannedAt,
    this.visitDate,
    this.patientName,
    this.doctorName,
    this.clinicName,
    this.diagnosis = const [],
    this.medicineCount = 0,
    this.ocrQuality,
    this.hasVitals = false,
  });

  /// The screen that opens this prescription.
  String get route => kind == 'doctor' ? '/doctor-prescription-view/$id' : '/prescription/view/$id';

  factory PatientHistoryItem.fromJson(Map<String, dynamic> json) => PatientHistoryItem(
        id: json['id'] as String,
        kind: json['kind'] as String? ?? 'facility',
        sourceName: json['sourceName'] as String? ?? '',
        scannedAt: _date(json['scannedAt']),
        visitDate: json['visitDate'] as String?,
        patientName: json['patientName'] as String?,
        doctorName: json['doctorName'] as String?,
        clinicName: json['clinicName'] as String?,
        diagnosis: (json['diagnosis'] as List?)?.map((e) => e.toString()).toList() ?? const [],
        medicineCount: (json['medicineCount'] as num?)?.toInt() ?? 0,
        ocrQuality: json['ocrQuality'] as String?,
        hasVitals: json['hasVitals'] as bool? ?? false,
      );
}

class PatientLabResultItem {
  final int id;

  /// Set when the report was added through New Consultation: tapping it opens that consultation.
  final int? consultationId;
  final String resultType;
  final DateTime testDate;
  final String? labName;

  PatientLabResultItem({
    required this.id,
    this.consultationId,
    required this.resultType,
    required this.testDate,
    this.labName,
  });

  factory PatientLabResultItem.fromJson(Map<String, dynamic> json) => PatientLabResultItem(
        id: (json['id'] as num).toInt(),
        consultationId: (json['consultationId'] as num?)?.toInt(),
        resultType: json['resultType'] as String? ?? '',
        testDate: _date(json['testDate']),
        labName: json['labName'] as String?,
      );
}

class PatientConsultationItem {
  final int id;
  final String? doctorName;
  final DateTime createdAt;
  final String? summaryTags;
  // From the document itself: who issued it and what it is.
  final String? facilityName;
  final String? documentTitle;
  final String? documentDate;

  PatientConsultationItem({
    required this.id,
    this.doctorName,
    required this.createdAt,
    this.summaryTags,
    this.facilityName,
    this.documentTitle,
    this.documentDate,
  });

  factory PatientConsultationItem.fromJson(Map<String, dynamic> json) => PatientConsultationItem(
        id: (json['id'] as num).toInt(),
        doctorName: json['doctorName'] as String?,
        createdAt: _date(json['createdAt']),
        summaryTags: json['summaryTags'] as String?,
        facilityName: json['facilityName'] as String?,
        documentTitle: json['documentTitle'] as String?,
        documentDate: json['documentDate'] as String?,
      );
}
