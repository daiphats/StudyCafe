namespace StudyCafe_Ver1;

// ===== CÁC KIỂU DỮ LIỆU HIỂN THỊ TRÊN DASHBOARD =====

/// 3 trạng thái của chỗ ngồi / phòng (theo mục 4 của kế hoạch).
public enum SeatStatus { Available, InUse, Reserved }

/// Một chỗ ngồi chung, ví dụ A1.
public record Seat(string Code, SeatStatus Status);

/// Một phòng học nhóm.
public record Room(string NameEn, string NameVi, int Capacity, decimal PricePerHour,
                   SeatStatus Status, string NextEn, string NextVi);

/// Một phiên đang mở (khách đang ngồi). Subtotal = tạm tính tiền chỗ + tiền món tới hiện tại.
public record Session(string SeatEn, string SeatVi, string CustomerEn, string CustomerVi,
                      DateTime CheckIn, decimal Subtotal);

/// Một dòng nhắc nhở. ActionKey dùng trong code, không phụ thuộc ngôn ngữ.
public record Reminder(string TextEn, string TextVi, string ActionEn, string ActionVi,
                       string ActionKey, bool Urgent);

/// Doanh thu một ngày. DayIndex: 0 = Thứ 2 ... 6 = Chủ nhật.
public record DayRevenue(int DayIndex, decimal Amount);

/// Một món bán chạy.
public record TopItem(string NameEn, string NameVi, int Count);

/// <summary>
/// DỮ LIỆU MẪU để giao diện có cái hiển thị.
/// TODO [CSDL]: thay từng hàm dưới đây bằng truy vấn thật tới SQL Server.
/// Bảng liên quan (theo ERD): ChoNgoi, DatCho, PhienSuDung, HoaDon, ChiTietHoaDon, Mon, DangKyGoi, KhachHang.
/// </summary>
public static class SampleData
{
    // TODO [CSDL]: select MaCho, TenCho, trạng thái from ChoNgoi where Loai = chỗ chung
    //  Trạng thái tính như sau: có PhienSuDung đang mở → InUse; có DatCho sắp tới, còn trong giờ giữ chỗ → Reserved; còn lại → Available.
    public static List<Seat> Seats()
    {
        const string pattern = "uuuebuueueueuueuebuueeuuueeube"; // u = đang dùng, e = trống, b = đã đặt
        var list = new List<Seat>();
        for (int i = 0; i < pattern.Length; i++)
        {
            string code = "ABC"[i / 10] + (i % 10 + 1).ToString();
            var status = pattern[i] switch
            {
                'u' => SeatStatus.InUse,
                'b' => SeatStatus.Reserved,
                _ => SeatStatus.Available
            };
            list.Add(new Seat(code, status));
        }
        return list;
    }

    // TODO [CSDL]: select from ChoNgoi where Loai = phòng nhóm, kèm lịch DatCho kế tiếp của từng phòng.
    public static List<Room> Rooms() => new()
    {
        new("Room 1", "Phòng 1", 4, 80_000, SeatStatus.InUse, "Group Minh · until 16:00", "Nhóm Minh · đến 16:00"),
        new("Room 2", "Phòng 2", 6, 110_000, SeatStatus.Available, "Next booking: 17:00–19:00", "Lịch kế tiếp: 17:00–19:00"),
        new("Room 3", "Phòng 3", 10, 160_000, SeatStatus.Reserved, "Group Kha · 15:30–18:00", "Nhóm Kha · 15:30–18:00"),
    };

    // TODO [CSDL]: select from PhienSuDung where TrangThai = đang dùng, order by GioVao.
    //  Subtotal = tiền chỗ tạm tính (giờ hiện tại - GioVao) + tổng ChiTietHoaDon của hóa đơn đang mở.
    public static List<Session> ActiveSessions() => new()
    {
        new("A3", "A3", "Lan Anh", "Lan Anh", DateTime.Now.AddMinutes(-135), 85_000),
        new("Room 1", "Phòng 1", "Group Minh", "Nhóm Minh", DateTime.Now.AddMinutes(-80), 262_000),
        new("B2", "B2", "Quốc Huy", "Quốc Huy", DateTime.Now.AddMinutes(-100), 67_000),
        new("C7", "C7", "Walk-in", "Khách vãng lai", DateTime.Now.AddMinutes(-50), 45_000),
        new("A1", "A1", "Gia Bảo · 20h plan", "Gia Bảo · gói 20 giờ", DateTime.Now.AddMinutes(-30), 35_000),
    };

    // TODO [CSDL]: ghép từ 3 nguồn:
    //  - DatCho quá giờ giữ chỗ mà khách chưa đến (ví dụ quá 15 phút)
    //  - DatCho sắp tới trong 30 phút
    //  - DangKyGoi còn ít giờ hoặc sắp hết hạn
    public static List<Reminder> Reminders() => new()
    {
        new("B5 · 14:45 booking is 15 min past hold time", "B5 · lịch đặt 14:45 đã quá 15 phút giữ chỗ",
            "Cancel booking", "Hủy lịch", "cancelbooking", true),
        new("Room 3 · Group Kha arrives at 15:30", "Phòng 3 · nhóm Kha đến lúc 15:30",
            "Check-in", "Check-in", "checkin", false),
        new("Gia Bảo's 20h plan has 1.5h left", "Gói 20 giờ của Gia Bảo còn 1,5 giờ",
            "Sell plan", "Bán gói", "sellplan", false),
        new("Thu Hà's monthly plan expires tomorrow", "Gói tháng của Thu Hà hết hạn ngày mai",
            "View plan", "Xem gói", "viewplan", false),
    };

    // TODO [CSDL]: tổng TongTien của HoaDon đã chốt trong ngày hôm nay.
    public static decimal TodayRevenue => 2_900_000;

    // TODO [CSDL]: tổng TongTien của HoaDon theo từng ngày trong tuần này (Thứ 2 → Chủ nhật).
    public static List<DayRevenue> Week() => new()
    {
        new(0, 2_400_000), new(1, 2_900_000), new(2, 2_100_000), new(3, 3_050_000),
        new(4, 3_800_000), new(5, 4_350_000), new(6, 3_200_000),
    };

    // TODO [CSDL]: top 4 món theo tổng SoLuong trong ChiTietHoaDon hôm nay.
    public static List<TopItem> TopItems() => new()
    {
        new("Matcha latte", "Matcha latte", 28),
        new("Roasted rice tea", "Trà gạo rang", 19),
        new("Bạc xỉu", "Bạc xỉu", 17),
        new("Banana bread", "Bánh chuối nướng", 11),
    };
}