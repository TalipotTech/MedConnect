using System.Text.Json;
using System.Text.Json.Serialization;
using Anthropic.SDK;
using Anthropic.SDK.Messaging;
using MongoDB.Driver;
using Microsoft.Extensions.Logging;

namespace Suhamai.Api.Services;

/// <summary>
/// Health Analysis Service - Analyzes patient documents and generates recommendations
/// Uses Claude for medical reasoning and multi-document correlation
/// </summary>
public class HealthAnalysisService
{
    private readonly IAnthropicClient _claude;
    private readonly IMongoCollection<PatientDocument> _documentsCollection;
    private readonly IMongoCollection<HealthAnalysis> _analysisCollection;
    private readonly ILogger<HealthAnalysisService> _logger;
    
    private const string CLAUDE_MODEL = "claude-sonnet-4-20250514";
    private const int MAX_TOKENS = 4096;

    public HealthAnalysisService(
        IAnthropicClient claude,
        IMongoDatabase mongoDb,
        ILogger<HealthAnalysisService> logger)
    {
        _claude = claude;
        _documentsCollection = mongoDb.GetCollection<PatientDocument>("patient_documents");
        _analysisCollection = mongoDb.GetCollection<HealthAnalysis>("health_analyses");
        _logger = logger;
    }

    /// <summary>
    /// Analyze a single document and extract medical information
    /// </summary>
    public async Task<DocumentAnalysisResult> AnalyzeSingleDocumentAsync(
        string patientId,
        string documentId,
        ExtractedDocumentData ocrData)
    {
        try
        {
            var prompt = BuildSingleDocumentPrompt(ocrData);
            
            var response = await _claude.Messages.CreateAsync(new MessageRequest
            {
                Model = CLAUDE_MODEL,
                MaxTokens = MAX_TOKENS,
                System = SINGLE_DOCUMENT_SYSTEM_PROMPT,
                Messages = new List<Message>
                {
                    new Message { Role = "user", Content = prompt }
                }
            });

            var analysisText = response.Content.FirstOrDefault()?.Text ?? "";
            var result = ParseDocumentAnalysis(analysisText);
            
            // Store the analysis
            await StoreDocumentAnalysisAsync(patientId, documentId, result);
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing document {DocumentId} for patient {PatientId}", 
                documentId, patientId);
            throw;
        }
    }

    /// <summary>
    /// Analyze all patient documents and generate comprehensive health recommendations
    /// </summary>
    public async Task<PatientHealthAnalysis> AnalyzePatientHistoryAsync(
        string patientId,
        PatientProfile? patientProfile = null)
    {
        try
        {
            // Fetch all patient documents
            var documents = await _documentsCollection
                .Find(d => d.PatientId == patientId)
                .SortByDescending(d => d.DocumentDate)
                .Limit(20) // Last 20 documents
                .ToListAsync();

            if (!documents.Any())
            {
                return new PatientHealthAnalysis
                {
                    PatientId = patientId,
                    AnalyzedAt = DateTime.UtcNow,
                    Summary = "No medical documents found for analysis.",
                    Alerts = new List<HealthAlert>(),
                    Recommendations = new HealthRecommendations()
                };
            }

            var prompt = BuildPatientHistoryPrompt(documents, patientProfile);
            
            var response = await _claude.Messages.CreateAsync(new MessageRequest
            {
                Model = CLAUDE_MODEL,
                MaxTokens = MAX_TOKENS,
                System = PATIENT_HISTORY_SYSTEM_PROMPT,
                Messages = new List<Message>
                {
                    new Message { Role = "user", Content = prompt }
                }
            });

            var analysisText = response.Content.FirstOrDefault()?.Text ?? "";
            var analysis = ParsePatientHealthAnalysis(analysisText, patientId);
            
            // Store the analysis
            await StorePatientAnalysisAsync(analysis);
            
            return analysis;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing patient history for {PatientId}", patientId);
            throw;
        }
    }

    /// <summary>
    /// Check for drug interactions in current medications
    /// </summary>
    public async Task<DrugInteractionResult> CheckDrugInteractionsAsync(
        List<Medication> medications)
    {
        if (medications.Count < 2)
        {
            return new DrugInteractionResult
            {
                HasInteractions = false,
                Interactions = new List<DrugInteraction>()
            };
        }

        var medicationList = string.Join("\n", medications.Select(m => 
            $"- {m.Name} ({m.GenericName ?? "unknown"}) - {m.Dosage}, {m.Frequency}"));

        var prompt = $"""
            Check for potential drug interactions between these medications:
            
            {medicationList}
            
            For each interaction found, provide:
            1. The two drugs involved
            2. Severity (mild/moderate/severe)
            3. Description of the interaction
            4. Recommendation
            
            If no significant interactions, state that clearly.
            
            Format as JSON:
            {{
                "hasInteractions": true/false,
                "interactions": [
                    {{
                        "drug1": "name",
                        "drug2": "name",
                        "severity": "mild|moderate|severe",
                        "description": "...",
                        "recommendation": "..."
                    }}
                ]
            }}
            """;

        var response = await _claude.Messages.CreateAsync(new MessageRequest
        {
            Model = CLAUDE_MODEL,
            MaxTokens = 2048,
            System = "You are a pharmaceutical expert. Check for drug interactions accurately. Always err on the side of caution. Include a disclaimer that patients should consult their pharmacist or doctor.",
            Messages = new List<Message>
            {
                new Message { Role = "user", Content = prompt }
            }
        });

        var responseText = response.Content.FirstOrDefault()?.Text ?? "{}";
        return ParseDrugInteractionResult(responseText);
    }

    /// <summary>
    /// Get follow-up test recommendations based on conditions
    /// </summary>
    public async Task<List<TestRecommendation>> GetRecommendedTestsAsync(
        string patientId,
        List<string> conditions,
        List<LabResult>? recentLabResults = null)
    {
        var conditionList = string.Join(", ", conditions);
        var recentTests = recentLabResults != null 
            ? string.Join("\n", recentLabResults.Select(r => $"- {r.TestName}: {r.Value} {r.Unit} ({r.Date:yyyy-MM-dd})"))
            : "No recent lab results available";

        var prompt = $"""
            Based on the following conditions and recent test results, recommend follow-up tests:
            
            Conditions: {conditionList}
            
            Recent Lab Results:
            {recentTests}
            
            Provide recommendations for:
            1. Tests that should be done based on conditions
            2. Tests that need to be repeated (if values were abnormal)
            3. Preventive screening tests based on conditions
            
            Format as JSON array:
            [
                {{
                    "testName": "name",
                    "reason": "why this test is recommended",
                    "urgency": "routine|soon|urgent",
                    "frequency": "how often (e.g., every 3 months)",
                    "relatedCondition": "which condition this relates to"
                }}
            ]
            """;

        var response = await _claude.Messages.CreateAsync(new MessageRequest
        {
            Model = CLAUDE_MODEL,
            MaxTokens = 2048,
            System = "You are a medical advisor. Recommend appropriate follow-up tests based on patient conditions. Be thorough but practical. Always recommend consulting with a healthcare provider.",
            Messages = new List<Message>
            {
                new Message { Role = "user", Content = prompt }
            }
        });

        var responseText = response.Content.FirstOrDefault()?.Text ?? "[]";
        return ParseTestRecommendations(responseText);
    }

    /// <summary>
    /// Get specialist consultation recommendations
    /// </summary>
    public async Task<List<SpecialistRecommendation>> GetSpecialistRecommendationsAsync(
        List<string> conditions,
        List<HealthAlert> alerts)
    {
        var conditionList = string.Join(", ", conditions);
        var alertList = string.Join("\n", alerts.Select(a => $"- [{a.Severity}] {a.Title}: {a.Message}"));

        var prompt = $"""
            Based on the following conditions and health alerts, recommend specialist consultations:
            
            Conditions: {conditionList}
            
            Health Alerts:
            {alertList}
            
            For each recommendation, provide:
            1. Specialist type
            2. Reason for consultation
            3. Urgency level
            4. What to discuss with the specialist
            
            Format as JSON array:
            [
                {{
                    "specialistType": "e.g., Cardiologist",
                    "reason": "why this specialist",
                    "urgency": "routine|soon|urgent",
                    "discussionPoints": ["point1", "point2"]
                }}
            ]
            """;

        var response = await _claude.Messages.CreateAsync(new MessageRequest
        {
            Model = CLAUDE_MODEL,
            MaxTokens = 2048,
            System = "You are a medical advisor. Recommend appropriate specialist consultations based on patient conditions. Be specific about why each specialist is needed.",
            Messages = new List<Message>
            {
                new Message { Role = "user", Content = prompt }
            }
        });

        var responseText = response.Content.FirstOrDefault()?.Text ?? "[]";
        return ParseSpecialistRecommendations(responseText);
    }

    #region Private Methods

    private string BuildSingleDocumentPrompt(ExtractedDocumentData ocrData)
    {
        return $"""
            Analyze this medical document and extract structured information:
            
            Document Type: {ocrData.DocumentType}
            Date: {ocrData.DocumentDate:yyyy-MM-dd}
            
            Extracted Text:
            {ocrData.RawText}
            
            Structured Data (from OCR):
            {JsonSerializer.Serialize(ocrData.StructuredData, new JsonSerializerOptions { WriteIndented = true })}
            
            Please provide:
            1. Verified diagnosis/conditions mentioned
            2. Medications with dosage, frequency, duration
            3. Lab tests mentioned or recommended
            4. Key findings or observations
            5. Any abnormal values or concerns
            6. Follow-up instructions
            
            Format response as JSON.
            """;
    }

    private string BuildPatientHistoryPrompt(
        List<PatientDocument> documents,
        PatientProfile? profile)
    {
        var documentsJson = documents.Select(d => new
        {
            date = d.DocumentDate.ToString("yyyy-MM-dd"),
            type = d.DocumentType,
            diagnosis = d.ExtractedData?.Diagnosis,
            medications = d.ExtractedData?.Medications,
            labResults = d.ExtractedData?.LabResults,
            notes = d.ExtractedData?.DoctorNotes
        });

        var profileInfo = profile != null
            ? $"""
                Patient Profile:
                - Age: {profile.Age}
                - Gender: {profile.Gender}
                - Known Allergies: {string.Join(", ", profile.Allergies ?? new List<string>())}
                - Chronic Conditions: {string.Join(", ", profile.ChronicConditions ?? new List<string>())}
                """
            : "Patient profile not available";

        return $"""
            Analyze this patient's complete medical history and provide comprehensive health recommendations:
            
            {profileInfo}
            
            Medical Documents (most recent first):
            {JsonSerializer.Serialize(documentsJson, new JsonSerializerOptions { WriteIndented = true })}
            
            Please analyze and provide:
            
            1. HEALTH SUMMARY
               - Overview of patient's health status
               - Key conditions identified across all documents
               - Current medication regimen
               - Recent test results and trends
            
            2. HEALTH ALERTS (prioritized by severity)
               - Abnormal values requiring attention
               - Potential drug interactions
               - Conditions that need monitoring
               - Overdue screenings or follow-ups
            
            3. SPECIALIST RECOMMENDATIONS
               - Which specialists to consult
               - Reason for each recommendation
               - Urgency level (routine/soon/urgent)
            
            4. FOLLOW-UP TESTS
               - Recommended tests based on conditions
               - Tests that need to be repeated
               - Preventive screenings
            
            5. MEDICATION REVIEW
               - Current medications assessment
               - Potential interactions
               - Suggestions for doctor discussion
            
            6. LIFESTYLE RECOMMENDATIONS
               - Diet suggestions based on conditions
               - Exercise recommendations
               - Things to avoid
            
            Format as structured JSON with clear sections.
            Include confidence levels where appropriate.
            Always emphasize consulting healthcare professionals.
            """;
    }

    private DocumentAnalysisResult ParseDocumentAnalysis(string responseText)
    {
        try
        {
            // Extract JSON from response (may be wrapped in markdown)
            var jsonStart = responseText.IndexOf('{');
            var jsonEnd = responseText.LastIndexOf('}');
            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                var json = responseText.Substring(jsonStart, jsonEnd - jsonStart + 1);
                return JsonSerializer.Deserialize<DocumentAnalysisResult>(json) 
                    ?? new DocumentAnalysisResult();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse document analysis JSON");
        }

        // Return basic result if parsing fails
        return new DocumentAnalysisResult
        {
            RawAnalysis = responseText
        };
    }

    private PatientHealthAnalysis ParsePatientHealthAnalysis(string responseText, string patientId)
    {
        try
        {
            var jsonStart = responseText.IndexOf('{');
            var jsonEnd = responseText.LastIndexOf('}');
            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                var json = responseText.Substring(jsonStart, jsonEnd - jsonStart + 1);
                var parsed = JsonSerializer.Deserialize<PatientHealthAnalysisDto>(json);
                
                if (parsed != null)
                {
                    return new PatientHealthAnalysis
                    {
                        PatientId = patientId,
                        AnalyzedAt = DateTime.UtcNow,
                        Summary = parsed.HealthSummary?.Overview ?? "",
                        Conditions = parsed.HealthSummary?.Conditions ?? new List<string>(),
                        CurrentMedications = parsed.HealthSummary?.Medications ?? new List<Medication>(),
                        Alerts = parsed.Alerts ?? new List<HealthAlert>(),
                        Recommendations = new HealthRecommendations
                        {
                            Specialists = parsed.SpecialistRecommendations ?? new List<SpecialistRecommendation>(),
                            Tests = parsed.FollowUpTests ?? new List<TestRecommendation>(),
                            Lifestyle = parsed.LifestyleRecommendations ?? new List<string>()
                        },
                        DrugInteractions = parsed.MedicationReview?.Interactions ?? new List<DrugInteraction>(),
                        RawAnalysis = responseText
                    };
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse patient health analysis JSON");
        }

        return new PatientHealthAnalysis
        {
            PatientId = patientId,
            AnalyzedAt = DateTime.UtcNow,
            RawAnalysis = responseText
        };
    }

    private DrugInteractionResult ParseDrugInteractionResult(string responseText)
    {
        try
        {
            var jsonStart = responseText.IndexOf('{');
            var jsonEnd = responseText.LastIndexOf('}');
            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                var json = responseText.Substring(jsonStart, jsonEnd - jsonStart + 1);
                return JsonSerializer.Deserialize<DrugInteractionResult>(json) 
                    ?? new DrugInteractionResult();
            }
        }
        catch { }

        return new DrugInteractionResult { HasInteractions = false };
    }

    private List<TestRecommendation> ParseTestRecommendations(string responseText)
    {
        try
        {
            var jsonStart = responseText.IndexOf('[');
            var jsonEnd = responseText.LastIndexOf(']');
            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                var json = responseText.Substring(jsonStart, jsonEnd - jsonStart + 1);
                return JsonSerializer.Deserialize<List<TestRecommendation>>(json) 
                    ?? new List<TestRecommendation>();
            }
        }
        catch { }

        return new List<TestRecommendation>();
    }

    private List<SpecialistRecommendation> ParseSpecialistRecommendations(string responseText)
    {
        try
        {
            var jsonStart = responseText.IndexOf('[');
            var jsonEnd = responseText.LastIndexOf(']');
            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                var json = responseText.Substring(jsonStart, jsonEnd - jsonStart + 1);
                return JsonSerializer.Deserialize<List<SpecialistRecommendation>>(json) 
                    ?? new List<SpecialistRecommendation>();
            }
        }
        catch { }

        return new List<SpecialistRecommendation>();
    }

    private async Task StoreDocumentAnalysisAsync(
        string patientId, 
        string documentId, 
        DocumentAnalysisResult result)
    {
        var update = Builders<PatientDocument>.Update
            .Set(d => d.AnalysisResult, result)
            .Set(d => d.AnalyzedAt, DateTime.UtcNow);

        await _documentsCollection.UpdateOneAsync(
            d => d.Id == documentId && d.PatientId == patientId,
            update);
    }

    private async Task StorePatientAnalysisAsync(PatientHealthAnalysis analysis)
    {
        var existing = await _analysisCollection
            .Find(a => a.PatientId == analysis.PatientId)
            .FirstOrDefaultAsync();

        if (existing != null)
        {
            analysis.Id = existing.Id;
            await _analysisCollection.ReplaceOneAsync(
                a => a.Id == existing.Id,
                analysis);
        }
        else
        {
            await _analysisCollection.InsertOneAsync(analysis);
        }
    }

    #endregion

    #region System Prompts

    private const string SINGLE_DOCUMENT_SYSTEM_PROMPT = """
        You are a medical document analysis assistant for Suham.AI, a healthcare app.
        Your role is to extract and structure medical information from documents.
        
        GUIDELINES:
        1. Extract information accurately from the provided document
        2. Identify medications with complete dosage information
        3. Note any abnormal values or concerning findings
        4. Flag potential issues for healthcare provider review
        5. Use standard medical terminology
        
        IMPORTANT:
        - Be accurate and thorough
        - If information is unclear, indicate uncertainty
        - Do not make assumptions about missing data
        - Always recommend professional medical review
        
        OUTPUT: Provide structured JSON with extracted medical data.
        """;

    private const string PATIENT_HISTORY_SYSTEM_PROMPT = """
        You are a medical analysis assistant for Suham.AI, a healthcare app.
        Your role is to analyze patient medical history and provide health recommendations.
        
        GUIDELINES:
        1. Analyze all documents to identify patterns and concerns
        2. Correlate findings across multiple visits/documents
        3. Identify conditions that need specialist attention
        4. Check for potential medication issues
        5. Recommend appropriate follow-up tests
        6. Provide actionable health recommendations
        
        SAFETY REQUIREMENTS:
        1. Express appropriate uncertainty - don't be overconfident
        2. Always recommend consulting healthcare professionals
        3. Flag urgent issues clearly with high priority
        4. Never provide definitive diagnoses
        5. Include confidence levels for recommendations
        
        SEVERITY LEVELS:
        - critical: Requires immediate medical attention
        - high: Should see doctor soon (within days)
        - medium: Schedule appointment (within weeks)
        - low: Monitor and discuss at next regular visit
        
        DISCLAIMER: Always include that this is AI-generated analysis for 
        informational purposes only and patients must consult healthcare providers.
        
        OUTPUT: Provide comprehensive JSON analysis with clear sections.
        """;

    #endregion
}

