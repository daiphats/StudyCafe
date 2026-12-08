namespace StudyCafe_Ver1;

/// <summary>Hộp check-in cho khách đến thẳng: bấm chọn chỗ trống trên sơ đồ, nhập SĐT hoặc để trống (vãng lai).
/// Khách đã đặt trước thì check-in từ lịch đặt.</summary>
public class CheckInPage : ContentPage
{
    static string L(string en, string vi) => AppState.L(en, vi);

    readonly IReadOnlyList<Spot> spots;
    readonly HashSet<int> free;
    readonly ContentView map = new();
    readonly Button confirm = Theme.PrimaryButton("Check-in");
    int? selected;

    public CheckInPage(IReadOnlyList<Spot> spots, int? spotId, Func<Task> onDone)
    {
        this.spots = spots;
        free = spots.Where(s => s.Status == SeatStatus.Available).Select(s => s.Id).ToHashSet();
        selected = spotId is { } id && free.Contains(id) ? id : null;
        BackgroundColor = Theme.Bg;

        var customer = new CustomerInput("", "", optional: true);
        ShowMap();

        confirm.Clicked += async (s, e) =>
        {
            if (selected is not { } chosen) return;
            confirm.IsEnabled = false;
            try
            {
                await Db.CheckInAsync(chosen, customer.Phone, customer.Name);
                await Navigation.PopModalAsync();
                await onDone();
            }
            catch (Exception ex)
            {
                confirm.IsEnabled = true;
                await DisplayAlertAsync("Check-in", Db.Describe(ex), "OK");
            }
        };

        var close = Theme.OutlineButton(L("Close", "Đóng"));
        close.Clicked += async (s, e) => await Navigation.PopModalAsync();

        var header = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        header.Add(Theme.HeadingLabel("Check-in"), 0, 0);
        header.Add(SpotPicker.Legend(), 1, 0);

        var card = Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 18,
            Children =
            {
                header,
                map,
                customer.View,
                new HorizontalStackLayout { Spacing = 10, Children = { confirm, close } }
            }
        }, padding: new Thickness(28));
        card.WidthRequest = 780;
        card.HorizontalOptions = LayoutOptions.Center;
        card.VerticalOptions = LayoutOptions.Center;

        Content = new ScrollView { Content = new Grid { Padding = new Thickness(24), Children = { card } } };
    }

    void ShowMap()
    {
        void Pick(int id) { selected = id; ShowMap(); }

        map.Content = new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                Theme.FieldLabel(L("Shared seating", "Chỗ ngồi chung")),
                SpotPicker.Build(spots.Where(s => !s.IsRoom).ToList(), free, selected, Pick),
                Theme.FieldLabel(L("Study rooms", "Phòng học nhóm")),
                SpotPicker.Build(spots.Where(s => s.IsRoom).ToList(), free, selected, Pick)
            }
        };
        var name = spots.FirstOrDefault(s => s.Id == selected)?.Name;
        confirm.Text = name == null ? L("Pick a free seat", "Chọn một chỗ trống") : $"Check-in · {name}";
        confirm.IsEnabled = name != null;
    }
}
