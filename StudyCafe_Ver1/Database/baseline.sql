/* Chỉ đọc. Chạy trước và sau khi sửa: số của những ngày cũ phải y nguyên. */
USE StudyCafe;
GO
SET NOCOUNT ON;
SELECT CONVERT(char(10), NgayLap, 120) AS Ngay, LoaiHD, ISNULL(HinhThucTT, '') AS HinhThuc,
       COUNT(*) AS SoDon, SUM(TienCho) AS TienCho, SUM(TienMon) AS TienMon,
       SUM(GiamGia) AS GiamGia, SUM(TongTien) AS TongTien
FROM HoaDon
WHERE TrangThai = 'DaTT'
GROUP BY CONVERT(char(10), NgayLap, 120), LoaiHD, ISNULL(HinhThucTT, '')
ORDER BY 1, 2, 3;
