namespace StudyCafe_Ver1;

/// <summary>
/// Khung chung của mọi trang sau đăng nhập: thanh trên + nội dung, tải lại dữ liệu mỗi lần mở trang.
/// Trang mới chỉ cần kế thừa AppPage và viết BuildBodyAsync().
/// </summary>
public abstract class AppPage : ContentPage
{
    protected static string L(string en, string vi) => AppState.L(en, vi);

    int renderVersion;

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
        if (AppState.StaffId == 0) // chưa đăng nhập: không đọc database, để trống phía sau form đăng nhập
        {
            Content = null;
            return;
        }

        var root = new VerticalStackLayout { Padding = new Thickness(32, 24), Spacing = 20 };
        root.Add(BuildHeader());
        try
        {
            foreach (var view in await BuildBodyAsync()) root.Add(view);
        }
        catch (Exception ex)
        {
            var retry = Theme.PrimaryButton(L("Try again", "Thử lại"));
            retry.HorizontalOptions = LayoutOptions.Start;
            retry.Clicked += async (s, e) => await ReloadAsync();
            root.Add(Theme.CardBox(new VerticalStackLayout { Spacing = 12, Children = { Theme.BodyLabel(Db.Describe(ex)), retry } }, Theme.Warn));
        }
        if (version != renderVersion) return; // đã có lần tải mới hơn
        Content = new ScrollView { Content = root };
    }

    /// Chạy một thao tác ghi database; lỗi thì báo, xong thì tải lại trang.
    protected async Task<bool> TryAsync(Func<Task> action)
    {
        bool ok = true;
        try { await action(); }
        catch (Exception ex)
        {
            ok = false;
            await DisplayAlertAsync(L("Not done", "Chưa thực hiện được"), Db.Describe(ex), "OK");
        }
        await ReloadAsync();
        return ok;
    }

    // Dùng chung cho Dashboard và trang Đặt chỗ
    protected async Task ConfirmCheckInAsync(int bookingId, string what)
    {
        if (!await DisplayAlertAsync("Check-in", what, "Check-in", L("Back", "Quay lại"))) return;
        try
        {
            await Db.CheckInBookingAsync(bookingId);
        }
        catch (Exception ex)
        {
            // Kiểm tra qua Lớp 2 (Db.cs) để Lớp Giao diện không phụ thuộc trực tiếp vào SqlException
            if (Db.IsSeatOccupiedError(ex))
            {
                // UPD1.1 P2: chỗ đã đặt vẫn còn người ngồi → cho chuyển khách đặt sang chỗ trống khác cùng loại
                await CheckInElsewhereAsync(bookingId);
            }
            else
            {
                await DisplayAlertAsync(L("Not done", "Chưa thực hiện được"), Db.Describe(ex), "OK");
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
                    L($"{booking.SpotName} is still occupied and no other {(booking.IsRoom ? "room" : "seat")} is free until {booking.End:HH:mm}.",
                      $"{booking.SpotName} vẫn còn người ngồi và không còn {(booking.IsRoom ? "phòng" : "chỗ")} trống nào tới {booking.End:HH:mm}."),
                    "OK");
                return;
            }
            var names = free.Select(f => booking.IsRoom ? $"{f.Name} · {f.Capacity} {L("people", "người")}" : f.Name).ToArray();
            var choice = await DisplayActionSheetAsync(
                L($"{booking.SpotName} is still occupied. Move {booking.Customer} to:", $"{booking.SpotName} vẫn còn người ngồi. Chuyển {booking.Customer} sang:"),
                L("Back", "Quay lại"), null, names);
            int index = Array.IndexOf(names, choice);
            if (index < 0) return;
            await Db.CheckInBookingAsync(bookingId, free[index].Id);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(L("Not done", "Chưa thực hiện được"), Db.Describe(ex), "OK");
        }
    }

    protected async Task ConfirmCancelAsync(int bookingId, string what)
    {
        if (await DisplayAlertAsync(L("Cancel booking?", "Hủy lịch này?"), what, L("Cancel booking", "Hủy lịch"), L("Back", "Quay lại")))
            await TryAsync(() => Db.CancelBookingAsync(bookingId));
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
            // TODO [Điều hướng]: Seats, Customers, Invoices, Menu, Reports, Staff. Trang chủ quán: kiểm tra AppState.IsOwner.
            default: await NotReady(label); break;
        }
    }

    View BuildHeader()
    {
        var logo = new HorizontalStackLayout { Spacing = 10, Padding = new Thickness(6, 0, 0, 0), VerticalOptions = LayoutOptions.Center };
        logo.Add(Theme.Icon(Theme.Icons.Leaf, Theme.Accent, 26));
        logo.Add(new Label { Text = "Study Café", FontFamily = Theme.FontBold, FontSize = 17, TextColor = Theme.Text, VerticalOptions = LayoutOptions.Center });

        // Menu: 6 mục cho mọi người, 3 mục cuối chỉ chủ quán thấy
        var menu = new List<(string Key, string Label, bool OwnerOnly)>
        {
            ("dashboard", L("Dashboard", "Tổng quan"), false),
            ("seats", L("Seats & Rooms", "Sơ đồ chỗ & phòng"), false),
            ("order", "Order", false),
            ("bookings", L("Bookings", "Đặt chỗ"), false),
            ("customers", L("Customers & Plans", "Khách & gói"), false),
            ("invoices", L("Invoices", "Hóa đơn"), false),
            ("menu", L("Menu", "Thực đơn"), true),
            ("reports", L("Reports", "Thống kê"), true),
            ("staff", L("Staff & Shifts", "Nhân viên & ca"), true),
        };
        var nav = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Center, VerticalOptions = LayoutOptions.Center };
        foreach (var (key, label, ownerOnly) in menu)
        {
            if (ownerOnly && !AppState.IsOwner) continue;
            var btn = Theme.NavButton(label, active: key == NavKey);
            btn.FontSize = 13;
            btn.Padding = new Thickness(12, 0);
            btn.Margin = new Thickness(0, 2, 2, 2);
            if (ownerOnly) btn.TextColor = Theme.OwnerText;
            btn.Clicked += async (s, e) => await OnNavigate(key, label);
            nav.Add(btn);
        }

        var langToggle = Theme.Segmented("EN", "VI", AppState.IsEnglish,
            async () => { AppState.Language = AppLanguage.English; await ReloadAsync(); },
            async () => { AppState.Language = AppLanguage.Vietnamese; await ReloadAsync(); });

        var bell = Theme.CircleIconButton(Theme.Icons.Bell, L("Notifications", "Thông báo"));
        // TODO [Thông báo]: gom các mục trong Reminders + đặt chỗ sắp tới, hiện dạng danh sách.
        Theme.OnTap(bell, async () => await NotReady(L("Notifications", "Thông báo")));

        var user = Theme.MutedLabel(UserText());
        user.VerticalOptions = LayoutOptions.Center;

        var avatar = Theme.AvatarPlaceholder(38);
        // TODO [Ảnh đại diện]: thay bằng ảnh của nhân viên đang đăng nhập.

        var logout = Theme.LinkButton(L("Log out", "Đăng xuất"));
        logout.VerticalOptions = LayoutOptions.Center;
        logout.Clicked += async (s, e) => await ((App)Application.Current!).LogoutAsync();

        var right = new HorizontalStackLayout
        {
            Spacing = 10,
            VerticalOptions = LayoutOptions.Center,
            Children = { langToggle, bell, user, avatar, logout }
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
        if (AppState.IsOwner) return L("Owner", "Chủ quán") + " · " + AppState.StaffName;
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
}
