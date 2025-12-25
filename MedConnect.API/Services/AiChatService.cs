using MedConnect.API.DTOs;
using MedConnect.API.Models.MongoDB;
using MongoDB.Driver;

namespace MedConnect.API.Services;

public interface IAiChatService
{
    Task<ChatResponse> ChatAsync(long userId, string message, string? prescriptionId = null, List<string>? medicineNames = null);
    Task<List<ChatMessageDocument>> GetChatHistoryAsync(long userId, string? prescriptionId = null);
}

public class AiChatService : IAiChatService
{
    private readonly IClaudeAiService _claudeService;
    private readonly IMongoDatabase _mongoDatabase;
    private readonly ILogger<AiChatService> _logger;
    private readonly IMongoCollection<ChatHistoryDocument> _chatHistories;

    public AiChatService(
        IClaudeAiService claudeService,
        IMongoDatabase mongoDatabase,
        ILogger<AiChatService> logger)
    {
        _claudeService = claudeService;
        _mongoDatabase = mongoDatabase;
        _logger = logger;
        _chatHistories = _mongoDatabase.GetCollection<ChatHistoryDocument>("chat_histories");
    }

    public async Task<ChatResponse> ChatAsync(
        long userId, 
        string message, 
        string? prescriptionId = null, 
        List<string>? medicineNames = null)
    {
        try
        {
            _logger.LogInformation("Processing chat message for user {UserId}", userId);

            // Get or create chat history
            var chatHistory = await GetOrCreateChatHistoryAsync(userId, prescriptionId);

            // Build context from medicines if provided
            var context = BuildMedicineContext(medicineNames);

            // Convert chat history to the format expected by Claude service
            var chatMessages = chatHistory.Messages.Select(m => new ChatMessageDto
            {
                Role = m.Role,
                Content = m.Content
            }).ToList();

            // Get response from Claude
            var response = await _claudeService.ChatWithContextAsync(
                context ?? "",
                message,
                chatMessages
            );

            // Add messages to history
            chatHistory.Messages.Add(new ChatMessageDocument
            {
                Role = "user",
                Content = message,
                Timestamp = DateTime.UtcNow
            });

            chatHistory.Messages.Add(new ChatMessageDocument
            {
                Role = "assistant",
                Content = response,
                Timestamp = DateTime.UtcNow
            });

            // Keep only last 10 messages (5 exchanges)
            if (chatHistory.Messages.Count > 10)
            {
                chatHistory.Messages = chatHistory.Messages.Skip(chatHistory.Messages.Count - 10).ToList();
            }

            chatHistory.UpdatedAt = DateTime.UtcNow;

            // Update chat history in MongoDB
            await _chatHistories.ReplaceOneAsync(
                c => c.Id == chatHistory.Id,
                chatHistory,
                new ReplaceOptions { IsUpsert = true }
            );

            return new ChatResponse
            {
                Reply = response,
                ChatId = chatHistory.Id!,
                Timestamp = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat message");
            throw;
        }
    }

    public async Task<List<ChatMessageDocument>> GetChatHistoryAsync(long userId, string? prescriptionId = null)
    {
        var chatHistory = await GetOrCreateChatHistoryAsync(userId, prescriptionId);
        return chatHistory.Messages;
    }

    private async Task<ChatHistoryDocument> GetOrCreateChatHistoryAsync(long userId, string? prescriptionId)
    {
        var filter = prescriptionId != null
            ? Builders<ChatHistoryDocument>.Filter.And(
                Builders<ChatHistoryDocument>.Filter.Eq(c => c.UserId, userId),
                Builders<ChatHistoryDocument>.Filter.Eq(c => c.PrescriptionId, prescriptionId))
            : Builders<ChatHistoryDocument>.Filter.Eq(c => c.UserId, userId);

        var chatHistory = await _chatHistories.Find(filter)
            .SortByDescending(c => c.UpdatedAt)
            .FirstOrDefaultAsync();

        if (chatHistory == null)
        {
            chatHistory = new ChatHistoryDocument
            {
                UserId = userId,
                PrescriptionId = prescriptionId,
                Messages = new List<ChatMessageDocument>(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _chatHistories.InsertOneAsync(chatHistory);
        }

        return chatHistory;
    }

    private string? BuildMedicineContext(List<string>? medicineNames)
    {
        if (medicineNames == null || !medicineNames.Any())
            return null;

        return $@"The user is asking about medicines from their prescription. The medicines are:
{string.Join(", ", medicineNames)}

Please provide accurate pharmaceutical information, but always remind users to:
1. Consult their doctor or pharmacist for personalized advice
2. Never self-medicate or change dosages without medical supervision
3. Report any side effects to their healthcare provider immediately";
    }
}
