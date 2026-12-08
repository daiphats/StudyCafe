namespace StudyCafe_Ver1;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new LoginPage())   // đăng nhập xong LoginPage đổi sang AppShell
        {
            Title = "Study Café",
            Width = 1360,
            Height = 900,
            MinimumWidth = 1200,
            MinimumHeight = 720
        };
    }

    public void Logout()
    {
        AppState.StaffId = 0;
        AppState.StaffName = "";
        AppState.Role = UserRole.Staff;
        Windows[0].Page = new LoginPage();
    }
}
