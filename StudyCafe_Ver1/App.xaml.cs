namespace StudyCafe_Ver1;

/// <summary>
/// Mở app: tạo sẵn AppShell (Dashboard) bên dưới, form đăng nhập đè lên trên.
/// Đăng nhập đúng → ẩn form, cửa sổ mở to ra. Đăng xuất → form hiện lại. Không trang nào bị xóa hay tạo lại.
/// Lúc đăng nhập cửa sổ nhỏ, không kéo giãn hay phóng to được.
/// </summary>
public partial class App : Application
{
    AppShell shell = null!;
    LoginPage login = null!;
    Window? window;
    bool closeHooked;

    public App()
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Light; // giao diện chỉ thiết kế cho nền sáng
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        shell = new AppShell();
        login = new LoginPage();
        window = new Window(shell) { Title = "Study Café" };
        SetWindowMode(loggedIn: false);
        window.Created += (s, e) =>
        {
            SetWindowMode(loggedIn: false); // khóa cỡ cần cửa sổ Windows đã được tạo
            HookClosing();
        };
        shell.Loaded += ShowLoginOnStart;
        return window;
    }

    async void ShowLoginOnStart(object? sender, EventArgs e)
    {
        shell.Loaded -= ShowLoginOnStart;
        await shell.Navigation.PushModalAsync(login, false);
    }

    /// Đăng nhập đúng: ẩn form, mở to cửa sổ, Dashboard tải dữ liệu theo vai trò.
    public async Task ShowMainAsync()
    {
        await shell.Navigation.PopModalAsync(false);
        SetWindowMode(loggedIn: true);
        if (shell.CurrentPage is AppPage page) await page.ReloadAsync();
    }

    public async Task LogoutAsync()
    {
        AppState.StaffId = 0;
        AppState.StaffName = "";
        AppState.Role = UserRole.Staff;
        await shell.GoToAsync("//TongQuan", false);
        if (shell.CurrentPage is AppPage page) await page.ReloadAsync(); // chưa đăng nhập → trang để trống
        login.Reset();
        SetWindowMode(loggedIn: false);
        await shell.Navigation.PushModalAsync(login, false);
    }

    /// UPD1.1: đang có hộp thoại khóa (Dialogs) thì không cho đóng cửa sổ, kể cả bấm X hay Alt+F4.
    void HookClosing()
    {
#if WINDOWS
        if (closeHooked || window?.Handler?.PlatformView is not Microsoft.UI.Xaml.Window native) return;
        closeHooked = true;
        native.AppWindow.Closing += (sender, args) =>
        {
            if (Dialogs.IsOpen) args.Cancel = true;
        };
#endif
    }

    /// Làm mờ (false) hoặc bật lại (true) nút X của cửa sổ. Gọi từ Dialogs.
    public void SetCloseEnabled(bool enabled)
    {
        HookClosing();
#if WINDOWS
        if (window?.Handler?.PlatformView is Microsoft.UI.Xaml.Window native)
            WindowCloseButton.SetEnabled(native, enabled);
#endif
    }

    void SetWindowMode(bool loggedIn)
    {
        if (window == null) return;

        var display = DeviceDisplay.Current.MainDisplayInfo;
        double screenW = display.Density > 0 ? display.Width / display.Density : 1920;
        double screenH = display.Density > 0 ? display.Height / display.Density : 1080;
        // Màn hình nhỏ thì thu cửa sổ lại cho vừa (chừa chỗ cho thanh taskbar)
        double w = Math.Min(loggedIn ? 1360 : 440, screenW);
        double h = Math.Min(loggedIn ? 900 : 640, screenH - 48);

#if WINDOWS
        if (window.Handler?.PlatformView is Microsoft.UI.Xaml.Window native
            && native.AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
        {
            if (presenter.State == Microsoft.UI.Windowing.OverlappedPresenterState.Maximized) presenter.Restore();
            presenter.IsResizable = loggedIn;
            presenter.IsMaximizable = loggedIn;
        }
#endif

        window.MinimumWidth = 0;
        window.MinimumHeight = 0;
        window.MaximumWidth = loggedIn ? double.PositiveInfinity : w;
        window.MaximumHeight = loggedIn ? double.PositiveInfinity : h;
        window.Width = w;
        window.Height = h;
        window.MinimumWidth = loggedIn ? Math.Min(1200, w) : w;
        window.MinimumHeight = loggedIn ? Math.Min(720, h) : h;
        window.X = Math.Max(0, (screenW - w) / 2);
        window.Y = Math.Max(0, (screenH - h) / 2 - 20);
    }
}
