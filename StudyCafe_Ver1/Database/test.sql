/* Kiểm tra quy tắc đặt chỗ / check-in. Chỉ chạy trên database tạm, bằng run-tests.ps1. */
USE StudyCafe;
GO
SET NOCOUNT ON;
IF DB_NAME() NOT LIKE '%[_]Test' THROW 51000, 'Chi chay tren database _Test', 1;
-- quán mở cả ngày để check-in trong test không phụ thuộc giờ chạy (sp_CheckIn từ chối ngoài giờ mở cửa)
update CaLam set GioBD = case MaCa when 1 then '00:00' else GioBD end, GioKT = case MaCa when 1 then '12:00' when 2 then '18:00' else '23:59:59' end;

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
declare @mp int = (select MaPhien from PhienSuDung where MaCho = 3 and TrangThai = 'DangDung');
declare @tong decimal(12,0) = (select TienCho + TienMon from dbo.fn_tinhtien(@mp, sysdatetime()));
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
if exists (select 1 from PhienSuDung where MaPhien = @mp and TrangThai = 'DangDung') throw 51009, 'FAIL: phien chua dong', 1;
if not exists (select 1 from HoaDon where MaPhien = @mp and TrangThai = 'DaTT' and TongTien = @tong) throw 51010, 'FAIL: hoa don chua chot', 1;

-- thanh toán lần hai bị từ chối
set @err = 0;
begin try exec sp_chothoadon @mp, 1, N'TienMat', 0, @tong; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50012 throw 51011, 'FAIL: thanh toan hai lan', 1;

-- khách 3 có gói 20 giờ còn 1,5 giờ, ngồi 2 giờ ở chỗ 4: trừ 1,5 giờ gói, trả tiền 30 phút = 10.000đ
exec sp_CheckIn @MaNV = 1, @MaCho = 4, @SDT = '0900000003';
declare @mp2 int = (select MaPhien from PhienSuDung where MaCho = 4 and TrangThai = 'DangDung');
update PhienSuDung set GioVao = dateadd(minute, -120, sysdatetime()) where MaPhien = @mp2;
declare @tong2 decimal(12,0) = (select TienCho + TienMon from dbo.fn_tinhtien(@mp2, sysdatetime()));
if @tong2 <> 10000 throw 51012, 'FAIL: tru goi gio', 1;
exec sp_chothoadon @mp2, 1, N'ChuyenKhoan', 0, @tong2;
if (select GioConLai from DangKyGoi where MaKH = 3) <> 0 throw 51013, 'FAIL: gio con lai', 1;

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

-- ===== upd1.2 – giai đoạn a =====
-- a3: có đủ 5 phòng, phòng mới đúng sức chứa và không bị thêm trùng
if (select count(*) from ChoNgoi where Loai = 'Phong') <> 5 throw 51022, 'FAIL: so phong', 1;
if not exists (select 1 from ChoNgoi where TenCho = N'Phòng 4' and SoNguoiToiDa = 2 and GiaGio = 50000) throw 51023, 'FAIL: phong 4', 1;
if not exists (select 1 from ChoNgoi where TenCho = N'Phòng 5' and SoNguoiToiDa = 8 and GiaGio = 140000) throw 51024, 'FAIL: phong 5', 1;

-- ===== upd1.2 – giai đoạn b =====
-- b1: đủ 9 loại món theo thực đơn mới, loại nào cũng có ít nhất 4 món đang bán; có cột ảnh
if (select count(*) from LoaiMon l
    where l.TenLoai in (N'Cà phê', N'Trà & Trà sữa', N'Nước giải khát', N'Nước tăng lực', N'Nước ép',
                        N'Sinh tố', N'Đồ uống khác', N'Đồ ăn nhanh', N'Đồ ăn nhẹ')
      and (select count(*) from Mon m where m.MaLoai = l.MaLoai and m.DangBan = 1) >= 4) <> 9
    throw 51025, 'FAIL: thuc don moi', 1;
if col_length('Mon', 'HinhAnh') is null throw 51026, 'FAIL: cot HinhAnh', 1;
if (select count(*) from Mon where HinhAnh is not null) <> 49 throw 51026, 'FAIL: anh mon', 1;

-- b3: đơn quầy. món 1 = 25.000đ, món 2 = 30.000đ
declare @json nvarchar(max) = N'[{"m":1,"sl":2,"gc":"ít đá"},{"m":2,"sl":1}]';
declare @phiencu int = (select count(*) from PhienSuDung where TrangThai = 'DangDung');
declare @q table (MaHD int, SoTheRung int, TongTien decimal(12,0));
insert @q exec sp_taodonquay 2, @json, N'TienMat', 80000;
insert @q exec sp_taodonquay 2, @json, N'The', 80000;
declare @hd1 int = (select min(MaHD) from @q), @hd2 int = (select max(MaHD) from @q);
if (select SoTheRung from @q where MaHD = @hd1) <> 1 or (select SoTheRung from @q where MaHD = @hd2) <> 2
    throw 51027, 'FAIL: cap the rung khong trung', 1;
if not exists (select 1 from HoaDon where MaHD = @hd1 and LoaiHD = 'Quay' and MaPhien is null and TrangThai = 'DaTT'
               and TongTien = 80000 and TrangThaiPhaChe = 'Cho' and MaNV = 2)
    throw 51028, 'FAIL: don quay chua thanh toan dung', 1;
if (select count(*) from ChiTietHoaDon where MaHD = @hd1) <> 2 throw 51029, 'FAIL: chi tiet don quay', 1;
-- đơn quầy không hiện trong Phiên đang mở (truy vấn giống Db.SessionsAsync)
if (select count(*) from PhienSuDung p join HoaDon h on h.MaPhien = p.MaPhien where p.TrangThai = 'DangDung') <> @phiencu
    throw 51030, 'FAIL: don quay lot vao phien dang mo', 1;

-- giá đổi so với lúc xem thì từ chối; đơn trống và bước pha chế nhảy cóc cũng bị từ chối
set @err = 0;
begin try exec sp_taodonquay 2, @json, N'TienMat', 1000; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50013 throw 51031, 'FAIL: don quay sai tong', 1;
set @err = 0;
begin try exec sp_taodonquay 2, N'[]', N'TienMat', 0; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50023 throw 51032, 'FAIL: don quay trong', 1;
set @err = 0;
begin try exec sp_doitrangthaipha @hd1, 'Xong'; end try
begin catch set @err = error_number(); end catch
if @err <> 50025 throw 51033, 'FAIL: pha che nhay coc', 1;

-- giao xong thì thẻ 1 được cấp lại cho đơn tiếp theo
exec sp_doitrangthaipha @hd1, 'DangLam';
exec sp_doitrangthaipha @hd1, 'Xong';
exec sp_doitrangthaipha @hd1, 'DaGiao';
delete @q;
insert @q exec sp_taodonquay 2, @json, N'TienMat', 80000;
if (select SoTheRung from @q) <> 1 throw 51034, 'FAIL: the rung khong duoc dung lai', 1;

-- hết 30 thẻ thì báo lỗi
declare @k int = (select count(*) from HoaDon where TrangThaiPhaChe in ('Cho', 'DangLam', 'Xong'));
while @k < 30
begin
    delete @q;
    insert @q exec sp_taodonquay 2, @json, N'TienMat', 80000;
    set @k += 1;
end
set @err = 0;
begin try exec sp_taodonquay 2, @json, N'TienMat', 80000; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50022 throw 51035, 'FAIL: het the rung', 1;

-- b4: giờ dự kiến về và gia hạn. cho quán mở tới 23:59:59 để test không phụ thuộc giờ chạy
update CaLam set GioKT = '23:59:59' where GioKT = (select max(GioKT) from CaLam);
declare @n4 datetime2(0) = sysdatetime();
declare @ra datetime2(0) = dateadd(minute, 5, @n4);

