namespace StudyCafe_Ver1;

/// <summary>
/// THÔNG TIN CỦA TÔI (UPD1.2 C2). Mở từ form đăng nhập hoặc màn hình khóa, nhập Mã NV + PIN (cùng bộ đếm sai PIN với màn hình khóa).
/// Xem: tên, vai trò, ca tuần này, tổng giờ làm tuần / tháng, 10 lượt chấm công gần nhất. Có nút Vào ca / Tan ca,
/// không có nút thao tác quán. Đóng là quay lại màn hình trước, không đăng nhập vào quán.
/// </summary>
public class MyInfoPage : ContentPage
{
    static string L(string en, string vi) => AppState.L(en, vi);

    readonly ContentView body = new();
    string idText = "";
    string pinText = "";
    int? staffId;
    bool busy;

    public MyInfoPage()
    {
        BackgroundColor = Theme.Bg;
        Content = new ScrollView { Content = new Grid { Padding = new Thickness(20), Children = { body } } };
        RenderLogin(null);
    }

    void RenderLogin(string? error)
    {
        var id = new Entry { Text = idText, Keyboard = Keyboard.Numeric, MaxLength = 6, Placeholder = L("e.g. 2", "VD: 2") };
        var pin = new Entry { Text = "", Keyboard = Keyboard.Numeric, MaxLength = 6, IsPassword = true, Placeholder = "••••" };
        id.TextChanged += (s, e) => idText = e.NewTextValue ?? "";
        pin.TextChanged += (s, e) => pinText = e.NewTextValue ?? "";
        var view = Theme.PrimaryButton(L("View my info", "Xem thông tin"));
        view.Clicked += async (s, e) => await OpenAsync();
        id.Completed += (s, e) => pin.Focus();
        pin.Completed += async (s, e) => await OpenAsync();

        var root = new VerticalStackLayout
        {
            Spacing = 14,
            Children =
            {
                Theme.HeadingLabel(L("My info", "Thông tin của tôi")),
                Theme.MutedLabel(L("Staff ID is on your staff card; ask the manager if you don't know it.",
                                   "Mã NV ghi trên thẻ nhân viên; chưa biết thì hỏi quản lý.")),
                Theme.Field(L("Staff ID", "Mã nhân viên"), id),
                Theme.Field("PIN", pin),
            }
        };
        if (error != null)
        {
            var warn = Theme.BodyLabel(error, 13.5);
            warn.TextColor = Theme.OwnerText;
            root.Add(warn);
        }
        root.Add(view);
        root.Add(CloseButton());
        Show(root);
    }

    async Task OpenAsync()
    {
        if (busy) return;
        if (!int.TryParse(idText.Trim(), out int id) || pinText.Length < 4)
        {
            RenderLogin(L("Enter your staff ID and a 4–6 digit PIN.", "Nhập mã nhân viên và PIN 4–6 chữ số."));
            return;
        }
        busy = true;
        string? error = null;
        try
        {
            if (await Db.CheckPinAsync(id, pinText) == null)
                error = L("Wrong staff ID or PIN. 5 wrong tries in a row lock it for 1 minute.",
                          "Sai mã nhân viên hoặc PIN. Sai 5 lần liên tiếp sẽ bị khóa 1 phút.");
            else staffId = id;
        }
        catch (Exception ex) { error = Db.Describe(ex); }
        busy = false;
        pinText = "";
        if (error != null) RenderLogin(error);
        else await LoadAsync();
    }

    async Task LoadAsync()
    {
        if (staffId is not { } id) return;
        try { RenderInfo(await Db.MyInfoAsync(id)); }
        catch (Exception ex) { Show(new VerticalStackLayout { Spacing = 14, Children = { Theme.BodyLabel(Db.Describe(ex)), CloseButton() } }); }
    }

