using System.Data;
using System.Security.Cryptography;
using Microsoft.Data.SqlClient;

namespace StudyCafe_Ver1;

/// <summary>
/// Toàn bộ truy vấn tới SQL Server. Tạo database bằng Database/schema.sql rồi seed.sql.
/// Quy tắc đặt chỗ / check-in nằm trong thủ tục ở schema.sql.
/// </summary>
public static class Db
{
    // Các kiểu cài SQL Server hay gặp, thử theo thứ tự giống TaoDatabase.bat.
    // shortcut: chỉ dò SQL Server trên máy này, đưa ra file cấu hình khi DB nằm máy khác hoặc instance tên lạ
    static readonly string[] Servers = { @".\SQLEXPRESS", "localhost", @"(localdb)\MSSQLLocalDB" };
    static string? connectionString; // nhớ máy chủ đầu tiên vào được database StudyCafe

    // ===== HÀM NỀN =====
    static async Task<SqlConnection> OpenAsync()
    {
        if (connectionString != null)
        {
            var known = new SqlConnection(connectionString);
            await known.OpenAsync();
            return known;
        }
        Exception? firstError = null;
        foreach (var server in Servers)
        {
            var candidate = $"Server={server};Database=StudyCafe;Integrated Security=true;TrustServerCertificate=true;Connect Timeout=5";
            var connection = new SqlConnection(candidate);
            try
            {
                await connection.OpenAsync();
                connectionString = candidate;
                return connection;
            }
            catch (SqlException ex)
            {
                await connection.DisposeAsync();
                firstError ??= ex; // lỗi của .\SQLEXPRESS là lỗi dễ hiểu nhất với người dùng
            }
        }
        throw firstError!;
    }

