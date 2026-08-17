using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Suhamai.Api.Services;

/// <summary>
/// Clinical Decision Support Service (CDSS)
/// Analyzes clinical findings from OCR and provides:
/// - Differential diagnosis with confidence levels
/// - Treatment protocols with step-by-step procedures
/// - Medicine suggestions with dosing
/// - Lab tests with urgency levels
/// - Admission criteria and red flags
/// - Referral recommendations
/// </summary>
public class ClinicalDecisionSupportService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ClinicalDecisionSupportService> _logger;
    private readonly ClaudeSettings _settings;
    private readonly IGeminiOcrService _ocrService;
    private readonly ISponsoredContentService _sponsoredService;

    private const string CLAUDE_API_URL = "https://api.anthropic.com/v1/messages";
    private const string CLAUDE_MODEL = "claude-sonnet-4-20250514";
    private const string API_VERSION = "2023-06-01";

    public ClinicalDecisionSupportService(
        HttpClient httpClient,
        IOptions<ClaudeSettings> settings,
        IGeminiOcrService ocrService,
        ISponsoredContentService sponsoredService,
        ILogger<ClinicalDecisionSupportService> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _ocrService = ocrService;
        _sponsoredService = sponsoredService;
        _logger = logger;

        _httpClient.DefaultRequestHeaders.Add("x-api-key", _settings.ApiKey);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", API_VERSION);
    }

    /// <summary>
    /// Complete clinical analysis pipeline:
    /// 1. OCR extraction from handwritten notes
    /// 2. AI clinical analysis
    /// 3. Add sponsored content for medicines/labs
    /// </summary>
    public async Task<ClinicalAnalysisResponse> AnalyzeClinicalNotesAsync(
        byte[] imageBytes,
        string mimeType,
        PatientDemographics? patient = null,
        string? doctorSpecialty = null)
    {
        try
        {
            // Step 1: OCR - Extract text from handwritten notes
            _logger.LogInformation("Step 1: Extracting text from clinical notes via OCR");
            var ocrResult = await _ocrService.ExtractTextAsync(imageBytes, mimeType);

            if (string.IsNullOrWhiteSpace(ocrResult.ExtractedText))
            {
                return new ClinicalAnalysisResponse
                {
                    Success = false,
                    Error = "Could not extract text from image. Please ensure the image is clear and readable."
                };
            }

            // Step 2: Parse clinical findings from OCR text
            _logger.LogInformation("Step 2: Parsing clinical findings");
            var clinicalFindings = await ParseClinicalFindingsAsync(ocrResult.ExtractedText);

            // Step 3: Generate comprehensive clinical analysis
            _logger.LogInformation("Step 3: Generating clinical decision support analysis");
            var analysis = await GenerateClinicalAnalysisAsync(clinicalFindings, patient, doctorSpecialty);

            // Step 4: Add sponsored content for medicines and labs
            if (analysis.RecommendedMedicines?.Any() == true)
            {
                foreach (var medicine in analysis.RecommendedMedicines.Take(5))
                {
                    medicine.SponsoredAlternatives = await _sponsoredService
                        .GetSponsoredBrandsAsync(medicine.GenericName, "doctor", null);
                }
            }

            return new ClinicalAnalysisResponse
            {
                Success = true,
                OcrResult = new OcrResultSummary
                {
                    ExtractedText = ocrResult.ExtractedText,
                    Confidence = ocrResult.Confidence
                },
                ParsedFindings = clinicalFindings,
                Analysis = analysis,
                GeneratedAt = DateTime.UtcNow,
                Disclaimer = CLINICAL_DISCLAIMER
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in clinical analysis pipeline");
            return new ClinicalAnalysisResponse
            {
                Success = false,
                Error = "An error occurred during clinical analysis. Please try again."
            };
        }
    }

    /// <summary>
    /// Analyze pre-extracted clinical text (when OCR is done separately)
    /// </summary>
    public async Task<ClinicalAnalysisResponse> AnalyzeClinicalTextAsync(
        string clinicalText,
        PatientDemographics? patient = null,
        string? doctorSpecialty = null)
    {
        var clinicalFindings = await ParseClinicalFindingsAsync(clinicalText);
        var analysis = await GenerateClinicalAnalysisAsync(clinicalFindings, patient, doctorSpecialty);

        return new ClinicalAnalysisResponse
        {
            Success = true,
            ParsedFindings = clinicalFindings,
            Analysis = analysis,
            GeneratedAt = DateTime.UtcNow,
            Disclaimer = CLINICAL_DISCLAIMER
        };
    }

    /// <summary>
    /// Parse clinical findings from OCR text
    /// </summary>
    private async Task<ParsedClinicalFindings> ParseClinicalFindingsAsync(string ocrText)
    {
        var prompt = $"""
            Parse the following clinical notes and extract structured information.
            
            CLINICAL NOTES:
            {ocrText}
            
            Extract and structure the following:
            
            1. CHIEF COMPLAINTS
               - Main symptoms
               - Duration of each symptom
               - Severity (mild/moderate/severe)
            
            2. HISTORY OF PRESENT ILLNESS (HPI)
               - Onset (sudden/gradual)
               - Location
               - Duration
               - Character/quality
               - Aggravating factors
               - Relieving factors
               - Associated symptoms
            
            3. PAST MEDICAL HISTORY
               - Known diseases
               - Previous surgeries
               - Allergies
               - Current medications
            
            4. VITAL SIGNS (if mentioned)
               - Blood pressure
               - Heart rate
               - Temperature
               - Respiratory rate
               - SpO2
               - Weight/Height/BMI
            
            5. PHYSICAL EXAMINATION FINDINGS
               - General appearance
               - System-wise findings
               - Abnormal findings
            
            6. PRELIMINARY ASSESSMENT
               - Doctor's initial impression if mentioned
            
            Return as structured JSON.
            """;

        var response = await SendClaudeRequestAsync(prompt, PARSING_SYSTEM_PROMPT);
        return ParseClinicalFindingsResponse(response, ocrText);
    }

    /// <summary>
    /// Generate comprehensive clinical analysis with AI
    /// </summary>
    private async Task<ClinicalAnalysis> GenerateClinicalAnalysisAsync(
        ParsedClinicalFindings findings,
        PatientDemographics? patient,
        string? doctorSpecialty)
    {
        var patientContext = patient != null
            ? $"""
                PATIENT DEMOGRAPHICS:
                - Age: {patient.Age} years
                - Gender: {patient.Gender}
                - Weight: {patient.WeightKg} kg
                - Known Allergies: {string.Join(", ", patient.Allergies ?? new List<string> { "None reported" })}
                - Comorbidities: {string.Join(", ", patient.Comorbidities ?? new List<string> { "None reported" })}
                - Current Medications: {string.Join(", ", patient.CurrentMedications ?? new List<string> { "None" })}
                - Pregnancy Status: {patient.PregnancyStatus ?? "Not applicable"}
                """
            : "";

        var prompt = $"""
            You are an expert clinical decision support system. Analyze the following clinical findings and provide comprehensive guidance.
            
            {patientContext}
            
            CHIEF COMPLAINTS:
            {JsonSerializer.Serialize(findings.ChiefComplaints)}
            
            HISTORY OF PRESENT ILLNESS:
            {JsonSerializer.Serialize(findings.HistoryOfPresentIllness)}
            
            VITAL SIGNS:
            {JsonSerializer.Serialize(findings.VitalSigns)}
            
            PHYSICAL EXAMINATION:
            {JsonSerializer.Serialize(findings.PhysicalExamination)}
            
            PAST MEDICAL HISTORY:
            {JsonSerializer.Serialize(findings.PastMedicalHistory)}
            
            DOCTOR'S SPECIALTY: {doctorSpecialty ?? "General Practice"}
            
            Provide a comprehensive clinical decision support analysis including:
            
            ## 1. DIFFERENTIAL DIAGNOSIS
            List top 5-7 differential diagnoses with:
            - Diagnosis name
            - ICD-10 code
            - Probability/confidence (high/medium/low with percentage)
            - Key supporting findings
            - Key findings against
            - Severity assessment
            
            ## 2. RECOMMENDED INVESTIGATIONS
            ### Laboratory Tests
            For each test:
            - Test name
            - Urgency (stat/urgent/routine)
            - Purpose (what are we looking for)
            - Expected findings if diagnosis is correct
            
            ### Imaging Studies
            - Type of imaging
            - Views/protocol
            - Urgency
            - What to look for
            
            ### Other Investigations
            - ECG, Echo, etc. if needed
            
            ## 3. TREATMENT PROTOCOL
            Step-by-step treatment plan:
            
            ### Immediate Management (First 1-4 hours)
            - Emergency interventions if needed
            - Stabilization measures
            - Initial medications
            
            ### Short-term Management (24-72 hours)
            - Main treatment
            - Monitoring parameters
            - Expected response
            
            ### Long-term Management
            - Maintenance therapy
            - Lifestyle modifications
            - Follow-up schedule
            
            ## 4. MEDICATION RECOMMENDATIONS
            For each medication:
            - Generic name
            - Drug class
            - Indication for this case
            - Recommended dose (with patient-specific adjustments)
            - Route and frequency
            - Duration
            - Key monitoring
            - Important drug interactions to watch
            - Alternatives if this doesn't work
            
            ## 5. ADMISSION CRITERIA
            - Should this patient be admitted? (Yes/No/Consider)
            - Level of care needed (ICU/HDU/Ward/Observation/OPD)
            - Admission criteria met
            - Reasons for admission if applicable
            - Safe discharge criteria if OPD
            
            ## 6. RED FLAGS & WARNING SIGNS
            - Critical findings that need immediate attention
            - Signs of deterioration to watch for
            - When to escalate care
            - When to call specialist
            
            ## 7. SPECIALIST REFERRALS
            - Specialties to involve
            - Urgency of referral
            - Specific questions for specialist
            
            ## 8. PATIENT EDUCATION
            - Key points to explain to patient
            - Warning signs patient should watch for
            - When to return to hospital
            - Lifestyle advice
            
            ## 9. FOLLOW-UP PLAN
            - Timing of follow-up
            - What to assess at follow-up
            - Tests to repeat
            
            ## 10. CLINICAL GUIDELINES REFERENCE
            - Relevant clinical guidelines (ACG, AHA, WHO, etc.)
            - Evidence level for recommendations
            
            Format the response as detailed JSON.
            """;

        var response = await SendClaudeRequestAsync(prompt, CLINICAL_ANALYSIS_SYSTEM_PROMPT);
        return ParseClinicalAnalysisResponse(response);
    }

    /// <summary>
    /// Get specific treatment protocol for a diagnosis
    /// </summary>
    public async Task<TreatmentProtocol> GetTreatmentProtocolAsync(
        string diagnosis,
        PatientDemographics? patient = null)
    {
        var prompt = $"""
            Provide a detailed, step-by-step treatment protocol for: {diagnosis}
            
            {(patient != null ? $"Patient: {patient.Age}yo {patient.Gender}, Weight: {patient.WeightKg}kg" : "")}
            {(patient?.Comorbidities?.Any() == true ? $"Comorbidities: {string.Join(", ", patient.Comorbidities)}" : "")}
            
            Include:
            
            1. DIAGNOSTIC CONFIRMATION
               - Criteria for definitive diagnosis
               - Tests to confirm
            
            2. SEVERITY ASSESSMENT
               - How to grade severity
               - Scoring systems (if applicable)
            
            3. TREATMENT ALGORITHM (Flowchart style)
               - Decision points
               - Treatment based on severity
               - When to escalate
            
            4. PHARMACOTHERAPY
               - First-line drugs with exact dosing
               - Second-line options
               - Adjunct therapies
               - Duration of treatment
            
            5. NON-PHARMACOLOGICAL MANAGEMENT
               - Procedures if needed
               - Supportive care
               - Diet modifications
               - Activity restrictions
            
            6. MONITORING
               - Parameters to monitor
               - Frequency
               - Target values
            
            7. COMPLICATIONS
               - Possible complications
               - How to identify early
               - Management of complications
            
            8. PROGNOSIS
               - Expected outcome with treatment
               - Factors affecting prognosis
            
            9. DISCHARGE CRITERIA
               - When is patient ready for discharge
               - Discharge medications
               - Follow-up instructions
            
            Format as detailed JSON.
            """;

        var response = await SendClaudeRequestAsync(prompt, TREATMENT_PROTOCOL_SYSTEM_PROMPT);
        return ParseTreatmentProtocol(response, diagnosis);
    }

    /// <summary>
    /// Check admission criteria for a specific condition
    /// </summary>
    public async Task<AdmissionAssessment> AssessAdmissionNeedAsync(
        string diagnosis,
        VitalSigns? vitals,
        List<string>? symptoms,
        PatientDemographics? patient)
    {
        var prompt = $"""
            Assess whether hospital admission is needed for:
            
            DIAGNOSIS: {diagnosis}
            
            VITAL SIGNS:
            {(vitals != null ? JsonSerializer.Serialize(vitals) : "Not provided")}
            
            SYMPTOMS:
            {(symptoms != null ? string.Join(", ", symptoms) : "Not specified")}
            
            PATIENT:
            {(patient != null ? $"Age: {patient.Age}, Gender: {patient.Gender}" : "Demographics not provided")}
            {(patient?.Comorbidities?.Any() == true ? $"Comorbidities: {string.Join(", ", patient.Comorbidities)}" : "")}
            
            Provide:
            
            1. ADMISSION DECISION
               - Recommendation: Admit / Consider Admission / Observe / OPD Management
               - Confidence level
            
            2. LEVEL OF CARE
               - ICU / HDU / Ward / Observation Unit / OPD
               - Reason for recommended level
            
            3. ADMISSION CRITERIA MET
               - List specific criteria that indicate admission
               - Standard scoring systems applied (NEWS, qSOFA, etc.)
            
            4. ADMISSION CRITERIA NOT MET
               - Factors favoring outpatient management
            
            5. IF ADMITTING
               - Key interventions needed
               - Monitoring requirements
               - Expected length of stay
            
            6. IF NOT ADMITTING
               - Safe discharge criteria
               - Red flags to return
               - Follow-up plan
               - Home management instructions
            
            7. MEDICO-LEGAL CONSIDERATIONS
               - Documentation requirements
               - Informed consent needed
               - High-risk discharge considerations
            
            Format as JSON.
            """;

        var response = await SendClaudeRequestAsync(prompt, ADMISSION_SYSTEM_PROMPT);
        return ParseAdmissionAssessment(response);
    }

    #region Private Methods

    private async Task<string> SendClaudeRequestAsync(string userMessage, string systemPrompt)
    {
        var request = new
        {
            model = CLAUDE_MODEL,
            max_tokens = 8192,
            system = systemPrompt,
            messages = new[]
            {
                new { role = "user", content = userMessage }
            }
        };

        var json = JsonSerializer.Serialize(request);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(CLAUDE_API_URL, content);
        var responseBody = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Claude API error: {StatusCode} - {Body}", response.StatusCode, responseBody);
            throw new Exception($"API Error: {response.StatusCode}");
        }

        var claudeResponse = JsonSerializer.Deserialize<ClaudeApiResponse>(responseBody,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        return claudeResponse?.Content?.FirstOrDefault(c => c.Type == "text")?.Text ?? "";
    }

    private ParsedClinicalFindings ParseClinicalFindingsResponse(string response, string originalText)
    {
        try
        {
            var json = ExtractJson(response);
            var findings = JsonSerializer.Deserialize<ParsedClinicalFindings>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return findings ?? new ParsedClinicalFindings { RawText = originalText };
        }
        catch
        {
            return new ParsedClinicalFindings { RawText = originalText, RawResponse = response };
        }
    }

    private ClinicalAnalysis ParseClinicalAnalysisResponse(string response)
    {
        try
        {
            var json = ExtractJson(response);
            return JsonSerializer.Deserialize<ClinicalAnalysis>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new ClinicalAnalysis();
        }
        catch
        {
            return new ClinicalAnalysis { RawAnalysis = response };
        }
    }

    private TreatmentProtocol ParseTreatmentProtocol(string response, string diagnosis)
    {
        try
        {
            var json = ExtractJson(response);
            var protocol = JsonSerializer.Deserialize<TreatmentProtocol>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return protocol ?? new TreatmentProtocol { Diagnosis = diagnosis };
        }
        catch
        {
            return new TreatmentProtocol { Diagnosis = diagnosis, RawResponse = response };
        }
    }

    private AdmissionAssessment ParseAdmissionAssessment(string response)
    {
        try
        {
            var json = ExtractJson(response);
            return JsonSerializer.Deserialize<AdmissionAssessment>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new AdmissionAssessment();
        }
        catch
        {
            return new AdmissionAssessment { RawResponse = response };
        }
    }

    private string ExtractJson(string response)
    {
        response = response.Replace("```json", "").Replace("```", "").Trim();
        var jsonStart = response.IndexOf('{');
        var jsonEnd = response.LastIndexOf('}');
        if (jsonStart >= 0 && jsonEnd > jsonStart)
            return response.Substring(jsonStart, jsonEnd - jsonStart + 1);
        return response;
    }

    #endregion

    #region System Prompts

    private const string PARSING_SYSTEM_PROMPT = """
        You are a medical documentation expert. Parse clinical notes accurately.
        
        GUIDELINES:
        1. Extract information exactly as written
        2. Use standard medical terminology
        3. Convert abbreviations to full forms
        4. Flag unclear or illegible portions
        5. Maintain clinical accuracy
        
        Common abbreviations to recognize:
        - c/o = complains of
        - h/o = history of
        - k/c/o = known case of
        - BP = blood pressure
        - PR = pulse rate
        - RR = respiratory rate
        - SpO2 = oxygen saturation
        - NAD = no abnormality detected
        - WNL = within normal limits
        - SOB = shortness of breath
        - GRBS = random blood sugar
        
        OUTPUT: Structured JSON with parsed clinical information.
        """;

    private const string CLINICAL_ANALYSIS_SYSTEM_PROMPT = """
        You are an expert Clinical Decision Support System used by physicians in India.
        Provide evidence-based clinical guidance following current medical standards.
        
        CRITICAL GUIDELINES:
        
        1. ACCURACY: Base all recommendations on current clinical evidence and guidelines
        2. SAFETY: Always err on the side of caution
        3. COMPLETENESS: Consider all differential diagnoses
        4. PATIENT-SPECIFIC: Adjust for age, comorbidities, allergies
        5. PRACTICAL: Provide actionable, specific recommendations
        6. DOSING: Give exact doses, not ranges, adjusted for patient
        7. INDIAN CONTEXT: Consider drug availability in India
        
        DIFFERENTIAL DIAGNOSIS:
        - List most likely diagnosis first
        - Include ICD-10 codes
        - Explain reasoning
        
        MEDICATIONS:
        - Use generic names
        - Provide exact dosing (mg/kg or fixed dose)
        - Consider renal/hepatic adjustment
        - Check for drug interactions
        - Note pregnancy/lactation safety
        
        INVESTIGATIONS:
        - Order from simple to complex
        - Justify each test
        - Note urgency level
        
        RED FLAGS:
        - Be explicit about danger signs
        - Specify when to escalate
        
        DISCLAIMER: This is decision support only. Final clinical judgment rests with the treating physician.
        
        OUTPUT: Comprehensive JSON with all clinical recommendations.
        """;

    private const string TREATMENT_PROTOCOL_SYSTEM_PROMPT = """
        You are a clinical protocol expert. Provide step-by-step treatment guidelines.
        
        REQUIREMENTS:
        1. Follow evidence-based guidelines (WHO, ACG, AHA, etc.)
        2. Provide specific doses, not ranges
        3. Include monitoring parameters
        4. Address complications
        5. Suitable for Indian healthcare setting
        
        OUTPUT: Detailed treatment protocol in JSON format.
        """;

    private const string ADMISSION_SYSTEM_PROMPT = """
        You are a hospital admission assessment expert.
        Evaluate admission criteria objectively.
        
        Consider:
        1. Clinical severity
        2. Risk of deterioration
        3. Need for monitoring
        4. IV medications needed
        5. Social factors
        6. Resource availability
        
        Use standard scoring systems where applicable:
        - NEWS (National Early Warning Score)
        - qSOFA for sepsis
        - CURB-65 for pneumonia
        - etc.
        
        OUTPUT: Clear admission recommendation with justification.
        """;

    private const string CLINICAL_DISCLAIMER = """
        ⚠️ CLINICAL DECISION SUPPORT DISCLAIMER:
        
        This analysis is generated by AI for decision support purposes only.
        It is NOT a substitute for clinical judgment by a qualified physician.
        
        • All diagnoses are provisional and require clinical correlation
        • Drug doses should be verified before prescribing
        • Consider individual patient factors not captured in this analysis
        • Final treatment decisions rest with the treating physician
        • In case of emergency, follow standard emergency protocols
        
        This tool is meant to assist, not replace, the physician's clinical expertise.
        """;

    #endregion
}

