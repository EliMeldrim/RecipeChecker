namespace RecipeChecker.Domain.Entities;

public class Recipe
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>Steps separated by newlines; rendered as an ordered list.</summary>
    public string StepsText { get; set; } = string.Empty;

    public int Servings { get; set; } = 1;
    public bool IsPublic { get; set; }

    public string OwnerUserId { get; set; } = string.Empty;
    public int HouseholdId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser? Owner { get; set; }
    public Household? Household { get; set; }
    public List<RecipeIngredient> Ingredients { get; set; } = new();
}
