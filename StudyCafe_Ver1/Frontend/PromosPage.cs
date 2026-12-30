namespace StudyCafe_Ver1;

/// <summary>
/// GÓI & KHUYẾN MÃI (UPD1.2 C5, chỉ quản lý). Xem các gói đang bán (bán gói làm ở quầy), thêm / sửa / bật / tắt khuyến mãi.
/// Khi xem và chốt hóa đơn, database tự chọn MỘT khuyến mãi hợp lệ giảm nhiều nhất (không cộng dồn, xem fn_khuyenmai);
/// khách dùng voucher (VoucherAdmin.cs) thì voucher thay cho khuyến mãi.
/// </summary>
public partial class PromosPage : AppPage
{
    protected override string NavKey => "promos";

    Promo? form;   // null = không mở form; Id = 0 = khuyến mãi mới
    string fName = "", fValue = "", fMin = "";

    protected override void ResetState()
    {
        (form, vOpen, vShown) = (null, false, null);
    }

    protected override async Task<IEnumerable<View>> BuildBodyAsync()
    {
        if (!AppState.InManager) return OwnerOnly();
        var plans = Db.PlansAsync();
        var promos = Db.PromosAsync();
        var batches = Db.VoucherBatchesAsync();
        await Task.WhenAll(plans, promos, batches);
        var views = new List<View> { PlansCard(plans.Result), VoucherCard(batches.Result), PromoListCard(promos.Result) };
        if (form != null) views.Add(FormCard());
        return views;
    }

    View PlansCard(List<Plan> plans)
    {
        var list = new VerticalStackLayout { Spacing = 0 };
        foreach (var p in plans)
        {
            list.Add(Divider());
            var row = Columns((2, Cell(p.Name, true)),
                              (2, Cell(p.Hours is { } h ? L($"{h} hours", $"{h} giờ") : L("Unlimited seat time", "Ngồi không giới hạn"))),
                              (1.5, Cell(L($"valid {p.Days} days", $"dùng trong {p.Days} ngày"))), (1, Cell(AppState.Money(p.Price))));
            row.Padding = new Thickness(0, 8);
            list.Add(row);
        }
        return Theme.CardBox(new VerticalStackLayout { Spacing = 12, Children = { CardHeader(L("Membership plans", "Gói thành viên")), list } });
    }

    static string Describe(Promo p)
    {
        var value = p.Kind == "PhanTram" ? $"{p.Value:0}%" : AppState.Money(p.Value);
        var on = p.AppliesTo switch { "Mon" => L("items", "tiền món"), "Cho" => L("seat time", "tiền chỗ"), _ => L("whole bill", "cả hóa đơn") };
        var parts = new List<string> { L($"−{value} on {on}", $"giảm {value} {on}") };
        if (p.From is { } f && p.To is { } t) parts.Add($"{f:hh\\:mm}–{t:hh\\:mm}");
        if (p.MinOrder > 0) parts.Add(L($"bill from {AppState.Money(p.MinOrder)}", $"hóa đơn từ {AppState.Money(p.MinOrder)}"));
        if (p.MembersOnly) parts.Add(L("members only", "chỉ thành viên"));
        return string.Join(" · ", parts);
    }

