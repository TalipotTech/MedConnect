import 'package:json_annotation/json_annotation.dart';

part 'prescription_models.g.dart';

// ============================================================================
// REQUEST/RESPONSE MODELS
// ============================================================================

@JsonSerializable()
class ScanPrescriptionResponse {
  final int prescriptionId;
  final String mongoDocumentId;
  final String imageUrl;
  final int medicineCount;
  final double ocrConfidence;

  ScanPrescriptionResponse({
    required this.prescriptionId,
    required this.mongoDocumentId,
    required this.imageUrl,
    required this.medicineCount,
    required this.ocrConfidence,
  });

  factory ScanPrescriptionResponse.fromJson(Map<String, dynamic> json) =>
      _$ScanPrescriptionResponseFromJson(json);
  Map<String, dynamic> toJson() => _$ScanPrescriptionResponseToJson(this);
}

@JsonSerializable()
class PrescriptionDetailResponse {
  final String id;
  final int? prescriptionId;
  final String imageUrl;
  final OcrDataResponse ocrData;
  final List<MedicineDetail> medicines;
  final String status;
  final String createdAt;
  
  // Patient-side prescription sharing fields (optional)
  final String? sharedWithPharmacy;
  final String? sharedAt;
  final bool? deliveryRequested;
  final String? deliveryAddress;

  PrescriptionDetailResponse({
    required this.id,
    this.prescriptionId,
    required this.imageUrl,
    required this.ocrData,
    required this.medicines,
    required this.status,
    required this.createdAt,
    this.sharedWithPharmacy,
    this.sharedAt,
    this.deliveryRequested,
    this.deliveryAddress,
  });

  // Helper getters for backward compatibility
  String get patientName => ocrData.patientName ?? 'Unknown';
  String get doctorName => ocrData.doctorName ?? 'Unknown';
  String? get consultationDate => ocrData.prescriptionDate;
  
  // Map to extractedData format
  PrescriptionExtractedData get extractedData => PrescriptionExtractedData(
    patientName: ocrData.patientName,
    doctorName: ocrData.doctorName,
    date: ocrData.prescriptionDate,
    medicines: medicines.map((m) => Medicine(
      drugName: m.genericName,  // Generic name
      brandName: m.name,        // Brand name (display name)
      strength: m.dosage,
      frequency: m.frequency,
      duration: m.duration,
      instructions: m.instructions,
    )).toList(),
    additionalInstructions: null,
    dietAdvice: null,
    followUpInstructions: null,
  );

  factory PrescriptionDetailResponse.fromJson(Map<String, dynamic> json) =>
      _$PrescriptionDetailResponseFromJson(json);
  Map<String, dynamic> toJson() => _$PrescriptionDetailResponseToJson(this);
}

@JsonSerializable()
class OcrDataResponse {
  final String? doctorName;
  final String? patientName;
  final String? patientAge;
  final String? patientGender;
  final String? prescriptionDate;
  final String? diagnosis;
  final double? confidence;
  
  // Enhanced OCR fields
  @JsonKey(name: 'document_type')
  final String? documentType;
  
  @JsonKey(name: 'doctor_info')
  final DoctorInfo? doctorInfo;
  
  @JsonKey(name: 'patient_info')
  final PatientInfo? patientInfo;
  
  @JsonKey(name: 'vitals')
  final PrescriptionVitals? vitals;
  
  @JsonKey(name: 'diagnosis_list')
  final List<String>? diagnosisList;
  
  @JsonKey(name: 'lab_tests_requested')
  final List<String>? labTestsRequested;
  
  @JsonKey(name: 'confidence_notes')
  final String? confidenceNotes;
  
  @JsonKey(name: 'ocr_quality')
  final String? ocrQuality;
  
  @JsonKey(name: 'hospital_name')
  final String? hospitalName;
  
  @JsonKey(name: 'department')
  final String? department;

  @JsonKey(name: 'refinement_history')
  final List<Map<String, dynamic>>? refinementHistory;

  OcrDataResponse({
    this.doctorName,
    this.patientName,
    this.patientAge,
    this.patientGender,
    this.prescriptionDate,
    this.diagnosis,
    this.confidence,
    this.documentType,
    this.doctorInfo,
    this.patientInfo,
    this.vitals,
    this.diagnosisList,
    this.labTestsRequested,
    this.confidenceNotes,
    this.ocrQuality,
    this.hospitalName,
    this.department,
    this.refinementHistory,
  });

