namespace StudyCafe_Ver1;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell())
        {
            Title = "Study Café",
            Width = 1360,
            Height = 900,
            MinimumWidth = 1200,
            MinimumHeight = 720
        };
    }
}