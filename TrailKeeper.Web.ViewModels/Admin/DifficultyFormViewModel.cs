using System.ComponentModel.DataAnnotations;
using static TrailKeeper.GCommon.ValidationConstants;

namespace TrailKeeper.Web.ViewModels.Admin;

public class DifficultyFormViewModel
{
    [Required(ErrorMessage = "Difficulty name is required.")]
    [StringLength(DifficultyNameMaxLength, MinimumLength = DifficultyNameMinLength,
        ErrorMessage = "Difficulty name must be between {2} and {1} characters.")]
    public string Name { get; set; } = null!;

    [Range(DifficultyLevelMin, DifficultyLevelMax,
        ErrorMessage = "Level must be between {1} and {2}.")]
    public int Level { get; set; }
}