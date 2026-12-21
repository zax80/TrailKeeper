using System.ComponentModel.DataAnnotations;
using TrailKeeper.GCommon;
using static TrailKeeper.GCommon.ValidationConstants;

namespace TrailKeeper.Web.ViewModels.Conditions;

public class ConditionReportFormViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Please choose what you found on the trail.")]
    [EnumDataType(typeof(TrailCondition), ErrorMessage = "Please choose a valid condition.")]
    public TrailCondition? Condition { get; set; }

    [StringLength(ConditionNoteMaxLength, ErrorMessage = "The note can be at most {1} characters.")]
    public string? Note { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Condition == TrailCondition.Other && string.IsNullOrWhiteSpace(Note))
        {
            yield return new ValidationResult(
                "Please describe the conditions when you choose Other.",
                new[] { nameof(Note) });
        }
    }
}