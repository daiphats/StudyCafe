namespace StudyCafe_Ver1;

/// <summary>
/// ĐẶT CHỖ: bên trái tạo / đổi lịch (ngày, giờ bắt đầu, thời lượng, rồi bấm chọn chỗ trên sơ đồ),
/// bên phải lịch đặt theo ngày (check-in, đổi lịch, hủy).
/// </summary>
public class BookingsPage : AppPage
{
    protected override string NavKey => "bookings";

    // Giờ mở / đóng cửa: đọc từ bảng CaLam mỗi lần mở trang (UPD1.1 P6), mặc định 7:00–23:00
    static TimeSpan Open = TimeSpan.FromHours(7), Close = TimeSpan.FromHours(23);
    const int Step = 30; // bước chọn giờ, phút

    /// Trang khác gọi sang với sẵn loại chỗ và chỗ cần đặt.
    public static (bool Rooms, int? SpotId)? Preselect { get; set; }

    // Giá trị đang nhập, giữ lại khi trang vẽ lại (đổi ngôn ngữ, đổi ngày xem...)
    int? editingId;
    bool rooms;
    int? spotId;
    DateTime day = FirstDay();
    TimeSpan start;
    int minutes = 60;    // thời lượng đặt, bội số của 30 phút (UPD1.1 P6)
    string people = "1";
    string phone = "";
    string name = "";
    DateTime listDay = DateTime.Today;

    List<Spot> allSpots = [];
    List<(int Id, string Name, decimal Price, int Capacity)> free = [];
    ContentView formBox = new(), spotsBox = new(), durationBox = new();
    Label spotHint = new(), summary = new();
    string searchHint = "";
    Button save = new();
    int searchVersion;

    TimeSpan End => start + TimeSpan.FromMinutes(minutes);

    /// Giờ bắt đầu đặt được trong ngày: mỗi 30 phút, từ giờ mở cửa đến 30 phút trước giờ đóng, bỏ giờ đã qua.
    static List<TimeSpan> Slots(DateTime date)
    {
        var list = new List<TimeSpan>();
        for (var t = Open; t + TimeSpan.FromMinutes(Step) <= Close; t += TimeSpan.FromMinutes(Step))
            if (date.Date + t >= DateTime.Now) list.Add(t);
        return list;
    }

    /// Hôm nay, hoặc ngày mai nếu hôm nay đã hết giờ nhận đặt.
    static DateTime FirstDay() => Slots(DateTime.Today).Count > 0 ? DateTime.Today : DateTime.Today.AddDays(1);

    protected override async Task<IEnumerable<View>> BuildBodyAsync()
    {
        Title = L("Bookings", "Đặt chỗ");
        await Db.ExpireNoShowsAsync(); // UPD1.1 P1: lịch quá giờ giữ chỗ → không đến
        (Open, Close) = await Db.OpeningHoursAsync();
        if (Preselect is { } p)
        {
            ResetForm();
            (rooms, spotId) = p;
            Preselect = null;
        }

        var bookings = await Db.BookingsAsync(listDay);
        allSpots = await Db.SpotsAsync();
        formBox = new ContentView();
        await RenderFormAsync();
        return new View[] { Columns((1.15, formBox), (1.6, ListCard(bookings))) };
    }

    void ResetForm()
    {
        editingId = null;
        spotId = null;
        day = FirstDay();
        start = default;
        minutes = 60;
        people = "1";
        phone = name = "";
    }

    // =====================================================================
    // FORM
    // =====================================================================
    async Task RenderFormAsync()
    {
        formBox.Content = FormCard();
        await RefreshSpotsAsync();
    }

