/* Kiểm tra quy tắc đặt chỗ / check-in. Chỉ chạy trên database tạm, bằng run-tests.ps1. */
USE StudyCafe;
GO
SET NOCOUNT ON;
IF DB_NAME() NOT LIKE '%[_]Test' THROW 51000, 'Chi chay tren database _Test', 1;

DECLARE @d datetime2(0) = DATEADD(DAY, 1, CAST(CAST(SYSDATETIME() AS date) AS datetime2(0)));
DECLARE @t9 datetime2(0) = DATEADD(HOUR, 9, @d), @t10 datetime2(0) = DATEADD(HOUR, 10, @d),
        @t11 datetime2(0) = DATEADD(HOUR, 11, @d), @t930 datetime2(0) = DATEADD(MINUTE, 570, @d),
        @err int;

EXEC sp_DatCho NULL, 1, '0911111111', N'Test', @t9, @t10, 1;

-- Trùng giờ bị từ chối
SET @err = 0;
BEGIN TRY EXEC sp_DatCho NULL, 1, '0911111111', N'Test', @t930, @t11, 1; END TRY
BEGIN CATCH SET @err = ERROR_NUMBER(); IF @@TRANCOUNT > 0 ROLLBACK; END CATCH
IF @err <> 50005 THROW 51001, 'FAIL: trung lich phai bi tu choi', 1;

-- Nối đuôi (chạm đầu mút) được chấp nhận
EXEC sp_DatCho NULL, 1, '0911111111', N'Test', @t10, @t11, 1;
IF (SELECT COUNT(*) FROM DatCho WHERE MaCho = 1) <> 2 THROW 51002, 'FAIL: lich noi duoi', 1;

-- Đổi lịch không tự trùng với chính nó
DECLARE @id int = (SELECT MIN(MaDat) FROM DatCho);
EXEC sp_DatCho @id, 1, '0911111111', N'Test', @t9, @t930, 1;

-- Quá sức chứa
SET @err = 0;
BEGIN TRY EXEC sp_DatCho NULL, 2, '0911111111', N'Test', @t9, @t10, 2; END TRY
BEGIN CATCH SET @err = ERROR_NUMBER(); IF @@TRANCOUNT > 0 ROLLBACK; END CATCH
IF @err <> 50004 THROW 51003, 'FAIL: suc chua', 1;

-- Check-in lịch ngày mai bị từ chối
SET @err = 0;
BEGIN TRY EXEC sp_CheckIn @MaNV = 1, @MaDat = @id; END TRY
BEGIN CATCH SET @err = ERROR_NUMBER(); IF @@TRANCOUNT > 0 ROLLBACK; END CATCH
IF @err <> 50010 THROW 51004, 'FAIL: check-in som', 1;

-- Chỗ đang có người thì không check-in lần hai
EXEC sp_CheckIn @MaNV = 1, @MaCho = 3;
SET @err = 0;
BEGIN TRY EXEC sp_CheckIn @MaNV = 1, @MaCho = 3; END TRY
BEGIN CATCH SET @err = ERROR_NUMBER(); IF @@TRANCOUNT > 0 ROLLBACK; END CATCH
IF @err <> 50006 THROW 51005, 'FAIL: check-in cho dang dung', 1;

-- Hủy hai lần
EXEC sp_HuyDat @id;
SET @err = 0;
BEGIN TRY EXEC sp_HuyDat @id; END TRY
BEGIN CATCH SET @err = ERROR_NUMBER(); END CATCH
IF @err <> 50008 THROW 51006, 'FAIL: huy hai lan', 1;

-- ===== upd1.1: check-out & thanh toán =====
-- phiên vừa mở ở chỗ 3 (20.000đ/giờ) tính tối thiểu 30 phút = 10.000đ
declare @mp int = (select maphien from phiensudung where macho = 3 and trangthai = 'DangDung');
declare @tong decimal(12,0) = (select tiencho + tienmon from dbo.fn_tinhtien(@mp, sysdatetime()));
if @tong <> 10000 throw 51007, 'FAIL: toi thieu 30 phut', 1;

-- số tiền đã đổi so với lúc xem thì bị từ chối
set @err = 0;
begin try exec sp_chothoadon @mp, 1, N'TienMat', 0, 999; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50013 throw 51008, 'FAIL: tong da doi', 1;

-- phân quyền: nhân viên (MaNV = 2) không được áp dụng giảm giá (> 0)
set @err = 0;
begin try exec sp_chothoadon @mp, 2, N'TienMat', 2000, 8000; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50015 throw 51021, 'FAIL: nhan vien khong duoc giam gia', 1;