// ============================================
// CLINICAL DATA MODELS
// ============================================

#region Response Models

public class ClinicalAnalysisResponse
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public OcrResultSummary? OcrResult { get; set; }
    public ParsedClinicalFindings? ParsedFindings { get; set; }
    public ClinicalAnalysis? Analysis { get; set; }
    public DateTime GeneratedAt { get; set; }
    public string? Disclaimer { get; set; }
}

public class OcrResultSummary
{
    public string ExtractedText { get; set; } = "";
    public double Confidence { get; set; }
}

#endregion

#region Parsed Clinical Findings

public class ParsedClinicalFindings
{
    public List<ChiefComplaint>? ChiefComplaints { get; set; }
    public HistoryOfPresentIllness? HistoryOfPresentIllness { get; set; }
    public PastMedicalHistory? PastMedicalHistory { get; set; }
    public VitalSigns? VitalSigns { get; set; }
    public PhysicalExamination? PhysicalExamination { get; set; }
    public string? PreliminaryAssessment { get; set; }
    public string? RawText { get; set; }
    public string? RawResponse { get; set; }
}

public class ChiefComplaint
{
    public string Symptom { get; set; } = "";
    public string? Duration { get; set; }
    public string? Severity { get; set; } // mild, moderate, severe
    public string? Onset { get; set; } // sudden, gradual
    public bool IsMainComplaint { get; set; }
}

