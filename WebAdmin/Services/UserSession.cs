namespace WebAdmin.Services;

public class UserSession
{
    public string? Username { get; private set; }
    public string? FullName { get; private set; }
    public string? Role { get; private set; }
    public int? PoiId { get; private set; }
    public string? Token { get; private set; }

    // Kiểm tra trạng thái đăng nhập
    public bool IsLoggedIn => Token is not null;

    // THÊM DÒNG NÀY: Kiểm tra xem có phải Admin không
    public bool IsAdmin => Role == "Admin";

    // Sự kiện thông báo thay đổi để NavMenu tự cập nhật
    public event Action? OnChange;

    public void Login(string token, string username, string fullName, string role, int? poiId)
    {
        Token = token;
        Username = username;
        FullName = fullName;
        Role = role;
        PoiId = poiId;
        OnChange?.Invoke();
    }

    public void Logout()
    {
        Token = null;
        Username = null;
        FullName = null;
        Role = null;
        PoiId = null;
        OnChange?.Invoke();
    }
}
