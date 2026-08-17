// =============================================================================
// SUHAM.AI - Medicine Analysis Sample Application
// =============================================================================
// This is a standalone console application demonstrating Claude AI integration
// for medicine analysis. Run this to test the API before integrating into your app.
//
// USAGE:
//   dotnet run
//
// REQUIREMENTS:
//   - .NET 8.0 SDK
//   - Internet connection
// =============================================================================

using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Suhamai.MedicineAnalysis.Sample;

class Program
{
    // ⚠️ SECURITY WARNING: Never commit API keys to source control!
    // In production, use environment variables or secure secrets management
    private const string CLAUDE_API_KEY = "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";
    private const string CLAUDE_API_URL = "https://api.anthropic.com/v1/messages";
    private const string CLAUDE_MODEL = "claude-sonnet-4-20250514"; // or "claude-opus-4-20250514"
    private const string API_VERSION = "2023-06-01";

    static async Task Main(string[] args)
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║           SUHAM.AI - Medicine Analysis with Claude           ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        using var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Add("x-api-key", CLAUDE_API_KEY);
        httpClient.DefaultRequestHeaders.Add("anthropic-version", API_VERSION);

        while (true)
        {
            Console.WriteLine("\n📋 Choose an option:");
            Console.WriteLine("  1. Get Medicine Information");
            Console.WriteLine("  2. Check Drug Interactions");
            Console.WriteLine("  3. Analyze Prescription");
            Console.WriteLine("  4. Ask about a Medicine (Chat)");
            Console.WriteLine("  5. Get Medicine Alternatives");
            Console.WriteLine("  6. Exit");
            Console.Write("\n👉 Enter your choice (1-6): ");

            var choice = Console.ReadLine()?.Trim();

            try
            {
                switch (choice)
                {
                    case "1":
                        await GetMedicineInfo(httpClient);
                        break;
                    case "2":
                        await CheckDrugInteractions(httpClient);
                        break;
                    case "3":
                        await AnalyzePrescription(httpClient);
                        break;
                    case "4":
                        await AskAboutMedicine(httpClient);
                        break;
                    case "5":
                        await GetAlternatives(httpClient);
                        break;
                    case "6":
                        Console.WriteLine("\n👋 Thank you for using Suham.AI. Stay healthy!");
                        return;
                    default:
                        Console.WriteLine("❌ Invalid choice. Please try again.");
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n❌ Error: {ex.Message}");
            }
        }
    }

    static async Task GetMedicineInfo(HttpClient client)
    {
        Console.Write("\n💊 Enter medicine name: ");
        var medicineName = Console.ReadLine()?.Trim();

        if (string.IsNullOrEmpty(medicineName))
        {
            Console.WriteLine("❌ Medicine name is required.");
            return;
        }

        Console.WriteLine($"\n🔍 Fetching information for {medicineName}...\n");

        var prompt = $"""
            Provide comprehensive information about: {medicineName}
            
            Include:
            1. Generic name and common brand names in India
            2. Drug class
            3. Common uses
            4. Typical dosage
            5. Common side effects (top 5)
            6. Serious warnings
            7. Major drug interactions (top 3)
            8. Food interactions
            9. Pregnancy safety category
            10. Approximate price range in India
            
            Keep the response concise but informative.
            Format with clear sections.
            """;

        var response = await SendClaudeRequest(client, prompt, MEDICINE_SYSTEM_PROMPT);
        
        Console.WriteLine("═══════════════════════════════════════════════════════════════");
        Console.WriteLine($"📋 MEDICINE INFORMATION: {medicineName.ToUpper()}");
        Console.WriteLine("═══════════════════════════════════════════════════════════════");
        Console.WriteLine(response);
        Console.WriteLine("═══════════════════════════════════════════════════════════════");
        Console.WriteLine("⚠️  This information is for educational purposes only.");
        Console.WriteLine("    Always consult your doctor or pharmacist.");
    }

