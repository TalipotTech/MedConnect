// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'enhanced_medicine_models.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

EnhancedMedicineInfo _$EnhancedMedicineInfoFromJson(
        Map<String, dynamic> json) =>
    EnhancedMedicineInfo(
      name: json['name'] as String,
      genericName: json['genericName'] as String?,
      otherNames: (json['otherNames'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      drugClass: json['drugClass'] as String?,
      drugSubclass: json['drugSubclass'] as String?,
      mechanismOfAction: json['mechanismOfAction'] as String?,
      pharmacokinetics: json['pharmacokinetics'] == null
          ? null
          : PharmacokineticInfo.fromJson(
              json['pharmacokinetics'] as Map<String, dynamic>),
      approvedUses: (json['approvedUses'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      offLabelUses: (json['offLabelUses'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      dosageByAge: json['dosageByAge'] == null
          ? null
          : EnhancedDosageByAge.fromJson(
              json['dosageByAge'] as Map<String, dynamic>),
      renalDosing: json['renalDosing'] == null
          ? null
          : RenalDosingInfo.fromJson(
              json['renalDosing'] as Map<String, dynamic>),
      hepaticDosing: json['hepaticDosing'] == null
          ? null
          : HepaticDosingInfo.fromJson(
              json['hepaticDosing'] as Map<String, dynamic>),
      formulations: (json['formulations'] as List<dynamic>?)
          ?.map((e) => FormulationInfo.fromJson(e as Map<String, dynamic>))
          .toList(),
      availableStrengths: (json['availableStrengths'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      brands: (json['brands'] as List<dynamic>?)
          ?.map((e) => BrandInfo.fromJson(e as Map<String, dynamic>))
          .toList(),
      sideEffects: json['sideEffects'] == null
          ? null
          : SideEffectsByFrequency.fromJson(
              json['sideEffects'] as Map<String, dynamic>),
      contraindications: (json['contraindications'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      blackBoxWarnings: (json['blackBoxWarnings'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      drugInteractions: (json['drugInteractions'] as List<dynamic>?)
          ?.map((e) => DrugInteractionInfo.fromJson(e as Map<String, dynamic>))
          .toList(),
      foodInteractions: (json['foodInteractions'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      pregnancySafety: json['pregnancySafety'] == null
          ? null
          : PregnancyInfo.fromJson(
              json['pregnancySafety'] as Map<String, dynamic>),
      lactationSafety: json['lactationSafety'] == null
          ? null
          : LactationInfo.fromJson(
              json['lactationSafety'] as Map<String, dynamic>),
      pediatricSafety: json['pediatricSafety'] == null
          ? null
          : PediatricInfo.fromJson(
              json['pediatricSafety'] as Map<String, dynamic>),
      geriatricSafety: json['geriatricSafety'] == null
          ? null
          : GeriatricInfo.fromJson(
              json['geriatricSafety'] as Map<String, dynamic>),
      storage: json['storage'] == null
          ? null
          : StorageInfo.fromJson(json['storage'] as Map<String, dynamic>),
      overdose: json['overdose'] == null
          ? null
          : OverdoseInfo.fromJson(json['overdose'] as Map<String, dynamic>),
    );

Map<String, dynamic> _$EnhancedMedicineInfoToJson(
        EnhancedMedicineInfo instance) =>
    <String, dynamic>{
      'name': instance.name,
      'genericName': instance.genericName,
      'otherNames': instance.otherNames,
      'drugClass': instance.drugClass,
      'drugSubclass': instance.drugSubclass,
      'mechanismOfAction': instance.mechanismOfAction,
      'pharmacokinetics': instance.pharmacokinetics,
      'approvedUses': instance.approvedUses,
      'offLabelUses': instance.offLabelUses,
      'dosageByAge': instance.dosageByAge,
      'renalDosing': instance.renalDosing,
      'hepaticDosing': instance.hepaticDosing,
      'formulations': instance.formulations,
      'availableStrengths': instance.availableStrengths,
      'brands': instance.brands,
      'sideEffects': instance.sideEffects,
      'contraindications': instance.contraindications,
      'blackBoxWarnings': instance.blackBoxWarnings,
      'drugInteractions': instance.drugInteractions,
      'foodInteractions': instance.foodInteractions,
      'pregnancySafety': instance.pregnancySafety,
      'lactationSafety': instance.lactationSafety,
      'pediatricSafety': instance.pediatricSafety,
      'geriatricSafety': instance.geriatricSafety,
      'storage': instance.storage,
      'overdose': instance.overdose,
    };

EnhancedDosageByAge _$EnhancedDosageByAgeFromJson(Map<String, dynamic> json) =>
    EnhancedDosageByAge(
      neonate: json['neonate'] == null
          ? null
          : DosageInfo.fromJson(json['neonate'] as Map<String, dynamic>),
      infant: json['infant'] == null
          ? null
          : DosageInfo.fromJson(json['infant'] as Map<String, dynamic>),
      child: json['child'] == null
          ? null
          : DosageInfo.fromJson(json['child'] as Map<String, dynamic>),
      adolescent: json['adolescent'] == null
          ? null
          : DosageInfo.fromJson(json['adolescent'] as Map<String, dynamic>),
      adult: json['adult'] == null
          ? null
          : DosageInfo.fromJson(json['adult'] as Map<String, dynamic>),
      elderly: json['elderly'] == null
          ? null
          : DosageInfo.fromJson(json['elderly'] as Map<String, dynamic>),
      pregnant: json['pregnant'] == null
          ? null
          : DosageInfo.fromJson(json['pregnant'] as Map<String, dynamic>),
      breastfeeding: json['breastfeeding'] == null
          ? null
          : DosageInfo.fromJson(json['breastfeeding'] as Map<String, dynamic>),
    );

Map<String, dynamic> _$EnhancedDosageByAgeToJson(
        EnhancedDosageByAge instance) =>
    <String, dynamic>{
      'neonate': instance.neonate,
      'infant': instance.infant,
      'child': instance.child,
      'adolescent': instance.adolescent,
      'adult': instance.adult,
      'elderly': instance.elderly,
      'pregnant': instance.pregnant,
      'breastfeeding': instance.breastfeeding,
    };

DosageInfo _$DosageInfoFromJson(Map<String, dynamic> json) => DosageInfo(
      standardDose: json['standardDose'] as String?,
      maximumDose: json['maximumDose'] as String?,
      frequency: json['frequency'] as String?,
      duration: json['duration'] as String?,
      specialInstructions: json['specialInstructions'] as String?,
    );

Map<String, dynamic> _$DosageInfoToJson(DosageInfo instance) =>
    <String, dynamic>{
      'standardDose': instance.standardDose,
      'maximumDose': instance.maximumDose,
      'frequency': instance.frequency,
      'duration': instance.duration,
      'specialInstructions': instance.specialInstructions,
    };

PharmacokineticInfo _$PharmacokineticInfoFromJson(Map<String, dynamic> json) =>
    PharmacokineticInfo(
      absorption: json['absorption'] as String?,
      distribution: json['distribution'] as String?,
      metabolism: json['metabolism'] as String?,
      excretion: json['excretion'] as String?,
      halfLife: json['halfLife'] as String?,
      bioavailability: json['bioavailability'] as String?,
    );

Map<String, dynamic> _$PharmacokineticInfoToJson(
        PharmacokineticInfo instance) =>
    <String, dynamic>{
      'absorption': instance.absorption,
      'distribution': instance.distribution,
      'metabolism': instance.metabolism,
      'excretion': instance.excretion,
      'halfLife': instance.halfLife,
      'bioavailability': instance.bioavailability,
    };

FormulationInfo _$FormulationInfoFromJson(Map<String, dynamic> json) =>
    FormulationInfo(
      type: json['type'] as String,
      strengths: (json['strengths'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      description: json['description'] as String?,
      route: json['route'] as String?,
    );

Map<String, dynamic> _$FormulationInfoToJson(FormulationInfo instance) =>
    <String, dynamic>{
      'type': instance.type,
      'strengths': instance.strengths,
      'description': instance.description,
      'route': instance.route,
    };

BrandInfo _$BrandInfoFromJson(Map<String, dynamic> json) => BrandInfo(
      name: json['name'] as String,
      genericName: json['genericName'] as String?,
      company: json['company'] == null
          ? null
          : CompanyInfo.fromJson(json['company'] as Map<String, dynamic>),
      strengths: (json['strengths'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      packSizes: (json['packSizes'] as List<dynamic>?)
          ?.map((e) => PackInfo.fromJson(e as Map<String, dynamic>))
          .toList(),
      priceRange: json['priceRange'] as String?,
      mrpMin: (json['mrpMin'] as num?)?.toDouble(),
      mrpMax: (json['mrpMax'] as num?)?.toDouble(),
      pharmacyMargin: json['pharmacyMargin'] as String?,
      requiresPrescription: json['requiresPrescription'] as bool,
      marketRank: (json['marketRank'] as num?)?.toInt(),
      marketShare: json['marketShare'] as String?,
      specialFeatures: (json['specialFeatures'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      category: json['category'] as String?,
      isJanAushadhi: json['isJanAushadhi'] as bool,
      availability: json['availability'] as String?,
    );

Map<String, dynamic> _$BrandInfoToJson(BrandInfo instance) => <String, dynamic>{
      'name': instance.name,
      'genericName': instance.genericName,
      'company': instance.company,
      'strengths': instance.strengths,
      'packSizes': instance.packSizes,
      'priceRange': instance.priceRange,
      'mrpMin': instance.mrpMin,
      'mrpMax': instance.mrpMax,
      'pharmacyMargin': instance.pharmacyMargin,
      'requiresPrescription': instance.requiresPrescription,
      'marketRank': instance.marketRank,
      'marketShare': instance.marketShare,
      'specialFeatures': instance.specialFeatures,
      'category': instance.category,
      'isJanAushadhi': instance.isJanAushadhi,
      'availability': instance.availability,
    };

CompanyInfo _$CompanyInfoFromJson(Map<String, dynamic> json) => CompanyInfo(
      name: json['name'] as String,
      shortName: json['shortName'] as String?,
      headquarters: json['headquarters'] as String?,
      type: json['type'] as String?,
      website: json['website'] as String?,
      contactInfo: json['contactInfo'] as String?,
    );

Map<String, dynamic> _$CompanyInfoToJson(CompanyInfo instance) =>
    <String, dynamic>{
      'name': instance.name,
      'shortName': instance.shortName,
      'headquarters': instance.headquarters,
      'type': instance.type,
      'website': instance.website,
      'contactInfo': instance.contactInfo,
    };

PackInfo _$PackInfoFromJson(Map<String, dynamic> json) => PackInfo(
      description: json['description'] as String,
      mrp: (json['mrp'] as num?)?.toDouble(),
      pricePerUnit: (json['pricePerUnit'] as num?)?.toDouble(),
    );

Map<String, dynamic> _$PackInfoToJson(PackInfo instance) => <String, dynamic>{
      'description': instance.description,
      'mrp': instance.mrp,
      'pricePerUnit': instance.pricePerUnit,
    };

SideEffectsByFrequency _$SideEffectsByFrequencyFromJson(
        Map<String, dynamic> json) =>
    SideEffectsByFrequency(
      veryCommon: (json['veryCommon'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      common:
          (json['common'] as List<dynamic>?)?.map((e) => e as String).toList(),
      uncommon: (json['uncommon'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      rare: (json['rare'] as List<dynamic>?)?.map((e) => e as String).toList(),
      lifeThreatening: (json['lifeThreatening'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
    );

Map<String, dynamic> _$SideEffectsByFrequencyToJson(
        SideEffectsByFrequency instance) =>
    <String, dynamic>{
      'veryCommon': instance.veryCommon,
      'common': instance.common,
      'uncommon': instance.uncommon,
      'rare': instance.rare,
      'lifeThreatening': instance.lifeThreatening,
    };

DrugInteractionInfo _$DrugInteractionInfoFromJson(Map<String, dynamic> json) =>
    DrugInteractionInfo(
      drug: json['drug'] as String,
      severity: json['severity'] as String,
      effect: json['effect'] as String?,
      management: json['management'] as String?,
    );

Map<String, dynamic> _$DrugInteractionInfoToJson(
        DrugInteractionInfo instance) =>
    <String, dynamic>{
      'drug': instance.drug,
      'severity': instance.severity,
      'effect': instance.effect,
      'management': instance.management,
    };

PregnancyInfo _$PregnancyInfoFromJson(Map<String, dynamic> json) =>
    PregnancyInfo(
      category: json['category'] as String?,
      firstTrimester: json['firstTrimester'] as String?,
      secondTrimester: json['secondTrimester'] as String?,
      thirdTrimester: json['thirdTrimester'] as String?,
      recommendation: json['recommendation'] as String?,
    );

Map<String, dynamic> _$PregnancyInfoToJson(PregnancyInfo instance) =>
    <String, dynamic>{
      'category': instance.category,
      'firstTrimester': instance.firstTrimester,
      'secondTrimester': instance.secondTrimester,
      'thirdTrimester': instance.thirdTrimester,
      'recommendation': instance.recommendation,
    };

LactationInfo _$LactationInfoFromJson(Map<String, dynamic> json) =>
    LactationInfo(
      safety: json['safety'] as String?,
      excretionInMilk: json['excretionInMilk'] as String?,
      recommendation: json['recommendation'] as String?,
    );

Map<String, dynamic> _$LactationInfoToJson(LactationInfo instance) =>
    <String, dynamic>{
      'safety': instance.safety,
      'excretionInMilk': instance.excretionInMilk,
      'recommendation': instance.recommendation,
    };

PediatricInfo _$PediatricInfoFromJson(Map<String, dynamic> json) =>
    PediatricInfo(
      minimumAge: json['minimumAge'] as String?,
      safetyProfile: json['safetyProfile'] as String?,
      specialConsiderations: json['specialConsiderations'] as String?,
    );

Map<String, dynamic> _$PediatricInfoToJson(PediatricInfo instance) =>
    <String, dynamic>{
      'minimumAge': instance.minimumAge,
      'safetyProfile': instance.safetyProfile,
      'specialConsiderations': instance.specialConsiderations,
    };

GeriatricInfo _$GeriatricInfoFromJson(Map<String, dynamic> json) =>
    GeriatricInfo(
      safetyProfile: json['safetyProfile'] as String?,
      doseAdjustment: json['doseAdjustment'] as String?,
      precautions: json['precautions'] as String?,
    );

Map<String, dynamic> _$GeriatricInfoToJson(GeriatricInfo instance) =>
    <String, dynamic>{
      'safetyProfile': instance.safetyProfile,
      'doseAdjustment': instance.doseAdjustment,
      'precautions': instance.precautions,
    };

RenalDosingInfo _$RenalDosingInfoFromJson(Map<String, dynamic> json) =>
    RenalDosingInfo(
      mildImpairment: json['mildImpairment'] as String?,
      moderateImpairment: json['moderateImpairment'] as String?,
      severeImpairment: json['severeImpairment'] as String?,
      dialysis: json['dialysis'] as String?,
    );

Map<String, dynamic> _$RenalDosingInfoToJson(RenalDosingInfo instance) =>
    <String, dynamic>{
      'mildImpairment': instance.mildImpairment,
      'moderateImpairment': instance.moderateImpairment,
      'severeImpairment': instance.severeImpairment,
      'dialysis': instance.dialysis,
    };

HepaticDosingInfo _$HepaticDosingInfoFromJson(Map<String, dynamic> json) =>
    HepaticDosingInfo(
      mildImpairment: json['mildImpairment'] as String?,
      moderateImpairment: json['moderateImpairment'] as String?,
      severeImpairment: json['severeImpairment'] as String?,
    );

Map<String, dynamic> _$HepaticDosingInfoToJson(HepaticDosingInfo instance) =>
    <String, dynamic>{
      'mildImpairment': instance.mildImpairment,
      'moderateImpairment': instance.moderateImpairment,
      'severeImpairment': instance.severeImpairment,
    };

StorageInfo _$StorageInfoFromJson(Map<String, dynamic> json) => StorageInfo(
      temperature: json['temperature'] as String?,
      lightSensitivity: json['lightSensitivity'] as String?,
      humidity: json['humidity'] as String?,
      shelfLife: json['shelfLife'] as String?,
      specialInstructions: json['specialInstructions'] as String?,
    );

Map<String, dynamic> _$StorageInfoToJson(StorageInfo instance) =>
    <String, dynamic>{
      'temperature': instance.temperature,
      'lightSensitivity': instance.lightSensitivity,
      'humidity': instance.humidity,
      'shelfLife': instance.shelfLife,
      'specialInstructions': instance.specialInstructions,
    };

OverdoseInfo _$OverdoseInfoFromJson(Map<String, dynamic> json) => OverdoseInfo(
      toxicDose: json['toxicDose'] as String?,
      symptoms: (json['symptoms'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList(),
      antidote: json['antidote'] as String?,
      management: json['management'] as String?,
    );

Map<String, dynamic> _$OverdoseInfoToJson(OverdoseInfo instance) =>
    <String, dynamic>{
      'toxicDose': instance.toxicDose,
      'symptoms': instance.symptoms,
      'antidote': instance.antidote,
      'management': instance.management,
    };

EnhancedMedicineInfoResponse _$EnhancedMedicineInfoResponseFromJson(
        Map<String, dynamic> json) =>
    EnhancedMedicineInfoResponse(
      success: json['success'] as bool,
      data: EnhancedMedicineInfo.fromJson(json['data'] as Map<String, dynamic>),
      disclaimer: json['disclaimer'] as String?,
    );

Map<String, dynamic> _$EnhancedMedicineInfoResponseToJson(
        EnhancedMedicineInfoResponse instance) =>
    <String, dynamic>{
      'success': instance.success,
      'data': instance.data,
      'disclaimer': instance.disclaimer,
    };
