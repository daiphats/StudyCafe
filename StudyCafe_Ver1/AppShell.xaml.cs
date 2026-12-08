namespace StudyCafe_Ver1;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        FlyoutBehavior = FlyoutBehavior.Disabled;   // tắt menu trượt bên trái
        Items.Clear();                              // bỏ trang MainPage mặc định
        Items.Add(new ShellContent
        {
            Title = "Tổng quan",
            Route = "TongQuan",
            ContentTemplate = new DataTemplate(typeof(DashboardPage))
        });

        // TODO [Điều hướng]: thêm các trang khác ở đây
    }
}