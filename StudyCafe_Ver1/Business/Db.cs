using System.Security.Cryptography;
using Microsoft.Data.SqlClient;

namespace StudyCafe_Ver1;

/// <summary>
/// LỚP 2 – XỬ LÝ NGHIỆP VỤ & TRUY VẤN (BLL / Facade), tham khảo mô hình 3 lớp của Lab 08.
///
/// Cách phân tách 3 lớp trong StudyCafe:
/// - Lớp 1 (Database.cs): Lo kết nối SQL Server, SqlParameter, 4 bước ADO.NET và Transaction.
/// - Lớp 2 (Db.cs - file này): Khởi tạo đối tượng "Database db = new Database();" rồi viết toàn bộ câu SQL
///   và lời gọi Stored Procedure theo từng nghiệp vụ (đăng nhập, đặt chỗ, check-in, gọi món, check-out, thống kê).
/// - Lớp 3 (Các trang UI như DashboardPage, BookingsPage, CheckoutPage...): Chỉ gọi hàm từ Db.cs,
///   tuyệt đối không viết câu SQL và không đụng trực tiếp vào SqlConnection hay Database.cs.
/// </summary>
public static class Db
{
    // Giống mẫu Lab 08 (Nhanvien.cs khởi tạo "Database db = new Database();"):
    // Lớp nghiệp vụ chỉ giao tiếp với SQL Server thông qua đối tượng db của Lớp 1.
    static readonly Database db = new Database();

    // Đọc cột chuỗi có thể NULL an toàn từ SqlDataReader (tránh lỗi InvalidCastException khi gặp DBNull)
    static string? Text(SqlDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);

    /// <summary>
    /// Khách đặt đến mà chỗ chưa vào được: 50006 (còn người ngồi) hoặc 50009 (đang giữ cho lịch khác) → app mời chuyển chỗ.
    /// Đặt hàm này ở Lớp 2 (Db.cs) để Lớp 3 (Frontend/AppHeader.cs) không phải using Microsoft.Data.SqlClient.
    /// </summary>
    public static bool IsSeatOccupiedError(Exception ex)
    {
        SqlException? sqlEx = ex as SqlException;
        if (sqlEx != null && (sqlEx.Number == 50006 || sqlEx.Number == 50009))
        {
            return true;
        }
        return false;
    }

    /// Kiểm tra lỗi 50041 (nhân viên đang đăng nhập đã bị quản lý ngừng hoạt động).
    public static bool IsStaffDisabledError(Exception ex) =>
        ex is SqlException sql && sql.Number == 50041;

    /// <summary>
    /// Dịch mã lỗi SQL Server (50001–50019 khai báo trong schema.sql và lenhcosodulieu.sql)
    /// sang thông báo song ngữ dễ hiểu để hiển thị ở Lớp 3 (UI).
    /// </summary>
    public static string Describe(Exception ex) => ex is SqlException sql ? sql.Number switch
    {
        2812 or 208 => AppState.L("The database is out of date. Run TaoDatabase.bat.", "Database chưa cập nhật. Hãy chạy TaoDatabase.bat."),
        50001 => AppState.L("This seat is not available.", "Chỗ này không dùng được."),
        50002 => AppState.L("End time must be after start time, on the same day.", "Giờ kết thúc phải sau giờ bắt đầu, trong cùng ngày."),
        50003 => AppState.L("The start time is in the past.", "Giờ bắt đầu đã qua."),
        50004 => AppState.L("Too many people for this seat or room.", "Số người vượt sức chứa."),
        50005 => AppState.L("This time overlaps another booking.", "Khung giờ này trùng lịch đã đặt."),
        50006 => AppState.L("Someone is using this seat.", "Chỗ này đang có người dùng."),
        50007 => AppState.L("New customer: please enter a name.", "Khách mới: vui lòng nhập họ tên."),
        50008 => AppState.L("This booking is no longer active.", "Lịch đặt này không còn hiệu lực."),
        50009 => AppState.L("This seat is booked soon, pick another one.", "Chỗ này sắp có khách đặt, hãy chọn chỗ khác."),
        50010 => AppState.L("Check-in opens 30 minutes before the booking and closes 15 minutes after it starts.",
                            "Chỉ nhận chỗ từ 30 phút trước giờ đặt đến 15 phút sau giờ đặt."),
        50011 => AppState.L("Phone number must be at least 8 digits, digits only.", "Số điện thoại phải có ít nhất 8 chữ số, chỉ gồm số."),
        50012 => AppState.L("This session is already checked out.", "Phiên này đã được thanh toán."),
        50013 => AppState.L("The amount has changed (time passed, new items or a new price). Please check the bill again.",
                            "Số tiền đã thay đổi (qua mốc giờ, có món mới hoặc giá món vừa đổi). Hãy xem lại hóa đơn."),
        50014 => AppState.L("Please choose a payment method.", "Hãy chọn hình thức thanh toán."),
        50015 => AppState.L("The discount is not valid.", "Số tiền giảm giá không hợp lệ."),
        50016 => AppState.L("The membership plan does not have enough hours left.", "Gói thành viên không còn đủ giờ."),
        50017 => AppState.L("This customer already has a booking at this time.", "Khách này đã có lịch đặt trùng khung giờ."),
        50018 => AppState.L("Rescheduling can't change the customer. Cancel and make a new booking instead.",
                            "Đổi lịch không đổi được khách. Hãy hủy lịch này rồi đặt lịch mới."),
        50019 => AppState.L($"Bookings can be made up to {MaxAdvanceDays} days ahead.", $"Chỉ nhận đặt trước tối đa {MaxAdvanceDays} ngày."),
        // UPD1.2 giai đoạn B (Database/upd1_2.sql)
        50020 => AppState.L("Can't extend past closing time.", "Không gia hạn quá giờ đóng cửa được."),
        50021 => AppState.L("Can't extend: the next booking of this seat starts before then. Move the customer to another seat.",
                            "Không gia hạn được: chỗ này có lịch đặt kế tiếp trước giờ đó. Hãy chuyển khách sang chỗ khác."),
        50042 => AppState.L($"This seat is booked at {sql.Message}. Choose an earlier leaving time or another seat.",
                            $"Chỗ này có lịch đặt lúc {sql.Message}. Hãy chọn giờ về sớm hơn hoặc chỗ khác."),
        50022 => AppState.L("All 30 buzzers are in use. Collect a buzzer from a delivered order first.",
                            "Cả 30 thẻ rung đang được dùng. Hãy thu hồi thẻ của đơn đã giao trước."),
        50023 => AppState.L("The order is empty. Add at least one item.", "Đơn chưa có món nào. Hãy thêm ít nhất một món."),
        50024 => AppState.L("An item is no longer on sale. Remove it and try again.", "Có món đã ngừng bán. Hãy bỏ món đó rồi thử lại."),
        50025 => AppState.L("This order already moved to another step. The list has been refreshed.",
                            "Đơn này đã chuyển sang bước khác. Danh sách đã được tải lại."),
        // UPD1.2 giai đoạn C
        50026 => AppState.L("Only a manager can do this.", "Chỉ quản lý mới làm được việc này."),
        50027 => AppState.L("Too many wrong PINs. Try again in 1 minute.", "Nhập sai PIN quá 5 lần. Thử lại sau 1 phút."),
        50028 => AppState.L("You already clocked in. Clock out first.", "Bạn đã vào ca rồi. Hãy tan ca trước."),
        50029 => AppState.L("You haven't clocked in yet.", "Bạn chưa vào ca."),
        50030 => AppState.L("This phone number already belongs to another customer.", "Số điện thoại này đã có khách khác dùng."),
        50031 => AppState.L("This username is taken.", "Tên đăng nhập này đã có người dùng."),
        50032 => AppState.L("You can't deactivate or demote your own account.", "Không thể tự ngừng hoặc hạ quyền tài khoản của chính mình."),
        50033 => AppState.L("Some information is missing or not valid.", "Thông tin nhập còn thiếu hoặc không hợp lệ."),
        50034 => AppState.L("This voucher code does not exist.", "Mã voucher không tồn tại."),
        50035 => AppState.L("This voucher code has already been used.", "Mã voucher này đã được dùng."),
        50036 => AppState.L("This voucher is expired, not valid yet, or switched off.", "Mã voucher đã hết hạn, chưa tới ngày dùng hoặc đã bị tắt."),
        50037 => AppState.L("Shift cash is already closed for this person on that day, so their shifts cannot be changed.", "Ngày này đã chốt tiền của người đó, không đổi phân ca được."),
        50038 => AppState.L("The cash to hand in has changed since this page was opened. Check the new amount, then close again.", "Số tiền phải thu đã đổi từ lúc mở trang. Hãy xem lại số mới rồi chốt."),
        50039 => AppState.L("Too many wrong passwords. Try again in 1 minute.", "Nhập sai mật khẩu quá 5 lần. Thử lại sau 1 phút."),
        50040 => AppState.L("Bookings must be within opening hours.", "Khung giờ đặt phải nằm trong giờ mở cửa."),
        50041 => AppState.L("Your account has been deactivated. The counter will now lock so another staff member can sign in.",
                            "Tài khoản của bạn đã ngừng hoạt động. Quầy sẽ khóa lại để nhân viên khác đăng nhập."),
        50043 => AppState.L("Start and end times must be on a 30-minute mark.", "Giờ bắt đầu và kết thúc phải đúng mốc 30 phút."),
        50044 => AppState.L("The café is closed now, so check-in is not available.", "Quán đang ngoài giờ mở cửa nên chưa check-in được."),
        50045 => AppState.L("The leaving time is after closing time.", "Giờ dự kiến về sau giờ đóng cửa."),
        50046 => AppState.L("This customer's day pass is already in use at another seat. Check the other person in as a walk-in.",
                            "Khách này có gói theo ngày và đang ngồi chỗ khác. Hãy check-in người còn lại như khách vãng lai."),
        50047 => AppState.L("This item name already exists. Edit that item instead.", "Tên món này đã có. Hãy sửa món đó thay vì thêm mới."),
        50048 => AppState.L("This customer is using more than one seat. Check out the extra seats before selling a day pass.",
                            "Khách này đang ngồi nhiều chỗ. Hãy check-out bớt trước khi bán gói theo ngày."),
        // UPD1.2 D: lỗi không lường trước: nói phải làm gì, không hiện câu lỗi kỹ thuật (câu gốc ghi ra cửa sổ Output khi chạy Debug)
        -1 or 2 or 53 or 258 or 4060 or 18456 or 233 or 10054 or 10060 or 11001 => AppState.L(
            "Can't reach the database. Check that SQL Server is running (or run TaoDatabase.bat), then try again.",
            "Không kết nối được cơ sở dữ liệu. Kiểm tra SQL Server đang chạy (hoặc chạy TaoDatabase.bat) rồi thử lại."),
        _ => Unexpected(ex, sql.Number)
    } : ex is AppError ? ex.Message : Unexpected(ex, null);

