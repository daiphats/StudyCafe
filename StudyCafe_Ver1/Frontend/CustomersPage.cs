namespace StudyCafe_Ver1;

/// <summary>
/// KHÁCH HÀNG (UPD1.2 C3). Tìm theo tên (không cần gõ dấu) hoặc SĐT, thêm khách, sửa tên.
/// Bấm một khách: số lần ghé + tổng tiền, gói đang có, lịch đặt sắp tới, 10 lần ghé gần nhất, nút Bán gói.
/// </summary>
public class CustomersPage : AppPage
{
    protected override string NavKey => "customers";

    /// Dashboard "Thêm khách" mở trang với form thêm khách bật sẵn.
    public static bool StartAdding;

    static string search = "";
    static int? selectedId;
    static string selectedPhone = "";
    bool adding;
    string newName = "", newPhone = "";
    ContentView listBox = new();
    int searchVersion;

    protected override async Task<IEnumerable<View>> BuildBodyAsync()
    {
        if (StartAdding) { adding = true; StartAdding = false; }
        listBox = new ContentView(); // vẽ lại trang luôn tạo khung mới (không gắn lại view cũ, tránh lỗi WinUI)
        var rows = await Db.CustomersAsync(search);
        ShowList(rows);

        CustomerRow? selected = null;
        List<PlanRegistration> plans = [];
        List<Visit> visits = [];
        List<Booking> bookings = [];
        if (selectedId is { } id)
        {
            selected = rows.FirstOrDefault(r => r.Id == id) ?? (await Db.CustomersAsync(selectedPhone)).FirstOrDefault(r => r.Id == id);
            if (selected != null)
            {
                var p = Db.CustomerPlansAsync(id);
                var v = Db.CustomerVisitsAsync(id);
                var b = Db.CustomerBookingsAsync(id);
                await Task.WhenAll(p, v, b);
                (plans, visits, bookings) = (p.Result, v.Result, b.Result);
            }
        }
        return new View[] { Columns((1.4, ListCard()), (1, selected == null ? EmptyDetail() : DetailCard(selected, plans, visits, bookings))) };
    }

    protected override void ResetState()
    {
        (adding, newName, newPhone) = (false, "", "");
    }

    // ===== DANH SÁCH =====
    View ListCard()
    {
        var add = Theme.SmallButton(adding ? L("Close form", "Đóng form") : L("+ New customer", "+ Thêm khách"), primary: !adding);
        add.Clicked += async (s, e) => { adding = !adding; await ReloadAsync(); };

        var box = new Entry { Text = search, Placeholder = L("Search by name or phone", "Tìm theo tên hoặc số điện thoại"), MaxLength = 50 };
        box.TextChanged += async (s, e) =>
        {
            search = e.NewTextValue ?? "";
            int version = ++searchVersion;
            await Task.Delay(250); // chờ ngừng gõ rồi mới hỏi database
            if (version != searchVersion) return;
            try
            {
                var rows = await Db.CustomersAsync(search);
                if (version == searchVersion) ShowList(rows); // kết quả cũ về muộn thì bỏ
            }
            catch (Exception ex) { listBox.Content = Theme.BodyLabel(Db.Describe(ex)); }
        };

        var root = new VerticalStackLayout { Spacing = 14, Children = { CardHeader(L("Customers", "Khách hàng"), add) } };
        if (adding) root.Add(AddForm());
        root.Add(Theme.Field(L("Search", "Tìm khách"), box, Theme.Icon(Theme.Icons.Search, Theme.MutedColor, 16)));
        root.Add(listBox);
        return Theme.CardBox(root);
    }

