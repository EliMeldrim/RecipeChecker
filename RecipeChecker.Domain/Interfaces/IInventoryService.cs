using RecipeChecker.Domain.Entities;
using RecipeChecker.Domain.Models;

namespace RecipeChecker.Domain.Interfaces;

public interface IInventoryService
{
    Task<List<InventoryItem>> GetAsync(int householdId);
    Task<InventoryItem> AddOrMergeAsync(int householdId, string name, decimal quantity, string unit);
    Task AddDetectedItemsAsync(int householdId, IEnumerable<DetectedItem> items);
    Task<InventoryItem?> UpdateAsync(int itemId, int householdId, decimal quantity, string unit);
    Task<bool> DeleteAsync(int itemId, int householdId);

    /// <summary>
    /// Deducts scaled recipe ingredients from household inventory. Quantities never go
    /// below zero; any gap is reported as a shortfall line rather than blocking the cook.
    /// </summary>
    Task<List<DeductionLine>> DeductAsync(int householdId, IEnumerable<RecipeIngredient> ingredients, decimal multiplier);
}