public class HistoryOfPresentIllness
{
    public string? Onset { get; set; }
    public string? Location { get; set; }
    public string? Duration { get; set; }
    public string? Character { get; set; }
    public List<string>? AggravatingFactors { get; set; }
    public List<string>? RelievingFactors { get; set; }
    public List<string>? AssociatedSymptoms { get; set; }
    public string? Progression { get; set; }
    public string? PreviousEpisodes { get; set; }
    public string? TreatmentTried { get; set; }
}

public class PastMedicalHistory
{
    public List<string>? KnownDiseases { get; set; }
    public List<string>? PreviousSurgeries { get; set; }
    public List<string>? Allergies { get; set; }
    public List<CurrentMedication>? CurrentMedications { get; set; }
    public string? FamilyHistory { get; set; }
    public string? SocialHistory { get; set; }
    public string? ImmunizationStatus { get; set; }
}

public class CurrentMedication
{
    public string Name { get; set; } = "";
    public string? Dose { get; set; }
    public string? Frequency { get; set; }
    public string? Duration { get; set; }
    public string? Indication { get; set; }
}

public class VitalSigns
{
    public string? BloodPressure { get; set; }
    public int? SystolicBp { get; set; }
    public int? DiastolicBp { get; set; }
    public int? HeartRate { get; set; }
    public int? RespiratoryRate { get; set; }
    public decimal? Temperature { get; set; }
    public string? TemperatureUnit { get; set; } // C or F
    public int? SpO2 { get; set; }
    public decimal? WeightKg { get; set; }
    public decimal? HeightCm { get; set; }
    public decimal? Bmi { get; set; }
    public int? Grbs { get; set; } // Random blood sugar
    public string? PainScore { get; set; }
    public string? GcsScore { get; set; }
    public bool AreVitalsStable { get; set; }
    public List<string>? AbnormalVitals { get; set; }
}

