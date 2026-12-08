/* DỮ LIỆU MẪU. Chạy một lần, sau schema.sql.
   TÀI KHOẢN TEST (đổi trước khi dùng thật):
     chủ quán : chuquan  / owner@123
     nhân viên: nhanvien / staff@123                                  */
USE StudyCafe;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF EXISTS (SELECT 1 FROM VaiTro) RETURN;   -- đã có dữ liệu thì thôi
BEGIN TRAN;

INSERT VaiTro VALUES (1, N'Chủ quán'), (2, N'Nhân viên');

INSERT NhanVien (MaVaiTro, HoTen, TenDangNhap, MatKhauHash) VALUES
 (1, N'Minh', 'chuquan',  '100000.UD58itwwwvuHJI01zmEaQw==.GreHhSNVAwqRAO5GRV+h7cGHQnw04TluZZBkhAd6Z9M='),
 (2, N'Kiệt', 'nhanvien', '100000.O10Km+6/zjZ2S2cGDpvygA==.wE3uFzMetByTOP10vaIWZ0twcnP9NcukDdi3qHWvaT0=');

INSERT CaLam (TenCa, GioBD, GioKT) VALUES
 (N'Ca sáng', '07:00', '12:00'), (N'Ca chiều', '12:00', '18:00'), (N'Ca tối', '18:00', '23:00');

-- 30 chỗ ngồi chung A1..C10
INSERT ChoNgoi (TenCho, Loai, SoNguoiToiDa, GiaGio)
SELECT r.c + CAST(n.i AS varchar(2)), 'Cho', 1, 20000
FROM (VALUES ('A'), ('B'), ('C')) r(c)
CROSS JOIN (VALUES (1),(2),(3),(4),(5),(6),(7),(8),(9),(10)) n(i)
ORDER BY r.c, n.i;

INSERT ChoNgoi (TenCho, Loai, SoNguoiToiDa, GiaGio) VALUES
 (N'Phòng 1', 'Phong', 4, 80000), (N'Phòng 2', 'Phong', 6, 110000), (N'Phòng 3', 'Phong', 10, 160000);

INSERT LoaiMon (TenLoai) VALUES (N'Cà phê'), (N'Trà & Matcha'), (N'Bánh');
INSERT Mon (MaLoai, TenMon, DonGia) VALUES
 (1, N'Cà phê đen', 25000), (1, N'Cà phê sữa', 30000), (1, N'Bạc xỉu', 35000),
 (2, N'Matcha latte', 45000), (2, N'Trà gạo rang', 35000), (2, N'Trà đào', 40000),
 (3, N'Bánh chuối nướng', 30000), (3, N'Croissant', 35000);

INSERT KhachHang (HoTen, SDT) VALUES
 (N'Lan Anh', '0900000001'), (N'Quốc Huy', '0900000002'), (N'Gia Bảo', '0900000003'), (N'Thu Hà', '0900000004');

INSERT GoiThanhVien (TenGoi, LoaiGoi, SoGio, SoNgayHL, Gia) VALUES
 (N'Gói 20 giờ', N'Theo giờ', 20, 60, 350000), (N'Gói tháng', N'Theo ngày', NULL, 30, 800000);

-- Hai gói sắp hết để thẻ Nhắc nhở có nội dung
INSERT DangKyGoi (MaKH, MaGoi, NgayBD, NgayHetHan, GioConLai) VALUES
 (3, 1, DATEADD(DAY, -20, CAST(SYSDATETIME() AS date)), DATEADD(DAY, 40, CAST(SYSDATETIME() AS date)), 1.5),
 (4, 2, DATEADD(DAY, -29, CAST(SYSDATETIME() AS date)), DATEADD(DAY, 1, CAST(SYSDATETIME() AS date)), NULL);

COMMIT;
GO
