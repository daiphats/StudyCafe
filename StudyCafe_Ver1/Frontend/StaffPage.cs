namespace StudyCafe_Ver1;

/// <summary>
/// NHÂN VIÊN & CA (UPD1.2 C4, chỉ quản lý). Thêm / sửa / ngừng nhân viên, đặt lại PIN, xem giờ chấm công tuần này,
/// phân ca theo tuần (bấm ô ca để bật / tắt). Mọi thao tác ghi đều được SQL kiểm tra quyền chủ quán lần nữa.
/// </summary>
public class StaffPage : AppPage
{
    protected override string NavKey => "staff";

    static int weekOffset;
    StaffRow? editing;      // đang sửa người này
    bool adding;
    string fName = "", fPhone = "", fUser = "", fPass = "";
    bool fOwner, fActive = true;
    StaffRow? pinFor;       // đang đặt PIN cho người này
    string fPin = "";

    protected override async Task<IEnumerable<View>> BuildBodyAsync()
    {
        if (!AppState.InManager) return OwnerOnly();
        var monday = Db.Monday(DateTime.Today).AddDays(7 * weekOffset);
        var staff = Db.StaffAsync();
        var shifts = Db.ShiftTypesAsync();
        var assigned = Db.ShiftAssignmentsAsync(monday);
        await Task.WhenAll(staff, shifts, assigned);

        var views = new List<View> { StaffCard(staff.Result) };
        if (adding || editing != null) views.Add(FormCard(shifts.Result));
        if (pinFor != null) views.Add(PinCard(pinFor));
        views.Add(ShiftCard(staff.Result.Where(s => s.Active).ToList(), shifts.Result, assigned.Result, monday));
        return views;
    }

    View StaffCard(List<StaffRow> staff)
    {
        var add = Theme.SmallButton(L("+ New staff", "+ Thêm nhân viên"), primary: true);
        add.Clicked += async (s, e) =>
        {
            (adding, editing, fName, fPhone, fUser, fPass, fOwner, fActive) = (true, null, "", "", "", "", false, true);
            pinFor = null;
            await ReloadAsync();
        };

        var list = new VerticalStackLayout { Spacing = 0 };
        list.Add(Columns((0.5, Cell(L("ID", "Mã"), true)), (1.6, Cell(L("Name", "Họ tên"), true)), (1.2, Cell(L("Username", "Tên đăng nhập"), true)),
                         (1, Cell(L("Role", "Vai trò"), true)), (1, Cell(L("Status", "Trạng thái"), true)), (0.7, Cell("PIN", true)),
                         (1.1, Cell(L("This week", "Giờ tuần này"), true)), (2, Cell(""))));
        foreach (var s in staff)
        {
            var edit = Theme.SmallButton(L("Edit", "Sửa"), primary: false);
            edit.Clicked += async (o, e) =>
            {
                (adding, editing, fName, fPhone, fUser, fPass, fOwner, fActive) = (false, s, s.Name, s.Phone ?? "", s.Username, "", s.IsOwner, s.Active);
                pinFor = null;
                await ReloadAsync();
            };
            var pin = Theme.SmallButton(L("Set PIN", "Đặt PIN"), primary: false);
            pin.Clicked += async (o, e) => { (adding, editing, pinFor, fPin) = (false, null, s, ""); await ReloadAsync(); };
            var buttons = new HorizontalStackLayout { Spacing = 6, HorizontalOptions = LayoutOptions.End, Children = { edit, pin } };

            var row = Columns((0.5, Cell(s.Id.ToString())), (1.6, Cell(s.Name, true)), (1.2, Cell(s.Username)),
                              (1, Cell(s.IsOwner ? L("Manager", "Quản lý") : L("Staff", "Nhân viên"))),
                              (1, Cell(s.Active ? L("Working", "Đang làm") : L("Left", "Đã nghỉ"))),
                              (0.7, Cell(s.HasPin ? L("Yes", "Có") : L("No", "Chưa"))),
                              (1.1, Cell(AppState.Duration(TimeSpan.FromHours(s.WeekHours))
                                         + (s.OpenSince < DateTime.Today ? L("\nno clock-out", "\nquên tan ca") : ""))), (2, buttons));
            row.Padding = new Thickness(0, 8);
            if (!s.Active) row.Opacity = 0.6;
            list.Add(Divider());
            list.Add(row);
        }
        return Theme.CardBox(new VerticalStackLayout { Spacing = 14, Children = { CardHeader(L("Staff", "Nhân viên"), add), list } });
    }

