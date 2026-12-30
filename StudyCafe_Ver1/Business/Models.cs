namespace StudyCafe_Ver1;

/// 3 trạng thái của chỗ ngồi / phòng (theo mục 4 của kế hoạch).
public enum SeatStatus { Available, InUse, Reserved }

/// Một chỗ ngồi chung hoặc phòng nhóm. Next = lịch đặt gần nhất còn hiệu lực trong hôm nay.
/// Since / Until: giờ vào của phiên đang mở, giờ kết thúc của lịch đặt mà phiên đó nhận (null = vãng lai), UPD1.2 A3.
public record Spot(int Id, string Name, bool IsRoom, int Capacity, decimal PricePerHour,
                   SeatStatus Status, string? Occupant, Booking? Next, DateTime? Since = null, DateTime? Until = null);

/// Một lịch đặt. State: DaDat / DaNhan / DaHuy / KhongDen (quá 15 phút giữ chỗ mà khách không đến, UPD1.1).
public record Booking(int Id, int SpotId, string SpotName, bool IsRoom, string Customer, string Phone,
                      DateTime Start, DateTime End, int People, string State);

/// Một phiên đang mở (khách đang ngồi). Customer null = khách vãng lai.
/// ExpectedOut: giờ dự kiến khách về (UPD1.2 B4), null = chưa rõ.
public record Session(int Id, int SpotId, string SpotName, string? Customer, DateTime CheckIn,
                      decimal PricePerHour, decimal Items, DateTime? ExpectedOut = null)
{
    /// Đã quá giờ dự kiến về mà khách chưa check-out.
    public bool Overdue => ExpectedOut is { } t && DateTime.Now > t;

    /// Tạm tính theo cùng quy tắc với lúc thanh toán (Billing). Chưa trừ gói thành viên: số chính xác xem ở Check-out.
    public decimal Subtotal => Items + Billing.SeatFee((int)Math.Max(0, (DateTime.Now - CheckIn).TotalMinutes), PricePerHour);
}

/// <summary>
/// Quy tắc tính tiền chỗ, giống hệt dbo.fn_sophuttinhtien trong Database/lenhcosodulieu.sql.
/// Số tiền thật luôn do SQL Server tính; hàm này chỉ để hiện tạm tính trên Dashboard.
/// </summary>
public static class Billing
{
    /// Ngồi tới 30 phút tính 30 phút; sau đó làm tròn lên mỗi 30 phút, mỗi mốc cho 5 phút ân hạn.
    public static int ChargedMinutes(int minutes) =>
        minutes <= 30 ? 30 : (int)Math.Ceiling((minutes - 5) / 30.0) * 30;

    public static decimal SeatFee(int minutes, decimal pricePerHour) =>
        Math.Round(ChargedMinutes(minutes) * pricePerHour / 60, MidpointRounding.AwayFromZero);
}

/// Hóa đơn tạm tính lúc Check-out (đọc từ sp_xemhoadon).
/// PlanHoursUsed: số giờ được trừ vào gói thành viên (gói theo ngày: PlanHoursLeft = null, miễn tiền chỗ).
/// PromoName / PromoAmount: khuyến mãi database tự chọn (UPD1.2 C5), null / 0 = không có.
public record CheckoutPreview(int SessionId, int BillId, string SpotName, string? Customer, DateTime CheckIn, DateTime Now,
                              int MinutesStayed, int MinutesCharged, decimal PricePerHour, decimal SeatFee, decimal ItemsTotal,
                              int? PlanId, string? PlanName, decimal? PlanHoursLeft, decimal PlanHoursUsed,
                              string? PromoName = null, decimal PromoAmount = 0)
{
    public decimal Subtotal => SeatFee + ItemsTotal;
    /// Số phải trả khi không dùng voucher (đã trừ khuyến mãi tự động).
    public decimal Total => Subtotal - PromoAmount;
}

/// Kết quả xem trước một mã voucher cho một hóa đơn: đợt phiếu và số được giảm (không vượt hóa đơn).
public record VoucherPreview(int BatchId, string Name, decimal Amount);

/// Một đợt voucher do quản lý tạo. Kind: PhanTram / SoTien.
public record VoucherBatch(int Id, string Name, string Kind, decimal Value, DateTime From, DateTime To, bool On, int Total, int Used);

/// Một mã trong đợt; UsedAt null = chưa dùng.
public record VoucherCode(string Code, DateTime? UsedAt);

/// Một hóa đơn đã thanh toán trong trang Đơn hàng. Type: Phien / Quay / Goi.
public record BillRow(int Id, DateTime PaidAt, string Type, string? Staff, string Method, decimal Total, decimal Discount,
                      string? VoucherCode, decimal SeatFee, string? PromoName, string? PlanName);

/// Một (nhân viên, ca) trong ngày. ShiftId null = bán mà không được phân ca. Float / SavedCash / Counted null = chưa chốt.
public record ShiftCashRow(int StaffId, string Staff, int? ShiftId, string? Shift, int Bills, decimal Total, decimal Cash,
                           decimal? Float, decimal? SavedCash, decimal? Counted);

