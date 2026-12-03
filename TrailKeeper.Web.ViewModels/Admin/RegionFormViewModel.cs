using System.ComponentModel.DataAnnotations;
using static TrailKeeper.GCommon.ValidationConstants;

namespace TrailKeeper.Web.ViewModels.Admin;

public class RegionFormViewModel
{
    [Required(ErrorMessage = "Region name is required.")]
    [StringLength(RegionNameMaxLength, MinimumLength = RegionNameMinLength,
        ErrorMessage = "Region name must be between {2} and {1} characters.")]
    public string Name { get; set; } = null!;

    [StringLength(RegionDescriptionMaxLength,
        ErrorMessage = "Description cannot exceed {1} characters.")]
    public string? Description { get; set; }
}