    /// Lỗi nghiệp vụ do app tự báo, câu chữ đã song ngữ nên hiện nguyên văn.
    public sealed class AppError(string message) : Exception(message);

    static string Unexpected(Exception ex, int? number)
    {
        System.Diagnostics.Debug.WriteLine($"[Error] {ex}");
        return AppState.L("Something went wrong. Please try again; if it keeps happening, tell the manager", "Có lỗi khi thực hiện. Hãy thử lại; nếu vẫn lỗi, báo quản lý")
               + (number is { } n ? $" (SQL {n})." : ".");
    }

    // =====================================================================
    // 1. ĐĂNG NHẬP
    // =====================================================================

    /// <summary>
    /// Kiểm tra tài khoản (chỉ lấy nhân viên đang hoạt động TrangThai = 1), không đổi người đang đứng quầy.
    /// Mật khẩu không so sánh trực tiếp trong SQL mà lấy chuỗi băm PBKDF2 về kiểm tra bằng Password.Verify.
    /// Đúng trả về nhân viên, sai trả về null. sp_ghinhanmatkhau đếm số lần sai: 5 lần liên tiếp thì khóa 1 phút (lỗi 50039).
    /// </summary>
    public static async Task<StaffCard?> CheckPasswordAsync(string username, string password)
    {
        var rows = await db.QueryAsync(
            "SELECT MaNV, HoTen, MaVaiTro, MatKhauHash FROM NhanVien WHERE TenDangNhap = @u AND TrangThai = 1",
            r => (Id: r.GetInt32(0), Name: r.GetString(1), RoleId: r.GetInt32(2), Hash: r.GetString(3)),
            ("@u", username));
        if (rows.Count == 0) return null;
        bool ok = Password.Verify(password, rows[0].Hash);
        await db.QueryAsync("EXEC sp_ghinhanmatkhau @id, @ok", r => r.GetInt32(0), ("@id", rows[0].Id), ("@ok", ok));
        return ok ? new StaffCard(rows[0].Id, rows[0].Name, rows[0].RoleId == 1) : null;
    }

    /// Ghi người đứng quầy vào AppState (sau khi mật khẩu hoặc PIN đã đúng).
    public static void SignIn(StaffCard staff)
    {
        AppState.StaffId = staff.Id;
        AppState.StaffName = staff.Name;
    }

    /// Đăng nhập ở form chung: đúng thì người này đứng quầy.
    public static async Task<bool> LoginAsync(string username, string password)
    {
        var staff = await CheckPasswordAsync(username, password);
        if (staff == null) return false;
        SignIn(staff);
        return true;
    }

    // =====================================================================
    // 2. GIỜ MỞ CỬA & LỊCH KHÔNG ĐẾN (UPD1.1)
    // =====================================================================

    /// Số ngày tối đa được đặt trước, phải khớp sp_DatCho (mã lỗi 50019).
    public const int MaxAdvanceDays = 14;

    /// Giờ mở / đóng cửa = ca sớm nhất / muộn nhất trong bảng CaLam. Bảng trống hoặc lỗi dữ liệu thì dùng 7:00–23:00.
    public static async Task<(TimeSpan Open, TimeSpan Close)> OpeningHoursAsync()
    {
        var rows = await db.QueryAsync("SELECT MIN(GioBD), MAX(GioKT) FROM CaLam",
            r => (Open: r.IsDBNull(0) ? (TimeSpan?)null : r.GetTimeSpan(0), Close: r.IsDBNull(1) ? (TimeSpan?)null : r.GetTimeSpan(1)));
        var (open, close) = rows.FirstOrDefault();
        return open is { } o && close is { } c && c > o ? (o, c) : (TimeSpan.FromHours(7), TimeSpan.FromHours(23));
    }

    /// Lịch quá 15 phút giữ chỗ mà khách chưa đến → Stored Procedure tự chuyển thành 'KhongDen', trả chỗ cho người khác.
    public static Task ExpireNoShowsAsync() => db.ExecuteProcAsync("sp_capnhatkhongden");

    // =====================================================================
    // 3. CHỖ NGỒI & PHÒNG NHÓM
    // =====================================================================

    /// Lấy sơ đồ tất cả chỗ ngồi và phòng đang hoạt động (HoatDong = 1) kèm trạng thái thời gian thực:
    /// 1 = Đang dùng (có PhienSuDung đang mở), 2 = Đã đặt (sắp tới trong 30 phút hoặc đang giữ chỗ), 0 = Trống.
    public static Task<List<Spot>> SpotsAsync() => db.QueryAsync("""
        DECLARE @now datetime2(0) = SYSDATETIME();
        SELECT c.MaCho, c.TenCho, c.Loai, c.SoNguoiToiDa, c.GiaGio,
               CASE WHEN p.MaPhien IS NOT NULL THEN 1 WHEN n.GioBD <= DATEADD(MINUTE, 30, @now) THEN 2 ELSE 0 END,
               kh.HoTen, n.MaDat, n.HoTen, n.SDT, n.GioBD, n.GioKT, n.SoNguoi, p.GioVao, dp.GioKT
        FROM ChoNgoi c
        LEFT JOIN PhienSuDung p ON p.MaCho = c.MaCho AND p.TrangThai = 'DangDung'
        LEFT JOIN KhachHang kh ON kh.MaKH = p.MaKH
        LEFT JOIN DatCho dp ON dp.MaDat = p.MaDat
        OUTER APPLY (SELECT TOP 1 d.MaDat, k.HoTen, k.SDT, d.GioBD, d.GioKT, d.SoNguoi
                     FROM DatCho d JOIN KhachHang k ON k.MaKH = d.MaKH
                     WHERE d.MaCho = c.MaCho AND d.TrangThai = 'DaDat'
                       AND @now <= DATEADD(MINUTE, 15, d.GioBD) AND CAST(d.GioBD AS date) = CAST(@now AS date)
                     ORDER BY d.GioBD) n
        WHERE c.HoatDong = 1
        ORDER BY c.MaCho
        """, r =>
    {
        bool isRoom = r.GetString(2) == "Phong";
        var next = r.IsDBNull(7) ? null : new Booking(r.GetInt32(7), r.GetInt32(0), r.GetString(1), isRoom,
            r.GetString(8), r.GetString(9), r.GetDateTime(10), r.GetDateTime(11), r.GetInt32(12), "DaDat");
        var status = r.GetInt32(5) switch { 1 => SeatStatus.InUse, 2 => SeatStatus.Reserved, _ => SeatStatus.Available };
        return new Spot(r.GetInt32(0), r.GetString(1), isRoom, r.GetInt32(3), r.GetDecimal(4), status, Text(r, 6), next,
                        r.IsDBNull(13) ? null : r.GetDateTime(13), r.IsDBNull(14) ? null : r.GetDateTime(14));
    });

    /// UPD1.2 A3: lịch đặt chiếm chỗ / phòng trong khung giờ [@bd, @kt] (cùng điều kiện với FreeSpotsAsync),
    /// để sơ đồ chọn chỗ ghi rõ ai đặt, mấy giờ.
    public static Task<List<Booking>> ConflictsAsync(bool rooms, DateTime start, DateTime end, int? editingId) => db.QueryAsync("""
        SELECT d.MaDat, d.MaCho, c.TenCho, c.Loai, k.HoTen, k.SDT, d.GioBD, d.GioKT, d.SoNguoi, d.TrangThai
        FROM DatCho d JOIN ChoNgoi c ON c.MaCho = d.MaCho JOIN KhachHang k ON k.MaKH = d.MaKH
        WHERE c.Loai = @loai AND (@id IS NULL OR d.MaDat <> @id)
          AND ((d.TrangThai = 'DaDat' AND SYSDATETIME() <= DATEADD(MINUTE, 15, d.GioBD))
               OR EXISTS (SELECT 1 FROM PhienSuDung p WHERE p.MaDat = d.MaDat AND p.TrangThai = 'DangDung'))
          AND @bd < d.GioKT AND @kt > d.GioBD
        ORDER BY d.GioBD
        """,
        r => new Booking(r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetString(3) == "Phong", r.GetString(4),
                         r.GetString(5), r.GetDateTime(6), r.GetDateTime(7), r.GetInt32(8), r.GetString(9)),
        ("@loai", rooms ? "Phong" : "Cho"), ("@bd", start), ("@kt", end), ("@id", editingId));

