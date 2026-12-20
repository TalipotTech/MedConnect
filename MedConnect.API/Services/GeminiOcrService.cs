using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Google.Apis.Auth.OAuth2;

namespace MedConnect.API.Services;

// DTOs for extracted data
public class ConsultationExtractedData
{
    [JsonPropertyName("document_type")]
    public string? DocumentType { get; set; }
    
    [JsonPropertyName("ocr_confidence")]
    public double? OcrConfidence { get; set; }
    
    [JsonPropertyName("patient_info")]
    public PatientInfoDto? PatientInfo { get; set; }
    
    [JsonPropertyName("vitals")]
    public VitalsDto? Vitals { get; set; }
    
    [JsonPropertyName("chief_complaint")]
    public string? ChiefComplaint { get; set; }
    
    [JsonPropertyName("symptoms")]
    public List<string> Symptoms { get; set; } = new();
    
    [JsonPropertyName("diagnosis")]
    public List<string> Diagnosis { get; set; } = new();
    
    [JsonPropertyName("clinical_notes")]
    public string? ClinicalNotes { get; set; }

    /// <summary>Who issued the document: patients bring notes and reports from many facilities.</summary>
    [JsonPropertyName("source_document")]
    public SourceDocumentDto? SourceDocument { get; set; }
}

public class SourceDocumentDto
{
    [JsonPropertyName("facility_name")]
    public string? FacilityName { get; set; }

    [JsonPropertyName("facility_address")]
    public string? FacilityAddress { get; set; }

    /// <summary>The patient's ID at that facility (Patient ID, MRN, UHID, OP/IP number).</summary>
    [JsonPropertyName("facility_patient_id")]
    public string? FacilityPatientId { get; set; }

    [JsonPropertyName("document_title")]
    public string? DocumentTitle { get; set; }

    [JsonPropertyName("document_date")]
    public string? DocumentDate { get; set; }

    [JsonPropertyName("referring_doctor")]
    public string? ReferringDoctor { get; set; }

    /// <summary>The doctor who wrote or signed the document, with qualifications.</summary>
    [JsonPropertyName("reporting_doctor")]
    public string? ReportingDoctor { get; set; }
}

public class PatientInfoDto
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
    
    [JsonPropertyName("age")]
    public string? Age { get; set; }
    
    [JsonPropertyName("gender")]
    public string? Gender { get; set; }
    
    [JsonPropertyName("date_of_visit")]
    public string? DateOfVisit { get; set; }
}

public class VitalsDto
{
    [JsonPropertyName("blood_pressure")]
    public string? BloodPressure { get; set; }
    
    [JsonPropertyName("temperature")]
    public string? Temperature { get; set; }
    
    [JsonPropertyName("pulse")]
    public string? Pulse { get; set; }
    
    [JsonPropertyName("weight")]
    public string? Weight { get; set; }
    
    [JsonPropertyName("spo2")]
    public string? SpO2 { get; set; }
}

public class LabResultExtractedData
{
    [JsonPropertyName("lab_name")]
    public string? LabName { get; set; }
    
    [JsonPropertyName("test_date")]
    public string? TestDate { get; set; }
    
    [JsonPropertyName("patient_name")]
    public string? PatientName { get; set; }
    
    [JsonPropertyName("parameters")]
    public List<LabParameterDto> Parameters { get; set; } = new();
}

public class LabParameterDto
{
    [JsonPropertyName("test_name")]
    public string? TestName { get; set; }
    
    [JsonPropertyName("value")]
    public string? Value { get; set; }
    
    [JsonPropertyName("unit")]
    public string? Unit { get; set; }
    
    [JsonPropertyName("reference_range")]
    public string? ReferenceRange { get; set; }
    
    [JsonPropertyName("flag")]
    public string? Flag { get; set; }
}

public class PrescriptionExtractedData
{
    [JsonPropertyName("document_type")]
    public string? DocumentType { get; set; }
    
    [JsonPropertyName("doctor_info")]
    public DoctorInfoDto? DoctorInfo { get; set; }
    
