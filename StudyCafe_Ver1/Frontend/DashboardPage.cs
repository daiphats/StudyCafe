using System.Globalization;
using Microsoft.Maui.Controls.Shapes;

namespace StudyCafe_Ver1;

/// <summary>
/// DASHBOARD – màn hình quầy, ai cũng như nhau, viết hoàn toàn bằng C#. Số liệu đọc từ SQL Server (Db.cs).
///
/// Bố cục từ trên xuống:
///   1. Thanh trên (chung mọi trang, xem AppHeader.cs)
///   2. Quick Actions: 8 nút chức năng
///   3. Thẻ chào (ảnh quán + 3 trạng thái) | Sơ đồ chỗ & phòng
///   4. Active Sessions (phiên đang mở) | Reminders (nhắc nhở)
///   5. Best Seller Today (doanh thu chỉ xem ở khu quản lý)
///
/// CHỖ ĐỂ CODE TÍNH NĂNG: tìm "TODO [" (Ctrl+F) hoặc mở View → Task List.
/// </summary>
public class DashboardPage : AppPage
{
    protected override string NavKey => "dashboard";

    List<Spot> spots = [];

    // Tự tải lại để thời gian ngồi, tạm tính, trạng thái chỗ và nhắc nhở luôn mới.
    // Trang này không có ô nhập nên tải lại không làm mất gì người dùng đang gõ.
    static readonly TimeSpan AutoRefresh = TimeSpan.FromSeconds(30);
    IDispatcherTimer? timer;

    protected override void OnAppearing()
    {
        base.OnAppearing();
        timer ??= CreateRefreshTimer();
        timer.Start();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        timer?.Stop(); // sang trang khác hoặc mở hộp check-in / thanh toán thì thôi tải lại
    }

    IDispatcherTimer CreateRefreshTimer()
    {
        var t = Dispatcher.CreateTimer();
        t.Interval = AutoRefresh;
        t.Tick += async (s, e) =>
        {
            // Chưa đăng nhập (form đăng nhập đang đè lên), đang có hộp thoại hoặc hộp check-in / thanh toán → bỏ qua lượt này
            if (AppState.StaffId == 0 || Dialogs.IsOpen || Navigation.ModalStack.Count > 0) return;
            await ReloadAsync();
        };
        return t;
    }

