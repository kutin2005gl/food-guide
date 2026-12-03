using System.Text.Json;

namespace FoodGuideApp.Services;

internal readonly record struct PlaceMapPoint(int Number, string Name, double Latitude, double Longitude, double Radius = 0)
{
    public static bool HasCoordinates(double latitude, double longitude) =>
        latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180;
}

internal static class PlaceMap
{
    public static HtmlWebViewSource Create(IReadOnlyList<PlaceMapPoint> points, bool numbered = false)
    {
        var json = JsonSerializer.Serialize(points);
        var numberedJs = numbered ? "true" : "false";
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
                .stop-marker { display: grid; place-items: center; background: #1c1a16; color: #fff; border: 2px solid white; border-radius: 6px; box-shadow: 2px 2px #1c1a16; font: 700 13px monospace; }
                .stop-marker.selected { background: #00704a; }
                .leaflet-popup-content-wrapper { border: 2px solid #1c1a16; border-radius: 6px; box-shadow: 2px 2px #1c1a16; }
                </style>
                <div id="notice" role="status" hidden></div>
                <div id="map"></div>
                <script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"></script>
                <script>
                const points = {{json}};
                const numbered = {{numberedJs}};
                const notice = document.getElementById('notice');
                function showError() { notice.textContent = {{errorText}}; notice.hidden = false; }
                if (!window.L) {
                  showError();
                } else {
                  const map = L.map('map', {zoomControl: false, scrollWheelZoom: false});
                  const stops = new Map();
                  const locations = points.map(p => [p.Latitude, p.Longitude]);
                  const tiles = L.tileLayer('https://tile.openstreetmap.de/{z}/{x}/{y}.png', {
                    maxZoom: 19, attribution: '&copy; OpenStreetMap contributors'
                  }).addTo(map);
                  tiles.once('tileerror', showError);
                  tiles.once('tileload', () => notice.hidden = true);
                  if (numbered && locations.length > 1) {
                    L.polyline(locations, { color: '#1c1a16', dashArray: '5 5', weight: 3 }).addTo(map);
                  }
                  points.forEach(p => {
                    const position = [p.Latitude, p.Longitude];
                    const marker = numbered
                      ? L.marker(position, {icon: L.divIcon({
                          className: 'stop-marker', html: String(p.Number), iconSize: [26, 26]})})
                      : L.circleMarker(position, {radius: 10, color: '#1c1a16', weight: 2,
                          fillColor: '#00704a', fillOpacity: 1});
                    const caption = document.createElement('strong');
                    caption.textContent = p.Name;
                    marker.addTo(map).bindPopup(caption);
                    stops.set(p.Number, marker);
                    if (p.Radius > 0) {
                      L.circle(position, {radius: p.Radius, color: '#00704a', fillOpacity: 0.12,
                        dashArray: '4 4', weight: 2}).addTo(map);
                    }
                  });
                  window.resetMap = () => locations.length > 1
                    ? map.fitBounds(locations, {padding: [24, 32], maxZoom: 18})
                    : map.setView(locations[0], 18);
                  window.focusStop = (order) => {
                    const marker = stops.get(order);
                    if (!marker) return;
                    stops.forEach(stop => stop.getElement()?.classList.remove('selected'));
                    marker.getElement()?.classList.add('selected');
                    map.setView(marker.getLatLng(), 18);
                    marker.openPopup();
                  };
                  window.resetMap();
                }
                </script>
                </html>
                """
        };
    }
}
