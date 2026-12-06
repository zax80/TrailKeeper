using System.ComponentModel.DataAnnotations;
using static TrailKeeper.GCommon.ValidationConstants;

namespace TrailKeeper.Web.ViewModels.Reviews;

public class ReviewFormViewModel
{
    [Range(ReviewRatingMin, ReviewRatingMax, ErrorMessage = "Please select a rating between {1} and {2}.")]
    public int Rating { get; set; }

    [Required(ErrorMessage = "Please write a comment.")]
    [StringLength(ReviewCommentMaxLength, MinimumLength = ReviewCommentMinLength,
        ErrorMessage = "The comment must be between {2} and {1} characters.")]
    public string Comment { get; set; } = null!;
}