    static SqlCommand Command(SqlConnection connection, string sql, (string Name, object? Value)[] args)
    {
        var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in args) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }

    static async Task<List<T>> QueryAsync<T>(string sql, Func<SqlDataReader, T> map, params (string, object?)[] args)
    {
        await using var connection = await OpenAsync();
        await using var command = Command(connection, sql, args);
        await using var reader = await command.ExecuteReaderAsync();
        var list = new List<T>();
        while (await reader.ReadAsync()) list.Add(map(reader));
        return list;
    }

    static async Task ExecAsync(string procedure, params (string, object?)[] args)
    {
        await using var connection = await OpenAsync();
        await using var command = Command(connection, procedure, args);
        command.CommandType = CommandType.StoredProcedure;
        await command.ExecuteNonQueryAsync();
    }

    static string? Text(SqlDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);

    /// Đổi lỗi thành câu người dùng đọc được (mã 500xx khai báo trong schema.sql).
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
        50010 => AppState.L("Check-in opens 30 minutes before the booking and closes when it ends.", "Chỉ nhận chỗ từ 30 phút trước giờ đặt đến hết giờ đặt."),
        50011 => AppState.L("Phone number must be at least 8 digits, digits only.", "Số điện thoại phải có ít nhất 8 chữ số, chỉ gồm số."),
        _ => AppState.L("Database error: ", "Lỗi cơ sở dữ liệu: ") + sql.Message
    } : ex.Message;

    // ===== ĐĂNG NHẬP =====
    /// Đúng tài khoản thì ghi vào AppState và trả true.
    public static async Task<bool> LoginAsync(string username, string password)
    {
        var rows = await QueryAsync(
            "SELECT MaNV, HoTen, MaVaiTro, MatKhauHash FROM NhanVien WHERE TenDangNhap = @u AND TrangThai = 1",
            r => (Id: r.GetInt32(0), Name: r.GetString(1), RoleId: r.GetInt32(2), Hash: r.GetString(3)),
            ("@u", username));
        if (rows.Count == 0 || !Password.Verify(password, rows[0].Hash)) return false;

        AppState.StaffId = rows[0].Id;
        AppState.StaffName = rows[0].Name;
        AppState.Role = rows[0].RoleId == 1 ? UserRole.Owner : UserRole.Staff;
        return true;
    }

    // ===== CHỖ NGỒI & PHÒNG =====
    public static Task<List<Spot>> SpotsAsync() => QueryAsync("""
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

    /// Chỗ / phòng đủ sức chứa và không vướng lịch trong khung giờ. editingId: lịch đang đổi (bỏ qua chính nó).
    public static Task<List<(int Id, string Name, decimal Price, int Capacity)>> FreeSpotsAsync(
        bool rooms, DateTime start, DateTime end, int people, int? editingId) => QueryAsync("""
        SELECT c.MaCho, c.TenCho, c.GiaGio, c.SoNguoiToiDa FROM ChoNgoi c
        WHERE c.HoatDong = 1 AND c.Loai = @loai AND c.SoNguoiToiDa >= @n
          AND NOT EXISTS (SELECT 1 FROM DatCho d
                          WHERE d.MaCho = c.MaCho AND (@id IS NULL OR d.MaDat <> @id)
                            AND (d.TrangThai = 'DaDat'
                                 OR EXISTS (SELECT 1 FROM PhienSuDung p WHERE p.MaDat = d.MaDat AND p.TrangThai = 'DangDung'))
                            AND @bd < d.GioKT AND @kt > d.GioBD)
          AND NOT (@bd < DATEADD(MINUTE, 30, SYSDATETIME())
                   AND EXISTS (SELECT 1 FROM PhienSuDung p WHERE p.MaCho = c.MaCho AND p.TrangThai = 'DangDung'))
        ORDER BY c.MaCho
        """,
        r => (r.GetInt32(0), r.GetString(1), r.GetDecimal(2), r.GetInt32(3)),
        ("@loai", rooms ? "Phong" : "Cho"), ("@bd", start), ("@kt", end), ("@n", people), ("@id", editingId));

    // ===== ĐẶT CHỖ & CHECK-IN =====
    public static Task<List<Booking>> BookingsAsync(DateTime day) => QueryAsync("""
        SELECT d.MaDat, d.MaCho, c.TenCho, c.Loai, k.HoTen, k.SDT, d.GioBD, d.GioKT, d.SoNguoi, d.TrangThai
        FROM DatCho d JOIN ChoNgoi c ON c.MaCho = d.MaCho JOIN KhachHang k ON k.MaKH = d.MaKH
        WHERE CAST(d.GioBD AS date) = @day
        ORDER BY d.GioBD, c.MaCho
        """,
        r => new Booking(r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetString(3) == "Phong", r.GetString(4),
                         r.GetString(5), r.GetDateTime(6), r.GetDateTime(7), r.GetInt32(8), r.GetString(9)),
        ("@day", day.Date));

    /// Họ tên khách theo số điện thoại, null nếu chưa có.
    public static async Task<string?> FindCustomerAsync(string phone) =>
        (await QueryAsync("SELECT HoTen FROM KhachHang WHERE SDT = @s", r => r.GetString(0), ("@s", phone))).FirstOrDefault();

    public static Task SaveBookingAsync(int? bookingId, int spotId, string phone, string name,
                                        DateTime start, DateTime end, int people) =>
        ExecAsync("sp_DatCho", ("@MaDat", bookingId), ("@MaCho", spotId), ("@SDT", phone), ("@HoTen", name),
                  ("@GioBD", start), ("@GioKT", end), ("@SoNguoi", people));

    public static Task CancelBookingAsync(int bookingId) => ExecAsync("sp_HuyDat", ("@MaDat", bookingId));

    public static Task CheckInBookingAsync(int bookingId) =>
        ExecAsync("sp_CheckIn", ("@MaNV", AppState.StaffId), ("@MaDat", bookingId));

    /// phone để trống = khách vãng lai.
    public static Task CheckInAsync(int spotId, string phone, string name) =>
        ExecAsync("sp_CheckIn", ("@MaNV", AppState.StaffId), ("@MaCho", spotId), ("@SDT", phone), ("@HoTen", name));

    // ===== PHIÊN, THỰC ĐƠN, GỌI MÓN =====
    public static Task<List<Session>> SessionsAsync() => QueryAsync("""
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

    public static Task<List<Dish>> MenuAsync() => QueryAsync("""
        SELECT m.MaMon, l.TenLoai, m.TenMon, m.DonGia
        FROM Mon m JOIN LoaiMon l ON l.MaLoai = m.MaLoai
        WHERE m.DangBan = 1
        ORDER BY l.MaLoai, m.MaMon
        """, r => new Dish(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetDecimal(3)));

    public static Task<List<BillLine>> BillAsync(int sessionId) => QueryAsync("""
        SELECT m.TenMon, ct.SoLuong, ct.DonGia, ct.GhiChu
        FROM ChiTietHoaDon ct JOIN HoaDon h ON h.MaHD = ct.MaHD JOIN Mon m ON m.MaMon = ct.MaMon
        WHERE h.MaPhien = @p
        ORDER BY ct.MaCT
        """, r => new BillLine(r.GetString(0), r.GetInt32(1), r.GetDecimal(2), Text(r, 3)), ("@p", sessionId));

    /// Thêm cả giỏ vào hóa đơn đang mở trong một transaction. Giá lấy từ bảng Mon, không tin giá phía app.
    public static async Task AddToBillAsync(int sessionId, IReadOnlyList<CartLine> cart)
    {
        await using var connection = await OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

        async Task<object?> Run(string sql, params (string, object?)[] args)
        {
            await using var command = Command(connection, sql, args);
            command.Transaction = transaction;
            return await command.ExecuteScalarAsync();
        }

        var billId = await Run("SELECT MaHD FROM HoaDon WITH (UPDLOCK) WHERE MaPhien = @p AND TrangThai = 'Mo'", ("@p", sessionId))
            ?? throw new InvalidOperationException(AppState.L("This bill is already closed.", "Hóa đơn này đã đóng."));

        foreach (var line in cart)
        {
            var note = line.Note.Trim();
            var added = await Run("""
                INSERT ChiTietHoaDon (MaHD, MaMon, SoLuong, DonGia, GhiChu)
                SELECT @hd, MaMon, @sl, DonGia, @note FROM Mon WHERE MaMon = @mon AND DangBan = 1;
                SELECT @@ROWCOUNT;
                """, ("@hd", billId), ("@sl", line.Quantity), ("@note", note.Length == 0 ? null : note), ("@mon", line.Dish.Id));
            if (added is not 1) // thoát không Commit → transaction tự rollback
                throw new InvalidOperationException(AppState.L($"{line.Dish.Name} is no longer on sale.", $"{line.Dish.Name} đã ngừng bán."));
        }

        await Run("""
            UPDATE HoaDon SET TienMon = (SELECT ISNULL(SUM(SoLuong * DonGia), 0) FROM ChiTietHoaDon WHERE MaHD = @hd) WHERE MaHD = @hd;
            UPDATE HoaDon SET TongTien = TienCho + TienMon - GiamGia WHERE MaHD = @hd;
            """, ("@hd", billId));
        await transaction.CommitAsync();
    }

    // ===== SỐ LIỆU DASHBOARD =====
    /// Doanh thu hóa đơn đã thanh toán trong tuần này, đủ 7 ngày (Thứ 2 → Chủ nhật).
    public static async Task<List<DayRevenue>> WeekAsync()
    {
        var monday = DateTime.Today.AddDays(-TodayIndex);
        var rows = await QueryAsync("""
            SELECT CAST(NgayLap AS date), SUM(TongTien) FROM HoaDon
            WHERE TrangThai = 'DaTT' AND NgayLap >= @from AND NgayLap < DATEADD(DAY, 7, @from)
            GROUP BY CAST(NgayLap AS date)
            """, r => (Day: r.GetDateTime(0), Amount: r.GetDecimal(1)), ("@from", monday));
        return Enumerable.Range(0, 7)
            .Select(i => new DayRevenue(i, rows.Where(x => x.Day == monday.AddDays(i)).Sum(x => x.Amount)))
            .ToList();
    }

    public static int TodayIndex => ((int)DateTime.Today.DayOfWeek + 6) % 7; // Thứ 2 = 0 ... Chủ nhật = 6

    public static Task<List<TopItem>> TopItemsAsync() => QueryAsync("""
        SELECT TOP 4 m.TenMon, SUM(ct.SoLuong)
        FROM ChiTietHoaDon ct JOIN HoaDon h ON h.MaHD = ct.MaHD JOIN Mon m ON m.MaMon = ct.MaMon
        WHERE CAST(h.NgayLap AS date) = CAST(SYSDATETIME() AS date)
        GROUP BY m.TenMon
        ORDER BY SUM(ct.SoLuong) DESC, m.TenMon
        """, r => new TopItem(r.GetString(0), r.GetInt32(1)));

    public static async Task<List<Reminder>> RemindersAsync()
    {
        var bookings = await QueryAsync("""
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

        var plans = await QueryAsync("""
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

        return [.. bookings, .. plans];
    }
}

/// Mật khẩu lưu dạng "soVong.salt.hash" (PBKDF2-SHA256, base64).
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
