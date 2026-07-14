using RecipeChecker.Domain.Entities;

namespace RecipeChecker.Domain.Interfaces;

public interface IHouseholdService
{
    Task<Household> CreateAsync(string name, string userId);
    Task<Household?> JoinAsync(string inviteCode, string userId);
    Task<List<Household>> GetForUserAsync(string userId);
    Task<Household?> GetAsync(int householdId);
    Task<List<HouseholdMember>> GetMembersAsync(int householdId);
    Task<bool> IsMemberAsync(int householdId, string userId);
}