    View FormCard(List<ShiftType> shifts)
    {
        Entry Box(string text, string placeholder, Action<string> set, bool password = false, Keyboard? keyboard = null)
        {
            var e = new Entry { Text = text, Placeholder = placeholder, IsPassword = password, MaxLength = 100, Keyboard = keyboard ?? Keyboard.Default };
            e.TextChanged += (s, a) => set(a.NewTextValue ?? "");
            return e;
        }
        var role = Theme.ChipRow(2);
        foreach (var (owner, text) in new[] { (false, L("Staff", "Nhân viên")), (true, L("Manager", "Quản lý")) })
        {
            var chip = Theme.Chip(text, fOwner == owner);
            chip.Clicked += async (s, e) => { fOwner = owner; await ReloadAsync(); };
            Theme.Place(role, chip);
        }
        var status = Theme.ChipRow(2);
        foreach (var (active, text) in new[] { (true, L("Working", "Đang làm")), (false, L("Left (can't log in)", "Đã nghỉ (không đăng nhập được)")) })
        {
            var chip = Theme.Chip(text, fActive == active);
            chip.Clicked += async (s, e) => { fActive = active; await ReloadAsync(); };
            Theme.Place(status, chip);
        }

        var save = Theme.PrimaryButton(L("Save", "Lưu"));
        save.OnSave(async () =>
        {
            if (adding && fPass.Length < 6)
            {
                await DisplayAlertAsync(L("Not saved", "Chưa lưu"), L("A new staff member needs a password of at least 6 characters.",
                                                                     "Nhân viên mới cần mật khẩu ít nhất 6 ký tự."), "OK");
                return;
            }
            if (await TryAsync(() => Db.SaveStaffAsync(editing?.Id, fName.Trim(), fPhone.Trim(), fUser.Trim(), fPass, fOwner, fActive)))
            {
                (adding, editing) = (false, null);
                await ReloadAsync();
            }
        });
        var cancel = Theme.OutlineButton(L("Cancel", "Hủy"));
        cancel.Clicked += async (s, e) => { (adding, editing) = (false, null); await ReloadAsync(); };

        var title = adding ? L("New staff", "Thêm nhân viên") : L($"Edit {editing!.Name}", $"Sửa {editing!.Name}");
        var form = new VerticalStackLayout
        {
            Spacing = 14,
            Children =
            {
                CardHeader(title),
                Columns((1, Theme.Field(L("Name", "Họ tên"), Box(fName, L("e.g. Tran Kiet", "VD: Trần Kiệt"), v => fName = v))),
                        (1, Theme.Field(L("Phone (optional)", "SĐT (không bắt buộc)"), Box(fPhone, "0901234567", v => fPhone = v, keyboard: Keyboard.Telephone)))),
                Columns((1, Theme.Field(L("Username", "Tên đăng nhập"), Box(fUser, L("e.g. kiet", "VD: kiet"), v => fUser = v))),
                        (1, Theme.Field(adding ? L("Password", "Mật khẩu") : L("New password (empty = keep)", "Mật khẩu mới (để trống = giữ)"),
                                        Box(fPass, "••••••", v => fPass = v, password: true)))),
                Columns((1, new VerticalStackLayout { Spacing = 6, Children = { Theme.FieldLabel(L("Role", "Vai trò")), role } }),
                        (1, new VerticalStackLayout { Spacing = 6, Children = { Theme.FieldLabel(L("Status", "Trạng thái")), status } })),
                new HorizontalStackLayout { Spacing = 10, Children = { save, cancel } }
            }
        };
        if (editing?.OpenSince is { } since) form.Add(ClockOutRow(editing, since, shifts));
        return Theme.CardBox(form, Theme.Soft);
    }

    /// Người này còn lượt chấm công chưa tan ca: quản lý chọn giờ ra (cùng ngày với giờ vào) rồi chốt.
    View ClockOutRow(StaffRow s, DateTime since, List<ShiftType> shifts)
    {
        var closing = shifts.Count > 0 ? shifts.Max(x => x.End) : TimeSpan.FromHours(23);
        var outAt = new TimePicker { Format = "HH:mm", Time = since.Date == DateTime.Today ? DateTime.Now.TimeOfDay : closing };
        var close = Theme.SmallButton(L("Save clock-out", "Chốt giờ ra"), primary: false);
        close.OnSave(async () =>
        {
            if (await TryAsync(() => Db.CloseAttendanceAsync(s.Id, since.Date + (outAt.Time ?? closing))))
            {
                editing = null;
                await ReloadAsync();
            }
        });
        var field = Theme.Field(L($"Clocked in {since:HH:mm dd/MM}, not out yet. Left at", $"Vào ca {since:HH:mm dd/MM}, chưa tan ca. Giờ ra"), outAt, close);
        field.HorizontalOptions = LayoutOptions.Start;
        field.WidthRequest = 440; // đủ chỗ cho ô chọn giờ và nút
        return field;
    }

