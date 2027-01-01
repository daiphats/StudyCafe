namespace StudyCafe_Ver1;

/// <summary>Hộp check-in cho khách đến thẳng: bấm chọn chỗ trống trên sơ đồ, nhập SĐT hoặc để trống (vãng lai).
/// Khách đã đặt trước thì check-in từ lịch đặt.</summary>
public class CheckInPage : ContentPage
{
    static string L(string en, string vi) => AppState.L(en, vi);

    readonly IReadOnlyList<Spot> spots;
    readonly HashSet<int> free;
    readonly ContentView map = new();
    readonly Label note = Theme.MutedLabel("", 12.5);
    readonly Button confirm = Theme.PrimaryButton("Check-in");
    readonly Picker leaveAt = new();
    readonly DateTime opened = DateTime.Now;
    List<DateTime?> leaveOptions = [];
    TimeSpan closing = TimeSpan.FromHours(23);
    int? selected;

    public CheckInPage(IReadOnlyList<Spot> spots, int? spotId, Func<Task> onDone)
    {
        this.spots = spots;
        free = spots.Where(s => s.Status == SeatStatus.Available).Select(s => s.Id).ToHashSet();
        selected = spotId is { } id && free.Contains(id) ? id : null;
        BackgroundColor = Theme.Bg;

        var customer = new CustomerInput("", "", optional: true);
        ShowMap();

        confirm.OnSave(async () =>
        {
            if (selected is not { } chosen) return;
            // Khách chỉ lưu được khi có SĐT: nhắc nhân viên thay vì lặng lẽ bỏ tên
            if (customer.Name.Length > 0 && customer.Phone.Length == 0)
            {
                await Dialogs.AlertAsync(this, "Check-in",
                    L("Enter the phone number to save this customer, or clear the name to check in as a walk-in.",
                      "Hãy nhập SĐT để lưu khách này, hoặc xóa tên để check-in khách vãng lai."));
                return;
            }
            confirm.IsEnabled = false;
            try
            {
                var leave = leaveAt.SelectedIndex >= 0 && leaveAt.SelectedIndex < leaveOptions.Count ? leaveOptions[leaveAt.SelectedIndex] : null;
                await Db.CheckInAsync(chosen, customer.Phone, customer.Name, leave);
                AppPage.NextToast = L("Checked in", "Đã check-in");
                await Navigation.PopModalAsync();
                await onDone();
            }
            catch (Exception ex)
            {
                confirm.IsEnabled = true;
                await Dialogs.AlertAsync(this, "Check-in", Db.Describe(ex));
                await AppPage.HandleStaffDisabledAsync(ex, this);
            }
        }, L("Checking in…", "Đang check-in…"));

        var close = Theme.OutlineButton(L("Close", "Đóng"));
        close.Clicked += async (s, e) => await Navigation.PopModalAsync();

        // UPD1.2 (mục 2.1): nhân viên không cần tự dò sơ đồ, app chọn chỗ chung trống đầu tiên không vướng lịch trong 2 giờ tới
        var auto = Theme.OutlineButton(L("Auto-assign a seat", "Xếp chỗ tự động"));
        auto.Clicked += (s, e) => AutoAssign();

        var header = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto) }
        };
        header.Add(Theme.HeadingLabel("Check-in"), 0, 0);
        header.Add(auto, 1, 0);
        header.Add(SpotPicker.Legend(), 2, 0);

        // UPD1.2 B4: giờ dự kiến về (mặc định +2 giờ, có "Chưa rõ"); danh sách giờ nạp sau khi biết giờ đóng cửa
        var leaveField = Theme.Field(L("Expected to leave at", "Giờ dự kiến về"), leaveAt);
        leaveField.WidthRequest = 260;
        leaveField.HorizontalOptions = LayoutOptions.Start;
        _ = LoadLeaveOptionsAsync();

        var card = Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 18,
            Children =
            {
                header,
                map,
                note,
                customer.View,
                leaveField
            }
        }, padding: new Thickness(28));
        card.WidthRequest = 780;
        card.HorizontalOptions = LayoutOptions.Center;
        card.VerticalOptions = LayoutOptions.Center;

        // hai nút nằm ngoài vùng cuộn để cửa sổ thấp vẫn thấy
        var actions = new HorizontalStackLayout
        {
            Spacing = 10, Padding = new Thickness(24, 12),
            HorizontalOptions = LayoutOptions.Center, Children = { confirm, close }
        };
        var page = new Grid { RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) } };
        page.Add(new ScrollView { Content = new Grid { Padding = new Thickness(24, 24, 24, 0), Children = { card } } }, 0, 0);
        page.Add(actions, 0, 1);
        Content = page;
    }

    async Task LoadLeaveOptionsAsync()
    {
        try { closing = (await Db.OpeningHoursAsync()).Close; } catch { /* lỗi đọc giờ mở cửa: dùng 23:00 như Db.OpeningHoursAsync */ }
        ShowLeaveOptions();
    }

    /// Các mốc +1 giờ … tới giờ đóng cửa hoặc lịch kế tiếp của chỗ đang chọn (muộn hơn thì sp_CheckIn từ chối, lỗi 50042),
    /// chọn sẵn +2 giờ; đổi chỗ thì giữ mốc đã chọn nếu còn dùng được. Database tự lấy giờ kết thúc lịch nếu khách check-in từ lịch đặt.
    void ShowLeaveOptions()
    {
        int before = leaveAt.SelectedIndex;
        var kept = before >= 0 ? leaveOptions[before] : null;
        var closeAt = opened.Date + closing;
        var next = spots.FirstOrDefault(s => s.Id == selected)?.Next?.Start;
        var last = next < closeAt ? next.Value : closeAt;
        leaveOptions = [null];
        var labels = new List<string> { L("Not sure yet", "Chưa rõ") };
        for (int h = 1; h <= 8 && opened.AddHours(h) <= last; h++)
        {
            leaveOptions.Add(opened.AddHours(h));
            labels.Add($"{opened.AddHours(h):HH:mm} · {AppState.Duration(TimeSpan.FromHours(h))}");
        }
        if (last > opened && !leaveOptions.Contains(last) && last < opened.AddHours(9))
        {
            leaveOptions.Add(last);
            labels.Add($"{last:HH:mm} · {(last == next ? L("next booking", "lịch kế tiếp") : L("closing", "đóng cửa"))}");
        }
        leaveAt.ItemsSource = labels;
        int keep = before >= 0 ? leaveOptions.IndexOf(kept) : -1;
        leaveAt.SelectedIndex = keep >= 0 ? keep : leaveOptions.Count > 2 ? 2 : leaveOptions.Count - 1; // +2 giờ, gần đóng cửa thì lấy mốc cuối
    }

    /// Chọn chỗ ngồi chung trống đầu tiên không có lịch đặt trong 2 giờ tới (mục 2.1).
    void AutoAssign()
    {
        var limit = DateTime.Now.AddHours(2);
        var seat = spots.FirstOrDefault(s => !s.IsRoom && free.Contains(s.Id) && (s.Next == null || s.Next.Start >= limit));
        if (seat == null)
        {
            note.Text = L("No free seat without a booking in the next 2 hours. Pick a seat on the map.",
                          "Không còn chỗ trống nào rảnh trong 2 giờ tới. Hãy chọn trên sơ đồ.");
            note.TextColor = Theme.OwnerText;
            note.IsVisible = true;
            return;
        }
        selected = seat.Id;
        ShowMap();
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
                SpotPicker.Build(spots.Where(s => s.IsRoom).ToList(), free, selected, Pick, SpotPicker.NowDetail)
            }
        };
        var spot = spots.FirstOrDefault(s => s.Id == selected);
        var name = spot?.Name;
        confirm.Text = name == null ? L("Pick a free seat", "Chọn một chỗ trống") : $"Check-in · {name}";
        confirm.IsEnabled = name != null;

        // UPD1.1 P3: chỗ trống bây giờ nhưng có lịch đặt sau trong ngày → báo nhân viên dặn khách trả chỗ đúng giờ
        if (spot?.Next is { } next)
        {
            note.Text = L($"{spot.Name} is booked by {next.Customer} at {next.Start:HH:mm}. Tell the customer to leave the seat before then.",
                          $"{spot.Name} có lịch đặt của {next.Customer} lúc {next.Start:HH:mm}. Dặn khách trả chỗ trước giờ đó.");
            note.TextColor = Theme.OwnerText;
            note.IsVisible = true;
        }
        else note.IsVisible = false;
        ShowLeaveOptions();
    }
}
