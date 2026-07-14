using Microsoft.EntityFrameworkCore;
using RecipeChecker.Domain.Entities;
using RecipeChecker.Domain.Interfaces;
using RecipeChecker.Infrastructure.Data;
using System.Security.Cryptography;

namespace RecipeChecker.Service.Services;

public class HouseholdService : IHouseholdService
{
    private readonly AppDbContext _db;

    public HouseholdService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Household> CreateAsync(string name, string userId)
    {
        var household = new Household
        {
            Name = name.Trim(),
            InviteCode = await GenerateUniqueInviteCodeAsync()
        };
        household.Members.Add(new HouseholdMember
        {
            UserId = userId,
            Role = HouseholdRole.Owner
        });

        _db.Households.Add(household);
        await _db.SaveChangesAsync();
        return household;
    }

    public async Task<Household?> JoinAsync(string inviteCode, string userId)
    {
        var code = inviteCode.Trim().ToUpperInvariant();
        var household = await _db.Households
            .FirstOrDefaultAsync(h => h.InviteCode == code);
        if (household is null)
            return null;

        var alreadyMember = await _db.HouseholdMembers
            .AnyAsync(m => m.HouseholdId == household.Id && m.UserId == userId);
        if (!alreadyMember)
        {
            _db.HouseholdMembers.Add(new HouseholdMember
            {
                HouseholdId = household.Id,
                UserId = userId,
                Role = HouseholdRole.Member
            });
            await _db.SaveChangesAsync();
        }
        return household;
    }

    public Task<List<Household>> GetForUserAsync(string userId) =>
        _db.Households
            .Where(h => h.Members.Any(m => m.UserId == userId))
            .OrderBy(h => h.Name)
            .ToListAsync();

    public Task<Household?> GetAsync(int householdId) =>
        _db.Households.FirstOrDefaultAsync(h => h.Id == householdId);

    public Task<List<HouseholdMember>> GetMembersAsync(int householdId) =>
        _db.HouseholdMembers
            .Include(m => m.User)
            .Where(m => m.HouseholdId == householdId)
            .OrderBy(m => m.Role).ThenBy(m => m.JoinedAt)
            .ToListAsync();

    public Task<bool> IsMemberAsync(int householdId, string userId) =>
        _db.HouseholdMembers.AnyAsync(m => m.HouseholdId == householdId && m.UserId == userId);

    private async Task<string> GenerateUniqueInviteCodeAsync()
    {
        // Unambiguous alphabet: no O/0, I/1, L
        const string alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var code = string.Concat(Enumerable.Range(0, 8)
                .Select(_ => alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)]));
            if (!await _db.Households.AnyAsync(h => h.InviteCode == code))
                return code;
        }
        throw new InvalidOperationException("Could not generate a unique invite code.");
    }
}