-- vãng lai chọn giờ về khi check-in; gia hạn đè lên lịch đặt kế tiếp của chỗ thì bị chặn
exec sp_CheckIn @MaNV = 1, @MaCho = 10, @GioDuKienRa = @ra;
declare @p10 int = (select MaPhien from PhienSuDung where MaCho = 10 and TrangThai = 'DangDung');
if (select GioDuKienRa from PhienSuDung where MaPhien = @p10) <> @ra throw 51036, 'FAIL: gio du kien ve vang lai', 1;
insert DatCho (MaCho, MaKH, GioBD, GioKT, SoNguoi) values (10, 2, dateadd(minute, 20, @n4), dateadd(minute, 80, @n4), 1);
set @err = 0;
begin try exec sp_giahan @p10, 30; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50021 throw 51037, 'FAIL: gia han de len lich ke tiep', 1;
if (select GioDuKienRa from PhienSuDung where MaPhien = @p10) <> @ra throw 51038, 'FAIL: gia han loi van ghi', 1;

-- 51086 (Lỗi 10): vãng lai hẹn về muộn hơn lịch kế tiếp bị chặn và báo đúng giờ phải trả chỗ; về đúng giờ đó hoặc chưa rõ thì được
declare @ke13 datetime2(0) = dateadd(minute, 60, @n4), @tre13 datetime2(0) = dateadd(minute, 61, @n4), @loinhan nvarchar(200);
insert DatCho (MaCho, MaKH, GioBD, GioKT, SoNguoi) values
 (13, 2, @ke13, dateadd(minute, 120, @n4), 1), (14, 2, @ke13, dateadd(minute, 120, @n4), 1);
set @err = 0;
begin try exec sp_CheckIn @MaNV = 1, @MaCho = 13, @GioDuKienRa = @tre13; end try
begin catch select @err = error_number(), @loinhan = error_message(); if @@trancount > 0 rollback; end catch
if @err <> 50042 or @loinhan <> convert(nvarchar(5), @ke13, 108) throw 51086, 'FAIL: vang lai lan lich ke tiep', 1;
exec sp_CheckIn @MaNV = 1, @MaCho = 13, @GioDuKienRa = @ke13;
exec sp_CheckIn @MaNV = 1, @MaCho = 14;

-- phiên từ lịch đặt: giờ về = giờ kết thúc lịch; gia hạn dời luôn giờ kết thúc lịch
insert DatCho (MaCho, MaKH, GioBD, GioKT, SoNguoi) values (12, 4, dateadd(minute, -5, @n4), dateadd(minute, 25, @n4), 1);
declare @b12 int = scope_identity();
exec sp_CheckIn @MaNV = 1, @MaDat = @b12;
declare @p12 int = (select MaPhien from PhienSuDung where MaCho = 12 and TrangThai = 'DangDung');
if (select GioDuKienRa from PhienSuDung where MaPhien = @p12) <> dateadd(minute, 25, @n4) throw 51039, 'FAIL: gio ve tu lich dat', 1;
exec sp_giahan @p12, 30;
if (select GioKT from DatCho where MaDat = @b12) <> dateadd(minute, 55, @n4) throw 51040, 'FAIL: gia han khong doi lich', 1;

-- khách đã quá giờ về: gia hạn tính từ bây giờ, không tính từ giờ về cũ
exec sp_CheckIn @MaNV = 1, @MaCho = 27, @SDT = N'', @HoTen = N'';
declare @p27 int = (select MaPhien from PhienSuDung where MaCho = 27 and TrangThai = 'DangDung');
update PhienSuDung set GioDuKienRa = dateadd(minute, -40, sysdatetime()) where MaPhien = @p27;
exec sp_giahan @p27, 30;
if datediff(minute, sysdatetime(), (select GioDuKienRa from PhienSuDung where MaPhien = @p27)) < 29
    throw 51042, 'FAIL: gia han khi qua gio phai tinh tu bay gio', 1;

-- quá giờ đóng cửa thì bị chặn
update CaLam set GioKT = cast(dateadd(minute, 60, @n4) as time(0)); -- mọi ca đóng sau 60 phút nữa
set @err = 0;
begin try exec sp_giahan @p12, 60; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50020 and cast(dateadd(minute, 60, @n4) as date) = cast(@n4 as date) throw 51041, 'FAIL: gia han qua gio dong cua', 1;
-- mở lại cả ngày cho các test sau
update CaLam set GioBD = case MaCa when 1 then '00:00' else GioBD end, GioKT = case MaCa when 1 then '12:00' when 2 then '18:00' else '23:59:59' end;

-- ===== upd1.2 – giai đoạn c =====
-- c1: PIN dùng thử đã có; sai 5 lần liên tiếp thì khóa, lúc khóa PIN đúng cũng bị từ chối
if exists (select 1 from NhanVien where TenDangNhap in ('chuquan', 'nhanvien') and PinHash is null)
    throw 51043, 'FAIL: PIN dung thu', 1;
declare @sai table (n int);
declare @i int = 0;
while @i < 5 begin insert @sai exec sp_ghinhanpin 2, 0; set @i += 1; end
if (select max(n) from @sai) <> 5 or (select KhoaPinDen from NhanVien where MaNV = 2) is null
    throw 51044, 'FAIL: sai 5 lan phai khoa', 1;
set @err = 0;
begin try exec sp_ghinhanpin 2, 1; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50027 throw 51045, 'FAIL: dang khoa van nhan PIN', 1;
update NhanVien set KhoaPinDen = null where MaNV = 2;

-- c1: mật khẩu cũng vậy: sai 5 lần liên tiếp thì khóa, lúc khóa mật khẩu đúng cũng bị từ chối, hết khóa thì vào được
delete @sai;
set @i = 0;
while @i < 4 begin insert @sai exec sp_ghinhanmatkhau 2, 0; set @i += 1; end
insert @sai exec sp_ghinhanmatkhau 2, 1; -- đúng ở lần 5: đếm lại từ đầu
if (select SoLanSaiMK from NhanVien where MaNV = 2) <> 0 or (select KhoaMKDen from NhanVien where MaNV = 2) is not null
    throw 51101, 'FAIL: dung mat khau phai xoa so lan sai', 1;
set @i = 0;
while @i < 5 begin insert @sai exec sp_ghinhanmatkhau 2, 0; set @i += 1; end
if (select KhoaMKDen from NhanVien where MaNV = 2) is null throw 51102, 'FAIL: sai mat khau 5 lan phai khoa', 1;
set @err = 0;
begin try exec sp_ghinhanmatkhau 2, 1; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50039 throw 51103, 'FAIL: dang khoa van nhan mat khau', 1;
-- sửa thông tin không đổi mật khẩu thì vẫn khóa, quản lý đặt mật khẩu mới thì mở khóa
declare @tennv nvarchar(100), @tk varchar(50), @bam varchar(200);
select @tennv = HoTen, @tk = TenDangNhap, @bam = MatKhauHash from NhanVien where MaNV = 2;
exec sp_luunhanvien 1, 2, @tennv, null, @tk, null, 2, 1;
if (select KhoaMKDen from NhanVien where MaNV = 2) is null throw 51105, 'FAIL: sua thong tin khong duoc mo khoa', 1;
exec sp_luunhanvien 1, 2, @tennv, null, @tk, @bam, 2, 1;
if (select KhoaMKDen from NhanVien where MaNV = 2) is not null throw 51106, 'FAIL: dat mat khau moi phai mo khoa', 1;
update NhanVien set KhoaMKDen = dateadd(second, -1, sysdatetime()) where MaNV = 2;
exec sp_ghinhanmatkhau 2, 1;
if (select KhoaMKDen from NhanVien where MaNV = 2) is not null throw 51104, 'FAIL: het khoa phai vao duoc', 1;

