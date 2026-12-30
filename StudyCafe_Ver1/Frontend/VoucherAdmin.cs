using System.Text;

namespace StudyCafe_Ver1;

/// <summary>
/// Thẻ VOUCHER trong trang Gói & KM (chỉ quản lý): tạo đợt phiếu (giá trị, số lượng, hạn dùng), mỗi phiếu một mã do app sinh;
/// xem / chép / lưu mã chưa dùng, bật / tắt đợt. Nhân viên ở quầy chỉ nhập mã khách đưa (VoucherBox).
/// </summary>
public partial class PromosPage
{
    bool vOpen;                       // đang mở form tạo đợt
    string vName = "", vValue = "", vCount = "";
    bool vPercent;
    DateTime vFrom = DateTime.Today, vTo = DateTime.Today.AddMonths(1);
    string? vError;
    int? vShown;                      // đợt đang xem mã
    List<VoucherCode> vCodes = [];

    static string VoucherValue(VoucherBatch b) => b.Kind == "PhanTram" ? $"{b.Value:0}%" : AppState.Money(b.Value);

    View VoucherCard(List<VoucherBatch> batches)
    {
        var add = Theme.SmallButton(L("+ New batch", "+ Tạo đợt voucher"), primary: true);
        add.Clicked += async (s, e) =>
        {
            vOpen = true;
            (vName, vValue, vCount, vPercent, vError) = ("", "", "", false, null);
            (vFrom, vTo) = (DateTime.Today, DateTime.Today.AddMonths(1));
            await ReloadAsync();
        };

        var root = new VerticalStackLayout
        {
            Spacing = 12,
            Children =
            {
                CardHeader("Voucher", add),
                Theme.MutedLabel(L("Each voucher has its own code and works once, on the whole bill. A bill takes either a voucher or the automatic promotion.",
                                   "Mỗi phiếu một mã, dùng một lần, trừ trên cả hóa đơn. Một hóa đơn chỉ dùng voucher hoặc khuyến mãi tự động."), 12.5)
            }
        };
        if (vOpen) root.Add(VoucherForm());

        foreach (var b in batches)
        {
            var toggle = Theme.SmallButton(b.On ? L("Turn off", "Tắt") : L("Turn on", "Bật"), primary: !b.On);
            toggle.OnSave(async () => await TryAsync(() => Db.SetVoucherBatchAsync(b.Id, !b.On)));
            var show = Theme.SmallButton(vShown == b.Id ? L("Hide codes", "Ẩn mã") : L("View codes", "Xem mã"), primary: false);
            show.Clicked += async (s, e) =>
            {
                if (vShown == b.Id) vShown = null;
                else await ShowCodesAsync(b.Id);
                await ReloadAsync();
            };
            var badge = !b.On ? Theme.Badge(L("Off", "Đang tắt"), Theme.Bg, Theme.MutedColor)
                      : b.To < DateTime.Today ? Theme.Badge(L("Expired", "Hết hạn"), Theme.Warn, Theme.OwnerText)
                      : b.From > DateTime.Today ? Theme.Badge(L("Upcoming", "Chưa tới ngày"), Theme.Reserved, Theme.Text)
                      : Theme.Badge(L("On", "Đang bật"), Theme.Soft, Theme.Text);
            badge.VerticalOptions = LayoutOptions.Center;
            var info = new VerticalStackLayout { Spacing = 2, Children = { Cell(b.Name, true), Theme.MutedLabel(L($"−{VoucherValue(b)} per voucher", $"mỗi phiếu giảm {VoucherValue(b)}"), 12.5) } };
            var row = Columns((3, info), (1.4, Cell($"{b.From:dd/MM} – {b.To:dd/MM/yyyy}")),
                              (1, Cell(L($"used {b.Used}/{b.Total}", $"đã dùng {b.Used}/{b.Total}"))), (0.9, badge),
                              (1.6, new HorizontalStackLayout { Spacing = 6, HorizontalOptions = LayoutOptions.End, Children = { toggle, show } }));
            row.Padding = new Thickness(0, 8);
            root.Add(Divider());
            root.Add(row);
            if (vShown == b.Id) root.Add(CodeList(b));
        }
        if (batches.Count == 0) root.Add(Theme.EmptyState(L("No voucher yet. Press New batch to create some.", "Chưa có voucher nào. Bấm Tạo đợt voucher để tạo."), 13));
        return Theme.CardBox(root);
    }

    async Task ShowCodesAsync(int batchId)
    {
        try { vCodes = await Db.VoucherCodesAsync(batchId); vShown = batchId; }
        catch (Exception ex) { await Dialogs.AlertAsync(this, L("Not done", "Chưa thực hiện được"), Db.Describe(ex)); }
    }