    /// Đặt PIN trong trang thay vì hộp hỏi của hệ thống: hộp đó không che được chữ số đang gõ.
    View PinCard(StaffRow s)
    {
        var pin = new Entry { Text = fPin, Placeholder = "••••", IsPassword = true, MaxLength = 6, Keyboard = Keyboard.Numeric };
        pin.TextChanged += (o, e) => fPin = e.NewTextValue ?? "";
        pin.Loaded += (o, e) => pin.Focus();
        var save = Theme.PrimaryButton(L("Save", "Lưu"));
        save.OnSave(async () =>
        {
            if (fPin.Length is < 4 or > 6 || !fPin.All(char.IsDigit))
            {
                await DisplayAlertAsync(L("Not saved", "Chưa lưu"), L("PIN has 4 to 6 digits.", "PIN gồm 4 đến 6 chữ số."), "OK");
                return;
            }
            if (await TryAsync(() => Db.SetPinAsync(s.Id, fPin), L($"New PIN saved for {s.Name}", $"Đã đặt PIN mới cho {s.Name}")))
            {
                (pinFor, fPin) = (null, "");
                await ReloadAsync();
            }
        });
        var cancel = Theme.OutlineButton(L("Cancel", "Hủy"));
        cancel.Clicked += async (o, e) => { (pinFor, fPin) = (null, ""); await ReloadAsync(); };
        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 14,
            Children =
            {
                CardHeader(L($"Set PIN for {s.Name}", $"Đặt PIN cho {s.Name}")),
                Theme.Field(L("New PIN (4–6 digits, also unlocks a locked PIN)", "PIN mới (4–6 chữ số, cũng mở khóa nếu đang bị khóa)"), pin),
                new HorizontalStackLayout { Spacing = 10, Children = { save, cancel } }
            }
        }, Theme.Soft);
    }

    View ShiftCard(List<StaffRow> staff, List<ShiftType> shifts, List<ShiftAssignment> assigned, DateTime monday)
    {
        var prev = Theme.SmallButton("◀", primary: false);
        prev.Clicked += async (s, e) => { weekOffset--; await ReloadAsync(); };
        var next = Theme.SmallButton("▶", primary: false);
        next.Clicked += async (s, e) => { weekOffset++; await ReloadAsync(); };
        var range = Cell($"{monday:dd/MM} – {monday.AddDays(6):dd/MM/yyyy}", true);
        var nav = new HorizontalStackLayout { Spacing = 8, Children = { prev, range, next } };

        var grid = new Grid { ColumnSpacing = 8, RowSpacing = 10 };
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1.3, GridUnitType.Star)));
        for (int d = 0; d < 7; d++) grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        for (int d = 0; d < 7; d++)
        {
            var day = monday.AddDays(d);
            grid.Add(Cell(day.ToString("ddd dd/MM", AppState.Culture), day == DateTime.Today), d + 1, 0);
        }
        for (int i = 0; i < staff.Count; i++)
        {
            var person = staff[i];
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            grid.Add(Cell(person.Name, true), 0, i + 1);
            for (int d = 0; d < 7; d++)
            {
                var day = monday.AddDays(d);
                var cell = new VerticalStackLayout { Spacing = 4 };
                foreach (var shift in shifts)
                {
                    bool on = assigned.Any(a => a.StaffId == person.Id && a.ShiftId == shift.Id && a.Day == day);
                    var b = Theme.SmallButton(shift.Name.Replace("Ca ", ""), primary: on);
                    if (!on) { b.BorderColor = Theme.BarLight; b.BorderWidth = 1; }
                    ToolTipProperties.SetText(b, $"{person.Name} · {shift.Name} {shift.Start:hh\\:mm}–{shift.End:hh\\:mm} · {day:dd/MM}");
                    b.OnSave(async () => await TryAsync(() => Db.SetShiftAsync(person.Id, shift.Id, day, !on)));
                    cell.Add(b);
                }
                grid.Add(cell, d + 1, i + 1);
            }
        }

        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 14,
            Children =
            {
                CardHeader(L("Weekly shifts", "Phân ca theo tuần"), nav),
                Theme.MutedLabel(L("Tap a shift to assign or remove it. Green = assigned.", "Bấm vào ca để phân hoặc bỏ. Màu xanh = đã phân."), 12.5),
                grid
            }
        });
    }
}