    void RenderInfo(MyInfo me)
    {
        var root = new VerticalStackLayout { Spacing = 14 };
        root.Add(Theme.HeadingLabel(me.Name));
        root.Add(Theme.MutedLabel($"{L("Staff ID", "Mã NV")} {me.Id} · {(me.IsOwner ? L("Manager", "Quản lý") : L("Staff", "Nhân viên"))}"));

        // Vào ca / Tan ca
        var clock = me.OnShift ? Theme.OutlineButton(L("Clock out", "Tan ca")) : Theme.PrimaryButton(L("Clock in", "Vào ca"));
        clock.OnSave(async () =>
        {
            if (busy) return;
            busy = true;
            try
            {
                if (me.OnShift) await Db.ClockOutAsync(me.Id);
                else await Db.ClockInAsync(me.Id);
            }
            catch (Exception ex) { await Dialogs.AlertAsync(this, L("Not done", "Chưa thực hiện được"), Db.Describe(ex)); }
            busy = false;
            await LoadAsync();
        });
        var status = Theme.Badge(me.OnShift ? L($"On shift since {me.Recent[0].In:HH:mm}", $"Đang trong ca từ {me.Recent[0].In:HH:mm}")
                                            : L("Not on shift", "Chưa vào ca"),
                                 me.OnShift ? Theme.Soft : Theme.Warn, Theme.Text);
        status.VerticalOptions = LayoutOptions.Center;
        root.Add(new HorizontalStackLayout { Spacing = 12, Children = { clock, status } });

        // Giờ làm
        var hours = new Grid { ColumnSpacing = 12, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) } };
        hours.Add(Stat(L("Hours this week", "Giờ làm tuần này"), Hours(me.WeekHours)), 0, 0);
        hours.Add(Stat(L("Hours this month", "Giờ làm tháng này"), Hours(me.MonthHours)), 1, 0);
        root.Add(hours);

        // Ca tuần này
        root.Add(Theme.FieldLabel(L("My shifts this week", "Ca của tôi tuần này")));
        if (me.Shifts.Count == 0) root.Add(Theme.EmptyState(L("No shifts assigned this week.", "Tuần này chưa được phân ca."), 12.5));
        foreach (var (day, shift) in me.Shifts)
            root.Add(Row(day.ToString("ddd dd/MM", AppState.Culture), $"{shift.Name} · {shift.Start:hh\\:mm}–{shift.End:hh\\:mm}",
                         day == DateTime.Today));

        // 10 lượt chấm công gần nhất
        root.Add(Theme.FieldLabel(L("Last 10 clock-ins", "10 lượt chấm công gần nhất")));
        if (me.Recent.Count == 0) root.Add(Theme.EmptyState(L("No records yet.", "Chưa có lượt nào."), 12.5));
        foreach (var a in me.Recent)
            root.Add(Row(a.In.ToString("ddd dd/MM", AppState.Culture),
                         $"{a.In:HH:mm} – {(a.Out is { } o ? o.ToString("HH:mm") : L("now", "đang làm"))} · {Hours(a.Hours)}", a.Out == null));

        root.Add(CloseButton());
        Show(root);
    }

    static string Hours(double h) => AppState.Duration(TimeSpan.FromHours(h));

    static View Stat(string label, string value) => Theme.CardBox(new VerticalStackLayout
    {
        Spacing = 4,
        Children = { Theme.MutedLabel(label, 12.5), new Label { Text = value, FontFamily = Theme.FontBold, FontSize = 20, TextColor = Theme.Text } }
    }, Theme.Bg, 16, new Thickness(14));

    static View Row(string left, string right, bool bold)
    {
        var grid = new Grid { ColumnSpacing = 10, ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) } };
        var l = Theme.BodyLabel(left, 13.5);
        var r = Theme.BodyLabel(right, 13.5);
        r.HorizontalTextAlignment = TextAlignment.End;
        if (bold) l.FontFamily = r.FontFamily = Theme.FontSemiBold;
        grid.Add(l, 0, 0);
        grid.Add(r, 1, 0);
        return grid;
    }

    Button CloseButton()
    {
        var close = Theme.OutlineButton(L("Close", "Đóng"));
        close.Clicked += async (s, e) => { if (!busy) await Navigation.PopModalAsync(false); };
        return close;
    }

    void Show(View content)
    {
        var card = Theme.CardBox(content, padding: new Thickness(28));
        card.MaximumWidthRequest = 520;
        card.VerticalOptions = LayoutOptions.Center;
        body.Content = card;
    }
}
