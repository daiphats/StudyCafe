using System.Text;

namespace StudyCafe_Ver1;

/// <summary>
/// CHECK-OUT & THANH TOÁN (UPD1.1). Mở dạng hộp (modal) từ Dashboard: nút "Check-out & Pay", nút "Check-out" ở bảng
/// Phiên đang mở, hoặc bấm vào chỗ đang có khách.
///
/// Luồng: chọn phiên → xem hóa đơn tạm tính (SQL Server tính, xem sp_xemhoadon) → chọn hình thức thanh toán
///        → bấm Thanh toán (sp_chothoadon: chốt hóa đơn, trừ giờ gói, đóng phiên, trả chỗ trong một transaction)
///        → hiện phiếu thanh toán, có thể lưu ra file .txt để in.
/// Quy tắc tính giờ nằm ở Database/lenhcosodulieu.sql (fn_sophuttinhtien) và Models.cs (Billing).
/// </summary>
public class CheckoutPage : ContentPage
{
    static string L(string en, string vi) => AppState.L(en, vi);

    // Hình thức thanh toán: mã lưu trong database (HoaDon.HinhThucTT) + chữ hiện ra
    static readonly (string Code, string En, string Vi)[] Methods =
    [
        ("TienMat", "Cash", "Tiền mặt"),
        ("ChuyenKhoan", "Bank transfer", "Chuyển khoản"),
        ("The", "Card", "Thẻ"),
    ];

    readonly Func<Task> onDone;
    readonly ContentView body = new();
    int? sessionId;
    int? preselectSpot;
    List<Session> sessions = [];
    CheckoutPreview? preview;
    List<BillLine> lines = [];
    string method = "TienMat";
    string cashText = "";
    VoucherState voucher = new();
    int? voucherSession;          // hóa đơn mà voucher đang giữ thuộc về
    List<VoucherBatch> batches = [];
    string? receipt;              // có giá trị = đã thanh toán xong, đang xem phiếu
    int paidBillId;
    bool busy;

    /// sessionId hoặc spotId: phiên được chọn sẵn (có thể để null cả hai).
    public CheckoutPage(int? sessionId, int? spotId, Func<Task> onDone)
    {
        this.sessionId = sessionId;
        preselectSpot = spotId;
        this.onDone = onDone;
        BackgroundColor = Theme.Bg;
        body.Content = Card(Theme.MutedLabel(L("Loading...", "Đang tải...")));
        Content = new ScrollView { Content = new Grid { Padding = new Thickness(24), Children = { body } } };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (receipt == null) await LoadAsync();
    }

    // =====================================================================
    // ĐỌC DỮ LIỆU
    // =====================================================================
    int loadVersion;

    async Task LoadAsync()
    {
        int version = ++loadVersion;
        try
        {
            sessions = await Db.SessionsAsync();
            if (preselectSpot is { } spot)
            {
                sessionId = sessions.FirstOrDefault(s => s.SpotId == spot)?.Id ?? sessionId;
                preselectSpot = null;
            }
            if (!sessions.Any(s => s.Id == sessionId)) sessionId = sessions.FirstOrDefault()?.Id;

            if (voucherSession != sessionId) { voucher = new(); voucherSession = sessionId; } // sang hóa đơn khác: bỏ mã cũ

            preview = null;
            lines = [];
            batches = await Db.VoucherBatchesAsync();
            if (sessionId is { } id)
            {
                var freshPreview = await Db.CheckoutPreviewAsync(id);
                var freshLines = await Db.BillAsync(id);
                if (version != loadVersion) return;
                (preview, lines) = (freshPreview, freshLines);
                if (voucher.Code is { } code) await VoucherBox.CheckAsync(voucher, code, preview.Subtotal);
            }
            if (version == loadVersion) Render();
        }
        catch (Exception ex)
        {
            var retry = Theme.PrimaryButton(L("Try again", "Thử lại"));
            retry.Clicked += async (s, e) => await LoadAsync();
            body.Content = Card(new VerticalStackLayout
            {
                Spacing = 14,
                Children = { Header(), Theme.BodyLabel(Db.Describe(ex)), new HorizontalStackLayout { Spacing = 10, Children = { retry, CloseButton() } } }
            });
        }
    }

