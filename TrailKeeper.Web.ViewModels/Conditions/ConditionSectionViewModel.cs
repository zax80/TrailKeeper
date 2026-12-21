namespace TrailKeeper.Web.ViewModels.Conditions;

public class ConditionSectionViewModel
{
    public int TrailId { get; set; }

    public IReadOnlyList<ConditionReportViewModel> Reports { get; set; } = Array.Empty<ConditionReportViewModel>();

    public bool IsAuthenticated { get; set; }

    public bool CanReport { get; set; }

    public ConditionReportFormViewModel Form { get; set; } = new();
}