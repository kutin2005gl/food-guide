namespace FoodGuideApp.Services;

// Công dụng: chuỗi giao diện dùng chung, đổi theo ngôn ngữ đang chọn.
// Dùng cho nhãn tĩnh trong XAML (x:Static trong DataTemplate) và gán lại khi trang hiện ra.
public static class UiText
{
    public static string HomeSubtitle => LanguageManager.Get(
        "Theo dõi vị trí, nhận diện POI gần nhất và mở nhanh nội dung thuyết minh.",
        "Track your location, detect the nearest POI and open its narration quickly.",
        "跟踪位置，识别最近的 POI 并快速打开讲解内容。",
        "위치를 추적하고 가장 가까운 POI를 찾아 음성 안내를 빠르게 엽니다.",
        "位置を追跡し、最寄りの POI を検出して音声案内をすばやく開きます。",
        "Suivez votre position, détectez le POI le plus proche et ouvrez sa narration.");

    public static string GpsStatus => LanguageManager.Get(
        "Trạng thái GPS", "GPS status", "GPS 状态", "GPS 상태", "GPS の状態", "État du GPS");

    public static string TourMap => LanguageManager.Get(
        "Bản đồ tham quan", "Sightseeing map", "观光地图", "관광 지도", "観光マップ", "Carte de visite");

    public static string You => LanguageManager.Get("Bạn", "You", "你", "나", "あなた", "Vous");

    public static string Nearest => LanguageManager.Get(
        "Gần nhất", "Nearest", "最近", "가장 가까움", "最寄り", "Le plus proche");

    public static string NearestPoi => LanguageManager.Get(
        "POI gần nhất", "Nearest POI", "最近的 POI", "가장 가까운 POI", "最寄りの POI", "POI le plus proche");

    public static string FoodNarration => LanguageManager.Get(
        "Thuyết minh ẩm thực", "Food narration", "美食讲解", "음식 해설", "グルメ案内", "Narration culinaire");

    public static string Description => LanguageManager.Get(
        "Mô tả", "Description", "描述", "설명", "説明", "Description");

    public static string NarrationAudio => LanguageManager.Get(
        "Âm thanh thuyết minh", "Narration audio", "讲解音频", "해설 오디오", "案内音声", "Audio de narration");

    public static string PoiListSubtitle => LanguageManager.Get(
        "Chọn điểm tham quan để xem ảnh, mô tả, khoảng cách và nội dung thuyết minh.",
        "Pick a place to see its photo, description, distance and narration.",
        "选择景点以查看图片、描述、距离和讲解内容。",
        "장소를 선택해 사진, 설명, 거리, 해설을 확인하세요.",
        "スポットを選んで写真、説明、距離、案内を確認します。",
        "Choisissez un lieu pour voir sa photo, sa description, la distance et la narration.");

    public static string NoPoiData => LanguageManager.Get(
        "Chưa có dữ liệu POI", "No POI data yet", "暂无 POI 数据", "POI 데이터가 없습니다",
        "POI データがありません", "Aucune donnée POI");

    public static string Photo => LanguageManager.Get("Ảnh", "Photo", "图片", "사진", "写真", "Photo");

    public static string TapForDetail => LanguageManager.Get(
        "Chạm để xem chi tiết", "Tap for details", "点击查看详情", "탭하여 자세히 보기",
        "タップして詳細を見る", "Touchez pour les détails");

    public static string TourSubtitle => LanguageManager.Get(
        "Khám phá các lộ trình gợi ý và những điểm dừng nổi bật.",
        "Explore suggested routes and highlight stops.",
        "探索推荐路线和精选站点。",
        "추천 코스와 주요 정류장을 둘러보세요.",
        "おすすめのルートと注目スポットを探索します。",
        "Découvrez les itinéraires suggérés et les arrêts incontournables.");

    public static string NoTourData => LanguageManager.Get(
        "Chưa có dữ liệu tour", "No tour data yet", "暂无旅游数据", "투어 데이터가 없습니다",
        "ツアーデータがありません", "Aucun circuit disponible");

    public static string Tour => LanguageManager.Get("Tour", "Tour", "旅游", "투어", "ツアー", "Circuit");
}
