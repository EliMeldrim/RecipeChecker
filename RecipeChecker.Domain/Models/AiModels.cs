namespace RecipeChecker.Domain.Models;

/// <summary>One turn of the AI kitchen-assistant conversation.</summary>
public record ChatTurn(string Role, string Content);

/// <summary>Assistant reply plus the recipes it suggested, if any.</summary>
public record AiChatResult(string Reply, List<int> SuggestedRecipeIds);

/// <summary>An ingredient detected in a grocery photo.</summary>
public record DetectedItem(string Name, decimal Quantity, string Unit);