    View PromoListCard(List<Promo> promos)
    {
        var add = Theme.SmallButton(L("+ New promotion", "+ Thêm khuyến mãi"), primary: true);
        add.Clicked += async (s, e) =>
        {
            form = new Promo(0, "", "PhanTram", 10, "TongHD", false, null, null, DateTime.Today, DateTime.Today.AddMonths(1), 0, true);
            (fName, fValue, fMin) = ("", "10", "0");
            await ReloadAsync();
        };

        var list = new VerticalStackLayout { Spacing = 0 };
        foreach (var p in promos)
        {
            var toggle = Theme.SmallButton(p.Enabled ? L("Turn off", "Tắt") : L("Turn on", "Bật"), primary: !p.Enabled);
            toggle.OnSave(async () => await TryAsync(() => Db.SavePromoAsync(p with { Enabled = !p.Enabled })));
            var edit = Theme.SmallButton(L("Edit", "Sửa"), primary: false);
            edit.Clicked += async (s, e) =>
            {
                form = p;
                (fName, fValue, fMin) = (p.Name, p.Value.ToString("0"), p.MinOrder.ToString("0"));
                await ReloadAsync();
            };
            bool expired = p.EndDate < DateTime.Today;
            var badge = !p.Enabled ? Theme.Badge(L("Off", "Đang tắt"), Theme.Bg, Theme.MutedColor)
                      : expired ? Theme.Badge(L("Expired", "Hết hạn"), Theme.Warn, Theme.OwnerText)
                      : p.StartDate > DateTime.Today ? Theme.Badge(L("Upcoming", "Chưa tới ngày"), Theme.Reserved, Theme.Text)
                      : Theme.Badge(L("On", "Đang bật"), Theme.Soft, Theme.Text);
            badge.VerticalOptions = LayoutOptions.Center;
            var info = new VerticalStackLayout { Spacing = 2, Children = { Cell(p.Name, true), Theme.MutedLabel(Describe(p), 12.5) } };
            var row = Columns((3, info), (1.4, Cell($"{p.StartDate:dd/MM} – {p.EndDate:dd/MM/yyyy}")), (0.9, badge),
                              (1.3, new HorizontalStackLayout { Spacing = 6, HorizontalOptions = LayoutOptions.End, Children = { toggle, edit } }));
            row.Padding = new Thickness(0, 8);
            list.Add(Divider());
            list.Add(row);
        }
        if (promos.Count == 0) list.Add(Theme.EmptyState(L("No promotion yet. Press Add promotion to create one.", "Chưa có khuyến mãi nào. Bấm Thêm khuyến mãi để tạo."), 13));

        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 12,
            Children =
            {
                CardHeader(L("Promotions", "Khuyến mãi"), add),
                Theme.MutedLabel(L("Each bill automatically gets the ONE valid promotion with the biggest discount (no stacking).",
                                   "Mỗi hóa đơn tự áp MỘT khuyến mãi hợp lệ giảm nhiều nhất (không cộng dồn)."), 12.5),
                list
            }
        });
    }

    View FormCard()
    {
        var p = form!;
        View Choice<T>(string label, (T Value, string Text)[] options, T current, Func<T, Promo> set)
        {
            var grid = Theme.ChipRow(options.Length);
            foreach (var (value, text) in options)
            {
                var chip = Theme.Chip(text, Equals(value, current));
                chip.Clicked += async (s, e) => { form = set(value); await ReloadAsync(); };
                Theme.Place(grid, chip);
            }
            return new VerticalStackLayout { Spacing = 6, Children = { Theme.FieldLabel(label), grid } };
        }

        var name = new Entry { Text = fName, MaxLength = 100, Placeholder = L("e.g. Happy hour", "VD: Giờ vàng") };
        name.TextChanged += (s, e) => fName = e.NewTextValue ?? "";
        var value = new Entry { Text = fValue, Keyboard = Keyboard.Numeric, MaxLength = 9 };
        value.TextChanged += (s, e) => fValue = e.NewTextValue ?? "";
        var min = new Entry { Text = fMin, Keyboard = Keyboard.Numeric, MaxLength = 9, Placeholder = "0" };
        min.TextChanged += (s, e) => fMin = e.NewTextValue ?? "";

        var start = new DatePicker { Date = p.StartDate, Format = "dd/MM/yyyy" };
        start.DateSelected += (s, e) => form = form! with { StartDate = e.NewDate ?? form!.StartDate };
        var end = new DatePicker { Date = p.EndDate, Format = "dd/MM/yyyy" };
        end.DateSelected += (s, e) => form = form! with { EndDate = e.NewDate ?? form!.EndDate };

        var timeRow = new List<View>();
        if (p.From is { } from && p.To is { } to)
        {
            var tFrom = new TimePicker { Time = from, Format = "HH:mm" };
            tFrom.TimeSelected += (s, e) => form = form! with { From = e.NewTime ?? form!.From };
            var tTo = new TimePicker { Time = to, Format = "HH:mm" };
            tTo.TimeSelected += (s, e) => form = form! with { To = e.NewTime ?? form!.To };
            timeRow.Add(Columns((1, Theme.Field(L("From", "Từ giờ"), tFrom)), (1, Theme.Field(L("To", "Đến giờ"), tTo))));
        }

        var save = Theme.PrimaryButton(L("Save", "Lưu"));
        save.OnSave(async () =>
        {
            // gõ sai (số lẻ, chữ) gửi -1 để SQL từ chối 50033; hóa đơn tối thiểu để trống = 0
            var promo = form! with
            {
                Name = fName.Trim(),
                Value = (form!.Kind == "PhanTram" ? Rules.Whole(fValue) : Rules.Money(fValue)) ?? -1,
                MinOrder = string.IsNullOrWhiteSpace(fMin) ? 0 : Rules.Money(fMin) ?? -1
            };
            await TryAsync(() => Db.SavePromoAsync(promo), onSaved: () => form = null);
        });
        var cancel = Theme.OutlineButton(L("Cancel", "Hủy"));
        cancel.Clicked += async (s, e) => { form = null; await ReloadAsync(); };

        var root = new VerticalStackLayout
        {
            Spacing = 14,
            Children =
            {
                CardHeader(p.Id == 0 ? L("New promotion", "Thêm khuyến mãi") : L($"Edit {p.Name}", $"Sửa {p.Name}")),
                Theme.Field(L("Name (shown on the bill)", "Tên (hiện trên hóa đơn)"), name),
                Columns((1, Choice(L("Type", "Kiểu giảm"), [("PhanTram", L("Percent %", "Phần trăm %")), ("SoTien", L("Amount (VND)", "Số tiền (đồng)"))],
                                   p.Kind, v => form! with { Kind = v })),
                        (1, Theme.Field(p.Kind == "PhanTram" ? L("Percent (1–100)", "Phần trăm (1–100)") : L("Amount (VND)", "Số tiền (đồng)"), value))),
                Choice(L("Applies to", "Áp dụng cho"), [("Mon", L("Items", "Tiền món")), ("Cho", L("Seat time", "Tiền chỗ")), ("TongHD", L("Whole bill", "Cả hóa đơn"))],
                       p.AppliesTo, v => form! with { AppliesTo = v }),
                Columns((1, Choice(L("Who", "Đối tượng"), [(false, L("Everyone", "Mọi khách")), (true, L("Members only", "Chỉ thành viên"))],
                                   p.MembersOnly, v => form! with { MembersOnly = v })),
                        (1, Theme.Field(L("Minimum bill (VND)", "Hóa đơn tối thiểu (đồng)"), min))),
                Choice(L("Time of day", "Khung giờ"), [(false, L("All day", "Cả ngày")), (true, L("Only between…", "Chỉ trong khung giờ…"))],
                       p.From != null, v => form! with { From = v ? new TimeSpan(14, 0, 0) : null, To = v ? new TimeSpan(17, 0, 0) : null }),
            }
        };
        foreach (var v in timeRow) root.Add(v);
        root.Add(Columns((1, Theme.Field(L("Start date", "Từ ngày"), start)), (1, Theme.Field(L("End date", "Đến ngày"), end))));
        root.Add(Choice(L("Status", "Trạng thái"), [(true, L("On", "Bật")), (false, L("Off", "Tắt"))], p.Enabled, v => form! with { Enabled = v }));
        root.Add(new HorizontalStackLayout { Spacing = 10, Children = { save, cancel } });
        return Theme.CardBox(root, Theme.Soft);
    }
}
