namespace StudyCafe_Ver1;

/// <summary>GỌI MÓN: chọn chỗ đang ngồi → chọn món → thêm vào hóa đơn đang mở của phiên đó.</summary>
public class OrderPage : AppPage
{
    protected override string NavKey => "order";

    /// Trang khác gọi sang với sẵn chỗ cần gọi món.
    public static int? PreselectSpot { get; set; }

    int? sessionId;
    readonly List<CartLine> cart = [];
    List<Session> sessions = [];
    List<Dish> menu = [];
    List<BillLine> bill = [];
    ContentView cartBox = new();

    protected override async Task<IEnumerable<View>> BuildBodyAsync()
    {
        Title = "Order";
        sessions = await Db.SessionsAsync();
        menu = await Db.MenuAsync();

        if (PreselectSpot is { } spot)
        {
            Select(sessions.FirstOrDefault(s => s.SpotId == spot)?.Id);
            PreselectSpot = null;
        }
        if (!sessions.Any(s => s.Id == sessionId)) Select(sessions.FirstOrDefault()?.Id);
        bill = sessionId is { } id ? await Db.BillAsync(id) : [];

        cartBox = new ContentView { Content = CartContent() };
        return new View[] { Columns((1, SessionsCard()), (1.6, MenuCard()), (1.4, Theme.CardBox(cartBox, padding: new Thickness(22)))) };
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
            SemanticProperties.SetDescription(item, session.SpotName);
            Theme.OnTap(item, async () => { Select(session.Id); await ReloadAsync(); });
            list.Add(item);
        }
        if (sessions.Count == 0)
            list.Add(Theme.MutedLabel(L("Nobody has checked in. Check in a customer on the Dashboard first.",
                                        "Chưa có khách nào. Hãy check-in ở trang Tổng quan trước.")));
        return Theme.CardBox(list, padding: new Thickness(22));
    }

    // ===== THỰC ĐƠN =====
    View MenuCard()
    {
        var list = new VerticalStackLayout { Spacing = 10, Children = { CardHeader(L("Menu", "Thực đơn")) } };
        foreach (var category in menu.GroupBy(d => d.Category))
        {
            list.Add(Theme.MutedLabel(category.Key));
            foreach (var dish in category)
            {
                var add = Theme.SmallButton(L("Add", "Thêm"), primary: true);
                add.IsEnabled = sessionId != null;
                add.Clicked += (s, e) => AddToCart(dish);
                SemanticProperties.SetDescription(add, $"{L("Add", "Thêm")} {dish.Name}");
                list.Add(Row(dish.Name, AppState.Money(dish.Price), add));
            }
        }
        return Theme.CardBox(list, padding: new Thickness(22));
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
        // Gộp vào dòng cùng món chưa ghi chú; dòng đã có ghi chú giữ riêng
        var line = cart.FirstOrDefault(c => c.Dish.Id == dish.Id && c.Note.Length == 0);
        if (line == null) cart.Add(new CartLine(dish));
        else line.Quantity++;
        cartBox.Content = CartContent();
    }

    View CartContent()
    {
        var session = sessions.FirstOrDefault(s => s.Id == sessionId);
        var box = new VerticalStackLayout
        {
            Spacing = 10,
            Children = { CardHeader(session == null ? L("New order", "Món đang chọn") : $"{L("New order", "Món đang chọn")} · {session.SpotName}") }
        };

        foreach (var line in cart)
        {
            var minus = Theme.SmallButton("−", primary: false);
            minus.Clicked += (s, e) => { if (--line.Quantity == 0) cart.Remove(line); cartBox.Content = CartContent(); };
            SemanticProperties.SetDescription(minus, $"{L("Less", "Bớt")} {line.Dish.Name}");
            var plus = Theme.SmallButton("+", primary: false);
            plus.Clicked += (s, e) => { line.Quantity++; cartBox.Content = CartContent(); };
            SemanticProperties.SetDescription(plus, $"{L("More", "Thêm")} {line.Dish.Name}");

            var quantity = Theme.BodyLabel(line.Quantity.ToString());
            quantity.VerticalOptions = LayoutOptions.Center;
            var stepper = new HorizontalStackLayout { Spacing = 8, Children = { minus, quantity, plus } };

            var note = new Entry { Text = line.Note, Placeholder = L("Note (less sugar...)", "Ghi chú (ít đường...)"), MaxLength = 200 };
            note.TextChanged += (s, e) => line.Note = e.NewTextValue ?? "";

            box.Add(Row(line.Dish.Name, AppState.Money(line.Dish.Price * line.Quantity), stepper));
            box.Add(Theme.Field(L("Note", "Ghi chú"), note));
        }
        if (cart.Count == 0) box.Add(Theme.MutedLabel(L("Nothing selected yet.", "Chưa chọn món nào.")));

        var save = Theme.PrimaryButton($"{L("Add to bill", "Thêm vào hóa đơn")} · {AppState.Money(cart.Sum(c => c.Dish.Price * c.Quantity))}");
        save.IsEnabled = session != null && cart.Count > 0;
        save.Clicked += async (s, e) =>
        {
            save.IsEnabled = false; // tránh bấm hai lần gọi hai lượt
            var id = session!.Id;
            await TryAsync(async () => { await Db.AddToBillAsync(id, cart); cart.Clear(); });
        };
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
}
