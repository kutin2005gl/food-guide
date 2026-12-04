using Microsoft.EntityFrameworkCore;

namespace WebAPI.Models.Entities;

[PrimaryKey(nameof(TourId), nameof(Language))]
public class TourTranslation
{
    public int TourId { get; set; }
    public string Language { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";

    public Tour Tour { get; set; } = null!;
}
