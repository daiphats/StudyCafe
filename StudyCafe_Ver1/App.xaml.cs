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
        StartIdleTimer();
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
        while (shell.Navigation.ModalStack.Count > 0) await shell.Navigation.PopModalAsync(false); // đóng mọi hộp đang mở (kể cả màn hình khóa)
        locked = false;
        AppPage.UserVersion++;
        AppState.StaffId = 0;
        AppState.StaffName = "";
        AppState.Manager = null;
        await shell.GoToAsync("//TongQuan", false);
        if (shell.CurrentPage is AppPage page) await page.ReloadAsync(); // chưa đăng nhập → trang để trống
        login.Reset();
        SetWindowMode(loggedIn: false);
        await shell.Navigation.PushModalAsync(login, false);
    }

    // =====================================================================
    // KHU QUẢN LÝ: người đứng quầy giữ nguyên, chỉ thêm / bỏ AppState.Manager
    // =====================================================================
    public async Task EnterManagerAsync(StaffCard manager)
    {
        AppState.Manager = manager;
        await shell.GoToAsync("//Reports", false);
    }

    public async Task ExitManagerAsync()
    {
        AppState.Manager = null;
        AppPage.UserVersion++;
        await shell.GoToAsync("//TongQuan", false);
    }

    // =====================================================================
    // UPD1.2 C1: MÀN HÌNH KHÓA QUẦY + TỰ KHÓA SAU 5 PHÚT KHÔNG AI CHẠM MÁY
    // =====================================================================
    static readonly TimeSpan IdleLock = TimeSpan.FromMinutes(5);
    DateTime lastInput = DateTime.Now;
    bool locked, idleHooked;

    /// Khóa quầy: hiện màn hình chọn người + PIN đè lên trang đang mở. PIN đúng thì đổi người, không đăng xuất.
    public async Task LockAsync()
    {
        if (locked || AppState.StaffId == 0) return;
        locked = true;
        // Đang mở form đăng nhập quản lý thì đóng; đang ở khu quản lý thì mở khóa xong về quầy
        if (shell.Navigation.ModalStack.LastOrDefault() is ManagerLoginPage) await shell.Navigation.PopModalAsync(false);
        bool wasManager = AppState.InManager;
        int staffBefore = AppState.StaffId;
        AppState.Manager = null;
        var page = new LockPage(
            onUnlocked: async () =>
            {
                await shell.Navigation.PopModalAsync(false);
                locked = false;
                lastInput = DateTime.Now;
                if (wasManager || AppState.StaffId != staffBefore) AppPage.UserVersion++; // cùng người mở khóa thì giữ giỏ món
                if (wasManager) await shell.GoToAsync("//TongQuan", false);
                if (shell.CurrentPage is AppPage current) await current.ReloadAsync(); // vẽ lại theo quyền của người mới
            },
            onPassword: async () =>
            {
                await shell.Navigation.PopModalAsync(false);
                locked = false;
                await LogoutAsync();
            });
        await shell.Navigation.PushModalAsync(page, false);
    }

    /// Từ form đăng nhập: đăng nhập bằng PIN (chế độ quầy).
    public Task PinLoginAsync() => shell.Navigation.PushModalAsync(new LockPage(
        onUnlocked: async () =>
        {
            await shell.Navigation.PopModalAsync(false); // màn hình PIN
            lastInput = DateTime.Now;
            await ShowMainAsync();                       // form đăng nhập
        },
        onPassword: () => shell.Navigation.PopModalAsync(false)), false);

    /// Mỗi 10 giây xem đã quá 5 phút chưa ai chạm chuột / bàn phím chưa.
    /// Đang mở hộp thoại thì đóng nó trước (như bấm "Hủy"), lần kiểm tra sau mới khóa: hộp thoại luôn nằm trên màn hình khóa.
    void StartIdleTimer()
    {
        Dispatcher.StartTimer(TimeSpan.FromSeconds(10), () =>
        {
            HookIdle();
            if (AppState.StaffId != 0 && !locked && DateTime.Now - lastInput > IdleLock && !CloseDialogs())
                _ = LockAsync();
            return true;
        });
    }

    /// Đóng hộp thoại và bảng chọn đang mở. Trả về true nếu có cái để đóng.
    bool CloseDialogs()
    {
        bool any = false;
#if WINDOWS
        if (window?.Handler?.PlatformView is Microsoft.UI.Xaml.Window { Content.XamlRoot: { } root })
            foreach (var popup in Microsoft.UI.Xaml.Media.VisualTreeHelper.GetOpenPopupsForXamlRoot(root))
            {
                if (popup.Child is Microsoft.UI.Xaml.Controls.ContentDialog dialog) dialog.Hide();
                else if (popup.Child is Microsoft.UI.Xaml.Controls.FlyoutPresenter) popup.IsOpen = false;
                else continue;
                any = true;
            }
#endif
        return any;
    }

    /// Ghi lại lần chạm / gõ phím gần nhất ở cấp cửa sổ (handledEventsToo = true: cả khi nút đã xử lý sự kiện).
    void HookIdle()
    {
#if WINDOWS
        if (idleHooked || window?.Handler?.PlatformView is not Microsoft.UI.Xaml.Window native
            || native.Content is not Microsoft.UI.Xaml.UIElement root) return;
        idleHooked = true;
        root.AddHandler(Microsoft.UI.Xaml.UIElement.PointerPressedEvent,
            new Microsoft.UI.Xaml.Input.PointerEventHandler((s, e) => lastInput = DateTime.Now), true);
        // UPD1.2 D: không tính di chuột: trang tự tải lại (Tổng quan mỗi 30 giây) làm WinUI phát PointerMoved dù chuột đứng yên → không bao giờ tự khóa
        root.AddHandler(Microsoft.UI.Xaml.UIElement.PointerWheelChangedEvent,
            new Microsoft.UI.Xaml.Input.PointerEventHandler((s, e) => lastInput = DateTime.Now), true);
        root.AddHandler(Microsoft.UI.Xaml.UIElement.KeyDownEvent,
            new Microsoft.UI.Xaml.Input.KeyEventHandler((s, e) => lastInput = DateTime.Now), true);
#endif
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
        double h = Math.Min(loggedIn ? 900 : 740, screenH - 48);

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
