using MedConnect.API.Models.MongoDB;

namespace MedConnect.API.Services;

/// <summary>
/// Service for comparing and analyzing diagnosis suggestions from multiple AI models
/// Provides consensus building and disagreement analysis for clinical decision support
/// </summary>
public class DiagnosisComparisonService
{
    private readonly ILogger<DiagnosisComparisonService> _logger;

    public DiagnosisComparisonService(ILogger<DiagnosisComparisonService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Compare diagnosis suggestions from Gemini and Claude models
    /// </summary>
    public ComparisonAnalysis CompareDiagnoses(
        AiDiagnosisSuggestions geminiSuggestions,
        AiDiagnosisSuggestions claudeSuggestions)
    {
        try
        {
            _logger.LogInformation("Starting diagnosis comparison between Gemini and Claude");

            var analysis = new ComparisonAnalysis();

            // Compare diagnoses
            analysis.ConsensusDiagnoses = FindConsensusDiagnoses(
                geminiSuggestions.SuggestedDiagnoses,
                claudeSuggestions.SuggestedDiagnoses);

            // Find disagreement areas
            analysis.DisagreementAreas = FindDisagreementAreas(
                geminiSuggestions,
                claudeSuggestions);

            // Compare medicine recommendations
            analysis.MedicineConsensus = CompareMedicineRecommendations(
                geminiSuggestions.RecommendedMedicines,
                claudeSuggestions.RecommendedMedicines);

            // Compare test recommendations
            analysis.TestConsensus = CompareTestRecommendations(
                geminiSuggestions.RecommendedLabTests,
                claudeSuggestions.RecommendedLabTests);

            // Calculate overall agreement score
            analysis.OverallAgreementScore = CalculateAgreementScore(
                geminiSuggestions,
                claudeSuggestions);

            // Compare confidence levels
            analysis.ConfidenceComparison = CompareConfidenceLevels(
                geminiSuggestions,
                claudeSuggestions);

            // Generate recommendation summary
            analysis.RecommendationSummary = GenerateRecommendationSummary(analysis);
            analysis.ClinicalDecisionSupport = GenerateClinicalGuidance(analysis);

            _logger.LogInformation("Diagnosis comparison completed. Agreement score: {Score:F2}", 
                analysis.OverallAgreementScore);

            return analysis;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error comparing diagnosis suggestions");
            throw;
        }
    }

    private List<ConsensusDiagnosis> FindConsensusDiagnoses(
        List<SuggestedDiagnosis>? geminiDiagnoses,
        List<SuggestedDiagnosis>? claudeDiagnoses)
    {
        var consensusList = new List<ConsensusDiagnosis>();

        if (geminiDiagnoses == null || claudeDiagnoses == null)
            return consensusList;

        foreach (var geminiDx in geminiDiagnoses)
        {
            var matchingClaudeDx = claudeDiagnoses.FirstOrDefault(c =>
                IsSimilarDiagnosis(geminiDx.DiagnosisName, c.DiagnosisName) ||
                (geminiDx.Icd10Code != null && geminiDx.Icd10Code == c.Icd10Code));

            if (matchingClaudeDx != null)
            {
                consensusList.Add(new ConsensusDiagnosis
                {
                    DiagnosisName = geminiDx.DiagnosisName,
                    Icd10Code = geminiDx.Icd10Code ?? matchingClaudeDx.Icd10Code,
                    GeminiConfidence = geminiDx.Confidence.ToString("F2"),
                    ClaudeConfidence = matchingClaudeDx.Confidence.ToString("F2"),
                    ConsensusStrength = DetermineConsensusStrength(
                        geminiDx.Confidence.ToString("F2"),
                        matchingClaudeDx.Confidence.ToString("F2")),
                    CombinedReasoning = $"Gemini: {geminiDx.Reasoning ?? "No reasoning provided"}\n\nClaude: {matchingClaudeDx.Reasoning ?? "No reasoning provided"}"
                });
            }
        }

        return consensusList;
    }

    private List<DisagreementArea> FindDisagreementAreas(
        AiDiagnosisSuggestions geminiSuggestions,
        AiDiagnosisSuggestions claudeSuggestions)
    {
        var disagreements = new List<DisagreementArea>();

        // Find diagnoses only in Gemini
        if (geminiSuggestions.SuggestedDiagnoses != null)
        {
            foreach (var geminiDx in geminiSuggestions.SuggestedDiagnoses)
            {
                var matchFound = claudeSuggestions.SuggestedDiagnoses?.Any(c =>
                    IsSimilarDiagnosis(geminiDx.DiagnosisName, c.DiagnosisName)) ?? false;

                if (!matchFound)
                {
                    disagreements.Add(new DisagreementArea
                    {
                        AreaType = "diagnosis",
                        GeminiSuggestion = $"{geminiDx.DiagnosisName} (Confidence: {geminiDx.Confidence:F2})",
                        ClaudeSuggestion = "Not suggested",
                        ClinicalSignificance = "medium",
                        ResolutionGuidance = "Review clinical evidence supporting this diagnosis"
                    });
                }
            }
        }

        // Find diagnoses only in Claude
        if (claudeSuggestions.SuggestedDiagnoses != null)
        {
            foreach (var claudeDx in claudeSuggestions.SuggestedDiagnoses)
            {
                var matchFound = geminiSuggestions.SuggestedDiagnoses?.Any(g =>
                    IsSimilarDiagnosis(claudeDx.DiagnosisName, g.DiagnosisName)) ?? false;

                if (!matchFound)
                {
                    disagreements.Add(new DisagreementArea
                    {
                        AreaType = "diagnosis",
                        GeminiSuggestion = "Not suggested",
                        ClaudeSuggestion = $"{claudeDx.DiagnosisName} (Confidence: {claudeDx.Confidence:F2})",
                        ClinicalSignificance = "medium",
                        ResolutionGuidance = "Consider additional clinical factors for this diagnosis"
                    });
                }
            }
        }

        return disagreements;
    }

    private List<MedicineConsensus> CompareMedicineRecommendations(
        List<RecommendedMedicine>? geminiMeds,
        List<RecommendedMedicine>? claudeMeds)
    {
        var consensusList = new List<MedicineConsensus>();

        if (geminiMeds == null && claudeMeds == null)
            return consensusList;

        var allMedicines = new HashSet<string>();
        geminiMeds?.ForEach(m => allMedicines.Add(m.GenericName?.ToLower() ?? m.MedicineName.ToLower()));
        claudeMeds?.ForEach(m => allMedicines.Add(m.GenericName?.ToLower() ?? m.MedicineName.ToLower()));

        foreach (var medicineName in allMedicines)
        {
            var geminiMed = geminiMeds?.FirstOrDefault(m =>
                (m.GenericName?.ToLower() ?? m.MedicineName.ToLower()) == medicineName);
            var claudeMed = claudeMeds?.FirstOrDefault(m =>
                (m.GenericName?.ToLower() ?? m.MedicineName.ToLower()) == medicineName);

            var consensus = new MedicineConsensus
            {
                MedicineName = geminiMed?.MedicineName ?? claudeMed?.MedicineName ?? medicineName,
                GenericName = geminiMed?.GenericName ?? claudeMed?.GenericName,
                BothModelsAgree = geminiMed != null && claudeMed != null,
                GeminiDosage = geminiMed?.Dosage,
                ClaudeDosage = claudeMed?.Dosage,
                SafetyScore = CalculateMedicineSafetyScore(geminiMed, claudeMed)
            };

            if (consensus.BothModelsAgree)
            {
                consensus.Recommendation = "Both models recommend this medication - high confidence";
            }
            else if (geminiMed != null)
            {
                consensus.Recommendation = "Recommended by Gemini only - verify clinical appropriateness";
            }
            else
            {
                consensus.Recommendation = "Recommended by Claude only - verify clinical appropriateness";
            }

            consensusList.Add(consensus);
        }

        return consensusList;
    }

    private List<TestConsensus> CompareTestRecommendations(
        List<RecommendedLabTest>? geminiTests,
        List<RecommendedLabTest>? claudeTests)
    {
        var consensusList = new List<TestConsensus>();

        if (geminiTests == null && claudeTests == null)
            return consensusList;

        var allTests = new HashSet<string>();
        geminiTests?.ForEach(t => allTests.Add(t.TestName.ToLower()));
        claudeTests?.ForEach(t => allTests.Add(t.TestName.ToLower()));

        foreach (var testName in allTests)
        {
            var geminiTest = geminiTests?.FirstOrDefault(t => t.TestName.ToLower() == testName);
            var claudeTest = claudeTests?.FirstOrDefault(t => t.TestName.ToLower() == testName);

            var consensus = new TestConsensus
            {
                TestName = geminiTest?.TestName ?? claudeTest?.TestName ?? testName,
                BothModelsAgree = geminiTest != null && claudeTest != null,
                GeminiPriority = geminiTest?.Priority,
                ClaudePriority = claudeTest?.Priority,
                ClinicalUtility = DetermineClinicalUtility(geminiTest, claudeTest)
            };

            if (consensus.BothModelsAgree)
            {
                consensus.Recommendation = "Both models recommend this test - high priority";
            }
            else if (geminiTest != null)
            {
                consensus.Recommendation = "Recommended by Gemini - consider clinical indication";
            }
            else
            {
                consensus.Recommendation = "Recommended by Claude - consider clinical indication";
            }

            consensusList.Add(consensus);
        }

        return consensusList;
    }

    private double CalculateAgreementScore(
        AiDiagnosisSuggestions geminiSuggestions,
        AiDiagnosisSuggestions claudeSuggestions)
    {
        double totalScore = 0;
        int categories = 0;

        // Diagnosis agreement
        var diagnosisScore = CalculateDiagnosisAgreement(
            geminiSuggestions.SuggestedDiagnoses,
            claudeSuggestions.SuggestedDiagnoses);
        totalScore += diagnosisScore;
        categories++;

        // Medicine agreement
        var medicineScore = CalculateMedicineAgreement(
            geminiSuggestions.RecommendedMedicines,
            claudeSuggestions.RecommendedMedicines);
        totalScore += medicineScore;
        categories++;

        // Test agreement
        var testScore = CalculateTestAgreement(
            geminiSuggestions.RecommendedLabTests,
            claudeSuggestions.RecommendedLabTests);
        totalScore += testScore;
        categories++;

        return categories > 0 ? totalScore / categories : 0.0;
    }

    private double CalculateDiagnosisAgreement(
        List<SuggestedDiagnosis>? geminiDx,
        List<SuggestedDiagnosis>? claudeDx)
    {
        if (geminiDx == null || claudeDx == null || geminiDx.Count == 0 || claudeDx.Count == 0)
            return 0.5;

        int matches = 0;
        foreach (var gDx in geminiDx)
        {
            if (claudeDx.Any(c => IsSimilarDiagnosis(gDx.DiagnosisName, c.DiagnosisName)))
                matches++;
        }

        return (double)matches / Math.Max(geminiDx.Count, claudeDx.Count);
    }

    private double CalculateMedicineAgreement(
        List<RecommendedMedicine>? geminiMeds,
        List<RecommendedMedicine>? claudeMeds)
    {
        if (geminiMeds == null || claudeMeds == null || geminiMeds.Count == 0 || claudeMeds.Count == 0)
            return 0.5;

        int matches = 0;
        foreach (var gMed in geminiMeds)
        {
            var genericName = gMed.GenericName?.ToLower() ?? gMed.MedicineName.ToLower();
            if (claudeMeds.Any(c =>
                (c.GenericName?.ToLower() ?? c.MedicineName.ToLower()) == genericName))
                matches++;
        }

        return (double)matches / Math.Max(geminiMeds.Count, claudeMeds.Count);
    }

    private double CalculateTestAgreement(
        List<RecommendedLabTest>? geminiTests,
        List<RecommendedLabTest>? claudeTests)
    {
        if (geminiTests == null || claudeTests == null || geminiTests.Count == 0 || claudeTests.Count == 0)
            return 0.5;

        int matches = 0;
        foreach (var gTest in geminiTests)
        {
            if (claudeTests.Any(c => c.TestName.ToLower() == gTest.TestName.ToLower()))
                matches++;
        }

        return (double)matches / Math.Max(geminiTests.Count, claudeTests.Count);
    }

    private ConfidenceComparison CompareConfidenceLevels(
        AiDiagnosisSuggestions geminiSuggestions,
        AiDiagnosisSuggestions claudeSuggestions)
    {
        var geminiConfidence = geminiSuggestions.ConfidenceScore;
        var claudeConfidence = claudeSuggestions.ConfidenceScore;

        var delta = Math.Abs(geminiConfidence - claudeConfidence);
        string higherModel = geminiConfidence > claudeConfidence ? "gemini" :
                           claudeConfidence > geminiConfidence ? "claude" : "equal";

        string interpretation;
        if (delta < 0.1)
            interpretation = "Both models show similar confidence levels - strong consensus";
        else if (delta < 0.2)
            interpretation = "Moderate confidence difference - review both suggestions carefully";
        else
            interpretation = "Significant confidence difference - additional clinical evaluation recommended";

        return new ConfidenceComparison
        {
            GeminiOverallConfidence = geminiConfidence,
            ClaudeOverallConfidence = claudeConfidence,
            ConfidenceDelta = delta,
            HigherConfidenceModel = higherModel,
            Interpretation = interpretation
        };
    }

    private string GenerateRecommendationSummary(ComparisonAnalysis analysis)
    {
        var summary = new System.Text.StringBuilder();

        summary.AppendLine($"**Agreement Score: {analysis.OverallAgreementScore:P0}**\n");

        if (analysis.ConsensusDiagnoses.Count > 0)
        {
            summary.AppendLine($"✓ {analysis.ConsensusDiagnoses.Count} diagnosis(es) agreed by both models");
        }

        if (analysis.DisagreementAreas.Count > 0)
        {
            summary.AppendLine($"⚠ {analysis.DisagreementAreas.Count} area(s) of disagreement requiring review");
        }

        if (analysis.MedicineConsensus.Count(m => m.BothModelsAgree) > 0)
        {
            summary.AppendLine($"✓ {analysis.MedicineConsensus.Count(m => m.BothModelsAgree)} medicine(s) recommended by both models");
        }

        if (analysis.TestConsensus.Count(t => t.BothModelsAgree) > 0)
        {
            summary.AppendLine($"✓ {analysis.TestConsensus.Count(t => t.BothModelsAgree)} test(s) recommended by both models");
        }

        return summary.ToString();
    }

    private string GenerateClinicalGuidance(ComparisonAnalysis analysis)
    {
        var guidance = new System.Text.StringBuilder();

        guidance.AppendLine("**Clinical Decision Support Guidance:**\n");

        if (analysis.OverallAgreementScore >= 0.7)
        {
            guidance.AppendLine("✓ High agreement between models suggests strong clinical evidence for recommendations.");
            guidance.AppendLine("✓ Proceed with shared recommendations with confidence.");
        }
        else if (analysis.OverallAgreementScore >= 0.4)
        {
            guidance.AppendLine("⚠ Moderate agreement - review disagreement areas carefully.");
            guidance.AppendLine("⚠ Consider additional diagnostic workup or specialist consultation.");
        }
        else
        {
            guidance.AppendLine("⚠ Low agreement - significant clinical uncertainty detected.");
            guidance.AppendLine("⚠ Recommend comprehensive clinical review and possible second opinion.");
            guidance.AppendLine("⚠ Consider additional diagnostic testing before treatment decisions.");
        }

        guidance.AppendLine("\n**Remember:** AI suggestions are for decision support only. Final clinical decisions must be made by qualified healthcare professionals based on complete patient assessment.");

        return guidance.ToString();
    }

    // Helper methods
    private bool IsSimilarDiagnosis(string dx1, string dx2)
    {
        if (string.IsNullOrEmpty(dx1) || string.IsNullOrEmpty(dx2))
            return false;

        dx1 = dx1.ToLower().Trim();
        dx2 = dx2.ToLower().Trim();

        // Exact match
        if (dx1 == dx2) return true;

        // Contains match
        if (dx1.Contains(dx2) || dx2.Contains(dx1)) return true;

        // Common words match (at least 2 significant words)
        var words1 = dx1.Split(' ').Where(w => w.Length > 3).ToList();
        var words2 = dx2.Split(' ').Where(w => w.Length > 3).ToList();
        var commonWords = words1.Intersect(words2).Count();

        return commonWords >= 2;
    }

    private string DetermineConsensusStrength(string? confidence1, string? confidence2)
    {
        var c1 = confidence1?.ToLower() ?? "moderate";
        var c2 = confidence2?.ToLower() ?? "moderate";

        if (c1 == "high" && c2 == "high") return "strong";
        if (c1 == "low" || c2 == "low") return "weak";
        return "moderate";
    }

    private string DetermineClinicalSignificance(string? severity)
    {
        return severity?.ToLower() switch
        {
            "critical" => "high",
            "high" => "high",
            "moderate" => "moderate",
            _ => "low"
        };
    }

    private double CalculateMedicineSafetyScore(
        RecommendedMedicine? med1,
        RecommendedMedicine? med2)
    {
        // Both models recommend = higher safety score
        if (med1 != null && med2 != null) return 0.9;
        if (med1 != null || med2 != null) return 0.6;
        return 0.3;
    }

    private string DetermineClinicalUtility(
        RecommendedLabTest? test1,
        RecommendedLabTest? test2)
    {
        if (test1 != null && test2 != null) return "high";
        if (test1?.Priority?.ToLower() == "urgent" || test2?.Priority?.ToLower() == "urgent") return "high";
        return "moderate";
    }
}
