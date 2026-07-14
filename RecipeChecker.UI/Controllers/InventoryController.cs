using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RecipeChecker.Domain.Entities;
using RecipeChecker.Domain.Interfaces;
using RecipeChecker.Domain.Models;
using System.Text.Json;

namespace RecipeChecker.UI.Controllers;

public class InventoryController : BaseHouseholdController
{
    private readonly IInventoryService _inventory;
    private readonly IAiService _ai;

    private const long MaxPhotoBytes = 10 * 1024 * 1024;
    private static readonly string[] AllowedPhotoTypes = { "image/jpeg", "image/png", "image/webp", "image/gif" };

    public InventoryController(
        IInventoryService inventory,
        IAiService ai,
        IHouseholdService households,
        UserManager<ApplicationUser> userManager) : base(households, userManager)
    {
        _inventory = inventory;
        _ai = ai;
    }

    public async Task<IActionResult> Index()
    {
        var householdId = await ResolveActiveHouseholdAsync();
        if (householdId is null)
            return RedirectToHouseholdSetup();

        var items = await _inventory.GetAsync(householdId.Value);
        ViewBag.AiConfigured = _ai.IsConfigured;
        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(string name, decimal quantity, string unit)
    {
        var householdId = await ResolveActiveHouseholdAsync();
        if (householdId is null)
            return RedirectToHouseholdSetup();

        if (string.IsNullOrWhiteSpace(name) || quantity <= 0)
        {
            TempData["Error"] = "Name and a positive quantity are required.";
            return RedirectToAction(nameof(Index));
        }

        await _inventory.AddOrMergeAsync(householdId.Value, name, quantity, unit ?? "count");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, decimal quantity, string unit)
    {
        var householdId = await ResolveActiveHouseholdAsync();
        if (householdId is null)
            return RedirectToHouseholdSetup();

        await _inventory.UpdateAsync(id, householdId.Value, quantity, unit ?? "count");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var householdId = await ResolveActiveHouseholdAsync();
        if (householdId is null)
            return RedirectToHouseholdSetup();

        await _inventory.DeleteAsync(id, householdId.Value);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Photo()
    {
        var householdId = await ResolveActiveHouseholdAsync();
        if (householdId is null)
            return RedirectToHouseholdSetup();

        ViewBag.AiConfigured = _ai.IsConfigured;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxPhotoBytes)]
    public async Task<IActionResult> Analyze(IFormFile photo)
    {
        var householdId = await ResolveActiveHouseholdAsync();
        if (householdId is null)
            return RedirectToHouseholdSetup();

        if (photo is null || photo.Length == 0)
        {
            TempData["Error"] = "Choose a photo first.";
            return RedirectToAction(nameof(Photo));
        }
        if (!AllowedPhotoTypes.Contains(photo.ContentType))
        {
            TempData["Error"] = "Please upload a JPEG, PNG, WebP, or GIF image.";
            return RedirectToAction(nameof(Photo));
        }

        try
        {
            using var stream = new MemoryStream();
            await photo.CopyToAsync(stream);
            var detected = await _ai.AnalyzePhotoAsync(stream.ToArray(), photo.ContentType);

            if (detected.Count == 0)
            {
                TempData["Error"] = "No groceries were detected in that photo.";
                return RedirectToAction(nameof(Photo));
            }

            TempData["DetectedItems"] = JsonSerializer.Serialize(detected);
            return RedirectToAction(nameof(PhotoReview));
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Photo));
        }
    }

    public IActionResult PhotoReview()
    {
        if (TempData["DetectedItems"] is not string json)
            return RedirectToAction(nameof(Photo));

        TempData.Keep("DetectedItems");
        var detected = JsonSerializer.Deserialize<List<DetectedItem>>(json) ?? new List<DetectedItem>();
        return View(detected);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmDetected(List<DetectedItemForm> items)
    {
        var householdId = await ResolveActiveHouseholdAsync();
        if (householdId is null)
            return RedirectToHouseholdSetup();

        var selected = items
            .Where(i => i.Include && !string.IsNullOrWhiteSpace(i.Name) && i.Quantity > 0)
            .Select(i => new DetectedItem(i.Name, i.Quantity, i.Unit ?? "count"))
            .ToList();

        await _inventory.AddDetectedItemsAsync(householdId.Value, selected);
        TempData["Success"] = $"Added {selected.Count} item(s) to your inventory.";
        return RedirectToAction(nameof(Index));
    }

    public class DetectedItemForm
    {
        public bool Include { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public string? Unit { get; set; }
    }
}
