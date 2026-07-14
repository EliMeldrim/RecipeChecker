using Microsoft.AspNetCore.Identity;

namespace RecipeChecker.Domain.Entities;

public class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;

    public List<HouseholdMember> Memberships { get; set; } = new();
}
