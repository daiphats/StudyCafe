namespace StudyCafe_Ver1;

/// <summary>
/// Form đăng nhập vào khu quản lý: tên + mật khẩu, hoặc chọn tên + PIN. Chỉ tài khoản quản lý qua được.
/// Không đổi người đang đứng quầy; đúng thì trang tự đóng rồi gọi onOk.
/// </summary>
public class ManagerLoginPage : ContentPage
{
    static string L(string en, string vi) => AppState.L(en, vi);

    readonly Func<StaffCard, Task> onOk;
    readonly PinPicker picker;
    readonly ContentView modeBox = new(), body = new();
    bool usePin, done;
    string username = "";

    public ManagerLoginPage(Func<StaffCard, Task> onOk)
    {
        this.onOk = onOk;
        BackgroundColor = Theme.Bg;
        picker = new PinPicker(L("Choose your name", "Chọn tên"), managersOnly: true, FinishAsync);

        var title = Theme.TitleLabel(L("Manager login", "Đăng nhập quản lý"));
        title.HorizontalOptions = LayoutOptions.Center;
        var cancel = Theme.LinkButton(L("Cancel", "Hủy"));
        cancel.HorizontalOptions = LayoutOptions.Center;
        cancel.Clicked += async (s, e) => { if (!picker.Busy && !done) await Navigation.PopModalAsync(false); };

        // Dựng khung một lần, chỉ đổi Content bên trong (WinUI không cho gắn view sang cha khác)
        var card = Theme.CardBox(new VerticalStackLayout { Spacing = 16, Children = { title, modeBox, body, cancel } }, padding: new Thickness(28));
        card.MaximumWidthRequest = 520;
        card.VerticalOptions = LayoutOptions.Center;
        Content = new ScrollView { Content = new Grid { Padding = new Thickness(20), Children = { card } } };
        Render();
    }

    void Render()
    {
        var mode = Theme.Segmented(L("Password", "Mật khẩu"), "PIN", !usePin,
            () => { usePin = false; Render(); },
            async () => { usePin = true; Render(); await picker.LoadAsync(); });
        mode.HorizontalOptions = LayoutOptions.Center;
        modeBox.Content = mode;
        body.Content = usePin ? picker : PasswordForm();
    }

    View PasswordForm()
    {
        var user = new Entry { Text = username, Placeholder = L("Username", "Tên đăng nhập"), MaxLength = 50 };
        var pass = new Entry { Placeholder = L("Your password", "Mật khẩu của bạn"), IsPassword = true, MaxLength = 100 };
        user.TextChanged += (s, e) => username = e.NewTextValue ?? "";
        var login = Theme.PrimaryButton(L("Log in", "Đăng nhập"));

        async Task LoginAsync()
        {
            if (!login.IsEnabled || done) return;
            string? error;
            StaffCard? staff = null;
            if (username.Trim().Length == 0 || string.IsNullOrEmpty(pass.Text))
                error = L("Enter your username and password.", "Hãy nhập tên đăng nhập và mật khẩu.");
            else
            {
                login.IsEnabled = false;
                login.Text = L("Logging in…", "Đang đăng nhập…");
                try
                {
                    staff = await Db.CheckPasswordAsync(username.Trim(), pass.Text);
                    error = staff == null ? L("Wrong username or password.", "Sai tên đăng nhập hoặc mật khẩu.") : null;
                }
                catch (Exception ex) { error = Db.Describe(ex); }
                login.IsEnabled = true;
                login.Text = L("Log in", "Đăng nhập");
            }

            if (staff != null) { await FinishAsync(staff); return; }
            await Dialogs.AlertAsync(this, L("Can't log in", "Không đăng nhập được"), error!);
            pass.Text = "";
        }

        login.Clicked += async (s, e) => await LoginAsync();
        user.Completed += (s, e) => pass.Focus();
        pass.Completed += async (s, e) => await LoginAsync();
        return new VerticalStackLayout
        {
            Spacing = 16,
            Children = { Theme.Field(L("Username", "Tên đăng nhập"), user), Theme.Field(L("Password", "Mật khẩu"), pass), login }
        };
    }

    async Task FinishAsync(StaffCard staff)
    {
        if (!staff.IsOwner)
        {
            await Dialogs.AlertAsync(this, L("Can't log in", "Không đăng nhập được"),
                                     L("This account is not a manager.", "Tài khoản này không phải quản lý."));
            Render(); // xóa ô mật khẩu, giữ tên đăng nhập
            return;
        }
        done = true;
        await Navigation.PopModalAsync(false);
        await onOk(staff);
    }
}
