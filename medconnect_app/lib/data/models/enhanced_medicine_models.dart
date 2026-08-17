import 'package:json_annotation/json_annotation.dart';

part 'enhanced_medicine_models.g.dart';

/// Enhanced Medicine Information Model with comprehensive pharmaceutical data
@JsonSerializable()
class EnhancedMedicineInfo {
  final String name;
  final String? genericName;
  final List<String>? otherNames;
  final String? drugClass;
  final String? drugSubclass;
  final String? mechanismOfAction;
  final PharmacokineticInfo? pharmacokinetics;
  final List<String>? approvedUses;
  final List<String>? offLabelUses;
  final EnhancedDosageByAge? dosageByAge;
  final RenalDosingInfo? renalDosing;
  final HepaticDosingInfo? hepaticDosing;
  final List<FormulationInfo>? formulations;
  final List<String>? availableStrengths;
  final List<BrandInfo>? brands;
  final SideEffectsByFrequency? sideEffects;
  final List<String>? contraindications;
  final List<String>? blackBoxWarnings;
  final List<DrugInteractionInfo>? drugInteractions;
  final List<String>? foodInteractions;
  final PregnancyInfo? pregnancySafety;
  final LactationInfo? lactationSafety;
  final PediatricInfo? pediatricSafety;
  final GeriatricInfo? geriatricSafety;
  final StorageInfo? storage;
  final OverdoseInfo? overdose;

  EnhancedMedicineInfo({
    required this.name,
    this.genericName,
    this.otherNames,
    this.drugClass,
    this.drugSubclass,
    this.mechanismOfAction,
    this.pharmacokinetics,
    this.approvedUses,
    this.offLabelUses,
    this.dosageByAge,
    this.renalDosing,
    this.hepaticDosing,
    this.formulations,
    this.availableStrengths,
    this.brands,
    this.sideEffects,
    this.contraindications,
    this.blackBoxWarnings,
    this.drugInteractions,
    this.foodInteractions,
    this.pregnancySafety,
    this.lactationSafety,
    this.pediatricSafety,
    this.geriatricSafety,
    this.storage,
    this.overdose,
  });

  factory EnhancedMedicineInfo.fromJson(Map<String, dynamic> json) =>
      _$EnhancedMedicineInfoFromJson(json);

  Map<String, dynamic> toJson() => _$EnhancedMedicineInfoToJson(this);
}

@JsonSerializable()
class EnhancedDosageByAge {
  final DosageInfo? neonate;
  final DosageInfo? infant;
  final DosageInfo? child;
  final DosageInfo? adolescent;
  final DosageInfo? adult;
  final DosageInfo? elderly;
  final DosageInfo? pregnant;
  final DosageInfo? breastfeeding;

  EnhancedDosageByAge({
    this.neonate,
    this.infant,
    this.child,
    this.adolescent,
    this.adult,
    this.elderly,
    this.pregnant,
    this.breastfeeding,
  });

  factory EnhancedDosageByAge.fromJson(Map<String, dynamic> json) =>
      _$EnhancedDosageByAgeFromJson(json);

  Map<String, dynamic> toJson() => _$EnhancedDosageByAgeToJson(this);
}

@JsonSerializable()
class DosageInfo {
  final String? standardDose;
  final String? maximumDose;
  final String? frequency;
  final String? duration;
  final String? specialInstructions;

  DosageInfo({
    this.standardDose,
    this.maximumDose,
    this.frequency,
    this.duration,
    this.specialInstructions,
  });

  factory DosageInfo.fromJson(Map<String, dynamic> json) =>
      _$DosageInfoFromJson(json);

  Map<String, dynamic> toJson() => _$DosageInfoToJson(this);
}

@JsonSerializable()
class PharmacokineticInfo {
  final String? absorption;
  final String? distribution;
  final String? metabolism;
  final String? excretion;
  final String? halfLife;
  final String? bioavailability;

  PharmacokineticInfo({
    this.absorption,
    this.distribution,
    this.metabolism,
    this.excretion,
    this.halfLife,
    this.bioavailability,
  });

  factory PharmacokineticInfo.fromJson(Map<String, dynamic> json) =>
      _$PharmacokineticInfoFromJson(json);