-- c2: vào ca hai lần bị chặn, tan ca khi chưa vào ca bị chặn
exec sp_vaoca 2;
set @err = 0;
begin try exec sp_vaoca 2; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50028 throw 51046, 'FAIL: vao ca hai lan', 1;
exec sp_tanca 2;
set @err = 0;
begin try exec sp_tanca 2; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50029 or (select count(*) from ChamCong where MaNV = 2 and GioRa is not null) <> 1
    throw 51047, 'FAIL: tan ca', 1;

-- c3 + c4: trùng số điện thoại; nhân viên gọi thủ tục chủ quán bị chặn; chủ quán không tự ngừng mình
set @err = 0;
begin try exec sp_themkhach '0900000001', N'Trùng'; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50030 throw 51048, 'FAIL: trung so dien thoai', 1;
set @err = 0;
begin try exec sp_luumon @MaNVChu = 2, @MaLoai = 1, @TenMon = N'Lén', @DonGia = 1000, @DangBan = 1; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50026 or exists (select 1 from Mon where TenMon = N'Lén') throw 51049, 'FAIL: nhan vien sua thuc don', 1;
set @err = 0;
begin try exec sp_luunhanvien @MaNVChu = 1, @MaNV = 1, @HoTen = N'Minh', @TenDangNhap = 'chuquan', @MaVaiTro = 1, @TrangThai = 0; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50032 throw 51050, 'FAIL: tu ngung tai khoan', 1;

-- c5: bán gói 20 giờ (60 ngày, 350.000đ) → đăng ký + hóa đơn loại Goi
declare @bg table (MaDK int, MaHD int);
insert @bg exec sp_bangoi 2, '0900000001', N'', 1, N'ChuyenKhoan', 350000;
if not exists (select 1 from DangKyGoi dk join @bg b on b.MaDK = dk.MaDK
               where dk.MaKH = 1 and dk.GioConLai = 20 and dk.NgayBD = cast(sysdatetime() as date)
                 and dk.NgayHetHan = dateadd(day, 60, cast(sysdatetime() as date)) and dk.MaHD = b.MaHD)
   or not exists (select 1 from HoaDon h join @bg b on b.MaHD = h.MaHD
                  where h.LoaiHD = 'Goi' and h.TongTien = 350000 and h.TrangThai = 'DaTT' and h.MaNV = 2)
    throw 51051, 'FAIL: ban goi', 1;
set @err = 0;
begin try exec sp_bangoi 2, '0900000001', N'', 1, N'TienMat', 300000; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50013 throw 51052, 'FAIL: ban goi sai gia', 1;

-- c5: khuyến mãi. phiên vãng lai chỗ 25: tiền chỗ 10.000đ (30 phút đầu), tiền món 100.000đ
update KhuyenMai set DangBat = 0;
declare @hom date = cast(sysdatetime() as date);
declare @ngoaigio time(0) = case when cast(sysdatetime() as time) < '12:00' then '13:00' else '01:00' end;
insert KhuyenMai (TenKM, LoaiGiam, GiaTri, ApDung, ChiThanhVien, GioBD, GioKT, NgayBD, NgayKT, DonToiThieu, DangBat) values
 (N'T 10% tổng',       'PhanTram', 10,    'TongHD', 0, null, null, @hom, @hom, 0, 1),                      -- 11.000
 (N'T 15k món',        'SoTien',   15000, 'Mon',    0, null, null, @hom, @hom, 0, 1),                      -- 15.000 ← lớn nhất
 (N'T 50% ngoài giờ',  'PhanTram', 50,    'Mon',    0, @ngoaigio, dateadd(hour, 1, @ngoaigio), @hom, @hom, 0, 1),
 (N'T 30k đơn 200k',   'SoTien',   30000, 'TongHD', 0, null, null, @hom, @hom, 200000, 1),
 (N'T 40k thành viên', 'SoTien',   40000, 'TongHD', 1, null, null, @hom, @hom, 0, 1),
 (N'T 90k đã tắt',     'SoTien',   90000, 'TongHD', 0, null, null, @hom, @hom, 0, 0);
declare @km15 int = (select MaKM from KhuyenMai where TenKM = N'T 15k món');
exec sp_CheckIn @MaNV = 1, @MaCho = 25, @SDT = N'', @HoTen = N'';
declare @p25 int = (select MaPhien from PhienSuDung where MaCho = 25 and TrangThai = 'DangDung');
insert ChiTietHoaDon (MaHD, MaMon, SoLuong, DonGia) select MaHD, 1, 4, 25000 from HoaDon where MaPhien = @p25;
declare @xem table (MaPhien int, MaHD int, TenCho nvarchar(50), HoTen nvarchar(100), GioVao datetime2(0), luc datetime2(0),
                    phutngoi int, phuttinh int, GiaGio decimal(12,0), TienCho decimal(12,0), TienMon decimal(12,0),
                    MaDK int, TenGoi nvarchar(100), giocon decimal(6,1), giotrugoi decimal(6,1),
                    MaKM int, TenKM nvarchar(100), TienKM decimal(12,0));
insert @xem exec sp_xemhoadon @p25;
if (select TienCho + TienMon from @xem) <> 110000 throw 51053, 'FAIL: tam tinh phien khuyen mai', 1;
-- chọn đúng một khuyến mãi lớn nhất (không cộng 11.000 + 15.000, bỏ qua ngoài giờ / chưa đủ đơn / chỉ thành viên / đã tắt)
if (select MaKM from @xem) <> @km15 or (select TienKM from @xem) <> 15000 throw 51054, 'FAIL: chon khuyen mai lon nhat', 1;
-- giảm tay đã bỏ: quản lý gửi @giamgia > 0 cũng bị từ chối
set @err = 0;
begin try exec sp_chothoadon @p25, 1, N'TienMat', 5000, 90000; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50015 throw 51076, 'FAIL: van giam tay duoc', 1;
-- chốt: khuyến mãi 15.000 → 95.000đ, khớp số đã xem
exec sp_chothoadon @p25, 1, N'TienMat', 0, 95000;
if not exists (select 1 from HoaDon where MaPhien = @p25 and MaKM = @km15 and TienKM = 15000 and GiamGia = 15000 and TongTien = 95000)
    throw 51055, 'FAIL: chot hoa don co khuyen mai', 1;
-- khuyến mãi ngoài khung giờ: bật riêng nó thì cũng không áp dụng
update KhuyenMai set DangBat = 0 where TenKM <> N'T 50% ngoài giờ';
exec sp_CheckIn @MaNV = 1, @MaCho = 26, @SDT = N'', @HoTen = N'';
declare @p26 int = (select MaPhien from PhienSuDung where MaCho = 26 and TrangThai = 'DangDung');
insert ChiTietHoaDon (MaHD, MaMon, SoLuong, DonGia) select MaHD, 1, 4, 25000 from HoaDon where MaPhien = @p26;
delete @xem;
insert @xem exec sp_xemhoadon @p26;
if (select TienKM from @xem) <> 0 or (select MaKM from @xem) is not null throw 51056, 'FAIL: khuyen mai ngoai gio van ap dung', 1;
update KhuyenMai set DangBat = 0;


-- ===== khu quản lý, tầng 2: khóa hành vi đang có của thủ tục chưa có test =====
declare @ngayca date = cast(sysdatetime() as date);
exec sp_phanca 1, 2, 1, @ngayca, 1;
if not exists (select 1 from PhanCa where MaNV = 2 and MaCa = 1 and Ngay = @ngayca) throw 51070, 'FAIL: phan ca', 1;
set @err = 0;
begin try exec sp_phanca 2, 2, 2, @ngayca, 1; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50026 or exists (select 1 from PhanCa where MaNV = 2 and MaCa = 2 and Ngay = @ngayca)
    throw 51071, 'FAIL: nhan vien phan ca', 1;
