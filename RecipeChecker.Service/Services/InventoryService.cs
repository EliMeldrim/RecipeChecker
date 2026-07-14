using Microsoft.EntityFrameworkCore;
using RecipeChecker.Domain.Entities;
using RecipeChecker.Domain.Interfaces;
using RecipeChecker.Domain.Models;
using RecipeChecker.Infrastructure.Data;

namespace RecipeChecker.Service.Services;

public class InventoryService : IInventoryService
{
    private readonly AppDbContext _db;

    public InventoryService(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<InventoryItem>> GetAsync(int householdId) =>
        _db.InventoryItems
            .Where(i => i.HouseholdId == householdId)
            .OrderBy(i => i.Name)
            .ToListAsync();

    public async Task<InventoryItem> AddOrMergeAsync(int householdId, string name, decimal quantity, string unit)
    {
        var cleanName = name.Trim();
        var cleanUnit = unit.Trim();

        var existing = await FindByNameAndUnitAsync(householdId, cleanName, cleanUnit);
        if (existing is not null)
        {
            existing.Quantity += quantity;
            existing.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return existing;
        }

        var item = new InventoryItem
        {
            HouseholdId = householdId,
            Name = cleanName,
            Quantity = quantity,
            Unit = cleanUnit
        };
        _db.InventoryItems.Add(item);
        await _db.SaveChangesAsync();
        return item;
    }

    public async Task AddDetectedItemsAsync(int householdId, IEnumerable<DetectedItem> items)
    {
        foreach (var item in items)
        {
            if (string.IsNullOrWhiteSpace(item.Name) || item.Quantity <= 0)
                continue;
            await AddOrMergeAsync(householdId, item.Name, item.Quantity, item.Unit);
        }
    }

    public async Task<InventoryItem?> UpdateAsync(int itemId, int householdId, decimal quantity, string unit)
    {
        var item = await _db.InventoryItems
            .FirstOrDefaultAsync(i => i.Id == itemId && i.HouseholdId == householdId);
        if (item is null)
            return null;

        item.Quantity = quantity;
        item.Unit = unit.Trim();
        item.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return item;
    }

    public async Task<bool> DeleteAsync(int itemId, int householdId)
    {
        var item = await _db.InventoryItems
            .FirstOrDefaultAsync(i => i.Id == itemId && i.HouseholdId == householdId);
        if (item is null)
            return false;

        _db.InventoryItems.Remove(item);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<DeductionLine>> DeductAsync(int householdId, IEnumerable<RecipeIngredient> ingredients, decimal multiplier)
    {
        var lines = new List<DeductionLine>();

        foreach (var ingredient in ingredients)
        {
            var needed = ingredient.Quantity * multiplier;
            var item = await FindByNameAndUnitAsync(householdId, ingredient.Name, ingredient.Unit)
                       ?? await FindByNameAsync(householdId, ingredient.Name);

            if (item is null)
            {
                lines.Add(new DeductionLine(ingredient.Name, needed, ingredient.Unit, 0m, 0m, Shortfall: true));
                continue;
            }

            var deducted = Math.Min(item.Quantity, needed);
            item.Quantity -= deducted;
            item.UpdatedAt = DateTime.UtcNow;

            lines.Add(new DeductionLine(
                item.Name, needed, ingredient.Unit, deducted, item.Quantity,
                Shortfall: deducted < needed));
        }

        await _db.SaveChangesAsync();
        return lines;
    }

    private Task<InventoryItem?> FindByNameAndUnitAsync(int householdId, string name, string unit)
    {
        var lowerName = name.Trim().ToLower();
        var lowerUnit = unit.Trim().ToLower();
        return _db.InventoryItems.FirstOrDefaultAsync(i =>
            i.HouseholdId == householdId &&
            i.Name.ToLower() == lowerName &&
            i.Unit.ToLower() == lowerUnit);
    }

    private Task<InventoryItem?> FindByNameAsync(int householdId, string name)
    {
        var lowerName = name.Trim().ToLower();
        return _db.InventoryItems.FirstOrDefaultAsync(i =>
            i.HouseholdId == householdId &&
            i.Name.ToLower() == lowerName);
    }
}