public class PhysicalExamination
{
    public string? GeneralAppearance { get; set; }
    public string? Consciousness { get; set; }
    public bool? Pallor { get; set; }
    public bool? Icterus { get; set; }
    public bool? Cyanosis { get; set; }
    public bool? Clubbing { get; set; }
    public bool? Edema { get; set; }
    public bool? Lymphadenopathy { get; set; }
    public SystemExamination? Cardiovascular { get; set; }
    public SystemExamination? Respiratory { get; set; }
    public SystemExamination? Abdominal { get; set; }
    public SystemExamination? Neurological { get; set; }
    public SystemExamination? Musculoskeletal { get; set; }
    public SystemExamination? Skin { get; set; }
    public List<string>? SignificantFindings { get; set; }
}

public class SystemExamination
{
    public string? Inspection { get; set; }
    public string? Palpation { get; set; }
    public string? Percussion { get; set; }
    public string? Auscultation { get; set; }
    public List<string>? Findings { get; set; }
    public bool IsNormal { get; set; }
}

#endregion

#region Clinical Analysis Models

public class ClinicalAnalysis
{
    public List<DifferentialDiagnosis>? DifferentialDiagnoses { get; set; }
    public RecommendedInvestigations? RecommendedInvestigations { get; set; }
    public TreatmentPlan? TreatmentPlan { get; set; }
    public List<MedicineRecommendation>? RecommendedMedicines { get; set; }
    public AdmissionAssessment? AdmissionAssessment { get; set; }
    public List<RedFlag>? RedFlags { get; set; }
    public List<SpecialistReferral>? SpecialistReferrals { get; set; }
    public PatientEducation? PatientEducation { get; set; }
    public FollowUpPlan? FollowUpPlan { get; set; }
    public List<ClinicalGuideline>? RelevantGuidelines { get; set; }
    public string? ClinicalSummary { get; set; }
    public string? RawAnalysis { get; set; }
}