exec sp_datpin 1, 2, 'hash-moi';
if (select PinHash from NhanVien where MaNV = 2) <> 'hash-moi' throw 51072, 'FAIL: dat pin', 1;
set @err = 0;
begin try exec sp_datpin 2, 1, 'hash-len'; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50026 or (select PinHash from NhanVien where MaNV = 1) = 'hash-len' throw 51073, 'FAIL: nhan vien dat pin', 1;
exec sp_luukhuyenmai @MaNVChu = 1, @TenKM = N'T khóa', @LoaiGiam = 'SoTien', @GiaTri = 1000, @ApDung = 'Mon',
     @ChiThanhVien = 0, @NgayBD = @ngayca, @NgayKT = @ngayca, @DangBat = 0;
if not exists (select 1 from KhuyenMai where TenKM = N'T khóa') throw 51074, 'FAIL: luu khuyen mai', 1;
set @err = 0;
begin try exec sp_luukhuyenmai @MaNVChu = 2, @TenKM = N'T lấn', @LoaiGiam = 'SoTien', @GiaTri = 1000, @ApDung = 'Mon',
     @ChiThanhVien = 0, @NgayBD = @ngayca, @NgayKT = @ngayca, @DangBat = 0; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50026 or exists (select 1 from KhuyenMai where TenKM = N'T lấn') throw 51075, 'FAIL: nhan vien luu khuyen mai', 1;

-- ===== khu quản lý, Task 4: voucher =====
update HoaDon set TrangThaiPhaChe = 'DaGiao' where TrangThaiPhaChe in ('Cho', 'DangLam', 'Xong'); -- trả thẻ rung cho các test sau
declare @homqua date = dateadd(day, -1, @hom);
declare @lo table (MaLo int);
insert @lo exec sp_taophieu 1, N'T 20k', 'SoTien', 20000, @hom, @hom, N'["T20KAAAA","T20KBBBB"]';
declare @lo20 int = (select MaLo from @lo);
delete @lo;
insert @lo exec sp_taophieu 1, N'T 50k', 'SoTien', 50000, @hom, @hom, N'["T50KAAAA"]';
insert @lo exec sp_taophieu 1, N'T 10%', 'PhanTram', 10, @hom, @hom, N'["T10PAAAA"]';
insert @lo exec sp_taophieu 1, N'T hết hạn', 'SoTien', 5000, @homqua, @homqua, N'["THETHAN1"]';

-- 51057: mã 20.000đ trên hóa đơn tại chỗ, xem trước rồi chốt
exec sp_CheckIn @MaNV = 1, @MaCho = 29, @SDT = N'', @HoTen = N'';
declare @v27 int = (select MaPhien from PhienSuDung where MaCho = 29 and TrangThai = 'DangDung');
insert ChiTietHoaDon (MaHD, MaMon, SoLuong, DonGia) select MaHD, 1, 4, 25000 from HoaDon where MaPhien = @v27;
declare @t27 decimal(12,0) = (select TienCho from dbo.fn_tinhtien(@v27, sysdatetime())) + 100000;
declare @xp table (MaLo int, TenLo nvarchar(100), TienGiam decimal(12,0));
insert @xp exec sp_xemphieu 'T20KAAAA', @t27;
if isnull((select TienGiam from @xp), 0) <> 20000 throw 51057, 'FAIL: xem truoc voucher', 1;
declare @con27 decimal(12,0) = @t27 - 20000;
exec sp_chothoadon @v27, 1, N'TienMat', 0, @con27, 'T20KAAAA';
if not exists (select 1 from HoaDon h join Phieu p on p.MaHD = h.MaHD
               where p.Ma = 'T20KAAAA' and p.NgayDung is not null and h.MaPhien = @v27
                 and h.GiamGia = 20000 and h.TongTien = @con27 and h.TrangThai = 'DaTT')
    throw 51057, 'FAIL: chot voi voucher', 1;

-- 51058: dùng lại mã (tại chỗ và mang đi), không sinh hóa đơn nào
declare @json63 nvarchar(max) = N'[{"m":1,"sl":2},{"m":2,"sl":1}]';
declare @sohd int = (select count(*) from HoaDon);
set @err = 0;
begin try exec sp_taodonquay 2, @json63, N'TienMat', 60000, 'T20KAAAA'; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50035 or (select count(*) from HoaDon) <> @sohd throw 51058, 'FAIL: dung lai ma', 1;

-- 51059: mã không tồn tại
set @err = 0;
begin try exec sp_taodonquay 2, @json63, N'TienMat', 80000, 'KHONGCO1'; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50034 throw 51059, 'FAIL: ma khong ton tai', 1;

-- 51060: hết hạn; đợt đã tắt
set @err = 0;
begin try exec sp_taodonquay 2, @json63, N'TienMat', 75000, 'THETHAN1'; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50036 throw 51060, 'FAIL: ma het han', 1;
exec sp_batlophieu 1, @lo20, 0;
set @err = 0;
begin try exec sp_taodonquay 2, @json63, N'TienMat', 60000, 'T20KBBBB'; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50036 throw 51060, 'FAIL: dot da tat', 1;
exec sp_batlophieu 1, @lo20, 1;

-- 51062: tổng đã đổi → từ chối, mã vẫn chưa dùng
set @err = 0;
begin try exec sp_taodonquay 2, @json63, N'TienMat', 1000, 'T20KBBBB'; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50013 or exists (select 1 from Phieu where Ma = 'T20KBBBB' and MaHD is not null) throw 51062, 'FAIL: ma bi gach khi tu choi', 1;

-- 51061: đang có khuyến mãi tự động mà gửi mã → chỉ trừ voucher
update KhuyenMai set DangBat = 1 where TenKM = N'T 15k món';
exec sp_CheckIn @MaNV = 1, @MaCho = 30, @SDT = N'', @HoTen = N'';
declare @v28 int = (select MaPhien from PhienSuDung where MaCho = 30 and TrangThai = 'DangDung');
insert ChiTietHoaDon (MaHD, MaMon, SoLuong, DonGia) select MaHD, 1, 4, 25000 from HoaDon where MaPhien = @v28;
declare @con28 decimal(12,0) = (select TienCho from dbo.fn_tinhtien(@v28, sysdatetime())) + 100000 - 20000;
exec sp_chothoadon @v28, 1, N'TienMat', 0, @con28, 'T20KBBBB';
if not exists (select 1 from HoaDon where MaPhien = @v28 and MaKM is null and TienKM = 0 and GiamGia = 20000 and TongTien = @con28)
    throw 51061, 'FAIL: cong don khuyen mai va voucher', 1;
update KhuyenMai set DangBat = 0;

-- 51063: đơn mang đi có mã 10%: tiền món giữ giá gốc, tổng đã giảm
declare @q63 table (MaHD int, SoTheRung int, TongTien decimal(12,0));
insert @q63 exec sp_taodonquay 2, @json63, N'TienMat', 72000, 'T10PAAAA';
if not exists (select 1 from HoaDon h join @q63 q on q.MaHD = h.MaHD join Phieu p on p.MaHD = h.MaHD
               where p.Ma = 'T10PAAAA' and h.TienMon = 80000 and h.GiamGia = 8000 and h.TongTien = 72000 and q.TongTien = 72000)
    throw 51063, 'FAIL: don mang di co voucher', 1;

-- 51064: mã lớn hơn hóa đơn → trả 0đ, phần dư mất
delete @q63;
insert @q63 exec sp_taodonquay 2, N'[{"m":1,"sl":1}]', N'TienMat', 0, 'T50KAAAA';
if not exists (select 1 from HoaDon h join @q63 q on q.MaHD = h.MaHD where h.GiamGia = 25000 and h.TongTien = 0)
    throw 51064, 'FAIL: voucher lon hon hoa don', 1;

