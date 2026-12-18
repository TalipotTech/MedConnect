// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'prescription_models.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

ScanPrescriptionResponse _$ScanPrescriptionResponseFromJson(
        Map<String, dynamic> json) =>
    ScanPrescriptionResponse(
      prescriptionId: (json['prescriptionId'] as num).toInt(),
      mongoDocumentId: json['mongoDocumentId'] as String,
      imageUrl: json['imageUrl'] as String,
      medicineCount: (json['medicineCount'] as num).toInt(),
      ocrConfidence: (json['ocrConfidence'] as num).toDouble(),
    );

Map<String, dynamic> _$ScanPrescriptionResponseToJson(
        ScanPrescriptionResponse instance) =>
    <String, dynamic>{
      'prescriptionId': instance.prescriptionId,
      'mongoDocumentId': instance.mongoDocumentId,
      'imageUrl': instance.imageUrl,
      'medicineCount': instance.medicineCount,
      'ocrConfidence': instance.ocrConfidence,
    };

PrescriptionDetailResponse _$PrescriptionDetailResponseFromJson(
        Map<String, dynamic> json) =>
    PrescriptionDetailResponse(
      id: json['id'] as String,
      prescriptionId: (json['prescriptionId'] as num?)?.toInt(),
      imageUrl: json['imageUrl'] as String,
      ocrData:
          OcrDataResponse.fromJson(json['ocrData'] as Map<String, dynamic>),
      medicines: (json['medicines'] as List<dynamic>)
          .map((e) => MedicineDetail.fromJson(e as Map<String, dynamic>))
          .toList(),
      status: json['status'] as String,
      createdAt: json['createdAt'] as String,
      sharedWithPharmacy: json['sharedWithPharmacy'] as String?,
      sharedAt: json['sharedAt'] as String?,
      deliveryRequested: json['deliveryRequested'] as bool?,
      deliveryAddress: json['deliveryAddress'] as String?,
    );

Map<String, dynamic> _$PrescriptionDetailResponseToJson(
        PrescriptionDetailResponse instance) =>
    <String, dynamic>{
      'id': instance.id,
      'prescriptionId': instance.prescriptionId,
      'imageUrl': instance.imageUrl,
      'ocrData': instance.ocrData,
      'medicines': instance.medicines,
      'status': instance.status,
      'createdAt': instance.createdAt,
      'sharedWithPharmacy': instance.sharedWithPharmacy,
      'sharedAt': instance.sharedAt,
      'deliveryRequested': instance.deliveryRequested,
      'deliveryAddress': instance.deliveryAddress,
    };

