using Microsoft.AspNetCore.Identity;

namespace TrailKeeper.Data.Models;

public class Favorite
{
    public string UserId { get; set; } = null!;

    public IdentityUser User { get; set; } = null!;

    public int TrailId { get; set; }

    public Trail Trail { get; set; } = null!;

    public DateTime CreatedOn { get; set; }
}