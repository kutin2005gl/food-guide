// Bản đồ Leaflet cho trang "Duyệt dữ liệu": một marker kéo được + vòng bán kính.
// Blazor giữ trạng thái (lat/lng/radius); file này chỉ vẽ và báo lại khi người duyệt kéo/chạm bản đồ.
window.fgReviewMap = (function () {
    var map = null;
    var container = null;
    var marker = null;
    var circle = null;
    var lastKey = null;

    function pinIcon() {
        return L.divIcon({
            className: 'review-pin',
            html: '<span></span>',
            iconSize: [28, 28],
            iconAnchor: [14, 14]
        });
    }

    function destroy() {
        if (map) {
            map.remove();
        }
        map = container = marker = circle = lastKey = null;
    }

    function report(ref) {
        var p = marker.getLatLng();
        circle.setLatLng(p);
        if (ref) {
            ref.invokeMethodAsync('OnMapPositionChanged', p.lat, p.lng);
        }
    }

    return {
        // key đổi (chọn địa điểm khác) thì căn lại bản đồ; cùng key chỉ cập nhật marker/vòng tròn.
        render: function (containerId, key, lat, lng, radius, ref) {
            var el = document.getElementById(containerId);
            if (!el || typeof L === 'undefined') {
                return;
            }
            if (map && container !== el) {
                destroy();
            }

            var pos = [lat, lng];
            var r = Math.max(1, radius || 30);

            if (!map) {
                el.innerHTML = '';
                container = el;
                map = L.map(el, { zoomControl: true }).setView(pos, 17);
                L.tileLayer('https://tile.openstreetmap.de/{z}/{x}/{y}.png', {
                    maxZoom: 19,
                    attribution: '&copy; OpenStreetMap contributors'
                }).addTo(map);
                circle = L.circle(pos, {
                    radius: r,
                    color: '#c8431f',
                    weight: 3,
                    fillColor: '#c8431f',
                    fillOpacity: 0.18
                }).addTo(map);
                marker = L.marker(pos, {
                    draggable: true,
                    keyboard: true,
                    icon: pinIcon(),
                    title: 'Vị trí địa điểm. Kéo để chỉnh, hoặc nhập vĩ độ và kinh độ bên dưới.',
                    alt: 'Vị trí địa điểm'
                }).addTo(map);
                marker.on('drag', function () { circle.setLatLng(marker.getLatLng()); });
                marker.on('dragend', function () { report(ref); });
                map.on('click', function (ev) {
                    marker.setLatLng(ev.latlng);
                    report(ref);
                });
            } else {
                marker.setLatLng(pos);
                circle.setLatLng(pos);
                circle.setRadius(r);
            }

            var recenter = lastKey !== key;
            lastKey = key;
            var m = map;
            var apply = function () {
                if (map !== m) {
                    return;
                }
                m.invalidateSize();
                if (recenter) {
                    // Không animate: apply() chạy hai lần liên tiếp, fitBounds animate lần hai làm lệch vị trí ghim.
                    m.fitBounds(circle.getBounds(), { padding: [32, 32], maxZoom: 18, animate: false });
                }
            };
            apply();
            setTimeout(apply, 60);
        },
        // Trên màn hình hẹp danh sách nằm trên chi tiết: cuộn xuống phần chi tiết sau khi chọn.
        reveal: function () {
            if (!window.matchMedia('(max-width: 1023.98px)').matches) {
                return;
            }
            setTimeout(function () {
                var detail = document.getElementById('review-detail');
                if (detail) {
                    detail.scrollIntoView({ block: 'start' });
                }
            }, 80);
        },
        dispose: destroy
    };
})();