#region Models

public class ExtractedDocumentData
{
    public string DocumentType { get; set; } = "";
    public DateTime DocumentDate { get; set; }
    public string RawText { get; set; } = "";
    public Dictionary<string, object>? StructuredData { get; set; }
}

public class DocumentAnalysisResult
{
    public List<string> Diagnoses { get; set; } = new();
    public List<Medication> Medications { get; set; } = new();
    public List<LabResult> LabResults { get; set; } = new();
    public List<string> KeyFindings { get; set; } = new();
    public List<string> Concerns { get; set; } = new();
    public string? FollowUpInstructions { get; set; }
    public string? RawAnalysis { get; set; }
}

public class PatientDocument
{
    public string Id { get; set; } = "";
    public string PatientId { get; set; } = "";
    public string DocumentType { get; set; } = "";
    public DateTime DocumentDate { get; set; }
    public ExtractedDocumentData? ExtractedData { get; set; }
    public DocumentAnalysisResult? AnalysisResult { get; set; }
    public DateTime? AnalyzedAt { get; set; }
}

public class PatientProfile
{
    public int Age { get; set; }
    public string Gender { get; set; } = "";
    public List<string>? Allergies { get; set; }
    public List<string>? ChronicConditions { get; set; }
}

public class PatientHealthAnalysis
{
    public string Id { get; set; } = "";
    public string PatientId { get; set; } = "";
    public DateTime AnalyzedAt { get; set; }
    public string Summary { get; set; } = "";
    public List<string> Conditions { get; set; } = new();
    public List<Medication> CurrentMedications { get; set; } = new();
    public List<HealthAlert> Alerts { get; set; } = new();
    public HealthRecommendations Recommendations { get; set; } = new();
    public List<DrugInteraction> DrugInteractions { get; set; } = new();
    public string? RawAnalysis { get; set; }
}

