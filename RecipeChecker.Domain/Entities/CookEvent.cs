namespace RecipeChecker.Domain.Entities;

public class CookEvent
{
    public int Id { get; set; }
    public int RecipeId { get; set; }
    public int HouseholdId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public decimal Multiplier { get; set; } = 1m;
    public DateTime CookedAt { get; set; } = DateTime.UtcNow;

    public Recipe? Recipe { get; set; }
}
