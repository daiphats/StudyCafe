namespace StudyCafe_Ver1;

/// <summary>
/// Khung chung của mọi trang sau đăng nhập: thanh trên + nội dung, tải lại dữ liệu mỗi lần mở trang.
/// Trang mới chỉ cần kế thừa AppPage và viết BuildBodyAsync().
/// </summary>
public abstract class AppPage : ContentPage
{
    protected static string L(string en, string vi) => AppState.L(en, vi);

    int renderVersion;

    /// Tăng mỗi khi người dùng máy thay đổi (đăng xuất, đổi người, rời khu quản lý).
    public static int UserVersion;
    int seenUserVersion;

    /// Xóa những gì người trước gõ dở (form, giỏ món). Trang được giữ sống suốt lúc chạy nên phải tự xóa.
    protected virtual void ResetState() { }

    protected AppPage()
    {
        Shell.SetNavBarIsVisible(this, false); // ẩn thanh tiêu đề mặc định
        BackgroundColor = Theme.Bg;
    }

    /// Mục menu được tô đậm: dashboard, bookings, order.
    protected abstract string NavKey { get; }

    /// Các khối nội dung nằm dưới thanh trên, từ trên xuống.
    protected abstract Task<IEnumerable<View>> BuildBodyAsync();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ReloadAsync();
    }

    /// Đọc lại database và vẽ lại trang. Gọi sau khi đổi ngôn ngữ hoặc thay đổi dữ liệu.
    public async Task ReloadAsync()
    {
        int version = ++renderVersion;
        if (seenUserVersion != UserVersion) { seenUserVersion = UserVersion; ResetState(); }
        if (AppState.StaffId == 0) // chưa đăng nhập: không đọc database, để trống phía sau form đăng nhập
        {
            Content = null;
            return;
        }

        // UPD1.2 A4: đo thời gian tải trang, xem ở cửa sổ Output của Visual Studio (chạy Debug), dòng bắt đầu bằng [Perf]
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var root = new VerticalStackLayout { Padding = new Thickness(32, 24), Spacing = 20 };
        root.Add(BuildHeader());
        try
        {
            foreach (var view in await BuildBodyAsync()) root.Add(view);
            System.Diagnostics.Debug.WriteLine($"[Perf] {GetType().Name}: đọc database + dựng giao diện {watch.ElapsedMilliseconds} ms");
        }
        catch (Exception ex)
        {
            var retry = Theme.PrimaryButton(L("Try again", "Thử lại"));
            retry.HorizontalOptions = LayoutOptions.Start;
            retry.Clicked += async (s, e) => await ReloadAsync();
            root.Add(Theme.CardBox(new VerticalStackLayout { Spacing = 12, Children = { Theme.BodyLabel(Db.Describe(ex)), retry } }, Theme.Warn));
        }
        if (version != renderVersion) return; // đã có lần tải mới hơn

        // Giữ vị trí cuộn cũ: tải lại (tự động mỗi 30 giây ở Dashboard, sau thao tác, đổi ngôn ngữ) không nhảy về đầu trang
        double scrollY = scrollView?.ScrollY ?? 0;
        var scroll = scrollView = new ScrollView { Content = root };
        if (scrollY > 0)
        {
            void Restore(object? s, EventArgs e)
            {
                root.SizeChanged -= Restore;
                Dispatcher.Dispatch(async () => await scroll.ScrollToAsync(0, scrollY, false));
            }
            root.SizeChanged += Restore; // chỉ cuộn được khi nội dung mới đã có kích thước
        }
        // UPD1.2 D: lớp thông báo ngắn nằm đè lên trang, không chặn bấm
        toastLayer = new VerticalStackLayout { InputTransparent = true, VerticalOptions = LayoutOptions.End, HorizontalOptions = LayoutOptions.Center, Margin = new Thickness(0, 0, 0, 28) };
        Content = new Grid { Children = { scroll, toastLayer } };
        if (NextToast != null) { ShowToast(NextToast); NextToast = null; }
        System.Diagnostics.Debug.WriteLine($"[Perf] {GetType().Name}: tổng thời gian tải lại {watch.ElapsedMilliseconds} ms");
    }

    ScrollView? scrollView;
    VerticalStackLayout? toastLayer;

    /// Thông báo hiện ở lần tải trang kế tiếp (dùng khi hộp thoại modal đóng rồi gọi onDone = ReloadAsync).
    public static string? NextToast;

    /// UPD1.2 D: thông báo thành công ngắn, tự tắt sau 2,5 giây, không bắt bấm OK.
    protected void ShowToast(string text)
    {
        if (toastLayer == null) return;
        var toast = Theme.CardBox(new Label { Text = "✓  " + text, FontFamily = Theme.FontSemiBold, FontSize = 15, TextColor = Colors.White },
                                  Theme.Text, radius: 22, padding: new Thickness(20, 12));
        toastLayer.Add(toast);
        var layer = toastLayer;
        Dispatcher.StartTimer(TimeSpan.FromSeconds(2.5), () => { layer.Remove(toast); return false; });
    }

    /// Nếu lỗi là 50041 (nhân viên đang đăng nhập đã ngừng hoạt động) thì đóng modal (nếu có) và khóa quầy.
    public static async Task<bool> HandleStaffDisabledAsync(Exception ex, Page? modal = null)
    {
        if (!Db.IsStaffDisabledError(ex)) return false;
        if (modal != null) await modal.Navigation.PopModalAsync(false);
        if (Application.Current is App app) await app.LockAsync();
        return true;
    }

    /// Chạy một thao tác ghi database; lỗi thì báo, xong thì tải lại trang và hiện thông báo ngắn done (mặc định "Đã lưu").
    protected async Task<bool> TryAsync(Func<Task> action, string? done = null, Action? onSaved = null)
    {
        bool ok = true;
        try { await action(); }
        catch (Exception ex)
        {
            ok = false;
            await Dialogs.AlertAsync(this, L("Not done", "Chưa thực hiện được"), Db.Describe(ex));
            if (await HandleStaffDisabledAsync(ex)) return false;
        }
        if (ok) { NextToast = done ?? L("Saved", "Đã lưu"); onSaved?.Invoke(); }
        await ReloadAsync();
        return ok;
    }

    // Dùng chung cho Dashboard và trang Đặt chỗ
    protected async Task ConfirmCheckInAsync(int bookingId, string what)
    {
        if (!await Dialogs.ConfirmAsync(this, "Check-in", what, "Check-in", L("Back", "Quay lại"))) return;
        try
        {
            await Db.CheckInBookingAsync(bookingId);
            NextToast = L("Checked in", "Đã check-in");
        }
        catch (Exception ex)
        {
            // Kiểm tra qua Lớp 2 (Db.cs) để Lớp Giao diện không phụ thuộc trực tiếp vào SqlException
            if (Db.IsSeatOccupiedError(ex))
            {
                // UPD1.1 P2: chỗ đã đặt vẫn còn người ngồi, hoặc còn đang giữ cho lịch trước → cho chuyển khách đặt sang chỗ trống khác cùng loại
                await CheckInElsewhereAsync(bookingId);
            }
            else
            {
                await Dialogs.AlertAsync(this, L("Not done", "Chưa thực hiện được"), Db.Describe(ex));
                if (await HandleStaffDisabledAsync(ex)) return;
            }
        }
        await ReloadAsync();
    }

    async Task CheckInElsewhereAsync(int bookingId)
    {
        try
        {
            var booking = await Db.BookingAsync(bookingId);
            if (booking == null) return;
            var free = await Db.FreeSpotsAsync(booking.IsRoom, DateTime.Now, booking.End, booking.People, booking.Id);
            if (free.Count == 0)
            {
                await DisplayAlertAsync("Check-in",
                    L($"{booking.SpotName} is still occupied or held for another booking, and no other {(booking.IsRoom ? "room" : "seat")} is free until {booking.End:HH:mm}.",
                      $"{booking.SpotName} vẫn còn người ngồi hoặc đang giữ cho lịch khác, và không còn {(booking.IsRoom ? "phòng" : "chỗ")} trống nào tới {booking.End:HH:mm}."),
                    "OK");
                return;
            }
            var names = free.Select(f => booking.IsRoom ? $"{f.Name} · {f.Capacity} {L("people", "người")}" : f.Name).ToArray();
            var choice = await DisplayActionSheetAsync(
                L($"{booking.SpotName} is still occupied or held for another booking. Move {booking.Customer} to:",
                  $"{booking.SpotName} vẫn còn người ngồi hoặc đang giữ cho lịch khác. Chuyển {booking.Customer} sang:"),
                L("Back", "Quay lại"), null, names);
            int index = Array.IndexOf(names, choice);
            if (index < 0) return;
            await Db.CheckInBookingAsync(bookingId, free[index].Id);
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync(this, L("Not done", "Chưa thực hiện được"), Db.Describe(ex));
            await HandleStaffDisabledAsync(ex);
        }
    }

    /// onCancelled: chạy khi lịch đã hủy xong, trước lúc trang tải lại.
    protected async Task ConfirmCancelAsync(int bookingId, string what, Action? onCancelled = null)
    {
        if (await Dialogs.ConfirmAsync(this, L("Cancel booking?", "Hủy lịch này?"), what, L("Cancel booking", "Hủy lịch"), L("Back", "Quay lại")))
            await TryAsync(async () => { await Db.CancelBookingAsync(bookingId); onCancelled?.Invoke(); }, L("Booking cancelled", "Đã hủy lịch"));
    }

    protected Task NotReady(string title) =>
        DisplayAlertAsync(title, L("This feature is under development.", "Chức năng đang được phát triển."), "OK");

    protected async Task OnNavigate(string key, string label)
    {
        if (key == NavKey) return; // đang ở trang này
        switch (key)
        {
            case "dashboard": await Shell.Current.GoToAsync("//TongQuan"); break;
            case "bookings": await Shell.Current.GoToAsync("//Bookings"); break;
            case "order": await Shell.Current.GoToAsync("//Order"); break;
            case "customers": await Shell.Current.GoToAsync("//Customers"); break;
            // Khu quản lý: tab "Quản lý" mở form đăng nhập riêng; các trang trong đó tự kiểm tra lại quyền khi vẽ, SQL kiểm tra lần nữa khi ghi.
            case "manager": await Navigation.PushModalAsync(new ManagerLoginPage(((App)Application.Current!).EnterManagerAsync), false); break;
            case "exit": await ((App)Application.Current!).ExitManagerAsync(); break;
            case "menu": await Shell.Current.GoToAsync("//MenuAdmin"); break;
            case "reports": await Shell.Current.GoToAsync("//Reports"); break;
            case "staff": await Shell.Current.GoToAsync("//Staff"); break;
            case "promos": await Shell.Current.GoToAsync("//Promos"); break;
            case "orders": await Shell.Current.GoToAsync("//Orders"); break;
            case "shiftcash": await Shell.Current.GoToAsync("//ShiftCash"); break;
            // TODO [Điều hướng]: trang Sơ đồ chỗ (seats), Hóa đơn (invoices): đã ẩn khỏi menu ở UPD1.2 D.
            default: await NotReady(label); break;
        }
    }

    View BuildHeader()
    {
        var logo = new HorizontalStackLayout { Spacing = 10, Padding = new Thickness(6, 0, 0, 0), VerticalOptions = LayoutOptions.Center };
        logo.Add(Theme.Icon(Theme.Icons.Leaf, Theme.Accent, 26));
        if (!AppState.InManager) // menu quản lý dài hơn: bỏ tên quán để "← Về quầy" không rớt dòng
            logo.Add(new Label { Text = "Study Café", FontFamily = Theme.FontBold, FontSize = 17, TextColor = Theme.Text, VerticalOptions = LayoutOptions.Center });

        // Menu quầy (ai cũng như nhau) hoặc menu khu quản lý. UPD1.2 D: ẩn Sơ đồ chỗ và Hóa đơn (chưa làm; sơ đồ đã có ở Tổng quan)
        var menu = AppState.InManager
            ? new (string Key, string Label)[]
            {
                ("reports", L("Revenue", "Doanh thu")),
                ("orders", L("Orders", "Đơn hàng")),
                ("shiftcash", L("Shift cash", "Đối chiếu ca")),
                ("menu", L("Menu", "Thực đơn")),
                ("staff", L("Staff & Shifts", "Nhân viên & ca")),
                ("promos", L("Plans & Promos", "Gói & KM")),
                ("exit", L("← Back to counter", "← Về quầy")),
            }
            : new (string Key, string Label)[]
            {
                ("dashboard", L("Dashboard", "Tổng quan")),
                ("order", "Order"),
                ("bookings", L("Bookings", "Đặt chỗ")),
                ("customers", L("Customers & Plans", "Khách & gói")),
                ("manager", L("Manager", "Quản lý")),
            };
        var nav = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Center, VerticalOptions = LayoutOptions.Center };
        foreach (var (key, label) in menu)
        {
            var btn = Theme.NavButton(label, active: key == NavKey);
            btn.FontSize = 13;
            btn.Padding = new Thickness(AppState.InManager ? 8 : 12, 0);
            btn.Margin = new Thickness(0, 2, 2, 2);
            if (key is "manager" or "exit") btn.TextColor = Theme.OwnerText; // lối vào / ra khu quản lý
            btn.Clicked += async (s, e) => await OnNavigate(key, label);
            nav.Add(btn);
        }

        var langToggle = Theme.Segmented("EN", "VI", AppState.IsEnglish,
            async () => { AppState.Language = AppLanguage.English; await ReloadAsync(); },
            async () => { AppState.Language = AppLanguage.Vietnamese; await ReloadAsync(); });

        // TODO [Thông báo]: nút chuông gom các mục trong Reminders + đặt chỗ sắp tới. UPD1.2 D: ẩn nút cho tới khi làm xong.

        var user = Theme.MutedLabel(UserText());
        user.VerticalOptions = LayoutOptions.Center;

        var avatar = Theme.AvatarPlaceholder(38);
        // TODO [Ảnh đại diện]: thay bằng ảnh của nhân viên đang đăng nhập.

        var logout = Theme.LinkButton(L("Log out", "Đăng xuất"));
        logout.VerticalOptions = LayoutOptions.Center;
        logout.Clicked += async (s, e) => await ((App)Application.Current!).LogoutAsync();

        // UPD1.2 C1: khóa quầy / đổi người mà không đăng xuất
        var lockButton = Theme.LinkButton(L("Lock", "Khóa"));
        lockButton.VerticalOptions = LayoutOptions.Center;
        ToolTipProperties.SetText(lockButton, L("Lock the counter or switch staff (PIN)", "Khóa quầy hoặc đổi người (PIN)"));
        lockButton.Clicked += async (s, e) => await ((App)Application.Current!).LockAsync();

        var right = new HorizontalStackLayout
        {
            Spacing = 10,
            VerticalOptions = LayoutOptions.Center,
            Children = { langToggle, user, avatar, lockButton, logout }
        };

        var grid = new Grid
        {
            ColumnSpacing = 14,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        grid.Add(logo, 0, 0);
        grid.Add(nav, 1, 0);
        grid.Add(right, 2, 0);
        return Theme.CardBox(grid, radius: 30, padding: new Thickness(16, 10, 12, 10));
    }

    static string UserText()
    {
        if (AppState.Manager is { } manager) return L("Manager", "Quản lý") + " · " + manager.Name;
        // TODO [Ca làm]: lấy ca thật từ bảng PhanCa của nhân viên đang đăng nhập.
        string shift = DateTime.Now.Hour switch
        {
            < 12 => L("Morning shift", "Ca sáng"),
            < 18 => L("Afternoon shift", "Ca chiều"),
            _ => L("Evening shift", "Ca tối")
        };
        return $"{shift} · {AppState.StaffName}";
    }

    // ===== HÀM PHỤ DÙNG CHUNG =====
    protected static Grid CardHeader(string title, View? right = null)
    {
        var g = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        g.Add(Theme.HeadingLabel(title), 0, 0);
        if (right != null)
        {
            right.VerticalOptions = LayoutOptions.Center;
            g.Add(right, 1, 0);
        }
        return g;
    }

    /// Hàng 2 cột theo tỉ lệ.
    protected static Grid Columns(params (double Weight, View View)[] columns)
    {
        var grid = new Grid { ColumnSpacing = 20 };
        for (int i = 0; i < columns.Length; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(columns[i].Weight, GridUnitType.Star)));
            grid.Add(columns[i].View, i, 0);
        }
        return grid;
    }

    protected static string CustomerText(string? name) => name ?? L("Walk-in", "Khách vãng lai");

    /// UPD1.2 C4: trang quản lý đang mở mà chưa đăng nhập quản lý (vd. vừa khóa máy rồi mở lại).
    protected static IEnumerable<View> OwnerOnly() =>
        new View[] { Theme.CardBox(Theme.BodyLabel(L("Only a manager can use this page. Go back to the dashboard and open the Manager tab.",
                                         "Chỉ quản lý mới dùng được trang này. Hãy về Tổng quan rồi bấm tab Quản lý.")), Theme.Warn) };

    /// Ô chữ trong bảng.
    protected static Label Cell(string text, bool bold = false)
    {
        var label = Theme.BodyLabel(text, 13.5);
        label.VerticalOptions = LayoutOptions.Center;
        if (bold) label.FontFamily = Theme.FontSemiBold;
        return label;
    }

    protected static BoxView Divider() => new() { HeightRequest = 1, Color = Theme.Divider };
}
