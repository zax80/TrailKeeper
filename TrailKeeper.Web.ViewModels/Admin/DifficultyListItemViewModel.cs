namespace TrailKeeper.Web.ViewModels.Admin;

public class DifficultyListItemViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public int Level { get; set; }

    public int TrailsCount { get; set; }
}