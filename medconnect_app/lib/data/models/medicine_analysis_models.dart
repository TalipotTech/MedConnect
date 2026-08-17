// Medicine Analysis Models
class MedicineInfo {
  final String name;
  final String? genericName;
  final List<String>? brandNames;
  final String? drugClass;
  final String? mechanismOfAction;
  final List<String>? uses;
  final List<String>? dosageForms;
  final String? typicalDosage;
  final List<String>? commonSideEffects;
  final List<String>? seriousSideEffects;
  final List<String>? contraindications;
  final List<String>? drugInteractions;
  final List<String>? foodInteractions;
  final String? pregnancySafety;
  final String? breastfeedingSafety;
  final String? storageInstructions;
  final String? priceRange;

  MedicineInfo({
    required this.name,
    this.genericName,
    this.brandNames,
    this.drugClass,
    this.mechanismOfAction,
    this.uses,
    this.dosageForms,
    this.typicalDosage,
    this.commonSideEffects,
    this.seriousSideEffects,
    this.contraindications,
    this.drugInteractions,
    this.foodInteractions,
    this.pregnancySafety,
    this.breastfeedingSafety,
    this.storageInstructions,
    this.priceRange,
  });

  factory MedicineInfo.fromJson(Map<String, dynamic> json) {
    return MedicineInfo(
      name: json['name'] ?? '',
      genericName: json['genericName'],
      brandNames: (json['brandNames'] as List?)?.cast<String>(),
      drugClass: json['drugClass'],
      mechanismOfAction: json['mechanismOfAction'],
      uses: (json['uses'] as List?)?.cast<String>(),
      dosageForms: (json['dosageForms'] as List?)?.cast<String>(),
      typicalDosage: json['typicalDosage'],
      commonSideEffects: (json['commonSideEffects'] as List?)?.cast<String>(),
      seriousSideEffects: (json['seriousSideEffects'] as List?)?.cast<String>(),
      contraindications: (json['contraindications'] as List?)?.cast<String>(),
      drugInteractions: (json['drugInteractions'] as List?)?.cast<String>(),
      foodInteractions: (json['foodInteractions'] as List?)?.cast<String>(),
      pregnancySafety: json['pregnancySafety'],
      breastfeedingSafety: json['breastfeedingSafety'],
      storageInstructions: json['storageInstructions'],
      priceRange: json['priceRange'],
    );
  }
}

class DrugInteraction {
  final String drug1;
  final String drug2;
  final String severity;
  final String? mechanism;
  final String? clinicalEffect;
  final String? management;

  DrugInteraction({
    required this.drug1,
    required this.drug2,
    required this.severity,
    this.mechanism,
    this.clinicalEffect,
    this.management,
  });

  factory DrugInteraction.fromJson(Map<String, dynamic> json) {
    return DrugInteraction(
      drug1: json['drug1'] ?? '',
      drug2: json['drug2'] ?? '',
      severity: json['severity'] ?? '',
      mechanism: json['mechanism'],
      clinicalEffect: json['clinicalEffect'],
      management: json['management'],
    );
  }
}

class DrugInteractionResult {
  final bool hasInteractions;
  final String? message;
  final List<DrugInteraction>? interactions;
  final List<String>? duplicateTherapies;
  final String? overallRisk;
  final List<String>? recommendations;

  DrugInteractionResult({
    required this.hasInteractions,
    this.message,
    this.interactions,
    this.duplicateTherapies,
    this.overallRisk,
    this.recommendations,
  });

  factory DrugInteractionResult.fromJson(Map<String, dynamic> json) {
    return DrugInteractionResult(
      hasInteractions: json['hasInteractions'] ?? false,
      message: json['message'],
      interactions: (json['interactions'] as List?)
          ?.map((e) => DrugInteraction.fromJson(e))
          .toList(),
      duplicateTherapies: (json['duplicateTherapies'] as List?)?.cast<String>(),
      overallRisk: json['overallRisk'],
      recommendations: (json['recommendations'] as List?)?.cast<String>(),
    );
  }
}

