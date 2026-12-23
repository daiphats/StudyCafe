namespace StudyCafe_Ver1;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        FlyoutBehavior = FlyoutBehavior.Disabled;   // tắt menu trượt bên trái, điều hướng bằng thanh trên (AppHeader)
        AddPage("TongQuan", typeof(DashboardPage));
        AddPage("Bookings", typeof(BookingsPage));
        AddPage("Order", typeof(OrderPage));
        AddPage("Customers", typeof(CustomersPage));
        // UPD1.2 C4: trang chủ quán
        AddPage("Staff", typeof(StaffPage));
        AddPage("Reports", typeof(ReportsPage));
        AddPage("MenuAdmin", typeof(MenuAdminPage));
        AddPage("Promos", typeof(PromosPage));
        AddPage("Orders", typeof(OrdersAdminPage));
        AddPage("ShiftCash", typeof(ShiftCashPage));

        // TODO [Điều hướng]: thêm các trang khác ở đây và trong AppPage.OnNavigate
    }

    void AddPage(string route, Type page) =>
        Items.Add(new ShellContent { Route = route, ContentTemplate = new DataTemplate(page) });
}
