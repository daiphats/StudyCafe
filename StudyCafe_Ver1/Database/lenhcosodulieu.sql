/* upd1.1 – check-out & thanh toán.
   chạy sau schema.sql + seed.sql. chạy lại bao nhiêu lần cũng được (create or alter), không mất dữ liệu.
   TaoDatabase.bat tự chạy file này.

   quy tắc tính tiền chỗ (đổi ở fn_sophuttinhtien nếu nhóm chốt khác):
     - ngồi tới 30 phút: tính 30 phút
     - sau đó làm tròn lên mỗi 30 phút, mỗi mốc cho 5 phút ân hạn
       ví dụ: 1 giờ 04 phút → tính 1 giờ; 1 giờ 06 phút → tính 1 giờ 30
     - khách có gói thành viên còn hạn (chỉ áp dụng cho chỗ ngồi chung, không áp dụng cho phòng):
         gói theo ngày → tiền chỗ = 0
         gói theo giờ  → trừ giờ trong gói trước, thiếu bao nhiêu thì tính tiền phần thiếu

   mã lỗi mới (app dịch trong Db.cs):
     50012 phiên đã đóng / hóa đơn đã thanh toán      50013 số tiền đã đổi so với lúc xem
     50014 hình thức thanh toán không hợp lệ          50015 giảm giá không hợp lệ
     50016 gói thành viên không đủ giờ                                                              */

use StudyCafe;
go

-- số phút tính tiền từ số phút đã ngồi
create or alter function dbo.fn_sophuttinhtien(@phut int)
returns int
as
begin
    if @phut <= 30 return 30;
    return cast(ceiling((@phut - 5) / 30.0) as int) * 30;
end
go

-- bảng tính tiền của một phiên tại thời điểm @luc (dùng chung cho xem trước và chốt hóa đơn,
-- nên số tiền nhân viên thấy luôn khớp số tiền được lưu)
create or alter function dbo.fn_tinhtien(@maphien int, @luc datetime2(0))
returns table
as
return
with phien as (
    select ps.MaPhien, ps.MaKH, ps.GioVao, c.TenCho, c.Loai, c.GiaGio, h.MaHD, h.TienMon,
           -- chia từ giây: datediff(minute) đếm số lần đổi phút nên có thể dư 1 phút
           case when @luc < ps.GioVao then 0 else datediff(second, ps.GioVao, @luc) / 60 end as phutngoi
    from PhienSuDung ps
    join ChoNgoi c on c.MaCho = ps.MaCho
    join HoaDon h on h.MaPhien = ps.MaPhien
    where ps.MaPhien = @maphien
),
tinh as (
    select phien.*, dbo.fn_sophuttinhtien(phien.phutngoi) as phuttinh, goi.MaDK, goi.TenGoi, goi.giocon
    from phien
    outer apply (
        -- gói còn hiệu lực của khách: ưu tiên gói theo ngày, rồi gói sắp hết hạn trước
        select top 1 dk.MaDK, g.TenGoi, dk.GioConLai as giocon
        from DangKyGoi dk
        join GoiThanhVien g on g.MaGoi = dk.MaGoi
        where dk.MaKH = phien.MaKH
          and phien.Loai = 'Cho'
          and cast(@luc as date) between dk.NgayBD and dk.NgayHetHan
          and (dk.GioConLai is null or dk.GioConLai > 0)
        order by case when dk.GioConLai is null then 0 else 1 end, dk.NgayHetHan
    ) goi
)
select t.MaPhien, t.MaHD, t.TenCho, t.GioVao, t.phutngoi, t.phuttinh, t.GiaGio, t.TienMon,
       t.MaDK, t.TenGoi, t.giocon, tru.giotrugoi,
       cast(round((t.phuttinh - tru.giotrugoi * 60) * t.GiaGio / 60.0, 0) as decimal(12,0)) as TienCho
from tinh t
cross apply (
    select cast(case
                    when t.MaDK is null then 0
                    when t.giocon is null then t.phuttinh / 60.0          -- gói theo ngày: miễn hết
                    when t.giocon * 60 >= t.phuttinh then t.phuttinh / 60.0
                    else t.giocon                                         -- gói giờ không đủ: dùng hết phần còn lại
                end as decimal(6,1)) as giotrugoi
) tru;
go

