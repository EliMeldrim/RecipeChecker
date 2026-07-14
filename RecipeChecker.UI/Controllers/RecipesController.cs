using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RecipeChecker.Domain.Entities;
using RecipeChecker.Domain.Interfaces;
using RecipeChecker.UI.Models;

namespace RecipeChecker.UI.Controllers;

public class RecipesController : BaseHouseholdController
{
    private readonly IRecipeService _recipes;

    public RecipesController(
        IRecipeService recipes,
        IHouseholdService households,
        UserManager<ApplicationUser> userManager) : base(households, userManager)
    {
        _recipes = recipes;
    }

    public async Task<IActionResult> Index(string tab = "household")
    {
        var householdId = await ResolveActiveHouseholdAsync();
        if (householdId is null)
            return RedirectToHouseholdSetup();

        var recipes = tab switch
        {
            "mine" => await _recipes.GetMineAsync(CurrentUserId),
            "public" => await _recipes.GetPublicAsync(),
            _ => await _recipes.GetForHouseholdAsync(householdId.Value)
        };

        var availability = new Dictionary<int, bool>();
        foreach (var recipe in recipes)
            availability[recipe.Id] = (await _recipes.CheckAvailabilityAsync(recipe.Id, householdId.Value)).CanMake;

        ViewBag.Tab = tab;
        ViewBag.Availability = availability;
        return View(recipes);
    }

    public async Task<IActionResult> Details(int id)
    {
        if (!await _recipes.CanViewAsync(id, CurrentUserId))
            return Forbid();

        var recipe = await _recipes.GetAsync(id);
        if (recipe is null)
            return NotFound();

        var householdId = await ResolveActiveHouseholdAsync();
        if (householdId is not null)
            ViewBag.Availability = await _recipes.CheckAvailabilityAsync(id, householdId.Value);

        ViewBag.IsOwner = recipe.OwnerUserId == CurrentUserId;
        return View(recipe);
    }

    public IActionResult Create() => View(new RecipeFormModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RecipeFormModel form)
    {
        var householdId = await ResolveActiveHouseholdAsync();
        if (householdId is null)
            return RedirectToHouseholdSetup();

        if (!ModelState.IsValid)
            return View(form);

        var recipe = form.ToEntity(CurrentUserId, householdId.Value);
        if (recipe.Ingredients.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Add at least one ingredient.");
            return View(form);
        }

        await _recipes.CreateAsync(recipe);
        TempData["Success"] = $"Recipe \"{recipe.Name}\" saved.";
        return RedirectToAction(nameof(Details), new { id = recipe.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var recipe = await _recipes.GetAsync(id);
        if (recipe is null)
            return NotFound();
        if (recipe.OwnerUserId != CurrentUserId)
            return Forbid();

        return View(RecipeFormModel.FromEntity(recipe));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RecipeFormModel form)
    {
        if (!ModelState.IsValid)
            return View(form);

        var recipe = form.ToEntity(CurrentUserId, householdId: 0);
        recipe.Id = id;

        var updated = await _recipes.UpdateAsync(recipe, CurrentUserId);
        if (updated is null)
            return Forbid();

        TempData["Success"] = $"Recipe \"{updated.Name}\" updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (await _recipes.DeleteAsync(id, CurrentUserId))
            TempData["Success"] = "Recipe deleted.";
        else
            TempData["Error"] = "You can only delete your own recipes.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cook(int id, decimal multiplier)
    {
        var householdId = await ResolveActiveHouseholdAsync();
        if (householdId is null)
            return RedirectToHouseholdSetup();

        if (!await _recipes.CanViewAsync(id, CurrentUserId))
            return Forbid();

        if (multiplier <= 0 || multiplier > 100)
        {
            TempData["Error"] = "Choose a batch size between 0 and 100.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await _recipes.CookAsync(id, householdId.Value, CurrentUserId, multiplier);
        return View("CookResult", result);
    }
}
