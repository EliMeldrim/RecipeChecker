using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RecipeChecker.Domain.Entities;
using RecipeChecker.Domain.Interfaces;
using RecipeChecker.Domain.Models;

namespace RecipeChecker.UI.Controllers;

public class ChatController : BaseHouseholdController
{
    private readonly IAiService _ai;
    private readonly IInventoryService _inventory;
    private readonly IRecipeService _recipes;

    public ChatController(
        IAiService ai,
        IInventoryService inventory,
        IRecipeService recipes,
        IHouseholdService households,
        UserManager<ApplicationUser> userManager) : base(households, userManager)
    {
        _ai = ai;
        _inventory = inventory;
        _recipes = recipes;
    }

    public async Task<IActionResult> Index()
    {
        var householdId = await ResolveActiveHouseholdAsync();
        if (householdId is null)
            return RedirectToHouseholdSetup();

        ViewBag.AiConfigured = _ai.IsConfigured;
        return View();
    }

    public class ChatRequest
    {
        public string Message { get; set; } = string.Empty;
        public List<ChatTurnDto> History { get; set; } = new();
    }

    public class ChatTurnDto
    {
        public string Role { get; set; } = "user";
        public string Content { get; set; } = string.Empty;
    }

    [HttpPost]
    public async Task<IActionResult> Send([FromBody] ChatRequest request)
    {
        var householdId = await ResolveActiveHouseholdAsync();
        if (householdId is null)
            return BadRequest(new { error = "Create or join a household first." });

        if (string.IsNullOrWhiteSpace(request.Message))
            return BadRequest(new { error = "Message is required." });

        // The assistant may suggest anything the user can see: household + public recipes.
        var visible = (await _recipes.GetForHouseholdAsync(householdId.Value))
            .Concat(await _recipes.GetPublicAsync())
            .DistinctBy(r => r.Id)
            .ToList();

        var inventory = await _inventory.GetAsync(householdId.Value);
        var history = request.History
            .Select(t => new ChatTurn(t.Role, t.Content))
            .ToList();

        try
        {
            var result = await _ai.SuggestAsync(inventory, visible, history, request.Message);
            var suggestions = visible
                .Where(r => result.SuggestedRecipeIds.Contains(r.Id))
                .Select(r => new { id = r.Id, name = r.Name })
                .ToList();

            return Json(new { reply = result.Reply, recipes = suggestions });
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(503, new { error = ex.Message });
        }
    }
}
