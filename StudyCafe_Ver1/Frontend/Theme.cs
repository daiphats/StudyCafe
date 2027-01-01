using Microsoft.Maui.Controls.Shapes;
using ShapePath = Microsoft.Maui.Controls.Shapes.Path;

namespace StudyCafe_Ver1;

/// <summary>
/// Màu, font và các hàm tạo control dùng chung cho giao diện Matcha Garden.
/// Muốn đổi màu cả app thì chỉ cần sửa ở đây.
/// </summary>
public static class Theme
{
    // ===== MÀU =====
    public static readonly Color Bg = Color.FromArgb("#F3F5EE");              // nền trang
    public static readonly Color Card = Colors.White;                         // nền thẻ
    public static readonly Color Soft = Color.FromArgb("#DCE7D3");            // nền thẻ chào (xanh nhạt)
    public static readonly Color Accent = Color.FromArgb("#5E8A5A");          // màu nhấn: nút chính, thanh tiến trình
    public static readonly Color Text = Color.FromArgb("#24352B");            // chữ chính
    public static readonly Color MutedColor = Color.FromArgb("#4E6656");      // chữ phụ
    public static readonly Color Track = Color.FromArgb("#E1E8DA");           // nền thanh tiến trình
    public static readonly Color BarLight = Color.FromArgb("#CFDDC6");        // cột biểu đồ thường
    public static readonly Color Warn = Color.FromArgb("#FBEFE3");            // nền nhắc nhở gấp
    public static readonly Color Line = Color.FromArgb("#9DB394");            // viền nút phụ, viền khung ảnh
    public static readonly Color Placeholder = Color.FromArgb("#E7EEE0");     // nền khung chờ ảnh
    public static readonly Color PlaceholderIcon = Color.FromArgb("#6F8A66");
    public static readonly Color Reserved = Color.FromArgb("#E8B04B");       // trạng thái Đã đặt
    public static readonly Color Divider = Color.FromArgb("#E8EEE3");        // đường kẻ giữa các dòng bảng
    public static readonly Color OwnerText = Color.FromArgb("#6B5A2E");      // chữ các mục menu chỉ chủ quán thấy

    // ===== FONT =====
    // Tải font Lexend ở fonts.google.com, bỏ 3 file vào Resources/Fonts và đăng ký trong MauiProgram.cs.
    // Nếu chưa có font, app vẫn chạy bằng font mặc định của Windows.
    public const string FontRegular = "LexendRegular";
    public const string FontSemiBold = "LexendSemiBold";
    public const string FontBold = "LexendBold";

