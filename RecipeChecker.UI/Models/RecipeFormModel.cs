using RecipeChecker.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace RecipeChecker.UI.Models;

public class RecipeFormModel
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public string StepsText { get; set; } = string.Empty;

    [Range(1, 100)]
    public int Servings { get; set; } = 4;

    public bool IsPublic { get; set; }

    public List<IngredientRow> Ingredients { get; set; } = new() { new IngredientRow() };

    public class IngredientRow
    {
        public string Name { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public string Unit { get; set; } = string.Empty;
    }

    public Recipe ToEntity(string ownerUserId, int householdId) => new()
    {
        Name = Name,
        Description = Description ?? string.Empty,
        StepsText = StepsText,
        Servings = Servings,
        IsPublic = IsPublic,
        OwnerUserId = ownerUserId,
        HouseholdId = householdId,
        Ingredients = Ingredients
            .Where(i => !string.IsNullOrWhiteSpace(i.Name) && i.Quantity > 0)
            .Select(i => new RecipeIngredient
            {
                Name = i.Name.Trim(),
                Quantity = i.Quantity,
                Unit = string.IsNullOrWhiteSpace(i.Unit) ? "count" : i.Unit.Trim()
            })
            .ToList()
    };

    public static RecipeFormModel FromEntity(Recipe recipe) => new()
    {
        Id = recipe.Id,
        Name = recipe.Name,
        Description = recipe.Description,
        StepsText = recipe.StepsText,
        Servings = recipe.Servings,
        IsPublic = recipe.IsPublic,
        Ingredients = recipe.Ingredients
            .Select(i => new IngredientRow { Name = i.Name, Quantity = i.Quantity, Unit = i.Unit })
            .ToList()
    };
}