-- 51065: nhân viên không tạo / tắt được voucher
set @err = 0;
begin try exec sp_taophieu 2, N'T lén', 'SoTien', 1000, @hom, @hom, N'["LENLEN22"]'; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50026 or exists (select 1 from Phieu where Ma = 'LENLEN22') throw 51065, 'FAIL: nhan vien tao voucher', 1;
set @err = 0;
begin try exec sp_batlophieu 2, @lo20, 0; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50026 throw 51065, 'FAIL: nhan vien tat voucher', 1;

-- 51077: dữ liệu sai (quá 100%, mã trùng, không có mã, quá 200 mã)
declare @nhieu nvarchar(max) = (select N'[' + string_agg(cast(N'"Z' + right('000000' + cast(n as varchar(6)), 7) + N'"' as nvarchar(max)), N',') + N']'
                                from (select top 201 row_number() over (order by (select null)) as n from sys.all_objects) x);
declare @dlsai table (stt int identity, loai varchar(10), giatri decimal(12,0), ma nvarchar(max));
insert @dlsai (loai, giatri, ma) values ('PhanTram', 101, N'["SAISAI22"]'), ('SoTien', 1000, N'["TRUNG222","TRUNG222"]'),
    ('SoTien', 1000, N'[]'), ('SoTien', 1000, @nhieu);
declare @vi int = 1, @loaisai varchar(10), @gtsai decimal(12,0), @masai nvarchar(max);
while @vi <= 4
begin
    select @loaisai = loai, @gtsai = giatri, @masai = ma from @dlsai where stt = @vi;
    set @err = 0;
    begin try exec sp_taophieu 1, N'T sai', @loaisai, @gtsai, @hom, @hom, @masai; end try
    begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
    if @err <> 50033 throw 51077, 'FAIL: nhan du lieu voucher sai', 1;
    set @vi += 1;
end

-- ===== khu quản lý, Task 8: đối chiếu ca (ca 1 07–12, ca 2 12–18, ca 3 18–23) =====
update CaLam set GioBD = case MaCa when 1 then '07:00' else GioBD end, GioKT = case MaCa when 1 then '12:00' when 2 then '18:00' else '23:00' end;
declare @ngaycu datetime2(0) = cast(dateadd(day, -30, @hom) as datetime2(0));
declare @ngay1 date = cast(@ngaycu as date);
exec sp_phanca 1, 2, 1, @ngay1, 1;
exec sp_phanca 1, 2, 2, @ngay1, 1;
insert HoaDon (MaPhien, LoaiHD, TienMon, TongTien, HinhThucTT, NgayLap, TrangThai, MaNV) values
 (null, 'Quay', 10000, 10000, N'TienMat', dateadd(hour, 6, @ngaycu), 'DaTT', 2),   -- trước ca đầu → ca sáng
 (null, 'Quay', 20000, 20000, N'TienMat', dateadd(hour, 8, @ngaycu), 'DaTT', 2),
 (null, 'Quay', 30000, 30000, N'The',     dateadd(hour, 14, @ngaycu), 'DaTT', 2),  -- ca chiều
 (null, 'Quay', 40000, 40000, N'TienMat', dateadd(hour, 22, @ngaycu), 'DaTT', 2),  -- sau giờ ca chiều, không có ca tối → ca chiều
 (null, 'Quay', 50000, 50000, N'TienMat', dateadd(hour, 9, @ngaycu), 'DaTT', 1);   -- người không được phân ca
if (select sum(TongTien) from dbo.fn_donca(@ngay1) where MaNV = 2 and MaCa = 1) <> 30000
   or (select sum(TongTien) from dbo.fn_donca(@ngay1) where MaNV = 2 and MaCa = 2) <> 70000
   or (select count(*) from dbo.fn_donca(@ngay1)) <> 5
    throw 51066, 'FAIL: xep don vao ca', 1;
if (select count(*) from dbo.fn_donca(@ngay1) where MaNV = 1 and MaCa is null and TongTien = 50000) <> 1
    throw 51067, 'FAIL: don khong co ca bi mat', 1;

declare @ngay2 date = dateadd(day, 1, @ngay1);
exec sp_phanca 1, 2, 1, @ngay2, 1;
insert HoaDon (MaPhien, LoaiHD, TienMon, TongTien, HinhThucTT, NgayLap, TrangThai, MaNV) values
 (null, 'Quay', 100000, 100000, N'TienMat',     dateadd(hour, 32, @ngaycu), 'DaTT', 2),
 (null, 'Quay', 50000,  50000,  N'ChuyenKhoan', dateadd(hour, 33, @ngaycu), 'DaTT', 2);
exec sp_doichieuca 1, 2, @ngay2, 1, 200000, 280000;
if not exists (select 1 from DoiChieuCa where MaNV = 2 and Ngay = @ngay2 and MaCa = 1
               and TienDauCa = 200000 and TienThu = 100000 and TienDem = 280000 and MaNVQL = 1)
    throw 51068, 'FAIL: chot ca', 1;
exec sp_doichieuca 1, 2, @ngay2, 1, 200000, 300000; -- chốt lại thì ghi đè
if (select count(*) from DoiChieuCa where MaNV = 2 and Ngay = @ngay2) <> 1
   or (select TienDem from DoiChieuCa where MaNV = 2 and Ngay = @ngay2) <> 300000
    throw 51068, 'FAIL: chot lai', 1;

set @err = 0;
begin try exec sp_doichieuca 2, 2, @ngay2, 1, 0, 0; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50026 throw 51069, 'FAIL: nhan vien chot ca', 1;
set @err = 0;
begin try exec sp_doichieuca 1, 2, @ngay2, 1, -1, 0; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50033 throw 51069, 'FAIL: so am', 1;
set @err = 0;
begin try exec sp_doichieuca 1, 2, @ngay2, 3, 0, 0; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50033 throw 51069, 'FAIL: chot ca khong duoc phan', 1;

update CaLam set GioBD = case MaCa when 1 then '00:00' else GioBD end, GioKT = case MaCa when 1 then '12:00' when 2 then '18:00' else '23:59:59' end;
-- ===== sửa sau đợt test 22/12 =====
-- 51078: đơn quầy 0đ kèm mã → mã không bị gạch
insert @lo exec sp_taophieu 1, N'T giữ mã', 'SoTien', 20000, @hom, @hom, N'["GIUMA001","GIUMA002"]';
declare @gia1 decimal(12,0) = (select DonGia from Mon where MaMon = 1);
update Mon set DonGia = 0 where MaMon = 1;
delete @q63;
insert @q63 exec sp_taodonquay 2, N'[{"m":1,"sl":1}]', N'TienMat', 0, 'GIUMA001';
update Mon set DonGia = @gia1 where MaMon = 1;
if (select MaHD from Phieu where Ma = 'GIUMA001') is not null
   or (select GiamGia from HoaDon where MaHD = (select MaHD from @q63)) <> 0
    throw 51078, 'FAIL: don quay 0d gach ma', 1;

-- 51079: hóa đơn tại chỗ 0đ kèm mã → mã không bị gạch
declare @gia29 decimal(12,0) = (select GiaGio from ChoNgoi where MaCho = 29);
update ChoNgoi set GiaGio = 0 where MaCho = 29;
exec sp_CheckIn @MaNV = 1, @MaCho = 29, @SDT = N'', @HoTen = N'';
declare @p79 int = (select MaPhien from PhienSuDung where MaCho = 29 and TrangThai = 'DangDung');
exec sp_chothoadon @p79, 1, N'TienMat', 0, 0, 'GIUMA002';
update ChoNgoi set GiaGio = @gia29 where MaCho = 29;
if (select MaHD from Phieu where Ma = 'GIUMA002') is not null
   or (select TongTien from HoaDon where MaPhien = @p79) <> 0
    throw 51079, 'FAIL: hoa don 0d gach ma', 1;