    View CodeList(VoucherBatch b)
    {
        var unused = vCodes.Where(c => c.UsedAt == null).Select(c => c.Code).ToList();
        var copy = Theme.SmallButton(L("Copy unused codes", "Chép mã chưa dùng"), primary: false);
        copy.Clicked += async (s, e) =>
        {
            await Clipboard.Default.SetTextAsync(string.Join(Environment.NewLine, unused));
            ShowToast(L($"Copied {unused.Count} codes", $"Đã chép {unused.Count} mã"));
        };
        var save = Theme.SmallButton(L("Save file (.txt)", "Lưu file (.txt)"), primary: false);
        save.OnSave(async () => await SaveCodesAsync(b, unused));
        copy.IsEnabled = save.IsEnabled = unused.Count > 0;

        var grid = Theme.ChipRow(4);
        foreach (var c in vCodes)
        {
            var label = c.UsedAt is { } at
                ? Theme.MutedLabel(L($"{c.Code} · used {at:HH:mm dd/MM}", $"{c.Code} · dùng {at:HH:mm dd/MM}"), 12.5)
                : Theme.BodyLabel(c.Code, 14);
            if (c.UsedAt == null) label.FontFamily = "Consolas";
            Theme.Place(grid, label);
        }
        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 10,
            Children = { new HorizontalStackLayout { Spacing = 8, Children = { copy, save } }, grid }
        }, Theme.Bg, radius: 16, padding: new Thickness(14));
    }

    async Task SaveCodesAsync(VoucherBatch b, List<string> codes)
    {
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "StudyCafe", "Voucher");
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, $"Voucher{b.Id:000}_{DateTime.Now:yyyyMMdd_HHmm}.txt");
            var head = $"{b.Name} · -{VoucherValue(b)} · {b.From:dd/MM/yyyy} - {b.To:dd/MM/yyyy}";
            await File.WriteAllLinesAsync(file, codes.Prepend(head), Encoding.UTF8);
            await Dialogs.AlertAsync(this, L("Saved", "Đã lưu"), file);
        }
        catch (Exception)
        {
            await Dialogs.AlertAsync(this, L("Not saved", "Chưa lưu được"),
                L("Could not write to Documents\\StudyCafe\\Voucher. Check that the folder is not read-only and the disk is not full.",
                  "Không ghi được vào Documents\\StudyCafe\\Voucher. Kiểm tra thư mục không bị khóa ghi và ổ đĩa còn chỗ."));
        }
    }

    View VoucherForm()
    {
        var name = new Entry { Text = vName, MaxLength = 100, Placeholder = L("e.g. Opening week", "VD: Khai trương") };
        name.TextChanged += (s, e) => vName = e.NewTextValue ?? "";
        var value = new Entry { Text = vValue, Keyboard = Keyboard.Numeric, MaxLength = 9, Placeholder = vPercent ? "10" : "20000" };
        value.TextChanged += (s, e) => vValue = e.NewTextValue ?? "";
        var count = new Entry { Text = vCount, Keyboard = Keyboard.Numeric, MaxLength = 3, Placeholder = "20" };
        count.TextChanged += (s, e) => vCount = e.NewTextValue ?? "";
        var from = new DatePicker { Date = vFrom, Format = "dd/MM/yyyy" };
        from.DateSelected += (s, e) => vFrom = e.NewDate ?? vFrom;
        var to = new DatePicker { Date = vTo, Format = "dd/MM/yyyy" };
        to.DateSelected += (s, e) => vTo = e.NewDate ?? vTo;

        var kind = Theme.ChipRow(2);
        foreach (var (percent, text) in new[] { (false, L("Amount (VND)", "Số tiền (đồng)")), (true, L("Percent %", "Phần trăm %")) })
        {
            var chip = Theme.Chip(text, percent == vPercent);
            chip.Clicked += async (s, e) => { vPercent = percent; await ReloadAsync(); };
            Theme.Place(kind, chip);
        }

        var create = Theme.PrimaryButton(L("Create codes", "Tạo mã"));
        create.OnSave(async () => await CreateBatchAsync(), L("Creating…", "Đang tạo…"));
        var cancel = Theme.OutlineButton(L("Cancel", "Hủy"));
        cancel.Clicked += async (s, e) => { vOpen = false; await ReloadAsync(); };

        var form = new VerticalStackLayout
        {
            Spacing = 14,
            Children =
            {
                Theme.Field(L("Batch name (shown on the button)", "Tên loại (hiện trên nút chọn)"), name),
                Columns((1, new VerticalStackLayout { Spacing = 6, Children = { Theme.FieldLabel(L("Type", "Kiểu giảm")), kind } }),
                        (1, Theme.Field(vPercent ? L("Percent (1–100)", "Phần trăm (1–100)") : L("Amount (VND)", "Số tiền (đồng)"), value)),
                        (1, Theme.Field(L("How many (1–200)", "Số lượng (1–200)"), count))),
                Columns((1, Theme.Field(L("Valid from", "Từ ngày"), from)), (1, Theme.Field(L("Valid to", "Đến ngày"), to))),
            }
        };
        if (vError != null)
        {
            var warn = Theme.BodyLabel(vError, 13.5);
            warn.TextColor = Theme.OwnerText;
            form.Add(warn);
        }
        form.Add(new HorizontalStackLayout { Spacing = 10, Children = { create, cancel } });
        return Theme.CardBox(form, Theme.Soft);
    }

    async Task CreateBatchAsync()
    {
        long value = (vPercent ? Rules.Whole(vValue) : Rules.Money(vValue)) ?? -1, count = Rules.Whole(vCount) ?? -1;
        vError = vName.Trim().Length == 0 ? L("Enter a name.", "Hãy nhập tên loại.")
               : value <= 0 || (vPercent && value > 100) ? L("The value is not valid.", "Giá trị giảm không hợp lệ.")
               : count is < 1 or > 200 ? L("The number of vouchers must be 1 to 200.", "Số lượng phiếu phải từ 1 đến 200.")
               : vTo.Date < vFrom.Date ? L("The end date is before the start date.", "Ngày kết thúc đang trước ngày bắt đầu.")
               : null;
        if (vError != null) { await ReloadAsync(); return; }

        List<string> codes = [];
        if (await TryAsync(async () => codes = await Db.CreateVoucherBatchAsync(vName.Trim(), vPercent ? "PhanTram" : "SoTien", value, (int)count, vFrom.Date, vTo.Date),
                           L("Vouchers created", "Đã tạo voucher")))
        {
            vOpen = false;
            var batches = await Db.VoucherBatchesAsync();
            if (batches.Count > 0 && codes.Count > 0) await ShowCodesAsync(batches[0].Id); // đợt mới nhất đứng đầu
            await ReloadAsync();
        }
    }
}
