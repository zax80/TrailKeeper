using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;
using TrailKeeper.Data.Models;
using TrailKeeper.Services.Core;
using TrailKeeper.Web.ViewModels.Reviews;

namespace TrailKeeper.Services.Tests;

public class ReviewServiceTests
{
    private const string Alice = "user-1";
    private const string Bob = "user-2";

    private static async Task<(TrailKeeperDbContext Context, ReviewService Service, int TrailId)> CreateSutAsync()
    {
        var context = TestDbContextFactory.Create();
        TestData.SeedLookups(context);
        TestData.AddUser(context, Alice, "alice@example.com");
        TestData.AddUser(context, Bob, "bob@example.com");

        var trail = TestData.CreateTrail(1, 1);
        context.Trails.Add(trail);
        await context.SaveChangesAsync();

        return (context, new ReviewService(context), trail.Id);
    }

    private static Review CreateReview(int trailId, string userId, int rating, DateTime? createdOn = null) => new()
    {
        TrailId = trailId,
        UserId = userId,
        Rating = rating,
        Comment = "A perfectly fine comment.",
        CreatedOn = createdOn ?? DateTime.UtcNow
    };

    [Fact]
    public async Task CreateAsync_SavesTheReviewWithATrimmedComment()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var db = context;

        bool created = await service.CreateAsync(trailId, Alice, new ReviewFormViewModel { Rating = 4, Comment = "  Great trail!  " });

        Assert.True(created);
        var review = await context.Reviews.SingleAsync();
        Assert.Equal("Great trail!", review.Comment);
        Assert.Equal(4, review.Rating);
        Assert.Equal(Alice, review.UserId);
    }

    [Fact]
    public async Task CreateAsync_ReturnsFalseWhenTheTrailDoesNotExist()
    {
        var (context, service, _) = await CreateSutAsync();
        using var db = context;

        bool created = await service.CreateAsync(999, Alice, new ReviewFormViewModel { Rating = 5, Comment = "Nice one." });

        Assert.False(created);
        Assert.Empty(context.Reviews);
    }

    [Fact]
    public async Task CreateAsync_AllowsOnlyOneReviewPerUserAndTrail()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var db = context;
        var form = new ReviewFormViewModel { Rating = 5, Comment = "Loved it." };

        Assert.True(await service.CreateAsync(trailId, Alice, form));
        Assert.False(await service.CreateAsync(trailId, Alice, form));
        Assert.True(await service.CreateAsync(trailId, Bob, form));
        Assert.Equal(2, await context.Reviews.CountAsync());
    }

    [Fact]
    public async Task GetSectionAsync_CalculatesTheAverageAndCount()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var db = context;
        context.Reviews.AddRange(CreateReview(trailId, Alice, 5), CreateReview(trailId, Bob, 4));
        await context.SaveChangesAsync();

        var section = await service.GetSectionAsync(trailId, null, false);

        Assert.Equal(4.5, section.AverageRating);
        Assert.Equal(2, section.ReviewsCount);
        Assert.Equal(2, section.Reviews.Count);
    }

    [Fact]
    public async Task GetSectionAsync_HasNoAverageWhenThereAreNoReviews()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var db = context;

        var section = await service.GetSectionAsync(trailId, Alice, false);

        Assert.Null(section.AverageRating);
        Assert.Equal(0, section.ReviewsCount);
        Assert.Empty(section.Reviews);
        Assert.False(section.HasReviewed);
    }

    [Fact]
    public async Task GetSectionAsync_ShowsNewestReviewsFirstWithoutTheEmailDomain()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var db = context;
        context.Reviews.AddRange(
            CreateReview(trailId, Alice, 3, new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc)),
            CreateReview(trailId, Bob, 5, new DateTime(2026, 11, 5, 0, 0, 0, DateTimeKind.Utc)));
        await context.SaveChangesAsync();

        var section = await service.GetSectionAsync(trailId, null, false);

        Assert.Equal(new[] { "bob", "alice" }, section.Reviews.Select(r => r.AuthorName));
    }

    [Fact]
    public async Task GetSectionAsync_ReportsWhetherTheCurrentUserHasReviewed()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var db = context;
        context.Reviews.Add(CreateReview(trailId, Alice, 5));
        await context.SaveChangesAsync();

        Assert.True((await service.GetSectionAsync(trailId, Alice, false)).HasReviewed);
        Assert.False((await service.GetSectionAsync(trailId, Bob, false)).HasReviewed);

        var anonymous = await service.GetSectionAsync(trailId, null, false);
        Assert.False(anonymous.HasReviewed);
        Assert.False(anonymous.IsAuthenticated);
    }

    [Fact]
    public async Task GetSectionAsync_LetsUsersDeleteOnlyTheirOwnReviewsAndAdministratorsAll()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var db = context;
        context.Reviews.AddRange(CreateReview(trailId, Alice, 5), CreateReview(trailId, Bob, 4));
        await context.SaveChangesAsync();

        var asAlice = await service.GetSectionAsync(trailId, Alice, false);
        var asAdmin = await service.GetSectionAsync(trailId, "admin", true);
        var anonymous = await service.GetSectionAsync(trailId, null, false);

        Assert.Equal(1, asAlice.Reviews.Count(r => r.CanDelete));
        Assert.Equal("alice", asAlice.Reviews.Single(r => r.CanDelete).AuthorName);
        Assert.All(asAdmin.Reviews, r => Assert.True(r.CanDelete));
        Assert.All(anonymous.Reviews, r => Assert.False(r.CanDelete));
    }

    [Fact]
    public async Task DeleteAsync_RemovesTheUsersOwnReviewAndReturnsTheTrailId()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var db = context;
        var review = CreateReview(trailId, Alice, 5);
        context.Reviews.Add(review);
        await context.SaveChangesAsync();

        int? result = await service.DeleteAsync(review.Id, Alice, false);

        Assert.Equal(trailId, result);
        Assert.Empty(context.Reviews);
    }

    [Fact]
    public async Task DeleteAsync_RefusesOtherUsersReviewsButAllowsAdministrators()
    {
        var (context, service, trailId) = await CreateSutAsync();
        using var db = context;
        var review = CreateReview(trailId, Alice, 5);
        context.Reviews.Add(review);
        await context.SaveChangesAsync();

        Assert.Null(await service.DeleteAsync(review.Id, Bob, false));
        Assert.Equal(1, await context.Reviews.CountAsync());

        Assert.Equal(trailId, await service.DeleteAsync(review.Id, "admin", true));
        Assert.Empty(context.Reviews);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsNullForAMissingReview()
    {
        var (context, service, _) = await CreateSutAsync();
        using var db = context;

        Assert.Null(await service.DeleteAsync(999, Alice, true));
    }
}