-- 51080: ngày đã chốt tiền thì không đổi phân ca được, gọi lại đúng như đang có thì không lỗi
set @err = 0;
begin try exec sp_phanca 1, 2, 2, @ngay2, 1; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50037 throw 51080, 'FAIL: them ca vao ngay da chot', 1;
set @err = 0;
begin try exec sp_phanca 1, 2, 1, @ngay2, 0; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50037 or not exists (select 1 from PhanCa where MaNV = 2 and MaCa = 1 and Ngay = @ngay2)
    throw 51080, 'FAIL: bo ca da chot', 1;
exec sp_phanca 1, 2, 1, @ngay2, 1;
exec sp_phanca 1, 2, 2, @ngay2, 0;
declare @khac date = dateadd(day, 10, @ngay2);
exec sp_phanca 1, 2, 2, @khac, 1;
exec sp_phanca 1, 2, 2, @khac, 0;
exec sp_doichieuca 1, 2, @ngay2, 1, 200000, 310000; -- chốt lại vẫn được
if (select TienDem from DoiChieuCa where MaNV = 2 and Ngay = @ngay2 and MaCa = 1) <> 310000
    throw 51080, 'FAIL: chot lai sau khi khoa', 1;

-- 51081: đơn chưa phân ca chốt được bằng ca 0, kể cả người đã nghỉ
declare @ngay3 date = dateadd(day, 20, @ngay1), @ngay4 date = dateadd(day, 21, @ngay1);
insert HoaDon (MaPhien, LoaiHD, TienMon, TongTien, HinhThucTT, NgayLap, TrangThai, MaNV) values
 (null, 'Quay', 40000, 40000, N'TienMat', dateadd(hour, 9, cast(@ngay3 as datetime2(0))), 'DaTT', 2),
 (null, 'Quay', 40000, 40000, N'TienMat', dateadd(hour, 9, cast(@ngay4 as datetime2(0))), 'DaTT', 2);
exec sp_doichieuca 1, 2, @ngay3, 0, 100000, 140000;
if not exists (select 1 from DoiChieuCa where MaNV = 2 and Ngay = @ngay3 and MaCa = 0 and TienThu = 40000 and TienDem = 140000)
    throw 51081, 'FAIL: chot dong chua phan ca', 1;
set @err = 0;
begin try exec sp_phanca 1, 2, 1, @ngay3, 1; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50037 throw 51081, 'FAIL: phan ca sau khi chot dong chua phan ca', 1;
set @err = 0;
begin try exec sp_doichieuca 1, 1, @ngay3, 0, 0, 0; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50033 throw 51081, 'FAIL: chot dong khong co don', 1;
set @err = 0;
begin try exec sp_doichieuca 1, 2, @ngay2, 0, 0, 0; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50033 throw 51081, 'FAIL: chot ca 0 khi da phan ca', 1;
update NhanVien set TrangThai = 0 where MaNV = 2;
exec sp_doichieuca 1, 2, @ngay4, 0, 0, 40000;
update NhanVien set TrangThai = 1 where MaNV = 2;
if not exists (select 1 from DoiChieuCa where MaNV = 2 and Ngay = @ngay4 and MaCa = 0)
    throw 51081, 'FAIL: nguoi da nghi', 1;

-- 51082: số phải thu trên màn hình đã cũ (máy khác vừa đổi ca, vừa bán thêm) thì không chốt
declare @ngay5 date = dateadd(day, 22, @ngay1);
insert HoaDon (MaPhien, LoaiHD, TienMon, TongTien, HinhThucTT, NgayLap, TrangThai, MaNV) values
 (null, 'Quay', 70000, 70000, N'TienMat', dateadd(hour, 9, cast(@ngay5 as datetime2(0))), 'DaTT', 2);
exec sp_phanca 1, 2, 1, @ngay5, 1;
set @err = 0;
begin try exec sp_doichieuca 1, 2, @ngay5, 1, 0, 70000, 50000; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50038 or exists (select 1 from DoiChieuCa where MaNV = 2 and Ngay = @ngay5)
    throw 51082, 'FAIL: chot voi so tien cu', 1;
exec sp_doichieuca 1, 2, @ngay5, 1, 0, 70000, 70000;
if not exists (select 1 from DoiChieuCa where MaNV = 2 and Ngay = @ngay5 and TienThu = 70000)
    throw 51082, 'FAIL: chot voi so tien dung', 1;

-- 51083 (Lỗi 2): đặt chỗ chồng lên khách đang ngồi có GioDuKienRa xa hơn 30 phút phải bị chặn (50006); đặt sau GioDuKienRa thì được
declare @ngayMai date = dateadd(day, 1, cast(sysdatetime() as date));
declare @raMai datetime2(0) = dateadd(hour, 10, cast(@ngayMai as datetime2(0)));
exec sp_CheckIn @MaNV = 1, @MaCho = 24, @SDT = N'', @HoTen = N'', @GioDuKienRa = @raMai;
declare @bChong datetime2(0) = dateadd(hour, 9, cast(@ngayMai as datetime2(0)));
declare @eChong datetime2(0) = dateadd(minute, 30, @bChong);
set @err = 0;
begin try exec sp_DatCho @MaCho = 24, @SDT = '0900000091', @HoTen = N'Test Loi 2', @GioBD = @bChong, @GioKT = @eChong, @SoNguoi = 1; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50006 throw 51083, 'FAIL: dat chong len GioDuKienRa', 1;
declare @eSau datetime2(0) = dateadd(hour, 11, cast(@ngayMai as datetime2(0)));
exec sp_DatCho @MaCho = 24, @SDT = '0900000091', @HoTen = N'Test Loi 2', @GioBD = @raMai, @GioKT = @eSau, @SoNguoi = 1;

-- 51084 (Lỗi 9): sp_DatCho từ chối lịch ngoài giờ mở cửa CaLam (50040)
update CaLam set GioBD = case MaCa when 1 then '07:00' else GioBD end, GioKT = case MaCa when 1 then '12:00' when 2 then '18:00' else '23:00' end;
declare @somBD datetime2(0) = dateadd(hour, 5, cast(@ngayMai as datetime2(0)));
declare @somKT datetime2(0) = dateadd(hour, 6, cast(@ngayMai as datetime2(0)));
set @err = 0;
begin try exec sp_DatCho @MaCho = 23, @SDT = '0900000092', @HoTen = N'Test Loi 9', @GioBD = @somBD, @GioKT = @somKT, @SoNguoi = 1; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50040 throw 51084, 'FAIL: dat truoc gio mo cua', 1;
declare @treBD datetime2(0) = dateadd(minute, 22 * 60 + 30, cast(@ngayMai as datetime2(0)));
declare @treKT datetime2(0) = dateadd(minute, 23 * 60 + 30, cast(@ngayMai as datetime2(0)));
set @err = 0;
begin try exec sp_DatCho @MaCho = 23, @SDT = '0900000092', @HoTen = N'Test Loi 9', @GioBD = @treBD, @GioKT = @treKT, @SoNguoi = 1; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50040 throw 51084, 'FAIL: dat sau gio dong cua', 1;

-- 51085 (Lỗi 5): nhân viên đã ngừng làm (TrangThai = 0) bị chặn (50041) ở sp_CheckIn, sp_taodonquay, sp_chothoadon, sp_bangoi
declare @p24 int = (select MaPhien from PhienSuDung where MaCho = 24 and TrangThai = 'DangDung');
update NhanVien set TrangThai = 0 where MaNV = 2;
set @err = 0;
begin try exec sp_CheckIn @MaNV = 2, @MaCho = 23; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50041 throw 51085, 'FAIL: nv ngung lam van check-in duoc', 1;
set @err = 0;
begin try exec sp_taodonquay 2, N'[{"m":1,"sl":1}]', N'TienMat', 25000; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50041 throw 51085, 'FAIL: nv ngung lam van tao don quay duoc', 1;
set @err = 0;
begin try exec sp_chothoadon @p24, 2, N'TienMat', 0, 10000; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50041 throw 51085, 'FAIL: nv ngung lam van chot hoa don duoc', 1;
set @err = 0;
begin try exec sp_bangoi 2, '0900000093', N'Test Loi 5', 1, N'TienMat', 350000; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50041 throw 51085, 'FAIL: nv ngung lam van ban goi duoc', 1;