-- xem trước hóa đơn của một phiên đang mở (không ghi gì)
create or alter procedure sp_xemhoadon @maphien int
as
begin
    set nocount on;
    if not exists (select 1 from PhienSuDung where MaPhien = @maphien and TrangThai = 'DangDung')
        throw 50012, 'phien', 1;

    -- tiền món tính lại từ chi tiết, không tin con số đang lưu
    select x.MaPhien, x.MaHD, x.TenCho, kh.HoTen, x.GioVao, sysdatetime() as luc,
           x.phutngoi, x.phuttinh, x.GiaGio, x.TienCho,
           (select isnull(sum(ct.SoLuong * ct.DonGia), 0) from ChiTietHoaDon ct where ct.MaHD = x.MaHD) as TienMon,
           x.MaDK, x.TenGoi, x.giocon, x.giotrugoi
    from dbo.fn_tinhtien(@maphien, sysdatetime()) x
    join PhienSuDung ps on ps.MaPhien = x.MaPhien
    left join KhachHang kh on kh.MaKH = ps.MaKH;
end
go

-- chốt hóa đơn: một transaction làm hết (tính lại tiền, trừ giờ gói, đóng hóa đơn, đóng phiên, trả chỗ)
-- @tongdaxem: số tiền nhân viên đã thấy trên màn hình. nếu lúc bấm thanh toán số tiền đã đổi
-- (qua mốc 30 phút mới, hoặc có người vừa gọi thêm món) thì từ chối để nhân viên xem lại.
create or alter procedure sp_chothoadon
    @maphien int, @manv int, @hinhthuc nvarchar(30), @giamgia decimal(12,0) = 0, @tongdaxem decimal(12,0)
as
begin
    set nocount on;
    set xact_abort on;
    declare @luc datetime2(0) = sysdatetime();
    declare @mahd int, @tiencho decimal(12,0), @tienmon decimal(12,0), @madk int,
            @giocon decimal(6,1), @giotru decimal(6,1);

    begin tran;
        -- khóa hóa đơn và phiên: hai máy cùng bấm thanh toán thì máy sau phải chờ rồi bị từ chối
        select @mahd = h.MaHD
        from HoaDon h with (updlock, holdlock)
        join PhienSuDung ps with (updlock, holdlock) on ps.MaPhien = h.MaPhien
        where h.MaPhien = @maphien and h.TrangThai = 'Mo' and ps.TrangThai = 'DangDung';
        if @mahd is null throw 50012, 'HoaDon', 1;

        if @hinhthuc is null or @hinhthuc not in (N'TienMat', N'ChuyenKhoan', N'The')
            throw 50014, 'hinhthuc', 1;

        update HoaDon
        set TienMon = (select isnull(sum(SoLuong * DonGia), 0) from ChiTietHoaDon where MaHD = @mahd)
        where MaHD = @mahd;

        select @tiencho = TienCho, @tienmon = TienMon, @madk = MaDK, @giocon = giocon, @giotru = giotrugoi
        from dbo.fn_tinhtien(@maphien, @luc);

        if @giamgia is null or @giamgia < 0 or @giamgia > @tiencho + @tienmon
            throw 50015, 'GiamGia', 1;

        -- phân quyền ở tầng CSDL: chỉ chủ quán (MaVaiTro = 1, đang hoạt động) mới được nhập giảm giá
        if @giamgia > 0 and not exists (select 1 from NhanVien where MaNV = @manv and MaVaiTro = 1 and TrangThai = 1)
            throw 50015, 'GiamGia', 1;

        if @tiencho + @tienmon - @giamgia <> @tongdaxem
            throw 50013, 'tongdoi', 1;

        -- chỉ gói theo giờ mới bị trừ giờ; điều kiện >= chặn trừ âm khi hai phiên cùng khách chốt cùng lúc
        if @madk is not null and @giocon is not null and @giotru > 0
        begin
            update DangKyGoi set GioConLai = GioConLai - @giotru
            where MaDK = @madk and GioConLai >= @giotru;
            if @@rowcount = 0 throw 50016, 'goi', 1;
        end

        update HoaDon
        set TienCho = @tiencho, GiamGia = @giamgia, TongTien = @tiencho + @tienmon - @giamgia,
            HinhThucTT = @hinhthuc, NgayLap = @luc, TrangThai = 'DaTT'
        where MaHD = @mahd;

        update PhienSuDung
        set GioRa = @luc, TrangThai = 'DaDong', MaDK = @madk
        where MaPhien = @maphien;
    commit;

    select @mahd as MaHD, @luc as luc;
