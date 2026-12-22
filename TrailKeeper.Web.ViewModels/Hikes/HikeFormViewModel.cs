using System.ComponentModel.DataAnnotations;

namespace TrailKeeper.Web.ViewModels.Hikes;

public class HikeFormViewModel
{
    [Required(ErrorMessage = "Please choose the date of the hike.")]
    public DateOnly? HikedOn { get; set; }
}