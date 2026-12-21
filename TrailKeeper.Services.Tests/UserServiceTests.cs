using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;
using TrailKeeper.Services.Core;
using TrailKeeper.Services.Core.Contracts;
using static TrailKeeper.GCommon.ApplicationConstants;

namespace TrailKeeper.Services.Tests;

public class UserServiceTests
{
    private const string Admin = "admin-1";
    private const string Alice = "user-1";
    private const string Bob = "user-2";

    private static TrailKeeperDbContext CreateContext()
    {
        var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);
        TestUserManagerFactory.SeedRoles(context);

        AddUser(context, Admin, "admin@example.com");
        AddUser(context, Alice, "alice@example.com");
        AddUser(context, Bob, "bob@example.com");

        context.UserRoles.Add(new IdentityUserRole<string> { UserId = Admin, RoleId = AdministratorRoleId });
        context.SaveChanges();

        return context;
    }

    private static void AddUser(TrailKeeperDbContext context, string id, string email)
    {
        context.Users.Add(new IdentityUser
        {
            Id = id,
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            SecurityStamp = Guid.NewGuid().ToString()
        });
    }

    private static UserService CreateService(TrailKeeperDbContext context)
        => new(context, TestUserManagerFactory.Create(context));

    private static async Task<bool> IsAdministratorAsync(TrailKeeperDbContext context, string userId)
        => await context.UserRoles.AnyAsync(ur => ur.UserId == userId && ur.RoleId == AdministratorRoleId);

    [Fact]
    public async Task GetPagedAsync_ReturnsUsersOrderedByEmailWithRolesAndCounts()
    {
        using var context = CreateContext();
        var trail = TestData.CreateTrail(1, 1);
        trail.CreatorId = Alice;
        context.Trails.Add(trail);
        await context.SaveChangesAsync();
        var service = CreateService(context);

        var result = await service.GetPagedAsync(null, 1, Admin);

        Assert.Equal(new[] { "admin@example.com", "alice@example.com", "bob@example.com" }, result.Items.Select(u => u.Email));
        Assert.True(result.Items[0].IsAdministrator);
        Assert.True(result.Items[0].IsCurrentUser);
        Assert.False(result.Items[1].IsAdministrator);
        Assert.Equal(1, result.Items[1].TrailsCount);
        Assert.Equal(3, result.TotalCount);
    }

    [Theory]
    [InlineData("alice", "alice@example.com")]
    [InlineData("  bob  ", "bob@example.com")]
    [InlineData("nobody", "")]
    public async Task GetPagedAsync_FiltersByEmail(string searchTerm, string expected)
    {
        using var context = CreateContext();
        var service = CreateService(context);

        var result = await service.GetPagedAsync(searchTerm, 1, Admin);

        Assert.Equal(expected, string.Join(",", result.Items.Select(u => u.Email)));
    }

    [Fact]
    public async Task GetPagedAsync_KeepsThePageInsideTheValidRange()
    {
        using var context = CreateContext();
        var service = CreateService(context);

        var result = await service.GetPagedAsync(null, 99, Admin);

        Assert.Equal(1, result.Page);
        Assert.Equal(3, result.Items.Count);
    }

    [Fact]
    public async Task SetAdministratorAsync_GrantsAndRemovesTheRole()
    {
        using var context = CreateContext();
        var service = CreateService(context);

        Assert.Equal(UserActionResult.Done, await service.SetAdministratorAsync(Alice, true, Admin));
        Assert.True(await IsAdministratorAsync(context, Alice));

        Assert.Equal(UserActionResult.Done, await service.SetAdministratorAsync(Alice, false, Admin));
        Assert.False(await IsAdministratorAsync(context, Alice));
    }

    [Fact]
    public async Task SetAdministratorAsync_ChangesTheSecurityStamp()
    {
        using var context = CreateContext();
        string before = (await context.Users.SingleAsync(u => u.Id == Alice)).SecurityStamp!;
        var service = CreateService(context);

        await service.SetAdministratorAsync(Alice, true, Admin);

        Assert.NotEqual(before, (await context.Users.SingleAsync(u => u.Id == Alice)).SecurityStamp);
    }

    [Fact]
    public async Task SetAdministratorAsync_RefusesToChangeTheCurrentUser()
    {
        using var context = CreateContext();
        var service = CreateService(context);

        Assert.Equal(UserActionResult.CannotChangeOwnAccount, await service.SetAdministratorAsync(Admin, false, Admin));
        Assert.True(await IsAdministratorAsync(context, Admin));
    }

    [Fact]
    public async Task SetAdministratorAsync_KeepsTheLastAdministrator()
    {
        using var context = CreateContext();
        var service = CreateService(context);

        // Alice is asked to remove the only administrator; she is not changing her own account.
        var result = await service.SetAdministratorAsync(Admin, false, Alice);

        Assert.Equal(UserActionResult.LastAdministrator, result);
        Assert.True(await IsAdministratorAsync(context, Admin));
    }

    [Fact]
    public async Task SetAdministratorAsync_ReturnsUserNotFoundForAnUnknownId()
    {
        using var context = CreateContext();
        var service = CreateService(context);

        Assert.Equal(UserActionResult.UserNotFound, await service.SetAdministratorAsync("missing", true, Admin));
    }

    [Fact]
    public async Task SetLockedAsync_BlocksAndUnblocksTheUser()
    {
        using var context = CreateContext();
        var service = CreateService(context);

        Assert.Equal(UserActionResult.Done, await service.SetLockedAsync(Bob, true, Admin));
        Assert.True((await service.GetPagedAsync("bob", 1, Admin)).Items.Single().IsLockedOut);

        Assert.Equal(UserActionResult.Done, await service.SetLockedAsync(Bob, false, Admin));
        Assert.False((await service.GetPagedAsync("bob", 1, Admin)).Items.Single().IsLockedOut);
    }

    [Fact]
    public async Task SetLockedAsync_RefusesToBlockAnAdministratorOrTheCurrentUser()
    {
        using var context = CreateContext();
        await CreateService(context).SetAdministratorAsync(Alice, true, Admin);
        var service = CreateService(context);

        Assert.Equal(UserActionResult.AdministratorCannotBeLocked, await service.SetLockedAsync(Alice, true, Admin));
        Assert.Equal(UserActionResult.CannotChangeOwnAccount, await service.SetLockedAsync(Admin, true, Admin));
        Assert.Equal(UserActionResult.UserNotFound, await service.SetLockedAsync("missing", true, Admin));
    }
}