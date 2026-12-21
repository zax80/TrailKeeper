using Microsoft.AspNetCore.Identity;
using TrailKeeper.GCommon;

namespace TrailKeeper.Data.Models;

public class TrailConditionReport
{
    public int Id { get; set; }

    public int TrailId { get; set; }

    public Trail Trail { get; set; } = null!;

    public string UserId { get; set; } = null!;

    public IdentityUser User { get; set; } = null!;

    public TrailCondition Condition { get; set; }

    public string? Note { get; set; }

    public DateTime ReportedOn { get; set; }
}