  factory OcrDataResponse.fromJson(Map<String, dynamic> json) =>
      _$OcrDataResponseFromJson(json);
  Map<String, dynamic> toJson() => _$OcrDataResponseToJson(this);
}

@JsonSerializable()
class DoctorInfo {
  final String? name;
  @JsonKey(name: 'hospital_name')
  final String? hospitalName;
  final String? department;
  @JsonKey(name: 'signature_legible')
  final bool? signatureLegible;

  DoctorInfo({
    this.name,
    this.hospitalName,
    this.department,
    this.signatureLegible,
  });

  factory DoctorInfo.fromJson(Map<String, dynamic> json) =>
      _$DoctorInfoFromJson(json);
  Map<String, dynamic> toJson() => _$DoctorInfoToJson(this);
}

/// Vitals written on the prescription (e.g. "BP-140/90"), as plain values without units.
@JsonSerializable()
class PrescriptionVitals {
  @JsonKey(name: 'blood_pressure')
  final String? bloodPressure;
  final String? pulse;
  final String? temperature;
  final String? weight;
  final String? spo2;

  PrescriptionVitals({
    this.bloodPressure,
    this.pulse,
    this.temperature,
    this.weight,
    this.spo2,
  });

  /// Display rows (label, value) for the vitals that were read.
  List<MapEntry<String, String>> get entries => [
        if (bloodPressure != null) MapEntry('BP', '$bloodPressure mmHg'),
        if (pulse != null) MapEntry('Pulse', '$pulse /min'),
        if (temperature != null) MapEntry('Temperature', temperature!),
        if (weight != null) MapEntry('Weight', '$weight kg'),
        if (spo2 != null) MapEntry('SpO2', '$spo2 %'),
      ];

  factory PrescriptionVitals.fromJson(Map<String, dynamic> json) =>
      _$PrescriptionVitalsFromJson(json);
  Map<String, dynamic> toJson() => _$PrescriptionVitalsToJson(this);
}

@JsonSerializable()
class PatientInfo {
  final String? name;
  final String? age;
  final String? gender;
  @JsonKey(name: 'date_of_visit')
  final String? dateOfVisit;

  PatientInfo({
    this.name,
    this.age,
    this.gender,
    this.dateOfVisit,
  });

  factory PatientInfo.fromJson(Map<String, dynamic> json) =>
      _$PatientInfoFromJson(json);
  Map<String, dynamic> toJson() => _$PatientInfoToJson(this);
}

@JsonSerializable()
class MedicineDetail {
  final String name;
  final String? genericName;
  final String? dosage;
  final String? frequency;
  final String? duration;
  final String? instructions;
  final String? timing;
  final bool? aiEnriched;

  MedicineDetail({
    required this.name,
    this.genericName,
    this.dosage,
    this.frequency,
    this.duration,
    this.instructions,
    this.timing,
    this.aiEnriched,
  });

  factory MedicineDetail.fromJson(Map<String, dynamic> json) =>
      _$MedicineDetailFromJson(json);
  Map<String, dynamic> toJson() => _$MedicineDetailToJson(this);
}

@JsonSerializable()
class PrescriptionSummary {
  final String id;  // MongoDB ObjectId
  final String doctorName;
  final String? consultationDate;
  final String status;
  final int medicineCount;
  final String? pharmacyName;

  PrescriptionSummary({
    required this.id,
    required this.doctorName,
    this.consultationDate,
    required this.status,
    required this.medicineCount,
    this.pharmacyName,
  });

  factory PrescriptionSummary.fromJson(Map<String, dynamic> json) =>
      _$PrescriptionSummaryFromJson(json);
  Map<String, dynamic> toJson() => _$PrescriptionSummaryToJson(this);
}

@JsonSerializable()
class SharePrescriptionRequest {
  final int prescriptionId;
  final int pharmacyId;
  final String deliveryAddress;

  SharePrescriptionRequest({
    required this.prescriptionId,
    required this.pharmacyId,
    required this.deliveryAddress,
  });

  factory SharePrescriptionRequest.fromJson(Map<String, dynamic> json) =>
      _$SharePrescriptionRequestFromJson(json);
  Map<String, dynamic> toJson() => _$SharePrescriptionRequestToJson(this);
}

@JsonSerializable()
class SharePrescriptionResponse {
  final bool success;
  final String pharmacyName;
  final String sharedAt;
  final bool deliveryRequested;

  SharePrescriptionResponse({
    required this.success,
    required this.pharmacyName,
    required this.sharedAt,
    required this.deliveryRequested,
  });