class MedicineAlternative {
  final String name;
  final String? type;
  final String? manufacturer;
  final String? priceRange;
  final String? availability;
  final List<String>? differences;
  final bool requiresPrescription;

  MedicineAlternative({
    required this.name,
    this.type,
    this.manufacturer,
    this.priceRange,
    this.availability,
    this.differences,
    required this.requiresPrescription,
  });

  factory MedicineAlternative.fromJson(Map<String, dynamic> json) {
    return MedicineAlternative(
      name: json['name'] ?? '',
      type: json['type'],
      manufacturer: json['manufacturer'],
      priceRange: json['priceRange'],
      availability: json['availability'],
      differences: (json['differences'] as List?)?.cast<String>(),
      requiresPrescription: json['requiresPrescription'] ?? true,
    );
  }
}

class PrescriptionAnalysis {
  final List<MedicineAnalysisItem>? medicines;
  final List<DrugInteraction>? interactions;
  final List<TimingRecommendation>? timingRecommendations;
  final List<String>? foodInteractions;
  final List<String>? sideEffectsToWatch;
  final List<String>? concerns;
  final List<String>? questionsForDoctor;

  PrescriptionAnalysis({
    this.medicines,
    this.interactions,
    this.timingRecommendations,
    this.foodInteractions,
    this.sideEffectsToWatch,
    this.concerns,
    this.questionsForDoctor,
  });

  factory PrescriptionAnalysis.fromJson(Map<String, dynamic> json) {
    return PrescriptionAnalysis(
      medicines: (json['medicines'] as List?)
          ?.map((e) => MedicineAnalysisItem.fromJson(e))
          .toList(),
      interactions: (json['interactions'] as List?)
          ?.map((e) => DrugInteraction.fromJson(e))
          .toList(),
      timingRecommendations: (json['timingRecommendations'] as List?)
          ?.map((e) => TimingRecommendation.fromJson(e))
          .toList(),
      foodInteractions: (json['foodInteractions'] as List?)?.cast<String>(),
      sideEffectsToWatch: (json['sideEffectsToWatch'] as List?)?.cast<String>(),
      concerns: (json['concerns'] as List?)?.cast<String>(),
      questionsForDoctor: (json['questionsForDoctor'] as List?)?.cast<String>(),
    );
  }
}

class MedicineAnalysisItem {
  final String name;
  final String? purpose;
  final String? dosageAssessment;
  final String? durationAssessment;

  MedicineAnalysisItem({
    required this.name,
    this.purpose,
    this.dosageAssessment,
    this.durationAssessment,
  });

  factory MedicineAnalysisItem.fromJson(Map<String, dynamic> json) {
    return MedicineAnalysisItem(
      name: json['name'] ?? '',
      purpose: json['purpose'],
      dosageAssessment: json['dosageAssessment'],
      durationAssessment: json['durationAssessment'],
    );
  }
}

class TimingRecommendation {
  final String medicine;
  final String whenToTake;
  final String? withFood;
  final String? specialInstructions;

  TimingRecommendation({
    required this.medicine,
    required this.whenToTake,
    this.withFood,
    this.specialInstructions,
  });

  factory TimingRecommendation.fromJson(Map<String, dynamic> json) {
    return TimingRecommendation(
      medicine: json['medicine'] ?? '',
      whenToTake: json['whenToTake'] ?? '',
      withFood: json['withFood'],
      specialInstructions: json['specialInstructions'],
    );
  }
}

class ChatResponse {
  final String answer;
  final String? disclaimer;

  ChatResponse({
    required this.answer,
    this.disclaimer,
  });

  factory ChatResponse.fromJson(Map<String, dynamic> json) {
    return ChatResponse(
      answer: json['answer'] ?? '',
      disclaimer: json['disclaimer'],
    );
  }
}