public class HealthAlert
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Type { get; set; } = ""; // abnormal_value, drug_interaction, follow_up, condition_warning
    public string Severity { get; set; } = "medium"; // critical, high, medium, low
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    public string? ActionLabel { get; set; }
    public string? ActionRoute { get; set; }
    public string? RelatedCondition { get; set; }
    public double? Confidence { get; set; }
}

public class HealthRecommendations
{
    public List<SpecialistRecommendation> Specialists { get; set; } = new();
    public List<TestRecommendation> Tests { get; set; } = new();
    public List<string> Lifestyle { get; set; } = new();
    public List<string> MedicationNotes { get; set; } = new();
}

public class SpecialistRecommendation
{
    [JsonPropertyName("specialistType")]
    public string SpecialistType { get; set; } = "";
    
    [JsonPropertyName("reason")]
    public string Reason { get; set; } = "";
    
    [JsonPropertyName("urgency")]
    public string Urgency { get; set; } = "routine"; // routine, soon, urgent
    
    [JsonPropertyName("discussionPoints")]
    public List<string> DiscussionPoints { get; set; } = new();
}

public class TestRecommendation
{
    [JsonPropertyName("testName")]
    public string TestName { get; set; } = "";
    
    [JsonPropertyName("reason")]
    public string Reason { get; set; } = "";
    
