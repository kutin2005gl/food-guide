namespace FoodGuideApp.Services;

public static class LocalizationHelper
{
    public static string ChooseProvince => LanguageManager.Get(
        "Chọn tỉnh/thành", "Choose a province or city", "选择省或市", "성 또는 시 선택", "省・市を選択", "Choisir une province ou une ville");

    public static string UseMyLocation => LanguageManager.Get(
        "Dùng vị trí của tôi", "Use my location", "使用我的位置", "내 위치 사용", "現在地を使用", "Utiliser ma position");

    public static string RetryLocation => LanguageManager.Get(
        "Thử lại vị trí", "Retry location", "重试定位", "위치 다시 시도", "位置情報を再試行", "Réessayer la localisation");

    public static string LocationUnavailable => LanguageManager.Get(
        "Chưa có vị trí thiết bị.", "Device location is unavailable.", "无法获取设备位置。", "기기 위치를 사용할 수 없습니다.",
        "端末の位置情報を利用できません。", "La position de l’appareil est indisponible.");

    public static string LocationDisabled => LanguageManager.Get(
        "Vị trí đang tắt trong Cài đặt.", "Location is off in Settings.", "已在设置中关闭定位。", "설정에서 위치 사용이 꺼져 있습니다.",
        "設定で位置情報がオフになっています。", "La localisation est désactivée dans les paramètres.");

    public static string GettingLocation => LanguageManager.Get(
        "Đang lấy vị trí…", "Getting location…", "正在获取位置…", "위치 가져오는 중…", "位置情報を取得中…", "Obtention de la position…");

    public static string StartTour => LanguageManager.Get(
        "Bắt đầu tour", "Start tour", "开始路线", "투어 시작", "ツアーを開始", "Commencer le circuit");

    public static string EndTour => LanguageManager.Get(
        "Kết thúc tour", "End tour", "结束路线", "투어 종료", "ツアーを終了", "Terminer le circuit");

    public static string NearTours => LanguageManager.Get(
        "Gần bạn", "Near you", "你附近", "내 주변", "近くのツアー", "Près de vous");

    public static string RegionalTours => LanguageManager.Get(
        "Tỉnh lân cận", "Nearby provinces", "邻近省份", "인근 지역", "近隣の地域", "Provinces voisines");

    public static string OtherTours => LanguageManager.Get(
        "Nơi khác", "Elsewhere", "其他地区", "기타 지역", "その他の地域", "Ailleurs");

    public static string GetCurrentLanguage()
    {
        return Preferences.Get("language", "vi").Trim().ToLower();
    }

    public static string GetText(string key)
    {
        string lang = GetCurrentLanguage();

        return key switch
        {
            "tour_page_title" => lang switch
            {
                "en" => "Tours",
                "zh" => "旅游列表",
                "ko" => "투어 목록",
                "ja" => "ツアー一覧",
                "fr" => "Liste des circuits",
                _ => "Danh sách tour"
            },

            "tour_points_count" => lang switch
            {
                "en" => "Number of places: {0}",
                "zh" => "景点数量: {0}",
                "ko" => "장소 수: {0}",
                "ja" => "スポット数: {0}",
                "fr" => "Nombre de lieux : {0}",
                _ => "Số điểm: {0}"
            },

            "error_title" => lang switch
            {
                "en" => "Error",
                "zh" => "错误",
                "ko" => "오류",
                "ja" => "エラー",
                "fr" => "Erreur",
                _ => "Lỗi"
            },

            "poi_not_found" => lang switch
            {
                "en" => "POI information not found.",
                "zh" => "未找到 POI 信息。",
                "ko" => "POI 정보를 찾을 수 없습니다.",
                "ja" => "POI 情報が見つかりません。",
                "fr" => "Informations du POI introuvables.",
                _ => "Không tìm thấy thông tin POI."
            },

            "invalid_poi_coordinates" => lang switch
            {
                "en" => "Invalid POI coordinates:",
                "zh" => "POI 坐标无效：",
                "ko" => "유효하지 않은 POI 좌표:",
                "ja" => "無効な POI 座標:",
                "fr" => "Coordonnées POI invalides :",
                _ => "Tọa độ POI không hợp lệ:"
            },

            "ok" => lang switch
            {
                "en" => "OK",
                "zh" => "确定",
                "ko" => "확인",
                "ja" => "OK",
                "fr" => "OK",
                _ => "OK"
            },
            "tour_detail_poi_section" => lang switch
            {
                "en" => "List of sightseeing / food places",
                "zh" => "景点 / 美食地点列表",
                "ko" => "관광지 / 음식 장소 목록",
                "ja" => "観光地 / グルメスポット一覧",
                "fr" => "Liste des lieux touristiques / gastronomiques",
                _ => "Danh sách điểm tham quan / ẩm thực"
            },

            _ => key
        };
    }
}