    // ===== ICON (đường vẽ trên lưới 24x24) =====
    public static class Icons
    {
        public const string Leaf = "M12,21 C12,15 12,12 18,7 C11,7 7,10 7,15 C7,17 9,19 12,21 Z M12,21 C12,17 10,14 7,12";
        public const string Search = "M11,4 A7,7 0 1 1 11,18 A7,7 0 1 1 11,4 Z M20,20 L16.5,16.5";
        public const string Bell = "M6,8 A6,6 0 0 1 18,8 C18,15 21,17 21,17 L3,17 C3,17 6,15 6,8 Z M10,21 A2,2 0 0 0 14,21";
        public const string User = "M12,4 A4,4 0 1 1 12,12 A4,4 0 1 1 12,4 Z M4,21 A8,8 0 0 1 20,21";
        public const string Image = "M5,3 L19,3 A2,2 0 0 1 21,5 L21,19 A2,2 0 0 1 19,21 L5,21 A2,2 0 0 1 3,19 L3,5 A2,2 0 0 1 5,3 Z M8.5,7 A1.5,1.5 0 1 1 8.5,10 A1.5,1.5 0 1 1 8.5,7 Z M21,15 L16,10 L5,21";
        public const string CheckIn = "M15,3 L19,3 A2,2 0 0 1 21,5 L21,19 A2,2 0 0 1 19,21 L15,21 M10,17 L15,12 L10,7 M15,12 L3,12";
        public const string CheckOut = "M9,21 L5,21 A2,2 0 0 1 3,19 L3,5 A2,2 0 0 1 5,3 L9,3 M16,17 L21,12 L16,7 M21,12 L9,12";
        public const string Cup = "M4,9 L17,9 L17,14 A5,5 0 0 1 12,19 L9,19 A5,5 0 0 1 4,14 Z M17,11 L18.5,11 A2.5,2.5 0 0 1 18.5,16 L17,16 M8,3 L8,6 M12,3 L12,6";
        public const string Calendar = "M5,4 L19,4 A2,2 0 0 1 21,6 L21,20 A2,2 0 0 1 19,22 L5,22 A2,2 0 0 1 3,20 L3,6 A2,2 0 0 1 5,4 Z M16,2 L16,6 M8,2 L8,6 M3,10 L21,10";
        public const string ClockPlus = "M12,7 L12,12 L15,14 M21,12 A9,9 0 1 1 12,3 M19,2 L19,8 M16,5 L22,5";
        public const string UserPlus = "M16,21 L16,19 A4,4 0 0 0 12,15 L6,15 A4,4 0 0 0 2,19 L2,21 M9,3 A4,4 0 1 1 9,11 A4,4 0 1 1 9,3 Z M19,8 L19,14 M22,11 L16,11";
        public const string Ticket = "M3,7 L21,7 L21,11 A2,2 0 0 0 21,15 L21,19 L3,19 L3,15 A2,2 0 0 0 3,11 Z M14,7 L14,19";
        public const string Users = "M16,21 L16,19 A4,4 0 0 0 12,15 L6,15 A4,4 0 0 0 2,19 L2,21 M9,3 A4,4 0 1 1 9,11 A4,4 0 1 1 9,3 Z M22,21 L22,19 A4,4 0 0 0 19,15.1 M16,3.1 A4,4 0 0 1 16,10.9";
        public const string CalendarX = "M5,4 L19,4 A2,2 0 0 1 21,6 L21,20 A2,2 0 0 1 19,22 L5,22 A2,2 0 0 1 3,20 L3,6 A2,2 0 0 1 5,4 Z M16,2 L16,6 M8,2 L8,6 M3,10 L21,10 M9.5,14.5 L14.5,19.5 M14.5,14.5 L9.5,19.5";
        public const string Eye = "M2,12 C4.5,7 8,5 12,5 C16,5 19.5,7 22,12 C19.5,17 16,19 12,19 C8,19 4.5,17 2,12 Z M12,9 A3,3 0 1 1 12,15 A3,3 0 1 1 12,9 Z";
        public const string EyeOff = "M2,12 C4.5,7 8,5 12,5 C16,5 19.5,7 22,12 C19.5,17 16,19 12,19 C8,19 4.5,17 2,12 Z M12,9 A3,3 0 1 1 12,15 A3,3 0 1 1 12,9 Z M3,3 L21,21";
        public const string Printer = "M6,9 L6,2 L18,2 L18,9 M6,18 L4,18 A2,2 0 0 1 2,16 L2,11 A2,2 0 0 1 4,9 L20,9 A2,2 0 0 1 22,11 L22,16 A2,2 0 0 1 20,18 L18,18 M6,14 L18,14 L18,22 L6,22 Z";
    }

    // ===== CHỮ =====
    public static Label TitleLabel(string text) => new()
    {
        Text = text,
        FontFamily = FontBold,
        FontSize = 28,
        TextColor = Text
    };

    public static Label HeadingLabel(string text) => new()
    {
        Text = text,
        FontFamily = FontSemiBold,
        FontSize = 17,
        TextColor = Text,
        VerticalOptions = LayoutOptions.Center
    };

    public static Label BodyLabel(string text, double size = 14) => new()
    {
        Text = text,
        FontFamily = FontRegular,
        FontSize = size,
        TextColor = Text
    };

    public static Label MutedLabel(string text, double size = 14) => new()
    {
        Text = text,
        FontFamily = FontRegular,
        FontSize = size,
        TextColor = MutedColor
    };

    // ===== Ô NHẬP =====
    /// Nhãn đứng trên ô nhập.
    public static Label FieldLabel(string text) => new()
    {
        Text = text,
        FontFamily = FontSemiBold,
        FontSize = 14,
        TextColor = Text
    };

