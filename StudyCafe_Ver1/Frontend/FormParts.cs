using Microsoft.Maui.Controls.Shapes;

namespace StudyCafe_Ver1;

/// <summary>
/// Sơ đồ chọn chỗ thu nhỏ, cùng màu với sơ đồ ở Tổng quan: chỗ trống bấm chọn được, chỗ bận mờ đi, chỗ đang chọn tô xanh.
/// Dùng ở trang Đặt chỗ và hộp Check-in.
/// </summary>
public static class SpotPicker
{
    static string L(string en, string vi) => AppState.L(en, vi);

    /// spots: cùng một loại (chỗ ngồi hoặc phòng). free: mã các chỗ chọn được.
    /// detail: dòng chữ thêm cho ô phòng, ví dụ người đặt + giờ (UPD1.2 A3). null = không có.
    public static View Build(IReadOnlyList<Spot> spots, ISet<int> free, int? selected, Action<int> onPick,
                             Func<Spot, string?>? detail = null)
    {
        bool rooms = spots.Count > 0 && spots[0].IsRoom;
        int columns = rooms ? 3 : 10;
        var grid = new Grid { ColumnSpacing = rooms ? 10 : 6, RowSpacing = rooms ? 10 : 6 };
        for (int c = 0; c < columns; c++) grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (int i = 0; i < spots.Count; i++)
        {
            if (i % columns == 0) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            grid.Add(Cell(spots[i], free.Contains(spots[i].Id), spots[i].Id == selected, onPick, detail?.Invoke(spots[i])), i % columns, i / columns);
        }
        return grid;
    }

    static View Cell(Spot spot, bool isFree, bool isSelected, Action<int> onPick, string? detail)
    {
        var (bg, fg, stroke) = isSelected ? (Theme.Accent, Colors.White, Theme.Accent)
            : isFree ? (Colors.White, Theme.Text, Theme.Line)
            : (Theme.Track, Theme.MutedColor, Theme.Track);

        var state = isSelected ? L("selected", "đang chọn") : isFree ? L("free", "trống") : L("not available", "không trống");
        var text = new VerticalStackLayout { Spacing = 2, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        text.Add(new Label { Text = spot.Name, FontFamily = Theme.FontSemiBold, FontSize = spot.IsRoom ? 15 : 12, TextColor = fg, HorizontalTextAlignment = TextAlignment.Center });
        if (spot.IsRoom)
        {
            // UPD1.2 A3: ô phòng to, đủ tên, sức chứa, giá, trạng thái, người đặt + giờ
            text.Add(SmallText($"{spot.Capacity} {L("people", "người")} · {AppState.Money(spot.PricePerHour)}{L("/h", "/giờ")}", fg));
            text.Add(SmallText(char.ToUpper(state[0]) + state[1..], fg, bold: true));
            if (!string.IsNullOrEmpty(detail)) text.Add(SmallText(detail, fg));
        }

        var cell = new Border
        {
            MinimumHeightRequest = spot.IsRoom ? 96 : 36,
            HeightRequest = spot.IsRoom ? -1 : 36,
            Padding = spot.IsRoom ? new Thickness(8, 6) : 0,
            BackgroundColor = bg,
            Stroke = new SolidColorBrush(stroke),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
            Opacity = isFree || isSelected ? 1 : 0.6,
            Content = text
        };
        var tip = detail == null ? $"{spot.Name} · {state}" : $"{spot.Name} · {state} · {detail}";
        ToolTipProperties.SetText(cell, tip);
        SemanticProperties.SetDescription(cell, tip);
        if (isFree) Theme.OnTap(cell, () => onPick(spot.Id));
        return cell;
    }

    /// Ai đang ngồi / ai đặt kế tiếp trong hôm nay, kèm giờ. Dùng cho ô phòng ở Dashboard và hộp Check-in (UPD1.2 A3).
    public static string? NowDetail(Spot spot)
    {
        if (spot.Status == SeatStatus.InUse)
        {
            var who = spot.Occupant ?? L("Walk-in", "Khách vãng lai");
            if (spot.Since is not { } since) return who;
            return spot.Until is { } until ? $"{who} · {since:HH:mm}–{until:HH:mm}" : $"{who} · {L("since", "từ")} {since:HH:mm}";
        }
        return spot.Next is { } next ? $"{next.Customer} · {next.Start:HH:mm}–{next.End:HH:mm}" : null;
    }

    static Label SmallText(string text, Color color, bool bold = false) => new()
    {
        Text = text,
        FontFamily = bold ? Theme.FontSemiBold : Theme.FontRegular,
        FontSize = 12,
        TextColor = color,
        HorizontalTextAlignment = TextAlignment.Center,
        LineBreakMode = LineBreakMode.TailTruncation
    };

    /// Chú thích màu của sơ đồ chọn chỗ.
    public static View Legend() => new HorizontalStackLayout
    {
        Spacing = 14,
        Children =
        {
            LegendItem(Colors.White, Theme.Line, L("Free", "Trống")),
            LegendItem(Theme.Accent, Theme.Accent, L("Selected", "Đang chọn")),
            LegendItem(Theme.Track, Theme.Track, L("Not available", "Không trống")),
        }
    };

    static View LegendItem(Color fill, Color stroke, string text) => new HorizontalStackLayout
    {
        Spacing = 6,
        Children =
        {
            new Border
            {
                WidthRequest = 12, HeightRequest = 12,
                BackgroundColor = fill,
                Stroke = new SolidColorBrush(stroke), StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(3) },
                VerticalOptions = LayoutOptions.Center
            },
            LegendText(text)
        }
    };