    [JsonPropertyName("urgency")]
    public string Urgency { get; set; } = "routine";
    
    [JsonPropertyName("frequency")]
    public string? Frequency { get; set; }
    
    [JsonPropertyName("relatedCondition")]
    public string? RelatedCondition { get; set; }
}

public class Medication
{
    public string Name { get; set; } = "";
    public string? GenericName { get; set; }
    public string Dosage { get; set; } = "";
    public string Frequency { get; set; } = "";
    public string? Duration { get; set; }
    public string? Instructions { get; set; }
    public string? PrescribedBy { get; set; }
    public DateTime? PrescribedDate { get; set; }
}

public class LabResult
{
    public string TestName { get; set; } = "";
    public string Value { get; set; } = "";
    public string? Unit { get; set; }
    public string? NormalRange { get; set; }
    public string Status { get; set; } = "normal"; // normal, low, high, critical
    public DateTime Date { get; set; }
}

public class DrugInteraction
{
    [JsonPropertyName("drug1")]
    public string Drug1 { get; set; } = "";
    
    [JsonPropertyName("drug2")]
    public string Drug2 { get; set; } = "";
    
    [JsonPropertyName("severity")]
    public string Severity { get; set; } = "mild"; // mild, moderate, severe
    
    [JsonPropertyName("description")]
    public string Description { get; set; } = "";
    