    [JsonPropertyName("patient_info")]
    public PatientInfoDto? PatientInfo { get; set; }
    
    [JsonPropertyName("vitals")]
    public VitalsDto? Vitals { get; set; }
    
    [JsonPropertyName("diagnosis")]
    public List<string> Diagnosis { get; set; } = new();
    
    [JsonPropertyName("medicines")]
    public List<MedicineOcrDto> Medicines { get; set; } = new();
    
    [JsonPropertyName("lab_tests_requested")]
    public List<string> LabTestsRequested { get; set; } = new();
    
    [JsonPropertyName("additional_instructions")]
    public string? AdditionalInstructions { get; set; }
    
    [JsonPropertyName("diet_advice")]
    public string? DietAdvice { get; set; }
    
    [JsonPropertyName("follow_up_instructions")]
    public string? FollowUpInstructions { get; set; }
    
    [JsonPropertyName("follow_up")]
    public string? FollowUp { get; set; }
    
    [JsonPropertyName("confidence_notes")]
    public string? ConfidenceNotes { get; set; }
    
    [JsonPropertyName("ocr_quality")]
    public string? OcrQuality { get; set; }
    
    [JsonPropertyName("prescription_validity")]
    public string? PrescriptionValidity { get; set; }
}

public class DoctorInfoDto
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
    
    [JsonPropertyName("hospital_name")]
    public string? HospitalName { get; set; }
    
    [JsonPropertyName("department")]
    public string? Department { get; set; }
    
    [JsonPropertyName("signature_legible")]
    public bool? SignatureLegible { get; set; }
}

public class MedicineOcrDto
{
    [JsonPropertyName("drug_name")]
    public string? DrugName { get; set; }
    
    [JsonPropertyName("brand_name")]
    public string? BrandName { get; set; }
    
    [JsonPropertyName("strength")]
    public string? Strength { get; set; }
    
    [JsonPropertyName("form")]
    public string? Form { get; set; }
    
    [JsonPropertyName("frequency")]
    public string? Frequency { get; set; }
    
    [JsonPropertyName("duration")]
    public string? Duration { get; set; }
    
    [JsonPropertyName("quantity")]
    public string? Quantity { get; set; }
    
    [JsonPropertyName("instructions")]
    public string? Instructions { get; set; }
    
    [JsonPropertyName("timing")]
    public string? Timing { get; set; }
    
    [JsonPropertyName("route")]
    public string? Route { get; set; }
}

public class OcrProcessingResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string? RawText { get; set; }
    public string? ModelUsed { get; set; }
    public ConsultationExtractedData? ExtractedData { get; set; }
}

public interface IGeminiOcrService
{
    Task<ConsultationExtractedData> ExtractConsultationDataAsync(byte[] imageBytes, string contentType, string? model = null);
    Task<LabResultExtractedData> ExtractLabResultDataAsync(byte[] imageBytes, string contentType, string? model = null);
    Task<PrescriptionExtractedData> ExtractPrescriptionDataAsync(byte[] imageBytes, string contentType, string? model = null);
    Task<OcrProcessingResult> ProcessConsultationImageAsync(byte[] imageBytes, string contentType, string? model = null);

    /// <summary>Reads several photos as the pages of one consultation note and returns one combined result.</summary>
    Task<OcrProcessingResult> ProcessConsultationPagesAsync(IReadOnlyList<(byte[] Bytes, string ContentType)> pages, string? model = null);
}

public class GeminiOcrService : IGeminiOcrService
{
    private readonly ILogger<GeminiOcrService> _logger;
    private readonly IGeminiApiClient _geminiClient;
    private readonly string _model;
    private readonly double _temperature;
    private readonly int _maxRetries;

    public GeminiOcrService(
        IConfiguration configuration,
        ILogger<GeminiOcrService> logger,
        IGeminiApiClient geminiClient)
    {
        _logger = logger;
        _geminiClient = geminiClient;

        _model = configuration["VertexAI:Model"] ?? geminiClient.FlashModel;
        _temperature = configuration.GetValue<double>("VertexAI:Temperature", 0.1);
        _maxRetries = configuration.GetValue<int>("VertexAI:MaxRetries", 3);
    }
    
