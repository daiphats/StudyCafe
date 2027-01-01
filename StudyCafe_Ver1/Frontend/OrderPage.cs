using System.Globalization;
using System.Text;

namespace StudyCafe_Ver1;

/// <summary>GỌI MÓN, hai chế độ (UPD1.2 B2):
/// - Ghi vào chỗ đang ngồi: chọn chỗ đang ngồi → chọn món → thêm vào hóa đơn đang mở của phiên đó.
/// - Đơn quầy (B3): khách chỉ mua đồ → chọn món → thanh toán ngay → phát thẻ rung → theo dõi pha chế đến khi giao.</summary>
public class OrderPage : AppPage
{
    protected override string NavKey => "order";

    /// Trang khác gọi sang với sẵn chỗ cần gọi món.
    public static int? PreselectSpot { get; set; }

    /// Chế độ đang chọn, giữ khi rời trang rồi quay lại.
    static bool counterMode;

    int? sessionId;
    readonly List<CartLine> cart = [];
    bool saving; // đang ghi giỏ vào database: chưa nhận thay đổi giỏ, kẻo món vừa bấm bị xóa theo giỏ cũ
    List<Session> sessions = [];
    List<Dish> menu = [];
    List<BillLine> bill = [];
    List<CounterOrder> counterOrders = [];
    Dictionary<int, int> sold = [];
    ContentView cartBox = new(), sessionsBox = new(), menuBox = new(), gridBox = new(), modeBox = new();

    // Bộ lọc thực đơn
    string search = "", category = "", sort = "best";
    int searchVersion;
    string payMethod = "TienMat";
    VoucherState voucher = new();   // chỉ cho đơn quầy

    protected override void ResetState()
    {
        cart.Clear();
        voucher = new();
    }
    List<VoucherBatch> batches = [];

    /// Ghi chú nhanh dạng chip (B2), bấm lần nữa để bỏ. Vẫn giữ ô ghi chú tự do.
    static readonly (string En, string Vi)[] QuickNotes =
        [("Less ice", "Ít đá"), ("No ice", "Không đá"), ("Less sugar", "Ít đường"), ("No sugar", "Không đường"), ("Size L", "Size L")];

    protected override async Task<IEnumerable<View>> BuildBodyAsync()
    {
        Title = "Order";
        // UPD1.2 A4: truy vấn độc lập chạy song song; thực đơn có cache 30 giây trong Db.MenuAsync
        var sessionsTask = Db.SessionsAsync();
        var menuTask = Db.MenuAsync();
        var soldTask = Db.SoldLastWeekAsync();
        var counterTask = Db.CounterOrdersAsync();
        var batchTask = Db.VoucherBatchesAsync();
        await Task.WhenAll(sessionsTask, menuTask, soldTask, counterTask, batchTask);
        batches = batchTask.Result;
        sessions = sessionsTask.Result;
        menu = menuTask.Result;
        var gone = Rules.RefreshCart(cart, menu);
        if (gone.Count > 0)
            NextToast = L($"Removed, no longer sold: {string.Join(", ", gone)}", $"Đã bỏ khỏi giỏ vì ngừng bán: {string.Join(", ", gone)}");
        sold = soldTask.Result;
        counterOrders = counterTask.Result;

        if (PreselectSpot is { } spot)
        {
            counterMode = false; // gọi sang từ một chỗ đang ngồi thì luôn ghi vào chỗ đó
            Select(sessions.FirstOrDefault(s => s.SpotId == spot)?.Id);
            PreselectSpot = null;
        }
        if (!sessions.Any(s => s.Id == sessionId)) Select(sessions.FirstOrDefault()?.Id);
        bill = sessionId is { } id ? await Db.BillAsync(id) : [];

        sessionsBox = new ContentView();
        menuBox = new ContentView();
        gridBox = new ContentView();
        cartBox = new ContentView();
        modeBox = new ContentView();
        ShowColumns();
        return new View[]
        {
            modeBox,
            Columns((1, sessionsBox), (2, menuBox), (1.3, Theme.CardBox(cartBox, padding: new Thickness(22))))
        };
    }