    View AddForm()
    {
        var name = new Entry { Text = newName, Placeholder = L("e.g. Nguyen Van An", "VD: Nguyễn Văn An"), MaxLength = 100 };
        var phone = new Entry { Text = newPhone, Placeholder = L("e.g. 0901234567", "VD: 0901234567"), Keyboard = Keyboard.Telephone, MaxLength = 15 };
        name.TextChanged += (s, e) => newName = e.NewTextValue ?? "";
        phone.TextChanged += (s, e) => newPhone = e.NewTextValue ?? "";
        var save = Theme.PrimaryButton(L("Add customer", "Thêm khách"));
        save.OnSave(async () =>
        {
            int id = 0;
            await TryAsync(async () => id = await Db.AddCustomerAsync(newPhone.Trim(), newName.Trim()),
                           onSaved: () => { if (id > 0) (selectedId, selectedPhone, adding, newName, newPhone) = (id, newPhone.Trim(), false, "", ""); });
        });
        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 10,
            Children = { Columns((1, Theme.Field(L("Name", "Họ tên"), name)), (1, Theme.Field(L("Phone", "Số điện thoại"), phone))), save }
        }, Theme.Soft, 20, new Thickness(16));
    }

    void ShowList(List<CustomerRow> rows)
    {
        var list = new VerticalStackLayout { Spacing = 0 };
        list.Add(Columns((2, Cell(L("Name", "Họ tên"), true)), (1.4, Cell(L("Phone", "SĐT"), true)), (0.8, Cell(L("Visits", "Lần ghé"), true)),
                         (1.3, Cell(L("Spent", "Đã chi"), true)), (1.4, Cell(L("Plan", "Gói"), true))));
        foreach (var c in rows)
        {
            var row = Columns((2, Cell(c.Name)), (1.4, Cell(c.Phone)), (0.8, Cell(c.Visits.ToString())),
                              (1.3, Cell(AppState.Money(c.Spent))), (1.4, Cell(c.ActivePlan ?? "—")));
            row.Padding = new Thickness(8, 10);
            if (c.Id == selectedId) row.BackgroundColor = Theme.Soft;
            Theme.OnTap(row, async () => { (selectedId, selectedPhone) = (c.Id, c.Phone); await ReloadAsync(); });
            list.Add(Divider());
            list.Add(row);
        }
        if (rows.Count == 0) list.Add(Theme.EmptyState(L("No customer found. Try the phone number, or press Add customer.", "Không tìm thấy khách nào. Thử tìm bằng SĐT, hoặc bấm Thêm khách."), 13));
        if (rows.Count == 50) list.Add(Theme.MutedLabel(L("Showing the first 50. Type more to narrow down.", "Đang hiện 50 khách đầu. Gõ thêm để lọc."), 12));
        listBox.Content = list;
    }

    // ===== CHI TIẾT =====
    static View EmptyDetail() =>
        Theme.CardBox(Theme.MutedLabel(L("Pick a customer to see visits, plans and bookings.", "Chọn một khách để xem lần ghé, gói và lịch đặt.")));

    View DetailCard(CustomerRow c, List<PlanRegistration> plans, List<Visit> visits, List<Booking> bookings)
    {
        var root = new VerticalStackLayout { Spacing = 12 };
        var sell = Theme.SmallButton(L("Sell plan", "Bán gói"), primary: true);
        sell.Clicked += async (s, e) => await Navigation.PushModalAsync(new SellPlanPage(c.Phone, c.Name, ReloadAsync));
        root.Add(CardHeader(c.Name, sell));
        root.Add(Theme.MutedLabel($"{c.Phone} · {c.Visits} {L("visits", "lần ghé")} · {L("spent", "đã chi")} {AppState.Money(c.Spent)}"));

        // Sửa tên
        string name = c.Name;
        var nameEntry = new Entry { Text = c.Name, MaxLength = 100 };
        nameEntry.TextChanged += (s, e) => name = e.NewTextValue ?? "";
        var rename = Theme.SmallButton(L("Save name", "Lưu tên"), primary: false);
        rename.VerticalOptions = LayoutOptions.End;
        rename.OnSave(async () => await TryAsync(() => Db.RenameCustomerAsync(c.Id, name.Trim())));
        var renameRow = new Grid { ColumnSpacing = 10, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        renameRow.Add(Theme.Field(L("Name", "Họ tên"), nameEntry), 0, 0);
        renameRow.Add(rename, 1, 0);
        root.Add(renameRow);

        root.Add(Divider());
        root.Add(Theme.FieldLabel(L("Plans", "Gói thành viên")));
        if (plans.Count == 0) root.Add(Theme.EmptyState(L("No plan yet. Press Sell plan to add one.", "Chưa mua gói nào. Bấm Bán gói để thêm."), 12.5));
        foreach (var p in plans)
        {
            var left = p.HoursLeft is { } h ? L($"{h:0.#}h left", $"còn {h:0.#} giờ") : L("day pass", "theo ngày");
            var text = $"{p.Plan} · {left} · {p.Start:dd/MM} – {p.End:dd/MM/yyyy}";
            var badge = p.Active ? Theme.Badge(L("Active", "Còn hạn"), Theme.Soft, Theme.Text) : Theme.Badge(L("Ended", "Hết"), Theme.Bg, Theme.MutedColor);
            badge.VerticalOptions = LayoutOptions.Center;
            root.Add(new HorizontalStackLayout { Spacing = 8, Children = { badge, Cell(text) } });
        }

        root.Add(Divider());
        root.Add(Theme.FieldLabel(L("Upcoming bookings", "Lịch đặt sắp tới")));
        if (bookings.Count == 0) root.Add(Theme.EmptyState(L("No upcoming booking.", "Không có lịch đặt nào sắp tới."), 12.5));
        foreach (var b in bookings)
            root.Add(Cell($"{b.Start.ToString("ddd dd/MM HH:mm", AppState.Culture)}–{b.End:HH:mm} · {b.SpotName} · {b.People} {L("people", "người")}"));

        root.Add(Divider());
        root.Add(Theme.FieldLabel(L("Last 10 visits", "10 lần ghé gần nhất")));
        if (visits.Count == 0) root.Add(Theme.EmptyState(L("No visit yet.", "Chưa ghé lần nào."), 12.5));
        foreach (var v in visits)
            root.Add(Columns((2, Cell($"{v.CheckIn:dd/MM/yyyy HH:mm} · {v.Spot}")), (1, Cell(AppState.Money(v.Total)))));

        return Theme.CardBox(root);
    }
}