  Map<String, dynamic> toJson() => _$PharmacokineticInfoToJson(this);
}

@JsonSerializable()
class FormulationInfo {
  final String type;
  final List<String>? strengths;
  final String? description;
  final String? route;

  FormulationInfo({
    required this.type,
    this.strengths,
    this.description,
    this.route,
  });

  factory FormulationInfo.fromJson(Map<String, dynamic> json) =>
      _$FormulationInfoFromJson(json);

  Map<String, dynamic> toJson() => _$FormulationInfoToJson(this);
}

@JsonSerializable()
class BrandInfo {
  final String name;
  final String? genericName;
  final CompanyInfo? company;
  final List<String>? strengths;
  final List<PackInfo>? packSizes;
  final String? priceRange;
  final double? mrpMin;
  final double? mrpMax;
  final String? pharmacyMargin;
  final bool requiresPrescription;
  final int? marketRank;
  final String? marketShare;
  final List<String>? specialFeatures;
  final String? category;
  final bool isJanAushadhi;
  final String? availability;

  BrandInfo({
    required this.name,
    this.genericName,
    this.company,
    this.strengths,
    this.packSizes,
    this.priceRange,
    this.mrpMin,
    this.mrpMax,
    this.pharmacyMargin,
    required this.requiresPrescription,
    this.marketRank,
    this.marketShare,
    this.specialFeatures,
    this.category,
    required this.isJanAushadhi,
    this.availability,
  });

  factory BrandInfo.fromJson(Map<String, dynamic> json) =>
      _$BrandInfoFromJson(json);

  Map<String, dynamic> toJson() => _$BrandInfoToJson(this);
}

@JsonSerializable()
class CompanyInfo {
  final String name;
  final String? shortName;
  final String? headquarters;
  final String? type;
  final String? website;
  final String? contactInfo;

  CompanyInfo({
    required this.name,
    this.shortName,
    this.headquarters,
    this.type,
    this.website,
    this.contactInfo,
  });

  factory CompanyInfo.fromJson(Map<String, dynamic> json) =>
      _$CompanyInfoFromJson(json);

  Map<String, dynamic> toJson() => _$CompanyInfoToJson(this);
}

@JsonSerializable()
class PackInfo {
  final String description;
  final double? mrp;
  final double? pricePerUnit;

  PackInfo({
    required this.description,
    this.mrp,
    this.pricePerUnit,
  });

  factory PackInfo.fromJson(Map<String, dynamic> json) =>
      _$PackInfoFromJson(json);

  Map<String, dynamic> toJson() => _$PackInfoToJson(this);
}

@JsonSerializable()
class SideEffectsByFrequency {
  final List<String>? veryCommon;
  final List<String>? common;
  final List<String>? uncommon;
  final List<String>? rare;
  final List<String>? lifeThreatening;

  SideEffectsByFrequency({
    this.veryCommon,
    this.common,
    this.uncommon,
    this.rare,
    this.lifeThreatening,
  });

  factory SideEffectsByFrequency.fromJson(Map<String, dynamic> json) =>
      _$SideEffectsByFrequencyFromJson(json);

  Map<String, dynamic> toJson() => _$SideEffectsByFrequencyToJson(this);
}

@JsonSerializable()
class DrugInteractionInfo {
  final String drug;
  final String severity;
  final String? effect;
  final String? management;

  DrugInteractionInfo({
    required this.drug,
    required this.severity,
    this.effect,
    this.management,
  });

  factory DrugInteractionInfo.fromJson(Map<String, dynamic> json) =>
      _$DrugInteractionInfoFromJson(json);

  Map<String, dynamic> toJson() => _$DrugInteractionInfoToJson(this);
}

@JsonSerializable()
class PregnancyInfo {
  final String? category;
  final String? firstTrimester;
  final String? secondTrimester;
  final String? thirdTrimester;
  final String? recommendation;

  PregnancyInfo({
    this.category,
    this.firstTrimester,
    this.secondTrimester,
    this.thirdTrimester,
    this.recommendation,
  });