    /// UPD1.2 A3: lịch đặt phòng hôm nay cho bảng "Phòng hôm nay" ở Dashboard, bỏ lịch đã hủy.
    /// State: DaDat = sắp tới, DangDung = khách đang ngồi, DaXong = đã check-out, KhongDen = không đến.
    public static Task<List<Booking>> RoomsTodayAsync() => db.QueryAsync("""
        SELECT d.MaDat, d.MaCho, c.TenCho, c.Loai, k.HoTen, k.SDT, d.GioBD, d.GioKT, d.SoNguoi,
               CASE WHEN d.TrangThai <> 'DaNhan' THEN d.TrangThai
                    WHEN EXISTS (SELECT 1 FROM PhienSuDung p WHERE p.MaDat = d.MaDat AND p.TrangThai = 'DangDung') THEN 'DangDung'
                    ELSE 'DaXong' END
        FROM DatCho d JOIN ChoNgoi c ON c.MaCho = d.MaCho JOIN KhachHang k ON k.MaKH = d.MaKH
        WHERE c.Loai = 'Phong' AND d.TrangThai <> 'DaHuy' AND CAST(d.GioBD AS date) = CAST(SYSDATETIME() AS date)
        ORDER BY d.GioBD, c.MaCho
        """,
        r => new Booking(r.GetInt32(0), r.GetInt32(1), r.GetString(2), true, r.GetString(4),
                         r.GetString(5), r.GetDateTime(6), r.GetDateTime(7), r.GetInt32(8), r.GetString(9)));

    /// Lọc chỗ / phòng đủ sức chứa và không trùng lịch trong khung giờ [@bd, @kt].
    /// editingId: mã lịch đang sửa (bỏ qua chính nó để đổi lịch không bị báo trùng với chính mình).
    public static Task<List<(int Id, string Name, decimal Price, int Capacity)>> FreeSpotsAsync(
        bool rooms, DateTime start, DateTime end, int people, int? editingId) => db.QueryAsync("""
        SELECT c.MaCho, c.TenCho, c.GiaGio, c.SoNguoiToiDa FROM ChoNgoi c
        WHERE c.HoatDong = 1 AND c.Loai = @loai AND c.SoNguoiToiDa >= @n
          AND NOT EXISTS (SELECT 1 FROM DatCho d
                          WHERE d.MaCho = c.MaCho AND (@id IS NULL OR d.MaDat <> @id)
                            AND ((d.TrangThai = 'DaDat' AND SYSDATETIME() <= DATEADD(MINUTE, 15, d.GioBD))
                                 OR EXISTS (SELECT 1 FROM PhienSuDung p WHERE p.MaDat = d.MaDat AND p.TrangThai = 'DangDung'))
                            AND @bd < d.GioKT AND @kt > d.GioBD)
          AND NOT EXISTS (SELECT 1 FROM PhienSuDung p
                          WHERE p.MaCho = c.MaCho AND p.TrangThai = 'DangDung'
                            AND (@bd < DATEADD(MINUTE, 30, SYSDATETIME()) OR @bd < p.GioDuKienRa))
        ORDER BY c.SoNguoiToiDa, c.GiaGio, c.MaCho -- phòng nhỏ nhất vừa đủ đứng đầu (UPD1.1 P4)
        """,
        r => (r.GetInt32(0), r.GetString(1), r.GetDecimal(2), r.GetInt32(3)),
        ("@loai", rooms ? "Phong" : "Cho"), ("@bd", start), ("@kt", end), ("@n", people), ("@id", editingId));

    // =====================================================================
    // 4. ĐẶT CHỖ & CHECK-IN (GỌI STORED PROCEDURE ĐỂ ĐẢM BẢO ĐỒNG BỘ)
    // =====================================================================

    public static Task<List<Booking>> BookingsAsync(DateTime day) => db.QueryAsync("""
        SELECT d.MaDat, d.MaCho, c.TenCho, c.Loai, k.HoTen, k.SDT, d.GioBD, d.GioKT, d.SoNguoi, d.TrangThai
        FROM DatCho d JOIN ChoNgoi c ON c.MaCho = d.MaCho JOIN KhachHang k ON k.MaKH = d.MaKH
        WHERE CAST(d.GioBD AS date) = @day
        ORDER BY d.GioBD, c.MaCho
        """,
        r => new Booking(r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetString(3) == "Phong", r.GetString(4),
                         r.GetString(5), r.GetDateTime(6), r.GetDateTime(7), r.GetInt32(8), r.GetString(9)),
        ("@day", day.Date));

    /// Tìm họ tên khách theo số điện thoại, trả về null nếu là khách mới chưa có trong hệ thống.
    public static async Task<string?> FindCustomerAsync(string phone) =>
        (await db.QueryAsync("SELECT HoTen FROM KhachHang WHERE SDT = @s", r => r.GetString(0), ("@s", phone))).FirstOrDefault();

    /// Tạo lịch đặt mới (bookingId = null) hoặc đổi lịch (bookingId có giá trị).
    /// Mọi quy tắc chống trùng giờ, sức chứa, quá 14 ngày... được khóa & kiểm tra trong sp_DatCho.
    public static Task SaveBookingAsync(int? bookingId, int spotId, string phone, string name,
                                        DateTime start, DateTime end, int people) =>
        db.ExecuteProcAsync("sp_DatCho", ("@MaDat", bookingId), ("@MaCho", spotId), ("@SDT", phone), ("@HoTen", name),
                            ("@GioBD", start), ("@GioKT", end), ("@SoNguoi", people), ("@MaNV", AppState.StaffId));

    public static Task CancelBookingAsync(int bookingId) => 
        db.ExecuteProcAsync("sp_HuyDat", ("@MaDat", bookingId), ("@MaNV", AppState.StaffId));

    /// Check-in từ lịch đặt. newSpotId: chỗ thay thế khi chỗ đã đặt vẫn còn người ngồi (UPD1.1 P2).
    public static Task CheckInBookingAsync(int bookingId, int? newSpotId = null) =>
        db.ExecuteProcAsync("sp_CheckIn", ("@MaNV", AppState.StaffId), ("@MaDat", bookingId), ("@MaChoMoi", newSpotId));

    /// Lấy thông tin chi tiết một lịch đặt theo mã, trả về null nếu không tồn tại.
    public static async Task<Booking?> BookingAsync(int bookingId) => (await db.QueryAsync("""
        SELECT d.MaDat, d.MaCho, c.TenCho, c.Loai, k.HoTen, k.SDT, d.GioBD, d.GioKT, d.SoNguoi, d.TrangThai
        FROM DatCho d JOIN ChoNgoi c ON c.MaCho = d.MaCho JOIN KhachHang k ON k.MaKH = d.MaKH
        WHERE d.MaDat = @id
        """,
        r => new Booking(r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetString(3) == "Phong", r.GetString(4),
                         r.GetString(5), r.GetDateTime(6), r.GetDateTime(7), r.GetInt32(8), r.GetString(9)),
        ("@id", bookingId))).FirstOrDefault();

    /// Check-in khách đến thẳng. phone để trống = khách vãng lai. expectedOut: giờ dự kiến về (UPD1.2 B4), null = chưa rõ.
    public static Task CheckInAsync(int spotId, string phone, string name, DateTime? expectedOut = null) =>
        db.ExecuteProcAsync("sp_CheckIn", ("@MaNV", AppState.StaffId), ("@MaCho", spotId), ("@SDT", phone), ("@HoTen", name),
                            ("@GioDuKienRa", expectedOut));

    /// UPD1.2 B4: gia hạn phiên đang ngồi thêm minutes phút. sp_giahan chặn quá giờ đóng cửa (50020) và đè lịch kế tiếp (50021).
    public static Task ExtendAsync(int sessionId, int minutes) =>
        db.ExecuteProcAsync("sp_giahan", ("@MaPhien", sessionId), ("@phut", minutes), ("@MaNV", AppState.StaffId));

    // =====================================================================
    // 5. PHIÊN ĐANG MỞ, THỰC ĐƠN & GỌI MÓN (TRANSACTION)
    // =====================================================================

    public static Task<List<Session>> SessionsAsync() => db.QueryAsync("""
        SELECT p.MaPhien, p.MaCho, c.TenCho, k.HoTen, p.GioVao, c.GiaGio, h.TienMon, p.GioDuKienRa
        FROM PhienSuDung p
        JOIN ChoNgoi c ON c.MaCho = p.MaCho
        JOIN HoaDon h ON h.MaPhien = p.MaPhien
        LEFT JOIN KhachHang k ON k.MaKH = p.MaKH
        WHERE p.TrangThai = 'DangDung'
        ORDER BY p.GioVao
        """,
        r => new Session(r.GetInt32(0), r.GetInt32(1), r.GetString(2), Text(r, 3), r.GetDateTime(4),
                         r.GetDecimal(5), r.GetDecimal(6), r.IsDBNull(7) ? null : r.GetDateTime(7)));