/// Một món trong thực đơn.
/// Image: tên file ảnh trong Resources/Images (UPD1.2 B1), null = hiện khung chờ ảnh.
public record Dish(int Id, string Category, string Name, decimal Price, string? Image = null);

/// Một đơn quầy chưa giao (UPD1.2 B3). State: Cho / DangLam / Xong. Items: "2 × Cà phê đen (ít đá), 1 × Bạc xỉu".
public record CounterOrder(int BillId, int Buzzer, string State, DateTime CreatedAt, decimal Total, string Items);

/// Một dòng đã gọi trên hóa đơn.
public record BillLine(string Name, int Quantity, decimal Price, string? Note);

/// Một dòng đang chọn trong giỏ, chưa lưu.
public class CartLine(Dish dish)
{
    public Dish Dish { get; set; } = dish; // đổi khi thực đơn tải lại (Rules.RefreshCart)
    public int Quantity { get; set; } = 1;
    public string Note { get; set; } = "";
}

/// Một dòng nhắc nhở. ActionKey dùng trong code, không phụ thuộc ngôn ngữ.
/// BookingId / SpotId: lịch đặt hoặc chỗ mà nút hành động trỏ tới (0 = không dùng).
public record Reminder(string TextEn, string TextVi, string ActionEn, string ActionVi,
                       string ActionKey, bool Urgent, int BookingId = 0, int SpotId = 0);

/// Doanh thu một ngày. DayIndex: 0 = Thứ 2 ... 6 = Chủ nhật.
public record DayRevenue(int DayIndex, decimal Amount);

/// Một món bán chạy.
public record TopItem(string Name, int Count, string? Image = null);

// ===== UPD1.2 giai đoạn C =====

/// Thẻ nhân viên trên màn hình khóa (chỉ người đang hoạt động và đã có PIN).
public record StaffCard(int Id, string Name, bool IsOwner);

/// Một nhân viên trong trang Nhân viên & ca. WeekHours: giờ chấm công tuần này. OpenSince: giờ vào của lượt chưa tan ca.
public record StaffRow(int Id, string Name, string? Phone, string Username, bool IsOwner, bool Active, bool HasPin, double WeekHours,
                       DateTime? OpenSince);

/// Một ca làm (bảng CaLam) và một ca đã phân cho nhân viên (PhanCa).
public record ShiftType(int Id, string Name, TimeSpan Start, TimeSpan End);
public record ShiftAssignment(int StaffId, int ShiftId, DateTime Day);

/// Một lượt chấm công. Out null = đang trong ca.
public record Attendance(DateTime In, DateTime? Out)
{
    public double Hours => ((Out ?? DateTime.Now) - In).TotalHours;
}

/// Thông tin cá nhân: ca tuần này, giờ làm tuần / tháng, 10 lượt chấm công gần nhất.
public record MyInfo(int Id, string Name, bool IsOwner, List<(DateTime Day, ShiftType Shift)> Shifts,
                     double WeekHours, double MonthHours, List<Attendance> Recent)
{
    public bool OnShift => Recent.Count > 0 && Recent[0].Out == null;
}

/// Một khách trong danh sách. Visits: số lần ngồi đã thanh toán, Spent: tổng tiền các lần đó + gói đã mua.
public record CustomerRow(int Id, string Name, string Phone, int Visits, decimal Spent, string? ActivePlan);

/// Gói khách đã đăng ký. HoursLeft null = gói theo ngày.
public record PlanRegistration(string Plan, DateTime Start, DateTime End, decimal? HoursLeft)
{
    public bool Active => End >= DateTime.Today && (HoursLeft == null || HoursLeft > 0);
}

/// Một lần khách ngồi đã thanh toán.
public record Visit(DateTime CheckIn, string Spot, decimal Total);

/// Loại gói bán cho khách (GoiThanhVien). Hours null = gói theo ngày.
public record Plan(int Id, string Name, int? Hours, int Days, decimal Price);

/// Một món trong trang quản lý thực đơn (gồm cả món ngừng bán).
public record MenuItem(int Id, int CategoryId, string Category, string Name, decimal Price, string? Image, bool OnSale);

/// Khuyến mãi. Kind: PhanTram / SoTien. AppliesTo: Mon / Cho / TongHD. From/To null = cả ngày.
public record Promo(int Id, string Name, string Kind, decimal Value, string AppliesTo, bool MembersOnly,
                    TimeSpan? From, TimeSpan? To, DateTime StartDate, DateTime EndDate, decimal MinOrder, bool Enabled);

/// Doanh thu một khoảng thời gian, tách theo nguồn. Discount: khuyến mãi + giảm tay (đã trừ trong Seat + Items).
public record RevenueSplit(decimal Seat, decimal Items, decimal Discount, decimal Counter, decimal Plans, int Sessions)
{
    public decimal Total => Seat + Items - Discount + Counter + Plans;
}
