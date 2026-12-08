namespace StudyCafe_Ver1;

/// <summary>Hộp thoại check-in cho khách đến thẳng (khách đã đặt thì check-in từ lịch đặt).</summary>
public class CheckInPage : ContentPage
{
    static string L(string en, string vi) => AppState.L(en, vi);

    public CheckInPage(IReadOnlyList<Spot> spots, int? spotId, Func<Task> onDone)
    {
        BackgroundColor = Theme.Bg;
        var free = spots.Where(s => s.Status == SeatStatus.Available).ToList();

        var spot = new Picker
        {
            ItemsSource = free.Select(s => $"{s.Name} · {AppState.Money(s.PricePerHour)}{L("/h", "/giờ")}").ToList(),
            SelectedIndex = free.FindIndex(s => s.Id == spotId)
        };
        var phone = new Entry { Keyboard = Keyboard.Telephone, MaxLength = 15 };
        var name = new Entry { MaxLength = 100 };

        var confirm = Theme.PrimaryButton("Check-in");
        confirm.Clicked += async (s, e) =>
        {
            if (spot.SelectedIndex < 0)
            {
                await DisplayAlertAsync("Check-in", L("Choose a seat or room.", "Hãy chọn chỗ hoặc phòng."), "OK");
                return;
            }
            confirm.IsEnabled = false;
            try
            {
                await Db.CheckInAsync(free[spot.SelectedIndex].Id, (phone.Text ?? "").Trim(), (name.Text ?? "").Trim());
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

        var card = Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 16,
            Children =
            {
                Theme.HeadingLabel("Check-in"),
                Theme.Field(L("Free seat or room", "Chỗ / phòng đang trống"), spot),
                Theme.Field(L("Customer phone (empty = walk-in)", "SĐT khách (bỏ trống = vãng lai)"), phone),
                Theme.Field(L("Name (new customers only)", "Họ tên (chỉ cần cho khách mới)"), name),
                new HorizontalStackLayout { Spacing = 10, Children = { confirm, close } }
            }
        }, padding: new Thickness(28));
        card.WidthRequest = 440;
        card.HorizontalOptions = LayoutOptions.Center;
        card.VerticalOptions = LayoutOptions.Center;

        Content = new ScrollView { Content = new Grid { Padding = new Thickness(24), Children = { card } } };
    }
}
