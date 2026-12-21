using TrailKeeper.GCommon;

namespace TrailKeeper.Web.ViewModels.Conditions;

public class ConditionReportViewModel
{
    public int Id { get; set; }

    public TrailCondition Condition { get; set; }

    public string? Note { get; set; }

    public string AuthorName { get; set; } = null!;

    public int DaysAgo { get; set; }

    public bool CanDelete { get; set; }
}