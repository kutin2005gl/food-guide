namespace WebAPI.Models;

public sealed record TourResponseDto(
    int Id,
    string Name,
    string Description,
    bool IsActive,
    IReadOnlyList<TourStopResponseDto> Pois);

public sealed record TourStopResponseDto(int Order, int PoiId, string Name);
