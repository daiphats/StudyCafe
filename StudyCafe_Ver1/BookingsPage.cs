namespace StudyCafe_Ver1;

/// <summary>ĐẶT CHỖ: bên trái tạo / đổi lịch, bên phải danh sách lịch theo ngày (check-in, đổi, hủy).</summary>
public class BookingsPage : AppPage
{
    protected override string NavKey => "bookings";

    /// Trang khác gọi sang với sẵn loại chỗ và chỗ cần đặt.
    public static (bool Rooms, int? SpotId)? Preselect { get; set; }

    // Giá trị đang nhập, giữ lại khi trang vẽ lại (đổi ngôn ngữ, sau khi lưu...)
    int? editingId;
    bool rooms;
    int? spotId;
    DateTime day = DateTime.Today;
    TimeSpan start = DefaultStart();
    TimeSpan end = DefaultEnd(DefaultStart());
    string people = "1";
    string phone = "";
    string name = "";
    DateTime listDay = DateTime.Today;

    List<(int Id, string Name, decimal Price, int Capacity)> free = [];
    Picker spotPicker = new();
    Label spotHint = new();
    int searchVersion;
    bool fillingPicker;

    /// Nửa giờ tròn kế tiếp, không vượt quá 23:30.
    static TimeSpan DefaultStart()
    {
        var minutes = Math.Min(((int)DateTime.Now.TimeOfDay.TotalMinutes / 30 + 1) * 30, 23 * 60 + 30);
        return TimeSpan.FromMinutes(minutes);
    }

    /// Một tiếng sau giờ bắt đầu, nhưng vẫn trong ngày.
    static TimeSpan DefaultEnd(TimeSpan from) => TimeSpan.FromMinutes(Math.Min(from.TotalMinutes + 60, 23 * 60 + 59));

    protected override async Task<IEnumerable<View>> BuildBodyAsync()
    {
        Title = L("Bookings", "Đặt chỗ");
        if (Preselect is { } p)
        {
            ResetForm();
            (rooms, spotId) = p;
            Preselect = null;
        }

        var bookings = await Db.BookingsAsync(listDay);
        var form = FormCard();
        await RefreshSpotsAsync();
        return new View[] { Columns((1, form), (2, ListCard(bookings))) };
    }

    void ResetForm()
    {
        editingId = null;
        spotId = null;
        day = DateTime.Today;
        start = DefaultStart();
        end = DefaultEnd(start);
        people = "1";
        phone = name = "";
    }