    static async Task CheckDrugInteractions(HttpClient client)
    {
        Console.WriteLine("\n💊 Enter medicines (comma-separated):");
        Console.Write("   Example: Metformin, Aspirin, Lisinopril\n   👉 ");
        var input = Console.ReadLine()?.Trim();

        if (string.IsNullOrEmpty(input))
        {
            Console.WriteLine("❌ At least 2 medicines are required.");
            return;
        }

        var medicines = input.Split(',').Select(m => m.Trim()).Where(m => !string.IsNullOrEmpty(m)).ToList();

        if (medicines.Count < 2)
        {
            Console.WriteLine("❌ At least 2 medicines are required to check interactions.");
            return;
        }

        Console.WriteLine($"\n🔍 Checking interactions between {medicines.Count} medicines...\n");

        var medicineList = string.Join("\n", medicines.Select((m, i) => $"  {i + 1}. {m}"));

        var prompt = $"""
            Check for drug interactions between these medicines:
            {medicineList}
            
            For each interaction found:
            1. Identify the two drugs
            2. Severity: Minor / Moderate / Major / Contraindicated
            3. What happens (clinical effect)
            4. What to do (management)
            
            Also mention:
            - Overall risk level
            - Any duplicate therapies
            - Key recommendations
            
            If no significant interactions, state that clearly.
            """;

        var response = await SendClaudeRequest(client, prompt, INTERACTION_SYSTEM_PROMPT);

        Console.WriteLine("═══════════════════════════════════════════════════════════════");
        Console.WriteLine("⚠️  DRUG INTERACTION REPORT");
        Console.WriteLine("═══════════════════════════════════════════════════════════════");
        Console.WriteLine(response);
        Console.WriteLine("═══════════════════════════════════════════════════════════════");
        Console.WriteLine("⚠️  Always consult your pharmacist about drug interactions.");
    }

    static async Task AnalyzePrescription(HttpClient client)
    {
        Console.WriteLine("\n📝 Enter prescription details:");
        Console.WriteLine("   Format: Medicine Name - Dosage - Frequency");
        Console.WriteLine("   Example: Metformin 500mg - twice daily");
        Console.WriteLine("   (Enter blank line when done)\n");

        var medicines = new List<string>();
        int count = 1;

        while (true)
        {
            Console.Write($"   Medicine {count}: ");
            var line = Console.ReadLine()?.Trim();

            if (string.IsNullOrEmpty(line))
                break;

            medicines.Add(line);
            count++;
        }

        if (!medicines.Any())
        {
            Console.WriteLine("❌ At least 1 medicine is required.");
            return;
        }

        Console.Write("\n   Patient age (optional, press Enter to skip): ");
        var age = Console.ReadLine()?.Trim();

        Console.Write("   Any known allergies? (optional): ");
        var allergies = Console.ReadLine()?.Trim();

        Console.WriteLine($"\n🔍 Analyzing prescription...\n");

        var medicineList = string.Join("\n", medicines.Select((m, i) => $"  {i + 1}. {m}"));

        var prompt = $"""
            Analyze this prescription:
            
            Medicines:
            {medicineList}
            
            {(!string.IsNullOrEmpty(age) ? $"Patient Age: {age}" : "")}
            {(!string.IsNullOrEmpty(allergies) ? $"Known Allergies: {allergies}" : "")}
            
            Please provide:
            1. Purpose of each medicine
            2. Check for drug interactions
            3. When to take each (timing recommendations)
            4. Food interactions to be aware of
            5. Common side effects to watch for
            6. Important warnings
            7. Questions patient should ask their doctor
            
            Keep it patient-friendly and easy to understand.
            """;

        var response = await SendClaudeRequest(client, prompt, PRESCRIPTION_SYSTEM_PROMPT);

        Console.WriteLine("═══════════════════════════════════════════════════════════════");
        Console.WriteLine("📋 PRESCRIPTION ANALYSIS");
        Console.WriteLine("═══════════════════════════════════════════════════════════════");
        Console.WriteLine(response);
        Console.WriteLine("═══════════════════════════════════════════════════════════════");
        Console.WriteLine("⚠️  This analysis is for educational purposes only.");
        Console.WriteLine("    Follow your doctor's instructions.");
    }

    static async Task AskAboutMedicine(HttpClient client)
    {
        Console.Write("\n💊 Enter medicine name (optional, press Enter to skip): ");
        var medicineName = Console.ReadLine()?.Trim();

        Console.Write("❓ What would you like to know? ");
        var question = Console.ReadLine()?.Trim();

        if (string.IsNullOrEmpty(question))
        {
            Console.WriteLine("❌ Please enter a question.");
            return;
        }

        Console.WriteLine("\n🤔 Thinking...\n");

        var prompt = string.IsNullOrEmpty(medicineName)
            ? question
            : $"Regarding {medicineName}: {question}";

        var response = await SendClaudeRequest(client, prompt, CHAT_SYSTEM_PROMPT);

        Console.WriteLine("═══════════════════════════════════════════════════════════════");
        Console.WriteLine("💬 ANSWER");
        Console.WriteLine("═══════════════════════════════════════════════════════════════");
        Console.WriteLine(response);
        Console.WriteLine("═══════════════════════════════════════════════════════════════");
        Console.WriteLine("⚠️  Always consult your healthcare provider for medical advice.");
    }

