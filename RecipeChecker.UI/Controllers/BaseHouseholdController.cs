using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RecipeChecker.Domain.Entities;
using RecipeChecker.Domain.Interfaces;
using RecipeChecker.UI.Extensions;

namespace RecipeChecker.UI.Controllers;

/// <summary>
/// Base for controllers that operate on the user's active household.
/// Resolves the household from the cookie and verifies membership.
/// </summary>
[Authorize]
public abstract class BaseHouseholdController : Controller
{
    protected readonly IHouseholdService Households;
    protected readonly UserManager<ApplicationUser> UserManager;

    protected BaseHouseholdController(IHouseholdService households, UserManager<ApplicationUser> userManager)
    {
        Households = households;
        UserManager = userManager;
    }

    protected string CurrentUserId => UserManager.GetUserId(User)!;

    /// <summary>
    /// Returns the active household id, falling back to the user's first household.
    /// Null means the user has no household yet and should be redirected.
    /// </summary>
    protected async Task<int?> ResolveActiveHouseholdAsync()
    {
        var active = HttpContext.GetActiveHouseholdId();
        if (active.HasValue && await Households.IsMemberAsync(active.Value, CurrentUserId))
            return active.Value;

        var first = (await Households.GetForUserAsync(CurrentUserId)).FirstOrDefault();
        if (first is null)
            return null;

        HttpContext.SetActiveHouseholdId(first.Id);
        return first.Id;
    }

    protected IActionResult RedirectToHouseholdSetup()
    {
        TempData["Error"] = "Create or join a household first.";
        return RedirectToAction("Index", "Household");
    }
}
