using System.Globalization;
using Microsoft.Maui.Controls.Shapes;

namespace StudyCafe_Ver1;

/// <summary>
/// DASHBOARD (bản v3) – góc nhìn nhân viên / chủ quán, viết hoàn toàn bằng C#.
///
/// Bố cục từ trên xuống:
///   1. Thanh trên: logo, menu, công tắc EN|VI, công tắc vai trò (demo), thông báo, ca làm, ảnh đại diện
///   2. Quick Actions: 8 nút chức năng
///   3. Thẻ chào (ảnh quán + 3 trạng thái + doanh thu nếu là chủ quán) | Sơ đồ chỗ & phòng
///   4. Active Sessions (phiên đang mở) | Reminders (nhắc nhở)
///   5. Weekly Revenue (chỉ chủ quán) | Best Seller Today
///
/// Đổi ngôn ngữ hoặc vai trò → gọi Render() để vẽ lại toàn trang.
/// CHỖ ĐỂ CODE TÍNH NĂNG: tìm "TODO [" (Ctrl+F) hoặc mở View → Task List. Phần xử lý sự kiện nằm ở cuối file.
/// </summary>
public class DashboardPage : ContentPage
{
    static string L(string en, string vi) => AppState.L(en, vi);

    public DashboardPage()
    {
        Shell.SetNavBarIsVisible(this, false); // ẩn thanh tiêu đề mặc định
        BackgroundColor = Theme.Bg;
        Render();
    }

    /// Vẽ lại toàn bộ trang. Gọi khi đổi ngôn ngữ, đổi vai trò, hoặc khi dữ liệu thay đổi (sau check-in, check-out...).
    void Render()
    {
        Title = L("Dashboard", "Tổng quan");

        var root = new VerticalStackLayout { Padding = new Thickness(32, 24), Spacing = 20 };
        root.Add(BuildHeader());
        root.Add(BuildQuickActions());
        root.Add(BuildOverviewRow());
        root.Add(BuildSessionsRow());
        root.Add(BuildBottomRow());

        Content = new ScrollView { Content = root };
    }

    // =====================================================================
    // 1. THANH TRÊN
    // =====================================================================
    View BuildHeader()
    {
        // Logo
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
            var btn = Theme.NavButton(label, active: key == "dashboard");
            btn.FontSize = 13;
            btn.Padding = new Thickness(12, 0);
            btn.Margin = new Thickness(0, 2, 2, 2);
            if (ownerOnly) btn.TextColor = Theme.OwnerText;
            btn.Clicked += async (s, e) => await OnNavigate(key, label);
            nav.Add(btn);
        }

        // Công tắc ngôn ngữ
        var langToggle = Theme.Segmented("EN", "VI", AppState.IsEnglish,
            () => { AppState.Language = AppLanguage.English; Render(); },
            () => { AppState.Language = AppLanguage.Vietnamese; Render(); });

        // Công tắc vai trò
        // TODO [Đăng nhập]: công tắc này chỉ để demo. Khi có đăng nhập thì xóa nó đi, vai trò lấy từ tài khoản (AppState.Role).
        var roleToggle = Theme.Segmented(L("Owner", "Chủ quán"), L("Staff", "Nhân viên"), AppState.IsOwner,
            () => { AppState.Role = UserRole.Owner; Render(); },
            () => { AppState.Role = UserRole.Staff; Render(); });

        var bell = Theme.CircleIconButton(Theme.Icons.Bell, L("Notifications", "Thông báo"));
        Theme.OnTap(bell, async () => await OnNotifications());

        var shift = Theme.MutedLabel(ShiftText());
        shift.VerticalOptions = LayoutOptions.Center;

        var avatar = Theme.AvatarPlaceholder(38);
        // TODO [Ảnh đại diện]: thay bằng ảnh của nhân viên đang đăng nhập.

