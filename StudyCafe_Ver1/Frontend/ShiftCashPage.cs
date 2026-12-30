namespace StudyCafe_Ver1;

/// <summary>
/// ĐỐI CHIẾU CA (chỉ quản lý): mỗi (nhân viên, ca) trong ngày bán bao nhiêu đơn, tiền mặt phải thu;
/// quản lý nhập tiền đầu ca và tiền đếm được rồi Chốt. Thiếu / thừa = đếm được − (đầu ca + tiền mặt).
/// </summary>
public class ShiftCashPage : AppPage
{
    protected override string NavKey => "shiftcash";

    DateTime day = DateTime.Today;
    readonly Dictionary<(int, int), (string Float, string Counted)> typed = []; // giữ số đang gõ khi trang vẽ lại

    protected override void ResetState()
    {
        typed.Clear();
        day = DateTime.Today;
    }

    protected override async Task<IEnumerable<View>> BuildBodyAsync()
    {
        if (!AppState.InManager) return OwnerOnly();
        var rows = await Db.ShiftCashAsync(day);

        Button Arrow(string text, int step, string description)
        {
            var b = Theme.SmallButton(text, primary: false);
            SemanticProperties.SetDescription(b, description);
            b.Clicked += async (s, e) => { day = day.AddDays(step); typed.Clear(); await ReloadAsync(); };
            return b;
        }
        var next = Arrow("▶", 1, L("Next day", "Ngày sau"));
        next.IsEnabled = day < DateTime.Today;
        var label = Theme.HeadingLabel(day.ToString("dd/MM/yyyy"));
        label.VerticalOptions = LayoutOptions.Center;

        var views = new List<View>
        {
            Theme.CardBox(new VerticalStackLayout
            {
                Spacing = 12,
                Children =
                {
                    CardHeader(L("Shift cash", "Đối chiếu ca")),
                    new HorizontalStackLayout { Spacing = 10, Children = { Arrow("◀", -1, L("Previous day", "Ngày trước")), label, next } },
                    Theme.MutedLabel(L("Each person keeps their own cash. Only cash is counted; transfers and cards are shown for reference.",
                                       "Mỗi người giữ tiền của mình. Chỉ đếm tiền mặt; chuyển khoản và thẻ hiện để tham khảo."), 12.5)
                }
            })
        };
        // khóa tính theo người + ngày: một dòng của người đó đã chốt thì mọi dòng khác của họ cũng đã khóa
        foreach (var row in rows) views.Add(RowCard(row, rows.Any(x => x.StaffId == row.StaffId && x.SavedCash != null)));
        if (rows.Count == 0) views.Add(Theme.CardBox(Theme.EmptyState(L("No shift and no sale on this day.", "Ngày này chưa phân ca và chưa có đơn nào."), 13)));
        return views;
    }

    View RowCard(ShiftCashRow r, bool dayLocked)
    {
        var root = new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                CardHeader($"{r.Shift ?? L("No shift", "Chưa phân ca")} · {r.Staff}"),
                Theme.BodyLabel(L($"{r.Bills} orders · total {AppState.Money(r.Total)} · cash to hand in {AppState.Money(r.Cash)} · transfer / card {AppState.Money(r.Total - r.Cash)}",
                                  $"{r.Bills} đơn · tổng {AppState.Money(r.Total)} · tiền mặt phải thu {AppState.Money(r.Cash)} · chuyển khoản / thẻ {AppState.Money(r.Total - r.Cash)}"), 13.5)
            }
        };
        if (r.ShiftId is null && r.SavedCash is null)
        {
            var hint = Theme.BodyLabel(L("To count this under a shift, assign it in Staff & Shifts before closing.",
                                         "Muốn tính vào ca nào thì phân ca ở Nhân viên & ca trước khi chốt."), 13);
            hint.TextColor = Theme.OwnerText;
            root.Add(hint);
        }

        int shift = r.ShiftId ?? 0; // 0 = dòng chưa phân ca
        var key = (r.StaffId, shift);
        if (!typed.ContainsKey(key)) typed[key] = (r.Float?.ToString("0") ?? "", r.Counted?.ToString("0") ?? "");
        var opening = new Entry { Text = typed[key].Float, Keyboard = Keyboard.Numeric, MaxLength = 12, Placeholder = "0" };
        opening.TextChanged += (s, e) => typed[key] = (e.NewTextValue ?? "", typed[key].Counted);
        var counted = new Entry { Text = typed[key].Counted, Keyboard = Keyboard.Numeric, MaxLength = 12, Placeholder = "0" };
        counted.TextChanged += (s, e) => typed[key] = (typed[key].Float, e.NewTextValue ?? "");

        var close = Theme.PrimaryButton(L("Close shift", "Chốt"));
        close.VerticalOptions = LayoutOptions.End;
        close.OnSave(async () =>
        {
            if (Rules.Money(typed[key].Float) is not { } floatCash || Rules.Money(typed[key].Counted) is not { } countedCash)
            {
                await Dialogs.AlertAsync(this, L("Not done", "Chưa thực hiện được"),
                    L("Enter both the opening cash and the counted cash (0 if none).", "Hãy nhập cả tiền đầu ca và tiền đếm được (không có thì ghi 0)."));
                return;
            }
            // chỉ hỏi ở lần chốt làm ngày bị khóa; đã khóa sẵn thì lời khuyên "phân ca trước" không làm được nữa
            if (!dayLocked && !await Dialogs.ConfirmAsync(this, L("Close shift?", "Chốt ca?"),
                    L($"After closing, the shifts of {r.Staff} on {day:dd/MM} cannot be changed. If they have another shift that day, assign it first.",
                      $"Chốt xong thì không đổi được phân ca ngày {day:dd/MM} của {r.Staff} nữa. Nếu còn ca khác hôm đó, hãy phân ca trước."),
                    L("Close shift", "Chốt"), L("Back", "Quay lại"))) return;
            await TryAsync(() => Db.SaveShiftCashAsync(r.StaffId, day, shift, floatCash, countedCash, r.Cash));
        });
        root.Add(Columns((1, Theme.Field(L("Opening cash (VND)", "Tiền đầu ca (đồng)"), opening)),
                         (1, Theme.Field(L("Counted cash (VND)", "Tiền đếm được (đồng)"), counted)),
                         (0.5, close)));

        if (r is { SavedCash: { } saved, Float: { } savedFloat, Counted: { } savedCounted })
        {
            decimal diff = savedCounted - (savedFloat + saved);
            var result = Theme.HeadingLabel(diff < 0 ? L($"Short {AppState.Money(-diff)}", $"Thiếu {AppState.Money(-diff)}")
                                          : diff > 0 ? L($"Over {AppState.Money(diff)}", $"Thừa {AppState.Money(diff)}")
                                          : L("Balanced", "Đủ"));
            if (diff < 0) result.TextColor = Theme.OwnerText;
            root.Add(result);
            if (saved != r.Cash)
            {
                var warn = Theme.BodyLabel(L("More orders after closing. Close the shift again.", "Có thêm đơn sau khi chốt, hãy chốt lại."), 13);
                warn.TextColor = Theme.OwnerText;
                root.Add(warn);
            }
        }
        return Theme.CardBox(root);
    }
}