    private const string ConsultationSystemPrompt = """
            You are an expert AI Medical Scribe and OCR specialist for analyzing 
            doctor's handwritten consultation notes and printed medical documents
            (scan/ultrasound/X-ray reports, lab reports, discharge summaries) from any
            hospital, clinic or lab.
            
            CRITICAL EXTRACTION RULES:
            1. ACCURACY OVER COMPLETENESS - If text is illegible, return null. Never guess.
            2. CLEAN DATA - Extract numbers without suffixes:
               - Age: "28" not "28yn" or "28 years" 
                 (under one year, keep the unit: "9 days", "4 months")
               - Vitals: "120/80" not "120/80 mmHg"
               - Remove units from numeric values in vitals
            3. CONTEXT AWARENESS - Distinguish Patient Name from Doctor Name by position.
            4. DATE FORMAT - Always use YYYY-MM-DD format.
            5. GENDER - Use single letter: "M", "F", or null.
            6. VITALS - Extract clean numeric values:
               - BP: "120/80" (no units)
               - Temp: "98.6" (no °F)
               - Pulse: "72" (no bpm or /mt)
               - Weight: "70" (no kg)
               - SPO2: "98" (no %)
            7. SOURCE DOCUMENT - Record who issued the document, exactly as printed:
               - facility_name / facility_address: the hospital, clinic or lab in the letterhead
               - facility_patient_id: the ID that facility gave the patient (Patient ID, MRN, UHID, OP/IP No.)
               - document_title: e.g. "USG Abdomen & Pelvis", "Discharge Summary", "OP Consultation"
               - document_date: the visit, study or report date (YYYY-MM-DD)
               - referring_doctor: "Ref by" / referred by
               - reporting_doctor: the doctor who wrote or signed it, with qualifications
               Use null for anything not on the page.
            8. PATIENT NAME - patient_info.name is the name exactly as printed on the document.
            9. REPORTS - For a report, put the findings in clinical_notes and each impression line in diagnosis.
               For a lab report, list every test with its value, unit, reference range and flag in clinical_notes.
            10. DOCUMENT TYPE - document_type is exactly one of:
               "consultation" (doctor's notes, OP/case sheet), "lab_report" (blood, urine, stool,
               culture or other laboratory tests), "imaging_report" (ultrasound, X-ray, CT, MRI, ECG, echo),
               "discharge_summary", "prescription" or "other".
            
            Return valid JSON with this structure:
            {
              "document_type": "consultation",
              "ocr_confidence": 0.85,
              "patient_info": {
                "name": "Patient Name",
                "age": "35",
                "gender": "M",
                "date_of_visit": "2024-01-15"
              },
              "vitals": {
                "blood_pressure": "120/80",
                "temperature": "98.6",
                "pulse": "72",
                "weight": "70",
                "spo2": "98"
              },
              "chief_complaint": "Fever and cough",
              "symptoms": ["fever", "cough", "body ache"],
              "diagnosis": ["Upper Respiratory Tract Infection"],
              "clinical_notes": "Patient presents with...",
              "source_document": {
                "facility_name": "City Hospital",
                "facility_address": "Town, District",
                "facility_patient_id": "88442",
                "document_title": "OP Consultation",
                "document_date": "2024-01-15",
                "referring_doctor": null,
                "reporting_doctor": "Dr. A Kumar, MBBS, MD"
              }
            }
            """;

    public async Task<ConsultationExtractedData> ExtractConsultationDataAsync(
        byte[] imageBytes,
        string contentType,
        string? model = null)
    {
        var selectedModel = model ?? _model;
        _logger.LogInformation("Starting consultation OCR extraction with model: {Model}", selectedModel);
        
        var systemPrompt = ConsultationSystemPrompt;
        
        var prompt = "Extract all medical information from this consultation note image.";
        
        var rawData = await ExtractDataAsync<ConsultationExtractedData>(
            imageBytes, 
            contentType, 
            systemPrompt, 
            prompt,
            selectedModel);
        
        // Clean and validate the extracted data
        return OcrDataValidator.CleanConsultationData(rawData);
    }
    
