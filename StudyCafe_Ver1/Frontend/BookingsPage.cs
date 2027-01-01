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
    DateTime? movedFrom; // giờ cũ của lịch đang đổi, khi giờ đó không còn chọn được
    int minutes = 60;    // thời lượng đặt, bội số của 30 phút (UPD1.1 P6)
    string people = "1";
    string phone = "";
    string name = "";
    DateTime listDay = DateTime.Today;

    List<Spot> allSpots = [];
    List<(int Id, string Name, decimal Price, int Capacity)> free = [];
    List<Booking> conflicts = [];                                   // lịch đang chiếm chỗ trong khung giờ đã chọn (UPD1.2 A3)
    List<(TimeSpan Start, int SpotId, string Name)> suggestions = []; // giờ trống gợi ý khi hết chỗ (UPD1.2 A5 P7)
    ContentView formBox = new(), spotsBox = new(), durationBox = new(), suggestBox = new(), listBox = new();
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
        if (day < DateTime.Today) (day, listDay) = (FirstDay(), DateTime.Today);
        await Db.ExpireNoShowsAsync(); // UPD1.1 P1: lịch quá giờ giữ chỗ → không đến

        // UPD1.2 A4: ba truy vấn độc lập chạy song song
        var hoursTask = Db.OpeningHoursAsync();
        var bookingsTask = Db.BookingsAsync(listDay);
        var spotsTask = Db.SpotsAsync();
        await Task.WhenAll(hoursTask, bookingsTask, spotsTask);
        (Open, Close) = hoursTask.Result;
        allSpots = spotsTask.Result;

        if (Preselect is { } p)
        {
            ResetForm();
            (rooms, spotId) = p;
            people = rooms ? "" : "1"; // UPD1.2 A5 P10: đặt phòng thì hỏi số người trước
            Preselect = null;
        }

        formBox = new ContentView();
        listBox = new ContentView { Content = ListCard(bookingsTask.Result) };
        await RenderFormAsync();
        return new View[] { Columns((1.15, formBox), (1.6, listBox)) };
    }

    protected override void ResetState()
    {
        ResetForm();
        listDay = DateTime.Today;
    }

    void ResetForm()
    {
        editingId = null;
        spotId = null;
        day = FirstDay();
        start = default;
        minutes = 60;
        people = rooms ? "" : "1"; // UPD1.2 A5 P10: ghế luôn 1 người, phòng phải nhập số người
        phone = name = "";
    }

    /// UPD1.2 A4: đổi ngày xem lịch chỉ tải lại khung danh sách bên phải, không dựng lại cả trang.
    async Task ShowListAsync()
    {
        try { listBox.Content = ListCard(await Db.BookingsAsync(listDay)); }
        catch (Exception ex) { await Dialogs.AlertAsync(this, L("Not done", "Chưa thực hiện được"), Db.Describe(ex)); }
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

        // Loại chỗ + số người. UPD1.2 A5 P10: ghế chung = 1 người nên không hỏi; phòng thì hỏi số người trước
        var type = Theme.Segmented(L("Seat", "Chỗ ngồi"), L("Room", "Phòng nhóm"), !rooms,
            async () => { rooms = false; spotId = null; people = "1"; await RenderFormAsync(); },
            async () => { rooms = true; spotId = null; people = ""; await RenderFormAsync(); });
        type.HorizontalOptions = LayoutOptions.Start;
        var count = new Entry { Text = people, Keyboard = Keyboard.Numeric, MaxLength = 3, Placeholder = L("e.g. 4", "VD: 4") };
        count.TextChanged += async (s, e) => { people = e.NewTextValue ?? ""; await RefreshSpotsAsync(debounce: true); };
        // UPD1.2 D: nút − / + cho màn hình cảm ứng, gõ số vẫn được
        Button Step(string text, int delta)
        {
            var b = Theme.SmallButton(text, primary: false);
            b.WidthRequest = 44;
            SemanticProperties.SetDescription(b, delta > 0 ? L("One more person", "Thêm 1 người") : L("One less person", "Bớt 1 người"));
            b.Clicked += (s, e) => count.Text = Math.Clamp((int.TryParse(count.Text, out var n) ? n : 0) + delta, 1, 99).ToString();
            return b;
        }
        var peopleField = Theme.Field(L("People", "Số người"), count, new HorizontalStackLayout { Spacing = 8, Children = { Step("−", -1), Step("+", 1) } });
        peopleField.WidthRequest = 230;
        peopleField.HorizontalOptions = LayoutOptions.Start;
        View typeRow = rooms ? new VerticalStackLayout { Spacing = 12, Children = { Labeled(L("Type", "Loại chỗ"), type), peopleField } } // UPD1.2 D: số người xuống dòng riêng vì có thêm nút − / +
                             : Labeled(L("Type", "Loại chỗ"), new HorizontalStackLayout
                               {
                                   Spacing = 12,
                                   Children = { type, BottomAligned(Theme.MutedLabel(L("1 person per seat", "Mỗi chỗ 1 người"), 12.5)) }
                               });

        // UPD1.2 A2: hàng 7 nút ngày (bấm 1 lần chọn được), vẫn giữ ô chọn lịch cho ngày xa hơn
        var days = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        for (int i = 0; i < 7; i++)
        {
            var d = DateTime.Today.AddDays(i);
            var chip = Theme.Chip(DayLabel(d), day == d);
            chip.Margin = new Thickness(0, 0, 6, 6);
            chip.IsEnabled = Slots(d).Count > 0; // hôm nay đã hết giờ nhận đặt thì mờ
            chip.Clicked += async (s, e) => { day = d; await RenderFormAsync(); };
            days.Add(chip);
        }
        var date = new DatePicker { MinimumDate = DateTime.Today, MaximumDate = DateTime.Today.AddDays(Db.MaxAdvanceDays), Date = day, Format = "dd/MM/yyyy" };
        date.DateSelected += async (s, e) => { day = date.Date ?? day; await RenderFormAsync(); };
        var otherDay = Theme.Field(L($"Other day (up to {Db.MaxAdvanceDays} days ahead)", $"Ngày khác (tối đa {Db.MaxAdvanceDays} ngày)"), date);
        otherDay.WidthRequest = 240;
        otherDay.HorizontalOptions = LayoutOptions.Start;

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
        suggestBox = new ContentView(); // tạo mới mỗi lần vẽ form: gắn lại ô cũ vào form mới làm WinUI văng app
        spotHint = Theme.MutedLabel("", 12.5);
        var customer = new CustomerInput(phone, name, optional: false, (p, n) => { phone = p; name = n; });
        // N-02: giờ cũ của lịch đang đổi không còn chọn được thì form nhảy sang giờ khác, phải nói ra
        var moved = Theme.MutedLabel("", 12.5);
        moved.TextColor = Theme.OwnerText;
        moved.IsVisible = editingId != null && movedFrom != null;
        if (moved.IsVisible)
            moved.Text = L($"The booked time {movedFrom:dd/MM HH:mm} can't be chosen any more. Check the new date and time before saving.",
                           $"Giờ đã đặt {movedFrom:dd/MM HH:mm} không còn chọn được. Kiểm tra lại ngày giờ mới trước khi lưu.");

        summary = Theme.BodyLabel("");
        summary.FontFamily = Theme.FontSemiBold;
        save = Theme.PrimaryButton(editingId == null ? L("Book", "Đặt chỗ") : L("Save changes", "Lưu thay đổi"));
        save.IsEnabled = false;
        save.OnSave(async () => await SaveAsync());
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
                typeRow,
                new VerticalStackLayout { Spacing = 6, Children = { Labeled(L("Date", "Ngày"), days), otherDay } },
                Halves(Theme.Field(L("Start time", "Giờ bắt đầu"), startPicker), durationBox),
                moved,
                new VerticalStackLayout
                {
                    Spacing = 10,
                    Children = { Pair(Theme.FieldLabel(rooms ? L("Pick a room", "Chọn phòng") : L("Pick a seat", "Chọn chỗ")), SpotPicker.Legend()), spotsBox, spotHint, suggestBox }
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
        // UPD1.2 A3: mỗi mục ghi cả giờ kết thúc và thời lượng sử dụng
        durationBox.Content = Theme.Field(L("End time · duration", "Giờ kết thúc · thời lượng"), endPicker);
    }

    /// "T2 16/12" (VI) hoặc "Mon 16/12" (EN).
    static string DayLabel(DateTime d)
    {
        var weekday = AppState.IsEnglish ? d.ToString("ddd", AppState.Culture)
            : d.DayOfWeek == DayOfWeek.Sunday ? "CN" : $"T{(int)d.DayOfWeek + 1}";
        return $"{weekday} {d:dd/MM}";
    }

    /// Lọc lại chỗ trống theo ngày, giờ, thời lượng, số người đang chọn.
    /// debounce: chờ 300 ms ngừng gõ (ô số người) rồi mới hỏi database (UPD1.2 A4).
    async Task RefreshSpotsAsync(bool debounce = false)
    {
        int version = ++searchVersion;
        if (debounce)
        {
            await Task.Delay(300);
            if (version != searchVersion) return;
        }
        var found = new List<(int Id, string Name, decimal Price, int Capacity)>();
        var busy = new List<Booking>();
        var tips = new List<(TimeSpan Start, int SpotId, string Name)>();
        string hint = "";
        bool searched = false;

        if (Slots(day).Count == 0) hint = L("No more booking times today, pick another day.", "Hôm nay đã hết giờ nhận đặt, hãy chọn ngày khác.");
        else if (!int.TryParse(people, out var n) || n < 1)
            hint = rooms ? L("Enter the number of people first to see the rooms that fit.", "Nhập số người trước để xem phòng vừa đủ.")
                         : L("Enter the number of people.", "Nhập số người.");
        else if (rooms && allSpots.Where(s => s.IsRoom).Select(s => s.Capacity).DefaultIfEmpty(n).Max() is var largest && n > largest)
            hint = L($"The largest room holds {largest} people. Please split the group.", $"Phòng lớn nhất chứa {largest} người, hãy chia nhóm.");
        else
        {
            try
            {
                var freeTask = Db.FreeSpotsAsync(rooms, day + start, day + End, n, editingId);
                var busyTask = Db.ConflictsAsync(rooms, day + start, day + End, editingId);
                await Task.WhenAll(freeTask, busyTask);
                found = freeTask.Result;
                busy = busyTask.Result;
                searched = true;
                if (found.Count == 0)
                {
                    tips = await SuggestAsync(n);
                    hint = tips.Count > 0
                        ? L("Nothing is free for this time. Free times nearby:", "Giờ này hết chỗ phù hợp. Giờ trống gần đó:")
                        : L("Nothing is free within 3 hours of this time, try another day.", "Trong 3 giờ quanh giờ này đều hết chỗ, hãy thử ngày khác.");
                }
            }
            catch (Exception ex) { hint = Db.Describe(ex); }
        }
        if (version != searchVersion) return; // người dùng đã đổi tiếp, bỏ kết quả cũ

        free = found;
        conflicts = busy;
        suggestions = tips;
        // Chỉ bỏ chỗ đang chọn khi đã tra xong; còn chờ nhập số người thì giữ phòng chọn sẵn từ Dashboard
        if (searched && free.FindIndex(f => f.Id == spotId) < 0) spotId = null;
        // UPD1.1 P4: phòng nhóm chưa chọn thì chọn sẵn phòng nhỏ nhất vừa đủ (FreeSpotsAsync đã xếp theo sức chứa)
        if (rooms && spotId == null && free.Count > 0) spotId = free[0].Id;
        searchHint = hint;
        ShowSpots();
    }

    /// UPD1.2 A5 P7: hết chỗ thì quét các mốc 30 phút trong ±3 giờ quanh giờ đã chọn (giữ nguyên thời lượng),
    /// lấy tối đa 3 gợi ý gần giờ đã chọn nhất. Các mốc được tra song song.
    async Task<List<(TimeSpan Start, int SpotId, string Name)>> SuggestAsync(int n)
    {
        var length = TimeSpan.FromMinutes(minutes);
        var starts = new List<TimeSpan>();
        for (int k = 1; k * Step <= 180; k++)
            foreach (var s in new[] { start + TimeSpan.FromMinutes(k * Step), start - TimeSpan.FromMinutes(k * Step) })
                if (s >= Open && s + length <= Close && day + s >= DateTime.Now) starts.Add(s);

        var results = await Task.WhenAll(starts.Select(s => Db.FreeSpotsAsync(rooms, day + s, day + s + length, n, editingId)));
        return starts.Zip(results)
            .Where(x => x.Second.Count > 0)
            .Take(3)
            .Select(x => (x.First, x.Second[0].Id, x.Second[0].Name)) // phòng: nhỏ nhất vừa đủ đứng đầu
            .ToList();
    }

    /// Dòng chữ dưới tên phòng trên sơ đồ: ai đang giữ phòng trong khung giờ đã chọn, hoặc vì sao không chọn được (UPD1.2 A3).
    string? SpotDetail(Spot spot)
    {
        if (conflicts.FirstOrDefault(c => c.SpotId == spot.Id) is { } b) return $"{b.Customer} · {b.Start:HH:mm}–{b.End:HH:mm}";
        if (int.TryParse(people, out var n) && spot.Capacity < n) return L($"Max {spot.Capacity} people", $"Tối đa {spot.Capacity} người");
        if (spot.Status == SeatStatus.InUse && !free.Any(f => f.Id == spot.Id)) return SpotPicker.NowDetail(spot);
        return null;
    }

    void ShowSpots()
    {
        var shown = allSpots.Where(s => s.IsRoom == rooms).ToList();
        spotsBox.Content = SpotPicker.Build(shown, free.Select(f => f.Id).ToHashSet(), spotId, id => { spotId = id; ShowSpots(); }, SpotDetail);

        var tips = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var (tipStart, tipSpot, tipName) in suggestions)
        {
            var tip = Theme.SmallButton($"{tipName} · {tipStart:hh\\:mm}–{tipStart + TimeSpan.FromMinutes(minutes):hh\\:mm}", primary: false);
            tip.Margin = new Thickness(0, 0, 8, 8);
            tip.Clicked += async (s, e) => { start = tipStart; spotId = tipSpot; await RenderFormAsync(); };
            tips.Add(tip);
        }
        suggestBox.Content = suggestions.Count > 0 ? tips : null;

        int i = free.FindIndex(f => f.Id == spotId);
        save.IsEnabled = i >= 0;

        var hint = searchHint.Length > 0 ? searchHint : RoomAdvice(i);
        spotHint.Text = hint;
        spotHint.IsVisible = hint.Length > 0;
        summary.Text = i < 0
            ? (rooms ? L("Pick a free room above.", "Bấm chọn một phòng trống ở trên.") : L("Pick a free seat on the map above.", "Bấm chọn một chỗ trống trên sơ đồ."))
            : $"{free[i].Name} · {day:dd/MM} · {start:hh\\:mm}–{End:hh\\:mm} ({AppState.Duration(TimeSpan.FromMinutes(minutes))}) · {L("about", "tạm tính")} {AppState.Money(Math.Round(free[i].Price * minutes / 60, MidpointRounding.AwayFromZero))}";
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
            await Dialogs.AlertAsync(this, L("Not done", "Chưa thực hiện được"), Db.Describe(ex));
            await HandleStaffDisabledAsync(ex);
            return;
        }
        var done = summary.Text;
        listDay = day;
        ResetForm();
        NextToast = L("Booking saved: ", "Đã lưu lịch: ") + done; // UPD1.2 D: thông báo tự tắt
        await ReloadAsync();
    }

    async Task EditAsync(Booking booking)
    {
        editingId = booking.Id;
        rooms = booking.IsRoom;
        spotId = booking.SpotId;
        day = booking.Start.Date < DateTime.Today ? DateTime.Today : booking.Start.Date;
        start = booking.Start.TimeOfDay;
        movedFrom = Rules.MovedFrom(booking.Start, day, start, Slots(day));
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
        today.Clicked += async (s, e) => { listDay = DateTime.Today; await ShowListAsync(); };
        var tomorrow = Theme.Chip(L("Tomorrow", "Ngày mai"), listDay == DateTime.Today.AddDays(1));
        tomorrow.Clicked += async (s, e) => { listDay = DateTime.Today.AddDays(1); await ShowListAsync(); };
        var date = new DatePicker { Date = listDay, Format = "dd/MM/yyyy" };
        date.DateSelected += async (s, e) => { listDay = date.Date ?? DateTime.Today; await ShowListAsync(); };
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
            checkIn.OnSave(async () => await ConfirmCheckInAsync(booking.Id, $"{what} · {booking.Customer}"), L("Checking in…", "Đang check-in…"));
            var edit = Theme.SmallButton(L("Reschedule", "Đổi lịch"), primary: false);
            edit.Clicked += async (s, e) => await EditAsync(booking);
            var cancel = Theme.SmallButton(L("Cancel", "Hủy"), primary: false);
            // chỉ bỏ form đang sửa khi lịch đã hủy thật, bấm "Quay lại" thì giữ nguyên
            cancel.OnSave(async () => await ConfirmCancelAsync(booking.Id, $"{what} · {booking.Customer}",
                () => { if (editingId == booking.Id) ResetForm(); }), L("Cancelling…", "Đang hủy…"));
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
