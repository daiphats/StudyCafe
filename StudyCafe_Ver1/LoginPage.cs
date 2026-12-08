namespace StudyCafe_Ver1;

/// <summary>Màn hình đăng nhập, hiện trước khi vào Dashboard.</summary>
public class LoginPage : ContentPage
{
    static string L(string en, string vi) => AppState.L(en, vi);

    string username = "";
    string password = "";

    public LoginPage()
    {
        BackgroundColor = Theme.Bg;
        Render();
    }

    void Render()
    {
        var user = new Entry { Text = username, Placeholder = L("Username", "Tên đăng nhập") };
        var pass = new Entry { Text = password, Placeholder = L("Password", "Mật khẩu"), IsPassword = true };
        user.TextChanged += (s, e) => username = e.NewTextValue ?? "";
        pass.TextChanged += (s, e) => password = e.NewTextValue ?? "";

        var error = Theme.BodyLabel("", 13);
        var errorBox = Theme.CardBox(error, Theme.Warn, radius: 16, padding: new Thickness(14, 10));
        errorBox.IsVisible = false;

        var login = Theme.PrimaryButton(L("Log in", "Đăng nhập"));

        async Task LoginAsync()
        {
            if (!login.IsEnabled) return;
            login.IsEnabled = false;
            string? message = null;
            try
            {
                if (await Db.LoginAsync(username.Trim(), password))
                {
                    Window.Page = new AppShell();
                    return;
                }
                message = L("Wrong username or password.", "Sai tên đăng nhập hoặc mật khẩu.");
            }
            catch (Exception ex)
            {
                message = Db.Describe(ex);
            }
            error.Text = message;
            errorBox.IsVisible = true;
            login.IsEnabled = true;
        }

        login.Clicked += async (s, e) => await LoginAsync();
        user.Completed += (s, e) => pass.Focus();
        pass.Completed += async (s, e) => await LoginAsync();

        var language = Theme.Segmented("EN", "VI", AppState.IsEnglish,
            () => { AppState.Language = AppLanguage.English; Render(); },
            () => { AppState.Language = AppLanguage.Vietnamese; Render(); });
        language.HorizontalOptions = LayoutOptions.Center;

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
                Theme.Field(L("Password", "Mật khẩu"), pass),
                errorBox, login, language
            }
        }, padding: new Thickness(32));
        card.WidthRequest = 400;
        card.HorizontalOptions = LayoutOptions.Center;
        card.VerticalOptions = LayoutOptions.Center;

        Content = new ScrollView { Content = new Grid { Padding = new Thickness(24), Children = { card } } };
    }
}
