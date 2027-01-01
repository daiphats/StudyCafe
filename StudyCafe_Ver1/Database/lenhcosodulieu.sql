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

-- bảng tính tiền của một phiên tại thời điểm @luc (dùng chung cho xem trước và chốt hóa đơn ở upd1_2.sql,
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
        -- gói còn hiệu lực của khách: ưu tiên gói theo ngày, rồi gói đủ giờ cho cả phiên, rồi gói sắp hết hạn trước
        select top 1 dk.MaDK, g.TenGoi, dk.GioConLai as giocon
        from DangKyGoi dk
        join GoiThanhVien g on g.MaGoi = dk.MaGoi
        where dk.MaKH = phien.MaKH
          and phien.Loai = 'Cho'
          and cast(@luc as date) between dk.NgayBD and dk.NgayHetHan
          and (dk.GioConLai is null or dk.GioConLai > 0)
        order by case when dk.GioConLai is null then 0
                      when dk.GioConLai * 60 >= dbo.fn_sophuttinhtien(phien.phutngoi) then 1 else 2 end, dk.NgayHetHan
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

-- lịch quá 15 phút giữ chỗ mà khách chưa đến thì tự thành 'KhongDen', trả chỗ cho người khác.
-- các thủ tục xem / chốt hóa đơn, đặt chỗ, check-in chỉ còn một bản trong upd1_2.sql (chạy ngay sau file này).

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

-- p1: đánh dấu lịch không đến. app gọi mỗi lần mở dashboard / trang đặt chỗ; sp_DatCho, sp_CheckIn, sp_giahan cũng tự gọi.
create or alter procedure sp_capnhatkhongden
as
begin
    set nocount on;
    update DatCho set TrangThai = 'KhongDen'
    where TrangThai = 'DaDat' and sysdatetime() > dateadd(minute, 15, GioBD);
end
go
