using RecipeChecker.Domain.Entities;
using RecipeChecker.Service.Services;

namespace RecipeChecker.Tests;

[TestClass]
public class RecipeServiceTests
{
    private TestDbFactory _factory = null!;
    private InventoryService _inventory = null!;
    private RecipeService _service = null!;
    private int _householdId;
    private const string UserId = "user-1";

    [TestInitialize]
    public async Task Init()
    {
        _factory = new TestDbFactory();
        _inventory = new InventoryService(_factory.Db);
        _service = new RecipeService(_factory.Db, _inventory);

        var user = new ApplicationUser { Id = UserId, UserName = "test@test.local", DisplayName = "Tester" };
        _factory.Db.Users.Add(user);

        var household = new Household { Name = "Test", InviteCode = "TESTCOD2" };
        household.Members.Add(new HouseholdMember { UserId = UserId, Role = HouseholdRole.Owner });
        _factory.Db.Households.Add(household);
        await _factory.Db.SaveChangesAsync();
        _householdId = household.Id;
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    private Task<Recipe> AddPancakesAsync() =>
        _service.CreateAsync(new Recipe
        {
            Name = "Pancakes",
            OwnerUserId = UserId,
            HouseholdId = _householdId,
            StepsText = "Mix.\nCook.",
            Servings = 4,
            Ingredients =
            {
                new RecipeIngredient { Name = "Flour", Quantity = 2, Unit = "cup" },
                new RecipeIngredient { Name = "Eggs", Quantity = 1, Unit = "count" }
            }
        });

    [TestMethod]
    public async Task CheckAvailability_TrueWhenPantryCovers()
    {
        var recipe = await AddPancakesAsync();
        await _inventory.AddOrMergeAsync(_householdId, "Flour", 3, "cup");
        await _inventory.AddOrMergeAsync(_householdId, "Eggs", 6, "count");

        var availability = await _service.CheckAvailabilityAsync(recipe.Id, _householdId);

        Assert.IsTrue(availability.CanMake);
        Assert.AreEqual(0, availability.MissingIngredients.Count);
    }

    [TestMethod]
    public async Task CheckAvailability_ReportsMissing()
    {
        var recipe = await AddPancakesAsync();
        await _inventory.AddOrMergeAsync(_householdId, "Flour", 1, "cup");

        var availability = await _service.CheckAvailabilityAsync(recipe.Id, _householdId);

        Assert.IsFalse(availability.CanMake);
        Assert.AreEqual(2, availability.MissingIngredients.Count);
    }

    [TestMethod]
    public async Task Cook_DeductsInventoryAndLogsEvent()
    {
        var recipe = await AddPancakesAsync();
        await _inventory.AddOrMergeAsync(_householdId, "Flour", 5, "cup");
        await _inventory.AddOrMergeAsync(_householdId, "Eggs", 6, "count");

        var result = await _service.CookAsync(recipe.Id, _householdId, UserId, 2m);

        Assert.IsTrue(result.Success);
        Assert.IsFalse(result.HasShortfalls);

        var items = await _inventory.GetAsync(_householdId);
        Assert.AreEqual(1m, items.First(i => i.Name == "Flour").Quantity);
        Assert.AreEqual(4m, items.First(i => i.Name == "Eggs").Quantity);
        Assert.AreEqual(1, _factory.Db.CookEvents.Count());
    }

    [TestMethod]
    public async Task CanView_PublicRecipe_VisibleToStranger()
    {
        var recipe = await AddPancakesAsync();
        recipe.IsPublic = true;
        await _factory.Db.SaveChangesAsync();

        Assert.IsTrue(await _service.CanViewAsync(recipe.Id, "stranger"));
    }

    [TestMethod]
    public async Task CanView_PrivateRecipe_HiddenFromStranger()
    {
        var recipe = await AddPancakesAsync();

        Assert.IsFalse(await _service.CanViewAsync(recipe.Id, "stranger"));
        Assert.IsTrue(await _service.CanViewAsync(recipe.Id, UserId));
    }

    [TestMethod]
    public async Task Update_OnlyOwnerCanEdit()
    {
        var recipe = await AddPancakesAsync();
        recipe.Name = "Hacked";

        var result = await _service.UpdateAsync(recipe, "someone-else");

        Assert.IsNull(result);
    }
}
