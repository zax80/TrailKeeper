using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;
using TrailKeeper.Data.Models;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Reviews;

namespace TrailKeeper.Services.Core;

public class ReviewService : IReviewService
{
    private const int MaxReviewsShown = 20;

    private readonly TrailKeeperDbContext dbContext;

    public ReviewService(TrailKeeperDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<ReviewSectionViewModel> GetSectionAsync(int trailId, string? userId, bool isAdministrator)
    {
        IQueryable<Review> reviews = dbContext.Reviews
            .AsNoTracking()
            .Where(r => r.TrailId == trailId);

        int count = await reviews.CountAsync();
        double? average = await reviews.AverageAsync(r => (double?)r.Rating);

        var latest = await reviews
            .OrderByDescending(r => r.CreatedOn)
            .ThenByDescending(r => r.Id)
            .Take(MaxReviewsShown)
            .Select(r => new { r.Id, r.UserId, r.User.UserName, r.Rating, r.Comment, r.CreatedOn })
            .ToListAsync();

        return new ReviewSectionViewModel
        {
            TrailId = trailId,
            AverageRating = average,
            ReviewsCount = count,
            IsAuthenticated = userId != null,
            HasReviewed = userId != null && await reviews.AnyAsync(r => r.UserId == userId),
            Reviews = latest
                .Select(r => new ReviewListItemViewModel
                {
                    Id = r.Id,
                    AuthorName = ToDisplayName(r.UserName),
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedOn = r.CreatedOn,
                    CanDelete = isAdministrator || r.UserId == userId
                })
                .ToList()
        };
    }

    public async Task<bool> CreateAsync(int trailId, string userId, ReviewFormViewModel model)
    {
        if (!await dbContext.Trails.AnyAsync(t => t.Id == trailId))
        {
            return false;
        }

        if (await dbContext.Reviews.AnyAsync(r => r.TrailId == trailId && r.UserId == userId))
        {
            return false;
        }

        dbContext.Reviews.Add(new Review
        {
            TrailId = trailId,
            UserId = userId,
            Rating = model.Rating,
            Comment = model.Comment.Trim(),
            CreatedOn = DateTime.UtcNow
        });

        try
        {
            await dbContext.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            // Two parallel requests passed the check above; the unique index rejected the second.
            return false;
        }
    }

    public async Task<int?> DeleteAsync(int reviewId, string userId, bool isAdministrator)
    {
        Review? review = await dbContext.Reviews.FirstOrDefaultAsync(r => r.Id == reviewId);

        if (review == null || (!isAdministrator && review.UserId != userId))
        {
            return null;
        }

        int trailId = review.TrailId;

        dbContext.Reviews.Remove(review);
        await dbContext.SaveChangesAsync();

        return trailId;
    }

    // Reviews are public, so the e-mail address used as user name is never shown in full.
    private static string ToDisplayName(string? userName)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return "Anonymous";
        }

        int atIndex = userName.IndexOf('@');

        return atIndex > 0 ? userName[..atIndex] : userName;
    }
}