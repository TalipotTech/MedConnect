namespace MedConnect.API.Models;

/// <summary>
/// Medicine Analysis Models
/// </summary>
/// 
public class MedicineInfo
{
    public string Name { get; set; } = "";
    public string? GenericName { get; set; }
    public List<string>? BrandNames { get; set; }
    public string? DrugClass { get; set; }
    public string? MechanismOfAction { get; set; }
    public List<string>? Uses { get; set; }
    public List<string>? DosageForms { get; set; }
    public string? TypicalDosage { get; set; }
    public List<string>? CommonSideEffects { get; set; }
    public List<string>? SeriousSideEffects { get; set; }
    public List<string>? Contraindications { get; set; }
    public List<string>? DrugInteractions { get; set; }
    public List<string>? FoodInteractions { get; set; }
    public string? PregnancySafety { get; set; }
    public string? BreastfeedingSafety { get; set; }
    public string? StorageInstructions { get; set; }
    public string? PriceRange { get; set; }
    public string? RawResponse { get; set; }
}

public class DrugInteractionResult
{
    public bool HasInteractions { get; set; }
    public string? Message { get; set; }
    public List<DrugInteraction>? Interactions { get; set; }
    public List<string>? DuplicateTherapies { get; set; }
    public string? OverallRisk { get; set; }
    public List<string>? Recommendations { get; set; }
    public string? RawResponse { get; set; }
}

public class DrugInteraction
{
    public string Drug1 { get; set; } = "";
    public string Drug2 { get; set; } = "";
    public string Severity { get; set; } = "";
    public string? Mechanism { get; set; }
    public string? ClinicalEffect { get; set; }
    public string? Management { get; set; }
}

public class MedicineAlternative
{
    public string Name { get; set; } = "";
    public string? Type { get; set; } // generic, brand, therapeutic
    public string? Manufacturer { get; set; }
    public string? PriceRange { get; set; }
    public string? Availability { get; set; }
    public List<string>? Differences { get; set; }
    public bool RequiresPrescription { get; set; }
}

public class PrescribedMedicine
{
    public string Name { get; set; } = "";
    public string Dosage { get; set; } = "";
    public string Frequency { get; set; } = "";
    public string? Duration { get; set; }
    public string? Instructions { get; set; }
}

public class PatientContext
{
    public int? Age { get; set; }
    public string? Gender { get; set; }
    public List<string>? Diagnoses { get; set; }
    public List<string>? Allergies { get; set; }
    public List<string>? ExistingConditions { get; set; }
}

public class PatientProfile
{
    public int Age { get; set; }
    public double WeightKg { get; set; }
    public string Gender { get; set; } = "";
    public List<string>? Conditions { get; set; }
    public List<string>? CurrentMedications { get; set; }
    public List<string>? Allergies { get; set; }
    public string? KidneyFunction { get; set; }
    public string? LiverFunction { get; set; }
}

public class PrescriptionAnalysis
{
    public List<MedicineAnalysisItem>? Medicines { get; set; }
    public List<DrugInteraction>? Interactions { get; set; }
    public List<TimingRecommendation>? TimingRecommendations { get; set; }
    public List<string>? FoodInteractions { get; set; }
    public List<string>? SideEffectsToWatch { get; set; }
    public List<string>? Concerns { get; set; }
    public List<string>? QuestionsForDoctor { get; set; }
    public string? RawAnalysis { get; set; }
}

public class MedicineAnalysisItem
{
    public string Name { get; set; } = "";
    public string? Purpose { get; set; }
    public string? DosageAssessment { get; set; }
    public string? DurationAssessment { get; set; }
}

public class TimingRecommendation
{
    public string Medicine { get; set; } = "";
    public string WhenToTake { get; set; } = "";
    public string? WithFood { get; set; }
    public string? SpecialInstructions { get; set; }
}

public class DosageRecommendation
{
    public string MedicineName { get; set; } = "";
    public string? RecommendedDose { get; set; }
    public string? Frequency { get; set; }
    public string? MaxDailyDose { get; set; }
    public List<string>? Adjustments { get; set; }
    public List<string>? Monitoring { get; set; }
    public string? Rationale { get; set; }
    public string? RawResponse { get; set; }
}

public class ChatMessage
{
    public bool IsUser { get; set; }
    public string Content { get; set; } = "";
    public DateTime Timestamp { get; set; }
}

public class ChatResponse
{
    public string Answer { get; set; } = "";
    public string? Disclaimer { get; set; }
}
