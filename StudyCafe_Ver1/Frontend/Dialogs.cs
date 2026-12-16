namespace StudyCafe_Ver1;

/// <summary>
/// Hộp thoại "khóa" (UPD1.1): trong lúc hộp thoại đang mở, nút X của cửa sổ bị làm mờ và Alt+F4 không có tác dụng,
/// người dùng phải bấm nút trong hộp thoại trước. Trang phía sau (ví dụ form đăng nhập) giữ nguyên.
/// Dùng thay cho DisplayAlertAsync ở những chỗ cần chắc người dùng đã đọc thông báo.
/// Phần chặn cửa sổ nằm ở App.xaml.cs (SetCloseEnabled) và Platforms/Windows/WindowCloseButton.cs.
/// </summary>
public static class Dialogs
{
    static int openCount;

    /// Đang có hộp thoại khóa mở hay không. App.xaml.cs đọc giá trị này để chặn việc đóng cửa sổ.
    public static bool IsOpen => openCount > 0;

    public static async Task AlertAsync(Page page, string title, string message, string ok = "OK")
    {
        Enter();
        try { await page.DisplayAlertAsync(title, message, ok); }
        finally { Leave(); }
    }

    public static async Task<bool> ConfirmAsync(Page page, string title, string message, string accept, string cancel)
    {
        Enter();
        try { return await page.DisplayAlertAsync(title, message, accept, cancel); }
        finally { Leave(); }
    }

    static void Enter()
    {
        if (openCount++ == 0) (Application.Current as App)?.SetCloseEnabled(false);
    }

    static void Leave()
    {
        if (--openCount == 0) (Application.Current as App)?.SetCloseEnabled(true);
    }
}
