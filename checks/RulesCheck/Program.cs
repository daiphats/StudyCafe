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

// làm tròn tiền chỗ giống round() của SQL Server
Check(Billing.SeatFee(30, 25001) == 12501, "lam-tron-nua-dong");

// mật khẩu: tài khoản mới phải có từ 6 ký tự, khi sửa được để trống để giữ mật khẩu cũ
Check(!Rules.PasswordOk(true, "") && !Rules.PasswordOk(false, "1") && !Rules.PasswordOk(true, "12345"), "mat-khau-ngan");
Check(Rules.PasswordOk(false, "") && Rules.PasswordOk(true, "123456"), "mat-khau-ok");

// BUG-14: đồng hồ máy chậm hơn database thì thời lượng không được âm
AppState.Language = AppLanguage.Vietnamese;
Check(AppState.Duration(TimeSpan.FromMinutes(-5)) == "0 phút" && AppState.Duration(TimeSpan.FromMinutes(75)) == "1 giờ 15", "thoi-luong-am");

// tổng giờ làm đọc từ SQL là số lẻ bị cắt (5 giờ 08 = 5.133333), không được hụt 1 phút
Check(AppState.Duration(TimeSpan.FromHours(5.133333)) == "5 giờ 8" && AppState.Duration(TimeSpan.FromHours(3.066666)) == "3 giờ 4", "gio-lam-hut-phut");
Check(AppState.Duration(new TimeSpan(0, 59, 59)) == "59 phút", "giay-le-khong-lam-tron-len-phut");

// N-02: đổi lịch mà giờ cũ không còn chọn được thì phải trả về giờ cũ để báo
var homNay = new DateTime(2026, 12, 30);
var gioTrong = new List<TimeSpan> { TimeSpan.FromHours(9), TimeSpan.FromHours(10) };
var lich = homNay.AddHours(9);
Check(Rules.MovedFrom(lich, homNay, TimeSpan.FromHours(9), gioTrong) == null, "gio-cu-con-chon-duoc");
Check(Rules.MovedFrom(homNay.AddHours(8), homNay, TimeSpan.FromHours(8), gioTrong) == homNay.AddHours(8), "gio-cu-da-qua");
Check(Rules.MovedFrom(lich.AddDays(-1), homNay, TimeSpan.FromHours(9), gioTrong) == lich.AddDays(-1), "ngay-cu-da-qua");

Console.WriteLine("RULES OK");
