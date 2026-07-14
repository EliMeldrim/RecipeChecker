namespace RecipeChecker.Domain.Entities;

public class Household
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string InviteCode { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<HouseholdMember> Members { get; set; } = new();
    public List<InventoryItem> InventoryItems { get; set; } = new();
    public List<Recipe> Recipes { get; set; } = new();
}