    void ShowColumns()
    {
        modeBox.Content = ModeSwitch();
        sessionsBox.Content = counterMode ? CounterOrdersCard() : SessionsCard();
        menuBox.Content = MenuCard();
        cartBox.Content = CartContent();
    }

    /// B2: công tắc "Ghi vào chỗ đang ngồi" / "Đơn quầy" ở đầu trang. Giỏ món giữ nguyên khi đổi chế độ.
    View ModeSwitch()
    {
        var toggle = Theme.Segmented(L("Add to a seat", "Ghi vào chỗ đang ngồi"), L("Counter order", "Đơn quầy"), !counterMode,
            () => { counterMode = false; ShowColumns(); },
            () => { counterMode = true; ShowColumns(); });
        toggle.HorizontalOptions = LayoutOptions.Start;
        var hint = Theme.MutedLabel(counterMode
            ? L("Customer only buys items: pay now, hand out a buzzer.", "Khách chỉ mua đồ: thanh toán ngay, phát thẻ rung.")
            : L("Customer is sitting: items go on the seat's bill, paid at check-out.", "Khách đang ngồi: món ghi vào hóa đơn của chỗ, trả khi check-out."));
        hint.VerticalOptions = LayoutOptions.Center;
        return new HorizontalStackLayout { Spacing = 14, Children = { toggle, hint } };
    }

    /// UPD1.2 A4: bấm chọn chỗ khác chỉ đọc hóa đơn của chỗ đó và vẽ lại 3 cột, không tải lại cả trang.
    async Task SelectSessionAsync(int id)
    {
        if (saving || id == sessionId) return;
        Select(id);
        List<BillLine> lines = [];
        try { lines = await Db.BillAsync(id); }
        catch (Exception ex) { await Dialogs.AlertAsync(this, L("Not done", "Chưa thực hiện được"), Db.Describe(ex)); }
        if (sessionId != id) return; // bấm nhanh sang chỗ khác thì bỏ kết quả cũ
        bill = lines;
        ShowColumns();
    }

    /// Đổi phiên thì bỏ giỏ cũ để không gọi nhầm cho bàn khác.
    void Select(int? id)
    {
        if (sessionId != id) cart.Clear();
        sessionId = id;
    }

    // ===== CHỖ ĐANG NGỒI =====
    View SessionsCard()
    {
        var list = new VerticalStackLayout { Spacing = 10, Children = { CardHeader(L("Open sessions", "Chỗ đang có khách")) } };
        foreach (var session in sessions)
        {
            bool active = session.Id == sessionId;
            var color = active ? Colors.White : Theme.Text;
            var item = Theme.CardBox(new VerticalStackLayout
            {
                Children =
                {
                    new Label { Text = session.SpotName, FontFamily = Theme.FontSemiBold, FontSize = 14, TextColor = color },
                    new Label { Text = $"{CustomerText(session.Customer)} · {session.CheckIn:HH:mm}", FontFamily = Theme.FontRegular, FontSize = 12, TextColor = color }
                }
            }, active ? Theme.Accent : Theme.Bg, radius: 16, padding: new Thickness(14, 10));
            item.MinimumHeightRequest = 48;
            SemanticProperties.SetDescription(item, session.SpotName);
            Theme.OnTap(item, async () => await SelectSessionAsync(session.Id));
            list.Add(item);
        }
        if (sessions.Count == 0)
            list.Add(Theme.EmptyState(L("Nobody has checked in. Check in a customer on the Dashboard first, or switch to Counter order.",
                                        "Chưa có khách nào. Hãy check-in ở trang Tổng quan trước, hoặc chuyển sang Đơn quầy.")));
        return Theme.CardBox(list, padding: new Thickness(22));
    }