    // UPD1.2 A4: thực đơn ít đổi nên giữ tạm 30 giây giữa các lần vẽ lại trang Order.
    // Giá thật vẫn lấy từ bảng Mon lúc lưu (AddToBillAsync), nên giá trong cache cũ vài giây không làm sai hóa đơn.
    static List<Dish>? menuCache;
    static DateTime menuCachedAt;

    /// Bỏ cache để lần tải sau lấy giá và món mới nhất (sau khi thanh toán / ghi món bị từ chối).
    public static void ForgetMenu() => menuCache = null;

    public static async Task<List<Dish>> MenuAsync()
    {
        if (menuCache != null && DateTime.Now - menuCachedAt < TimeSpan.FromSeconds(30)) return menuCache;
        menuCache = await db.QueryAsync("""
            SELECT m.MaMon, l.TenLoai, m.TenMon, m.DonGia, m.HinhAnh
            FROM Mon m JOIN LoaiMon l ON l.MaLoai = m.MaLoai
            WHERE m.DangBan = 1
            ORDER BY l.MaLoai, m.MaMon
            """, r => new Dish(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetDecimal(3), Text(r, 4)));
        menuCachedAt = DateTime.Now;
        return menuCache;
    }

    /// UPD1.2 B2: số lượng bán của từng món trong 7 ngày gần nhất (gồm cả đơn quầy), để sắp "Bán chạy".
    public static async Task<Dictionary<int, int>> SoldLastWeekAsync() => (await db.QueryAsync("""
        SELECT ct.MaMon, SUM(ct.SoLuong)
        FROM ChiTietHoaDon ct JOIN HoaDon h ON h.MaHD = ct.MaHD
        WHERE h.NgayLap >= DATEADD(DAY, -6, CAST(SYSDATETIME() AS date))
        GROUP BY ct.MaMon
        """, r => (Id: r.GetInt32(0), Count: r.GetInt32(1)))).ToDictionary(x => x.Id, x => x.Count);

    // =====================================================================
    // 5b. ĐƠN QUẦY + THẺ RUNG (UPD1.2 B3, thủ tục ở Database/upd1_2.sql)
    // =====================================================================