end
go

/* =====================================================================================================
   upd1.1 – đặt chỗ, đợt 1
     p1  lịch quá 15 phút giữ chỗ mà khách chưa đến → tự thành 'KhongDen', trả chỗ cho người khác
     p2  check-in lịch khi chỗ đã đặt vẫn còn người ngồi → cho chuyển sang chỗ trống khác (@MaChoMoi)
     p5  một khách (cùng sđt) không giữ hai chỗ trùng giờ; đổi lịch không được đổi sang khách khác
     p6  chỉ nhận đặt trước tối đa 14 ngày
   mã lỗi mới: 50017 khách đã có lịch trùng giờ   50018 đổi lịch không được đổi khách   50019 đặt quá 14 ngày
   tên tham số của sp_DatCho / sp_CheckIn giữ nguyên như schema.sql để app và test cũ gọi được.
   ===================================================================================================== */

-- thêm trạng thái 'KhongDen' vào ràng buộc của DatCho (ràng buộc cũ do sql server tự đặt tên)
declare @ck sysname, @def nvarchar(max), @sql nvarchar(400);
select @ck = name, @def = definition from sys.check_constraints
where parent_object_id = object_id('DatCho') and definition like '%DaHuy%';
if @ck is not null and @def not like '%KhongDen%'
begin
    set @sql = N'alter table DatCho drop constraint ' + quotename(@ck);
    exec sp_executesql @sql;
    alter table DatCho add constraint ck_datcho_trangthai
        check (TrangThai in ('DaDat', 'DaNhan', 'DaHuy', 'KhongDen'));
end
go

-- p1: đánh dấu lịch không đến. app gọi mỗi lần mở dashboard / trang đặt chỗ; hai thủ tục dưới cũng tự gọi.
create or alter procedure sp_capnhatkhongden
as
begin
    set nocount on;
    update DatCho set TrangThai = 'KhongDen'
    where TrangThai = 'DaDat' and sysdatetime() > dateadd(minute, 15, GioBD);
end
go

-- tạo lịch mới (@MaDat null) hoặc đổi lịch (@MaDat có giá trị)
create or alter procedure sp_DatCho
    @MaDat int = null, @MaCho int, @SDT varchar(15), @HoTen nvarchar(100),
    @GioBD datetime2(0), @GioKT datetime2(0), @SoNguoi int
as
begin
    set nocount on;
    set xact_abort on;
    exec sp_capnhatkhongden;
    begin tran;
        declare @succhua int, @makh int, @makhcu int, @now datetime2(0) = sysdatetime();
        -- khóa dòng chỗ ngồi: hai máy cùng đặt một chỗ phải xếp hàng
        select @succhua = SoNguoiToiDa from ChoNgoi with (updlock, holdlock) where MaCho = @MaCho and HoatDong = 1;
        if @succhua is null throw 50001, 'Cho', 1;
        if @GioKT <= @GioBD or cast(@GioKT as date) <> cast(@GioBD as date) throw 50002, 'Gio', 1;
        if @GioBD < dateadd(minute, -1, @now) throw 50003, 'QuaKhu', 1;
        if cast(@GioBD as date) > dateadd(day, 14, cast(@now as date)) throw 50019, 'QuaXa', 1;
        if @SoNguoi < 1 or @SoNguoi > @succhua throw 50004, 'SucChua', 1;

        -- trùng khi: batdaumoi < ketthuccu và ketthucmoi > batdaucu (chạm đầu mút vẫn hợp lệ)
        if exists (select 1 from DatCho d
                   where d.MaCho = @MaCho and (@MaDat is null or d.MaDat <> @MaDat)
                     and (d.TrangThai = 'DaDat'
                          or exists (select 1 from PhienSuDung p where p.MaDat = d.MaDat and p.TrangThai = 'DangDung'))
                     and @GioBD < d.GioKT and @GioKT > d.GioBD)
            throw 50005, 'TrungLich', 1;

        if @GioBD < dateadd(minute, 30, @now)
           and exists (select 1 from PhienSuDung where MaCho = @MaCho and TrangThai = 'DangDung')
            throw 50006, 'DangDung', 1;

        exec sp_LayKhach @SDT, @HoTen, @makh output;

        -- p5: cùng một khách không giữ hai chỗ trùng giờ
        if exists (select 1 from DatCho d
                   where d.MaKH = @makh and (@MaDat is null or d.MaDat <> @MaDat)
                     and d.TrangThai = 'DaDat' and @GioBD < d.GioKT and @GioKT > d.GioBD)
            throw 50017, 'KhachTrung', 1;

        if @MaDat is null
            insert DatCho (MaCho, MaKH, GioBD, GioKT, SoNguoi) values (@MaCho, @makh, @GioBD, @GioKT, @SoNguoi);
        else
        begin
            select @makhcu = MaKH from DatCho with (updlock, holdlock) where MaDat = @MaDat and TrangThai = 'DaDat';
            if @makhcu is null throw 50008, 'Lich', 1;
            if @makhcu <> @makh throw 50018, 'DoiKhach', 1;   -- p5: đổi lịch không đổi khách
            update DatCho set MaCho = @MaCho, GioBD = @GioBD, GioKT = @GioKT, SoNguoi = @SoNguoi where MaDat = @MaDat;
        end
    commit;
