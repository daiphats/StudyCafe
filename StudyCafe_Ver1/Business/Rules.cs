using System.Text.RegularExpressions;

namespace StudyCafe_Ver1;

/// <summary>
/// Các luật thuần C# (không đụng giao diện, không đụng database) để kiểm tra được bằng checks/RulesCheck.
/// </summary>
public static class Rules
{
    /// Số nguyên gõ liền (số lượng, phần trăm): chỉ chữ số, tối đa 9. Có dấu chấm / phẩy thì sai, không âm thầm bỏ dấu.
    public static long? Whole(string? text)
    {
        var t = (text ?? "").Trim();
        return Regex.IsMatch(t, @"^[0-9]{1,9}$") ? long.Parse(t) : null;
    }

    /// Số tiền (đồng): gõ liền hoặc tách nghìn đúng nhóm ("20000", "20.000", "1,250,000"), tối đa 12 chữ số.
    public static long? Money(string? text)
    {
        var t = (text ?? "").Trim();
        if (!Regex.IsMatch(t, @"^([0-9]+|[0-9]{1,3}(\.[0-9]{3})+|[0-9]{1,3}(,[0-9]{3})+)$")) return null;
        var digits = t.Replace(".", "").Replace(",", "");
        return digits.Length <= 12 ? long.Parse(digits) : null;
    }

    /// Mật khẩu từ 6 ký tự; khi sửa nhân viên được để trống để giữ mật khẩu cũ.
    public static bool PasswordOk(bool adding, string password) => password.Length >= 6 || (!adding && password.Length == 0);

    /// Đổi lịch: trả về giờ cũ nếu form không giữ được đúng giờ đó (để báo người dùng), còn giữ được thì null.
    public static DateTime? MovedFrom(DateTime booked, DateTime day, TimeSpan start, List<TimeSpan> slots) =>
        day == booked.Date && slots.Contains(start) ? null : booked;

    /// Trừ voucher hay khuyến mãi tự động: choice là nút người bán đã bấm (null = lấy bên giảm nhiều hơn).
    /// Khuyến mãi hết giờ thì lựa chọn cũ hết nghĩa; giảm 0đ thì không dùng mã để mã còn nguyên.
    public static bool PickVoucher(decimal voucher, decimal promo, bool? choice) =>
        voucher > 0 && (promo <= 0 || (choice ?? voucher > promo));

    /// Bật / tắt một ghi chú nhanh trong ghi chú của món (cách nhau bằng dấu phẩy).
    /// "Ít đá" và "Không đá" trái nhau (đường cũng vậy) nên bấm cái này thì bỏ cái kia.
    public static string ToggleNote(string notes, string note)
    {
        var parts = notes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        if (!parts.Remove(note))
        {
            if (note.StartsWith("Ít ")) parts.Remove("Không " + note["Ít ".Length..]);
            if (note.StartsWith("Không ")) parts.Remove("Ít " + note["Không ".Length..]);
            parts.Add(note);
        }
        return string.Join(", ", parts);
    }

    /// Giỏ giữ món từ lúc bấm: lấy lại giá theo thực đơn mới, bỏ món đã ngừng bán. Trả tên các món bị bỏ.
    public static List<string> RefreshCart(List<CartLine> cart, IReadOnlyList<Dish> menu)
    {
        var byId = menu.ToDictionary(d => d.Id);
        var gone = cart.Where(c => !byId.ContainsKey(c.Dish.Id)).Select(c => c.Dish.Name).Distinct().ToList();
        cart.RemoveAll(c => !byId.ContainsKey(c.Dish.Id));
        foreach (var line in cart) line.Dish = byId[line.Dish.Id];
        return gone;
    }
}
