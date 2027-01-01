/* Đổi tên món, phòng và bỏ một ảnh trước khi chạy lại bản nâng cấp. Chỉ chạy trên database tạm, bằng run-tests.ps1. */
use StudyCafe;
go
set nocount on;
if db_name() not like '%[_]Test' throw 51000, 'Chi chay tren database _Test', 1;
update Mon set TenMon = N'Món đổi tên' where TenMon = N'Trái cây dĩa';
update Mon set HinhAnh = null where TenMon in (N'Latte', N'Sting dâu');
update ChoNgoi set TenCho = N'Phòng VIP' where TenCho = N'Phòng 5';
select (select count(*) from Mon) as mon, (select count(*) from Mon where HinhAnh is not null) as anh,
       (select count(*) from ChoNgoi) as cho, (select count(*) from LoaiMon) as loai into truockhichaylai;
