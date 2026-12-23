namespace StudyCafe_Ver1;

/// <summary>
/// Chọn thẻ nhân viên → bàn phím số → nhập PIN 4–6 số. Dùng cho màn hình khóa quầy và form đăng nhập quản lý.
/// Sai 5 lần liên tiếp thì database khóa PIN người đó 1 phút (sp_ghinhanpin).
/// </summary>
public class PinPicker : ContentView
{
    static string L(string en, string vi) => AppState.L(en, vi);

    readonly string title;
    readonly bool managersOnly;
    readonly Func<StaffCard, Task> onOk;
    List<StaffCard> staff = [];
    StaffCard? picked;
    string pin = "";
    string? message;

    /// Đang kiểm tra PIN: trang chứa nó không nên chuyển đi chỗ khác.
    public bool Busy { get; private set; }

    public PinPicker(string title, bool managersOnly, Func<StaffCard, Task> onOk)
    {
        this.title = title;
        this.managersOnly = managersOnly;
        this.onOk = onOk;
    }

    /// Đọc lại danh sách và quay về bước chọn người.
    public async Task LoadAsync()
    {
        picked = null;
        pin = "";
        message = null;
        try { staff = (await Db.StaffCardsAsync()).Where(s => !managersOnly || s.IsOwner).ToList(); }
        catch (Exception ex) { message = Db.Describe(ex); }
        Render();
    }

    void Render()
    {
        var root = new VerticalStackLayout { Spacing = 18 };
        var heading = Theme.TitleLabel(picked == null ? title : picked.Name);
        heading.HorizontalOptions = LayoutOptions.Center;
        root.Add(heading);

        if (picked == null) root.Add(StaffGrid());
        else root.Add(PinPad());

        if (message != null)
        {
            var warn = Theme.BodyLabel(message, 13.5);
            warn.TextColor = Theme.OwnerText;
            warn.HorizontalOptions = LayoutOptions.Center;
            root.Add(warn);
        }
        Content = root;
    }

    View StaffGrid()
    {
        if (staff.Count == 0)
            return Theme.EmptyState(managersOnly
                ? L("No manager has a PIN yet. Use the password instead.", "Chưa quản lý nào có PIN. Hãy dùng mật khẩu.")
                : L("No staff has a PIN yet. Log in with password; the manager sets PINs in Staff & Shifts.",
                    "Chưa nhân viên nào có PIN. Hãy đăng nhập bằng mật khẩu; quản lý đặt PIN ở trang Nhân viên & ca."));
        var grid = Theme.ChipRow(2);
        grid.ColumnSpacing = grid.RowSpacing = 12;
        foreach (var s in staff)
        {
            var name = Theme.HeadingLabel(s.Name);
            name.HorizontalOptions = LayoutOptions.Center;
            var role = Theme.MutedLabel(s.IsOwner ? L("Manager", "Quản lý") : L("Staff", "Nhân viên"), 12.5);
            role.HorizontalOptions = LayoutOptions.Center;
            var avatar = Theme.AvatarPlaceholder(56);
            avatar.HorizontalOptions = LayoutOptions.Center;
            var tile = Theme.CardBox(new VerticalStackLayout { Spacing = 8, Children = { avatar, name, role } }, Theme.Soft, 20, new Thickness(16));
            tile.MinimumHeightRequest = 150;
            SemanticProperties.SetDescription(tile, s.Name);
            Theme.OnTap(tile, () => { picked = s; pin = ""; message = null; Render(); });
            Theme.Place(grid, tile);
        }
        return grid;
    }

    View PinPad()
    {
        var dots = new Label
        {
            Text = pin.Length == 0 ? L("Enter PIN", "Nhập PIN") : string.Concat(Enumerable.Repeat("● ", pin.Length)).Trim(),
            FontFamily = Theme.FontBold, FontSize = pin.Length == 0 ? 16 : 28, TextColor = Theme.Text,
            HorizontalOptions = LayoutOptions.Center, HeightRequest = 40
        };

        var pad = Theme.ChipRow(3);
        pad.ColumnSpacing = pad.RowSpacing = 10;
        pad.WidthRequest = 300;
        pad.HorizontalOptions = LayoutOptions.Center;
        foreach (var key in new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "⌫", "0", "OK" })
        {
            var b = key == "OK" ? Theme.PrimaryButton(key) : Theme.OutlineButton(key);
            b.HeightRequest = 68;
            b.CornerRadius = 20;
            b.FontSize = 24;
            if (key == "⌫") SemanticProperties.SetDescription(b, L("Delete", "Xóa"));
            b.Clicked += async (s, e) => await Press(key);
            Theme.Place(pad, b);
        }

        var back = Theme.LinkButton(L("← Choose someone else", "← Chọn người khác"));
        back.HorizontalOptions = LayoutOptions.Center;
        back.Clicked += (s, e) => { if (!Busy) { picked = null; pin = ""; message = null; Render(); } };
        return new VerticalStackLayout { Spacing = 14, Children = { dots, pad, back } };
    }

    async Task Press(string key)
    {
        if (Busy || picked == null) return;
        if (key == "⌫") pin = pin.Length > 0 ? pin[..^1] : "";
        else if (key != "OK" && pin.Length < 6) pin += key;
        message = null;
        if (key != "OK") { Render(); return; }
        if (pin.Length < 4) { message = L("PIN has 4 to 6 digits.", "PIN gồm 4 đến 6 chữ số."); Render(); return; }

        Busy = true;
        try
        {
            if (await Db.CheckPinAsync(picked.Id, pin) is { } card)
            {
                pin = "";
                await onOk(card);
                Busy = false;
                return;
            }
            message = L("Wrong PIN. 5 wrong tries in a row lock it for 1 minute.", "Sai PIN. Sai 5 lần liên tiếp sẽ bị khóa 1 phút.");
        }
        catch (Exception ex)
        {
            message = Db.Describe(ex);
        }
        Busy = false;
        pin = "";
        Render();
    }
}