public class DifferentialDiagnosis
{
    public int Rank { get; set; }
    public string Diagnosis { get; set; } = "";
    public string? Icd10Code { get; set; }
    public string Probability { get; set; } = ""; // high, medium, low
    public int? ConfidencePercent { get; set; }
    public List<string>? SupportingFindings { get; set; }
    public List<string>? FindingsAgainst { get; set; }
    public string? Severity { get; set; } // mild, moderate, severe, critical
    public string? Urgency { get; set; } // emergency, urgent, routine
    public string? Reasoning { get; set; }
    public bool IsMostLikely { get; set; }
}

public class RecommendedInvestigations
{
    public List<LabTest>? LaboratoryTests { get; set; }
    public List<ImagingStudy>? ImagingStudies { get; set; }
    public List<OtherInvestigation>? OtherInvestigations { get; set; }
    public List<string>? ImmediateTests { get; set; }
    public string? InvestigationRationale { get; set; }
}

public class LabTest
{
    public string TestName { get; set; } = "";
    public string? TestCode { get; set; }
    public string Urgency { get; set; } = ""; // stat, urgent, routine
    public string? Purpose { get; set; }
    public string? ExpectedFindingIfPositive { get; set; }
    public string? NormalRange { get; set; }
    public string? Sample { get; set; } // blood, urine, etc.
    public decimal? ApproximateCost { get; set; }
    public string? TurnaroundTime { get; set; }
    public bool IsCritical { get; set; }
    
