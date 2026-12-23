namespace StudyCafe_Ver1;

/// <summary>
/// DOANH THU & THỐNG KÊ (UPD1.2 C4, chỉ quản lý). Theo ngày / tuần / tháng: tách tiền chỗ, tiền món tại chỗ,
/// giảm giá (khuyến mãi + giảm tay), đơn quầy, bán gói; 10 món bán chạy; giờ cao điểm (lượt vào ngồi + đơn quầy).
/// Chỉ tính hóa đơn đã thanh toán.
/// </summary>
public class ReportsPage : AppPage
{
    protected override string NavKey => "reports";

    static string period = "day";   // day / week / month
    static int offset;              // 0 = hôm nay / tuần này / tháng này, -1 = kỳ trước...

    protected override async Task<IEnumerable<View>> BuildBodyAsync()
    {
        if (!AppState.InManager) return OwnerOnly();
        var (from, to, title) = Range();
        var revenue = Db.RevenueAsync(from, to);
        var top = Db.TopItemsAsync(from, to);
        var peak = Db.PeakHoursAsync(from, to);
        var week = Db.WeekAsync();
        await Task.WhenAll(revenue, top, peak, week);
        return new View[] { HeaderCard(title), SplitCard(revenue.Result), WeeklyRevenueCard(week.Result), Columns((1, TopCard(top.Result)), (1, PeakCard(peak.Result))) };
    }

    static (DateTime From, DateTime To, string Title) Range()
    {
        var today = DateTime.Today;
        switch (period)
        {
            case "week":
                var mon = Db.Monday(today).AddDays(7 * offset);
                return (mon, mon.AddDays(7), $"{mon:dd/MM} – {mon.AddDays(6):dd/MM/yyyy}");
            case "month":
                var first = new DateTime(today.Year, today.Month, 1).AddMonths(offset);
                return (first, first.AddMonths(1), first.ToString("MM/yyyy"));
            default:
                var day = today.AddDays(offset);
                return (day, day.AddDays(1), day.ToString("dddd dd/MM/yyyy", AppState.Culture));
        }
    }