    View FormCard()
    {
        var slots = Slots(day);
        if (!slots.Contains(start)) start = slots.Count > 0 ? slots[0] : Open;
        FitDuration();

        // Loại chỗ + số người
        var type = Theme.Segmented(L("Seat", "Chỗ ngồi"), L("Room", "Phòng nhóm"), !rooms,
            async () => { rooms = false; spotId = null; await RenderFormAsync(); },
            async () => { rooms = true; spotId = null; await RenderFormAsync(); });
        type.HorizontalOptions = LayoutOptions.Start;
        var count = new Entry { Text = people, Keyboard = Keyboard.Numeric, MaxLength = 3, Placeholder = "1" };
        count.TextChanged += async (s, e) => { people = e.NewTextValue ?? ""; await RefreshSpotsAsync(); };
        var peopleField = Theme.Field(L("People", "Số người"), count);
        peopleField.WidthRequest = 140;

        // Ngày: nút nhanh hoặc chọn trên lịch
        var today = Theme.Chip(L("Today", "Hôm nay"), day == DateTime.Today);
        today.IsEnabled = Slots(DateTime.Today).Count > 0;
        today.Clicked += async (s, e) => { day = DateTime.Today; await RenderFormAsync(); };
        var tomorrow = Theme.Chip(L("Tomorrow", "Ngày mai"), day == DateTime.Today.AddDays(1));
        tomorrow.Clicked += async (s, e) => { day = DateTime.Today.AddDays(1); await RenderFormAsync(); };
        var date = new DatePicker { MinimumDate = DateTime.Today, MaximumDate = DateTime.Today.AddDays(Db.MaxAdvanceDays), Date = day, Format = "dd/MM/yyyy" };
        date.DateSelected += async (s, e) => { day = date.Date ?? day; await RenderFormAsync(); };

        // Giờ bắt đầu + thời lượng
        var startPicker = new Picker
        {
            ItemsSource = slots.Select(t => t.ToString(@"hh\:mm")).ToList(),
            SelectedIndex = slots.IndexOf(start),
            IsEnabled = slots.Count > 0
        };
        startPicker.SelectedIndexChanged += async (s, e) =>
        {
            if (startPicker.SelectedIndex < 0) return;
            start = slots[startPicker.SelectedIndex];
            FitDuration();
            ShowDurations();
            await RefreshSpotsAsync();
        };
        durationBox = new ContentView();
        ShowDurations();

        // Sơ đồ chọn chỗ (vẽ trong RefreshSpotsAsync)
        spotsBox = new ContentView();
        spotHint = Theme.MutedLabel("", 12.5);
        var customer = new CustomerInput(phone, name, optional: false, (p, n) => { phone = p; name = n; });

        summary = Theme.BodyLabel("");
        summary.FontFamily = Theme.FontSemiBold;
        save = Theme.PrimaryButton(editingId == null ? L("Book", "Đặt chỗ") : L("Save changes", "Lưu thay đổi"));
        save.IsEnabled = false;
        save.Clicked += async (s, e) => await SaveAsync();
        var buttons = new HorizontalStackLayout { Spacing = 10, Children = { save } };
        if (editingId != null)
        {
            var stop = Theme.OutlineButton(L("Stop editing", "Bỏ đổi lịch"));
            stop.Clicked += async (s, e) => { ResetForm(); await RenderFormAsync(); };
            buttons.Add(stop);
        }

        var header = editingId == null
            ? CardHeader(L("New booking", "Đặt chỗ mới"))
            : CardHeader(L("Reschedule booking", "Đổi lịch đặt"), Theme.Badge(L("Editing", "Đang sửa"), Theme.Reserved, Theme.Text));

        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 18,
            Children =
            {
                header,
                Pair(Labeled(L("Type", "Loại chỗ"), type), peopleField),
                Pair(Theme.Field(L("Date", "Ngày"), date), BottomAligned(new HorizontalStackLayout { Spacing = 6, Children = { today, tomorrow } })),
                Halves(Theme.Field(L("Start time", "Giờ bắt đầu"), startPicker), durationBox),
                new VerticalStackLayout
                {
                    Spacing = 10,
                    Children = { Pair(Theme.FieldLabel(rooms ? L("Pick a room", "Chọn phòng") : L("Pick a seat", "Chọn chỗ")), SpotPicker.Legend()), spotsBox, spotHint }
                },
                customer.View,
                Theme.CardBox(summary, Theme.Soft, radius: 16, padding: new Thickness(16, 12)),
                buttons
            }
        }, padding: new Thickness(24));
    }

    void FitDuration()
    {
        while (minutes > Step && End > Close) minutes -= Step;
    }

    /// UPD1.1 P6: chọn giờ kết thúc theo bước 30 phút, tới giờ đóng cửa (thay cho 4 nút 1–4 giờ).
    void ShowDurations()
    {
        var options = new List<int>();
        for (int m = Step; start + TimeSpan.FromMinutes(m) <= Close; m += Step) options.Add(m);
        if (options.Count == 0) options.Add(Step);
        if (!options.Contains(minutes)) minutes = minutes > options[^1] ? options[^1] : options[0];

        var endPicker = new Picker
        {
            ItemsSource = options.Select(m => $"{(start + TimeSpan.FromMinutes(m)).ToString(@"hh\:mm")} · {AppState.Duration(TimeSpan.FromMinutes(m))}").ToList(),
            SelectedIndex = options.IndexOf(minutes)
        };
        endPicker.SelectedIndexChanged += async (s, e) =>
        {
            if (endPicker.SelectedIndex < 0) return;
            minutes = options[endPicker.SelectedIndex];
            await RefreshSpotsAsync();
        };
        durationBox.Content = Theme.Field(L("End time", "Giờ kết thúc"), endPicker);
    }

    /// Lọc lại chỗ trống theo ngày, giờ, thời lượng, số người đang chọn.
    async Task RefreshSpotsAsync()
    {
        int version = ++searchVersion;
        var found = new List<(int Id, string Name, decimal Price, int Capacity)>();
        string hint = "";

        if (Slots(day).Count == 0) hint = L("No more booking times today, pick another day.", "Hôm nay đã hết giờ nhận đặt, hãy chọn ngày khác.");
        else if (!int.TryParse(people, out var n) || n < 1) hint = L("Enter the number of people.", "Nhập số người.");
        else
        {
            try
            {
                found = await Db.FreeSpotsAsync(rooms, day + start, day + End, n, editingId);
                if (found.Count == 0) hint = L("Nothing is free for this time, try another time.", "Không còn chỗ phù hợp, hãy thử giờ khác.");
            }
            catch (Exception ex) { hint = Db.Describe(ex); }
        }
        if (version != searchVersion) return; // người dùng đã đổi tiếp, bỏ kết quả cũ

        free = found;
        if (free.FindIndex(f => f.Id == spotId) < 0) spotId = null;
        // UPD1.1 P4: phòng nhóm chưa chọn thì chọn sẵn phòng nhỏ nhất vừa đủ (FreeSpotsAsync đã xếp theo sức chứa)
        if (rooms && spotId == null && free.Count > 0) spotId = free[0].Id;
        searchHint = hint;
        ShowSpots();
    }

    void ShowSpots()
    {
        var shown = allSpots.Where(s => s.IsRoom == rooms).ToList();
        spotsBox.Content = SpotPicker.Build(shown, free.Select(f => f.Id).ToHashSet(), spotId, id => { spotId = id; ShowSpots(); });

        int i = free.FindIndex(f => f.Id == spotId);
        save.IsEnabled = i >= 0;

        var hint = searchHint.Length > 0 ? searchHint : RoomAdvice(i);
        spotHint.Text = hint;
        spotHint.IsVisible = hint.Length > 0;
        summary.Text = i < 0
            ? (rooms ? L("Pick a free room above.", "Bấm chọn một phòng trống ở trên.") : L("Pick a free seat on the map above.", "Bấm chọn một chỗ trống trên sơ đồ."))
            : $"{free[i].Name} · {day:dd/MM} · {start:hh\\:mm}–{End:hh\\:mm} ({AppState.Duration(TimeSpan.FromMinutes(minutes))}) · {L("about", "tạm tính")} {AppState.Money(Math.Round(free[i].Price * minutes / 60))}";
    }

    /// UPD1.1 P4: gợi ý phòng vừa đủ; cảnh báo khi nhóm nhỏ giữ phòng quá rộng mà vẫn còn phòng nhỏ hơn.
    string RoomAdvice(int selectedIndex)
    {
        if (!rooms || selectedIndex < 0 || !int.TryParse(people, out var n)) return "";
        var chosen = free[selectedIndex];
        var smallest = free[0];
        if (chosen.Id == smallest.Id)
            return L($"{chosen.Name} is the smallest free room that fits {n} people.", $"{chosen.Name} là phòng trống nhỏ nhất đủ chỗ cho {n} người.");
        if (chosen.Capacity > smallest.Capacity)
            return L($"{smallest.Name} ({smallest.Capacity} people) is also free and fits {n} people. Keep bigger rooms for bigger groups.",
                     $"{smallest.Name} ({smallest.Capacity} người) cũng trống và đủ cho {n} người. Nên để phòng lớn cho nhóm đông.");
        return "";
    }

    async Task SaveAsync()
    {
        int i = free.FindIndex(f => f.Id == spotId);
        if (i < 0 || !int.TryParse(people, out var n)) return;

        save.IsEnabled = false; // tránh bấm hai lần tạo hai lịch
        var chosen = free[i];
        try
        {
            await Db.SaveBookingAsync(editingId, chosen.Id, phone.Trim(), name.Trim(), day + start, day + End, n);
        }
        catch (Exception ex)
        {
            save.IsEnabled = true; // giữ nguyên form để sửa
            await DisplayAlertAsync(L("Not done", "Chưa thực hiện được"), Db.Describe(ex), "OK");
            return;
        }
        var done = summary.Text;
        listDay = day;
        ResetForm();
        await ReloadAsync();
        await DisplayAlertAsync(L("Saved", "Đã lưu"), done, "OK");
    }

    async Task EditAsync(Booking booking)
    {
        editingId = booking.Id;
        rooms = booking.IsRoom;
        spotId = booking.SpotId;
        day = booking.Start.Date < DateTime.Today ? DateTime.Today : booking.Start.Date;
        start = booking.Start.TimeOfDay;
        minutes = Math.Max(Step, (int)Math.Ceiling((booking.End - booking.Start).TotalMinutes / Step) * Step);
        people = booking.People.ToString();
        phone = booking.Phone;
        name = booking.Customer;
        await RenderFormAsync();
    }

    // =====================================================================
    // DANH SÁCH LỊCH TRONG NGÀY
    // =====================================================================
    View ListCard(List<Booking> bookings)
    {
        var today = Theme.Chip(L("Today", "Hôm nay"), listDay == DateTime.Today);
        today.Clicked += async (s, e) => { listDay = DateTime.Today; await ReloadAsync(); };
        var tomorrow = Theme.Chip(L("Tomorrow", "Ngày mai"), listDay == DateTime.Today.AddDays(1));
        tomorrow.Clicked += async (s, e) => { listDay = DateTime.Today.AddDays(1); await ReloadAsync(); };
        var date = new DatePicker { Date = listDay, Format = "dd/MM/yyyy" };
        date.DateSelected += async (s, e) => { listDay = date.Date ?? DateTime.Today; await ReloadAsync(); };
        var dateField = Theme.Field(L("Other day", "Ngày khác"), date);
        dateField.WidthRequest = 190;

        int waiting = bookings.Count(b => b.State == "DaDat");
        var count = Theme.MutedLabel(L($"{bookings.Count} bookings · {waiting} waiting", $"{bookings.Count} lịch · {waiting} chờ khách"));

        var list = new VerticalStackLayout
        {
            Spacing = 12,
            Children =
            {
                CardHeader(L("Bookings", "Lịch đặt") + " · " + listDay.ToString("dd/MM"), count),
                new HorizontalStackLayout { Spacing = 8, Children = { BottomAligned(today), BottomAligned(tomorrow), dateField } }
            }
        };

        foreach (var group in bookings.GroupBy(b => b.Start.ToString("HH:mm")))
        {
            list.Add(new Label { Text = group.Key, FontFamily = Theme.FontSemiBold, FontSize = 13, TextColor = Theme.MutedColor, Margin = new Thickness(2, 6, 0, 0) });
            foreach (var booking in group) list.Add(BookingRow(booking));
        }
        if (bookings.Count == 0) list.Add(EmptyState());

        return Theme.CardBox(list, padding: new Thickness(24));
    }

    static View EmptyState()
    {
        var circle = new Border
        {
            WidthRequest = 64,
            HeightRequest = 64,
            StrokeThickness = 0,
            BackgroundColor = Theme.Soft,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(32) },
            HorizontalOptions = LayoutOptions.Center,
            Content = Theme.Icon(Theme.Icons.Calendar, Theme.Accent, 28)
        };
        var title = Theme.HeadingLabel(L("No bookings on this day", "Ngày này chưa có lịch đặt"));
        title.HorizontalOptions = LayoutOptions.Center;
        var hint = Theme.MutedLabel(L("Create one with the form on the left.", "Tạo lịch mới ở khung bên trái."));
        hint.HorizontalOptions = LayoutOptions.Center;
        return new VerticalStackLayout { Spacing = 10, Padding = new Thickness(0, 48), Children = { circle, title, hint } };
    }

    View BookingRow(Booking booking)
    {
        var what = $"{booking.SpotName} · {booking.Start:HH:mm}–{booking.End:HH:mm}";
        var info = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = what, FontFamily = Theme.FontSemiBold, FontSize = 14, TextColor = Theme.Text },
                Theme.MutedLabel($"{booking.Customer} · {booking.Phone} · {booking.People} {L("people", "người")}", 12)
            }
        };

        var badge = booking.State switch
        {
            "DaNhan" => Theme.Badge(L("Checked in", "Đã nhận"), Theme.Accent, Colors.White),
            "DaHuy" => Theme.Badge(L("Cancelled", "Đã hủy"), Colors.White, Theme.MutedColor),
            "KhongDen" => Theme.Badge(L("No-show", "Không đến"), Theme.Warn, Theme.OwnerText),
            _ => Theme.Badge(L("Reserved", "Đã đặt"), Theme.Reserved, Theme.Text)
        };
        badge.VerticalOptions = LayoutOptions.Center;

        var actions = new HorizontalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.Center };
        if (booking.State == "DaDat")
        {
            var checkIn = Theme.SmallButton("Check-in", primary: true);
            checkIn.Clicked += async (s, e) => await ConfirmCheckInAsync(booking.Id, $"{what} · {booking.Customer}");
            var edit = Theme.SmallButton(L("Reschedule", "Đổi lịch"), primary: false);
            edit.Clicked += async (s, e) => await EditAsync(booking);
            var cancel = Theme.SmallButton(L("Cancel", "Hủy"), primary: false);
            cancel.Clicked += async (s, e) =>
            {
                if (editingId == booking.Id) ResetForm();
                await ConfirmCancelAsync(booking.Id, $"{what} · {booking.Customer}");
            };
            actions.Children.Add(checkIn);
            actions.Children.Add(edit);
            actions.Children.Add(cancel);
        }

        var row = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto) }
        };
        row.Add(info, 0, 0);
        row.Add(badge, 1, 0);
        row.Add(actions, 2, 0);
        return Theme.CardBox(row, editingId == booking.Id ? Theme.Soft : Theme.Bg, radius: 16, padding: new Thickness(14, 10, 10, 10));
    }

    // =====================================================================
    // HÀM PHỤ BỐ CỤC
    // =====================================================================
    /// Hai khối cạnh nhau: trái giãn hết chỗ, phải vừa nội dung.
    static Grid Pair(View left, View right)
    {
        var grid = new Grid { ColumnSpacing = 12, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        grid.Add(left, 0, 0);
        grid.Add(right, 1, 0);
        return grid;
    }

    /// Hai khối chia đôi chiều ngang.
    static Grid Halves(View left, View right)
    {
        var grid = new Grid { ColumnSpacing = 12, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) } };
        grid.Add(left, 0, 0);
        grid.Add(right, 1, 0);
        return grid;
    }

    static View Labeled(string label, View content) =>
        new VerticalStackLayout { Spacing = 6, Children = { Theme.FieldLabel(label), content } };

    /// Đẩy nút xuống ngang hàng với ô nhập có nhãn bên cạnh.
    static View BottomAligned(View view)
    {
        view.VerticalOptions = LayoutOptions.End;
        view.Margin = new Thickness(0, 0, 0, 3);
        return view;
    }
}
