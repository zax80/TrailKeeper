namespace TrailKeeper.Web.ViewModels.Reviews;

public class ReviewListItemViewModel
{
    public int Id { get; set; }

    public string AuthorName { get; set; } = null!;

    public int Rating { get; set; }

    public string Comment { get; set; } = null!;

    public DateTime CreatedOn { get; set; }

    public bool CanDelete { get; set; }
}