    // Sponsored content for lab partnerships
    public List<SponsoredLab>? SponsoredLabs { get; set; }
}

public class SponsoredLab
{
    public string LabName { get; set; } = "";
    public string? Location { get; set; }
    public decimal? Price { get; set; }
    public string? Discount { get; set; }
    public string? BookingLink { get; set; }
    public string? HomeCollectionAvailable { get; set; }
    public bool IsSponsored { get; set; } = true;
}

public class ImagingStudy
{
    public string StudyType { get; set; } = ""; // X-ray, CT, MRI, USG, etc.
    public string? Region { get; set; }
    public string? Views { get; set; }
    public string? Protocol { get; set; }
    public string Urgency { get; set; } = "";
    public string? WhatToLookFor { get; set; }
    public string? ExpectedFindings { get; set; }
    public bool ContrastNeeded { get; set; }
    public string? Contraindications { get; set; }
    public decimal? ApproximateCost { get; set; }
}

public class OtherInvestigation
{
    public string Name { get; set; } = ""; // ECG, Echo, PFT, etc.
    public string? Type { get; set; }
    public string Urgency { get; set; } = "";
    public string? Purpose { get; set; }
    public string? ExpectedFindings { get; set; }
}

#endregion

#region Treatment Models

public class TreatmentPlan
{
    public ImmediateManagement? ImmediateManagement { get; set; }
    public ShortTermManagement? ShortTermManagement { get; set; }
    public LongTermManagement? LongTermManagement { get; set; }
    public List<TreatmentStep>? TreatmentAlgorithm { get; set; }
    public NonPharmacological? NonPharmacological { get; set; }
    public MonitoringPlan? Monitoring { get; set; }
}