    protected override async Task<IEnumerable<View>> BuildBodyAsync()
    {
        Title = L("Dashboard", "Tổng quan");

        await Db.ExpireNoShowsAsync(); // UPD1.1 P1: lịch quá giờ giữ chỗ → không đến, trả chỗ (chạy trước vì đổi trạng thái chỗ)

        // UPD1.2 A4: các truy vấn đọc độc lập chạy song song thay vì lần lượt
        var spotsTask = Db.SpotsAsync();
        var sessionsTask = Db.SessionsAsync();
        var remindersTask = Db.RemindersAsync();
        var topTask = Db.TopItemsAsync();
        var roomsTodayTask = Db.RoomsTodayAsync();
        await Task.WhenAll(spotsTask, sessionsTask, remindersTask, topTask, roomsTodayTask);
        spots = spotsTask.Result;

        var overview = Columns((1, WelcomeCard()), (2, SeatMapCard()));
        var running = Columns((2, SessionsCard(sessionsTask.Result)), (1, RemindersCard(remindersTask.Result)));
        var bottom = BestSellerCard(topTask.Result);

        return new View[] { BuildQuickActions(), overview, running, RoomsTodayCard(roomsTodayTask.Result), bottom };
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
    View WelcomeCard()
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
        var statuses = new[] { SeatStatus.InUse, SeatStatus.Available, SeatStatus.Reserved };
        for (int i = 0; i < statuses.Length; i++)
            stats.Add(StatBox(spots.Count(s => s.Status == statuses[i]), StatusText(statuses[i])), i, 0);

        var checkIn = Theme.PrimaryButton("+ Check-in");
        checkIn.Clicked += async (s, e) => await OpenCheckIn(null);
        var bookSeat = Theme.OutlineButton(L("Book a Seat", "Đặt chỗ trước"));
        bookSeat.Clicked += async (s, e) => await OpenBooking(rooms: false, null);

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

    View SeatMapCard()
    {
        var seats = spots.Where(s => !s.IsRoom).ToList();
        var rooms = spots.Where(s => s.IsRoom).ToList();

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

        // Phòng học nhóm: 3 phòng mỗi hàng (UPD1.2 A3 thêm phòng nên xuống hàng thay vì bóp nhỏ)
        const int roomColumns = 3;
        var roomGrid = new Grid { ColumnSpacing = 12, RowSpacing = 12 };
        for (int c = 0; c < roomColumns; c++) roomGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (int i = 0; i < rooms.Count; i++)
        {
            if (i % roomColumns == 0) roomGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            roomGrid.Add(RoomCard(rooms[i]), i % roomColumns, i / roomColumns);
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

    View SeatCell(Spot seat)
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
                Text = seat.Name,
                FontFamily = Theme.FontSemiBold,
                FontSize = 11,
                TextColor = fg,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };
        var tip = $"{seat.Name} · {StatusText(seat.Status)}";
        if (seat.Next != null) tip += $" · {L("booked", "đặt")} {TimeRange(seat.Next)}";
        ToolTipProperties.SetText(cell, tip);
        SemanticProperties.SetDescription(cell, tip);
        Theme.OnTap(cell, async () => await OnSeatTapped(seat));
        return cell;
    }

    View RoomCard(Spot room)
    {
        var thumb = Theme.ImagePlaceholder(48, 48, radius: 12, iconSize: 18);
        // TODO [Ảnh phòng]: thay bằng ảnh từng phòng.

        var info = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = room.Name, FontFamily = Theme.FontSemiBold, FontSize = 14, TextColor = Theme.Text },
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

        var next = SpotPicker.NowDetail(room) ?? L("No more bookings today", "Hôm nay chưa có lịch");

        // Nút hành động thay đổi theo trạng thái phòng
        var actionLabel = room.Status switch
        {
            SeatStatus.InUse => L("Order more", "Order thêm"),
            SeatStatus.Reserved => "Check-in",
            _ => L("Book room", "Đặt phòng")
        };
        var actionBtn = Theme.SmallButton(actionLabel, primary: false);
        actionBtn.Clicked += async (s, e) =>
        {
            if (room.Status == SeatStatus.InUse)
            {
                await OpenOrder(room.Id);
            }
            else if (room.Status == SeatStatus.Reserved && room.Next != null)
            {
                await ConfirmCheckInAsync(room.Next.Id, $"{room.Name} · {next}");
            }
            else
            {
                await OpenBooking(rooms: true, room.Id);
            }
        };

        var card = Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 8,
            Children = { top, badge, Theme.MutedLabel(next, 12), actionBtn }
        }, Theme.Bg, radius: 18, padding: new Thickness(12));
        card.MinimumHeightRequest = 96; // UPD1.2 A3
        return card;
    }

    // =====================================================================
    // UPD1.2 A3: PHÒNG HÔM NAY
    // =====================================================================
    static Grid RoomsTodayRowGrid() => new()
    {
        ColumnSpacing = 8,
        Padding = new Thickness(6, 8),
        ColumnDefinitions =
        {
            new ColumnDefinition(new GridLength(90)),   // Phòng
            new ColumnDefinition(GridLength.Star),      // Người đặt
            new ColumnDefinition(new GridLength(110)),  // SĐT
            new ColumnDefinition(new GridLength(70)),   // Số người
            new ColumnDefinition(new GridLength(110)),  // Bắt đầu–Kết thúc
            new ColumnDefinition(new GridLength(110)),  // Trạng thái
        }
    };

    View RoomsTodayCard(List<Booking> bookings)
    {
        var table = new VerticalStackLayout();
        var head = RoomsTodayRowGrid();
        string[] titles = { L("Room", "Phòng"), L("Booked by", "Người đặt"), L("Phone", "SĐT"), L("People", "Số người"), L("Time", "Giờ"), L("Status", "Trạng thái") };
        for (int i = 0; i < titles.Length; i++) head.Add(Theme.MutedLabel(titles[i], 12), i, 0);
        table.Add(head);

        foreach (var b in bookings)
        {
            table.Add(new BoxView { HeightRequest = 1, Color = Theme.Divider });
            var r = RoomsTodayRowGrid();
            r.Add(Cell(b.SpotName, bold: true), 0, 0);
            r.Add(Cell(b.Customer), 1, 0);
            r.Add(Cell(b.Phone), 2, 0);
            r.Add(Cell(b.People.ToString()), 3, 0);
            r.Add(Cell(TimeRange(b)), 4, 0);
            var badge = b.State switch
            {
                "DangDung" => Theme.Badge(L("In use", "Đang dùng"), Theme.Accent, Colors.White),
                "DaXong" => Theme.Badge(L("Done", "Đã xong"), Colors.White, Theme.MutedColor),
                "KhongDen" => Theme.Badge(L("No-show", "Không đến"), Theme.Warn, Theme.OwnerText),
                _ => Theme.Badge(L("Upcoming", "Sắp tới"), Theme.Reserved, Theme.Text)
            };
            badge.HorizontalOptions = LayoutOptions.Start;
            badge.VerticalOptions = LayoutOptions.Center;
            r.Add(badge, 5, 0);
            table.Add(r);
        }
        if (bookings.Count == 0) table.Add(Theme.EmptyState(L("No room bookings today.", "Hôm nay chưa có lịch đặt phòng.")));

        var count = Theme.MutedLabel(L($"{bookings.Count} bookings", $"{bookings.Count} lịch"));
        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 12,
            Children = { CardHeader(L("Rooms today", "Phòng hôm nay"), count), table }
        }, padding: new Thickness(22));
    }

    // =====================================================================
    // 4. ACTIVE SESSIONS | REMINDERS
    // =====================================================================
    // Độ rộng các cột của bảng phiên đang mở (dùng chung cho dòng tiêu đề và các dòng dữ liệu)
    static Grid SessionRowGrid() => new()
    {
        ColumnSpacing = 8,
        Padding = new Thickness(6, 8),
        ColumnDefinitions =
        {
            new ColumnDefinition(new GridLength(60)),   // Seat
            new ColumnDefinition(GridLength.Star),      // Customer
            new ColumnDefinition(new GridLength(70)),   // Checked in
            new ColumnDefinition(new GridLength(70)),   // Duration
            new ColumnDefinition(new GridLength(70)),   // Expected out (UPD1.2 B4)
            new ColumnDefinition(new GridLength(110)),  // Subtotal
        }
        // Nút thao tác nằm ở dòng thứ hai của mỗi phiên: để chung một dòng thì màn hẹp bị cắt mất nút Check-out
    };

    View SessionsCard(List<Session> sessions)
    {
        var table = new VerticalStackLayout();

        // Dòng tiêu đề
        var head = SessionRowGrid();
        string[] titles = { L("Seat", "Chỗ"), L("Customer", "Khách"), L("Checked in", "Giờ vào"), L("Duration", "Đã ngồi"),
                            L("Leaves at", "Giờ về"), L("Subtotal", "Tạm tính") };
        for (int i = 0; i < titles.Length; i++)
        {
            var t = Theme.MutedLabel(titles[i], 12);
            if (i == 5) t.HorizontalTextAlignment = TextAlignment.End;
            head.Add(t, i, 0);
        }
        table.Add(head);

        // Các dòng dữ liệu
        foreach (var session in sessions)
        {
            table.Add(new BoxView { HeightRequest = 1, Color = Theme.Divider });

            var r = SessionRowGrid();
            r.Add(Cell(session.SpotName, bold: true), 0, 0);
            r.Add(Cell(CustomerText(session.Customer)), 1, 0);
            r.Add(Cell(session.CheckIn.ToString("HH:mm")), 2, 0);
            r.Add(Cell(AppState.Duration(DateTime.Now - session.CheckIn)), 3, 0);
            // UPD1.2 B4: giờ dự kiến về; quá giờ thì cả dòng tô màu cảnh báo
            r.Add(Cell(session.ExpectedOut?.ToString("HH:mm") ?? L("Not set", "Chưa rõ"), bold: session.Overdue), 4, 0);
            var total = Cell(AppState.Money(session.Subtotal), bold: true);
            total.HorizontalTextAlignment = TextAlignment.End;
            r.Add(total, 5, 0);

            var orderMore = Theme.SmallButton(L("Order more", "Order thêm"), primary: false);
            orderMore.BackgroundColor = Theme.Bg;
            orderMore.Clicked += async (s, e) => await OpenOrder(session.SpotId);
            var checkOut = Theme.SmallButton("Check-out", primary: true);
            checkOut.Clicked += async (s, e) => await OpenCheckout(session.Id, null);
            var buttons = new HorizontalStackLayout { Spacing = 6, HorizontalOptions = LayoutOptions.End, Margin = new Thickness(6, 0, 6, 8) };
            foreach (var (minutes, label) in new[] { (30, L("+30m", "+30p")), (60, L("+1h", "+1 giờ")) })
            {
                var extend = Theme.SmallButton(label, primary: false);
                extend.BackgroundColor = Theme.Bg;
                SemanticProperties.SetDescription(extend, L($"Extend {session.SpotName} by {label}", $"Gia hạn {session.SpotName} {label}"));
                extend.OnSave(() => TryAsync(() => Db.ExtendAsync(session.Id, minutes), L($"Extended {label}", $"Đã gia hạn {label}")), "…");
                buttons.Add(extend);
            }
            buttons.Add(orderMore);
            buttons.Add(checkOut);

            var row = new VerticalStackLayout { Children = { r, buttons } };
            if (session.Overdue) row.BackgroundColor = Theme.Warn;
            table.Add(row);
        }
        if (sessions.Count == 0) table.Add(Theme.EmptyState(L("Nobody has checked in yet. Press Check-in to seat a customer.", "Chưa có khách nào check-in. Bấm Check-in để nhận khách.")));

        var count = Theme.MutedLabel(L($"{sessions.Count} open", $"{sessions.Count} đang mở"));
        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 12,
            Children = { CardHeader(L("Active Sessions", "Phiên đang mở"), count), table }
        }, padding: new Thickness(22));
    }

    static new Label Cell(string text, bool bold = false) => new()
    {
        Text = text,
        FontFamily = bold ? Theme.FontSemiBold : Theme.FontRegular,
        FontSize = 13,
        TextColor = Theme.Text,
        VerticalOptions = LayoutOptions.Center,
        LineBreakMode = LineBreakMode.TailTruncation
    };

    View RemindersCard(List<Reminder> reminders)
    {
        var list = new VerticalStackLayout { Spacing = 10, Children = { CardHeader(L("Reminders", "Nhắc nhở")) } };

        foreach (var item in reminders)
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
        if (reminders.Count == 0) list.Add(Theme.EmptyState(L("Nothing to do.", "Không có việc cần làm.")));

        return Theme.CardBox(list, padding: new Thickness(22));
    }

    // =====================================================================
    // 5. BEST SELLER TODAY
    // =====================================================================
    View BestSellerCard(List<TopItem> top)
    {
        var list = new VerticalStackLayout { Spacing = 10, Children = { CardHeader(L("Best Seller Today", "Bán chạy hôm nay")) } };

        foreach (var item in top)
        {
            var thumb = Theme.ImagePlaceholder(40, 40, radius: 12, iconSize: 16);
            // TODO [Ảnh món]: lấy ảnh món từ bảng Mon (thêm cột HinhAnh nếu cần).

            var name = Theme.BodyLabel(item.Name);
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
        if (top.Count == 0) list.Add(Theme.EmptyState(L("No orders yet today.", "Hôm nay chưa có món nào được gọi.")));

        return Theme.CardBox(list, padding: new Thickness(22));
    }

    // =====================================================================
    // HÀM PHỤ
    // =====================================================================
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

    static string TimeRange(Booking b) => $"{b.Start:HH:mm}–{b.End:HH:mm}";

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

    // =====================================================================
    // XỬ LÝ SỰ KIỆN
    // =====================================================================
    Task OpenCheckIn(int? spotId) => Navigation.PushModalAsync(new CheckInPage(spots, spotId, ReloadAsync));

    /// UPD1.1: hộp Check-out & thanh toán. sessionId hoặc spotId chọn sẵn phiên (để null = chọn trong hộp).
    Task OpenCheckout(int? sessionId, int? spotId) => Navigation.PushModalAsync(new CheckoutPage(sessionId, spotId, ReloadAsync));

    static Task OpenBooking(bool rooms, int? spotId)
    {
        BookingsPage.Preselect = (rooms, spotId);
        return Shell.Current.GoToAsync("//Bookings");
    }

    static Task OpenOrder(int spotId)
    {
        OrderPage.PreselectSpot = spotId;
        return Shell.Current.GoToAsync("//Order");
    }

    async Task OnQuickAction(string key, string label)
    {
        switch (key)
        {
            case "checkin": await OpenCheckIn(null); break;
            case "order": await OnNavigate("order", label); break;
            case "bookseat": await OpenBooking(rooms: false, null); break;
            case "bookroom": await OpenBooking(rooms: true, null); break;
            case "reschedule": await OnNavigate("bookings", label); break;
            case "checkout": await OpenCheckout(null, null); break;
            case "sellplan": await Navigation.PushModalAsync(new SellPlanPage("", "", ReloadAsync)); break; // UPD1.2 C5
            case "newcustomer": CustomersPage.StartAdding = true; await Shell.Current.GoToAsync("//Customers"); break; // UPD1.2 C3
            default: await NotReady(label); break;
        }
    }

    async Task OnSeatTapped(Spot seat)
    {
        var title = $"{seat.Name} · {StatusText(seat.Status)}";
        var close = L("Close", "Đóng");
        var order = "Order";
        var checkIn = "Check-in";
        var book = L("Book", "Đặt trước");
        var cancel = L("Cancel booking", "Hủy lịch");

        if (seat.Status == SeatStatus.InUse)
        {
            var checkOut = "Check-out";
            var choice = await DisplayActionSheetAsync($"{title} · {CustomerText(seat.Occupant)}", close, null, order, checkOut, book);
            if (choice == order) await OpenOrder(seat.Id);
            else if (choice == checkOut) await OpenCheckout(null, seat.Id);
            else if (choice == book) await OpenBooking(rooms: false, seat.Id);
        }
        else if (seat.Status == SeatStatus.Reserved && seat.Next != null)
        {
            var booking = seat.Next;
            var what = $"{seat.Name} · {booking.Customer} · {TimeRange(booking)}";
            var choice = await DisplayActionSheetAsync(what, close, null, checkIn, cancel);
            if (choice == checkIn) await ConfirmCheckInAsync(booking.Id, what);
            else if (choice == cancel) await ConfirmCancelAsync(booking.Id, what);
        }
        else
        {
            var choice = await DisplayActionSheetAsync(title, close, null, checkIn, book);
            if (choice == checkIn) await OpenCheckIn(seat.Id);
            else if (choice == book) await OpenBooking(rooms: false, seat.Id);
        }
    }

    async Task OnReminderAction(Reminder item, string label)
    {
        var what = L(item.TextEn, item.TextVi);
        if (item.ActionKey == "cancelbooking") await ConfirmCancelAsync(item.BookingId, what);
        else if (item.ActionKey == "checkin") await ConfirmCheckInAsync(item.BookingId, what);
        else if (item.ActionKey == "checkoutspot") await OpenCheckout(null, item.SpotId);
        else if (item.ActionKey == "sellplan") await Navigation.PushModalAsync(new SellPlanPage("", "", ReloadAsync));
        else if (item.ActionKey == "viewplan") await Shell.Current.GoToAsync("//Customers");
        else await NotReady(label);
    }
}
