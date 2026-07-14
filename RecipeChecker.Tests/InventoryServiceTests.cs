using RecipeChecker.Domain.Entities;
using RecipeChecker.Domain.Models;
using RecipeChecker.Service.Services;

namespace RecipeChecker.Tests;

[TestClass]
public class InventoryServiceTests
{
    private TestDbFactory _factory = null!;
    private InventoryService _service = null!;
    private int _householdId;

    [TestInitialize]
    public async Task Init()
    {
        _factory = new TestDbFactory();
        _service = new InventoryService(_factory.Db);

        var household = new Household { Name = "Test", InviteCode = "TESTCODE" };
        _factory.Db.Households.Add(household);
        await _factory.Db.SaveChangesAsync();
        _householdId = household.Id;
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public async Task AddOrMerge_MergesSameNameAndUnit_CaseInsensitive()
    {
        await _service.AddOrMergeAsync(_householdId, "Flour", 2, "cup");
        await _service.AddOrMergeAsync(_householdId, "flour", 3, "CUP");

        var items = await _service.GetAsync(_householdId);
        Assert.AreEqual(1, items.Count);
        Assert.AreEqual(5m, items[0].Quantity);
    }

    [TestMethod]
    public async Task AddOrMerge_DifferentUnit_CreatesSeparateItem()
    {
        await _service.AddOrMergeAsync(_householdId, "Milk", 1, "gallon");
        await _service.AddOrMergeAsync(_householdId, "Milk", 2, "cup");

        var items = await _service.GetAsync(_householdId);
        Assert.AreEqual(2, items.Count);
    }

    [TestMethod]
    public async Task Deduct_ScalesByMultiplier()
    {
        await _service.AddOrMergeAsync(_householdId, "Eggs", 12, "count");
        var ingredients = new[] { new RecipeIngredient { Name = "Eggs", Quantity = 2, Unit = "count" } };

        var lines = await _service.DeductAsync(_householdId, ingredients, 2m);

        Assert.AreEqual(1, lines.Count);
        Assert.AreEqual(4m, lines[0].Deducted);
        Assert.AreEqual(8m, lines[0].Remaining);
        Assert.IsFalse(lines[0].Shortfall);
    }

    [TestMethod]
    public async Task Deduct_HalfBatch_UsesHalfQuantities()
    {
        await _service.AddOrMergeAsync(_householdId, "Flour", 5, "cup");
        var ingredients = new[] { new RecipeIngredient { Name = "Flour", Quantity = 3, Unit = "cup" } };

        var lines = await _service.DeductAsync(_householdId, ingredients, 0.5m);

        Assert.AreEqual(1.5m, lines[0].Deducted);
        Assert.AreEqual(3.5m, lines[0].Remaining);
    }

    [TestMethod]
    public async Task Deduct_Shortfall_ClampsAtZeroAndReports()
    {
        await _service.AddOrMergeAsync(_householdId, "Butter", 1, "tbsp");
        var ingredients = new[] { new RecipeIngredient { Name = "Butter", Quantity = 4, Unit = "tbsp" } };

        var lines = await _service.DeductAsync(_householdId, ingredients, 1m);

        Assert.IsTrue(lines[0].Shortfall);
        Assert.AreEqual(1m, lines[0].Deducted);
        Assert.AreEqual(0m, lines[0].Remaining);
    }

    [TestMethod]
    public async Task Deduct_MissingIngredient_ReportsShortfallWithZeroDeducted()
    {
        var ingredients = new[] { new RecipeIngredient { Name = "Saffron", Quantity = 1, Unit = "g" } };

        var lines = await _service.DeductAsync(_householdId, ingredients, 1m);

        Assert.IsTrue(lines[0].Shortfall);
        Assert.AreEqual(0m, lines[0].Deducted);
    }

    [TestMethod]
    public async Task AddDetectedItems_SkipsBlankAndNonPositive()
    {
        await _service.AddDetectedItemsAsync(_householdId, new[]
        {
            new DetectedItem("Apples", 6, "count"),
            new DetectedItem("", 3, "count"),
            new DetectedItem("Bananas", 0, "count")
        });

        var items = await _service.GetAsync(_householdId);
        Assert.AreEqual(1, items.Count);
        Assert.AreEqual("Apples", items[0].Name);
    }
}
