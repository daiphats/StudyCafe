using System.Globalization;

namespace StudyCafe_Ver1;

public enum AppLanguage { English, Vietnamese }

/// <summary>
/// Trạng thái dùng chung cho cả app: ngôn ngữ đang chọn, người đứng quầy, quản lý đang mở khu quản lý.
/// Trang nào cũng có thể đọc từ đây để hiện đúng ngôn ngữ và đúng quyền.
/// </summary>
public static class AppState
{
    /// Ngôn ngữ mặc định: tiếng Anh.
    public static AppLanguage Language { get; set; } = AppLanguage.English;

    // Người đang đứng quầy, gán trong Db.SignIn
    public static int StaffId { get; set; }
    public static string StaffName { get; set; } = "";

    // Quản lý đang mở khu quản lý (đăng nhập riêng ở tab "Quản lý"); null khi ở quầy
    public static StaffCard? Manager { get; set; }
    public static bool InManager => Manager != null;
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
        if (time < TimeSpan.Zero) time = TimeSpan.Zero; // đồng hồ máy lệch với SQL Server
        time = TimeSpan.FromSeconds(Math.Round(time.TotalSeconds)); // số giờ lẻ từ SQL bị cắt đuôi, không làm tròn thì hụt 1 phút
        int h = (int)time.TotalHours;
        int m = time.Minutes;
        if (IsEnglish) return h > 0 ? $"{h}h {m}m" : $"{m}m";
        if (h == 0) return $"{m} phút";
        return m == 0 ? $"{h} giờ" : $"{h} giờ {m}";
    }
}