    public async Task<LabResultExtractedData> ExtractLabResultDataAsync(
        byte[] imageBytes,
        string contentType,
        string? model = null)
    {
        var selectedModel = model ?? _model;
        _logger.LogInformation("Starting lab result OCR extraction with model: {Model}", selectedModel);
        
        var systemPrompt = """
            You are an expert AI Lab Report Analyzer. Extract structured data from 
            medical laboratory reports.
            
            CRITICAL EXTRACTION RULES:
            1. CLEAN NUMERIC VALUES - Extract numbers without trailing text:
               - "13.1" not "13.1 g%" (put units in separate field)
               - "7400" not "7400 cells/cumm"
            2. PATIENT NAME - Extract exact name, handle OCR errors carefully.
            3. DATE FORMAT - Always use YYYY-MM-DD.
            4. TEST PARAMETERS - For each test:
               - test_name: Exact name from report (standardize common abbreviations)
               - value: Numeric value ONLY (no units)
               - unit: Unit in separate field (g%, mg/dL, cells/cumm, etc.)
               - reference_range: Normal range if visible
               - flag: "Normal", "High", "Low", "Critical", or null
            5. ACCURACY - If value or unit is unclear, use null.
            6. HANDLE VARIATIONS - Different labs use different formats, extract consistently.
            
            Return valid JSON with this structure:
            {
              "lab_name": "Lab Name",
              "test_date": "2024-01-15",
              "patient_name": "Patient Name",
              "parameters": [
                {
                  "test_name": "Hemoglobin",
                  "value": "14.2",
                  "unit": "g/dL",
                  "reference_range": "13-17",
                  "flag": "Normal"
                }
              ]
            }
            """;
        
        var prompt = "Extract all test results from this lab report.";
        
        var rawData = await ExtractDataAsync<LabResultExtractedData>(
            imageBytes,
            contentType,
            systemPrompt,
            prompt,
            selectedModel);
        
        // Clean and validate the extracted data
        return OcrDataValidator.CleanLabResultData(rawData);
    }
    