    // =====================================================================
    // GIAO DIỆN
    // =====================================================================
    void Render()
    {
        var root = new VerticalStackLayout { Spacing = 18, Children = { Header(), SessionPicker() } };

        if (preview == null)
            root.Add(Theme.EmptyState(L("No customer is checked in right now. Check in from the Dashboard first.", "Hiện chưa có khách nào đang ngồi. Hãy check-in ở trang Tổng quan trước.")));
        else
        {
            var columns = new Grid
            {
                ColumnSpacing = 20,
                ColumnDefinitions = { new ColumnDefinition(new GridLength(1.2, GridUnitType.Star)), new ColumnDefinition(GridLength.Star) }
            };
            columns.Add(BillCard(preview), 0, 0);
            columns.Add(PaymentCard(preview), 1, 0);
            root.Add(columns);
        }
        body.Content = Card(root);
    }

    View Header()
    {
        var grid = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        grid.Add(Theme.HeadingLabel(L("Check-out & Pay", "Check-out & thanh toán")), 0, 0);
        grid.Add(CloseButton(), 1, 0);
        return grid;
    }

    Button CloseButton()
    {
        var close = Theme.OutlineButton(receipt == null ? L("Close", "Đóng") : L("Done", "Xong"));
        close.Clicked += async (s, e) => await CloseAsync();
        return close;
    }

    async Task CloseAsync()
    {
        if (busy) return;
        await Navigation.PopModalAsync();
        await onDone(); // Dashboard tải lại để chỗ vừa thanh toán chuyển sang Trống
    }