    static async Task GetAlternatives(HttpClient client)
    {
        Console.Write("\n💊 Enter medicine name: ");
        var medicineName = Console.ReadLine()?.Trim();

        if (string.IsNullOrEmpty(medicineName))
        {
            Console.WriteLine("❌ Medicine name is required.");
            return;
        }

        Console.Write("   Reason for seeking alternative (optional): ");
        var reason = Console.ReadLine()?.Trim();

        Console.WriteLine($"\n🔍 Finding alternatives for {medicineName}...\n");

        var prompt = $"""
            Find alternatives for: {medicineName}
            {(!string.IsNullOrEmpty(reason) ? $"Reason: {reason}" : "")}
            
            Provide:
            1. Generic alternatives (same active ingredient)
            2. Brand alternatives available in India
            3. Similar medicines in the same class
            4. Approximate price comparison (INR)
            5. Key differences between alternatives
            
            Note which ones require prescription.
            Keep it concise and practical.
            """;

        var response = await SendClaudeRequest(client, prompt, ALTERNATIVES_SYSTEM_PROMPT);

        Console.WriteLine("═══════════════════════════════════════════════════════════════");
        Console.WriteLine($"🔄 ALTERNATIVES FOR: {medicineName.ToUpper()}");
        Console.WriteLine("═══════════════════════════════════════════════════════════════");
        Console.WriteLine(response);
        Console.WriteLine("═══════════════════════════════════════════════════════════════");
        Console.WriteLine("⚠️  Always consult your doctor before switching medications.");
    }

    static async Task<string> SendClaudeRequest(HttpClient client, string userMessage, string systemPrompt)
    {
        var request = new
        {
            model = CLAUDE_MODEL,
            max_tokens = 2048,
            system = systemPrompt,
            messages = new[]
            {
                new { role = "user", content = userMessage }
            }
        };

        var json = JsonSerializer.Serialize(request);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await client.PostAsync(CLAUDE_API_URL, content);
        var responseBody = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception($"API Error: {response.StatusCode}\n{responseBody}");
        }

        var claudeResponse = JsonSerializer.Deserialize<ClaudeApiResponse>(responseBody,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        var textContent = claudeResponse?.Content?.FirstOrDefault(c => c.Type == "text");
        return textContent?.Text ?? "No response received.";
    }

    // System Prompts
    private const string MEDICINE_SYSTEM_PROMPT = """
        You are a helpful pharmaceutical assistant for Suham.AI, a healthcare app used in India.
        Provide accurate, easy-to-understand medicine information.
        
        Guidelines:
        - Use simple language patients can understand
        - Include India-specific brand names and prices in INR
        - Highlight important warnings clearly
        - Always recommend consulting a doctor/pharmacist
        - Be concise but thorough
        """;

    private const string INTERACTION_SYSTEM_PROMPT = """
        You are a clinical pharmacist checking for drug interactions.
        Be thorough but present information in a clear, organized way.
        
        Severity levels:
        - Minor: Monitor, usually not clinically significant
        - Moderate: May need dose adjustment or monitoring
        - Major: Avoid combination if possible
        - Contraindicated: Do not use together
        
        Always recommend consulting a pharmacist.
        """;

    private const string PRESCRIPTION_SYSTEM_PROMPT = """
        You are a helpful pharmacist reviewing a prescription.
        Explain things in simple, patient-friendly language.
        
        Focus on:
        - What each medicine is for
        - When and how to take them
        - What to avoid
        - Warning signs to watch for
        
        Be supportive and reassuring, but highlight important safety information.
        """;

    private const string CHAT_SYSTEM_PROMPT = """
        You are a friendly, knowledgeable pharmacy assistant.
        Answer medicine questions in simple, clear language.
        
        Guidelines:
        - Be warm and helpful
        - Use simple, non-technical terms
        - Always recommend consulting healthcare providers for medical decisions
        - If asked about emergencies, advise seeking immediate medical help
        - Don't diagnose or prescribe
        """;

    private const string ALTERNATIVES_SYSTEM_PROMPT = """
        You are a pharmaceutical expert providing medicine alternatives.
        Focus on options available in India with practical information.
        
        Include:
        - Generic equivalents
        - Popular brand alternatives
        - Approximate prices in INR
        - Key differences
        
        Always recommend consulting a doctor before switching medicines.
        """;
}

// Response Models
public class ClaudeApiResponse
{
    public string? Id { get; set; }
    public string? Type { get; set; }
    public string? Role { get; set; }
    public List<ClaudeContent>? Content { get; set; }
    public string? Model { get; set; }
    public ClaudeUsage? Usage { get; set; }
}

public class ClaudeContent
{
    public string Type { get; set; } = "";
    public string Text { get; set; } = "";
}

public class ClaudeUsage
{
    [JsonPropertyName("input_tokens")]
    public int InputTokens { get; set; }
    
    [JsonPropertyName("output_tokens")]
    public int OutputTokens { get; set; }
}