    /// Tạo đơn quầy: hóa đơn + món + thanh toán + cấp thẻ rung trong một transaction của sp_taodonquay.
    /// expectedTotal: tổng (đã trừ voucher) nhân viên thấy trên màn hình; giá đổi giữa chừng thì SQL từ chối (50013).
    public static async Task<(int BillId, int Buzzer)> CreateCounterOrderAsync(IReadOnlyList<CartLine> cart, string method, decimal expectedTotal, string? voucher)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(
            cart.Select(c => new { m = c.Dish.Id, sl = c.Quantity, gc = c.Note.Trim() }));
        var rows = await db.QueryAsync("EXEC sp_taodonquay @nv, @mon, @ht, @tong, @ma",
            r => (r.GetInt32(0), r.GetInt32(1)),
            ("@nv", AppState.StaffId), ("@mon", json), ("@ht", method), ("@tong", expectedTotal), ("@ma", voucher));
        return rows.Count > 0 ? rows[0]
            : throw new AppError(AppState.L("Could not create the order.", "Không tạo được đơn."));
    }

    /// Các đơn quầy chưa giao (đang chờ, đang pha, đã xong chờ khách lấy), cũ nhất trước.
    public static Task<List<CounterOrder>> CounterOrdersAsync() => db.QueryAsync("""
        SELECT h.MaHD, h.SoTheRung, h.TrangThaiPhaChe, h.NgayLap, h.TongTien,
               ISNULL((SELECT STRING_AGG(CONCAT(ct.SoLuong, N' × ', m.TenMon, ISNULL(N' (' + ct.GhiChu + N')', N'')), N', ')
                              WITHIN GROUP (ORDER BY ct.MaCT)
                       FROM ChiTietHoaDon ct JOIN Mon m ON m.MaMon = ct.MaMon WHERE ct.MaHD = h.MaHD), N'')
        FROM HoaDon h
        WHERE h.LoaiHD = 'Quay' AND h.TrangThaiPhaChe IN ('Cho', 'DangLam', 'Xong')
        ORDER BY h.NgayLap
        """, r => new CounterOrder(r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetDateTime(3), r.GetDecimal(4), r.GetString(5)));

    /// Chuyển đơn quầy sang bước kế tiếp: DangLam / Xong / DaGiao (thu hồi thẻ rung).
    public static Task SetBrewStateAsync(int billId, string state) =>
        db.ExecuteProcAsync("sp_doitrangthaipha", ("@MaHD", billId), ("@trangthai", state), ("@MaNV", AppState.StaffId));

    public static Task<List<BillLine>> BillAsync(int sessionId) => db.QueryAsync("""
        SELECT m.TenMon, ct.SoLuong, ct.DonGia, ct.GhiChu
        FROM ChiTietHoaDon ct JOIN HoaDon h ON h.MaHD = ct.MaHD JOIN Mon m ON m.MaMon = ct.MaMon
        WHERE h.MaPhien = @p
        ORDER BY ct.MaCT
        """, r => new BillLine(r.GetString(0), r.GetInt32(1), r.GetDecimal(2), Text(r, 3)), ("@p", sessionId));

    /// <summary>
    /// Thêm toàn bộ giỏ món vào hóa đơn đang mở trong MỘT TRANSACTION (dùng db.RunInTransactionAsync).
    /// Các điểm quan trọng cần hiểu:
    /// 1. WITH (UPDLOCK): Khóa dòng HoaDon đang mở để tránh tình huống máy khác vừa chốt thanh toán cùng lúc.
    /// 2. INSERT ... SELECT DonGia FROM Mon WHERE DangBan = 1: Luôn lấy giá thật từ DB, không tin giá gửi từ app.
    /// 3. Nếu bất kỳ món nào đã ngừng bán (added != 1) → ném lỗi → RunInTransactionAsync tự Rollback cả giỏ món.
    /// </summary>
    public static Task AddToBillAsync(int sessionId, IReadOnlyList<CartLine> cart) =>
        db.RunInTransactionAsync(async (connection, transaction) =>
        {
            await db.ExecuteNonQueryInTranAsync(
                connection, transaction,
                "EXEC sp_kiemtranhanvien @nv",
                ("@nv", AppState.StaffId));

            var billId = await db.ExecuteScalarInTranAsync(
                connection, transaction,
                "SELECT MaHD FROM HoaDon WITH (UPDLOCK) WHERE MaPhien = @p AND TrangThai = 'Mo'",
                ("@p", sessionId))
                ?? throw new AppError(AppState.L("This bill is already closed.", "Hóa đơn này đã đóng."));

            foreach (var line in cart)
            {
                var note = line.Note.Trim();
                var added = await db.ExecuteScalarInTranAsync(
                    connection, transaction,
                    """
                    INSERT ChiTietHoaDon (MaHD, MaMon, SoLuong, DonGia, GhiChu)
                    SELECT @hd, MaMon, @sl, DonGia, @note FROM Mon WHERE MaMon = @mon AND DangBan = 1;
                    SELECT @@ROWCOUNT;
                    """,
                    ("@hd", billId), ("@sl", line.Quantity), ("@note", note.Length == 0 ? null : note), ("@mon", line.Dish.Id));

                // Không chèn được dòng nào nghĩa là món đã ngừng bán → thoát có lỗi để Transaction tự Rollback toàn bộ giỏ
                if (added is not 1)
                    throw new AppError(AppState.L($"{line.Dish.Name} is no longer on sale.", $"{line.Dish.Name} đã ngừng bán."));
            }

            await db.ExecuteNonQueryInTranAsync(
                connection, transaction,
                """
                UPDATE HoaDon SET TienMon = (SELECT ISNULL(SUM(SoLuong * DonGia), 0) FROM ChiTietHoaDon WHERE MaHD = @hd) WHERE MaHD = @hd;
                UPDATE HoaDon SET TongTien = TienCho + TienMon - GiamGia WHERE MaHD = @hd;
                """,
                ("@hd", billId));
        });

    // =====================================================================
    // 6. CHECK-OUT & THANH TOÁN (UPD1.1, THỦ TỤC Ở Database/lenhcosodulieu.sql)
    // =====================================================================

    /// Xem hóa đơn tạm tính của một phiên đang mở (sp_xemhoadon không ghi gì vào database).
    public static async Task<CheckoutPreview> CheckoutPreviewAsync(int sessionId)
    {
        var rows = await db.QueryAsync("EXEC sp_xemhoadon @p", r => new CheckoutPreview(
            SessionId: r.GetInt32(0), BillId: r.GetInt32(1), SpotName: r.GetString(2), Customer: Text(r, 3),
            CheckIn: r.GetDateTime(4), Now: r.GetDateTime(5), MinutesStayed: r.GetInt32(6), MinutesCharged: r.GetInt32(7),
            PricePerHour: r.GetDecimal(8), SeatFee: r.GetDecimal(9), ItemsTotal: r.GetDecimal(10),
            PlanId: r.IsDBNull(11) ? null : r.GetInt32(11), PlanName: Text(r, 12),
            PlanHoursLeft: r.IsDBNull(13) ? null : r.GetDecimal(13), PlanHoursUsed: r.GetDecimal(14),
            PromoName: Text(r, 16), PromoAmount: r.GetDecimal(17)),
            ("@p", sessionId));
        return rows.Count > 0 ? rows[0]
            : throw new AppError(AppState.L("This session is already checked out.", "Phiên này đã được thanh toán."));
    }

    /// <summary>
    /// Chốt hóa đơn:
    /// - expectedTotal là số tiền nhân viên thấy trên màn hình; SQL Server tính lại và từ chối (50013) nếu đã đổi.
    /// - voucher: mã phiếu, null = không dùng (khi đó khuyến mãi tự động được áp dụng). Mã sai / đã dùng: 50034–50036.
    /// - method: TienMat / ChuyenKhoan / The. Trả về mã hóa đơn và thời điểm thanh toán.
    /// </summary>
    public static async Task<(int BillId, DateTime PaidAt)> PayAsync(int sessionId, string method, decimal expectedTotal, string? voucher)
    {
        var rows = await db.QueryAsync("EXEC sp_chothoadon @p, @nv, @ht, 0, @tong, @ma",
            r => (r.GetInt32(0), r.GetDateTime(1)),
            ("@p", sessionId), ("@nv", AppState.StaffId), ("@ht", method), ("@tong", expectedTotal), ("@ma", voucher));

        // Kiểm tra an toàn tránh lỗi truy cập rows[0] khi danh sách rỗng
        if (rows.Count == 0)
        {
            string message = AppState.L(
                "Could not finalize the bill.",
                "Không thể chốt hóa đơn.");
            throw new AppError(message);
        }

        return rows[0];
    }

    /// Xem trước số giảm của một mã cho hóa đơn total (chưa gạch mã). Mã không dùng được thì SQL báo 50034–50036.
    public static async Task<VoucherPreview> PreviewVoucherAsync(string code, decimal total) =>
        (await db.QueryAsync("EXEC sp_xemphieu @ma, @tong",
            r => new VoucherPreview(r.GetInt32(0), r.GetString(1), r.GetDecimal(2)),
            ("@ma", code), ("@tong", total))).First();

    // =====================================================================
    // VOUCHER (bảng LoPhieu / Phieu trong upd1_2.sql)
    // =====================================================================

    /// Tạo một đợt phiếu. Mã 8 ký tự sinh ngẫu nhiên, bỏ 0 O 1 I L cho khỏi đọc nhầm. Trả về các mã vừa tạo.
    public static async Task<List<string>> CreateVoucherBatchAsync(string name, string kind, decimal value, int count, DateTime from, DateTime to)
    {
        var codes = new HashSet<string>();
        while (codes.Count < count)
            codes.Add(System.Security.Cryptography.RandomNumberGenerator.GetString("ABCDEFGHJKMNPQRSTUVWXYZ23456789", 8));
        await db.QueryAsync("EXEC sp_taophieu @nv, @ten, @loai, @giatri, @bd, @kt, @ma", r => r.GetInt32(0),
            ("@nv", AppState.Manager?.Id), ("@ten", name), ("@loai", kind), ("@giatri", value), ("@bd", from), ("@kt", to),
            ("@ma", System.Text.Json.JsonSerializer.Serialize(codes)));
        return codes.ToList();
    }

    /// Các đợt phiếu, mới nhất trước.
    public static Task<List<VoucherBatch>> VoucherBatchesAsync() => db.QueryAsync("""
        SELECT l.MaLo, l.TenLo, l.LoaiGiam, l.GiaTri, l.NgayBD, l.NgayKT, l.DangBat, COUNT(p.Ma), COUNT(p.MaHD)
        FROM LoPhieu l LEFT JOIN Phieu p ON p.MaLo = l.MaLo
        GROUP BY l.MaLo, l.TenLo, l.LoaiGiam, l.GiaTri, l.NgayBD, l.NgayKT, l.DangBat
        ORDER BY l.MaLo DESC
        """, r => new VoucherBatch(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetDecimal(3), r.GetDateTime(4), r.GetDateTime(5),
                                   r.GetBoolean(6), r.GetInt32(7), r.GetInt32(8)));

    public static Task<List<VoucherCode>> VoucherCodesAsync(int batchId) => db.QueryAsync(
        "SELECT Ma, NgayDung FROM Phieu WHERE MaLo = @lo ORDER BY Ma",
        r => new VoucherCode(r.GetString(0), r.IsDBNull(1) ? null : r.GetDateTime(1)), ("@lo", batchId));

    public static Task SetVoucherBatchAsync(int batchId, bool on) =>
        db.ExecuteProcAsync("sp_batlophieu", ("@MaNVChu", AppState.Manager?.Id), ("@MaLo", batchId), ("@bat", on));

    // =====================================================================
    // ĐƠN HÀNG (khu quản lý)
    // =====================================================================

    /// Hóa đơn đã thanh toán trong ngày, cũ nhất trước. staffId null = mọi người.
    public static Task<List<BillRow>> DayBillsAsync(DateTime day, int? staffId) => db.QueryAsync("""
        SELECT h.MaHD, h.NgayLap, h.LoaiHD, nv.HoTen, ISNULL(h.HinhThucTT, ''), h.TongTien, h.GiamGia, p.Ma, h.TienCho, km.TenKM, g.TenGoi
        FROM HoaDon h
        LEFT JOIN NhanVien nv ON nv.MaNV = h.MaNV
        LEFT JOIN Phieu p ON p.MaHD = h.MaHD
        LEFT JOIN KhuyenMai km ON km.MaKM = h.MaKM
        LEFT JOIN DangKyGoi dk ON dk.MaHD = h.MaHD AND h.LoaiHD = 'Goi'
        LEFT JOIN GoiThanhVien g ON g.MaGoi = dk.MaGoi
        WHERE h.TrangThai = 'DaTT' AND h.NgayLap >= @from AND h.NgayLap < @to AND (@nv IS NULL OR h.MaNV = @nv)
        ORDER BY h.NgayLap, h.MaHD
        """, r => new BillRow(r.GetInt32(0), r.GetDateTime(1), r.GetString(2), Text(r, 3), r.GetString(4), r.GetDecimal(5), r.GetDecimal(6),
                              Text(r, 7), r.GetDecimal(8), Text(r, 9), Text(r, 10)),
        ("@from", day.Date), ("@to", day.Date.AddDays(1)), ("@nv", staffId));

    public static Task<List<BillLine>> BillLinesByIdAsync(int billId) => db.QueryAsync("""
        SELECT m.TenMon, ct.SoLuong, ct.DonGia, ct.GhiChu
        FROM ChiTietHoaDon ct JOIN Mon m ON m.MaMon = ct.MaMon
        WHERE ct.MaHD = @hd
        ORDER BY ct.MaCT
        """, r => new BillLine(r.GetString(0), r.GetInt32(1), r.GetDecimal(2), Text(r, 3)), ("@hd", billId));

    // =====================================================================
    // ĐỐI CHIẾU CA (fn_donca / sp_doichieuca trong upd1_2.sql)
    // =====================================================================

    /// Mọi (nhân viên, ca) được phân hoặc có bán trong ngày.
    public static Task<List<ShiftCashRow>> ShiftCashAsync(DateTime day) => db.QueryAsync("""
        WITH d AS (SELECT MaNV, MaCa, COUNT(*) AS SoDon, SUM(TongTien) AS Tong,
                          SUM(CASE WHEN HinhThucTT = 'TienMat' THEN TongTien ELSE 0 END) AS TienMat
                   FROM dbo.fn_donca(@ngay) GROUP BY MaNV, MaCa),
             k AS (SELECT MaNV, MaCa FROM d UNION SELECT MaNV, MaCa FROM PhanCa WHERE Ngay = @ngay)
        SELECT k.MaNV, nv.HoTen, k.MaCa, c.TenCa, ISNULL(d.SoDon, 0), ISNULL(d.Tong, 0), ISNULL(d.TienMat, 0),
               dc.TienDauCa, dc.TienThu, dc.TienDem
        FROM k
        JOIN NhanVien nv ON nv.MaNV = k.MaNV
        LEFT JOIN CaLam c ON c.MaCa = k.MaCa
        LEFT JOIN d ON d.MaNV = k.MaNV AND (d.MaCa = k.MaCa OR (d.MaCa IS NULL AND k.MaCa IS NULL))
        LEFT JOIN DoiChieuCa dc ON dc.MaNV = k.MaNV AND dc.Ngay = @ngay AND dc.MaCa = ISNULL(k.MaCa, 0)
        ORDER BY c.GioBD, nv.HoTen
        """, r => new ShiftCashRow(r.GetInt32(0), r.GetString(1), r.IsDBNull(2) ? null : r.GetInt32(2), Text(r, 3), r.GetInt32(4),
                                   r.GetDecimal(5), r.GetDecimal(6), r.IsDBNull(7) ? null : r.GetDecimal(7),
                                   r.IsDBNull(8) ? null : r.GetDecimal(8), r.IsDBNull(9) ? null : r.GetDecimal(9)),
        ("@ngay", day.Date));

    public static Task SaveShiftCashAsync(int staffId, DateTime day, int shiftId, decimal openingCash, decimal counted, decimal seenCash) =>
        db.ExecuteProcAsync("sp_doichieuca", ("@MaNVChu", AppState.Manager?.Id), ("@MaNV", staffId), ("@Ngay", day.Date),
                            ("@MaCa", shiftId), ("@TienDauCa", openingCash), ("@TienDem", counted),
                            ("@TienDaXem", seenCash));

    // =====================================================================
    // 7. SỐ LIỆU DASHBOARD & NHẮC NHỞ
    // =====================================================================

    /// Doanh thu hóa đơn đã thanh toán trong tuần này, đủ 7 ngày (Thứ 2 → Chủ nhật).
    public static async Task<List<DayRevenue>> WeekAsync()
    {
        var monday = DateTime.Today.AddDays(-TodayIndex);
        var rows = await db.QueryAsync("""
            SELECT CAST(NgayLap AS date), SUM(TongTien) FROM HoaDon
            WHERE TrangThai = 'DaTT' AND NgayLap >= @from AND NgayLap < DATEADD(DAY, 7, @from)
            GROUP BY CAST(NgayLap AS date)
            """, r => (Day: r.GetDateTime(0), Amount: r.GetDecimal(1)), ("@from", monday));
        return Enumerable.Range(0, 7)
            .Select(i => new DayRevenue(i, rows.Where(x => x.Day == monday.AddDays(i)).Sum(x => x.Amount)))
            .ToList();
    }

    public static int TodayIndex => ((int)DateTime.Today.DayOfWeek + 6) % 7; // Thứ 2 = 0 ... Chủ nhật = 6

    public static Task<List<TopItem>> TopItemsAsync() => db.QueryAsync("""
        SELECT TOP 4 m.TenMon, SUM(ct.SoLuong), MAX(m.HinhAnh)
        FROM ChiTietHoaDon ct JOIN HoaDon h ON h.MaHD = ct.MaHD JOIN Mon m ON m.MaMon = ct.MaMon
        WHERE h.NgayLap >= CAST(SYSDATETIME() AS date) AND h.NgayLap < DATEADD(DAY, 1, CAST(SYSDATETIME() AS date))
        GROUP BY m.TenMon
        ORDER BY SUM(ct.SoLuong) DESC, m.TenMon
        """, r => new TopItem(r.GetString(0), r.GetInt32(1), r.IsDBNull(2) ? null : r.GetString(2)));

    public static async Task<List<Reminder>> RemindersAsync()
    {
        // UPD1.2 A4: ba truy vấn độc lập chạy song song
        var bookings = db.QueryAsync("""
            SELECT d.MaDat, c.TenCho, k.HoTen, d.GioBD,
                   CASE WHEN SYSDATETIME() > DATEADD(MINUTE, 15, d.GioBD) THEN 1 ELSE 0 END
            FROM DatCho d JOIN ChoNgoi c ON c.MaCho = d.MaCho JOIN KhachHang k ON k.MaKH = d.MaKH
            WHERE d.TrangThai = 'DaDat' AND d.GioBD <= DATEADD(MINUTE, 30, SYSDATETIME())
            ORDER BY d.GioBD
            """, r =>
        {
            int id = r.GetInt32(0);
            string spot = r.GetString(1), name = r.GetString(2), time = r.GetDateTime(3).ToString("HH:mm");
            return r.GetInt32(4) == 1
                ? new Reminder($"{spot} · {name}'s {time} booking is past hold time", $"{spot} · lịch {time} của {name} đã quá giờ giữ chỗ",
                               "Cancel booking", "Hủy lịch", "cancelbooking", true, id)
                : new Reminder($"{spot} · {name} arrives at {time}", $"{spot} · {name} đến lúc {time}",
                               "Check-in", "Check-in", "checkin", false, id);
        });

        // UPD1.1 P3: chỗ sắp có khách đặt tới (30 phút) mà người đang ngồi chưa trả chỗ
        var blocked = db.QueryAsync("""
            SELECT c.MaCho, c.TenCho, k.HoTen, d.GioBD
            FROM DatCho d JOIN ChoNgoi c ON c.MaCho = d.MaCho JOIN KhachHang k ON k.MaKH = d.MaKH
            WHERE d.TrangThai = 'DaDat' AND d.GioBD <= DATEADD(MINUTE, 30, SYSDATETIME())
              AND SYSDATETIME() <= DATEADD(MINUTE, 15, d.GioBD)
              AND EXISTS (SELECT 1 FROM PhienSuDung p WHERE p.MaCho = d.MaCho AND p.TrangThai = 'DangDung')
            ORDER BY d.GioBD
            """, r =>
        {
            string spot = r.GetString(1), name = r.GetString(2), time = r.GetDateTime(3).ToString("HH:mm");
            return new Reminder($"{spot} is still occupied · {name}'s {time} booking is coming",
                                $"{spot} vẫn còn khách ngồi · {name} đặt lúc {time} sắp tới",
                                "Check-out", "Check-out", "checkoutspot", true, SpotId: r.GetInt32(0));
        });

        var plans = db.QueryAsync("""
            SELECT k.HoTen, g.TenGoi, dk.GioConLai, dk.NgayHetHan
            FROM DangKyGoi dk JOIN KhachHang k ON k.MaKH = dk.MaKH JOIN GoiThanhVien g ON g.MaGoi = dk.MaGoi
            WHERE dk.NgayHetHan >= CAST(SYSDATETIME() AS date)
              AND (dk.GioConLai <= 2 OR dk.NgayHetHan <= DATEADD(DAY, 1, CAST(SYSDATETIME() AS date)))
              -- khách đã mua gói khác còn dùng lâu thì thôi nhắc, trừ gói sắp hết hạn mà còn nhiều giờ chưa dùng
              AND (dk.GioConLai > 2 OR NOT EXISTS (
                    SELECT 1 FROM DangKyGoi moi
                    WHERE moi.MaKH = dk.MaKH AND moi.MaDK <> dk.MaDK AND (moi.GioConLai IS NULL OR moi.GioConLai > 2)
                      AND moi.NgayHetHan > DATEADD(DAY, 1, CAST(SYSDATETIME() AS date))))
            """, r =>
        {
            string name = r.GetString(0), plan = r.GetString(1), end = r.GetDateTime(3).ToString("dd/MM");
            if (!r.IsDBNull(2) && r.GetDecimal(2) <= 2)
            {
                var hours = r.GetDecimal(2);
                return new Reminder($"{name} · {plan}: {hours:0.#}h left", $"{name} · {plan}: còn {hours:0.#} giờ",
                                    "Sell plan", "Bán gói", "sellplan", false);
            }
            return new Reminder($"{name} · {plan} expires {end}", $"{name} · {plan} hết hạn {end}",
                                "View plan", "Xem gói", "viewplan", false);
        });

        await Task.WhenAll(blocked, bookings, plans);
        return [.. blocked.Result, .. bookings.Result, .. plans.Result];
    }

    // =====================================================================
    // 8. PIN QUẦY, CHẤM CÔNG & THÔNG TIN CÁ NHÂN (UPD1.2 C1, C2 – thủ tục ở Database/upd1_2.sql)
    // =====================================================================

    /// Nhân viên hiện trên màn hình khóa: đang hoạt động và đã có PIN. Nhân viên trước, chủ quán sau.
    public static Task<List<StaffCard>> StaffCardsAsync() => db.QueryAsync(
        "SELECT MaNV, HoTen, MaVaiTro FROM NhanVien WHERE TrangThai = 1 AND PinHash IS NOT NULL ORDER BY MaVaiTro DESC, HoTen",
        r => new StaffCard(r.GetInt32(0), r.GetString(1), r.GetInt32(2) == 1));

    /// So PIN với chuỗi băm trong app, rồi báo đúng / sai cho sp_ghinhanpin: SQL đếm số lần sai,
    /// sai 5 lần liên tiếp khóa 1 phút (đang khóa thì PIN đúng cũng bị từ chối, lỗi 50027). Đúng trả về nhân viên, sai trả về null.
    public static async Task<StaffCard?> CheckPinAsync(int staffId, string pin)
    {
        var rows = await db.QueryAsync(
            "SELECT HoTen, MaVaiTro, PinHash FROM NhanVien WHERE MaNV = @id AND TrangThai = 1 AND PinHash IS NOT NULL",
            r => (Name: r.GetString(0), Owner: r.GetInt32(1) == 1, Hash: r.GetString(2)), ("@id", staffId));
        if (rows.Count == 0) return null;
        bool ok = Password.Verify(pin, rows[0].Hash);
        await db.QueryAsync("EXEC sp_ghinhanpin @id, @ok", r => r.GetInt32(0), ("@id", staffId), ("@ok", ok));
        return ok ? new StaffCard(staffId, rows[0].Name, rows[0].Owner) : null;
    }

    public static Task ClockInAsync(int staffId) => db.ExecuteProcAsync("sp_vaoca", ("@MaNV", staffId));
    public static Task ClockOutAsync(int staffId) => db.ExecuteProcAsync("sp_tanca", ("@MaNV", staffId));

    public static DateTime Monday(DateTime day) => day.Date.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    /// Màn hình "Thông tin của tôi": ca tuần này, giờ làm tuần / tháng (lượt đang mở tính tới bây giờ), 10 lượt chấm công gần nhất.
    public static async Task<MyInfo> MyInfoAsync(int staffId)
    {
        var monday = Monday(DateTime.Today);
        var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var who = (await db.QueryAsync("SELECT HoTen, MaVaiTro FROM NhanVien WHERE MaNV = @id",
            r => (Name: r.GetString(0), Owner: r.GetInt32(1) == 1), ("@id", staffId))).First();
        var shifts = await db.QueryAsync("""
            SELECT pc.Ngay, c.MaCa, c.TenCa, c.GioBD, c.GioKT
            FROM PhanCa pc JOIN CaLam c ON c.MaCa = pc.MaCa
            WHERE pc.MaNV = @id AND pc.Ngay >= @mon AND pc.Ngay < DATEADD(DAY, 7, @mon)
            ORDER BY pc.Ngay, c.GioBD
            """, r => (r.GetDateTime(0), new ShiftType(r.GetInt32(1), r.GetString(2), r.GetTimeSpan(3), r.GetTimeSpan(4))),
            ("@id", staffId), ("@mon", monday));
        var hours = (await db.QueryAsync("""
            SELECT CAST(ISNULL(SUM(CASE WHEN GioVao >= @mon THEN DATEDIFF(SECOND, GioVao, ISNULL(GioRa, SYSDATETIME())) END), 0) / 3600.0 AS float),
                   CAST(ISNULL(SUM(CASE WHEN GioVao >= @thang THEN DATEDIFF(SECOND, GioVao, ISNULL(GioRa, SYSDATETIME())) END), 0) / 3600.0 AS float)
            FROM ChamCong WHERE MaNV = @id
            """, r => (Week: r.GetDouble(0), Month: r.GetDouble(1)), ("@id", staffId), ("@mon", monday), ("@thang", monthStart))).First();
        var recent = await db.QueryAsync("SELECT TOP 10 GioVao, GioRa FROM ChamCong WHERE MaNV = @id ORDER BY GioVao DESC",
            r => new Attendance(r.GetDateTime(0), r.IsDBNull(1) ? null : r.GetDateTime(1)), ("@id", staffId));
        return new MyInfo(staffId, who.Name, who.Owner, shifts, hours.Week, hours.Month, recent);
    }

    // =====================================================================
    // 9. KHÁCH HÀNG, GÓI & KHUYẾN MÃI (UPD1.2 C3, C5)
    // =====================================================================

    /// Tìm khách theo tên (không phân biệt dấu) hoặc số điện thoại, tối đa 50 người.
    public static Task<List<CustomerRow>> CustomersAsync(string search) => db.QueryAsync("""
        SELECT TOP 50 k.MaKH, k.HoTen, k.SDT,
               (SELECT COUNT(*) FROM PhienSuDung p WHERE p.MaKH = k.MaKH AND p.TrangThai = 'DaDong'),
               ISNULL((SELECT SUM(h.TongTien) FROM HoaDon h JOIN PhienSuDung p ON p.MaPhien = h.MaPhien
                       WHERE p.MaKH = k.MaKH AND h.TrangThai = 'DaTT'), 0)
             + ISNULL((SELECT SUM(h.TongTien) FROM DangKyGoi dk JOIN HoaDon h ON h.MaHD = dk.MaHD WHERE dk.MaKH = k.MaKH), 0),
               (SELECT TOP 1 g.TenGoi FROM DangKyGoi dk JOIN GoiThanhVien g ON g.MaGoi = dk.MaGoi
                WHERE dk.MaKH = k.MaKH AND dk.NgayHetHan >= CAST(SYSDATETIME() AS date) AND (dk.GioConLai IS NULL OR dk.GioConLai > 0)
                ORDER BY dk.NgayHetHan)
        FROM KhachHang k
        WHERE @q = N'' OR CHARINDEX(@q, k.SDT) > 0
           -- CI_AI bỏ dấu nhưng vẫn coi đ khác d, nên đổi đ thành d ở cả hai vế
           OR CHARINDEX(REPLACE(@q COLLATE Vietnamese_CI_AI, N'đ', N'd'), REPLACE(k.HoTen COLLATE Vietnamese_CI_AI, N'đ', N'd')) > 0
        ORDER BY k.HoTen
        """, r => new CustomerRow(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetInt32(3), r.GetDecimal(4), Text(r, 5)),
        ("@q", search.Trim()));

    public static Task<List<PlanRegistration>> CustomerPlansAsync(int customerId) => db.QueryAsync("""
        SELECT g.TenGoi, dk.NgayBD, dk.NgayHetHan, dk.GioConLai
        FROM DangKyGoi dk JOIN GoiThanhVien g ON g.MaGoi = dk.MaGoi
        WHERE dk.MaKH = @id ORDER BY dk.NgayHetHan DESC
        """, r => new PlanRegistration(r.GetString(0), r.GetDateTime(1), r.GetDateTime(2), r.IsDBNull(3) ? null : r.GetDecimal(3)),
        ("@id", customerId));

    public static Task<List<Visit>> CustomerVisitsAsync(int customerId) => db.QueryAsync("""
        SELECT TOP 10 p.GioVao, c.TenCho, h.TongTien
        FROM PhienSuDung p JOIN ChoNgoi c ON c.MaCho = p.MaCho JOIN HoaDon h ON h.MaPhien = p.MaPhien
        WHERE p.MaKH = @id AND h.TrangThai = 'DaTT'
        ORDER BY p.GioVao DESC
        """, r => new Visit(r.GetDateTime(0), r.GetString(1), r.GetDecimal(2)), ("@id", customerId));

    /// Lịch đặt sắp tới của khách (còn trong 15 phút giữ chỗ trở đi).
    public static Task<List<Booking>> CustomerBookingsAsync(int customerId) => db.QueryAsync("""
        SELECT d.MaDat, d.MaCho, c.TenCho, c.Loai, k.HoTen, k.SDT, d.GioBD, d.GioKT, d.SoNguoi, d.TrangThai
        FROM DatCho d JOIN ChoNgoi c ON c.MaCho = d.MaCho JOIN KhachHang k ON k.MaKH = d.MaKH
        WHERE d.MaKH = @id AND d.TrangThai = 'DaDat' AND SYSDATETIME() <= DATEADD(MINUTE, 15, d.GioBD)
        ORDER BY d.GioBD
        """,
        r => new Booking(r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetString(3) == "Phong", r.GetString(4),
                         r.GetString(5), r.GetDateTime(6), r.GetDateTime(7), r.GetInt32(8), r.GetString(9)),
        ("@id", customerId));

    /// Thêm khách mới (trùng SĐT: 50030). Trả về mã khách.
    public static async Task<int> AddCustomerAsync(string phone, string name) =>
        (await db.QueryAsync("EXEC sp_themkhach @s, @n, @nv", r => r.GetInt32(0), ("@s", phone), ("@n", name), ("@nv", AppState.StaffId))).First();

    public static Task RenameCustomerAsync(int customerId, string name) =>
        db.ExecuteProcAsync("sp_suakhach", ("@MaKH", customerId), ("@HoTen", name), ("@MaNV", AppState.StaffId));

    public static Task<List<Plan>> PlansAsync() => db.QueryAsync(
        "SELECT MaGoi, TenGoi, SoGio, SoNgayHL, Gia FROM GoiThanhVien ORDER BY Gia",
        r => new Plan(r.GetInt32(0), r.GetString(1), r.IsDBNull(2) ? null : r.GetInt32(2), r.GetInt32(3), r.GetDecimal(4)));

    /// Bán gói: khách theo SĐT (khách mới cần tên), ghi DangKyGoi + hóa đơn loại 'Goi' trong một transaction (sp_bangoi).
    public static Task SellPlanAsync(string phone, string name, Plan plan, string method) =>
        db.ExecuteProcAsync("sp_bangoi", ("@MaNV", AppState.StaffId), ("@SDT", phone), ("@HoTen", name), ("@MaGoi", plan.Id),
                            ("@hinhthuc", method), ("@tongdaxem", plan.Price));

    public static Task<List<Promo>> PromosAsync() => db.QueryAsync("""
        SELECT MaKM, TenKM, LoaiGiam, GiaTri, ApDung, ChiThanhVien, GioBD, GioKT, NgayBD, NgayKT, DonToiThieu, DangBat
        FROM KhuyenMai ORDER BY DangBat DESC, NgayKT DESC, MaKM DESC
        """, r => new Promo(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetDecimal(3), r.GetString(4), r.GetBoolean(5),
                            r.IsDBNull(6) ? null : r.GetTimeSpan(6), r.IsDBNull(7) ? null : r.GetTimeSpan(7),
                            r.GetDateTime(8), r.GetDateTime(9), r.GetDecimal(10), r.GetBoolean(11)));

    /// Thêm (Id = 0) hoặc sửa khuyến mãi. SQL kiểm tra quyền chủ quán (50026) và dữ liệu (50033).
    public static Task SavePromoAsync(Promo p) => db.ExecuteProcAsync("sp_luukhuyenmai",
        ("@MaNVChu", AppState.Manager?.Id), ("@MaKM", p.Id == 0 ? null : p.Id), ("@TenKM", p.Name), ("@LoaiGiam", p.Kind),
        ("@GiaTri", p.Value), ("@ApDung", p.AppliesTo), ("@ChiThanhVien", p.MembersOnly), ("@GioBD", p.From), ("@GioKT", p.To),
        ("@NgayBD", p.StartDate.Date), ("@NgayKT", p.EndDate.Date), ("@DonToiThieu", p.MinOrder), ("@DangBat", p.Enabled));

    // =====================================================================
    // 10. TRANG CHỦ QUÁN: NHÂN VIÊN & CA, THỰC ĐƠN, DOANH THU (UPD1.2 C4)
    //     Mọi thủ tục ghi đều tự kiểm tra MaVaiTro = 1 trong SQL (sp_kiemtrachuquan, lỗi 50026).
    // =====================================================================

    public static Task<List<StaffRow>> StaffAsync() => db.QueryAsync("""
        SELECT nv.MaNV, nv.HoTen, nv.SDT, nv.TenDangNhap, nv.MaVaiTro, nv.TrangThai, CASE WHEN nv.PinHash IS NULL THEN 0 ELSE 1 END,
               CAST(ISNULL((SELECT SUM(DATEDIFF(SECOND, cc.GioVao, ISNULL(cc.GioRa, SYSDATETIME()))) FROM ChamCong cc
                            WHERE cc.MaNV = nv.MaNV AND cc.GioVao >= @mon AND cc.GioVao < DATEADD(DAY, 7, @mon)), 0) / 3600.0 AS float),
               (SELECT cc.GioVao FROM ChamCong cc WHERE cc.MaNV = nv.MaNV AND cc.GioRa IS NULL)
        FROM NhanVien nv
        ORDER BY nv.TrangThai DESC, nv.MaVaiTro, nv.HoTen
        """, r => new StaffRow(r.GetInt32(0), r.GetString(1), Text(r, 2), r.GetString(3), r.GetInt32(4) == 1, r.GetBoolean(5),
                               r.GetInt32(6) == 1, r.GetDouble(7), r.IsDBNull(8) ? null : r.GetDateTime(8)),
        ("@mon", Monday(DateTime.Today)));

    /// Thêm (id null, bắt buộc có mật khẩu) hoặc sửa nhân viên. password trống khi sửa = giữ mật khẩu cũ.
    public static Task SaveStaffAsync(int? id, string name, string phone, string username, string password, bool isOwner, bool active) =>
        db.ExecuteProcAsync("sp_luunhanvien", ("@MaNVChu", AppState.Manager?.Id), ("@MaNV", id), ("@HoTen", name), ("@SDT", phone),
                            ("@TenDangNhap", username), ("@MatKhauHash", password.Length == 0 ? null : Password.Hash(password)),
                            ("@MaVaiTro", isOwner ? 1 : 2), ("@TrangThai", active));

    /// Quản lý chốt giờ ra cho người quên tan ca (giờ ra phải sau giờ vào và chưa tới tương lai, sai thì 50033).
    public static Task CloseAttendanceAsync(int staffId, DateTime outAt) =>
        db.ExecuteProcAsync("sp_chottanca", ("@MaNVChu", AppState.Manager?.Id), ("@MaNV", staffId), ("@GioRa", outAt));

    /// Đặt lại PIN (4–6 chữ số, app kiểm tra), mở khóa luôn nếu đang bị khóa.
    public static Task SetPinAsync(int staffId, string pin) =>
        db.ExecuteProcAsync("sp_datpin", ("@MaNVChu", AppState.Manager?.Id), ("@MaNV", staffId), ("@PinHash", Password.Hash(pin)));

    public static Task<List<ShiftType>> ShiftTypesAsync() => db.QueryAsync(
        "SELECT MaCa, TenCa, GioBD, GioKT FROM CaLam ORDER BY GioBD",
        r => new ShiftType(r.GetInt32(0), r.GetString(1), r.GetTimeSpan(2), r.GetTimeSpan(3)));

    public static Task<List<ShiftAssignment>> ShiftAssignmentsAsync(DateTime monday) => db.QueryAsync(
        "SELECT MaNV, MaCa, Ngay FROM PhanCa WHERE Ngay >= @mon AND Ngay < DATEADD(DAY, 7, @mon)",
        r => new ShiftAssignment(r.GetInt32(0), r.GetInt32(1), r.GetDateTime(2)), ("@mon", monday.Date));

    public static Task SetShiftAsync(int staffId, int shiftId, DateTime day, bool on) =>
        db.ExecuteProcAsync("sp_phanca", ("@MaNVChu", AppState.Manager?.Id), ("@MaNV", staffId), ("@MaCa", shiftId),
                            ("@Ngay", day.Date), ("@co", on));

    public static Task<List<(int Id, string Name)>> CategoriesAsync() => db.QueryAsync(
        "SELECT MaLoai, TenLoai FROM LoaiMon ORDER BY MaLoai", r => (r.GetInt32(0), r.GetString(1)));

    public static Task<List<MenuItem>> MenuItemsAsync() => db.QueryAsync("""
        SELECT m.MaMon, m.MaLoai, l.TenLoai, m.TenMon, m.DonGia, m.HinhAnh, m.DangBan
        FROM Mon m JOIN LoaiMon l ON l.MaLoai = m.MaLoai
        ORDER BY m.MaLoai, m.DangBan DESC, m.TenMon
        """, r => new MenuItem(r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetString(3), r.GetDecimal(4), Text(r, 5), r.GetBoolean(6)));

    /// Thêm (Id = 0) hoặc sửa món; ngừng bán = OnSale false (không xóa vì hóa đơn cũ còn tham chiếu).
    public static async Task SaveMenuItemAsync(MenuItem m)
    {
        await db.ExecuteProcAsync("sp_luumon", ("@MaNVChu", AppState.Manager?.Id), ("@MaMon", m.Id == 0 ? null : m.Id),
                                  ("@MaLoai", m.CategoryId), ("@TenMon", m.Name), ("@DonGia", m.Price),
                                  ("@HinhAnh", m.Image), ("@DangBan", m.OnSale));
        menuCache = null; // trang Order thấy món mới ngay, không đợi hết 30 giây
    }

    /// Doanh thu đã thu trong [from, to), tách tiền chỗ / tiền món tại chỗ / giảm giá (mọi loại) / đơn quầy (giá gốc) / bán gói.
    public static async Task<RevenueSplit> RevenueAsync(DateTime from, DateTime to) => (await db.QueryAsync("""
        SELECT ISNULL(SUM(CASE WHEN LoaiHD = 'Phien' THEN TienCho END), 0),
               ISNULL(SUM(CASE WHEN LoaiHD = 'Phien' THEN TienMon END), 0),
               ISNULL(SUM(GiamGia), 0),
               ISNULL(SUM(CASE WHEN LoaiHD = 'Quay' THEN TienMon END), 0),
               ISNULL(SUM(CASE WHEN LoaiHD = 'Goi' THEN TongTien END), 0),
               COUNT(CASE WHEN LoaiHD = 'Phien' THEN 1 END)
        FROM HoaDon WHERE TrangThai = 'DaTT' AND NgayLap >= @from AND NgayLap < @to
        """, r => new RevenueSplit(r.GetDecimal(0), r.GetDecimal(1), r.GetDecimal(2), r.GetDecimal(3), r.GetDecimal(4), r.GetInt32(5)),
        ("@from", from), ("@to", to))).First();

    public static Task<List<TopItem>> TopItemsAsync(DateTime from, DateTime to) => db.QueryAsync("""
        SELECT TOP 10 m.TenMon, SUM(ct.SoLuong)
        FROM ChiTietHoaDon ct JOIN HoaDon h ON h.MaHD = ct.MaHD JOIN Mon m ON m.MaMon = ct.MaMon
        WHERE h.TrangThai = 'DaTT' AND h.NgayLap >= @from AND h.NgayLap < @to
        GROUP BY m.TenMon
        ORDER BY SUM(ct.SoLuong) DESC, m.TenMon
        """, r => new TopItem(r.GetString(0), r.GetInt32(1)), ("@from", from), ("@to", to));

    /// Giờ cao điểm: số lượt khách vào ngồi + số đơn quầy theo từng giờ trong ngày.
    public static async Task<Dictionary<int, int>> PeakHoursAsync(DateTime from, DateTime to) => (await db.QueryAsync("""
        SELECT DATEPART(HOUR, t), COUNT(*)
        FROM (SELECT GioVao AS t FROM PhienSuDung WHERE GioVao >= @from AND GioVao < @to
              UNION ALL
              SELECT NgayLap FROM HoaDon WHERE LoaiHD = 'Quay' AND NgayLap >= @from AND NgayLap < @to) x
        GROUP BY DATEPART(HOUR, t)
        """, r => (Hour: r.GetInt32(0), Count: r.GetInt32(1)), ("@from", from), ("@to", to))).ToDictionary(x => x.Hour, x => x.Count);
}

/// <summary>
/// Kiểm tra mật khẩu dạng băm "soVong.salt.hash" (PBKDF2-SHA256, base64).
/// Dùng FixedTimeEquals để so sánh thời gian hằng số, tránh tấn công đo thời gian (timing attack).
/// </summary>
public static class Password
{
    public static bool Verify(string password, string stored)
    {
        var parts = stored.Split('.');
        if (parts.Length != 3) return false;
        var expected = Convert.FromBase64String(parts[2]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(parts[1]),
                                               int.Parse(parts[0]), HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    /// Băm mật khẩu / PIN theo cùng dạng "soVong.salt.hash" mà Verify đọc được.
    public static string Hash(string password)
    {
        const int rounds = 100000;
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, rounds, HashAlgorithmName.SHA256, 32);
        return $"{rounds}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }
}
