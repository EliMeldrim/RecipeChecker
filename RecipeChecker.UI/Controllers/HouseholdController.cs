using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RecipeChecker.Domain.Entities;
using RecipeChecker.Domain.Interfaces;
using RecipeChecker.UI.Extensions;

namespace RecipeChecker.UI.Controllers;

[Authorize]
public class HouseholdController : Controller
{
    private readonly IHouseholdService _households;
    private readonly UserManager<ApplicationUser> _userManager;

    public HouseholdController(IHouseholdService households, UserManager<ApplicationUser> userManager)
    {
        _households = households;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User)!;
        var households = await _households.GetForUserAsync(userId);
        ViewBag.ActiveHouseholdId = HttpContext.GetActiveHouseholdId();
        return View(households);
    }

    public async Task<IActionResult> Members(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        if (!await _households.IsMemberAsync(id, userId))
            return Forbid();

        var household = await _households.GetAsync(id);
        if (household is null)
            return NotFound();

        ViewBag.Household = household;
        var members = await _households.GetMembersAsync(id);
        return View(members);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Household name is required.";
            return RedirectToAction(nameof(Index));
        }

        var userId = _userManager.GetUserId(User)!;
        var household = await _households.CreateAsync(name, userId);
        HttpContext.SetActiveHouseholdId(household.Id);
        TempData["Success"] = $"Household \"{household.Name}\" created. Invite code: {household.InviteCode}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Join(string inviteCode)
    {
        if (string.IsNullOrWhiteSpace(inviteCode))
        {
            TempData["Error"] = "Enter an invite code.";
            return RedirectToAction(nameof(Index));
        }

        var userId = _userManager.GetUserId(User)!;
        var household = await _households.JoinAsync(inviteCode, userId);
        if (household is null)
        {
            TempData["Error"] = "No household found for that invite code.";
        }
        else
        {
            HttpContext.SetActiveHouseholdId(household.Id);
            TempData["Success"] = $"Joined \"{household.Name}\".";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Switch(int id, string? returnUrl)
    {
        var userId = _userManager.GetUserId(User)!;
        if (await _households.IsMemberAsync(id, userId))
            HttpContext.SetActiveHouseholdId(id);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction("Index", "Home");
    }
}
