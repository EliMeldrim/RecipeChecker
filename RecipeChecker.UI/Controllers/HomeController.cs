using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecipeChecker.Domain.Entities;
using RecipeChecker.Domain.Interfaces;
using RecipeChecker.Infrastructure.Data;
using RecipeChecker.UI.Models;
using System.Diagnostics;

namespace RecipeChecker.UI.Controllers;

public class HomeController : BaseHouseholdController
{
    private readonly IInventoryService _inventory;
    private readonly IRecipeService _recipes;
    private readonly AppDbContext _db;

    public HomeController(
        IInventoryService inventory,
        IRecipeService recipes,
        AppDbContext db,
        IHouseholdService households,
        UserManager<ApplicationUser> userManager) : base(households, userManager)
    {
        _inventory = inventory;
        _recipes = recipes;
        _db = db;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        if (!(User.Identity?.IsAuthenticated ?? false))
            return View("Landing");

        var householdId = await ResolveActiveHouseholdAsync();
        if (householdId is null)
            return RedirectToHouseholdSetup();

        var household = await Households.GetAsync(householdId.Value);
        var inventory = await _inventory.GetAsync(householdId.Value);
        var recipes = (await _recipes.GetForHouseholdAsync(householdId.Value))
            .Concat(await _recipes.GetPublicAsync())
            .DistinctBy(r => r.Id)
            .ToList();

        var canMake = new List<Recipe>();
        foreach (var recipe in recipes)
        {
            if ((await _recipes.CheckAvailabilityAsync(recipe.Id, householdId.Value)).CanMake)
                canMake.Add(recipe);
        }

        var recentCooks = await _db.CookEvents
            .Include(c => c.Recipe)
            .Where(c => c.HouseholdId == householdId.Value)
            .OrderByDescending(c => c.CookedAt)
            .Take(5)
            .ToListAsync();

        ViewBag.Household = household;
        ViewBag.InventoryCount = inventory.Count;
        ViewBag.CanMake = canMake;
        ViewBag.RecentCooks = recentCooks;
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
