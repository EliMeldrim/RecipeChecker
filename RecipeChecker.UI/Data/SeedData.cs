using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RecipeChecker.Domain.Entities;
using RecipeChecker.Infrastructure.Data;

namespace RecipeChecker.UI.Data;

/// <summary>Seeds a demo user, household, pantry, and a few public recipes on first run.</summary>
public static class SeedData
{
    public static async Task EnsureSeededAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        if (await db.Recipes.AnyAsync(r => r.IsPublic))
            return;

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        var demo = await userManager.FindByEmailAsync("demo@recipechecker.local");
        if (demo is null)
        {
            demo = new ApplicationUser
            {
                UserName = "demo@recipechecker.local",
                Email = "demo@recipechecker.local",
                DisplayName = "Demo Cook"
            };
            await userManager.CreateAsync(demo, "Demo123!");
        }

        var household = new Household { Name = "Demo Kitchen", InviteCode = "DEMOKIT1" };
        household.Members.Add(new HouseholdMember { UserId = demo.Id, Role = HouseholdRole.Owner });
        db.Households.Add(household);
        await db.SaveChangesAsync();

        db.InventoryItems.AddRange(
            new InventoryItem { HouseholdId = household.Id, Name = "Flour", Quantity = 5, Unit = "cup" },
            new InventoryItem { HouseholdId = household.Id, Name = "Eggs", Quantity = 12, Unit = "count" },
            new InventoryItem { HouseholdId = household.Id, Name = "Milk", Quantity = 4, Unit = "cup" },
            new InventoryItem { HouseholdId = household.Id, Name = "Butter", Quantity = 8, Unit = "tbsp" },
            new InventoryItem { HouseholdId = household.Id, Name = "Sugar", Quantity = 2, Unit = "cup" },
            new InventoryItem { HouseholdId = household.Id, Name = "Spaghetti", Quantity = 1, Unit = "lb" },
            new InventoryItem { HouseholdId = household.Id, Name = "Ground Beef", Quantity = 1, Unit = "lb" },
            new InventoryItem { HouseholdId = household.Id, Name = "Tomato Sauce", Quantity = 2, Unit = "cup" });

        db.Recipes.AddRange(
            new Recipe
            {
                Name = "Classic Pancakes",
                Description = "Fluffy weekend pancakes from scratch.",
                Servings = 4,
                IsPublic = true,
                OwnerUserId = demo.Id,
                HouseholdId = household.Id,
                StepsText = "Whisk the dry ingredients together.\n" +
                            "Beat the egg with milk and melted butter, then fold into the dry mix.\n" +
                            "Ladle onto a buttered griddle over medium heat.\n" +
                            "Flip when bubbles form; cook until golden on both sides.",
                Ingredients =
                {
                    new RecipeIngredient { Name = "Flour", Quantity = 1.5m, Unit = "cup" },
                    new RecipeIngredient { Name = "Eggs", Quantity = 1, Unit = "count" },
                    new RecipeIngredient { Name = "Milk", Quantity = 1.25m, Unit = "cup" },
                    new RecipeIngredient { Name = "Butter", Quantity = 3, Unit = "tbsp" },
                    new RecipeIngredient { Name = "Sugar", Quantity = 1, Unit = "tbsp" }
                }
            },
            new Recipe
            {
                Name = "Weeknight Spaghetti Bolognese",
                Description = "A quick meat sauce over pasta.",
                Servings = 4,
                IsPublic = true,
                OwnerUserId = demo.Id,
                HouseholdId = household.Id,
                StepsText = "Brown the ground beef in a large pan.\n" +
                            "Pour in the tomato sauce and simmer for 15 minutes.\n" +
                            "Boil the spaghetti until al dente, then drain.\n" +
                            "Serve the sauce over the pasta.",
                Ingredients =
                {
                    new RecipeIngredient { Name = "Spaghetti", Quantity = 1, Unit = "lb" },
                    new RecipeIngredient { Name = "Ground Beef", Quantity = 1, Unit = "lb" },
                    new RecipeIngredient { Name = "Tomato Sauce", Quantity = 2, Unit = "cup" }
                }
            },
            new Recipe
            {
                Name = "French Omelette",
                Description = "Three eggs, butter, and a soft fold.",
                Servings = 1,
                IsPublic = true,
                OwnerUserId = demo.Id,
                HouseholdId = household.Id,
                StepsText = "Beat the eggs until fully blended.\n" +
                            "Melt butter in a nonstick pan over medium-low heat.\n" +
                            "Pour in the eggs, stirring gently until softly set.\n" +
                            "Fold onto a plate and serve immediately.",
                Ingredients =
                {
                    new RecipeIngredient { Name = "Eggs", Quantity = 3, Unit = "count" },
                    new RecipeIngredient { Name = "Butter", Quantity = 1, Unit = "tbsp" }
                }
            });

        await db.SaveChangesAsync();
    }
}
