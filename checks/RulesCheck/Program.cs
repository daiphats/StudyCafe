using StudyCafe_Ver1;

void Check(bool ok, string name) { if (!ok) throw new Exception("FAIL: " + name); }

// đọc số nhập vào
Check(Rules.Whole(" 7 ") == 7 && Rules.Whole("20") == 20, "whole-ok");
foreach (var bad in new[] { "7.5", "2,5", "1.000", "-5", "", "abc", "1234567890" })
    Check(Rules.Whole(bad) == null, "whole-bad " + bad);
Check(Rules.Money("20000") == 20000 && Rules.Money("20.000") == 20000 && Rules.Money(" 1,250,000 ") == 1250000 && Rules.Money("0") == 0, "money-ok");
foreach (var bad in new[] { "7.5", "250.00", "1.000,000", "-1", "", "1234567890123" })
    Check(Rules.Money(bad) == null, "money-bad " + bad);

// voucher hay khuyến mãi tự động (voucher, khuyến mãi, người bán đã bấm chọn)
Check(Rules.PickVoucher(20000, 10000, null), "voucher-lon-hon");
Check(!Rules.PickVoucher(10000, 20000, null), "km-lon-hon");
Check(!Rules.PickVoucher(20000, 10000, false), "giu-lua-chon-km");
Check(Rules.PickVoucher(10000, 20000, true), "giu-lua-chon-voucher");
Check(Rules.PickVoucher(20000, 0, false), "het-km");
Check(!Rules.PickVoucher(0, 0, null), "giam-0d");
Check(!Rules.PickVoucher(0, 10000, true), "giam-0d-co-km");

// giỏ món lấy giá mới, bỏ món đã ngừng bán
var cu = new Dish(1, "Cafe", "Đen", 40000);
var bo = new Dish(2, "Cafe", "Bạc xỉu", 30000);
var gio = new List<CartLine> { new(cu) { Quantity = 2, Note = "ít đá" }, new(bo), new(cu) };
var daBo = Rules.RefreshCart(gio, [cu with { Price = 45000 }]);
Check(gio.Count == 2 && gio.All(c => c.Dish.Price == 45000), "gia-moi");
Check(gio[0].Quantity == 2 && gio[0].Note == "ít đá" && gio[1].Note == "", "giu-so-luong-ghi-chu");
Check(daBo.SequenceEqual(["Bạc xỉu"]), "ten-mon-bi-bo");

// ghi chú nhanh: ít / không của cùng một thứ thay nhau, ghi chú khác giữ nguyên
Check(Rules.ToggleNote("", "Ít đá") == "Ít đá" && Rules.ToggleNote("Ít đá", "Ít đá") == "", "ghi-chu-bat-tat");
Check(Rules.ToggleNote("Ít đá, Ít đường", "Không đá") == "Ít đường, Không đá", "ghi-chu-khong-thay-it");
Check(Rules.ToggleNote("Không đường, mang về", "Ít đường") == "mang về, Ít đường", "ghi-chu-it-thay-khong");
Check(Rules.ToggleNote("Ít đá", "Size L") == "Ít đá, Size L", "ghi-chu-khac");

Console.WriteLine("RULES OK");