end
go

-- check-in từ lịch đặt (@MaDat) hoặc khách đến thẳng (@MaCho, sđt bỏ trống = vãng lai)
-- p2: @MaChoMoi = chỗ thay thế khi chỗ đã đặt vẫn còn người ngồi (cùng loại, đủ sức chứa, không vướng lịch khác)
create or alter procedure sp_CheckIn
    @MaNV int, @MaCho int = null, @MaDat int = null, @SDT varchar(15) = null, @HoTen nvarchar(100) = null,
    @MaChoMoi int = null
as
begin
    set nocount on;
    set xact_abort on;
    exec sp_capnhatkhongden;
    begin tran;
        declare @makh int, @maphien int, @giobd datetime2(0), @giokt datetime2(0), @songuoi int, @loai varchar(5),
                @now datetime2(0) = sysdatetime();

        if @MaDat is not null
        begin
            set @MaCho = null;
            select @MaCho = MaCho, @makh = MaKH, @giobd = GioBD, @giokt = GioKT, @songuoi = SoNguoi
            from DatCho with (updlock, holdlock) where MaDat = @MaDat and TrangThai = 'DaDat';
            if @MaCho is null throw 50008, 'Lich', 1;
            if @now < dateadd(minute, -30, @giobd) or @now >= @giokt throw 50010, 'GioNhan', 1;

            if @MaChoMoi is not null and @MaChoMoi <> @MaCho
            begin
                select @loai = Loai from ChoNgoi where MaCho = @MaCho;
                if not exists (select 1 from ChoNgoi with (updlock, holdlock)
                               where MaCho = @MaChoMoi and HoatDong = 1 and Loai = @loai and SoNguoiToiDa >= @songuoi)
                    throw 50001, 'Cho', 1;
                if exists (select 1 from DatCho d
                           where d.MaCho = @MaChoMoi and d.MaDat <> @MaDat and d.TrangThai = 'DaDat'
                             and @now < d.GioKT and @giokt > d.GioBD)
                    throw 50005, 'TrungLich', 1;
                update DatCho set MaCho = @MaChoMoi where MaDat = @MaDat;
                set @MaCho = @MaChoMoi;
            end
        end

        if not exists (select 1 from ChoNgoi with (updlock, holdlock) where MaCho = @MaCho and HoatDong = 1)
            throw 50001, 'Cho', 1;
        if exists (select 1 from PhienSuDung where MaCho = @MaCho and TrangThai = 'DangDung')
            throw 50006, 'DangDung', 1;

        if @MaDat is null
        begin
            -- chỗ có người đặt sắp tới (30 phút) hoặc đang trong 15 phút giữ chỗ thì không cho khách khác vào
            if exists (select 1 from DatCho where MaCho = @MaCho and TrangThai = 'DaDat'
                       and GioBD <= dateadd(minute, 30, @now) and @now <= dateadd(minute, 15, GioBD))
                throw 50009, 'CoLich', 1;
            if nullif(@SDT, '') is not null exec sp_LayKhach @SDT, @HoTen, @makh output;
        end

        insert PhienSuDung (MaCho, MaNV, MaKH, MaDat) values (@MaCho, @MaNV, @makh, @MaDat);
        set @maphien = scope_identity();
        insert HoaDon (MaPhien) values (@maphien);
        if @MaDat is not null update DatCho set TrangThai = 'DaNhan' where MaDat = @MaDat;
    commit;
    select @maphien as MaPhien;
end
go