  factory SharePrescriptionResponse.fromJson(Map<String, dynamic> json) =>
      _$SharePrescriptionResponseFromJson(json);
  Map<String, dynamic> toJson() => _$SharePrescriptionResponseToJson(this);
}

// Provider prescription list item (for pharmacy view)
@JsonSerializable()
class ProviderPrescriptionListItem {
  final String id;
  final String patientName;
  final String? patientPhone;
  final String? doctorName;
  final String? clinicName;
  final DateTime? prescriptionDate;
  final int medicineCount;
  final String status;
  final DateTime receivedAt;
  /// Gemini's own read-quality label ("High", "Good", "Fair", "Poor").
  final String? ocrQuality;
  /// Medicines + diagnoses + lab tests read from this scan.
  final int detailsFound;
  /// How many scans of this same prescription exist (1 = only this one).
  final int scanCount;

  ProviderPrescriptionListItem({
    required this.id,
    required this.patientName,
    this.patientPhone,
    this.doctorName,
    this.clinicName,
    this.prescriptionDate,
    required this.medicineCount,
    required this.status,
    required this.receivedAt,
    this.ocrQuality,
    this.detailsFound = 0,
    this.scanCount = 1,
  });

  factory ProviderPrescriptionListItem.fromJson(Map<String, dynamic> json) =>
      _$ProviderPrescriptionListItemFromJson(json);
  Map<String, dynamic> toJson() => _$ProviderPrescriptionListItemToJson(this);
}

/// One scan of a prescription with markers of how well it was read
/// (GET /v1/prescription-scans/{id}/rescans).
class ScanQualitySummary {
  final String id;
  final DateTime scannedAt;
  final String status;
  final String? ocrQuality;
  final int medicineCount;
  final int diagnosisCount;
  final int labTestCount;
  final int detailsFound;
  final bool mostDetails;

  ScanQualitySummary({
    required this.id,
    required this.scannedAt,
    required this.status,
    this.ocrQuality,
    this.medicineCount = 0,
    this.diagnosisCount = 0,
    this.labTestCount = 0,
    this.detailsFound = 0,
    this.mostDetails = false,
  });

  factory ScanQualitySummary.fromJson(Map<String, dynamic> json) => ScanQualitySummary(
        id: json['id'] as String,
        scannedAt: DateTime.parse(json['scannedAt'] as String).toLocal(),
        status: json['status'] as String? ?? '',
        ocrQuality: json['ocrQuality'] as String?,
        medicineCount: (json['medicineCount'] as num?)?.toInt() ?? 0,
        diagnosisCount: (json['diagnosisCount'] as num?)?.toInt() ?? 0,
        labTestCount: (json['labTestCount'] as num?)?.toInt() ?? 0,
        detailsFound: (json['detailsFound'] as num?)?.toInt() ?? 0,
        mostDetails: json['mostDetails'] as bool? ?? false,
      );
}

// ============================================================================
// EXTRACTED DATA MODELS
// ============================================================================

@JsonSerializable()
class PrescriptionExtractedData {
  final String? patientName;
  final String? doctorName;
  final String? date;
  final List<Medicine> medicines;
  final String? additionalInstructions;
  final String? dietAdvice;
  final String? followUpInstructions;

  PrescriptionExtractedData({
    this.patientName,
    this.doctorName,
    this.date,
    required this.medicines,
    this.additionalInstructions,
    this.dietAdvice,
    this.followUpInstructions,
  });

  factory PrescriptionExtractedData.fromJson(Map<String, dynamic> json) =>
      _$PrescriptionExtractedDataFromJson(json);
  Map<String, dynamic> toJson() => _$PrescriptionExtractedDataToJson(this);
}

@JsonSerializable()
class Medicine {
  @JsonKey(name: 'drug_name')
  final String? drugName;
  @JsonKey(name: 'brand_name')
  final String? brandName;
  final String? strength;
  final String? frequency;
  final String? duration;
  final String? instructions;
  final String? timing;
  final String? route;
  final String? form;
  final String? quantity;

  Medicine({
    this.drugName,
    this.brandName,
    this.strength,
    this.frequency,
    this.duration,
    this.instructions,
    this.timing,
    this.route,
    this.form,
    this.quantity,
  });

  // Computed property for name - prefer brand name, fallback to generic
  String get name => brandName ?? drugName ?? 'Unknown';

  factory Medicine.fromJson(Map<String, dynamic> json) =>
      _$MedicineFromJson(json);
  Map<String, dynamic> toJson() => _$MedicineToJson(this);
}