    View SessionPicker()
    {
        var flex = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var session in sessions)
        {
            var chip = Theme.Chip($"{session.SpotName} · {CustomerText(session.Customer)}", session.Id == sessionId);
            chip.Margin = new Thickness(0, 0, 8, 8);
            chip.Clicked += async (s, e) =>
            {
                if (busy || session.Id == sessionId) return;
                sessionId = session.Id;
                cashText = "";
                await LoadAsync();
            };
            flex.Add(chip);
        }
        return new VerticalStackLayout { Spacing = 8, Children = { Theme.FieldLabel(L("Open sessions", "Chỗ đang có khách")), flex } };
    }

    View BillCard(CheckoutPreview p)
    {
        var list = new VerticalStackLayout { Spacing = 8 };
        list.Add(Theme.HeadingLabel($"{p.SpotName} · {CustomerText(p.Customer)}"));
        list.Add(Row(L("Checked in", "Giờ vào"), p.CheckIn.ToString("HH:mm dd/MM")));
        list.Add(Row(L("Check-out (now)", "Giờ ra (bây giờ)"), p.Now.ToString("HH:mm dd/MM")));
        list.Add(Row(L("Time stayed", "Thời gian ngồi"), AppState.Duration(TimeSpan.FromMinutes(p.MinutesStayed))));
        list.Add(Row(L("Time charged", "Thời gian tính tiền"),
                     $"{AppState.Duration(TimeSpan.FromMinutes(p.MinutesCharged))} × {AppState.Money(p.PricePerHour)}{L("/h", "/giờ")}"));

        if (p.PlanId != null)
        {
            var plan = p.PlanHoursLeft == null
                ? L($"{p.PlanName}: day pass, seat is free", $"{p.PlanName}: gói theo ngày, miễn tiền chỗ")
                : L($"{p.PlanName}: uses {p.PlanHoursUsed:0.#}h of {p.PlanHoursLeft:0.#}h left",
                    $"{p.PlanName}: trừ {p.PlanHoursUsed:0.#} giờ / còn {p.PlanHoursLeft:0.#} giờ");
            var badge = Theme.Badge(L("Member", "Thành viên"), Theme.Soft, Theme.Text);
            list.Add(new HorizontalStackLayout { Spacing = 8, Children = { badge, Theme.MutedLabel(plan, 12.5) } });
        }
        list.Add(Row(L("Seat fee", "Tiền chỗ"), AppState.Money(p.SeatFee), bold: true));

        list.Add(Divider());
        list.Add(Theme.FieldLabel(L("Items", "Món đã gọi")));
        foreach (var item in lines)
        {
            var title = $"{item.Quantity} × {item.Name}" + (item.Note == null ? "" : $" ({item.Note})");
            list.Add(Row(title, AppState.Money(item.Price * item.Quantity)));
        }
        if (lines.Count == 0) list.Add(Theme.EmptyState(L("No items ordered.", "Không gọi món nào."), 12.5));
        list.Add(Row(L("Items total", "Tiền món"), AppState.Money(p.ItemsTotal), bold: true));
        if (p.PromoAmount > 0 && !UsingVoucher(p)) // UPD1.2 C5: khuyến mãi database tự chọn
            list.Add(Row(L($"Promotion: {p.PromoName}", $"Khuyến mãi: {p.PromoName}"), "-" + AppState.Money(p.PromoAmount), bold: true));

        var recalc = Theme.LinkButton(L("Recalculate time", "Tính lại giờ"));
        recalc.HorizontalOptions = LayoutOptions.Start;
        recalc.Clicked += async (s, e) => { if (!busy) await LoadAsync(); };
        list.Add(Divider());
        list.Add(Theme.MutedLabel(L("Up to 30 minutes counts as 30 minutes; after that, time is rounded up every 30 minutes with 5 minutes of grace.",
                                    "Ngồi tới 30 phút tính 30 phút; sau đó làm tròn lên mỗi 30 phút, mỗi mốc cho 5 phút ân hạn."), 12));
        list.Add(recalc);

        return Theme.CardBox(list, Theme.Bg, radius: 20, padding: new Thickness(18));
    }

    View PaymentCard(CheckoutPreview p)
    {
        var list = new VerticalStackLayout { Spacing = 12 };
        var dueLabel = new Label { FontFamily = Theme.FontBold, FontSize = 26, TextColor = Theme.Text };
        var changeLabel = Theme.MutedLabel("", 13);
        var pay = Theme.PrimaryButton("");

        // Tính lại tiền thối mỗi khi gõ tiền khách đưa
        void Update()
        {
            decimal due = Due(p);
            dueLabel.Text = AppState.Money(due);
            changeLabel.Text = "";

            bool cashOk = true;
            changeLabel.TextColor = Theme.MutedColor;
            if (method == "TienMat")
            {
                var trimmed = (cashText ?? "").Trim();
                if (trimmed.Length == 0)
                    changeLabel.Text = L("Type the cash received to see the change.", "Nhập tiền khách đưa để xem tiền thối.");
                else if (Rules.Money(trimmed) is not { } given)
                {
                    changeLabel.Text = L("Enter a valid amount (e.g. 20000 or 20,000).", "Nhập số tiền hợp lệ (VD: 20000 hoặc 20.000).");
                    changeLabel.TextColor = Theme.OwnerText;
                    cashOk = false;
                }
                else if (given < due)
                {
                    changeLabel.Text = L($"Short by {AppState.Money(due - given)}", $"Còn thiếu {AppState.Money(due - given)}");
                    changeLabel.TextColor = Theme.OwnerText;
                    cashOk = false;
                }
                else changeLabel.Text = L($"Change: {AppState.Money(given - due)}", $"Tiền thối: {AppState.Money(given - due)}");
            }
            changeLabel.IsVisible = !string.IsNullOrEmpty(changeLabel.Text);
            pay.Text = $"{L("Pay", "Thanh toán")} · {AppState.Money(due)}";
            pay.IsEnabled = !busy && cashOk;
        }

        list.Add(Theme.FieldLabel(L("Amount due", "Khách cần trả")));
        list.Add(dueLabel);
        list.Add(Row(L("Subtotal", "Tạm tính"), AppState.Money(p.Subtotal)));
        if (UsingVoucher(p)) list.Add(Row($"Voucher {voucher.Code}", "-" + AppState.Money(voucher.Preview!.Amount)));
        else if (p.PromoAmount > 0) list.Add(Row(L($"Promotion: {p.PromoName}", $"Khuyến mãi: {p.PromoName}"), "-" + AppState.Money(p.PromoAmount)));
        if (UnusedPartLost(p)) list.Add(Theme.MutedLabel(L("The voucher is bigger than the bill; the rest is not refunded.", "Voucher lớn hơn hóa đơn, phần dư không hoàn lại."), 12.5));

        list.Add(Theme.FieldLabel("Voucher"));
        list.Add(VoucherBox.Build(voucher, p.Subtotal, batches, Render));
        if (voucher.Code != null && p.PromoAmount > 0) // mỗi hóa đơn một loại giảm: khách chọn
        {
            var pick = Theme.ChipRow(2);
            foreach (var (useVoucher, text) in new[]
                     {
                         (false, L($"Promotion -{AppState.Money(p.PromoAmount)}", $"Khuyến mãi -{AppState.Money(p.PromoAmount)}")),
                         (true, $"Voucher -{AppState.Money(voucher.Preview!.Amount)}")
                     })
            {
                var chip = Theme.Chip(text, UsingVoucher(p) == useVoucher);
                chip.Clicked += (s, e) => { voucher.UseVoucher = useVoucher; Render(); };
                Theme.Place(pick, chip);
            }
            list.Add(pick);
        }

        // Hình thức thanh toán
        var methodBox = new ContentView();
        var cashBox = new ContentView();
        void ShowMethods()
        {
            var row = new HorizontalStackLayout { Spacing = 6 };
            foreach (var (code, en, vi) in Methods)
            {
                var chip = Theme.Chip(L(en, vi), code == method);
                chip.Clicked += (s, e) => { method = code; ShowMethods(); };
                row.Add(chip);
            }
            methodBox.Content = row;

            if (method == "TienMat")
            {
                var cash = new Entry { Text = cashText, Keyboard = Keyboard.Numeric, Placeholder = "0", MaxLength = 12 };
                cash.TextChanged += (s, e) => { cashText = e.NewTextValue ?? ""; Update(); };
                cashBox.Content = Theme.Field(L("Cash received (VND)", "Tiền khách đưa (đồng)"), cash);
            }
            else cashBox.Content = null;
            Update();
        }
        list.Add(Theme.FieldLabel(L("Payment method", "Hình thức thanh toán")));
        list.Add(methodBox);
        list.Add(cashBox);
        list.Add(changeLabel);

        pay.OnSave(async () => await PayAsync(p), L("Paying…", "Đang thanh toán…"));
        list.Add(pay);
        ShowMethods();

        return Theme.CardBox(list, Theme.Soft, radius: 20, padding: new Thickness(18));
    }

    // Voucher và khuyến mãi không cộng dồn: mặc định cái giảm nhiều hơn, khách đổi được.
    bool UsingVoucher(CheckoutPreview p) => voucher.Code != null && Rules.PickVoucher(voucher.Preview!.Amount, p.PromoAmount, voucher.UseVoucher);

    decimal Due(CheckoutPreview p) => UsingVoucher(p) ? p.Subtotal - voucher.Preview!.Amount : p.Total;

    bool UnusedPartLost(CheckoutPreview p) =>
        UsingVoucher(p) && batches.FirstOrDefault(b => b.Id == voucher.Preview!.BatchId) is { Kind: "SoTien" } batch && batch.Value > p.Subtotal;

    // =====================================================================
    // THANH TOÁN
    // =====================================================================
    async Task PayAsync(CheckoutPreview p)
    {
        if (busy) return;
        decimal due = Due(p);
        decimal? cashGiven = null;
        if (method == "TienMat" && !string.IsNullOrWhiteSpace(cashText))
        {
            if (Rules.Money(cashText) is not { } given || given < due)
            {
                await Dialogs.AlertAsync(this, L("Not paid", "Chưa thanh toán được"),
                    L("Enter a valid cash amount at least equal to the total.", "Nhập số tiền khách đưa hợp lệ và đủ để thanh toán."));
                return;
            }
            cashGiven = given;
        }
        string? code = UsingVoucher(p) ? voucher.Code : null; // không chọn voucher thì mã còn nguyên
        decimal voucherAmount = code == null ? 0 : voucher.Preview!.Amount;
        bool unusedLost = UnusedPartLost(p);
        string voucherText = code == null ? "" : $"\nVoucher {code}: -{AppState.Money(voucherAmount)}"
            + (unusedLost ? L("\nThe unused part is not refunded.", "\nPhần dư của voucher không hoàn lại.") : "");
        string methodText = MethodText(method);

        if (!await Dialogs.ConfirmAsync(this, L("Confirm payment", "Xác nhận thanh toán"),
                $"{p.SpotName} · {CustomerText(p.Customer)}{voucherText}\n{methodText}: {AppState.Money(due)}",
                L("Pay", "Thanh toán"), L("Back", "Quay lại")))
            return;

        busy = true;
        try
        {
            var (billId, paidAt) = await Db.PayAsync(p.SessionId, method, due, code);
            paidBillId = billId;
            receipt = BuildReceipt(p, lines, due, methodText, cashGiven, billId, paidAt,
                                   code, voucherAmount, unusedLost);
            voucher = new();
            ShowReceipt();
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync(this, L("Not paid", "Chưa thanh toán được"), Db.Describe(ex));
            busy = false;
            if (await AppPage.HandleStaffDisabledAsync(ex, this)) return;
            await LoadAsync(); // số tiền có thể đã đổi: tải lại để nhân viên xem số mới
            return;
        }
        busy = false;
    }

    void ShowReceipt()
    {
        var text = new Label { Text = receipt, FontFamily = "Consolas", FontSize = 13, TextColor = Theme.Text };
        var paper = Theme.CardBox(text, Colors.White, radius: 12, padding: new Thickness(20));
        paper.HorizontalOptions = LayoutOptions.Center;

        var save = Theme.PrimaryButton(L("Save receipt (.txt)", "Lưu hóa đơn (.txt)"));
        save.OnSave(async () => await SaveReceiptAsync());
        var done = Theme.OutlineButton(L("Done", "Xong"));
        done.Clicked += async (s, e) => await CloseAsync();

        var title = Theme.HeadingLabel(L("Payment complete", "Thanh toán thành công"));
        body.Content = Card(new VerticalStackLayout
        {
            Spacing = 18,
            Children =
            {
                new HorizontalStackLayout { Spacing = 10, Children = { Theme.Icon(Theme.Icons.CheckOut, Theme.Accent, 26), title } },
                Theme.MutedLabel(L("The seat is free again. Save the receipt to print it from Notepad.",
                                   "Chỗ đã được trả lại. Lưu hóa đơn rồi mở bằng Notepad để in.")),
                paper,
                new HorizontalStackLayout { Spacing = 10, Children = { save, done } }
            }
        });
    }

    async Task SaveReceiptAsync()
    {
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "StudyCafe", "HoaDon");
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, $"HD{paidBillId:000000}_{DateTime.Now:yyyyMMdd_HHmm}.txt");
            await File.WriteAllTextAsync(file, receipt, Encoding.UTF8);
            await Dialogs.AlertAsync(this, L("Saved", "Đã lưu"), file);
        }
        catch (Exception)
        {
            await Dialogs.AlertAsync(this, L("Not saved", "Chưa lưu được"), L("Could not write the receipt file to Documents\\StudyCafe\\HoaDon. Check that the folder is not read-only and the disk is not full, then press Save again.", "Không ghi được file phiếu vào Documents\\StudyCafe\\HoaDon. Kiểm tra thư mục không bị khóa ghi và ổ đĩa còn chỗ, rồi bấm Lưu lại."));
        }
    }

    /// Phiếu thanh toán dạng chữ, rộng 42 ký tự (vừa giấy in nhiệt 80 mm).
    static string BuildReceipt(CheckoutPreview p, List<BillLine> lines, decimal due,
                               string methodText, decimal? cash, int billId, DateTime paidAt,
                               string? code, decimal voucherAmount, bool unusedLost)
    {
        const int W = 42;
        var sb = new StringBuilder();
        string Center(string t) => t.Length >= W ? t : new string(' ', (W - t.Length) / 2) + t;
        void Line(string left, string right)
        {
            if (left.Length + right.Length + 1 > W) { sb.AppendLine(left); sb.AppendLine(right.PadLeft(W)); }
            else sb.AppendLine(left + right.PadLeft(W - left.Length));
        }
        var rule = new string('-', W);

        sb.AppendLine(Center("STUDY CAFÉ"));
        sb.AppendLine(Center(L($"RECEIPT #{billId}", $"HÓA ĐƠN #{billId}")));
        sb.AppendLine(rule);
        Line(L("Date", "Ngày"), paidAt.ToString("dd/MM/yyyy HH:mm"));
        Line(L("Cashier", "Thu ngân"), AppState.StaffName);
        Line(L("Seat", "Chỗ"), p.SpotName);
        Line(L("Customer", "Khách"), CustomerText(p.Customer));
        Line(L("Time", "Thời gian"), $"{p.CheckIn:HH:mm} - {paidAt:HH:mm}");
        sb.AppendLine(rule);
        Line($"{L("Seat", "Tiền chỗ")} ({AppState.Duration(TimeSpan.FromMinutes(p.MinutesCharged))})", AppState.Money(p.SeatFee));
        if (p.PlanId != null)
            sb.AppendLine(p.PlanHoursLeft == null
                ? L($"  {p.PlanName}: day pass", $"  {p.PlanName}: gói ngày")
                : L($"  {p.PlanName}: -{p.PlanHoursUsed:0.#}h", $"  {p.PlanName}: trừ {p.PlanHoursUsed:0.#} giờ"));
        foreach (var item in lines)
            Line($"{item.Quantity} x {item.Name}", AppState.Money(item.Price * item.Quantity));
        sb.AppendLine(rule);
        Line(L("Subtotal", "Tạm tính"), AppState.Money(p.Subtotal));
        if (code != null) Line($"Voucher {code}", "-" + AppState.Money(voucherAmount));
        else if (p.PromoAmount > 0) Line(L($"Promo: {p.PromoName}", $"KM: {p.PromoName}"), "-" + AppState.Money(p.PromoAmount));
        if (unusedLost) sb.AppendLine(L("  Unused voucher value is not refunded.", "  Phần dư voucher không hoàn lại."));
        Line(L("TOTAL", "TỔNG CỘNG"), AppState.Money(due));
        Line(L("Paid by", "Hình thức"), methodText);
        if (cash is { } c && c >= due)
        {
            Line(L("Cash", "Khách đưa"), AppState.Money(c));
            Line(L("Change", "Tiền thối"), AppState.Money(c - due));
        }
        sb.AppendLine(rule);
        sb.AppendLine(Center(L("Thank you, see you again!", "Cảm ơn quý khách, hẹn gặp lại!")));
        return sb.ToString();
    }

    // =====================================================================
    // HÀM PHỤ
    // =====================================================================
    static Border Card(View content)
    {
        var card = Theme.CardBox(content, padding: new Thickness(28));
        card.WidthRequest = 900;
        card.HorizontalOptions = LayoutOptions.Center;
        card.VerticalOptions = LayoutOptions.Center;
        return card;
    }

    static View Row(string left, string right, bool bold = false)
    {
        var grid = new Grid { ColumnSpacing = 10, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        var l = Theme.BodyLabel(left, 13.5);
        var r = Theme.BodyLabel(right, 13.5);
        if (bold) l.FontFamily = r.FontFamily = Theme.FontSemiBold;
        grid.Add(l, 0, 0);
        grid.Add(r, 1, 0);
        return grid;
    }

    static BoxView Divider() => new() { HeightRequest = 1, Color = Theme.Divider };

    static string CustomerText(string? name) => name ?? L("Walk-in", "Khách vãng lai");

    static string MethodText(string code)
    {
        var m = Methods.First(x => x.Code == code);
        return L(m.En, m.Vi);
    }
}