    // ===== ĐƠN ĐANG PHA (B3) =====
    View CounterOrdersCard()
    {
        var refresh = Theme.SmallButton(L("Refresh", "Tải lại"), primary: false);
        refresh.BackgroundColor = Theme.Bg;
        refresh.Clicked += async (s, e) => await ReloadAsync();
        var list = new VerticalStackLayout { Spacing = 10, Children = { CardHeader(L("Being prepared", "Đơn đang pha"), refresh) } };

        foreach (var order in counterOrders)
        {
            var (badge, badgeColor, next, nextLabel) = order.State switch
            {
                "Cho" => (L("Waiting", "Chờ pha"), Theme.Reserved, "DangLam", L("Start", "Bắt đầu pha")),
                "DangLam" => (L("Preparing", "Đang pha"), Theme.Soft, "Xong", L("Done", "Xong")),
                _ => (L("Ready", "Xong, chờ lấy"), Theme.Accent, "DaGiao", L("Handed over", "Đã giao")),
            };
            var buzzer = new Label
            {
                Text = L($"Buzzer {order.Buzzer}", $"Thẻ {order.Buzzer}"),
                FontFamily = Theme.FontSemiBold, FontSize = 18, TextColor = Theme.Text, VerticalOptions = LayoutOptions.Center
            };
            var head = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            head.Add(buzzer, 0, 0);
            head.Add(Theme.Badge(badge, badgeColor, order.State == "Xong" ? Colors.White : Theme.Text), 1, 0);

            var action = Theme.PrimaryButton(nextLabel);
            action.OnSave(async () =>
            {
                action.IsEnabled = false;
                await TryAsync(() => Db.SetBrewStateAsync(order.BillId, next));
            });

            list.Add(Theme.CardBox(new VerticalStackLayout
            {
                Spacing = 6,
                Children =
                {
                    head,
                    Theme.BodyLabel(order.Items, 13),
                    Theme.MutedLabel($"{order.CreatedAt:HH:mm} · {AppState.Money(order.Total)}", 12),
                    action
                }
            }, Theme.Bg, radius: 16, padding: new Thickness(14, 10)));
        }
        if (counterOrders.Count == 0)
            list.Add(Theme.MutedLabel(L("No counter orders waiting.", "Không có đơn quầy nào đang chờ.")));
        return Theme.CardBox(list, padding: new Thickness(22));
    }

