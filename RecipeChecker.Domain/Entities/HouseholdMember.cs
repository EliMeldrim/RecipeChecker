namespace RecipeChecker.Domain.Entities;

public enum HouseholdRole
{
    Owner = 0,
    Member = 1
}

public class HouseholdMember
{
    public int Id { get; set; }
    public int HouseholdId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public HouseholdRole Role { get; set; } = HouseholdRole.Member;
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    public Household? Household { get; set; }
    public ApplicationUser? User { get; set; }
}