public class ImmediateManagement
{
    public string TimeFrame { get; set; } = "0-4 hours";
    public bool IsEmergency { get; set; }
    public List<string>? EmergencyInterventions { get; set; }
    public List<string>? StabilizationMeasures { get; set; }
    public List<MedicineRecommendation>? InitialMedications { get; set; }
    public List<string>? MonitoringNeeded { get; set; }
    public string? DispositionDecision { get; set; }
}

public class ShortTermManagement
{
    public string TimeFrame { get; set; } = "24-72 hours";
    public List<string>? MainTreatments { get; set; }
    public List<MedicineRecommendation>? Medications { get; set; }
    public List<string>? Procedures { get; set; }
    public List<string>? MonitoringParameters { get; set; }
    public string? ExpectedResponse { get; set; }
    public string? EscalationCriteria { get; set; }
}

public class LongTermManagement
{
    public string TimeFrame { get; set; } = "Weeks to months";
    public List<MedicineRecommendation>? MaintenanceTherapy { get; set; }
    public List<string>? LifestyleModifications { get; set; }
    public List<string>? PreventiveMeasures { get; set; }
    public string? FollowUpSchedule { get; set; }
    public string? Prognosis { get; set; }
}

public class TreatmentStep
{
    public int StepNumber { get; set; }
    public string Description { get; set; } = "";
    public string? Condition { get; set; } // When to apply this step
    public string? Action { get; set; }
    public string? NextStep { get; set; }
    public string? AlternativeIfFails { get; set; }
}

public class NonPharmacological
{
    public List<string>? Procedures { get; set; }
    public List<string>? SupportiveCare { get; set; }
    public List<string>? DietaryAdvice { get; set; }
    public List<string>? ActivityRestrictions { get; set; }
    public List<string>? PhysicalTherapy { get; set; }
}

public class MonitoringPlan
{
    public List<MonitoringParameter>? Parameters { get; set; }
    public string? Frequency { get; set; }
    public List<string>? TargetValues { get; set; }
    public List<string>? ActionThresholds { get; set; }
}

public class MonitoringParameter
{
    public string Parameter { get; set; } = "";
    public string Frequency { get; set; } = "";
    public string? TargetValue { get; set; }
    public string? ActionIfAbnormal { get; set; }
}

#endregion

#region Medicine Recommendation Models

public class MedicineRecommendation
{
    public string GenericName { get; set; } = "";
    public string? DrugClass { get; set; }
    public string? Indication { get; set; }
    public DoseRecommendation? Dose { get; set; }
    public string? Route { get; set; }
    public string? Frequency { get; set; }
    public string? Duration { get; set; }
    public string? Timing { get; set; } // before/after meals, bedtime, etc.
    public List<string>? KeyMonitoring { get; set; }
    public List<string>? ImportantInteractions { get; set; }
    public List<string>? SideEffectsToWatch { get; set; }
    public List<string>? Contraindications { get; set; }
    public string? PregnancySafety { get; set; }
    public string? RenalAdjustment { get; set; }
    public string? HepaticAdjustment { get; set; }
    public List<string>? Alternatives { get; set; }
    public string? WhenToSwitch { get; set; }
    public int Priority { get; set; } // 1 = first-line, 2 = second-line
    public bool IsEssential { get; set; }
    
    // Sponsored alternatives (for revenue)
    public List<SponsoredBrand>? SponsoredAlternatives { get; set; }
}

public class DoseRecommendation
{
    public string RecommendedDose { get; set; } = "";
    public string? DosePerKg { get; set; }
    public string? MaxDose { get; set; }
    public string? LoadingDose { get; set; }
    public string? MaintenanceDose { get; set; }
    public string? PediatricDose { get; set; }
    public string? GeriatricDose { get; set; }
    public string? RenalDose { get; set; }
    public string? Calculation { get; set; }
}

#endregion

#region Admission Assessment Models

public class AdmissionAssessment
{
    public string Recommendation { get; set; } = ""; // Admit, Consider, Observe, OPD
    public string? Confidence { get; set; }
    public string? LevelOfCare { get; set; } // ICU, HDU, Ward, Observation
    public List<string>? AdmissionCriteriaMet { get; set; }
    public List<string>? CriteriaNotMet { get; set; }
    public ScoringAssessment? ScoringAssessment { get; set; }
    public IfAdmitting? IfAdmitting { get; set; }
    public IfNotAdmitting? IfNotAdmitting { get; set; }
    public List<string>? MedicoLegalConsiderations { get; set; }
    public string? RawResponse { get; set; }
}

public class ScoringAssessment
{
    public string? NewsScore { get; set; }
    public string? QsofaScore { get; set; }
    public string? OtherScore { get; set; }
    public string? Interpretation { get; set; }
}

public class IfAdmitting
{
    public List<string>? KeyInterventions { get; set; }
    public List<string>? MonitoringRequired { get; set; }
    public string? ExpectedLengthOfStay { get; set; }
    public List<string>? OrdersToWrite { get; set; }
    public string? DischargeCriteria { get; set; }
}