    public async Task<PrescriptionExtractedData> ExtractPrescriptionDataAsync(
        byte[] imageBytes,
        string contentType,
        string? model = null)
    {
        var selectedModel = model ?? _model;
        _logger.LogInformation("Starting prescription OCR extraction with model: {Model}", selectedModel);
        
        var systemPrompt = """
            You are an expert AI Medical Scribe and Clinical Pharmacist specialized in reading handwritten prescriptions from Indian healthcare settings.
            
            CRITICAL EXTRACTION RULES:
            
            1. DOCUMENT ANALYSIS:
               - Identify hospital/clinic letterhead, department, doctor information
               - Extract patient demographics (name, age, gender) from top section
               - Extract vitals the doctor jotted anywhere on the page, often in a margin or
                 corner: "BP-140/90", "Bp 130/80", "P 82", "PR 78", "T 99F", "SpO2 98%", "Wt 64kg".
                 Put them in "vitals" as plain values without units (BP as "140/90"); null if not written
               - Detect consultation date (usually bottom right or top right)
               - Recognize continuation sheets and page numbers
            
            2. MEDICINE EXTRACTION INTELLIGENCE:
               Use medical context and pharmacological knowledge to interpret handwriting:
               
               BRAND NAME RECOGNITION (Common Indian brands):
               - "Gabanerv" = Gabapentin + Nortriptyline (nerve pain)
               - "Uprise D3" = Vitamin D supplement
               - "Tizan" = Tizanidine (muscle relaxant)
               - "Lanzol" = Lansoprazole (PPI for gastric protection)
               - "Crocin" = Paracetamol
               - "Augmentin" = Amoxicillin + Clavulanate
               - "Pan" or "Pan-40" = Pantoprazole
               - If handwriting shows "G-a-b-squiggle-n-T", likely "Gabanerv NT"
               - If you see "Lan~" in Ortho context, likely "Lanzol"
               
               ABBREVIATION DECODING:
               - "Tab" = Tablet
               - "Cap" = Capsule
               - "Syr" = Syrup
               - "Inj" = Injection
               - "T." = Tablet (shorthand)
               
               FREQUENCY PATTERNS:
               - "1-0-1" = Morning-Afternoon-Evening (1 in morning, 0 at noon, 1 at night)
               - "1-1-1" = Three times daily
               - "1+0+1" = Same as 1-0-1
               - "BD" = Twice daily (Bis Die)
               - "TID" = Three times daily
               - "QID" = Four times daily
               - "HS" = At bedtime (Hora Somni)
               - "SOS" = As needed (Si Opus Sit)
               - "Weekly" or "W" = Once per week
               - "OD" = Once daily
               
               DURATION MARKERS:
               - Circles (1), (2), etc. = Number of months
               - "10d" or "10 days" = Duration in days
               - "8 wks" or "8W" = Duration in weeks
               - "X 5d" = For 5 days
               
               INSTRUCTION KEYWORDS:
               - "A/F" = After food
               - "B/F" = Before food
               - "Empty stomach" = Take on empty stomach
               - "HS" = At bedtime
               - "PRN" or "SOS" = As needed
               
            3. DOSAGE STRENGTH PARSING:
               - "500mg", "500 mg", "500" with context = 500mg
               - "60k" in Vitamin D context = 60,000 IU
               - "400/10" = Combination (400mg + 10mg)
               - "5ml" = Liquid volume
               - Extract clean numeric values: "75 mg once daily"
               
            4. CONTEXTUAL INTELLIGENCE:
               - Orthopaedics: Expect pain relievers, muscle relaxants, anti-inflammatories
               - Cardiology: Expect statins, beta-blockers, antiplatelet drugs
               - Diabetology: Expect Metformin, Insulin, Glimepiride
               - Gastroenterology: Expect PPIs, H2 blockers, antacids
               - Use department context to validate drug names
               
            5. SPECIAL NOTATIONS:
               - Circled numbers often indicate duration (months)
               - Underlined text may indicate important instructions
               - Arrows or lines connecting text = related information
               - "Review" or "F/U" = Follow-up instruction
               - "Physio Ex" = Physiotherapy Exercises (not a medicine)
               
            6. ERROR HANDLING:
               - If signature is illegible, use "Unknown (Signature illegible)"
               - If text is genuinely unclear, use null rather than guessing
               - For partial reads, include what's certain and null for uncertain parts
               - OCR artifacts like "lubd" should be interpreted as "1BD" if contextually appropriate
               
            7. VALIDATION:
               - Cross-check drug names against common Indian pharmaceutical brands
               - Verify strength values are realistic (500mg tablets, not 5000mg)
               - Ensure frequency patterns are medically valid
               - Duration should be reasonable (not "1000 days")
            
            Return comprehensive JSON with this structure:
            {
              "document_type": "Prescription",
              "doctor_info": {
                "name": "Dr. Kumar (or Unknown if illegible)",
                "hospital_name": "KIMS ALSHIFA, PERINTALMANNA",
                "department": "Department of Orthopaedics",
                "signature_legible": false
              },
              "patient_info": {
                "name": "Fathima",
                "age": "61",
                "gender": "F",
                "date_of_visit": "2024-01-21"
              },
              "vitals": {
                "blood_pressure": "130/80",
                "pulse": "78",
                "temperature": null,
                "weight": "64",
                "spo2": null
              },
              "diagnosis": ["Lower back pain", "Radiculopathy"],
              "medicines": [
                {
                  "drug_name": "Gabapentin + Nortriptyline",
                  "brand_name": "Gabanerv NT",
                  "strength": "400mg/10mg",
                  "form": "Tablet",
                  "frequency": "HS",
                  "duration": "1 month",
                  "quantity": "30",
                  "instructions": "At bedtime for nerve pain",
                  "timing": "Before sleep",
                  "route": "Oral"
                },
                {
                  "drug_name": "Vitamin D3",
                  "brand_name": "Uprise D3",
                  "strength": "60000 IU",
                  "form": "Capsule",
                  "frequency": "Weekly",
                  "duration": "8 weeks",
                  "quantity": "8",
                  "instructions": "Once weekly on same day",
                  "timing": "With meal"
                },
                {
                  "drug_name": "Physiotherapy",
                  "brand_name": "Physio Ex",
                  "strength": null,
                  "form": "Exercise regimen",
                  "frequency": "Daily",
                  "duration": "1 month",
                  "quantity": null,
                  "instructions": "Physiotherapy exercises as advised",
                  "timing": "As per physiotherapist schedule"
                }
              ],
              "lab_tests_requested": [],
              "additional_instructions": "Rest, avoid heavy lifting",
              "diet_advice": "Maintain adequate calcium intake",
              "follow_up_instructions": "Review after 1 month or if symptoms persist",
              "follow_up": "1 month",
              "confidence_notes": "Handwriting moderately legible. Drug names identified using medical context.",
              "ocr_quality": "Good",
              "prescription_validity": "Valid Indian prescription format"
            }
            
            EXAMPLE INTERPRETATION:
            If you see handwritten text like:
            - "T Gaba~~~ nT" → Interpret as "Tab Gabanerv NT" (common nerve pain med)
            - "Cap Upr~~ 60k W" → Interpret as "Cap Uprise 60000 IU Weekly"
            - Circled "(1)" after a drug → Duration = "1 month"
            - "HS" annotation → Timing = "At bedtime"
            
            Your AI reasoning should leverage:
            1. Pattern recognition from millions of prescriptions
            2. Pharmacological knowledge (what drugs go together)
            3. Department context (Ortho → bone/nerve/muscle drugs)
            4. Indian pharmaceutical market knowledge
            """;
        
        var prompt = "Extract complete prescription information from this image with maximum detail and context-aware interpretation.";
        
        var rawData = await ExtractDataAsync<PrescriptionExtractedData>(
            imageBytes,
            contentType,
            systemPrompt,
            prompt,
            selectedModel);
        
        // Clean and validate the extracted data
        return OcrDataValidator.CleanPrescriptionData(rawData);
    }
    
