using RecipeChecker.Domain.Entities;
using RecipeChecker.Service.Services;

namespace RecipeChecker.Tests;

[TestClass]
public class HouseholdServiceTests
{
    private TestDbFactory _factory = null!;
    private HouseholdService _service = null!;

    [TestInitialize]
    public void Init()
    {
        _factory = new TestDbFactory();
        _service = new HouseholdService(_factory.Db);

        _factory.Db.Users.AddRange(
            new ApplicationUser { Id = "alice", UserName = "alice@test.local" },
            new ApplicationUser { Id = "bob", UserName = "bob@test.local" });
        _factory.Db.SaveChanges();
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public async Task Create_MakesCreatorOwnerWithInviteCode()
    {
        var household = await _service.CreateAsync("Meldrim House", "alice");

        Assert.AreEqual(8, household.InviteCode.Length);
        var members = await _service.GetMembersAsync(household.Id);
        Assert.AreEqual(1, members.Count);
        Assert.AreEqual(HouseholdRole.Owner, members[0].Role);
    }

    [TestMethod]
    public async Task Join_WithValidCode_AddsMember()
    {
        var household = await _service.CreateAsync("Meldrim House", "alice");

        var joined = await _service.JoinAsync(household.InviteCode.ToLowerInvariant(), "bob");

        Assert.IsNotNull(joined);
        Assert.IsTrue(await _service.IsMemberAsync(household.Id, "bob"));
    }

    [TestMethod]
    public async Task Join_WithBadCode_ReturnsNull()
    {
        Assert.IsNull(await _service.JoinAsync("NOPE1234", "bob"));
    }

    [TestMethod]
    public async Task Join_Twice_DoesNotDuplicateMembership()
    {
        var household = await _service.CreateAsync("Meldrim House", "alice");
        await _service.JoinAsync(household.InviteCode, "bob");
        await _service.JoinAsync(household.InviteCode, "bob");

        var members = await _service.GetMembersAsync(household.Id);
        Assert.AreEqual(2, members.Count);
    }
}