        var right = new HorizontalStackLayout
        {
            Spacing = 10,
            VerticalOptions = LayoutOptions.Center,
            Children = { langToggle, roleToggle, bell, shift, avatar }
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

    // =====================================================================
    // 2. QUICK ACTIONS
    // =====================================================================
    View BuildQuickActions()
    {
        var actions = new (string Key, string Label, string Icon)[]
        {
            ("checkin", "Check-in", Theme.Icons.CheckIn),
            ("checkout", L("Check-out & Pay", "Check-out & thanh toán"), Theme.Icons.CheckOut),
            ("order", "Order", Theme.Icons.Cup),
            ("bookseat", L("Book a Seat", "Đặt chỗ trước"), Theme.Icons.Calendar),
            ("bookroom", L("Book a Room", "Đặt phòng nhóm"), Theme.Icons.Users),
            ("reschedule", L("Cancel / Reschedule", "Hủy / đổi lịch"), Theme.Icons.CalendarX),
            ("sellplan", L("Sell Membership", "Bán gói thành viên"), Theme.Icons.Ticket),
            ("newcustomer", L("New Customer", "Thêm khách"), Theme.Icons.UserPlus),
        };

        var grid = new Grid { ColumnSpacing = 12 };
        for (int i = 0; i < actions.Length; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            var (key, label, icon) = actions[i];
            grid.Add(ActionTile(label, icon, primary: i == 0, onTap: async () => await OnQuickAction(key, label)), i, 0);
        }

        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 14,
            Children = { CardHeader(L("Quick Actions", "Thao tác nhanh")), grid }
        }, padding: new Thickness(22, 20));
    }

    static View ActionTile(string label, string icon, bool primary, Action onTap)
    {
        var circle = new Border
        {
            WidthRequest = 42,
            HeightRequest = 42,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(21) },
            BackgroundColor = primary ? Color.FromRgba(255, 255, 255, 46) : Colors.White,
            HorizontalOptions = LayoutOptions.Center,
            Content = Theme.Icon(icon, primary ? Colors.White : Theme.Accent, 20)
        };
        var text = new Label
        {
            Text = label,
            FontFamily = Theme.FontSemiBold,
            FontSize = 12.5,
            TextColor = primary ? Colors.White : Theme.Text,
            HorizontalTextAlignment = TextAlignment.Center
        };
        var tile = Theme.CardBox(new VerticalStackLayout { Spacing = 8, Children = { circle, text } },
            primary ? Theme.Accent : Theme.Bg, radius: 20, padding: new Thickness(8, 14));
        SemanticProperties.SetDescription(tile, label);
        Theme.OnTap(tile, onTap);
        return tile;
    }

    // =====================================================================
    // 3. THẺ CHÀO | SƠ ĐỒ CHỖ & PHÒNG
    // =====================================================================
    View BuildOverviewRow()
    {
        var seats = SampleData.Seats();
        var rooms = SampleData.Rooms();
        int inUse = seats.Count(s => s.Status == SeatStatus.InUse) + rooms.Count(r => r.Status == SeatStatus.InUse);
        int free = seats.Count(s => s.Status == SeatStatus.Available) + rooms.Count(r => r.Status == SeatStatus.Available);
        int reserved = seats.Count(s => s.Status == SeatStatus.Reserved) + rooms.Count(r => r.Status == SeatStatus.Reserved);

        var row = new Grid
        {
            ColumnSpacing = 20,
            ColumnDefinitions = { new ColumnDefinition(new GridLength(1, GridUnitType.Star)), new ColumnDefinition(new GridLength(2, GridUnitType.Star)) }
        };
        row.Add(WelcomeCard(inUse, free, reserved), 0, 0);
        row.Add(SeatMapCard(seats, rooms), 1, 0);
        return row;
    }

    View WelcomeCard(int inUse, int free, int reserved)
    {
        var banner = Theme.ImagePlaceholder(140, caption: L("Café photo / banner", "Ảnh quán / banner"), radius: 20, iconSize: 28);
        // TODO [Ảnh quán]: thay bằng ảnh thật:
        //   new Border { HeightRequest = 140, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 20 },
        //                Content = new Image { Source = "cafe_banner.jpg", Aspect = Aspect.AspectFill } }

        var stats = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) }
        };
        stats.Add(StatBox(inUse, StatusText(SeatStatus.InUse)), 0, 0);
        stats.Add(StatBox(free, StatusText(SeatStatus.Available)), 1, 0);
        stats.Add(StatBox(reserved, StatusText(SeatStatus.Reserved)), 2, 0);

        var checkIn = Theme.PrimaryButton("+ Check-in");
        checkIn.Clicked += async (s, e) => await OnQuickAction("checkin", "Check-in");
        var bookSeat = Theme.OutlineButton(L("Book a Seat", "Đặt chỗ trước"));
        bookSeat.Clicked += async (s, e) => await OnQuickAction("bookseat", bookSeat.Text);

        var info = new VerticalStackLayout
        {
            Spacing = 16,
            Padding = new Thickness(10, 0, 10, 8),
            Children =
            {
                new VerticalStackLayout { Spacing = 8, Children = { Theme.MutedLabel(TodayText()), Theme.TitleLabel(Greeting()) } },
                stats
            }
        };

        // Doanh thu hôm nay: chỉ chủ quán thấy (mục 3 của kế hoạch)
        if (AppState.IsOwner)
        {
            var revenue = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            var revLabel = Theme.MutedLabel(L("Today's revenue", "Doanh thu hôm nay"));
            revLabel.VerticalOptions = LayoutOptions.Center;
            revenue.Add(revLabel, 0, 0);
            revenue.Add(new Label { Text = AppState.Money(SampleData.TodayRevenue), FontFamily = Theme.FontBold, FontSize = 20, TextColor = Theme.Text }, 1, 0);
            info.Add(Theme.CardBox(revenue, Colors.White, radius: 16, padding: new Thickness(14, 12)));
        }

        info.Add(new HorizontalStackLayout { Spacing = 10, Children = { checkIn, bookSeat } });

        return Theme.CardBox(new VerticalStackLayout { Spacing = 18, Children = { banner, info } }, Theme.Soft, padding: new Thickness(18));
    }

    static View StatBox(int value, string label) => Theme.CardBox(new VerticalStackLayout
    {
        Children =
        {
            new Label { Text = value.ToString(), FontFamily = Theme.FontBold, FontSize = 24, TextColor = Theme.Text },
            Theme.MutedLabel(label, 12)
        }
    }, Theme.Bg, radius: 16, padding: new Thickness(12, 10));

    View SeatMapCard(List<Seat> seats, List<Room> rooms)
    {
        // Chú thích 3 màu
        var legend = new HorizontalStackLayout
        {
            Spacing = 14,
            Children =
            {
                LegendItem(Theme.Accent, Theme.Accent, StatusText(SeatStatus.InUse)),
                LegendItem(Colors.White, Theme.Line, StatusText(SeatStatus.Available)),
                LegendItem(Theme.Reserved, Theme.Reserved, StatusText(SeatStatus.Reserved)),
            }
        };

        // Lưới chỗ ngồi chung: 10 cột
        var seatGrid = new Grid { ColumnSpacing = 8, RowSpacing = 8 };
        for (int c = 0; c < 10; c++) seatGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        int rowCount = (seats.Count + 9) / 10;
        for (int r = 0; r < rowCount; r++) seatGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        for (int i = 0; i < seats.Count; i++) seatGrid.Add(SeatCell(seats[i]), i % 10, i / 10);

        // Phòng học nhóm
        var roomGrid = new Grid { ColumnSpacing = 12 };
        for (int i = 0; i < rooms.Count; i++)
        {
            roomGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            roomGrid.Add(RoomCard(rooms[i]), i, 0);
        }

        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 14,
            Children =
            {
                CardHeader(L("Seats & Rooms", "Sơ đồ chỗ & phòng"), legend),
                SubHeading(L($"Shared seating · {seats.Count} seats", $"Chỗ ngồi chung · {seats.Count} chỗ")),
                seatGrid,
                SubHeading(L("Study rooms", "Phòng học nhóm")),
                roomGrid
            }
        }, padding: new Thickness(24, 22));
    }

    View SeatCell(Seat seat)
    {
        var (bg, fg, stroke) = seat.Status switch
        {
            SeatStatus.InUse => (Theme.Accent, Colors.White, Theme.Accent),
            SeatStatus.Reserved => (Theme.Reserved, Theme.Text, Theme.Reserved),
            _ => (Colors.White, Theme.MutedColor, Theme.Line)
        };
        var cell = new Border
        {
            HeightRequest = 30,
            BackgroundColor = bg,
            Stroke = new SolidColorBrush(stroke),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(8) },
            Content = new Label
            {
                Text = seat.Code,
                FontFamily = Theme.FontSemiBold,
                FontSize = 11,
                TextColor = fg,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };
        ToolTipProperties.SetText(cell, $"{seat.Code} · {StatusText(seat.Status)}");
        Theme.OnTap(cell, async () => await OnSeatTapped(seat));
        return cell;
    }

    View RoomCard(Room room)
    {
        var thumb = Theme.ImagePlaceholder(48, 48, radius: 12, iconSize: 18);
        // TODO [Ảnh phòng]: thay bằng ảnh từng phòng.

        var info = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = L(room.NameEn, room.NameVi), FontFamily = Theme.FontSemiBold, FontSize = 14, TextColor = Theme.Text },
                Theme.MutedLabel(L($"Up to {room.Capacity} people · {AppState.Money(room.PricePerHour)}/h",
                                   $"Tối đa {room.Capacity} người · {AppState.Money(room.PricePerHour)}/giờ"), 12)
            }
        };
        var top = new Grid { ColumnSpacing = 10, ColumnDefinitions = { new ColumnDefinition(new GridLength(48)), new ColumnDefinition(GridLength.Star) } };
        top.Add(thumb, 0, 0);
        top.Add(info, 1, 0);

        var badge = room.Status switch
        {
            SeatStatus.InUse => Theme.Badge(StatusText(room.Status), Theme.Accent, Colors.White),
            SeatStatus.Reserved => Theme.Badge(StatusText(room.Status), Theme.Reserved, Theme.Text),
            _ => Theme.Badge(StatusText(room.Status), Colors.White, Theme.MutedColor)
        };

        // Nút hành động thay đổi theo trạng thái phòng
        var (actionKey, actionLabel) = room.Status switch
        {
            SeatStatus.InUse => ("ordermore", L("Order more", "Order thêm")),
            SeatStatus.Reserved => ("checkin", "Check-in"),
            _ => ("bookroom", L("Book room", "Đặt phòng"))
        };
        var actionBtn = Theme.SmallButton(actionLabel, primary: false);
        actionBtn.Clicked += async (s, e) => await OnRoomAction(room, actionKey, actionLabel);

        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 8,
            Children = { top, badge, Theme.MutedLabel(L(room.NextEn, room.NextVi), 12), actionBtn }
        }, Theme.Bg, radius: 18, padding: new Thickness(12));
    }

    // =====================================================================
    // 4. ACTIVE SESSIONS | REMINDERS
    // =====================================================================
    View BuildSessionsRow()
    {
        var row = new Grid
        {
            ColumnSpacing = 20,
            ColumnDefinitions = { new ColumnDefinition(new GridLength(2, GridUnitType.Star)), new ColumnDefinition(new GridLength(1, GridUnitType.Star)) }
        };
        row.Add(SessionsCard(), 0, 0);
        row.Add(RemindersCard(), 1, 0);
        return row;
    }

    // Độ rộng các cột của bảng phiên đang mở (dùng chung cho dòng tiêu đề và các dòng dữ liệu)
    static Grid SessionRowGrid() => new()
    {
        ColumnSpacing = 8,
        Padding = new Thickness(6, 8),
        ColumnDefinitions =
        {
            new ColumnDefinition(new GridLength(80)),   // Seat
            new ColumnDefinition(GridLength.Star),      // Customer
            new ColumnDefinition(new GridLength(80)),   // Checked in
            new ColumnDefinition(new GridLength(80)),   // Duration
            new ColumnDefinition(new GridLength(120)),  // Subtotal
            new ColumnDefinition(GridLength.Auto),      // Buttons
        }
    };

    View SessionsCard()
    {
        var sessions = SampleData.ActiveSessions();
        int openCount = SampleData.Seats().Count(s => s.Status == SeatStatus.InUse)
                      + SampleData.Rooms().Count(r => r.Status == SeatStatus.InUse);

        var viewAll = Theme.LinkButton(L($"View all {openCount} →", $"Xem tất cả {openCount} →"));
        viewAll.Clicked += async (s, e) => await OnNavigate("sessions", viewAll.Text);

        var table = new VerticalStackLayout();

        // Dòng tiêu đề
        var head = SessionRowGrid();
        string[] titles = { L("Seat", "Chỗ"), L("Customer", "Khách"), L("Checked in", "Giờ vào"), L("Duration", "Đã ngồi"), L("Subtotal", "Tạm tính") };
        for (int i = 0; i < titles.Length; i++)
        {
            var t = Theme.MutedLabel(titles[i], 12);
            if (i == 4) t.HorizontalTextAlignment = TextAlignment.End;
            head.Add(t, i, 0);
        }
        table.Add(head);

        // Các dòng dữ liệu
        foreach (var session in sessions)
        {
            table.Add(new BoxView { HeightRequest = 1, Color = Theme.Divider });

            var r = SessionRowGrid();
            r.Add(Cell(L(session.SeatEn, session.SeatVi), bold: true), 0, 0);
            r.Add(Cell(L(session.CustomerEn, session.CustomerVi)), 1, 0);
            r.Add(Cell(session.CheckIn.ToString("HH:mm")), 2, 0);
            r.Add(Cell(AppState.Duration(DateTime.Now - session.CheckIn)), 3, 0);
            var total = Cell(AppState.Money(session.Subtotal), bold: true);
            total.HorizontalTextAlignment = TextAlignment.End;
            r.Add(total, 4, 0);

            var orderMore = Theme.SmallButton(L("Order more", "Order thêm"), primary: false);
            orderMore.BackgroundColor = Theme.Bg;
            orderMore.Clicked += async (s, e) => await OnSessionOrderMore(session);
            var checkOut = Theme.SmallButton("Check-out", primary: true);
            checkOut.Clicked += async (s, e) => await OnSessionCheckOut(session);
            r.Add(new HorizontalStackLayout { Spacing = 6, Children = { orderMore, checkOut } }, 5, 0);

            table.Add(r);
        }

        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 12,
            Children = { CardHeader(L("Active Sessions", "Phiên đang mở"), viewAll), table }
        }, padding: new Thickness(22));
    }

    static Label Cell(string text, bool bold = false) => new()
    {
        Text = text,
        FontFamily = bold ? Theme.FontSemiBold : Theme.FontRegular,
        FontSize = 13,
        TextColor = Theme.Text,
        VerticalOptions = LayoutOptions.Center,
        LineBreakMode = LineBreakMode.TailTruncation
    };

    View RemindersCard()
    {
        var list = new VerticalStackLayout { Spacing = 10, Children = { CardHeader(L("Reminders", "Nhắc nhở")) } };

        foreach (var item in SampleData.Reminders())
        {
            var text = Theme.BodyLabel(L(item.TextEn, item.TextVi), 13);
            text.VerticalOptions = LayoutOptions.Center;

            var actionLabel = L(item.ActionEn, item.ActionVi);
            var btn = Theme.SmallButton(actionLabel, primary: false);
            btn.Clicked += async (s, e) => await OnReminderAction(item, actionLabel);

            var g = new Grid { ColumnSpacing = 10, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            g.Add(text, 0, 0);
            g.Add(btn, 1, 0);
            list.Add(Theme.CardBox(g, item.Urgent ? Theme.Warn : Theme.Bg, radius: 16, padding: new Thickness(14, 10, 10, 10)));
        }

        return Theme.CardBox(list, padding: new Thickness(22));
    }

    // =====================================================================
    // 5. WEEKLY REVENUE (chỉ chủ quán) | BEST SELLER TODAY
    // =====================================================================
    View BuildBottomRow()
    {
        var row = new Grid { ColumnSpacing = 20 };
        int col = 0;
        if (AppState.IsOwner)
        {
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.Add(WeeklyRevenueCard(), col++, 0);
        }
        row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        row.Add(BestSellerCard(), col, 0);
        return row;
    }

    View WeeklyRevenueCard()
    {
        var week = SampleData.Week();
        decimal max = week.Max(d => d.Amount);
        int todayIndex = ((int)DateTime.Now.DayOfWeek + 6) % 7; // Thứ 2 = 0 ... Chủ nhật = 6
        string[] dayNames = AppState.IsEnglish
            ? new[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" }
            : new[] { "T2", "T3", "T4", "T5", "T6", "T7", "CN" };

        var chart = new Grid { ColumnSpacing = 10, HeightRequest = 150 };
        foreach (var day in week)
        {
            chart.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            var bar = new BoxView
            {
                HeightRequest = (double)(day.Amount / max) * 115,
                CornerRadius = 10,
                Color = day.DayIndex == todayIndex ? Theme.Accent : Theme.BarLight
            };
            var label = Theme.MutedLabel(dayNames[day.DayIndex], 11);
            label.HorizontalOptions = LayoutOptions.Center;
            var column = new VerticalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.End, Children = { bar, label } };
            ToolTipProperties.SetText(column, $"{dayNames[day.DayIndex]}: {AppState.Money(day.Amount)}");
            chart.Add(column, day.DayIndex, 0);
        }

        var note = Theme.MutedLabel(L("owner only", "chỉ chủ quán thấy"), 12);
        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 16,
            Children = { CardHeader(L("Weekly Revenue", "Doanh thu tuần"), note), chart }
        }, padding: new Thickness(22));
    }

    View BestSellerCard()
    {
        var list = new VerticalStackLayout { Spacing = 10, Children = { CardHeader("Best Seller Today") } };

        foreach (var item in SampleData.TopItems())
        {
            var thumb = Theme.ImagePlaceholder(40, 40, radius: 12, iconSize: 16);
            // TODO [Ảnh món]: lấy ảnh món từ bảng Mon (thêm cột HinhAnh nếu cần).

            var name = Theme.BodyLabel(L(item.NameEn, item.NameVi));
            name.VerticalOptions = LayoutOptions.Center;
            var count = new Label { Text = item.Count.ToString(), FontFamily = Theme.FontSemiBold, FontSize = 14, TextColor = Theme.Text, VerticalOptions = LayoutOptions.Center };

            var g = new Grid
            {
                ColumnSpacing = 12,
                ColumnDefinitions = { new ColumnDefinition(new GridLength(40)), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
            };
            g.Add(thumb, 0, 0);
            g.Add(name, 1, 0);
            g.Add(count, 2, 0);
            list.Add(g);
        }

        return Theme.CardBox(list, padding: new Thickness(22));
    }

    // =====================================================================
    // HÀM PHỤ (không cần sửa)
    // =====================================================================
    static Grid CardHeader(string title, View? right = null)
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

    static Label SubHeading(string text) => new()
    {
        Text = text,
        FontFamily = Theme.FontSemiBold,
        FontSize = 13,
        TextColor = Theme.MutedColor
    };

    static View LegendItem(Color fill, Color stroke, string text) => new HorizontalStackLayout
    {
        Spacing = 6,
        Children =
        {
            new Border
            {
                WidthRequest = 10, HeightRequest = 10,
                BackgroundColor = fill,
                Stroke = new SolidColorBrush(stroke), StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(3) },
                VerticalOptions = LayoutOptions.Center
            },
            Theme.MutedLabel(text, 12)
        }
    };

    static string StatusText(SeatStatus status) => status switch
    {
        SeatStatus.InUse => L("In use", "Đang dùng"),
        SeatStatus.Reserved => L("Reserved", "Đã đặt"),
        _ => L("Available", "Trống")
    };

    static string TodayText()
    {
        if (AppState.IsEnglish) return DateTime.Now.ToString("dddd, MMM d · HH:mm", new CultureInfo("en-US"));
        var s = DateTime.Now.ToString("dddd, dd/MM · HH:mm", new CultureInfo("vi-VN"));
        return char.ToUpper(s[0]) + s[1..];
    }

    static string Greeting() => DateTime.Now.Hour switch
    {
        < 12 => L("A fresh and quiet\nmorning at the café", "Buổi sáng ở quán\nthật dễ chịu"),
        < 18 => L("A calm and cozy\nafternoon at the café", "Chiều nay quán\nyên tĩnh và dễ chịu"),
        _ => L("A warm and quiet\nevening at the café", "Tối nay quán\nấm cúng và yên tĩnh")
    };

    static string ShiftText()
    {
        if (AppState.IsOwner) return L("Owner · Minh", "Chủ quán · Minh");
        string shift = DateTime.Now.Hour switch
        {
            < 12 => L("Morning shift", "Ca sáng"),
            < 18 => L("Afternoon shift", "Ca chiều"),
            _ => L("Evening shift", "Ca tối")
        };
        // TODO [Đăng nhập]: lấy ca làm thật từ bảng PhanCa của nhân viên đang đăng nhập.
        return $"{shift} · {AppState.StaffName}";
    }

    /// Thông báo tạm "đang phát triển". Code xong tính năng nào thì xóa lời gọi NotReady ở tính năng đó.
    Task NotReady(string title) =>
        DisplayAlertAsync(title, L("This feature is under development.", "Chức năng đang được phát triển."), "OK");

    // =====================================================================
    // XỬ LÝ SỰ KIỆN – CHỖ ĐỂ CÁC BẠN CODE TÍNH NĂNG
    // Mỗi TODO ghi rõ việc cần làm và bảng CSDL liên quan (theo ERD của nhóm).
    // Code xong một tính năng: gọi Render() để dashboard cập nhật số liệu mới.
    // =====================================================================

    async Task OnQuickAction(string key, string label)
    {
        switch (key)
        {
            case "checkin":
                // TODO [Check-in]:
                //  1. Mở form: chọn chỗ hoặc phòng đang Trống, hoặc chọn một DatCho của khách đã đặt.
                //  2. Chọn khách thành viên (KhachHang) hoặc khách vãng lai.
                //  3. Gọi sp_CheckIn (trong transaction): kiểm tra chỗ còn trống và không vướng lịch DatCho,
                //     rồi tạo PhienSuDung (GioVao = giờ máy chủ) và mở HoaDon trống.
                //  4. Lỗi "chỗ không khả dụng" → báo cho nhân viên. Thành công → Render().
                break;

            case "checkout":
                // TODO [Check-out & Pay]:
                //  1. Chọn phiên đang mở (PhienSuDung có TrangThai = đang dùng).
                //  2. Tính tiền chỗ: số giờ × giá (theo quy tắc làm tròn nhóm chọn), hoặc trừ vào gói DangKyGoi.
                //  3. TongTien = TienCho + TienMon - GiamGia. Hiện hóa đơn tạm tính.
                //  4. Chọn hình thức thanh toán → sp_ChotHoaDon (transaction: chốt HoaDon, trừ giờ gói, đóng phiên, trả chỗ về Trống).
                //  5. In bill cửa hàng + bill khách hàng → Render().
                break;

            case "order":
                // TODO [Order]: chọn phiên đang mở → chọn món (Mon), số lượng, ghi chú → thêm vào ChiTietHoaDon của hóa đơn đang mở.
                break;

            case "bookseat":
                // TODO [Book a Seat]: chọn chỗ + ngày + giờ bắt đầu/kết thúc + khách → kiểm tra trùng lịch → lưu DatCho.
                //  Hai khung giờ trùng khi: batDauMoi < ketThucCu && ketThucMoi > batDauCu (chạm đầu mút vẫn hợp lệ).
                break;

            case "bookroom":
                // TODO [Book a Room]: chọn ngày, khung giờ, số người → liệt kê phòng đủ sức chứa (SoNguoiToiDa) và không trùng lịch → lưu DatCho.
                break;

            case "reschedule":
                // TODO [Cancel / Reschedule]: tìm DatCho của khách → hủy (đổi TrangThai) hoặc đổi giờ (phải kiểm tra trùng lịch lại).
                break;

            case "sellplan":
                // TODO [Sell Membership]: chọn khách + gói (GoiThanhVien) → tạo DangKyGoi (NgayBD, NgayHetHan, GioConLai).
                break;

            case "newcustomer":
                // TODO [New Customer]: form họ tên + số điện thoại → thêm KhachHang (kiểm tra trùng số điện thoại).
                break;
        }

        await NotReady(label);
    }

    async Task OnNavigate(string key, string label)
    {
        if (key == "dashboard") return; // đang ở trang này

        // TODO [Điều hướng]: tạo các trang (SeatsPage, OrderPage, BookingsPage, CustomersPage, InvoicesPage,
        //  MenuPage, ReportsPage, StaffPage), đăng ký trong AppShell.xaml.cs, rồi chuyển trang bằng:
        //  await Shell.Current.GoToAsync("//Seats");
        //  Với các trang chỉ dành cho chủ quán: kiểm tra AppState.IsOwner trước khi mở.
        await NotReady(label);
    }

    async Task OnNotifications()
    {
        // TODO [Thông báo]: gom các mục trong Reminders + đặt chỗ sắp tới, hiện dạng danh sách.
        await NotReady(L("Notifications", "Thông báo"));
    }

    async Task OnSeatTapped(Seat seat)
    {
        // TODO [Bấm vào chỗ ngồi]:
        //  - Trống → mở Check-in với chỗ này chọn sẵn.
        //  - Đang dùng → mở chi tiết phiên (khách, giờ vào, món đã gọi, nút Order / Check-out).
        //  - Đã đặt → mở chi tiết lịch đặt (nút Check-in, Hủy lịch).
        await NotReady($"{seat.Code} · {StatusText(seat.Status)}");
    }

    async Task OnRoomAction(Room room, string actionKey, string label)
    {
        switch (actionKey)
        {
            case "ordermore":
                // TODO [Order cho phòng]: mở Order với phiên đang mở của phòng này.
                break;
            case "checkin":
                // TODO [Check-in phòng]: mở Check-in với lịch DatCho của phòng này.
                break;
            case "bookroom":
                // TODO [Đặt phòng]: mở Book a Room với phòng này chọn sẵn.
                break;
        }
        await NotReady($"{L(room.NameEn, room.NameVi)} · {label}");
    }

    async Task OnSessionOrderMore(Session session)
    {
        // TODO [Order thêm]: mở Order với phiên này chọn sẵn, món mới gộp vào cùng hóa đơn.
        await NotReady($"{L(session.SeatEn, session.SeatVi)} · {L("Order more", "Order thêm")}");
    }

    async Task OnSessionCheckOut(Session session)
    {
        // TODO [Check-out từ bảng]: mở Check-out & Pay với phiên này chọn sẵn.
        await NotReady($"{L(session.SeatEn, session.SeatVi)} · Check-out");
    }

    async Task OnReminderAction(Reminder item, string label)
    {
        switch (item.ActionKey)
        {
            case "cancelbooking":
                // TODO [Hủy lịch quá giờ]: đổi TrangThai DatCho thành đã hủy, trả chỗ về Trống → Render().
                break;
            case "checkin":
                // TODO [Check-in từ nhắc nhở]: mở Check-in với lịch đặt này.
                break;
            case "sellplan":
                // TODO [Bán gói từ nhắc nhở]: mở Sell Membership với khách này chọn sẵn.
                break;
            case "viewplan":
                // TODO [Xem gói]: mở chi tiết DangKyGoi của khách.
                break;
        }
        await NotReady(label);
    }
}