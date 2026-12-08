namespace StudyCafe_Ver1;

/// 3 trạng thái của chỗ ngồi / phòng (theo mục 4 của kế hoạch).
public enum SeatStatus { Available, InUse, Reserved }

/// Một chỗ ngồi chung hoặc phòng nhóm. Next = lịch đặt gần nhất còn hiệu lực trong hôm nay.
public record Spot(int Id, string Name, bool IsRoom, int Capacity, decimal PricePerHour,
                   SeatStatus Status, string? Occupant, Booking? Next);

/// Một lịch đặt. State: DaDat / DaNhan / DaHuy.
public record Booking(int Id, int SpotId, string SpotName, bool IsRoom, string Customer, string Phone,
                      DateTime Start, DateTime End, int People, string State);

/// Một phiên đang mở (khách đang ngồi). Customer null = khách vãng lai.
public record Session(int Id, int SpotId, string SpotName, string? Customer, DateTime CheckIn,
                      decimal PricePerHour, decimal Items)
{
    // shortcut: tiền chỗ tính theo phút, đổi khi nhóm chốt quy tắc làm tròn (lúc làm check-out)
    public decimal Subtotal => Items + Math.Round((int)Math.Max(0, (DateTime.Now - CheckIn).TotalMinutes) * PricePerHour / 60);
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
public record Reminder(string TextEn, string TextVi, string ActionEn, string ActionVi,
                       string ActionKey, bool Urgent, int BookingId = 0);

/// Doanh thu một ngày. DayIndex: 0 = Thứ 2 ... 6 = Chủ nhật.
public record DayRevenue(int DayIndex, decimal Amount);

/// Một món bán chạy.
public record TopItem(string Name, int Count);