    // ===== THỰC ĐƠN (B2) =====
    View MenuCard()
    {
        gridBox = new ContentView(); // tạo mới mỗi lần: gắn lại ô cũ vào thẻ mới làm WinUI văng app
        var searchBox = new Entry { Text = search, Placeholder = L("Search, e.g. ca phe", "Tìm món, VD: ca phe") };
        searchBox.TextChanged += async (s, e) =>
        {
            search = e.NewTextValue ?? "";
            int version = ++searchVersion;
            await Task.Delay(250); // chờ ngừng gõ rồi mới lọc lại lưới món
            if (version == searchVersion) ShowGrid();
        };

        var sorts = Theme.ChipRow(4);
        foreach (var (key, label) in new[] { ("best", L("Best sellers", "Bán chạy")), ("priceup", L("Price ↑", "Giá tăng")),
                                             ("pricedown", L("Price ↓", "Giá giảm")), ("name", L("Name A–Z", "Tên A–Z")) })
        {
            var chip = Theme.Chip(label, sort == key);
            chip.Clicked += (s, e) => { sort = key; menuBox.Content = MenuCard(); };
            Theme.Place(sorts, chip);
        }

        var tabs = Theme.ChipRow(3);
        foreach (var name in new[] { "" }.Concat(menu.Select(d => d.Category).Distinct()))
        {
            var chip = Theme.Chip(name.Length == 0 ? L("All", "Tất cả") : name, category == name);
            chip.Clicked += (s, e) => { category = name; menuBox.Content = MenuCard(); };
            Theme.Place(tabs, chip);
        }

        ShowGrid();
        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 12,
            Children =
            {
                CardHeader(L("Menu", "Thực đơn")),
                Theme.Field(L("Search (accents and case don't matter)", "Tìm món (gõ có dấu hay không đều được)"), searchBox),
                Labeled(L("Sort", "Sắp xếp"), sorts),
                tabs,
                gridBox
            }
        }, padding: new Thickness(22));
    }

    static View Labeled(string label, View content) =>
        new VerticalStackLayout { Spacing = 6, Children = { Theme.FieldLabel(label), content } };

    /// Lọc + sắp xếp rồi vẽ lại riêng lưới món (không vẽ lại ô tìm kiếm nên không mất chỗ đang gõ).
    void ShowGrid()
    {
        var key = Fold(search.Trim());
        IEnumerable<Dish> dishes = menu.Where(d => (category.Length == 0 || d.Category == category)
                                                   && (key.Length == 0 || Fold(d.Name).Contains(key) || Fold(d.Category).Contains(key)));
        dishes = sort switch
        {
            "priceup" => dishes.OrderBy(d => d.Price).ThenBy(d => d.Name),
            "pricedown" => dishes.OrderByDescending(d => d.Price).ThenBy(d => d.Name),
            "name" => dishes.OrderBy(d => d.Name, StringComparer.Create(AppState.Culture, true)),
            _ => dishes.OrderByDescending(d => sold.GetValueOrDefault(d.Id)) // thứ tự cũ giữ nguyên khi bằng nhau
        };
        var list = dishes.ToList();

        const int perRow = 3;
        var grid = new Grid { ColumnSpacing = 10, RowSpacing = 10 };
        for (int c = 0; c < perRow; c++) grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (int i = 0; i < list.Count; i++)
        {
            if (i % perRow == 0) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            grid.Add(DishCard(list[i]), i % perRow, i / perRow);
        }
        gridBox.Content = list.Count > 0 ? grid
            : Theme.EmptyState(L("No items match. Try another word or pick All.", "Không có món nào khớp. Thử từ khác hoặc chọn Tất cả."));
    }

    View DishCard(Dish dish)
    {
        View picture = dish.Image is { Length: > 0 } file
            ? new Image { Source = file, Aspect = Aspect.AspectFill, HeightRequest = 80 }
            : Theme.ImagePlaceholder(80, iconSize: 18);
        var name = Theme.BodyLabel(dish.Name);
        name.FontFamily = Theme.FontSemiBold;
        name.MaxLines = 2;
        name.LineBreakMode = LineBreakMode.TailTruncation;
        var price = Theme.MutedLabel(AppState.Money(dish.Price), 14);

        var add = Theme.PrimaryButton(L("+ Add", "+ Thêm"));
        add.IsEnabled = counterMode || sessionId != null;
        add.Clicked += (s, e) => AddToCart(dish);
        SemanticProperties.SetDescription(add, $"{L("Add", "Thêm")} {dish.Name}");

        return Theme.CardBox(new VerticalStackLayout { Spacing = 6, Children = { picture, name, price, add } },
                             Theme.Bg, radius: 16, padding: new Thickness(10));
    }

    /// Bỏ dấu + chữ thường: "Cà phê Đá" → "ca phe da" (B2: tìm không phân biệt dấu và hoa thường).
    static string Fold(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(ch);
        return sb.ToString();
    }

    static View Row(string title, string subtitle, View right)
    {
        var info = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            Children = { Theme.BodyLabel(title), Theme.MutedLabel(subtitle, 12) }
        };
        right.VerticalOptions = LayoutOptions.Center;
        var grid = new Grid { ColumnSpacing = 10, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        grid.Add(info, 0, 0);
        grid.Add(right, 1, 0);
        return Theme.CardBox(grid, Theme.Bg, radius: 16, padding: new Thickness(14, 8, 10, 8));
    }

    // ===== GIỎ MÓN & HÓA ĐƠN =====
    void AddToCart(Dish dish)
    {
        if (saving) return;
        // Gộp vào dòng cùng món chưa ghi chú; dòng đã có ghi chú giữ riêng
        var line = cart.FirstOrDefault(c => c.Dish.Id == dish.Id && c.Note.Length == 0);
        if (line == null) cart.Add(new CartLine(dish));
        else line.Quantity++;
        cartBox.Content = CartContent();
    }

    View CartContent()
    {
        var session = sessions.FirstOrDefault(s => s.Id == sessionId);
        var title = counterMode ? L("New counter order", "Đơn quầy mới")
                  : session == null ? L("New order", "Món đang chọn") : $"{L("New order", "Món đang chọn")} · {session.SpotName}";
        var box = new VerticalStackLayout { Spacing = 10, Children = { CardHeader(title) } };

        foreach (var line in cart)
        {
            var minus = Theme.SmallButton("−", primary: false);
            minus.Clicked += (s, e) => { if (saving) return; if (--line.Quantity == 0) cart.Remove(line); cartBox.Content = CartContent(); };
            SemanticProperties.SetDescription(minus, $"{L("Less", "Bớt")} {line.Dish.Name}");
            var plus = Theme.SmallButton("+", primary: false);
            plus.Clicked += (s, e) => { if (saving) return; line.Quantity++; cartBox.Content = CartContent(); };
            SemanticProperties.SetDescription(plus, $"{L("More", "Thêm")} {line.Dish.Name}");

            var quantity = Theme.BodyLabel(line.Quantity.ToString());
            quantity.VerticalOptions = LayoutOptions.Center;
            var stepper = new HorizontalStackLayout { Spacing = 8, Children = { minus, quantity, plus } };

            // B2: ghi chú nhanh dạng chip, lưu bằng chữ tiếng Việt cho quầy pha chế đọc thống nhất
            var chips = Theme.ChipRow(2);
            var parts = line.Note.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var (en, vi) in QuickNotes)
            {
                var chip = Theme.Chip(L(en, vi), parts.Contains(vi));
                chip.Clicked += (s, e) => { line.Note = Rules.ToggleNote(line.Note, vi); cartBox.Content = CartContent(); };
                Theme.Place(chips, chip);
            }

            var note = new Entry { Text = line.Note, Placeholder = L("Other note", "Ghi chú khác"), MaxLength = 200 };
            note.TextChanged += (s, e) => line.Note = e.NewTextValue ?? "";

            box.Add(Row(line.Dish.Name, AppState.Money(line.Dish.Price * line.Quantity), stepper));
            box.Add(chips);
            box.Add(Theme.Field(L("Note", "Ghi chú"), note));
        }
        if (cart.Count == 0) box.Add(Theme.EmptyState(L("Nothing selected yet. Press + Add on a dish.", "Chưa chọn món nào. Bấm + Thêm ở món cần gọi.")));

        var total = cart.Sum(c => c.Dish.Price * c.Quantity);
        if (cart.Count == 0) voucher = new(); // giỏ trống: bỏ mã đã nhập
        if (counterMode)
        {
            AddCounterPayment(box, total);
            return box;
        }

        var save = Theme.PrimaryButton($"{L("Add to bill", "Thêm vào hóa đơn")} · {AppState.Money(total)}");
        save.IsEnabled = session != null && cart.Count > 0;
        save.OnSave(async () =>
        {
            save.IsEnabled = false; // tránh bấm hai lần gọi hai lượt
            var id = session!.Id;
            saving = true;
            try { await TryAsync(async () => { Db.ForgetMenu(); await Db.AddToBillAsync(id, cart); cart.Clear(); }); }
            finally { saving = false; }
        });
        box.Add(save);

        if (session != null)
        {
            box.Add(new BoxView { HeightRequest = 1, Color = Theme.Divider });
            box.Add(CardHeader(L("Already ordered", "Đã gọi")));
            foreach (var item in bill)
            {
                var amount = Theme.BodyLabel(AppState.Money(item.Price * item.Quantity), 13);
                var detail = item.Note == null ? "" : item.Note;
                box.Add(Row($"{item.Quantity} × {item.Name}", detail, amount));
            }
            box.Add(Theme.HeadingLabel($"{L("Items total", "Tổng tiền món")}: {AppState.Money(bill.Sum(b => b.Price * b.Quantity))}"));
        }
        return box;
    }

    /// B3: đơn quầy thanh toán ngay rồi phát thẻ rung. Số tiền và số thẻ do SQL Server (sp_taodonquay) quyết định.
    void AddCounterPayment(VerticalStackLayout box, decimal total)
    {
        var methods = Theme.ChipRow(2);
        foreach (var (code, label) in new[] { ("TienMat", L("Cash", "Tiền mặt")), ("ChuyenKhoan", L("Bank transfer", "Chuyển khoản")), ("The", L("Card", "Thẻ")) })
        {
            var chip = Theme.Chip(label, payMethod == code);
            chip.Clicked += (s, e) => { payMethod = code; cartBox.Content = CartContent(); };
            Theme.Place(methods, chip);
        }
        box.Add(Labeled(L("Payment", "Thanh toán"), methods));

        // Voucher: giỏ đổi sau khi áp mã thì xem trước lại rồi mới cho thanh toán
        void Redraw() => cartBox.Content = CartContent();
        bool stale = voucher.Code != null && voucher.Total != total;
        if (stale && !voucher.Checking)
            Dispatcher.Dispatch(async () =>
            {
                if (voucher.Code is { } code && !voucher.Checking) { await VoucherBox.CheckAsync(voucher, code, cart.Sum(c => c.Dish.Price * c.Quantity)); Redraw(); }
            });
        var discount = voucher.Code != null && !stale ? voucher.Preview!.Amount : 0;
        var due = total - discount;
        if (cart.Count > 0) box.Add(Labeled("Voucher", VoucherBox.Build(voucher, total, batches, Redraw)));
        if (discount > 0) box.Add(Theme.MutedLabel($"{L("Items", "Tiền món")} {AppState.Money(total)} − voucher {AppState.Money(discount)}", 12.5));
        box.Add(Theme.HeadingLabel($"{L("Total", "Tổng tiền")}: {AppState.Money(due)}"));

        var pay = Theme.PrimaryButton($"{L("Pay & give buzzer", "Thanh toán & phát thẻ")} · {AppState.Money(due)}");
        pay.HeightRequest = 52;
        pay.IsEnabled = cart.Count > 0 && !stale;
        pay.OnSave(async () =>
        {
            var code = discount > 0 ? voucher.Code : null; // đơn 0đ: không gửi mã, mã còn nguyên
            var batch = batches.FirstOrDefault(b => b.Id == voucher.Preview?.BatchId);
            var voucherText = code == null ? "" : $"\nVoucher {code}: -{AppState.Money(discount)}"
                + (batch is { Kind: "SoTien" } && batch.Value > total ? L("\nThe unused part is not refunded.", "\nPhần dư của voucher không hoàn lại.") : "");
            var methodText = payMethod switch { "ChuyenKhoan" => L("Bank transfer", "Chuyển khoản"), "The" => L("Card", "Thẻ"), _ => L("Cash", "Tiền mặt") };
            var items = string.Join("\n", cart.Select(c => $"{c.Quantity} × {c.Dish.Name}{(c.Note.Trim().Length > 0 ? $" ({c.Note.Trim()})" : "")}"));
            if (!await Dialogs.ConfirmAsync(this, L("Take payment?", "Thu tiền đơn quầy?"),
                    $"{items}{voucherText}\n\n{L("Total", "Tổng tiền")}: {AppState.Money(due)} · {methodText}",
                    L("Paid", "Đã thu tiền"), L("Back", "Quay lại"))) return;

            pay.IsEnabled = false;
            saving = true;
            Db.ForgetMenu(); // giá vừa đổi thì lần tải lại dưới đây lấy giá mới
            try
            {
                var (_, buzzer) = await Db.CreateCounterOrderAsync(cart, payMethod, due, code);
                cart.Clear();
                voucher = new();
                await Dialogs.AlertAsync(this, L("Order created", "Đã tạo đơn"),
                    L($"Give the customer buzzer number {buzzer}.", $"Phát cho khách thẻ rung số {buzzer}."));
            }
            catch (Exception ex)
            {
                await Dialogs.AlertAsync(this, L("Not done", "Chưa thực hiện được"), Db.Describe(ex));
                if (await AppPage.HandleStaffDisabledAsync(ex)) return;
                if (voucher.Code is { } applied) await VoucherBox.CheckAsync(voucher, applied, total); // mã có thể vừa bị dùng
            }
            finally { saving = false; }
            await ReloadAsync();
        }, L("Paying…", "Đang thanh toán…"));
        box.Add(pay);
    }
}
