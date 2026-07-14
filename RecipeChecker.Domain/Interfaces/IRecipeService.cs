using RecipeChecker.Domain.Entities;
using RecipeChecker.Domain.Models;

namespace RecipeChecker.Domain.Interfaces;

public interface IRecipeService
{
    Task<Recipe?> GetAsync(int recipeId);
    Task<List<Recipe>> GetMineAsync(string userId);
    Task<List<Recipe>> GetForHouseholdAsync(int householdId);
    Task<List<Recipe>> GetPublicAsync();

    /// <summary>True when the user may view the recipe (owner, household member, or public).</summary>
    Task<bool> CanViewAsync(int recipeId, string userId);

    Task<Recipe> CreateAsync(Recipe recipe);
    Task<Recipe?> UpdateAsync(Recipe recipe, string userId);
    Task<bool> DeleteAsync(int recipeId, string userId);

    Task<RecipeAvailability> CheckAvailabilityAsync(int recipeId, int householdId);
    Task<CookResult> CookAsync(int recipeId, int householdId, string userId, decimal multiplier);
}