-- ===== sửa sau đợt test 30/12 =====
-- 51087: nhân viên đã ngừng cũng không đặt / hủy lịch, gia hạn, pha chế, thêm / sửa khách được
declare @cam table (stt int identity, lenh nvarchar(400));
insert @cam (lenh) values
 (N'exec sp_DatCho @MaCho = 23, @SDT = ''0900000094'', @HoTen = N''T'', @GioBD = ''2030-01-01T09:00:00'', @GioKT = ''2030-01-01T10:00:00'', @SoNguoi = 1, @MaNV = 2'),
 (N'exec sp_HuyDat 1, 2'), (N'exec sp_giahan 1, 30, 2'), (N'exec sp_doitrangthaipha 1, ''DangLam'', 2'),
 (N'exec sp_themkhach ''0900000094'', N''T'', 2'), (N'exec sp_suakhach 1, N''T'', 2');
declare @ci int = 1, @lenh nvarchar(400);
while @ci <= 6
begin
    select @lenh = lenh from @cam where stt = @ci;
    set @err = 0;
    begin try exec sp_executesql @lenh; end try
    begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
    if @err <> 50041 throw 51087, 'FAIL: nv ngung lam van thao tac duoc', 1;
    set @ci += 1;
end
update NhanVien set TrangThai = 1 where MaNV = 2;

-- 51088: giờ đặt phải đúng mốc 30 phút
declare @le datetime2(0) = dateadd(minute, 9 * 60 + 7, cast(@ngayMai as datetime2(0)));
declare @leKT datetime2(0) = dateadd(minute, 10 * 60, cast(@ngayMai as datetime2(0)));
set @err = 0;
begin try exec sp_DatCho @MaCho = 23, @SDT = '0900000095', @HoTen = N'T', @GioBD = @le, @GioKT = @leKT, @SoNguoi = 1; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50043 throw 51088, 'FAIL: dat gio le', 1;

-- 51089: check-in ngoài giờ mở cửa bị từ chối
update CaLam set GioBD = @ngoaigio, GioKT = dateadd(hour, 1, @ngoaigio);
set @err = 0;
begin try exec sp_CheckIn @MaNV = 1, @MaCho = 23; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50044 throw 51089, 'FAIL: check-in ngoai gio', 1;
update CaLam set GioBD = '00:00', GioKT = '23:59:59';

-- 51090: khách đặt sau đến sớm, chỗ còn đang giữ cho lịch trước: không vào được chỗ đó, chuyển chỗ khác thì được
declare @n9 datetime2(0) = sysdatetime();
insert DatCho (MaCho, MaKH, GioBD, GioKT, SoNguoi) values (15, 1, dateadd(minute, -5, @n9), dateadd(minute, 20, @n9), 1);
insert DatCho (MaCho, MaKH, GioBD, GioKT, SoNguoi) values (15, 2, dateadd(minute, 20, @n9), dateadd(minute, 80, @n9), 1);
declare @b9 int = scope_identity();
set @err = 0;
begin try exec sp_CheckIn @MaNV = 1, @MaDat = @b9; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50009 or (select TrangThai from DatCho where MaDat = @b9) <> 'DaDat' throw 51090, 'FAIL: chiem cho dang giu', 1;
exec sp_CheckIn @MaNV = 1, @MaDat = @b9, @MaChoMoi = 16;
if not exists (select 1 from PhienSuDung where MaCho = 16 and MaDat = @b9 and TrangThai = 'DangDung') throw 51090, 'FAIL: chuyen cho khac', 1;

-- 51091: phút ngồi tính theo thời gian thật, không theo số lần đổi phút
declare @p16 int = (select MaPhien from PhienSuDung where MaDat = @b9);
update PhienSuDung set GioVao = '2026-01-05T10:00:59' where MaPhien = @p16;
if (select phutngoi from dbo.fn_tinhtien(@p16, '2026-01-05T10:36:00')) <> 35
   or (select phutngoi from dbo.fn_tinhtien(@p16, '2026-01-05T10:36:59')) <> 36
   or (select phutngoi from dbo.fn_tinhtien(@p16, '2026-01-05T09:00:00')) <> 0 throw 51091, 'FAIL: du 1 phut', 1;

-- 51092: quên tan ca: quản lý chốt giờ ra (nhân viên không được, giờ sai bị từ chối); cho nghỉ thì tự chốt
exec sp_vaoca 2;
update ChamCong set GioVao = dateadd(hour, -3, GioVao) where MaNV = 2 and GioRa is null;
declare @raDung datetime2(0) = dateadd(hour, -1, sysdatetime()), @raSai datetime2(0) = dateadd(hour, 1, sysdatetime());
set @err = 0;
begin try exec sp_chottanca 2, 2, @raDung; end try
begin catch set @err = error_number(); end catch
if @err <> 50026 throw 51092, 'FAIL: nhan vien tu chot gio ra', 1;
set @err = 0;
begin try exec sp_chottanca 1, 2, @raSai; end try
begin catch set @err = error_number(); end catch
if @err <> 50033 throw 51092, 'FAIL: gio ra trong tuong lai', 1;
exec sp_chottanca 1, 2, @raDung;
if not exists (select 1 from ChamCong where MaNV = 2 and GioRa = @raDung) throw 51092, 'FAIL: chot gio ra', 1;
exec sp_vaoca 2;
exec sp_luunhanvien 1, 2, @tennv, null, @tk, null, 2, 0;
if exists (select 1 from ChamCong where MaNV = 2 and GioRa is null) throw 51092, 'FAIL: cho nghi ma ca van mo', 1;
exec sp_luunhanvien 1, 2, @tennv, null, @tk, null, 2, 1;
declare @c93 int = (select min(MaCho) from ChoNgoi c where HoatDong = 1
    and not exists (select 1 from PhienSuDung p where p.MaCho = c.MaCho and p.TrangThai = 'DangDung')
    and not exists (select 1 from DatCho d where d.MaCho = c.MaCho and d.TrangThai = 'DaDat'));
-- 51094: lịch quá giờ giữ chỗ (khách không đến) không được chặn gia hạn
exec sp_CheckIn @MaNV = 1, @MaCho = @c93;
declare @p94 int = (select MaPhien from PhienSuDung where MaCho = @c93 and TrangThai = 'DangDung');
insert DatCho (MaCho, MaKH, GioBD, GioKT, SoNguoi) values (@c93, 1, dateadd(minute, -20, sysdatetime()), dateadd(minute, 40, sysdatetime()), 1);
set @err = 0;
begin try exec sp_giahan @MaPhien = @p94, @phut = 30; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 0 throw 51094, 'FAIL: lich qua gio chan gia han', 1;

-- 51095: vãng lai hẹn về sau giờ đóng cửa (cùng ngày) bị từ chối (50045). bỏ qua nếu đang sát nửa đêm
declare @n95 datetime2(0) = sysdatetime();
if cast(dateadd(minute, 10, @n95) as date) = cast(@n95 as date)
begin
    update CaLam set GioBD = '00:00', GioKT = cast(dateadd(minute, 5, @n95) as time(0));
    declare @c95 int = (select min(MaCho) from ChoNgoi c where HoatDong = 1
        and not exists (select 1 from PhienSuDung p where p.MaCho = c.MaCho and p.TrangThai = 'DangDung')
        and not exists (select 1 from DatCho d where d.MaCho = c.MaCho and d.TrangThai = 'DaDat'));
    declare @tre95 datetime2(0) = dateadd(minute, 8, @n95);
    set @err = 0;
    begin try exec sp_CheckIn @MaNV = 1, @MaCho = @c95, @GioDuKienRa = @tre95; end try
    begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
    if @err <> 50045 throw 51095, 'FAIL: hen ve sau gio dong cua', 1;
    declare @dung95 datetime2(0) = dateadd(minute, 3, @n95);
    exec sp_CheckIn @MaNV = 1, @MaCho = @c95, @GioDuKienRa = @dung95;
    update CaLam set GioKT = '23:59:59';