    // ===== FORM =====
    View FormCard()
    {
        var type = Theme.Segmented(L("Seat", "Chỗ ngồi"), L("Room", "Phòng nhóm"), !rooms,
            async () => { rooms = false; spotId = null; await ReloadAsync(); },
            async () => { rooms = true; spotId = null; await ReloadAsync(); });
        type.HorizontalOptions = LayoutOptions.Start;

        var date = new DatePicker { MinimumDate = DateTime.Today, Date = day < DateTime.Today ? DateTime.Today : day, Format = "dd/MM/yyyy" };
        var from = new TimePicker { Time = start, Format = "HH:mm" };
        var to = new TimePicker { Time = end, Format = "HH:mm" };
        var count = new Entry { Text = people, Keyboard = Keyboard.Numeric, MaxLength = 3 };
        var phoneEntry = new Entry { Text = phone, Keyboard = Keyboard.Telephone, MaxLength = 15 };
        var nameEntry = new Entry { Text = name, MaxLength = 100 };

        spotPicker = new Picker();
        spotHint = Theme.MutedLabel("", 12);

        date.DateSelected += async (s, e) => { day = date.Date ?? DateTime.Today; await RefreshSpotsAsync(); };
        from.PropertyChanged += async (s, e) =>
        {
            if (e.PropertyName != nameof(TimePicker.Time) || (from.Time ?? start) == start) return;
            start = from.Time ?? start;
            await RefreshSpotsAsync();
        };
        to.PropertyChanged += async (s, e) =>
        {
            if (e.PropertyName != nameof(TimePicker.Time) || (to.Time ?? end) == end) return;
            end = to.Time ?? end;
            await RefreshSpotsAsync();
        };
        count.TextChanged += async (s, e) => { people = e.NewTextValue ?? ""; await RefreshSpotsAsync(); };
        phoneEntry.TextChanged += (s, e) => phone = e.NewTextValue ?? "";
        nameEntry.TextChanged += (s, e) => name = e.NewTextValue ?? "";
        spotPicker.SelectedIndexChanged += (s, e) =>
        {
            if (!fillingPicker && spotPicker.SelectedIndex >= 0) spotId = free[spotPicker.SelectedIndex].Id;
        };

        var times = new Grid { ColumnSpacing = 10, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) } };
        times.Add(Theme.Field(L("From", "Từ"), from), 0, 0);
        times.Add(Theme.Field(L("To", "Đến"), to), 1, 0);

        var save = Theme.PrimaryButton(editingId == null ? L("Book", "Đặt chỗ") : L("Save changes", "Lưu thay đổi"));
        save.Clicked += async (s, e) => await SaveAsync(save);
        var buttons = new HorizontalStackLayout { Spacing = 10, Children = { save } };
        if (editingId != null)
        {
            var stop = Theme.OutlineButton(L("Stop editing", "Bỏ đổi lịch"));
            stop.Clicked += async (s, e) => { ResetForm(); await ReloadAsync(); };
            buttons.Add(stop);
        }

        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 12,
            Children =
            {
                CardHeader(editingId == null ? L("New booking", "Đặt chỗ mới") : L("Reschedule booking", "Đổi lịch đặt")),
                type,
                Theme.Field(L("Date", "Ngày"), date),
                times,
                Theme.Field(L("People", "Số người"), count),
                Theme.Field(rooms ? L("Available rooms", "Phòng còn trống") : L("Available seats", "Chỗ còn trống"), spotPicker),
                spotHint,
                Theme.Field(L("Customer phone", "SĐT khách"), phoneEntry),
                Theme.Field(L("Name (new customers only)", "Họ tên (chỉ cần cho khách mới)"), nameEntry),
                buttons
            }
        }, padding: new Thickness(22));
    }

    /// Lọc lại danh sách chỗ trống theo ngày, giờ, số người đang chọn.
    async Task RefreshSpotsAsync()
    {
        int version = ++searchVersion;
        var found = new List<(int Id, string Name, decimal Price, int Capacity)>();
        string hint = "";

        if (!int.TryParse(people, out var n) || n < 1) hint = L("Enter the number of people.", "Nhập số người.");
        else if (end <= start) hint = L("End time must be after start time.", "Giờ kết thúc phải sau giờ bắt đầu.");
        else
        {
            try
            {
                found = await Db.FreeSpotsAsync(rooms, day + start, day + end, n, editingId);
                if (found.Count == 0) hint = L("Nothing is free for this time.", "Không còn chỗ phù hợp trong khung giờ này.");
            }
            catch (Exception ex) { hint = Db.Describe(ex); }
        }
        if (version != searchVersion) return; // người dùng đã đổi tiếp, bỏ kết quả cũ

        free = found;
        fillingPicker = true;
        spotPicker.ItemsSource = free.Select(f => $"{f.Name} · {AppState.Money(f.Price)}{L("/h", "/giờ")}").ToList();
        spotPicker.SelectedIndex = free.FindIndex(f => f.Id == spotId);
        fillingPicker = false;
        spotHint.Text = hint;
        spotHint.IsVisible = hint.Length > 0;
    }

    async Task SaveAsync(Button save)
    {
        if (spotPicker.SelectedIndex < 0 || !int.TryParse(people, out var n))
        {
            await DisplayAlertAsync(L("Not done", "Chưa thực hiện được"), L("Choose a free seat or room.", "Hãy chọn chỗ hoặc phòng còn trống."), "OK");
            return;
        }

        save.IsEnabled = false; // tránh bấm hai lần tạo hai lịch
        var chosen = free[spotPicker.SelectedIndex];
        try
        {
            await Db.SaveBookingAsync(editingId, chosen.Id, phone.Trim(), name.Trim(), day + start, day + end, n);
        }
        catch (Exception ex)
        {
            save.IsEnabled = true; // giữ nguyên form để sửa
            await DisplayAlertAsync(L("Not done", "Chưa thực hiện được"), Db.Describe(ex), "OK");
            return;
        }
        var summary = $"{chosen.Name} · {day:dd/MM} · {start:hh\\:mm}–{end:hh\\:mm}";
        listDay = day;
        ResetForm();
        await ReloadAsync();
        await DisplayAlertAsync(L("Saved", "Đã lưu"), summary, "OK");
    }

    // ===== DANH SÁCH =====
    View ListCard(List<Booking> bookings)
    {
        var date = new DatePicker { Date = listDay, Format = "dd/MM/yyyy" };
        date.DateSelected += async (s, e) => { listDay = date.Date ?? DateTime.Today; await ReloadAsync(); };

        // DatePicker đặt ở dòng riêng: trong cột Auto cạnh tiêu đề nó bị co về rộng 0 trên Windows
        date.HorizontalOptions = LayoutOptions.Start;
        date.WidthRequest = 180;
        var list = new VerticalStackLayout
        {
            Spacing = 10,
            Children = { CardHeader(L("Bookings of the day", "Lịch đặt trong ngày")), Theme.Field(L("Show date", "Xem ngày"), date) }
        };
        foreach (var booking in bookings) list.Add(BookingRow(booking));
        if (bookings.Count == 0) list.Add(Theme.MutedLabel(L("No bookings on this day.", "Ngày này chưa có lịch đặt.")));

        return Theme.CardBox(list, padding: new Thickness(22));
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
        return Theme.CardBox(row, Theme.Bg, radius: 16, padding: new Thickness(14, 10, 10, 10));
    }

    async Task EditAsync(Booking booking)
    {
        editingId = booking.Id;
        rooms = booking.IsRoom;
        spotId = booking.SpotId;
        day = booking.Start.Date < DateTime.Today ? DateTime.Today : booking.Start.Date;
        start = booking.Start.TimeOfDay;
        end = booking.End.TimeOfDay;
        people = booking.People.ToString();
        phone = booking.Phone;
        name = booking.Customer;
        await ReloadAsync();
    }
}