    /// Nhãn + ô nhập nằm trong khung bo góc (Entry, Picker, DatePicker). Đang nhập thì viền đổi sang xanh đậm.
    /// trailing: nút nhỏ nằm bên phải trong khung (ví dụ nút hiện mật khẩu).
    /// Khung và gạch chân mặc định của Windows đã tắt trong Platforms/Windows/App.xaml.
    public static View Field(string label, View input, View? trailing = null)
    {
        switch (input)
        {
            case Entry e: e.FontFamily = FontRegular; e.TextColor = Text; e.FontSize = 14; e.PlaceholderColor = PlaceholderIcon; break;
            case Picker p: p.FontFamily = FontRegular; p.TextColor = Text; p.FontSize = 14; break;
            case DatePicker d: d.FontFamily = FontRegular; d.TextColor = Text; d.FontSize = 14; break;
        }
        input.VerticalOptions = LayoutOptions.Center;
        SemanticProperties.SetDescription(input, label);

        var inner = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        inner.Add(input, 0, 0);
        if (trailing != null) inner.Add(trailing, 1, 0);

        var box = new Border
        {
            BackgroundColor = Bg,
            Stroke = new SolidColorBrush(BarLight),
            StrokeThickness = 1.2,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(14) },
            Padding = new Thickness(8, 2, 4, 2),
            MinimumHeightRequest = 52,
            Content = inner
        };
        input.Focused += (s, e) => box.Stroke = new SolidColorBrush(Accent);
        input.Unfocused += (s, e) => box.Stroke = new SolidColorBrush(BarLight);

