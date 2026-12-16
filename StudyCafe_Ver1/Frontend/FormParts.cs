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
    public static View Build(IReadOnlyList<Spot> spots, ISet<int> free, int? selected, Action<int> onPick)
    {
        bool rooms = spots.Count > 0 && spots[0].IsRoom;
        int columns = rooms ? 3 : 10;
        var grid = new Grid { ColumnSpacing = rooms ? 10 : 6, RowSpacing = rooms ? 10 : 6 };
        for (int c = 0; c < columns; c++) grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (int i = 0; i < spots.Count; i++)
        {
            if (i % columns == 0) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            grid.Add(Cell(spots[i], free.Contains(spots[i].Id), spots[i].Id == selected, onPick), i % columns, i / columns);
        }
        return grid;
    }

    static View Cell(Spot spot, bool isFree, bool isSelected, Action<int> onPick)
    {
        var (bg, fg, stroke) = isSelected ? (Theme.Accent, Colors.White, Theme.Accent)
            : isFree ? (Colors.White, Theme.Text, Theme.Line)
            : (Theme.Track, Theme.MutedColor, Theme.Track);

        var text = new VerticalStackLayout { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        text.Add(new Label { Text = spot.Name, FontFamily = Theme.FontSemiBold, FontSize = spot.IsRoom ? 14 : 12, TextColor = fg, HorizontalTextAlignment = TextAlignment.Center });
        if (spot.IsRoom)
            text.Add(new Label
            {
                Text = $"{spot.Capacity} {L("people", "người")} · {AppState.Money(spot.PricePerHour)}{L("/h", "/giờ")}",
                FontFamily = Theme.FontRegular, FontSize = 11.5, TextColor = fg, HorizontalTextAlignment = TextAlignment.Center
            });

        var cell = new Border
        {
            HeightRequest = spot.IsRoom ? 58 : 36,
            BackgroundColor = bg,
            Stroke = new SolidColorBrush(stroke),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
            Opacity = isFree || isSelected ? 1 : 0.6,
            Content = text
        };
        var state = isSelected ? L("selected", "đang chọn") : isFree ? L("free", "trống") : L("not available", "không trống");
        ToolTipProperties.SetText(cell, $"{spot.Name} · {state}");
        SemanticProperties.SetDescription(cell, $"{spot.Name} · {state}");
        if (isFree) Theme.OnTap(cell, () => onPick(spot.Id));
        return cell;
    }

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
            Theme.MutedLabel(text, 12)
        }
    };
}

/// <summary>
/// SĐT + họ tên khách. Gõ đủ số thì tự tìm khách: khách cũ hiện tên, khách mới mới hiện ô nhập họ tên.
/// </summary>
public class CustomerInput
{
    static string L(string en, string vi) => AppState.L(en, vi);

    readonly Entry phone = new() { Keyboard = Keyboard.Telephone, MaxLength = 15 };
    readonly Entry name = new() { MaxLength = 100 };
    readonly View nameField;
    readonly Label status = Theme.MutedLabel("", 12.5);
    readonly bool optional;
    int version;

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

        nameField = Theme.Field(L("Customer name", "Họ tên khách"), name);
        var phoneLabel = optional ? L("Customer phone (optional)", "SĐT khách (không bắt buộc)") : L("Customer phone", "SĐT khách");
        View = new VerticalStackLayout { Spacing = 8, Children = { Theme.Field(phoneLabel, phone), status, nameField } };

        phone.TextChanged += async (s, e) => { changed?.Invoke(Phone, Name); await LookupAsync(); };
        name.TextChanged += (s, e) => changed?.Invoke(Phone, Name);
        _ = LookupAsync();
    }

    async Task LookupAsync()
    {
        int current = ++version;
        string value = Phone;
        bool valid = value.Length >= 8 && value.All(char.IsDigit);
        string? found = null;
        bool lookupFailed = false;
        if (valid)
        {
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
        nameField.IsVisible = false;
        if (value.Length == 0)
        {
            status.Text = optional ? L("Leave empty for a walk-in customer.", "Để trống nếu là khách vãng lai.")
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
            nameField.IsVisible = true;
        }
        else if (found != null)
        {
            status.Text = L($"Returning customer: {found}", $"Khách cũ: {found}");
            status.TextColor = Theme.Accent;
        }
        else
        {
            status.Text = L("New customer, please enter a name.", "Khách mới, hãy nhập họ tên.");
            nameField.IsVisible = true;
        }
    }
}
