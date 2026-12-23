namespace StudyCafe_Ver1;

/// <summary>
/// Form đăng nhập. Nằm đè lên Dashboard (xem App.xaml.cs): đăng nhập đúng thì form ẩn đi, Dashboard hiện ra;
/// đăng xuất thì chính form này hiện lại. Lỗi hiện thành hộp thoại khóa (Dialogs): phải bấm OK mới tắt,
/// trong lúc đó form đăng nhập giữ nguyên phía sau và nút X của cửa sổ không bấm được.
/// </summary>
public class LoginPage : ContentPage
{
    static string L(string en, string vi) => AppState.L(en, vi);

    string username = "";
    string password = "";
    bool showPassword;

    public LoginPage()
    {
        BackgroundColor = Theme.Bg;
        Render();
    }

    /// Gọi khi đăng xuất: xóa mật khẩu cũ, giữ tên đăng nhập.
    public void Reset()
    {
        password = "";
        showPassword = false;
        Render();
    }

    void Render()
    {
        var user = new Entry { Text = username, Placeholder = L("e.g. nhanvien", "VD: nhanvien"), MaxLength = 50 };
        var pass = new Entry { Text = password, Placeholder = L("Your password", "Mật khẩu của bạn"), IsPassword = !showPassword, MaxLength = 100 };
        user.TextChanged += (s, e) => username = e.NewTextValue ?? "";
        pass.TextChanged += (s, e) => password = e.NewTextValue ?? "";

        // Nút con mắt: hiện / ẩn mật khẩu
        var eye = new Border
        {
            WidthRequest = 38,
            HeightRequest = 38,
            BackgroundColor = Colors.Transparent,
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(19) },
            VerticalOptions = LayoutOptions.Center
        };
        void ShowEye()
        {
            eye.Content = Theme.Icon(showPassword ? Theme.Icons.EyeOff : Theme.Icons.Eye, Theme.MutedColor, 18);
            var tip = showPassword ? L("Hide password", "Ẩn mật khẩu") : L("Show password", "Hiện mật khẩu");
            SemanticProperties.SetDescription(eye, tip);
            ToolTipProperties.SetText(eye, tip);
        }
        ShowEye();
        Theme.OnTap(eye, () =>
        {
            showPassword = !showPassword;
            pass.IsPassword = !showPassword;
            ShowEye();
        });

        var login = Theme.PrimaryButton(L("Log in", "Đăng nhập"));

        async Task LoginAsync()
        {
            if (!login.IsEnabled) return;
            string? error;
            bool wrongPassword = false;
            if (username.Trim().Length == 0 || password.Length == 0)
                error = L("Enter your username and password.", "Hãy nhập tên đăng nhập và mật khẩu.");
            else
            {
                login.IsEnabled = false; // UPD1.2 D: nút mờ + chữ "Đang đăng nhập…", chống bấm hai lần (cả khi bấm Enter)
                login.Text = L("Logging in…", "Đang đăng nhập…");
                try
                {
                    wrongPassword = !await Db.LoginAsync(username.Trim(), password);
                    error = wrongPassword ? L("Wrong username or password.", "Sai tên đăng nhập hoặc mật khẩu.") : null;
                }
                catch (Exception ex)
                {
                    error = Db.Describe(ex);
                }
                login.IsEnabled = true;
                login.Text = L("Log in", "Đăng nhập");
            }

            if (error == null)
            {
                pass.Text = "";
                await ((App)Application.Current!).ShowMainAsync();
                return;
            }

            await Dialogs.AlertAsync(this, L("Can't log in", "Không đăng nhập được"), error, "OK");
            // Form giữ nguyên: chỉ xóa mật khẩu khi gõ sai; lỗi kết nối thì giữ để bấm đăng nhập lại ngay
            if (wrongPassword) pass.Text = "";
            (username.Trim().Length == 0 ? user : pass).Focus();
        }

        login.Clicked += async (s, e) => await LoginAsync();
        user.Completed += (s, e) => pass.Focus();
        pass.Completed += async (s, e) => await LoginAsync();

        var language = Theme.Segmented("EN", "VI", AppState.IsEnglish,
            () => { AppState.Language = AppLanguage.English; Render(); },
            () => { AppState.Language = AppLanguage.Vietnamese; Render(); });
        language.HorizontalOptions = LayoutOptions.Center;

        // UPD1.2 C1, C2: quầy dùng chung máy đăng nhập bằng PIN; nhân viên xem ca / chấm công bằng Mã NV + PIN
        var pinLogin = Theme.OutlineButton(L("Counter login with PIN", "Đăng nhập quầy bằng PIN"));
        pinLogin.Clicked += async (s, e) => await ((App)Application.Current!).PinLoginAsync();
        var myInfo = Theme.LinkButton(L("My info · clock in / out", "Thông tin của tôi · vào ca / tan ca"));
        myInfo.HorizontalOptions = LayoutOptions.Center;
        myInfo.Clicked += async (s, e) => await Navigation.PushModalAsync(new MyInfoPage(), false);

        var leaf = Theme.Icon(Theme.Icons.Leaf, Theme.Accent, 44);
        var title = Theme.TitleLabel("Study Café");
        title.HorizontalOptions = LayoutOptions.Center;
        var subtitle = Theme.MutedLabel(L("Log in to start your shift", "Đăng nhập để vào ca"));
        subtitle.HorizontalOptions = LayoutOptions.Center;

        var card = Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 16,
            Children =
            {
                leaf, title, subtitle,
                Theme.Field(L("Username", "Tên đăng nhập"), user),
                Theme.Field(L("Password", "Mật khẩu"), pass, eye),
                login, pinLogin, myInfo, language
            }
        }, padding: new Thickness(28));
        card.VerticalOptions = LayoutOptions.Center;

        Content = new ScrollView { Content = new Grid { Padding = new Thickness(20), Children = { card } } };
    }
}