        return new VerticalStackLayout { Spacing = 6, Children = { FieldLabel(label), box } };
    }

    /// Nút lựa chọn dạng viên thuốc (Hôm nay / Ngày mai, 1h / 2h...). active = đang chọn.
    public static Button Chip(string text, bool active)
    {
        var b = BaseButton(text, 14, 48, 24, new Thickness(16, 0));
        b.BackgroundColor = active ? Accent : Bg;
        b.TextColor = active ? Colors.White : Text;
        return b;
    }

    // ===== THẺ (CARD) =====
    public static Border CardBox(View content, Color? background = null, double radius = 28, Thickness? padding = null) => new()
    {
        BackgroundColor = background ?? Card,
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(radius) },
        Padding = padding ?? new Thickness(24),
        Content = content
    };

    // ===== NÚT =====
    static Button BaseButton(string text, double fontSize, double height, double radius, Thickness padding) => new()
    {
        Text = text,
        FontFamily = FontSemiBold,
        FontSize = fontSize,
        HeightRequest = height,
        MinimumHeightRequest = 0,   // bỏ chiều cao tối thiểu 44 của style mặc định
        MinimumWidthRequest = 0,
        CornerRadius = (int)radius,
        Padding = padding,
        BorderWidth = 0
    };

    /// Nút chính: nền xanh, chữ trắng.
    public static Button PrimaryButton(string text)
    {
        var b = BaseButton(text, 15, 52, 26, new Thickness(22, 0));
        b.BackgroundColor = Accent;
        b.TextColor = Colors.White;
        return b;
    }

    /// Nút phụ: nền trong suốt, có viền.
    public static Button OutlineButton(string text)
    {
        var b = BaseButton(text, 15, 52, 26, new Thickness(22, 0));
        b.BackgroundColor = Colors.Transparent;
        b.BorderColor = Line;
        b.BorderWidth = 1;
        b.TextColor = Text;
        return b;
    }

    /// Nút trên menu ngang. active = trang đang mở.
    public static Button NavButton(string text, bool active)
    {
        var b = BaseButton(text, 14, 44, 22, new Thickness(16, 0));
        b.FontFamily = FontRegular;
        b.BackgroundColor = active ? Accent : Colors.Transparent;
        b.TextColor = active ? Colors.White : Text;
        return b;
    }

    /// Nút nhỏ trong thẻ (Xem, Xếp chỗ, Gia hạn...).
    public static Button SmallButton(string text, bool primary)
    {
        var b = BaseButton(text, 14, 44, 22, new Thickness(14, 0));
        b.MinimumWidthRequest = 44;
        b.BackgroundColor = primary ? Accent : Theme.Bg;
        b.BorderColor = Line;
        b.BorderWidth = primary ? 0 : 1;
        b.TextColor = primary ? Colors.White : Text;
        return b;
    }

    /// Nút dạng chữ (link) màu xanh.
    public static Button LinkButton(string text)
    {
        var b = BaseButton(text, 14, 44, 0, new Thickness(4, 0));
        b.BackgroundColor = Colors.Transparent;
        b.TextColor = Accent;
        return b;
    }

    /// Nút tròn chỉ có icon (thông báo...).
    public static Border CircleIconButton(string iconData, string description)
    {
        var b = new Border
        {
            WidthRequest = 40,
            HeightRequest = 40,
            BackgroundColor = Bg,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(20) },
            Content = Icon(iconData, Text, 18),
            VerticalOptions = LayoutOptions.Center
        };
        SemanticProperties.SetDescription(b, description);
        ToolTipProperties.SetText(b, description);
        return b;
    }

    /// Công tắc 2 lựa chọn (EN | VI, Chủ quán | Nhân viên). leftActive = đang chọn bên trái.
    public static Border Segmented(string left, string right, bool leftActive, Action onLeft, Action onRight)
    {
        Button Make(string text, bool active, Action onClick)
        {
            var b = BaseButton(text, 14, 44, 22, new Thickness(16, 0));
            b.BackgroundColor = active ? Accent : Colors.Transparent;
            b.TextColor = active ? Colors.White : MutedColor;
            b.Clicked += (s, e) => onClick();
            return b;
        }

        return new Border
        {
            BackgroundColor = Bg,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(25) },
            Padding = new Thickness(3),
            VerticalOptions = LayoutOptions.Center,
            Content = new HorizontalStackLayout
            {
                Children = { Make(left, leftActive, onLeft), Make(right, !leftActive, onRight) }
            }
        };
    }

    /// Nhãn trạng thái dạng viên thuốc (Đang dùng / Trống / Đã đặt).
    public static Border Badge(string text, Color background, Color textColor) => new()
    {
        BackgroundColor = background,
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(12) },
        Padding = new Thickness(10, 4),
        HorizontalOptions = LayoutOptions.Start,
        Content = new Label { Text = text, FontFamily = FontSemiBold, FontSize = 13, TextColor = textColor }
    };

    // ===== ICON =====
    public static ShapePath Icon(string data, Color color, double size = 20) => new()
    {
        Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(data)!,
        Stroke = new SolidColorBrush(color),
        StrokeThickness = 2,
        StrokeLineCap = PenLineCap.Round,
        StrokeLineJoin = PenLineJoin.Round,
        Aspect = Stretch.Uniform,
        WidthRequest = size,
        HeightRequest = size,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center
    };

    // ===== ẢNH =====
    /// Ảnh trong Resources/Images, cắt vừa khung bo góc.
    public static Border Photo(string file, double height, double width = -1, double radius = 14) => new()
    {
        HeightRequest = height,
        WidthRequest = width,
        BackgroundColor = Placeholder,
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(radius) },
        Content = new Image { Source = file, Aspect = Aspect.AspectFill },
        VerticalOptions = LayoutOptions.Start
    };

    // ===== KHUNG CHỜ ẢNH =====
    /// Khung viền nét đứt có icon ảnh. Có ảnh thì dùng Photo("ten_anh.jpg", ...)
    /// (ảnh đặt trong Resources/Images, tên file viết thường, không dấu, không khoảng trắng).
    public static Border ImagePlaceholder(double height, double width = -1, double radius = 14,
                                          string? caption = null, double iconSize = 22)
    {
        var inner = new VerticalStackLayout
        {
            Spacing = 6,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };
        inner.Add(Icon(Icons.Image, PlaceholderIcon, iconSize));
        if (caption != null)
        {
            var label = MutedLabel(caption);
            label.HorizontalTextAlignment = TextAlignment.Center;
            inner.Add(label);
        }

        var box = new Border
        {
            HeightRequest = height,
            BackgroundColor = Placeholder,
            Stroke = new SolidColorBrush(Line),
            StrokeThickness = 1.5,
            StrokeDashArray = new DoubleCollection { 4, 3 },
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(radius) },
            Content = inner,
            VerticalOptions = LayoutOptions.Start
        };
        if (width > 0) box.WidthRequest = width;
        return box;
    }

    /// Ảnh đại diện tròn (đang là khung chờ).
    public static Border AvatarPlaceholder(double size)
    {
        var b = new Border
        {
            WidthRequest = size,
            HeightRequest = size,
            BackgroundColor = Placeholder,
            Stroke = new SolidColorBrush(Line),
            StrokeThickness = 1.5,
            StrokeDashArray = new DoubleCollection { 4, 3 },
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(size / 2) },
            Content = Icon(Icons.User, PlaceholderIcon, size * 0.45),
            VerticalOptions = LayoutOptions.Center
        };
        SemanticProperties.SetDescription(b, AppState.L("Staff photo", "Ảnh đại diện nhân viên"));
        return b;
    }

    // ===== THANH TIẾN TRÌNH =====
    /// ratio từ 0 đến 1, ví dụ 7/12 chỗ = 0.58.
    public static View ProgressBarView(double ratio, double height = 8)
    {
        ratio = Math.Clamp(ratio, 0, 1);
        var grid = new Grid
        {
            HeightRequest = height,
            ColumnSpacing = 0,
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(Math.Max(ratio, 0.0001), GridUnitType.Star)),
                new ColumnDefinition(new GridLength(Math.Max(1 - ratio, 0.0001), GridUnitType.Star))
            }
        };
        var track = new BoxView { Color = Track, CornerRadius = height / 2 };
        grid.Add(track, 0, 0);
        Grid.SetColumnSpan(track, 2);
        grid.Add(new BoxView { Color = Accent, CornerRadius = height / 2 }, 0, 0);
        return grid;
    }


    // ===== LƯỚI CHIP =====
    /// Lưới chip cột đều. Không dùng FlexLayout tự xuống dòng: trên Windows nó đo sai chiều cao, để lại khoảng trống lớn.
    public static Grid ChipRow(int columns)
    {
        var grid = new Grid { ColumnSpacing = 8, RowSpacing = 8 };
        for (int c = 0; c < columns; c++) grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        return grid;
    }

    /// Đặt chip vào ô kế tiếp của lưới, hết cột thì sang hàng mới.
    public static void Place(Grid grid, View chip)
    {
        int i = grid.Children.Count, columns = grid.ColumnDefinitions.Count;
        if (i % columns == 0) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        grid.Add(chip, i % columns, i / columns);
    }
    // ===== UPD1.2 D: TRẠNG THÁI RỖNG, ĐANG LƯU =====
    /// Danh sách rỗng: biểu tượng + câu hướng dẫn bước tiếp theo. size giữ để thay thẳng cho MutedLabel(text, size).
    public static View EmptyState(string text, double size = 14)
    {
        var label = MutedLabel(text, Math.Max(size, 14));
        label.VerticalOptions = LayoutOptions.Center;
        label.LineBreakMode = LineBreakMode.WordWrap;
        var row = new Grid { ColumnSpacing = 10, Padding = new Thickness(0, 6), ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) } };
        row.Add(Icon(Icons.Leaf, PlaceholderIcon, 22), 0, 0);
        row.Add(label, 1, 0);
        return row;
    }

    /// Nút ghi dữ liệu: trong lúc chạy thì mờ đi, đổi chữ thành "Đang lưu…" và không bấm lại được (chống bấm hai lần).
    public static void OnSave(this Button button, Func<Task> work, string? busyText = null)
    {
        button.Clicked += async (s, e) =>
        {
            if (!button.IsEnabled) return;
            var text = button.Text;
            button.IsEnabled = false;
            button.Opacity = 0.6;
            button.Text = busyText ?? AppState.L("Saving…", "Đang lưu…");
            try { await work(); }
            finally { button.Text = text; button.IsEnabled = true; button.Opacity = 1; }
        };
    }

    // ===== BẤM VÀO MỘT VIEW BẤT KỲ =====
    public static void OnTap(View view, Action action)
    {
        var tap = new TapGestureRecognizer();
        tap.Tapped += (s, e) => action();
        view.GestureRecognizers.Add(tap);

        // Hiệu ứng rê chuột trên Windows: hơi mờ đi
        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (s, e) => view.Opacity = 0.85;
        pointer.PointerExited += (s, e) => view.Opacity = 1;
        view.GestureRecognizers.Add(pointer);
    }
}