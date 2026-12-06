using System.Text.Json;

namespace FoodGuideApp.Services;

internal readonly record struct PlaceMapPoint(int Number, string Name, double Latitude, double Longitude, double Radius = 0)
{
    public static bool HasCoordinates(double latitude, double longitude) =>
        latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180;
}

internal static class PlaceMap
{
    public static HtmlWebViewSource Create(IReadOnlyList<PlaceMapPoint> points)
    {
        var json = JsonSerializer.Serialize(points);
        var errorText = JsonSerializer.Serialize(LanguageManager.Get(
            "Không tải được bản đồ", "Map unavailable", "无法加载地图",
            "지도를 불러올 수 없습니다", "地図を読み込めません", "Carte indisponible"));
        return new HtmlWebViewSource
        {
            Html = $$"""
                <!doctype html>
                <html lang="vi">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <link rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css">
                <style>
                html, body, #map { margin: 0; height: 100%; background: #eee5d0; color: #1c1a16; }
                #notice { position: absolute; z-index: 999; margin: 12px; background: #faf6ee; padding: 8px; font: 14px sans-serif; }
                .leaflet-popup-content-wrapper { border: 2px solid #1c1a16; border-radius: 6px; box-shadow: 2px 2px #1c1a16; }
                </style>
                <div id="notice" role="status" hidden></div>
                <div id="map"></div>
                <script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"></script>
                <script>
                const points = {{json}};
                const notice = document.getElementById('notice');
                function showError() { notice.textContent = {{errorText}}; notice.hidden = false; }
                if (!window.L) {
                  showError();
                } else {
                  const map = L.map('map', {zoomControl: false, scrollWheelZoom: false});
                  map.attributionControl.setPrefix(false);
                  const locations = points.map(p => [p.Latitude, p.Longitude]);
                  const tiles = L.tileLayer('https://tile.openstreetmap.de/{z}/{x}/{y}.png', {
                    maxZoom: 19, attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
                  }).addTo(map);
                  tiles.once('tileerror', showError);
                  tiles.once('tileload', () => notice.hidden = true);
                  points.forEach(p => {
                    const position = [p.Latitude, p.Longitude];
                    const marker = L.circleMarker(position, {radius: 10, color: '#1c1a16', weight: 2,
                      fillColor: '#00704a', fillOpacity: 1});
                    const caption = document.createElement('strong');
                    caption.textContent = p.Name;
                    marker.addTo(map).bindPopup(caption);
                    if (p.Radius > 0) {
                      L.circle(position, {radius: p.Radius, color: '#00704a', fillOpacity: 0.12,
                        dashArray: '4 4', weight: 2}).addTo(map);
                    }
                  });
                  if (locations.length > 1) map.fitBounds(locations, {padding: [24, 32], maxZoom: 18});
                  else map.setView(locations[0], 18);
                }
                </script>
                </html>
                """
        };
    }
}
