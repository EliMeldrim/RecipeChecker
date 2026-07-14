using Microsoft.EntityFrameworkCore;
using RecipeChecker.Domain.Entities;
using RecipeChecker.Domain.Interfaces;
using RecipeChecker.Domain.Models;
using RecipeChecker.Infrastructure.Data;

namespace RecipeChecker.Service.Services;

public class RecipeService : IRecipeService
{
    private readonly AppDbContext _db;
    private readonly IInventoryService _inventory;

    public RecipeService(AppDbContext db, IInventoryService inventory)
    {
        _db = db;
        _inventory = inventory;
    }

    public Task<Recipe?> GetAsync(int recipeId) =>
        _db.Recipes
            .Include(r => r.Ingredients)
            .Include(r => r.Owner)
            .FirstOrDefaultAsync(r => r.Id == recipeId);

    public Task<List<Recipe>> GetMineAsync(string userId) =>
        _db.Recipes
            .Include(r => r.Ingredients)
            .Where(r => r.OwnerUserId == userId)
            .OrderBy(r => r.Name)
            .ToListAsync();

    public Task<List<Recipe>> GetForHouseholdAsync(int householdId) =>
        _db.Recipes
            .Include(r => r.Ingredients)
            .Include(r => r.Owner)
            .Where(r => r.HouseholdId == householdId)
            .OrderBy(r => r.Name)
            .ToListAsync();

    public Task<List<Recipe>> GetPublicAsync() =>
        _db.Recipes
            .Include(r => r.Ingredients)
            .Include(r => r.Owner)
            .Where(r => r.IsPublic)
            .OrderBy(r => r.Name)
            .ToListAsync();

    public async Task<bool> CanViewAsync(int recipeId, string userId)
    {
        var recipe = await _db.Recipes.AsNoTracking().FirstOrDefaultAsync(r => r.Id == recipeId);
        if (recipe is null)
            return false;
        if (recipe.IsPublic || recipe.OwnerUserId == userId)
            return true;
        return await _db.HouseholdMembers
            .AnyAsync(m => m.HouseholdId == recipe.HouseholdId && m.UserId == userId);
    }

    public async Task<Recipe> CreateAsync(Recipe recipe)
    {
        recipe.Name = recipe.Name.Trim();
        _db.Recipes.Add(recipe);
        await _db.SaveChangesAsync();
        return recipe;
    }

    public async Task<Recipe?> UpdateAsync(Recipe recipe, string userId)
    {
        var existing = await _db.Recipes
            .Include(r => r.Ingredients)
            .FirstOrDefaultAsync(r => r.Id == recipe.Id && r.OwnerUserId == userId);
        if (existing is null)
            return null;

        existing.Name = recipe.Name.Trim();
        existing.Description = recipe.Description;
        existing.StepsText = recipe.StepsText;
        existing.Servings = recipe.Servings;
        existing.IsPublic = recipe.IsPublic;

        _db.RecipeIngredients.RemoveRange(existing.Ingredients);
        existing.Ingredients = recipe.Ingredients
            .Where(i => !string.IsNullOrWhiteSpace(i.Name))
            .Select(i => new RecipeIngredient
            {
                Name = i.Name.Trim(),
                Quantity = i.Quantity,
                Unit = i.Unit.Trim()
            })
            .ToList();

        await _db.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(int recipeId, string userId)
    {
        var recipe = await _db.Recipes
            .FirstOrDefaultAsync(r => r.Id == recipeId && r.OwnerUserId == userId);
        if (recipe is null)
            return false;

        _db.Recipes.Remove(recipe);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<RecipeAvailability> CheckAvailabilityAsync(int recipeId, int householdId)
    {
        var recipe = await GetAsync(recipeId);
        if (recipe is null)
            return new RecipeAvailability(recipeId, false, new List<string> { "Recipe not found" });

        var inventory = await _inventory.GetAsync(householdId);
        var missing = new List<string>();

        foreach (var ingredient in recipe.Ingredients)
        {
            var match = inventory.FirstOrDefault(i =>
                            string.Equals(i.Name, ingredient.Name, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(i.Unit, ingredient.Unit, StringComparison.OrdinalIgnoreCase))
                        ?? inventory.FirstOrDefault(i =>
                            string.Equals(i.Name, ingredient.Name, StringComparison.OrdinalIgnoreCase));

            if (match is null || match.Quantity < ingredient.Quantity)
                missing.Add($"{ingredient.Name} (need {ingredient.Quantity:0.###} {ingredient.Unit})");
        }

        return new RecipeAvailability(recipeId, missing.Count == 0, missing);
    }

    public async Task<CookResult> CookAsync(int recipeId, int householdId, string userId, decimal multiplier)
    {
        if (multiplier <= 0)
            throw new ArgumentOutOfRangeException(nameof(multiplier), "Multiplier must be positive.");

        var recipe = await GetAsync(recipeId);
        if (recipe is null)
            return new CookResult(false, "Unknown recipe", multiplier, new List<DeductionLine>());

        var lines = await _inventory.DeductAsync(householdId, recipe.Ingredients, multiplier);

        _db.CookEvents.Add(new CookEvent
        {
            RecipeId = recipeId,
            HouseholdId = householdId,
            UserId = userId,
            Multiplier = multiplier
        });
        await _db.SaveChangesAsync();

        return new CookResult(true, recipe.Name, multiplier, lines);
    }
}
