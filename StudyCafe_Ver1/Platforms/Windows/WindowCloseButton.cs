using System.Runtime.InteropServices;

namespace StudyCafe_Ver1;

/// <summary>
/// Làm mờ / bật lại nút X (Close) trên thanh tiêu đề cửa sổ Windows. Chỉ biên dịch khi chạy trên Windows.
/// Dù nút có hiện mờ hay không, App.xaml.cs vẫn chặn sự kiện Closing nên cửa sổ không thể bị đóng
/// trong lúc hộp thoại khóa (Dialogs) đang mở.
/// </summary>
static class WindowCloseButton
{
    const uint SC_CLOSE = 0xF060, MF_BYCOMMAND = 0x0, MF_ENABLED = 0x0, MF_GRAYED = 0x1;

    [DllImport("user32.dll")]
    static extern IntPtr GetSystemMenu(IntPtr hWnd, [MarshalAs(UnmanagedType.Bool)] bool bRevert);

    [DllImport("user32.dll")]
    static extern int EnableMenuItem(IntPtr hMenu, uint uIDEnableItem, uint uEnable);

    public static void SetEnabled(Microsoft.UI.Xaml.Window window, bool enabled)
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
        var menu = GetSystemMenu(hwnd, false);
        if (menu != IntPtr.Zero)
            EnableMenuItem(menu, SC_CLOSE, MF_BYCOMMAND | (enabled ? MF_ENABLED : MF_GRAYED));
    }
}
