namespace RecipeChecker.Domain.Models;

/// <summary>What happened to one ingredient line when a recipe was cooked.</summary>
public record DeductionLine(string Name, decimal Needed, string Unit, decimal Deducted, decimal Remaining, bool Shortfall);

/// <summary>Result of cooking a recipe at a given multiplier.</summary>
public record CookResult(bool Success, string RecipeName, decimal Multiplier, List<DeductionLine> Lines)
{
    public bool HasShortfalls => Lines.Any(l => l.Shortfall);
}

/// <summary>A recipe paired with whether the household inventory can cover it.</summary>
public record RecipeAvailability(int RecipeId, bool CanMake, List<string> MissingIngredients);
