namespace StudyCafe_Ver1;

/// <summary>
/// MÀN HÌNH KHÓA QUẦY (UPD1.2 C1). Hiện khi: bấm "Đăng nhập bằng PIN" ở form đăng nhập, bấm "Khóa / đổi người"
/// trên thanh trên, hoặc không ai chạm máy 5 phút (App.xaml.cs). Đổi người không cần đăng xuất.
/// </summary>
public class LockPage : ContentPage
{
    static string L(string en, string vi) => AppState.L(en, vi);

    readonly PinPicker picker;

    /// onUnlocked: PIN đúng (AppState đã chuyển sang người mới). onPassword: bấm "Đăng nhập bằng mật khẩu".
    public LockPage(Func<Task> onUnlocked, Func<Task> onPassword)
    {
        BackgroundColor = Theme.Bg;
        picker = new PinPicker(L("Who's at the counter?", "Ai đang đứng quầy?"), managersOnly: false, async staff =>
        {
            Db.SignIn(staff);
            await onUnlocked();
        });

        var me = Theme.LinkButton(L("My info · clock in / out", "Thông tin của tôi · vào ca / tan ca"));
        me.HorizontalOptions = LayoutOptions.Center;
        me.Clicked += async (s, e) => await Navigation.PushModalAsync(new MyInfoPage(), false);
        var password = Theme.LinkButton(L("Log in with password", "Đăng nhập bằng mật khẩu"));
        password.HorizontalOptions = LayoutOptions.Center;
        password.Clicked += async (s, e) => { if (!picker.Busy) await onPassword(); };

        var leaf = Theme.Icon(Theme.Icons.Leaf, Theme.Accent, 40);
        var card = Theme.CardBox(new VerticalStackLayout { Spacing = 18, Children = { leaf, picker, me, password } }, padding: new Thickness(28));
        card.MaximumWidthRequest = 520;
        card.VerticalOptions = LayoutOptions.Center;
        Content = new ScrollView { Content = new Grid { Padding = new Thickness(20), Children = { card } } };
    }

    protected override bool OnBackButtonPressed() => true; // không thoát màn hình khóa bằng nút Back

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await picker.LoadAsync();
    }
}
