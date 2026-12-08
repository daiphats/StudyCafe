using System.Globalization;

namespace StudyCafe_Ver1;

public enum AppLanguage { English, Vietnamese }
public enum UserRole { Staff, Owner }

/// <summary>
/// Trạng thái dùng chung cho cả app: ngôn ngữ đang chọn, vai trò người dùng.
/// Trang nào cũng có thể đọc từ đây để hiện đúng ngôn ngữ và đúng quyền.
/// </summary>
public static class AppState
{
    /// Ngôn ngữ mặc định: tiếng Anh.
    public static AppLanguage Language { get; set; } = AppLanguage.English;

    // TODO [Đăng nhập]: gán vai trò và tên thật sau khi đăng nhập (đọc từ NhanVien + VaiTro).
    public static UserRole Role { get; set; } = UserRole.Staff;
    public static string StaffName { get; set; } = "Kiệt";

    public static bool IsOwner => Role == UserRole.Owner;
    public static bool IsEnglish => Language == AppLanguage.English;

    static readonly CultureInfo En = new("en-US");
    static readonly CultureInfo Vi = new("vi-VN");
    public static CultureInfo Culture => IsEnglish ? En : Vi;

    /// Chọn chữ theo ngôn ngữ đang dùng: L("Dashboard", "Tổng quan").
    public static string L(string en, string vi) => IsEnglish ? en : vi;

    /// 2900000 → "2,900,000 VND" (EN) hoặc "2.900.000đ" (VI)
    public static string Money(decimal amount) =>
        IsEnglish ? amount.ToString("N0", En) + " VND" : amount.ToString("N0", Vi) + "đ";

    /// 2 giờ 15 phút → "2h 15m" (EN) hoặc "2 giờ 15" (VI)
    public static string Duration(TimeSpan time)
    {
        int h = (int)time.TotalHours;
        int m = time.Minutes;
        if (IsEnglish) return h > 0 ? $"{h}h {m}m" : $"{m}m";
        if (h == 0) return $"{m} phút";
        return m == 0 ? $"{h} giờ" : $"{h} giờ {m}";
    }
}