namespace StudyCafe_Ver1;

/// Voucher của MỘT hóa đơn đang thanh toán. Giữ ngoài view vì trang vẽ lại nhiều lần;
/// sang hóa đơn khác thì tạo đối tượng mới, không mang mã sang.
public class VoucherState
{
    public string Text = "";          // đang gõ trong ô mã
    public string? Code;              // mã đã kiểm tra được, null = chưa áp
    public VoucherPreview? Preview;
    public int? BatchId;              // nút loại đang chọn
    public bool? UseVoucher;          // khi còn khuyến mãi tự động: null = tự chọn cái giảm nhiều hơn
    public decimal Total;             // hóa đơn lúc xem trước
    public string? Message;
    public bool Checking;
}

/// <summary>Mục "Voucher" lúc thanh toán: nút các loại đang bật, ô mã, Áp dụng / Bỏ. Cách nào cũng phải có mã hợp lệ.</summary>
public static class VoucherBox
{
    static string L(string en, string vi) => AppState.L(en, vi);

    public static View Build(VoucherState state, decimal total, IReadOnlyList<VoucherBatch> batches, Action redraw)
    {
        var root = new VerticalStackLayout { Spacing = 8 };
        if (state.Code != null && state.Preview is { } applied)
        {
            var text = Theme.BodyLabel($"✓ {state.Code} · {applied.Name} · -{AppState.Money(applied.Amount)}", 13.5);
            text.VerticalOptions = LayoutOptions.Center;
            var remove = Theme.LinkButton(L("Remove", "Bỏ"));
            remove.Clicked += (s, e) =>
            {
                state.Code = null;
                state.Preview = null;
                state.UseVoucher = null;
                state.Text = "";
                state.Message = null;
                redraw();
            };
            var row = new Grid { ColumnSpacing = 8, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            row.Add(text, 0, 0);
            row.Add(remove, 1, 0);
            root.Add(row);
        }
        else
        {
            var usable = batches.Where(b => b.On && b.From <= DateTime.Today && b.To >= DateTime.Today && b.Used < b.Total).ToList();
            if (usable.Count > 0)
            {
                var chips = Theme.ChipRow(1); // mỗi loại một dòng để tên dài không bị cắt
                foreach (var b in usable)
                {
                    var value = b.Kind == "PhanTram" ? $"{b.Value:0}%" : AppState.Money(b.Value);
                    // số tiền đứng trước: tên quá dài thì chỉ cắt đuôi tên, rê chuột xem đủ
                    var chip = Theme.Chip($"{value} · {b.Name}", state.BatchId == b.Id);
                    chip.LineBreakMode = LineBreakMode.TailTruncation;
                    ToolTipProperties.SetText(chip, $"{b.Name} · {value}");
                    chip.Clicked += (s, e) => { state.BatchId = state.BatchId == b.Id ? null : b.Id; state.Message = null; redraw(); };
                    Theme.Place(chips, chip);
                }
                root.Add(chips);
            }

            var entry = new Entry { Text = state.Text, MaxLength = 12, Placeholder = L("Voucher code", "Nhập mã voucher") };
            entry.TextChanged += (s, e) =>
            {
                var clean = new string((e.NewTextValue ?? "").Where(c => !char.IsWhiteSpace(c)).ToArray()).ToUpperInvariant();
                state.Text = clean;
                if (clean != e.NewTextValue) entry.Text = clean;
            };
            var apply = Theme.SmallButton(L("Apply", "Áp dụng"), primary: true);
            apply.IsEnabled = !state.Checking;

            async Task ApplyAsync()
            {
                if (state.Checking) return;
                if (state.Text.Length == 0)
                {
                    state.Message = L("Type the voucher code first.", "Hãy nhập mã voucher trước.");
                    redraw();
                    return;
                }
                await CheckAsync(state, state.Text, total);
                redraw();
            }

            apply.Clicked += async (s, e) => await ApplyAsync();
            entry.Completed += async (s, e) => await ApplyAsync();
            root.Add(Theme.Field(L("Code", "Mã"), entry, apply));
        }

        if (state.Message != null)
        {
            var warn = Theme.BodyLabel(state.Message, 12.5);
            warn.TextColor = Theme.OwnerText;
            root.Add(warn);
        }
        return root;
    }

    /// Hỏi database số giảm của mã cho hóa đơn total. Gọi lại khi hóa đơn đổi (thêm món, tính lại giờ).
    public static async Task CheckAsync(VoucherState state, string code, decimal total)
    {
        state.Checking = true;
        try
        {
            var preview = await Db.PreviewVoucherAsync(code, total);
            if (state.BatchId is { } chosen && chosen != preview.BatchId)
            {
                state.Message = L($"This code belongs to \"{preview.Name}\".", $"Mã này thuộc loại \"{preview.Name}\".");
                state.Code = null;
                state.Preview = null;
            }
            else
            {
                state.Code = code;
                state.Preview = preview;
                state.Total = total;
                state.Message = null;
            }
        }
        catch (Exception ex)
        {
            state.Code = null;
            state.Preview = null;
            state.Message = Db.Describe(ex);
        }
        state.Checking = false;
    }
}