end
-- ===== gói thành viên và thực đơn =====
update CaLam set GioBD = '00:00', GioKT = '23:59:59';
declare @trong table (so int identity, MaCho int);
insert @trong select MaCho from ChoNgoi c where HoatDong = 1 and Loai = 'Cho'
    and not exists (select 1 from PhienSuDung p where p.MaCho = c.MaCho and p.TrangThai = 'DangDung')
    and not exists (select 1 from DatCho d where d.MaCho = c.MaCho and d.TrangThai = 'DaDat') order by MaCho;
declare @g1 int = (select MaCho from @trong where so = 1), @g2 int = (select MaCho from @trong where so = 2),
        @g3 int = (select MaCho from @trong where so = 3), @hn date = cast(sysdatetime() as date);
declare @goigio int = (select min(MaGoi) from GoiThanhVien where SoGio is not null),
        @goingay int = (select min(MaGoi) from GoiThanhVien where SoGio is null);

-- 51096: gói cũ còn 0,5 giờ, gói mới còn 20 giờ, ngồi 2 giờ: trừ gói mới, không thu tiền chỗ
insert KhachHang (HoTen, SDT) values (N'Hai gói', '0988000096'), (N'Gói ngày', '0988000097');
declare @k96 int = (select MaKH from KhachHang where SDT = '0988000096'), @k97 int = (select MaKH from KhachHang where SDT = '0988000097');
insert DangKyGoi (MaKH, MaGoi, NgayBD, NgayHetHan, GioConLai) values
    (@k96, @goigio, @hn, dateadd(day, 5, @hn), 0.5), (@k96, @goigio, @hn, dateadd(day, 60, @hn), 20);
exec sp_CheckIn @MaNV = 1, @MaCho = @g1, @SDT = '0988000096';
declare @p96 int = (select MaPhien from PhienSuDung where MaCho = @g1 and TrangThai = 'DangDung');
update PhienSuDung set GioVao = dateadd(minute, -120, sysdatetime()) where MaPhien = @p96;
if not exists (select 1 from dbo.fn_tinhtien(@p96, sysdatetime()) where TienCho = 0 and giocon = 20 and giotrugoi = 2)
    throw 51096, 'FAIL: co goi moi du gio van thu tien', 1;
-- ngồi 30 phút thì dùng gói cũ trước vì nó đủ và hết hạn sớm hơn
update PhienSuDung set GioVao = dateadd(minute, -20, sysdatetime()) where MaPhien = @p96;
if not exists (select 1 from dbo.fn_tinhtien(@p96, sysdatetime()) where TienCho = 0 and giocon = 0.5)
    throw 51096, 'FAIL: goi cu du gio phai dung truoc', 1;

-- 51097: khách có gói theo ngày chỉ ngồi một chỗ chung một lúc (50046), cả đến thẳng lẫn từ lịch đặt; khách khác không bị ảnh hưởng
insert DangKyGoi (MaKH, MaGoi, NgayBD, NgayHetHan) values (@k97, @goingay, @hn, dateadd(day, 30, @hn));
exec sp_CheckIn @MaNV = 1, @MaCho = @g2, @SDT = '0988000097';
set @err = 0;
begin try exec sp_CheckIn @MaNV = 1, @MaCho = @g3, @SDT = '0988000097'; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50046 throw 51097, 'FAIL: goi ngay ngoi hai cho', 1;
insert DatCho (MaCho, MaKH, GioBD, GioKT, SoNguoi) values (@g3, @k97, sysdatetime(), dateadd(minute, 30, sysdatetime()), 1);
declare @d97 int = scope_identity();
set @err = 0;
begin try exec sp_CheckIn @MaNV = 1, @MaDat = @d97; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50046 throw 51097, 'FAIL: goi ngay ngoi hai cho tu lich dat', 1;
if (select TrangThai from DatCho where MaDat = @d97) <> 'DaDat' throw 51097, 'FAIL: lich bi tu choi phai giu nguyen', 1;
update PhienSuDung set TrangThai = 'DaDong', GioRa = sysdatetime() where MaCho = @g2 and TrangThai = 'DangDung';
exec sp_CheckIn @MaNV = 1, @MaDat = @d97;   -- trả chỗ cũ rồi thì vào được
declare @phong97 int = (select min(MaCho) from ChoNgoi c where HoatDong = 1 and Loai = 'Phong'
    and not exists (select 1 from PhienSuDung p where p.MaCho = c.MaCho and p.TrangThai = 'DangDung')
    and not exists (select 1 from DatCho d where d.MaCho = c.MaCho and d.TrangThai = 'DaDat'));
exec sp_CheckIn @MaNV = 1, @MaCho = @phong97, @SDT = '0988000097';   -- phòng không được gói miễn tiền nên không chặn
-- khách gói giờ ngồi hai chỗ vẫn được: mỗi chỗ trừ giờ riêng
exec sp_CheckIn @MaNV = 1, @MaCho = @g2, @SDT = '0988000096';
-- nhưng đang ngồi hai chỗ thì chưa mua gói theo ngày được (50048), gói giờ thì được
declare @gia97 decimal(12,0) = (select Gia from GoiThanhVien where MaGoi = @goingay), @gia96 decimal(12,0) = (select Gia from GoiThanhVien where MaGoi = @goigio);
set @err = 0;
begin try exec sp_bangoi 1, '0988000096', N'', @goingay, N'TienMat', @gia97; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50048 throw 51097, 'FAIL: mua goi ngay khi ngoi hai cho', 1;
exec sp_bangoi 1, '0988000096', N'', @goigio, N'TienMat', @gia96;

-- 51098: không tạo được món trùng tên; sửa món cũ thì được, kể cả món đã lỡ trùng từ trước
set @err = 0;
begin try exec sp_luumon @MaNVChu = 1, @MaLoai = 1, @TenMon = N' Latte ', @DonGia = 99000, @DangBan = 1; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50047 throw 51098, 'FAIL: mon trung ten', 1;
declare @latte int = (select MaMon from Mon where TenMon = N'Latte'), @khacx9 int = (select MaMon from Mon where TenMon = N'Americano');
set @err = 0;
begin try exec sp_luumon @MaNVChu = 1, @MaMon = @khacx9, @MaLoai = 1, @TenMon = N'Latte', @DonGia = 40000, @DangBan = 1; end try
begin catch set @err = error_number(); if @@trancount > 0 rollback; end catch
if @err <> 50047 throw 51098, 'FAIL: doi ten thanh trung', 1;
exec sp_luumon @MaNVChu = 1, @MaMon = @latte, @MaLoai = 1, @TenMon = N'Latte', @DonGia = 46000, @DangBan = 1;
insert Mon (MaLoai, TenMon, DonGia) values (1, N'Latte', 1);
declare @trung int = scope_identity();
exec sp_luumon @MaNVChu = 1, @MaMon = @trung, @MaLoai = 1, @TenMon = N'Latte', @DonGia = 1, @DangBan = 0;
if (select DangBan from Mon where MaMon = @trung) <> 0 throw 51098, 'FAIL: khong ngung ban duoc mon trung cu', 1;
delete Mon where MaMon = @trung;

PRINT 'ALL TESTS PASSED';