  factory PregnancyInfo.fromJson(Map<String, dynamic> json) =>
      _$PregnancyInfoFromJson(json);

  Map<String, dynamic> toJson() => _$PregnancyInfoToJson(this);
}

@JsonSerializable()
class LactationInfo {
  final String? safety;
  final String? excretionInMilk;
  final String? recommendation;

  LactationInfo({
    this.safety,
    this.excretionInMilk,
    this.recommendation,
  });

  factory LactationInfo.fromJson(Map<String, dynamic> json) =>
      _$LactationInfoFromJson(json);

  Map<String, dynamic> toJson() => _$LactationInfoToJson(this);
}

@JsonSerializable()
class PediatricInfo {
  final String? minimumAge;
  final String? safetyProfile;
  final String? specialConsiderations;

  PediatricInfo({
    this.minimumAge,
    this.safetyProfile,
    this.specialConsiderations,
  });

  factory PediatricInfo.fromJson(Map<String, dynamic> json) =>
      _$PediatricInfoFromJson(json);

  Map<String, dynamic> toJson() => _$PediatricInfoToJson(this);
}

@JsonSerializable()
class GeriatricInfo {
  final String? safetyProfile;
  final String? doseAdjustment;
  final String? precautions;

  GeriatricInfo({
    this.safetyProfile,
    this.doseAdjustment,
    this.precautions,
  });

  factory GeriatricInfo.fromJson(Map<String, dynamic> json) =>
      _$GeriatricInfoFromJson(json);

  Map<String, dynamic> toJson() => _$GeriatricInfoToJson(this);
}

@JsonSerializable()
class RenalDosingInfo {
  final String? mildImpairment;
  final String? moderateImpairment;
  final String? severeImpairment;
  final String? dialysis;

  RenalDosingInfo({
    this.mildImpairment,
    this.moderateImpairment,
    this.severeImpairment,
    this.dialysis,
  });

  factory RenalDosingInfo.fromJson(Map<String, dynamic> json) =>
      _$RenalDosingInfoFromJson(json);

  Map<String, dynamic> toJson() => _$RenalDosingInfoToJson(this);
}

@JsonSerializable()
class HepaticDosingInfo {
  final String? mildImpairment;
  final String? moderateImpairment;
  final String? severeImpairment;

  HepaticDosingInfo({
    this.mildImpairment,
    this.moderateImpairment,
    this.severeImpairment,
  });

  factory HepaticDosingInfo.fromJson(Map<String, dynamic> json) =>
      _$HepaticDosingInfoFromJson(json);

  Map<String, dynamic> toJson() => _$HepaticDosingInfoToJson(this);
}

@JsonSerializable()
class StorageInfo {
  final String? temperature;
  final String? lightSensitivity;
  final String? humidity;
  final String? shelfLife;
  final String? specialInstructions;

  StorageInfo({
    this.temperature,
    this.lightSensitivity,
    this.humidity,
    this.shelfLife,
    this.specialInstructions,
  });

  factory StorageInfo.fromJson(Map<String, dynamic> json) =>
      _$StorageInfoFromJson(json);

  Map<String, dynamic> toJson() => _$StorageInfoToJson(this);
}

@JsonSerializable()
class OverdoseInfo {
  final String? toxicDose;
  final List<String>? symptoms;
  final String? antidote;
  final String? management;

  OverdoseInfo({
    this.toxicDose,
    this.symptoms,
    this.antidote,
    this.management,
  });

  factory OverdoseInfo.fromJson(Map<String, dynamic> json) =>
      _$OverdoseInfoFromJson(json);

  Map<String, dynamic> toJson() => _$OverdoseInfoToJson(this);
}

@JsonSerializable()
class EnhancedMedicineInfoResponse {
  final bool success;
  final EnhancedMedicineInfo data;
  final String? disclaimer;

  EnhancedMedicineInfoResponse({
    required this.success,
    required this.data,
    this.disclaimer,
  });

  factory EnhancedMedicineInfoResponse.fromJson(Map<String, dynamic> json) =>
      _$EnhancedMedicineInfoResponseFromJson(json);

  Map<String, dynamic> toJson() => _$EnhancedMedicineInfoResponseToJson(this);
}
