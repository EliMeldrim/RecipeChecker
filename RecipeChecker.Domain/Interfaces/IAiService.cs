using RecipeChecker.Domain.Entities;
using RecipeChecker.Domain.Models;

namespace RecipeChecker.Domain.Interfaces;

public interface IAiService
{
    bool IsConfigured { get; }

    /// <summary>
    /// Kitchen-assistant chat: given the household inventory and visible recipes,
    /// answers the user and suggests recipe ids they could cook.
    /// </summary>
    Task<AiChatResult> SuggestAsync(
        List<InventoryItem> inventory,
        List<Recipe> recipes,
        List<ChatTurn> history,
        string userMessage);

    /// <summary>Analyzes a grocery photo and returns the ingredients it contains.</summary>
    Task<List<DetectedItem>> AnalyzePhotoAsync(byte[] imageBytes, string contentType);
}
