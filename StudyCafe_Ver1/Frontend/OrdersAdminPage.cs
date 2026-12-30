namespace StudyCafe_Ver1;

/// <summary>
/// ĐƠN HÀNG (chỉ quản lý, chỉ đọc): hóa đơn đã thanh toán trong một ngày, lọc theo người thu;
/// bấm một dòng để xem món, tiền chỗ, khuyến mãi hoặc mã voucher.
/// </summary>
public class OrdersAdminPage : AppPage
{
    protected override string NavKey => "orders";

    DateTime day = DateTime.Today;
    protected override void ResetState() => day = DateTime.Today;
    int? staffId;
    int? openId;
    List<BillLine> openLines = [];

    protected override async Task<IEnumerable<View>> BuildBodyAsync()
    {
        if (!AppState.InManager) return OwnerOnly();
        var staff = Db.StaffAsync();
        var bills = Db.DayBillsAsync(day, staffId);
        await Task.WhenAll(staff, bills);
        return new View[] { FilterCard(staff.Result), ListCard(bills.Result) };
    }

    static string TypeText(string type) => type switch { "Phien" => L("Dine-in", "Tại chỗ"), "Quay" => L("Takeaway", "Mang đi"), _ => L("Plan", "Mua gói") };

    static string MethodText(string method) => method switch
    {
        "TienMat" => L("Cash", "Tiền mặt"), "ChuyenKhoan" => L("Transfer", "Chuyển khoản"), "The" => L("Card", "Thẻ"), _ => method
    };

    View FilterCard(List<StaffRow> staff)
    {
        Button Arrow(string text, int step, string description)
        {
            var b = Theme.SmallButton(text, primary: false);
            SemanticProperties.SetDescription(b, description);
            b.Clicked += async (s, e) => { day = day.AddDays(step); openId = null; await ReloadAsync(); };
            return b;
        }

        var next = Arrow("▶", 1, L("Next day", "Ngày sau"));
        next.IsEnabled = day < DateTime.Today;
        var label = Theme.HeadingLabel(day.ToString("dd/MM/yyyy"));
        label.VerticalOptions = LayoutOptions.Center;
        var nav = new HorizontalStackLayout { Spacing = 10, Children = { Arrow("◀", -1, L("Previous day", "Ngày trước")), label, next } };

        var people = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var (id, name) in staff.Select(s => ((int?)s.Id, s.Name)).Prepend((null, L("Everyone", "Tất cả"))))
        {
            var chip = Theme.Chip(name, staffId == id);
            chip.Margin = new Thickness(0, 0, 8, 8);
            chip.Clicked += async (s, e) => { staffId = id; openId = null; await ReloadAsync(); };
            people.Add(chip);
        }
        return Theme.CardBox(new VerticalStackLayout { Spacing = 12, Children = { CardHeader(L("Orders", "Đơn hàng")), nav, people } });
    }

    View ListCard(List<BillRow> bills)
    {
        var list = new VerticalStackLayout { Spacing = 0 };
        foreach (var bill in bills)
        {
            var row = Columns((0.7, Cell(bill.PaidAt.ToString("HH:mm"), true)), (1, Cell(TypeText(bill.Type))), (1.2, Cell(bill.Staff ?? "—")),
                              (1.1, Cell(MethodText(bill.Method))), (1.1, Cell(bill.Discount > 0 ? "-" + AppState.Money(bill.Discount) : "")),
                              (1, Cell(AppState.Money(bill.Total), true)));
            row.Padding = new Thickness(0, 10);
            row.BackgroundColor = Colors.Transparent; // để cả dòng nhận được cú bấm
            SemanticProperties.SetDescription(row, L($"Order {bill.Id}, show items", $"Đơn {bill.Id}, xem món"));
            Theme.OnTap(row, async () =>
            {
                if (openId == bill.Id) openId = null;
                else
                {
                    try { openLines = await Db.BillLinesByIdAsync(bill.Id); openId = bill.Id; }
                    catch (Exception ex) { await Dialogs.AlertAsync(this, L("Not done", "Chưa thực hiện được"), Db.Describe(ex)); }
                }
                await ReloadAsync();
            });
            list.Add(Divider());
            list.Add(row);
            if (openId == bill.Id) list.Add(Detail(bill));
        }
        if (bills.Count == 0) list.Add(Theme.EmptyState(L("No paid order on this day.", "Ngày này chưa có đơn nào đã thanh toán."), 13));
        else
        {
            list.Add(Divider());
            var total = Theme.HeadingLabel(L($"{bills.Count} orders · {AppState.Money(bills.Sum(b => b.Total))}",
                                             $"{bills.Count} đơn · {AppState.Money(bills.Sum(b => b.Total))}"));
            total.Margin = new Thickness(0, 10, 0, 0);
            list.Add(total);
        }
        return Theme.CardBox(list);
    }

    View Detail(BillRow bill)
    {
        var lines = new List<string>();
        lines.Add(L($"Order #{bill.Id}", $"Hóa đơn #{bill.Id}"));
        if (bill.Type == "Phien") lines.Add($"{L("Seat fee", "Tiền chỗ")}: {AppState.Money(bill.SeatFee)}");
        if (bill.PlanName != null) lines.Add($"{L("Plan", "Gói")}: {bill.PlanName}");
        foreach (var item in openLines)
            lines.Add($"{item.Quantity} × {item.Name}{(item.Note == null ? "" : $" ({item.Note})")}  ·  {AppState.Money(item.Price)}  =  {AppState.Money(item.Price * item.Quantity)}");
        if (bill.VoucherCode != null) lines.Add($"Voucher {bill.VoucherCode}: -{AppState.Money(bill.Discount)}");
        else if (bill.Discount > 0) lines.Add($"{(bill.PromoName != null ? $"{L("Promotion", "Khuyến mãi")} {bill.PromoName}" : L("Discount", "Giảm giá"))}: -{AppState.Money(bill.Discount)}");

        var box = new VerticalStackLayout { Spacing = 4 };
        foreach (var line in lines) box.Add(Theme.BodyLabel(line, 13));
        return Theme.CardBox(box, Theme.Bg, radius: 14, padding: new Thickness(16, 12));
    }
}
