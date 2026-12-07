using System.Text.Json.Serialization;

namespace WebAPI.Models;

public sealed record TourResponseDto(
    int Id,
    string Name,
    string Description,
    bool IsActive,
    IReadOnlyList<TourStopResponseDto> Pois)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SourceName { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SourceDescription { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? DistanceMeters { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? DistanceGroup { get; init; }
}

public sealed record TourStopResponseDto(int Order, int PoiId, string Name);

public sealed record TourTranslationDto(string Language, string Name, string Description);