    View HeaderCard(string title)
    {
        var tabs = Theme.ChipRow(3);
        foreach (var (key, text) in new[] { ("day", L("Day", "Ngày")), ("week", L("Week", "Tuần")), ("month", L("Month", "Tháng")) })
        {
            var chip = Theme.Chip(text, period == key);
            chip.Clicked += async (s, e) => { (period, offset) = (key, 0); await ReloadAsync(); };
            Theme.Place(tabs, chip);
        }
        tabs.WidthRequest = 330;
        var prev = Theme.SmallButton("◀", primary: false);
        prev.Clicked += async (s, e) => { offset--; await ReloadAsync(); };
        var next = Theme.SmallButton("▶", primary: false);
        next.IsEnabled = offset < 0;
        next.Clicked += async (s, e) => { if (offset < 0) { offset++; await ReloadAsync(); } };
        var nav = new HorizontalStackLayout { Spacing = 8, Children = { prev, Cell(title, true), next } };

        var grid = new Grid { ColumnSpacing = 20, ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        grid.Add(Theme.HeadingLabel(L("Revenue & stats", "Doanh thu & thống kê")), 0, 0);
        grid.Add(tabs, 2, 0);
        return Theme.CardBox(new VerticalStackLayout { Spacing = 12, Children = { grid, nav } });
    }

    static View WeeklyRevenueCard(List<DayRevenue> week)
    {
        decimal max = Math.Max(1, week.Max(d => d.Amount)); // cả tuần chưa có doanh thu thì không chia cho 0
        string[] dayNames = AppState.IsEnglish
            ? new[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" }
            : new[] { "T2", "T3", "T4", "T5", "T6", "T7", "CN" };

        var chart = new Grid { ColumnSpacing = 10, HeightRequest = 150 };
        foreach (var day in week)
        {
            chart.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            var bar = new BoxView
            {
                HeightRequest = (double)(day.Amount / max) * 115,
                CornerRadius = 10,
                Color = day.DayIndex == Db.TodayIndex ? Theme.Accent : Theme.BarLight
            };
            var label = Theme.MutedLabel(dayNames[day.DayIndex], 11);
            label.HorizontalOptions = LayoutOptions.Center;
            var column = new VerticalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.End, Children = { bar, label } };
            ToolTipProperties.SetText(column, $"{dayNames[day.DayIndex]}: {AppState.Money(day.Amount)}");
            chart.Add(column, day.DayIndex, 0);
        }

        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 16,
            Children = { CardHeader(L("This week's revenue", "Doanh thu tuần này")), chart }
        }, padding: new Thickness(22));
    }

    static View SplitCard(RevenueSplit r)
    {
        var tiles = new (string Label, decimal Value, bool Minus)[]
        {
            (L("Seat time", "Tiền chỗ"), r.Seat, false),
            (L("Items at seats", "Tiền món tại chỗ"), r.Items, false),
            (L("Discounts", "Giảm giá & KM"), r.Discount, true),
            (L("Counter orders", "Đơn quầy"), r.Counter, false),
            (L("Plans sold", "Bán gói"), r.Plans, false),
        };
        var grid = new Grid { ColumnSpacing = 12 };
        for (int i = 0; i <= tiles.Length; i++) grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (int i = 0; i < tiles.Length; i++)
            grid.Add(Tile(tiles[i].Label, (tiles[i].Minus && tiles[i].Value > 0 ? "−" : "") + AppState.Money(tiles[i].Value), Theme.Bg), i, 0);
        grid.Add(Tile(L("Total collected", "Tổng thu"), AppState.Money(r.Total), Theme.Soft), tiles.Length, 0);
        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 12,
            Children =
            {
                grid,
                Theme.MutedLabel(L($"{r.Sessions} paid seat sessions. Seat time + items − discounts + counter orders + plans = total.",
                                   $"{r.Sessions} lượt ngồi đã thanh toán. Tiền chỗ + tiền món − giảm giá + đơn quầy + bán gói = tổng thu."), 12.5)
            }
        });
    }

    static View Tile(string label, string value, Color background) => Theme.CardBox(new VerticalStackLayout
    {
        Spacing = 6,
        Children = { Theme.MutedLabel(label, 12.5), new Label { Text = value, FontFamily = Theme.FontBold, FontSize = 18, TextColor = Theme.Text } }
    }, background, 18, new Thickness(14));

    static View TopCard(List<TopItem> items)
    {
        var list = new VerticalStackLayout { Spacing = 10, Children = { CardHeader(L("Top 10 items", "10 món bán chạy")) } };
        int max = items.Count == 0 ? 1 : items.Max(i => i.Count);
        foreach (var item in items)
            list.Add(new VerticalStackLayout
            {
                Spacing = 4,
                Children = { Columns((3, Cell(item.Name)), (1, Cell($"{item.Count}", true))), Theme.ProgressBarView((double)item.Count / max, 6) }
            });
        if (items.Count == 0) list.Add(Theme.EmptyState(L("No items sold in this period.", "Kỳ này chưa bán món nào."), 13));
        return Theme.CardBox(list);
    }

    static View PeakCard(Dictionary<int, int> byHour)
    {
        var list = new VerticalStackLayout { Spacing = 6, Children = { CardHeader(L("Peak hours", "Giờ cao điểm")) } };
        list.Add(Theme.MutedLabel(L("Check-ins + counter orders per hour.", "Lượt vào ngồi + đơn quầy theo từng giờ."), 12.5));
        int max = byHour.Count == 0 ? 1 : byHour.Values.Max();
        int first = Math.Min(7, byHour.Count == 0 ? 7 : byHour.Keys.Min()), last = Math.Max(22, byHour.Count == 0 ? 22 : byHour.Keys.Max());
        for (int h = first; h <= last; h++)
        {
            int count = byHour.GetValueOrDefault(h);
            var bar = Theme.ProgressBarView((double)count / max, 10);
            bar.VerticalOptions = LayoutOptions.Center;
            list.Add(Columns((0.6, Cell($"{h:00}:00", count == max && count > 0)), (4, bar), (0.5, Cell(count.ToString()))));
        }
        return Theme.CardBox(list);
    }
}
