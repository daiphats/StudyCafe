/* Sau khi chạy lại bản nâng cấp: số món, ảnh, chỗ và loại món phải y nguyên. Chạy bằng run-tests.ps1. */
use StudyCafe;
go
set nocount on;
if db_name() not like '%[_]Test' throw 51000, 'Chi chay tren database _Test', 1;
if not exists (select 1 from truockhichaylai
               where mon = (select count(*) from Mon) and anh = (select count(*) from Mon where HinhAnh is not null)
                 and cho = (select count(*) from ChoNgoi) and loai = (select count(*) from LoaiMon))
    throw 51093, 'FAIL: chay lai nang cap them lai du lieu mau', 1;
print 'RERUN OK';