public class IfNotAdmitting
{
    public List<string>? SafeDischargeCriteria { get; set; }
    public List<string>? RedFlagsToReturn { get; set; }
    public List<string>? HomeManagement { get; set; }
    public string? FollowUpTiming { get; set; }
    public List<string>? PrescriptionsToGive { get; set; }
}

#endregion

#region Other Clinical Models

public class RedFlag
{
    public string Finding { get; set; } = "";
    public string Severity { get; set; } = ""; // critical, high, medium
    public string? Implication { get; set; }
    public string? ImmediateAction { get; set; }
    public string? TimeToAct { get; set; }
    public bool RequiresEscalation { get; set; }
}

public class SpecialistReferral
{
    public string Specialty { get; set; } = "";
    public string Urgency { get; set; } = ""; // immediate, urgent, routine
    public string? Reason { get; set; }
    public List<string>? QuestionsForSpecialist { get; set; }
    public string? ExpectedIntervention { get; set; }
}

public class PatientEducation
{
    public List<string>? KeyPointsToExplain { get; set; }
    public List<string>? WarningSignsToWatch { get; set; }
    public List<string>? WhenToReturnToHospital { get; set; }
    public List<string>? LifestyleAdvice { get; set; }
    public List<string>? MedicationInstructions { get; set; }
    public List<string>? DietaryGuidance { get; set; }
    public List<string>? ActivityRestrictions { get; set; }
}

public class FollowUpPlan
{
    public string? Timing { get; set; }
    public List<string>? WhatToAssess { get; set; }
    public List<string>? TestsToRepeat { get; set; }
    public List<string>? ExpectedProgress { get; set; }
    public string? WhenToDischarge { get; set; }
}

public class ClinicalGuideline
{
    public string Name { get; set; } = "";
    public string? Organization { get; set; }
    public string? Year { get; set; }
    public string? Recommendation { get; set; }
    public string? EvidenceLevel { get; set; }
    public string? Link { get; set; }
}

public class TreatmentProtocol
{
    public string Diagnosis { get; set; } = "";
    public DiagnosticConfirmation? DiagnosticConfirmation { get; set; }
    public SeverityAssessment? SeverityAssessment { get; set; }
    public List<TreatmentStep>? TreatmentAlgorithm { get; set; }
    public PharmacotherapyProtocol? Pharmacotherapy { get; set; }
    public NonPharmacological? NonPharmacological { get; set; }
    public MonitoringPlan? Monitoring { get; set; }
    public List<Complication>? PossibleComplications { get; set; }
    public PrognosisInfo? Prognosis { get; set; }
    public DischargeCriteria? DischargeCriteria { get; set; }
    public string? RawResponse { get; set; }
}

public class DiagnosticConfirmation
{
    public List<string>? DefinitiveCriteria { get; set; }
    public List<string>? ConfirmatoryTests { get; set; }
    public string? GoldStandard { get; set; }
}

public class SeverityAssessment
{
    public List<SeverityGrade>? Grades { get; set; }
    public string? ScoringSystem { get; set; }
    public string? HowToAssess { get; set; }
}

public class SeverityGrade
{
    public string Grade { get; set; } = "";
    public string? Criteria { get; set; }
    public string? Management { get; set; }
}

public class PharmacotherapyProtocol
{
    public List<MedicineRecommendation>? FirstLine { get; set; }
    public List<MedicineRecommendation>? SecondLine { get; set; }
    public List<MedicineRecommendation>? AdjunctTherapy { get; set; }
    public string? DurationOfTherapy { get; set; }
    public string? WhenToEscalate { get; set; }
}

public class Complication
{
    public string Name { get; set; } = "";
    public string? Incidence { get; set; }
    public List<string>? EarlySigns { get; set; }
    public string? Management { get; set; }
    public string? Prevention { get; set; }
}

public class PrognosisInfo
{
    public string? ExpectedOutcome { get; set; }
    public string? RecoveryTime { get; set; }
    public List<string>? FactorsAffecting { get; set; }
    public string? MortalityRate { get; set; }
}

public class DischargeCriteria
{
    public List<string>? ClinicalCriteria { get; set; }
    public List<string>? LabCriteria { get; set; }
    public List<MedicineRecommendation>? DischargeMedications { get; set; }
    public List<string>? FollowUpInstructions { get; set; }
}

#endregion

#region Patient Demographics

public class PatientDemographics
{
    public int Age { get; set; }
    public string Gender { get; set; } = "";
    public decimal? WeightKg { get; set; }
    public decimal? HeightCm { get; set; }
    public List<string>? Allergies { get; set; }
    public List<string>? Comorbidities { get; set; }
    public List<string>? CurrentMedications { get; set; }
    public string? PregnancyStatus { get; set; }
    public string? RenalFunction { get; set; }
    public string? HepaticFunction { get; set; }
    public string? BloodGroup { get; set; }
}

#endregion