    static Label LegendText(string text)
    {
        var label = Theme.MutedLabel(text, 12);
        label.VerticalOptions = LayoutOptions.Center; // thẳng hàng với ô màu
        return label;
    }
}

/// <summary>
/// Họ tên + SĐT khách (UPD1.2 A1: luôn hiện cả hai ô, tên ở trên, SĐT ở dưới).
/// Gõ đủ SĐT thì tự tìm khách: khách cũ thì tự điền tên (khi ô tên đang trống) và hiện "Khách cũ"; khách mới giữ tên đã gõ.
/// </summary>
public class CustomerInput
{
    static string L(string en, string vi) => AppState.L(en, vi);

    readonly Entry phone = new() { Keyboard = Keyboard.Telephone, MaxLength = 15 };
    readonly Entry name = new() { MaxLength = 100 };
    readonly Label status = Theme.MutedLabel("", 12.5);
    readonly bool optional;
    int version;
    string? autoFilled; // tên vừa tự điền: đổi sang SĐT của khách khác thì được thay, tên do người dùng gõ thì giữ

    public View View { get; }
    public string Phone => (phone.Text ?? "").Trim();
    public string Name => (name.Text ?? "").Trim();

    /// optional = được bỏ trống (khách vãng lai). changed: báo (SĐT, họ tên) mỗi lần gõ.
    public CustomerInput(string initialPhone, string initialName, bool optional, Action<string, string>? changed = null)
    {
        this.optional = optional;
        phone.Text = initialPhone;
        phone.Placeholder = L("e.g. 0901234567", "VD: 0901234567");
        name.Text = initialName;
        name.Placeholder = L("e.g. Nguyen Van An", "VD: Nguyễn Văn An");

        var nameLabel = optional ? L("Customer name (optional)", "Họ tên khách (không bắt buộc)") : L("Customer name", "Họ tên khách");
        var phoneLabel = optional ? L("Customer phone (optional)", "SĐT khách (không bắt buộc)") : L("Customer phone", "SĐT khách");
        View = new VerticalStackLayout { Spacing = 8, Children = { Theme.Field(nameLabel, name), Theme.Field(phoneLabel, phone), status } };

        phone.TextChanged += async (s, e) => { changed?.Invoke(Phone, Name); await LookupAsync(debounce: true); };
        name.TextChanged += (s, e) => changed?.Invoke(Phone, Name);
        _ = LookupAsync(debounce: false);
    }

    async Task LookupAsync(bool debounce)
    {
        int current = ++version;
        string value = Phone;
        bool valid = value.Length >= 8 && value.All(char.IsDigit);
        string? found = null;
        bool lookupFailed = false;
        if (valid)
        {
            // UPD1.2 A4: chờ 300 ms ngừng gõ rồi mới hỏi database, tránh mỗi phím một truy vấn
            if (debounce)
            {
                await Task.Delay(300);
                if (current != version) return;
            }
            try
            {
                found = await Db.FindCustomerAsync(value);
            }
            catch
            {
                // Đánh dấu không tra được CSDL để báo nhẹ cho nhân viên thay vì âm thầm bỏ qua
                lookupFailed = true;
            }
        }
        if (current != version) return; // người dùng đã gõ tiếp

        status.TextColor = Theme.MutedColor;
        if (value.Length == 0)
        {
            status.Text = optional ? L("Leave both empty for a walk-in customer.", "Để trống cả hai nếu là khách vãng lai.")
                                   : L("Type the phone number to find the customer.", "Nhập SĐT để tìm khách.");
        }
        else if (!valid)
        {
            status.Text = L("At least 8 digits, numbers only.", "Ít nhất 8 chữ số, chỉ gồm số.");
        }
        else if (lookupFailed)
        {
            status.Text = L("Can't check customer right now. Enter a name if new.", "Tạm thời chưa tra được khách. Nhập họ tên nếu là khách mới.");
            status.TextColor = Theme.OwnerText;
        }
        else if (found != null)
        {
            if (Name.Length == 0 || Name == autoFilled)
            {
                autoFilled = found;
                name.Text = found;
            }
            status.Text = L($"Returning customer: {found}", $"Khách cũ: {found}");
            status.TextColor = Theme.Accent;
        }
        else
        {
            if (Name == autoFilled) name.Text = ""; // tên tự điền của khách trước không thuộc SĐT mới
            autoFilled = null;
            status.Text = Name.Length == 0 ? L("New customer, please enter a name.", "Khách mới, hãy nhập họ tên.")
                                           : L("New customer, the name above will be saved.", "Khách mới, sẽ lưu tên ở trên.");
        }
    }
}