-- thanh toán xong thì phiên đóng, chỗ trống lại
exec sp_chothoadon @mp, 1, N'TienMat', 0, @tong;
if exists (select 1 from phiensudung where maphien = @mp and trangthai = 'DangDung') throw 51009, 'FAIL: phien chua dong', 1;
if not exists (select 1 from hoadon where maphien = @mp and trangthai = 'DaTT' and tongtien = @tong) throw 51010, 'FAIL: hoa don chua chot', 1;

-- thanh toán lần hai bị từ chối
set @err = 0;
begin try exec sp_chothoadon @mp, 1, N'TienMat', 0, @tong; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50012 throw 51011, 'FAIL: thanh toan hai lan', 1;

-- khách 3 có gói 20 giờ còn 1,5 giờ, ngồi 2 giờ ở chỗ 4: trừ 1,5 giờ gói, trả tiền 30 phút = 10.000đ
exec sp_CheckIn @MaNV = 1, @MaCho = 4, @SDT = '0900000003';
declare @mp2 int = (select maphien from phiensudung where macho = 4 and trangthai = 'DangDung');
update phiensudung set giovao = dateadd(minute, -120, sysdatetime()) where maphien = @mp2;
declare @tong2 decimal(12,0) = (select tiencho + tienmon from dbo.fn_tinhtien(@mp2, sysdatetime()));
if @tong2 <> 10000 throw 51012, 'FAIL: tru goi gio', 1;
exec sp_chothoadon @mp2, 1, N'ChuyenKhoan', 0, @tong2;
if (select gioconlai from dangkygoi where makh = 3) <> 0 throw 51013, 'FAIL: gio con lai', 1;

-- ===== upd1.1: đặt chỗ đợt 1 =====
declare @now2 datetime2(0) = sysdatetime();

-- p5: cùng khách không giữ hai chỗ trùng giờ (khách 0911111111 đang có lịch chỗ 1 lúc 10:00–11:00 ngày mai)
set @err = 0;
begin try exec sp_DatCho NULL, 5, '0911111111', N'Test', @t10, @t11, 1; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50017 throw 51014, 'FAIL: khach dat trung gio', 1;

-- p5: đổi lịch không được đổi sang khách khác
declare @id2 int = (select MaDat from DatCho where MaCho = 1 and TrangThai = 'DaDat');
set @err = 0;
begin try exec sp_DatCho @id2, 1, '0922222222', N'Khach khac', @t10, @t11, 1; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50018 throw 51015, 'FAIL: doi lich doi khach', 1;

-- p6: đặt trước quá 14 ngày bị từ chối
declare @xa datetime2(0) = dateadd(day, 20, @t9);
declare @xakt datetime2(0) = dateadd(hour, 1, @xa);
set @err = 0;
begin try exec sp_DatCho NULL, 5, '0933333333', N'Xa', @xa, @xakt, 1; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50019 throw 51016, 'FAIL: dat qua xa', 1;

-- p1: lịch quá 15 phút giữ chỗ mà chưa check-in thì thành KhongDen
insert DatCho (MaCho, MaKH, GioBD, GioKT, SoNguoi) values (6, 1, dateadd(minute, -20, @now2), dateadd(minute, 40, @now2), 1);
declare @nd int = scope_identity();
exec sp_capnhatkhongden;
if (select TrangThai from DatCho where MaDat = @nd) <> 'KhongDen' throw 51017, 'FAIL: khong den', 1;

-- p2: chỗ đã đặt còn người ngồi → không check-in được, chuyển sang chỗ khác thì được
insert DatCho (MaCho, MaKH, GioBD, GioKT, SoNguoi) values (7, 1, dateadd(minute, 10, @now2), dateadd(minute, 70, @now2), 1);
declare @b7 int = scope_identity();
insert PhienSuDung (MaCho, MaNV) values (7, 1);
insert HoaDon (MaPhien) values (scope_identity());
set @err = 0;
begin try exec sp_CheckIn @MaNV = 1, @MaDat = @b7; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50006 throw 51018, 'FAIL: cho dat con nguoi', 1;
exec sp_CheckIn @MaNV = 1, @MaDat = @b7, @MaChoMoi = 8;
if not exists (select 1 from PhienSuDung where MaCho = 8 and MaDat = @b7 and TrangThai = 'DangDung') throw 51019, 'FAIL: chuyen cho', 1;
if (select MaCho from DatCho where MaDat = @b7) <> 8 throw 51020, 'FAIL: lich chua doi cho', 1;

PRINT 'ALL TESTS PASSED';
