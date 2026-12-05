using System.ComponentModel.DataAnnotations;

namespace TrailKeeper.Web.ViewModels.Trails;

public enum TrailSorting
{
    [Display(Name = "Name (A-Z)")]
    Name = 0,

    [Display(Name = "Newest first")]
    Newest = 1,

    [Display(Name = "Shortest first")]
    ShortestFirst = 2,

    [Display(Name = "Longest first")]
    LongestFirst = 3,

    [Display(Name = "Easiest first")]
    EasiestFirst = 4
}