namespace TrailKeeper.Web.ViewModels.Reviews;

public class ReviewSectionViewModel
{
    public int TrailId { get; set; }

    public double? AverageRating { get; set; }

    public int ReviewsCount { get; set; }

    public IReadOnlyList<ReviewListItemViewModel> Reviews { get; set; } = Array.Empty<ReviewListItemViewModel>();

    public bool IsAuthenticated { get; set; }

    public bool HasReviewed { get; set; }

    public ReviewFormViewModel Form { get; set; } = new();
}