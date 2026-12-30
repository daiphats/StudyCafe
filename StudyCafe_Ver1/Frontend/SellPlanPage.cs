namespace StudyCafe_Ver1;

/// <summary>
/// BÁN GÓI THÀNH VIÊN (UPD1.2 C5). Mở từ Dashboard "Bán gói thành viên", trang Khách hàng, trang Gói & KM.
/// Khách theo SĐT (khách mới nhập thêm tên) → chọn gói → hình thức thanh toán → sp_bangoi tạo DangKyGoi
/// (bắt đầu hôm nay, hết hạn sau SoNgayHL ngày, GioConLai = SoGio) và một hóa đơn loại 'Goi' để tính doanh thu.
/// </summary>
public class SellPlanPage : ContentPage
{
    static string L(string en, string vi) => AppState.L(en, vi);

    static readonly (string Code, string En, string Vi)[] Methods =
        [("TienMat", "Cash", "Tiền mặt"), ("ChuyenKhoan", "Bank transfer", "Chuyển khoản"), ("The", "Card", "Thẻ")];

    readonly Func<Task> onDone;
    readonly CustomerInput customer;
    readonly ContentView plansBox = new(), methodsBox = new();
    readonly Button sell = Theme.PrimaryButton("");
    List<Plan> plans = [];
    Plan? plan;
    string method = "TienMat";
    bool busy;

    public SellPlanPage(string phone, string name, Func<Task> onDone)
    {
        this.onDone = onDone;
        BackgroundColor = Theme.Bg;
        customer = new CustomerInput(phone, name, optional: false);

        var close = Theme.OutlineButton(L("Close", "Đóng"));
        close.Clicked += async (s, e) => { if (!busy) await Navigation.PopModalAsync(); };
        sell.OnSave(async () => await SellAsync(), L("Selling…", "Đang bán gói…"));
        var header = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        header.Add(Theme.HeadingLabel(L("Sell membership", "Bán gói thành viên")), 0, 0);
        header.Add(close, 1, 0);

        var card = Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 16,
            Children =
            {
                header, customer.View,
                Theme.FieldLabel(L("Plan", "Gói")), plansBox,
                Theme.FieldLabel(L("Payment method", "Hình thức thanh toán")), methodsBox,
                sell
            }
        }, padding: new Thickness(28));
        card.WidthRequest = 560;
        card.HorizontalOptions = LayoutOptions.Center;
        card.VerticalOptions = LayoutOptions.Center;
        Content = new ScrollView { Content = new Grid { Padding = new Thickness(24), Children = { card } } };
        ShowMethods();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            plans = await Db.PlansAsync();
            plan ??= plans.FirstOrDefault();
            ShowPlans();
        }
        catch (Exception ex) { plansBox.Content = Theme.BodyLabel(Db.Describe(ex)); }
    }

    void ShowPlans()
    {
        var list = new VerticalStackLayout { Spacing = 8 };
        foreach (var p in plans)
        {
            var what = p.Hours is { } h ? L($"{h} hours, valid {p.Days} days", $"{h} giờ, dùng trong {p.Days} ngày")
                                        : L($"Unlimited seat time for {p.Days} days", $"Ngồi không giới hạn trong {p.Days} ngày");
            var chip = Theme.Chip($"{p.Name} · {what} · {AppState.Money(p.Price)}", p.Id == plan?.Id);
            chip.HorizontalOptions = LayoutOptions.Fill;
            chip.Clicked += (s, e) => { plan = p; ShowPlans(); };
            list.Add(chip);
        }
        if (plans.Count == 0) list.Add(Theme.EmptyState(L("No plan is set up in the database (table GoiThanhVien).", "Chưa có gói nào trong database (bảng GoiThanhVien)."), 13));
        plansBox.Content = list;
        UpdateButton();
    }

    void ShowMethods()
    {
        var grid = Theme.ChipRow(3);
        foreach (var (code, en, vi) in Methods)
        {
            var chip = Theme.Chip(L(en, vi), code == method);
            chip.Clicked += (s, e) => { method = code; ShowMethods(); };
            Theme.Place(grid, chip);
        }
        methodsBox.Content = grid;
    }

    void UpdateButton()
    {
        sell.Text = plan == null ? L("Sell plan", "Bán gói") : $"{L("Sell plan", "Bán gói")} · {AppState.Money(plan.Price)}";
        sell.IsEnabled = plan != null && !busy;
    }

    async Task SellAsync()
    {
        if (busy || plan == null) return;
        var m = Methods.First(x => x.Code == method);
        var methodText = L(m.En, m.Vi);
        var who = customer.Name.Length > 0 ? $"{customer.Name} · {customer.Phone}" : customer.Phone;
        if (!await Dialogs.ConfirmAsync(this, L("Confirm sale", "Xác nhận bán gói"),
                $"{who}\n{plan.Name}\n{methodText}: {AppState.Money(plan.Price)}", L("Sell", "Bán"), L("Back", "Quay lại")))
            return;
        busy = true;
        UpdateButton();
        try
        {
            await Db.SellPlanAsync(customer.Phone, customer.Name, plan, method);
            // UPD1.2 D: thông báo tự tắt ở trang phía sau thay cho hộp thoại phải bấm OK
            AppPage.NextToast = L($"Plan sold: {plan.Name}, ends {DateTime.Today.AddDays(plan.Days):dd/MM/yyyy}",
                                  $"Đã bán gói {plan.Name}, hết hạn {DateTime.Today.AddDays(plan.Days):dd/MM/yyyy}");
            busy = false;
            await Navigation.PopModalAsync();
            await onDone();
            return;
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync(this, L("Not sold", "Chưa bán được"), Db.Describe(ex));
            if (await AppPage.HandleStaffDisabledAsync(ex, this)) { busy = false; return; }
        }
        busy = false;
        UpdateButton();
    }
}