OcrDataResponse _$OcrDataResponseFromJson(Map<String, dynamic> json) =>
    OcrDataResponse(
      doctorName: json['doctorName'] as String?,
      patientName: json['patientName'] as String?,
      patientAge: json['patientAge'] as String?,
      patientGender: json['patientGender'] as String?,
      prescriptionDate: json['prescriptionDate'] as String?,
      diagnosis: json['diagnosis'] as String?,
      confidence: (json['confidence'] as num?)?.toDouble(),
      documentType: json['document_type'] as String?,
      doctorInfo: json['doctor_info'] == null
          ? null
          : DoctorInfo.fromJson(json['doctor_info'] as Map<String, dynamic>),
      patientInfo: json['patient_info'] == null
          ? null
          : PatientInfo.fromJson(json['patient_info'] as Map<String, dynamic>),
      vitals: json['vitals'] == null
          ? null
          : PrescriptionVitals.fromJson(json['vitals'] as Map<String, dynamic>),
      diagnosisList: (json['diagnosis_list'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      labTestsRequested: (json['lab_tests_requested'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      confidenceNotes: json['confidence_notes'] as String?,
      ocrQuality: json['ocr_quality'] as String?,
      hospitalName: json['hospital_name'] as String?,
      department: json['department'] as String?,
      refinementHistory: (json['refinement_history'] as List<dynamic>?)
          ?.map((e) => e as Map<String, dynamic>)
          .toList(),
    );

Map<String, dynamic> _$OcrDataResponseToJson(OcrDataResponse instance) =>
    <String, dynamic>{
      'doctorName': instance.doctorName,
      'patientName': instance.patientName,
      'patientAge': instance.patientAge,
      'patientGender': instance.patientGender,
      'prescriptionDate': instance.prescriptionDate,
      'diagnosis': instance.diagnosis,
      'confidence': instance.confidence,
      'document_type': instance.documentType,
      'doctor_info': instance.doctorInfo,
      'patient_info': instance.patientInfo,
      'vitals': instance.vitals,
      'diagnosis_list': instance.diagnosisList,
      'lab_tests_requested': instance.labTestsRequested,
      'confidence_notes': instance.confidenceNotes,
      'ocr_quality': instance.ocrQuality,
      'hospital_name': instance.hospitalName,
      'department': instance.department,
      'refinement_history': instance.refinementHistory,
    };

DoctorInfo _$DoctorInfoFromJson(Map<String, dynamic> json) => DoctorInfo(
      name: json['name'] as String?,
      hospitalName: json['hospital_name'] as String?,
      department: json['department'] as String?,
      signatureLegible: json['signature_legible'] as bool?,
    );

Map<String, dynamic> _$DoctorInfoToJson(DoctorInfo instance) =>
    <String, dynamic>{
      'name': instance.name,
      'hospital_name': instance.hospitalName,
      'department': instance.department,
      'signature_legible': instance.signatureLegible,
    };

PrescriptionVitals _$PrescriptionVitalsFromJson(Map<String, dynamic> json) =>
    PrescriptionVitals(
      bloodPressure: json['blood_pressure'] as String?,
      pulse: json['pulse'] as String?,
      temperature: json['temperature'] as String?,
      weight: json['weight'] as String?,
      spo2: json['spo2'] as String?,
    );

Map<String, dynamic> _$PrescriptionVitalsToJson(PrescriptionVitals instance) =>
    <String, dynamic>{
      'blood_pressure': instance.bloodPressure,
      'pulse': instance.pulse,
      'temperature': instance.temperature,
      'weight': instance.weight,
      'spo2': instance.spo2,
    };

PatientInfo _$PatientInfoFromJson(Map<String, dynamic> json) => PatientInfo(
      name: json['name'] as String?,
      age: json['age'] as String?,
      gender: json['gender'] as String?,
      dateOfVisit: json['date_of_visit'] as String?,
    );

Map<String, dynamic> _$PatientInfoToJson(PatientInfo instance) =>
    <String, dynamic>{
      'name': instance.name,
      'age': instance.age,
      'gender': instance.gender,
      'date_of_visit': instance.dateOfVisit,
    };

MedicineDetail _$MedicineDetailFromJson(Map<String, dynamic> json) =>
    MedicineDetail(
      name: json['name'] as String,
      genericName: json['genericName'] as String?,
      dosage: json['dosage'] as String?,
      frequency: json['frequency'] as String?,
      duration: json['duration'] as String?,
      instructions: json['instructions'] as String?,
      timing: json['timing'] as String?,
      aiEnriched: json['aiEnriched'] as bool?,
    );

Map<String, dynamic> _$MedicineDetailToJson(MedicineDetail instance) =>
    <String, dynamic>{
      'name': instance.name,
      'genericName': instance.genericName,
      'dosage': instance.dosage,
      'frequency': instance.frequency,
      'duration': instance.duration,
      'instructions': instance.instructions,
      'timing': instance.timing,
      'aiEnriched': instance.aiEnriched,
    };

PrescriptionSummary _$PrescriptionSummaryFromJson(Map<String, dynamic> json) =>
    PrescriptionSummary(
      id: json['id'] as String,
      doctorName: json['doctorName'] as String,
      consultationDate: json['consultationDate'] as String?,
      status: json['status'] as String,
      medicineCount: (json['medicineCount'] as num).toInt(),
      pharmacyName: json['pharmacyName'] as String?,
    );

Map<String, dynamic> _$PrescriptionSummaryToJson(
        PrescriptionSummary instance) =>
    <String, dynamic>{
      'id': instance.id,
      'doctorName': instance.doctorName,
      'consultationDate': instance.consultationDate,
      'status': instance.status,
      'medicineCount': instance.medicineCount,
      'pharmacyName': instance.pharmacyName,
    };

SharePrescriptionRequest _$SharePrescriptionRequestFromJson(
        Map<String, dynamic> json) =>
    SharePrescriptionRequest(
      prescriptionId: (json['prescriptionId'] as num).toInt(),
      pharmacyId: (json['pharmacyId'] as num).toInt(),
      deliveryAddress: json['deliveryAddress'] as String,
    );

Map<String, dynamic> _$SharePrescriptionRequestToJson(
        SharePrescriptionRequest instance) =>
    <String, dynamic>{
      'prescriptionId': instance.prescriptionId,
      'pharmacyId': instance.pharmacyId,
      'deliveryAddress': instance.deliveryAddress,
    };

SharePrescriptionResponse _$SharePrescriptionResponseFromJson(
        Map<String, dynamic> json) =>
    SharePrescriptionResponse(
      success: json['success'] as bool,
      pharmacyName: json['pharmacyName'] as String,
      sharedAt: json['sharedAt'] as String,
      deliveryRequested: json['deliveryRequested'] as bool,
    );

Map<String, dynamic> _$SharePrescriptionResponseToJson(
        SharePrescriptionResponse instance) =>
    <String, dynamic>{
      'success': instance.success,
      'pharmacyName': instance.pharmacyName,
      'sharedAt': instance.sharedAt,
      'deliveryRequested': instance.deliveryRequested,
    };

ProviderPrescriptionListItem _$ProviderPrescriptionListItemFromJson(
        Map<String, dynamic> json) =>
    ProviderPrescriptionListItem(
      id: json['id'] as String,
      patientName: json['patientName'] as String,
      patientPhone: json['patientPhone'] as String?,
      doctorName: json['doctorName'] as String?,
      clinicName: json['clinicName'] as String?,
      prescriptionDate: json['prescriptionDate'] == null
          ? null
          : DateTime.parse(json['prescriptionDate'] as String),
      medicineCount: (json['medicineCount'] as num).toInt(),
      status: json['status'] as String,
      receivedAt: DateTime.parse(json['receivedAt'] as String),
      ocrQuality: json['ocrQuality'] as String?,
      detailsFound: (json['detailsFound'] as num?)?.toInt() ?? 0,
      scanCount: (json['scanCount'] as num?)?.toInt() ?? 1,
    );

Map<String, dynamic> _$ProviderPrescriptionListItemToJson(
        ProviderPrescriptionListItem instance) =>
    <String, dynamic>{
      'id': instance.id,
      'patientName': instance.patientName,
      'patientPhone': instance.patientPhone,
      'doctorName': instance.doctorName,
      'clinicName': instance.clinicName,
      'prescriptionDate': instance.prescriptionDate?.toIso8601String(),
      'medicineCount': instance.medicineCount,
      'status': instance.status,
      'receivedAt': instance.receivedAt.toIso8601String(),
      'ocrQuality': instance.ocrQuality,
      'detailsFound': instance.detailsFound,
      'scanCount': instance.scanCount,
    };

PrescriptionExtractedData _$PrescriptionExtractedDataFromJson(
        Map<String, dynamic> json) =>
    PrescriptionExtractedData(
      patientName: json['patientName'] as String?,
      doctorName: json['doctorName'] as String?,
      date: json['date'] as String?,
      medicines: (json['medicines'] as List<dynamic>)
          .map((e) => Medicine.fromJson(e as Map<String, dynamic>))
          .toList(),
      additionalInstructions: json['additionalInstructions'] as String?,
      dietAdvice: json['dietAdvice'] as String?,
      followUpInstructions: json['followUpInstructions'] as String?,
    );

Map<String, dynamic> _$PrescriptionExtractedDataToJson(
        PrescriptionExtractedData instance) =>
    <String, dynamic>{
      'patientName': instance.patientName,
      'doctorName': instance.doctorName,
      'date': instance.date,
      'medicines': instance.medicines,
      'additionalInstructions': instance.additionalInstructions,
      'dietAdvice': instance.dietAdvice,
      'followUpInstructions': instance.followUpInstructions,
    };

Medicine _$MedicineFromJson(Map<String, dynamic> json) => Medicine(
      drugName: json['drug_name'] as String?,
      brandName: json['brand_name'] as String?,
      strength: json['strength'] as String?,
      frequency: json['frequency'] as String?,
      duration: json['duration'] as String?,
      instructions: json['instructions'] as String?,
      timing: json['timing'] as String?,
      route: json['route'] as String?,
      form: json['form'] as String?,
      quantity: json['quantity'] as String?,
    );

Map<String, dynamic> _$MedicineToJson(Medicine instance) => <String, dynamic>{
      'drug_name': instance.drugName,
      'brand_name': instance.brandName,
      'strength': instance.strength,
      'frequency': instance.frequency,
      'duration': instance.duration,
      'instructions': instance.instructions,
      'timing': instance.timing,
      'route': instance.route,
      'form': instance.form,
      'quantity': instance.quantity,
    };
