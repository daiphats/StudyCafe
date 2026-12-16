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
    /// Kiểm tra xem lỗi trả về có phải là mã 50006 (chỗ đang có người ngồi) hay không.
    /// Đặt hàm này ở Lớp 2 (Db.cs) để Lớp 3 (Frontend/AppHeader.cs) không phải using Microsoft.Data.SqlClient.
    /// </summary>
    public static bool IsSeatOccupiedError(Exception ex)
    {
        SqlException? sqlEx = ex as SqlException;
        if (sqlEx != null && sqlEx.Number == 50006)
        {
            return true;
        }
        return false;
    }

    /// <summary>
    /// Dịch mã lỗi SQL Server (50001–50019 khai báo trong schema.sql và lenhcosodulieu.sql)
    /// sang thông báo song ngữ dễ hiểu để hiển thị ở Lớp 3 (UI).
    /// </summary>
    public static string Describe(Exception ex) => ex is SqlException sql ? sql.Number switch
    {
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
        50013 => AppState.L("The amount has changed (time passed or new items). Please check the bill again.",
                            "Số tiền đã thay đổi (qua mốc giờ mới hoặc có món mới). Hãy xem lại hóa đơn."),
        50014 => AppState.L("Please choose a payment method.", "Hãy chọn hình thức thanh toán."),
        50015 => AppState.L("The discount is not valid.", "Số tiền giảm giá không hợp lệ."),
        50016 => AppState.L("The membership plan does not have enough hours left.", "Gói thành viên không còn đủ giờ."),
        50017 => AppState.L("This customer already has a booking at this time.", "Khách này đã có lịch đặt trùng khung giờ."),
        50018 => AppState.L("Rescheduling can't change the customer. Cancel and make a new booking instead.",
                            "Đổi lịch không đổi được khách. Hãy hủy lịch này rồi đặt lịch mới."),
        50019 => AppState.L($"Bookings can be made up to {MaxAdvanceDays} days ahead.", $"Chỉ nhận đặt trước tối đa {MaxAdvanceDays} ngày."),
        _ => AppState.L("Database error: ", "Lỗi cơ sở dữ liệu: ") + sql.Message
    } : ex.Message;

    // =====================================================================
    // 1. ĐĂNG NHẬP
    // =====================================================================

    /// <summary>
    /// Kiểm tra tài khoản đăng nhập (chỉ lấy nhân viên đang hoạt động TrangThai = 1).
    /// Mật khẩu không so sánh trực tiếp trong SQL mà lấy chuỗi băm PBKDF2 về kiểm tra bằng Password.Verify.
    /// Đúng tài khoản thì lưu phiên đăng nhập vào AppState và trả về true.
    /// </summary>
    public static async Task<bool> LoginAsync(string username, string password)
    {
        var rows = await db.QueryAsync(
            "SELECT MaNV, HoTen, MaVaiTro, MatKhauHash FROM NhanVien WHERE TenDangNhap = @u AND TrangThai = 1",
            r => (Id: r.GetInt32(0), Name: r.GetString(1), RoleId: r.GetInt32(2), Hash: r.GetString(3)),
            ("@u", username));
        if (rows.Count == 0 || !Password.Verify(password, rows[0].Hash)) return false;

        AppState.StaffId = rows[0].Id;
        AppState.StaffName = rows[0].Name;
        AppState.Role = rows[0].RoleId == 1 ? UserRole.Owner : UserRole.Staff;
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
               kh.HoTen, n.MaDat, n.HoTen, n.SDT, n.GioBD, n.GioKT, n.SoNguoi
        FROM ChoNgoi c
        LEFT JOIN PhienSuDung p ON p.MaCho = c.MaCho AND p.TrangThai = 'DangDung'
        LEFT JOIN KhachHang kh ON kh.MaKH = p.MaKH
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
        return new Spot(r.GetInt32(0), r.GetString(1), isRoom, r.GetInt32(3), r.GetDecimal(4), status, Text(r, 6), next);
    });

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
          AND NOT (@bd < DATEADD(MINUTE, 30, SYSDATETIME())
                   AND EXISTS (SELECT 1 FROM PhienSuDung p WHERE p.MaCho = c.MaCho AND p.TrangThai = 'DangDung'))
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
                            ("@GioBD", start), ("@GioKT", end), ("@SoNguoi", people));

    public static Task CancelBookingAsync(int bookingId) => db.ExecuteProcAsync("sp_HuyDat", ("@MaDat", bookingId));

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

    /// Check-in khách đến thẳng. phone để trống = khách vãng lai.
    public static Task CheckInAsync(int spotId, string phone, string name) =>
        db.ExecuteProcAsync("sp_CheckIn", ("@MaNV", AppState.StaffId), ("@MaCho", spotId), ("@SDT", phone), ("@HoTen", name));

    // =====================================================================
    // 5. PHIÊN ĐANG MỞ, THỰC ĐƠN & GỌI MÓN (TRANSACTION)
    // =====================================================================

    public static Task<List<Session>> SessionsAsync() => db.QueryAsync("""
        SELECT p.MaPhien, p.MaCho, c.TenCho, k.HoTen, p.GioVao, c.GiaGio, h.TienMon
        FROM PhienSuDung p
        JOIN ChoNgoi c ON c.MaCho = p.MaCho
        JOIN HoaDon h ON h.MaPhien = p.MaPhien
        LEFT JOIN KhachHang k ON k.MaKH = p.MaKH
        WHERE p.TrangThai = 'DangDung'
        ORDER BY p.GioVao
        """,
        r => new Session(r.GetInt32(0), r.GetInt32(1), r.GetString(2), Text(r, 3), r.GetDateTime(4),
                         r.GetDecimal(5), r.GetDecimal(6)));

    public static Task<List<Dish>> MenuAsync() => db.QueryAsync("""
        SELECT m.MaMon, l.TenLoai, m.TenMon, m.DonGia
        FROM Mon m JOIN LoaiMon l ON l.MaLoai = m.MaLoai
        WHERE m.DangBan = 1
        ORDER BY l.MaLoai, m.MaMon
        """, r => new Dish(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetDecimal(3)));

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
            var billId = await db.ExecuteScalarInTranAsync(
                connection, transaction,
                "SELECT MaHD FROM HoaDon WITH (UPDLOCK) WHERE MaPhien = @p AND TrangThai = 'Mo'",
                ("@p", sessionId))
                ?? throw new InvalidOperationException(AppState.L("This bill is already closed.", "Hóa đơn này đã đóng."));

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
                    throw new InvalidOperationException(AppState.L($"{line.Dish.Name} is no longer on sale.", $"{line.Dish.Name} đã ngừng bán."));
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
            PlanHoursLeft: r.IsDBNull(13) ? null : r.GetDecimal(13), PlanHoursUsed: r.GetDecimal(14)),
            ("@p", sessionId));
        return rows.Count > 0 ? rows[0]
            : throw new InvalidOperationException(AppState.L("This session is already checked out.", "Phiên này đã được thanh toán."));
    }

    /// <summary>
    /// Chốt hóa đơn:
    /// - Phân quyền ở tầng nghiệp vụ: chỉ Chủ quán (AppState.IsOwner) mới được áp dụng giảm giá > 0.
    /// - expectedTotal là số tiền nhân viên thấy trên màn hình; SQL Server tính lại và từ chối (50013) nếu đã đổi.
    /// - method: TienMat / ChuyenKhoan / The. Trả về mã hóa đơn và thời điểm thanh toán.
    /// </summary>
    public static async Task<(int BillId, DateTime PaidAt)> PayAsync(int sessionId, string method, decimal discount, decimal expectedTotal)
    {
        // Kiểm tra phân quyền ở tầng Nghiệp vụ trước khi gửi lệnh xuống SQL Server
        if (discount > 0 && !AppState.IsOwner)
        {
            string message = AppState.L(
                "Only the owner can apply a discount.",
                "Chỉ chủ quán mới được áp dụng giảm giá.");
            throw new UnauthorizedAccessException(message);
        }

        var rows = await db.QueryAsync("EXEC sp_chothoadon @p, @nv, @ht, @gg, @tong",
            r => (r.GetInt32(0), r.GetDateTime(1)),
            ("@p", sessionId), ("@nv", AppState.StaffId), ("@ht", method), ("@gg", discount), ("@tong", expectedTotal));

        // Kiểm tra an toàn tránh lỗi truy cập rows[0] khi danh sách rỗng
        if (rows.Count == 0)
        {
            string message = AppState.L(
                "Could not finalize the bill.",
                "Không thể chốt hóa đơn.");
            throw new InvalidOperationException(message);
        }

        return rows[0];
    }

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
        SELECT TOP 4 m.TenMon, SUM(ct.SoLuong)
        FROM ChiTietHoaDon ct JOIN HoaDon h ON h.MaHD = ct.MaHD JOIN Mon m ON m.MaMon = ct.MaMon
        WHERE CAST(h.NgayLap AS date) = CAST(SYSDATETIME() AS date)
        GROUP BY m.TenMon
        ORDER BY SUM(ct.SoLuong) DESC, m.TenMon
        """, r => new TopItem(r.GetString(0), r.GetInt32(1)));

    public static async Task<List<Reminder>> RemindersAsync()
    {
        var bookings = await db.QueryAsync("""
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
        var blocked = await db.QueryAsync("""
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

        var plans = await db.QueryAsync("""
            SELECT k.HoTen, g.TenGoi, dk.GioConLai, dk.NgayHetHan
            FROM DangKyGoi dk JOIN KhachHang k ON k.MaKH = dk.MaKH JOIN GoiThanhVien g ON g.MaGoi = dk.MaGoi
            WHERE dk.NgayHetHan >= CAST(SYSDATETIME() AS date)
              AND (dk.GioConLai <= 2 OR dk.NgayHetHan <= DATEADD(DAY, 1, CAST(SYSDATETIME() AS date)))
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

        return [.. blocked, .. bookings, .. plans];
    }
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
}