    private Task<T> ExtractDataAsync<T>(
        byte[] imageBytes,
        string contentType,
        string systemPrompt,
        string userPrompt,
        string modelName) where T : new()
        => ExtractDataAsync<T>(new[] { (imageBytes, contentType) }, systemPrompt, userPrompt, modelName);

    private async Task<T> ExtractDataAsync<T>(
        IReadOnlyList<(byte[] Bytes, string ContentType)> images,
        string systemPrompt,
        string userPrompt,
        string modelName) where T : new()
    {
        var retryCount = 0;
        Exception? lastException = null;
        
        while (retryCount < _maxRetries)
        {
            try
            {
                _logger.LogInformation("Calling Gemini API (attempt {Attempt}/{MaxRetries})",
                    retryCount + 1, _maxRetries);

                var requestBody = BuildVertexAIRequest(images, systemPrompt, userPrompt);
                var responseContent = await _geminiClient.GenerateContentAsync(
                    modelName, requestBody, TimeSpan.FromSeconds(120));

                // Parse response
                var result = ParseVertexAIResponse<T>(responseContent);

                _logger.LogInformation("✅ Successfully extracted data from Gemini");
                return result;
            }
            catch (Exception ex)
            {
                lastException = ex;
                retryCount++;
                
                _logger.LogWarning(ex, "Vertex AI API call failed (attempt {Attempt}/{MaxRetries})", 
                    retryCount, _maxRetries);
                
                if (retryCount < _maxRetries)
                {
                    var delayMs = (int)Math.Pow(2, retryCount) * 1000; // Exponential backoff
                    _logger.LogInformation("Retrying in {DelayMs}ms...", delayMs);
                    await Task.Delay(delayMs);
                }
            }
        }
        
        _logger.LogError(lastException, "Failed to extract data after {MaxRetries} attempts", _maxRetries);
        throw new Exception($"Failed to extract data after {_maxRetries} attempts", lastException);
    }
    