    [JsonPropertyName("recommendation")]
    public string? Recommendation { get; set; }
}

public class DrugInteractionResult
{
    [JsonPropertyName("hasInteractions")]
    public bool HasInteractions { get; set; }
    
    [JsonPropertyName("interactions")]
    public List<DrugInteraction> Interactions { get; set; } = new();
}

// DTO for parsing Claude response
public class PatientHealthAnalysisDto
{
    [JsonPropertyName("healthSummary")]
    public HealthSummaryDto? HealthSummary { get; set; }
    
    [JsonPropertyName("alerts")]
    public List<HealthAlert>? Alerts { get; set; }
    
    [JsonPropertyName("specialistRecommendations")]
    public List<SpecialistRecommendation>? SpecialistRecommendations { get; set; }
    
    [JsonPropertyName("followUpTests")]
    public List<TestRecommendation>? FollowUpTests { get; set; }
    
    [JsonPropertyName("medicationReview")]
    public MedicationReviewDto? MedicationReview { get; set; }
    
    [JsonPropertyName("lifestyleRecommendations")]
    public List<string>? LifestyleRecommendations { get; set; }
}

public class HealthSummaryDto
{
    [JsonPropertyName("overview")]
    public string? Overview { get; set; }
    
    [JsonPropertyName("conditions")]
    public List<string>? Conditions { get; set; }
    
    [JsonPropertyName("medications")]
    public List<Medication>? Medications { get; set; }
}

public class MedicationReviewDto
{
    [JsonPropertyName("interactions")]
    public List<DrugInteraction>? Interactions { get; set; }
    
    [JsonPropertyName("notes")]
    public List<string>? Notes { get; set; }
}

#endregion
