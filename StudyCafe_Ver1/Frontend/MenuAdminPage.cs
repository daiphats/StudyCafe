namespace StudyCafe_Ver1;

/// <summary>
/// QUẢN LÝ THỰC ĐƠN (UPD1.2 C4, chỉ quản lý). Thêm / sửa món, đổi giá, tên file ảnh, ngừng bán / bán lại.
/// Không xóa món vì hóa đơn cũ còn tham chiếu. Giá mới chỉ áp cho món gọi từ giờ (hóa đơn cũ giữ giá lúc gọi).
/// </summary>
public class MenuAdminPage : AppPage
{
    protected override string NavKey => "menu";

    static int? categoryFilter;
    MenuItem? form;   // null = không mở form; Id = 0 = món mới
    string fName = "", fPrice = "", fImage = "";

    protected override async Task<IEnumerable<View>> BuildBodyAsync()
    {
        if (!AppState.InManager) return OwnerOnly();
        var items = Db.MenuItemsAsync();
        var categories = Db.CategoriesAsync();
        await Task.WhenAll(items, categories);
        return new View[] { Columns((2, ListCard(items.Result, categories.Result)), (1, FormCard(categories.Result))) };
    }

    View ListCard(List<MenuItem> items, List<(int Id, string Name)> categories)
    {
        var add = Theme.SmallButton(L("+ New item", "+ Thêm món"), primary: true);
        add.Clicked += async (s, e) =>
        {
            form = new MenuItem(0, categoryFilter ?? categories.First().Id, "", "", 0, null, true);
            (fName, fPrice, fImage) = ("", "", "");
            await ReloadAsync();
        };

        var tabs = Theme.ChipRow(4);
        foreach (var (id, name) in new List<(int? Id, string Name)> { (null, L("All", "Tất cả")) }.Concat(categories.Select(c => ((int?)c.Id, c.Name))))
        {
            var chip = Theme.Chip(name, categoryFilter == id);
            chip.Clicked += async (s, e) => { categoryFilter = id; await ReloadAsync(); };
            Theme.Place(tabs, chip);
        }

        var list = new VerticalStackLayout { Spacing = 0 };
        list.Add(Columns((2.2, Cell(L("Item", "Món"), true)), (1.3, Cell(L("Category", "Loại"), true)), (1.3, Cell(L("Price", "Giá"), true)),
                         (1.1, Cell(L("Image file", "File ảnh"), true)), (1.4, Cell(L("Status", "Trạng thái"), true)), (1, Cell(""))));
        foreach (var m in items.Where(i => categoryFilter == null || i.CategoryId == categoryFilter))
        {
            var edit = Theme.SmallButton(L("Edit", "Sửa"), primary: false);
            edit.Clicked += async (s, e) =>
            {
                form = m;
                (fName, fPrice, fImage) = (m.Name, m.Price.ToString("0"), m.Image ?? "");
                await ReloadAsync();
            };
            var status = m.OnSale ? Theme.Badge(L("On sale", "Đang bán"), Theme.Soft, Theme.Text) : Theme.Badge(L("Stopped", "Ngừng bán"), Theme.Warn, Theme.OwnerText);
            status.VerticalOptions = LayoutOptions.Center;
            var row = Columns((2.2, Cell(m.Name, true)), (1.3, Cell(m.Category)), (1.3, Cell(AppState.Money(m.Price))),
                              (1.1, Cell(m.Image ?? "—")), (1.4, status), (1, edit));
            row.Padding = new Thickness(0, 6);
            if (form?.Id == m.Id) row.BackgroundColor = Theme.Soft;
            list.Add(Divider());
            list.Add(row);
        }
        return Theme.CardBox(new VerticalStackLayout { Spacing = 14, Children = { CardHeader(L("Menu", "Thực đơn"), add), tabs, list } });
    }

    View FormCard(List<(int Id, string Name)> categories)
    {
        if (form == null)
            return Theme.CardBox(Theme.MutedLabel(L("Pick an item to edit, or add a new one.", "Chọn một món để sửa, hoặc thêm món mới.")));
        var current = form;

        var picker = new Picker { ItemsSource = categories.Select(c => c.Name).ToList(), SelectedIndex = Math.Max(0, categories.FindIndex(c => c.Id == current.CategoryId)) };
        picker.SelectedIndexChanged += (s, e) => { if (picker.SelectedIndex >= 0) form = form! with { CategoryId = categories[picker.SelectedIndex].Id }; };
        var name = new Entry { Text = fName, MaxLength = 100, Placeholder = L("e.g. Iced latte", "VD: Latte đá") };
        name.TextChanged += (s, e) => fName = e.NewTextValue ?? "";
        var price = new Entry { Text = fPrice, Keyboard = Keyboard.Numeric, MaxLength = 9, Placeholder = "30000" };
        price.TextChanged += (s, e) => fPrice = e.NewTextValue ?? "";
        var image = new Entry { Text = fImage, MaxLength = 100, Placeholder = L("e.g. latte_da.jpg (in Resources/Images)", "VD: latte_da.jpg (trong Resources/Images)") };
        image.TextChanged += (s, e) => fImage = e.NewTextValue ?? "";

        var sale = Theme.ChipRow(2);
        foreach (var (on, text) in new[] { (true, L("On sale", "Đang bán")), (false, L("Stopped", "Ngừng bán")) })
        {
            var chip = Theme.Chip(text, current.OnSale == on);
            chip.Clicked += async (s, e) => { form = form! with { OnSale = on }; await ReloadAsync(); };
            Theme.Place(sale, chip);
        }

        var save = Theme.PrimaryButton(L("Save", "Lưu"));
        save.OnSave(async () =>
        {
            var digits = new string(fPrice.Where(char.IsDigit).ToArray());
            if (digits.Length == 0 || digits.Length > 9)
            {
                await DisplayAlertAsync(L("Not saved", "Chưa lưu"), L("Enter a price in VND, digits only.", "Nhập giá bằng số (đồng)."), "OK");
                return;
            }
            var item = form! with { Name = fName.Trim(), Price = decimal.Parse(digits), Image = fImage.Trim().Length == 0 ? null : fImage.Trim() };
            if (await TryAsync(() => Db.SaveMenuItemAsync(item)))
            {
                form = null;
                await ReloadAsync();
            }
        });
        var cancel = Theme.OutlineButton(L("Cancel", "Hủy"));
        cancel.Clicked += async (s, e) => { form = null; await ReloadAsync(); };

        return Theme.CardBox(new VerticalStackLayout
        {
            Spacing = 14,
            Children =
            {
                CardHeader(current.Id == 0 ? L("New item", "Thêm món") : L($"Edit {current.Name}", $"Sửa {current.Name}")),
                Theme.Field(L("Category", "Loại món"), picker),
                Theme.Field(L("Name", "Tên món"), name),
                Theme.Field(L("Price (VND)", "Giá (đồng)"), price),
                Theme.Field(L("Image file name (optional)", "Tên file ảnh (không bắt buộc)"), image),
                new VerticalStackLayout { Spacing = 6, Children = { Theme.FieldLabel(L("Status", "Trạng thái")), sale } },
                Theme.MutedLabel(L("A new price applies to items ordered from now on.", "Giá mới áp cho món gọi từ bây giờ; hóa đơn cũ giữ giá lúc gọi."), 12.5),
                new HorizontalStackLayout { Spacing = 10, Children = { save, cancel } }
            }
        }, Theme.Soft);
    }
}
