namespace StudyCafe_Ver1;

/// 3 trạng thái của chỗ ngồi / phòng (theo mục 4 của kế hoạch).
public enum SeatStatus { Available, InUse, Reserved }

/// Một chỗ ngồi chung hoặc phòng nhóm. Next = lịch đặt gần nhất còn hiệu lực trong hôm nay.
public record Spot(int Id, string Name, bool IsRoom, int Capacity, decimal PricePerHour,
                   SeatStatus Status, string? Occupant, Booking? Next);

/// Một lịch đặt. State: DaDat / DaNhan / DaHuy / KhongDen (quá 15 phút giữ chỗ mà khách không đến, UPD1.1).
public record Booking(int Id, int SpotId, string SpotName, bool IsRoom, string Customer, string Phone,
                      DateTime Start, DateTime End, int People, string State);

/// Một phiên đang mở (khách đang ngồi). Customer null = khách vãng lai.
public record Session(int Id, int SpotId, string SpotName, string? Customer, DateTime CheckIn,
                      decimal PricePerHour, decimal Items)
{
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
        Math.Round(ChargedMinutes(minutes) * pricePerHour / 60);
}

/// Hóa đơn tạm tính lúc Check-out (đọc từ sp_xemhoadon).
/// PlanHoursUsed: số giờ được trừ vào gói thành viên (gói theo ngày: PlanHoursLeft = null, miễn tiền chỗ).
public record CheckoutPreview(int SessionId, int BillId, string SpotName, string? Customer, DateTime CheckIn, DateTime Now,
                              int MinutesStayed, int MinutesCharged, decimal PricePerHour, decimal SeatFee, decimal ItemsTotal,
                              int? PlanId, string? PlanName, decimal? PlanHoursLeft, decimal PlanHoursUsed)
{
    public decimal Total => SeatFee + ItemsTotal;
}

/// Một món trong thực đơn.
public record Dish(int Id, string Category, string Name, decimal Price);

/// Một dòng đã gọi trên hóa đơn.
public record BillLine(string Name, int Quantity, decimal Price, string? Note);

/// Một dòng đang chọn trong giỏ, chưa lưu.
public class CartLine(Dish dish)
{
    public Dish Dish { get; } = dish;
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
public record TopItem(string Name, int Count);
