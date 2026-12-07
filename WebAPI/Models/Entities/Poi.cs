using System.Text.Json.Serialization;

namespace WebAPI.Models.Entities;

public class Poi
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string? ImagePath { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double RadiusMeters { get; set; } = 30;
    public bool IsActive { get; set; } = true;
    public bool IsVerified { get; set; } = true;
    public string? Province { get; set; }
    public string? Category { get; set; }
    public string? Address { get; set; }
    public string? OpeningHours { get; set; }
    public string? SourceUrls { get; set; }
    public string? Warnings { get; set; }
    public string? DataSource { get; set; }
    public string? ExternalKey { get; set; }
    public int? ParentPoiId { get; set; }
    [JsonIgnore]
    public Poi? ParentPoi { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string? VerifiedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [JsonIgnore]
    public ICollection<Poi> Children { get; set; } = new List<Poi>();
    public ICollection<Translation> Translations { get; set; } = new List<Translation>();
    public ICollection<AudioFile> AudioFiles { get; set; } = new List<AudioFile>();
}