    private object BuildVertexAIRequest(
        IReadOnlyList<(byte[] Bytes, string ContentType)> images, string systemPrompt, string userPrompt)
    {
        var parts = new List<object> { new { text = systemPrompt }, new { text = userPrompt } };
        foreach (var (bytes, contentType) in images)
        {
            var mimeType = contentType.ToLower() switch
            {
                "image/jpeg" or "image/jpg" => "image/jpeg",
                "image/png" => "image/png",
                "image/webp" => "image/webp",
                "image/gif" => "image/gif",
                _ => "image/jpeg"
            };
            parts.Add(new { inline_data = new { mime_type = mimeType, data = Convert.ToBase64String(bytes) } });
        }
        
        return new
        {
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = parts.ToArray()
                }
            },
            generation_config = new
            {
                temperature = _temperature,
                top_p = 0.95,
                top_k = 40,
                max_output_tokens = 8192,
                response_mime_type = "application/json"
            },
            safety_settings = new[]
            {
                new { category = "HARM_CATEGORY_HATE_SPEECH", threshold = "BLOCK_ONLY_HIGH" },
                new { category = "HARM_CATEGORY_DANGEROUS_CONTENT", threshold = "BLOCK_ONLY_HIGH" },
                new { category = "HARM_CATEGORY_SEXUALLY_EXPLICIT", threshold = "BLOCK_ONLY_HIGH" },
                new { category = "HARM_CATEGORY_HARASSMENT", threshold = "BLOCK_ONLY_HIGH" }
            }
        };
    }
    
    private T ParseVertexAIResponse<T>(string responseJson) where T : new()
    {
        try
        {
            var jsonDoc = JsonDocument.Parse(responseJson);
            
            // Navigate to the text content: candidates[0].content.parts[0].text
            if (jsonDoc.RootElement.TryGetProperty("candidates", out var candidates) &&
                candidates.GetArrayLength() > 0)
            {
                var firstCandidate = candidates[0];
                if (firstCandidate.TryGetProperty("content", out var content) &&
                    content.TryGetProperty("parts", out var parts) &&
                    parts.GetArrayLength() > 0)
                {
                    // Join every text part that isn't the model's thinking; newer models can split
                    // the answer or put a thought part first.
                    var answerParts = parts.EnumerateArray()
                        .Where(p => !(p.TryGetProperty("thought", out var t) && t.ValueKind == JsonValueKind.True))
                        .Where(p => p.TryGetProperty("text", out _))
                        .Select(p => p.GetProperty("text").GetString())
                        .ToList();
                    if (answerParts.Count > 0)
                    {
                        var extractedText = string.Concat(answerParts);
                        if (string.IsNullOrWhiteSpace(extractedText))
                        {
                            _logger.LogWarning("Empty text response from Vertex AI");
                            return new T();
                        }
                        
                        // Clean the JSON text (remove markdown code blocks if present)
                        extractedText = CleanJsonResponse(extractedText);
                        extractedText = UnwrapJsonList<T>(extractedText);
                        _lastExtractedPreview = extractedText.Length > 80 ? extractedText[..80] : extractedText; // shape only, keeps patient text out of logs
                        
                        // Parse the extracted JSON
                        var options = new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true,
                            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                        };
                        
                        var result = JsonSerializer.Deserialize<T>(extractedText, options);
                        return result ?? new T();
                    }
                }
            }
            
            // Check for errors
            if (jsonDoc.RootElement.TryGetProperty("error", out var error))
            {
                var errorMessage = error.TryGetProperty("message", out var msg) 
                    ? msg.GetString() 
                    : "Unknown error";
                throw new Exception($"Vertex AI returned error: {errorMessage}");
            }
            
            _logger.LogWarning("Unexpected response format from Vertex AI");
            return new T();
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse Vertex AI response or extracted JSON. Start of reply: {Preview}",
                _lastExtractedPreview);
            throw new Exception("Failed to parse OCR results", ex);
        }
    }

    // Start of the last reply text, for the parse-failure log line.
    private string? _lastExtractedPreview;

    /// <summary>
    /// The model is asked for one JSON object but sometimes answers with a list, notably for a small
    /// cropped region: either a list holding the result object, or a bare list of medicines. Turn
    /// either into the object the caller expects.
    /// </summary>
    private static string UnwrapJsonList<T>(string json)
    {
        if (!json.StartsWith('[')) return json;
        using var doc = JsonDocument.Parse(json);
        var objects = doc.RootElement.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object).ToList();
        if (objects.Count == 0) return "{}";

        var first = objects[0];
        bool isWholeResult = first.TryGetProperty("medicines", out _) || first.TryGetProperty("document_type", out _)
                             || first.TryGetProperty("diagnosis", out _) || first.TryGetProperty("patient_info", out _);
        if (isWholeResult || typeof(T) != typeof(PrescriptionExtractedData)) return first.GetRawText();

        // A bare list of medicines.
        return "{\"medicines\":[" + string.Join(",", objects.Select(o => o.GetRawText())) + "]}";
    }
    
    public async Task<OcrProcessingResult> ProcessConsultationImageAsync(
        byte[] imageBytes,
        string contentType,
        string? model = null)
    {
        try
        {
            var extractedData = await ExtractConsultationDataAsync(imageBytes, contentType, model);
            
            return new OcrProcessingResult
            {
                Success = true,
                ExtractedData = extractedData,
                ModelUsed = model ?? _model,
                RawText = $"Extracted consultation data with {extractedData?.Diagnosis?.Count ?? 0} diagnoses and {extractedData?.Symptoms?.Count ?? 0} symptoms"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process consultation image");
            return new OcrProcessingResult
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }
    
    public async Task<OcrProcessingResult> ProcessConsultationPagesAsync(
        IReadOnlyList<(byte[] Bytes, string ContentType)> pages,
        string? model = null)
    {
        if (pages.Count == 1)
            return await ProcessConsultationImageAsync(pages[0].Bytes, pages[0].ContentType, model);

        var selectedModel = model ?? _model;
        try
        {
            _logger.LogInformation("Starting consultation OCR extraction of {Pages} pages with model: {Model}",
                pages.Count, selectedModel);
            var prompt = $"These {pages.Count} images are the pages of ONE consultation note, in order. " +
                         "Read all of them together and return a single combined result: patient details and " +
                         "vitals from whichever page has them, and every complaint, symptom, diagnosis and note " +
                         "from all pages without repeating anything.";
            var raw = await ExtractDataAsync<ConsultationExtractedData>(pages, ConsultationSystemPrompt, prompt, selectedModel);
            var extractedData = OcrDataValidator.CleanConsultationData(raw);
            return new OcrProcessingResult
            {
                Success = true,
                ExtractedData = extractedData,
                ModelUsed = selectedModel,
                RawText = $"Extracted consultation data from {pages.Count} pages with {extractedData?.Diagnosis?.Count ?? 0} diagnoses and {extractedData?.Symptoms?.Count ?? 0} symptoms"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process consultation pages");
            return new OcrProcessingResult { Success = false, ErrorMessage = ex.Message };
        }
    }

    private static string CleanJsonResponse(string jsonText)
    {
        // Remove markdown code blocks if present
        jsonText = jsonText.Trim();
        
        if (jsonText.StartsWith("```json"))
        {
            jsonText = jsonText[7..]; // Remove ```json
        }
        else if (jsonText.StartsWith("```"))
        {
            jsonText = jsonText[3..]; // Remove ```
        }
        
        if (jsonText.EndsWith("```"))
        {
            jsonText = jsonText[..^3]; // Remove trailing ```
        }
        
        return jsonText.Trim();
    }
}
