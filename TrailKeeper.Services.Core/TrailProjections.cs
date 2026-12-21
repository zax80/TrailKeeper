using System.Linq.Expressions;
using TrailKeeper.Data.Models;
using TrailKeeper.Web.ViewModels.Trails;

namespace TrailKeeper.Services.Core;

internal static class TrailProjections
{
    public static readonly Expression<Func<Trail, TrailListItemViewModel>> ListItem =
        t => new TrailListItemViewModel
        {
            Id = t.Id,
            Name = t.Name,
            RegionName = t.Region.Name,
            DifficultyName = t.Difficulty.Name,
            LengthKm = t.LengthKm,
            DurationHours = t.DurationHours,
            CreatorId = t.CreatorId
        };
}