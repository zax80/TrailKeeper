using Microsoft.AspNetCore.Identity;

namespace TrailKeeper.Data.Models;

public class Review
{
    public int Id { get; set; }

    public int TrailId { get; set; }

    public Trail Trail { get; set; } = null!;

    public string UserId { get; set; } = null!;

    public IdentityUser User { get; set; } = null!;

    public int Rating { get; set; }

    public string Comment { get; set; } = null!;

    public DateTime CreatedOn { get; set; }
}