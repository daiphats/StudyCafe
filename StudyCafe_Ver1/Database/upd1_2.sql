use StudyCafe;
go
/* upd1.2 – chạy sau schema.sql + seed.sql + lenhcosodulieu.sql.
   chạy lại bao nhiêu lần cũng được, không mất dữ liệu. TaoDatabase.bat tự chạy file này.

   giai đoạn a
     a3  thêm phòng nhóm nhỏ (2 người) và phòng 8 người để nhóm có thêm lựa chọn vừa đủ
   giai đoạn b (khối chú thích ở giữa file): b1 thực đơn, b3 đơn quầy + thẻ rung, b4 giờ dự kiến về + gia hạn */

set nocount on;

-- phòng và món mẫu chỉ thêm ở lần nâng cấp đầu (chưa có cột Mon.HinhAnh): chạy lại không được thêm lại thứ quản lý đã đổi tên
-- a3: thêm phòng nếu chưa có (so theo tên phòng, TenCho là unique)
if col_length('Mon', 'HinhAnh') is null
insert ChoNgoi (TenCho, Loai, SoNguoiToiDa, GiaGio)
select v.TenCho, 'Phong', v.SoNguoi, v.GiaGio
from (values (N'Phòng 4', 2, 50000), (N'Phòng 5', 8, 140000)) v(TenCho, SoNguoi, GiaGio)
where not exists (select 1 from ChoNgoi c where c.TenCho = v.TenCho);
go

/* =====================================================================================================
   giai đoạn b – order đa dạng, đơn quầy, giờ dự kiến về, gia hạn
     b1  thêm loại món + món, cột Mon.HinhAnh (tên file ảnh trong Resources/Images, null = hiện khung chờ)
     b3  đơn quầy (mua mang đi, không tính giờ): HoaDon.MaPhien cho phép null, thêm LoaiHD, SoTheRung,
         TrangThaiPhaChe, MaNV; cấp thẻ rung 1..30; theo dõi pha chế Cho → DangLam → Xong → DaGiao
     b4  PhienSuDung.GioDuKienRa + gia hạn (+30 phút / +1 giờ), có kiểm tra lịch đặt kế tiếp và giờ đóng cửa
   mã lỗi mới (app dịch trong Db.Describe):
     50020 gia hạn quá giờ đóng cửa          50021 gia hạn đè lên lịch đặt kế tiếp của chỗ
     50042 vãng lai hẹn về muộn hơn lịch kế tiếp (nội dung lỗi là giờ phải trả chỗ, ví dụ 15:00)
     50022 hết thẻ rung (cả 30 thẻ đang dùng) 50023 đơn quầy chưa có món
     50024 món đã ngừng bán / số lượng sai    50025 đổi trạng thái pha chế không hợp lệ
   ===================================================================================================== */

-- b1: loại món theo thực đơn mới. "Trà & Matcha" cũ đổi tên thành "Trà & Trà sữa" (giữ nguyên MaLoai và các món cũ)
if col_length('Mon', 'HinhAnh') is null
begin
update LoaiMon set TenLoai = N'Trà & Trà sữa'
where TenLoai = N'Trà & Matcha' and not exists (select 1 from LoaiMon where TenLoai = N'Trà & Trà sữa');

insert LoaiMon (TenLoai)
select v.TenLoai
from (values (N'Cà phê'), (N'Trà & Trà sữa'), (N'Nước giải khát'), (N'Nước tăng lực'), (N'Nước ép'),
             (N'Sinh tố'), (N'Đồ uống khác'), (N'Đồ ăn nhanh'), (N'Đồ ăn nhẹ')) v(TenLoai)
where not exists (select 1 from LoaiMon l where l.TenLoai = v.TenLoai);

-- b1: món mới (so theo tên món, đã có thì bỏ qua để không ghi đè giá chủ quán đã sửa)
insert Mon (MaLoai, TenMon, DonGia)
select l.MaLoai, v.TenMon, v.DonGia
from (values
    (N'Cà phê', N'Cà phê muối', 35000), (N'Cà phê', N'Americano', 40000),
    (N'Cà phê', N'Latte', 45000), (N'Cà phê', N'Cappuccino', 45000),
    (N'Trà & Trà sữa', N'Trà sữa trân châu', 40000), (N'Trà & Trà sữa', N'Trà sữa matcha', 45000),
    (N'Trà & Trà sữa', N'Trà vải', 40000), (N'Trà & Trà sữa', N'Trà chanh', 25000),
    (N'Nước giải khát', N'Nước suối', 10000), (N'Nước giải khát', N'Coca-Cola', 20000),
    (N'Nước giải khát', N'Pepsi', 20000), (N'Nước giải khát', N'7Up', 20000),
    (N'Nước giải khát', N'Trà xanh không độ', 20000), (N'Nước giải khát', N'Soda chanh', 30000),
    (N'Nước tăng lực', N'Red Bull', 25000), (N'Nước tăng lực', N'Sting dâu', 20000),
    (N'Nước tăng lực', N'Number 1', 20000), (N'Nước tăng lực', N'Warrior nho', 20000),
    (N'Nước ép', N'Nước ép cam', 40000), (N'Nước ép', N'Nước ép dưa hấu', 35000),
    (N'Nước ép', N'Nước ép ổi', 35000), (N'Nước ép', N'Nước ép thơm', 35000), (N'Nước ép', N'Nước ép táo', 45000),
    (N'Sinh tố', N'Sinh tố bơ', 50000), (N'Sinh tố', N'Sinh tố xoài', 45000),
    (N'Sinh tố', N'Sinh tố dâu', 50000), (N'Sinh tố', N'Sinh tố mãng cầu', 45000),
    (N'Đồ uống khác', N'Cacao đá', 35000), (N'Đồ uống khác', N'Cookie đá xay', 50000),
    (N'Đồ uống khác', N'Matcha đá xay', 50000), (N'Đồ uống khác', N'Sữa chua đá', 30000),
    (N'Đồ uống khác', N'Sữa chua việt quất', 40000),
    (N'Đồ ăn nhanh', N'Bánh mì ốp la', 30000), (N'Đồ ăn nhanh', N'Bánh mì thịt nướng', 35000),
    (N'Đồ ăn nhanh', N'Mì xào bò', 45000), (N'Đồ ăn nhanh', N'Xúc xích nướng', 25000),
    (N'Đồ ăn nhanh', N'Khoai tây chiên', 30000),
    (N'Đồ ăn nhẹ', N'Hạt hướng dương', 15000), (N'Đồ ăn nhẹ', N'Snack khoai tây', 20000),
    (N'Đồ ăn nhẹ', N'Bánh flan', 20000), (N'Đồ ăn nhẹ', N'Trái cây dĩa', 40000)
) v(TenLoai, TenMon, DonGia)
join LoaiMon l on l.TenLoai = v.TenLoai
where not exists (select 1 from Mon m where m.TenMon = v.TenMon);
end
go

-- b1: cột ảnh món. thêm SAU phòng và món mẫu vì đây là dấu hiệu "đã nâng cấp" cho các lần chạy sau
if col_length('Mon', 'HinhAnh') is null
    alter table Mon add HinhAnh varchar(100) null;
go

-- b1: ảnh món. chỉ điền khi chưa món nào có ảnh, để không ghi đè ảnh quản lý đã đổi hoặc đã bỏ
update m set HinhAnh = v.HinhAnh
from Mon m join (values
    (N'Cà phê đen', 'ca_phe_den.jpg'), (N'Cà phê sữa', 'ca_phe_sua.jpg'), (N'Bạc xỉu', 'bac_xiu.jpg'),
    (N'Cà phê muối', 'ca_phe_muoi.jpg'), (N'Americano', 'americano.jpg'), (N'Latte', 'latte.jpg'),
    (N'Cappuccino', 'cappuccino.jpg'), (N'Matcha latte', 'matcha_latte.jpg'), (N'Trà gạo rang', 'tra_gao_rang.jpg'),
    (N'Trà đào', 'tra_dao.jpg'), (N'Trà sữa trân châu', 'tra_sua_tran_chau.jpg'), (N'Trà sữa matcha', 'tra_sua_matcha.jpg'),
    (N'Trà vải', 'tra_vai.jpg'), (N'Trà chanh', 'tra_chanh.jpg'), (N'Nước suối', 'nuoc_suoi.jpg'),
    (N'Coca-Cola', 'coca_cola.jpg'), (N'Pepsi', 'pepsi.jpg'), (N'7Up', 'bay_up.jpg'),
    (N'Soda chanh', 'soda_chanh.jpg'), (N'Red Bull', 'red_bull.jpg'), (N'Nước ép cam', 'nuoc_ep_cam.jpg'),
    (N'Nước ép dưa hấu', 'nuoc_ep_dua_hau.jpg'), (N'Nước ép ổi', 'nuoc_ep_oi.jpg'), (N'Nước ép thơm', 'nuoc_ep_thom.jpg'),
    (N'Nước ép táo', 'nuoc_ep_tao.jpg'), (N'Sinh tố bơ', 'sinh_to_bo.jpg'), (N'Sinh tố xoài', 'sinh_to_xoai.jpg'),
    (N'Sinh tố dâu', 'sinh_to_dau.jpg'), (N'Sinh tố mãng cầu', 'sinh_to_mang_cau.jpg'), (N'Cacao đá', 'cacao_da.jpg'),
    (N'Matcha đá xay', 'matcha_da_xay.jpg'), (N'Sữa chua đá', 'sua_chua_da.jpg'), (N'Sữa chua việt quất', 'sua_chua_viet_quat.jpg'),
    (N'Bánh mì thịt nướng', 'banh_mi_thit_nuong.jpg'), (N'Mì xào bò', 'mi_xao_bo.jpg'), (N'Xúc xích nướng', 'xuc_xich_nuong.jpg'),
    (N'Khoai tây chiên', 'khoai_tay_chien.jpg'), (N'Snack khoai tây', 'snack_khoai_tay.jpg'), (N'Bánh flan', 'banh_flan.jpg'),
    (N'Trái cây dĩa', 'trai_cay_dia.jpg'), (N'Bánh chuối nướng', 'banh_chuoi_nuong.jpg'), (N'Croissant', 'croissant.jpg')
) v(TenMon, HinhAnh) on v.TenMon = m.TenMon
where not exists (select 1 from Mon where HinhAnh is not null);
go
-- 7 ảnh thêm sau: máy đã có 42 ảnh trước cũng nhận. chỉ điền một lần, quản lý bỏ ảnh rồi thì không điền lại
update m set HinhAnh = v.HinhAnh
from Mon m join (values
    (N'Trà xanh không độ', 'tra_xanh_khong_do.jpg'), (N'Sting dâu', 'sting_dau.jpg'), (N'Number 1', 'number_1.jpg'),
    (N'Warrior nho', 'warrior_nho.jpg'), (N'Cookie đá xay', 'cookie_da_xay.jpg'), (N'Bánh mì ốp la', 'banh_mi_op_la.jpg'),
    (N'Hạt hướng dương', 'hat_huong_duong.jpg')
) v(TenMon, HinhAnh) on v.TenMon = m.TenMon
where m.HinhAnh is null
  and not exists (select 1 from Mon where HinhAnh in ('tra_xanh_khong_do.jpg', 'sting_dau.jpg', 'number_1.jpg', 'warrior_nho.jpg',
                                                      'cookie_da_xay.jpg', 'banh_mi_op_la.jpg', 'hat_huong_duong.jpg'));
go

-- b3: HoaDon.MaPhien cho phép null (đơn quầy không có phiên). ràng buộc unique và khóa ngoại cũ do sql server tự đặt tên,
-- phải gỡ ra mới đổi được cột, rồi tạo lại: khóa ngoại như cũ, unique thay bằng chỉ mục lọc "where MaPhien is not null".
if columnproperty(object_id('HoaDon'), 'MaPhien', 'AllowsNull') = 0
begin
    declare @sql nvarchar(max) = N'';
    select @sql += N'alter table HoaDon drop constraint ' + quotename(k.name) + N'; '
    from sys.key_constraints k
    join sys.index_columns ic on ic.object_id = k.parent_object_id and ic.index_id = k.unique_index_id
    where k.parent_object_id = object_id('HoaDon') and k.type = 'UQ'
      and ic.column_id = columnproperty(object_id('HoaDon'), 'MaPhien', 'ColumnId');
    select @sql += N'alter table HoaDon drop constraint ' + quotename(f.name) + N'; '
    from sys.foreign_keys f
    join sys.foreign_key_columns fc on fc.constraint_object_id = f.object_id
    where f.parent_object_id = object_id('HoaDon')
      and fc.parent_column_id = columnproperty(object_id('HoaDon'), 'MaPhien', 'ColumnId');
    exec sp_executesql @sql;
    alter table HoaDon alter column MaPhien int null;
    alter table HoaDon add constraint fk_hoadon_phien foreign key (MaPhien) references PhienSuDung(MaPhien);
end
go
if not exists (select 1 from sys.indexes where object_id = object_id('HoaDon') and name = 'ux_hoadon_phien')
    create unique index ux_hoadon_phien on HoaDon(MaPhien) where MaPhien is not null;
go
if col_length('HoaDon', 'LoaiHD') is null
    alter table HoaDon add LoaiHD varchar(10) not null constraint df_hoadon_loaihd default 'Phien'
        constraint ck_hoadon_loaihd check (LoaiHD in ('Phien', 'Quay'));
if col_length('HoaDon', 'SoTheRung') is null
    alter table HoaDon add SoTheRung int null constraint ck_hoadon_sotherung check (SoTheRung between 1 and 30);
if col_length('HoaDon', 'TrangThaiPhaChe') is null
    alter table HoaDon add TrangThaiPhaChe varchar(10) null
        constraint ck_hoadon_phache check (TrangThaiPhaChe in ('Cho', 'DangLam', 'Xong', 'DaGiao'));
if col_length('HoaDon', 'MaNV') is null
    alter table HoaDon add MaNV int null constraint fk_hoadon_nhanvien references NhanVien(MaNV);
go
-- hóa đơn phiên phải có phiên, đơn quầy thì không
if not exists (select 1 from sys.check_constraints where name = 'ck_hoadon_loai_phien')
    alter table HoaDon add constraint ck_hoadon_loai_phien
        check ((LoaiHD = 'Phien' and MaPhien is not null) or (LoaiHD = 'Quay' and MaPhien is null));
-- một thẻ rung chỉ gắn với một đơn chưa giao
if not exists (select 1 from sys.indexes where object_id = object_id('HoaDon') and name = 'ux_hoadon_therung')
    create unique index ux_hoadon_therung on HoaDon(SoTheRung)
        where SoTheRung is not null and TrangThaiPhaChe in ('Cho', 'DangLam', 'Xong');
go

-- b4: giờ dự kiến khách về
if col_length('PhienSuDung', 'GioDuKienRa') is null
    alter table PhienSuDung add GioDuKienRa datetime2(0) null;
go

-- món bán trong ngày, báo cáo và xem hóa đơn lọc theo hai cột này
if not exists (select 1 from sys.indexes where object_id = object_id('HoaDon') and name = 'ix_hoadon_ngaylap')
    create index ix_hoadon_ngaylap on HoaDon(NgayLap);
if not exists (select 1 from sys.indexes where object_id = object_id('ChiTietHoaDon') and name = 'ix_chitiet_hoadon')
    create index ix_chitiet_hoadon on ChiTietHoaDon(MaHD);
go

-- ===== voucher: quản lý tạo theo đợt, mỗi phiếu một mã dùng một lần =====
if object_id('LoPhieu') is null
    create table LoPhieu (
        MaLo      int identity primary key,
        TenLo     nvarchar(100) not null,
        LoaiGiam  varchar(10)   not null constraint ck_lophieu_loai check (LoaiGiam in ('PhanTram', 'SoTien')),
        GiaTri    decimal(12,0) not null,
        NgayBD    date          not null,
        NgayKT    date          not null,
        DangBat   bit           not null constraint df_lophieu_bat default 1,
        MaNVTao   int           not null constraint fk_lophieu_nhanvien references NhanVien(MaNV),
        NgayTao   datetime2(0)  not null constraint df_lophieu_ngaytao default sysdatetime(),
        constraint ck_lophieu_giatri check (GiaTri > 0 and (LoaiGiam = 'SoTien' or GiaTri <= 100)),
        constraint ck_lophieu_ngay check (NgayKT >= NgayBD)
    );
go
if object_id('Phieu') is null
    create table Phieu (
        Ma      varchar(12)  not null primary key,
        MaLo    int          not null constraint fk_phieu_lo references LoPhieu(MaLo),
        MaHD    int          null constraint fk_phieu_hoadon references HoaDon(MaHD),
        NgayDung datetime2(0) null
    );
go
-- một hóa đơn chỉ dùng một phiếu
if not exists (select 1 from sys.indexes where object_id = object_id('Phieu') and name = 'ux_phieu_hoadon')
    create unique index ux_phieu_hoadon on Phieu(MaHD) where MaHD is not null;
go
-- kiểm tra một mã và tính số giảm cho hóa đơn @tong. luôn trả đúng một dòng; Loi null = dùng được.
create or alter function dbo.fn_phieu(@ma varchar(12), @luc datetime2(0), @tong decimal(12,0))
returns table
as
return
select l.MaLo, l.TenLo,
       cast(case when l.MaLo is null then 0
                 when l.LoaiGiam = 'PhanTram' then round(@tong * l.GiaTri / 100.0, 0)
                 when l.GiaTri < @tong then l.GiaTri else @tong end as decimal(12,0)) as TienGiam,
       case when p.Ma is null then 50034
            when p.MaHD is not null then 50035
            when l.DangBat = 0 or cast(@luc as date) not between l.NgayBD and l.NgayKT then 50036 end as Loi
from (select @ma as Ma) x
left join Phieu p on p.Ma = x.Ma
left join LoPhieu l on l.MaLo = p.MaLo;
go
create or alter procedure sp_xemphieu @ma varchar(12), @tong decimal(12,0)
as
begin
    set nocount on;
    declare @loi int = (select Loi from dbo.fn_phieu(@ma, sysdatetime(), @tong));
    if @loi is not null throw @loi, 'phieu', 1;
    select MaLo, TenLo, TienGiam from dbo.fn_phieu(@ma, sysdatetime(), @tong);
end
go
-- c4: kiểm tra người gọi là chủ quán đang hoạt động (dùng đầu mỗi thủ tục của chủ quán)
create or alter procedure sp_kiemtrachuquan @MaNVChu int
as
begin
    set nocount on;
    if not exists (select 1 from NhanVien where MaNV = @MaNVChu and MaVaiTro = 1 and TrangThai = 1)
        throw 50026, 'chuquan', 1;
end
go
-- @ma: mảng JSON các mã do app sinh, vd ["AB23CD45", ...]
create or alter procedure sp_taophieu
    @MaNVChu int, @ten nvarchar(100), @loai varchar(10), @giatri decimal(12,0), @ngaybd date, @ngaykt date, @ma nvarchar(max)
as
begin
    set nocount on;
    set xact_abort on;
    exec sp_kiemtrachuquan @MaNVChu;
    if nullif(ltrim(rtrim(@ten)), N'') is null or @loai is null or @loai not in ('PhanTram', 'SoTien')
       or @giatri is null or @giatri <= 0 or (@loai = 'PhanTram' and @giatri > 100)
       or @ngaybd is null or @ngaykt is null or @ngaykt < @ngaybd or isnull(isjson(@ma), 0) <> 1
        throw 50033, 'phieu', 1;
    declare @dong table (Ma nvarchar(100));
    insert @dong select value from openjson(@ma);
    if (select count(*) from @dong) not between 1 and 200
       or (select count(*) from @dong) <> (select count(distinct Ma) from @dong)
       or exists (select 1 from @dong where Ma is null or len(Ma) not between 4 and 12)
        throw 50033, 'phieu', 1;

    declare @malo int;
    begin tran;
        insert LoPhieu (TenLo, LoaiGiam, GiaTri, NgayBD, NgayKT, MaNVTao)
        values (ltrim(rtrim(@ten)), @loai, @giatri, @ngaybd, @ngaykt, @MaNVChu);
        set @malo = scope_identity();
        insert Phieu (Ma, MaLo) select Ma, @malo from @dong;
    commit;
    select @malo as MaLo;
end
go
create or alter procedure sp_batlophieu @MaNVChu int, @MaLo int, @bat bit
as
begin
    set nocount on;
    exec sp_kiemtrachuquan @MaNVChu;
    update LoPhieu set DangBat = @bat where MaLo = @MaLo;
    if @@rowcount = 0 throw 50033, 'phieu', 1;
end
go

-- kiểm tra nhân viên đang hoạt động (TrangThai = 1), dùng đầu các thủ tục bán hàng / check-in
create or alter procedure sp_kiemtranhanvien @MaNV int
as
begin
    set nocount on;
    if not exists (select 1 from NhanVien where MaNV = @MaNV and TrangThai = 1)
        throw 50041, 'nvngung', 1;
end
go

-- hủy lịch: như bản schema.sql, thêm kiểm tra nhân viên. @MaNV ở các thủ tục có "= null" để lời gọi cũ vẫn chạy; app luôn gửi.
create or alter procedure sp_HuyDat @MaDat int, @MaNV int = null
as
begin
    set nocount on;
    if @MaNV is not null exec sp_kiemtranhanvien @MaNV;
    update DatCho set TrangThai = 'DaHuy' where MaDat = @MaDat and TrangThai = 'DaDat';
    if @@rowcount = 0 throw 50008, 'Lich', 1;
end
go

-- b3: tạo đơn quầy trong một transaction: hóa đơn + món (giá lấy từ bảng Mon) + thanh toán + cấp thẻ rung.
-- @mon: json dạng [{"m":1,"sl":2,"gc":"ít đá"}, ...] (m = MaMon, sl = số lượng, gc = ghi chú, có thể bỏ)
-- @tongdaxem: số tiền (đã trừ voucher) nhân viên thấy trên màn hình; giá đổi giữa chừng thì từ chối (50013) như check-out.
create or alter procedure sp_taodonquay
    @MaNV int, @mon nvarchar(max), @hinhthuc nvarchar(30), @tongdaxem decimal(12,0), @maphieu varchar(12) = null
as
begin
    set nocount on;
    set xact_abort on;
    exec sp_kiemtranhanvien @MaNV;
    declare @mahd int, @the int, @tong decimal(12,0), @luc datetime2(0) = sysdatetime();
    declare @dong table (MaMon int, SoLuong int, GhiChu nvarchar(200));
    declare @giam decimal(12,0) = 0, @loi int;
    set @maphieu = nullif(ltrim(rtrim(@maphieu)), '');

    if @hinhthuc is null or @hinhthuc not in (N'TienMat', N'ChuyenKhoan', N'The') throw 50014, 'hinhthuc', 1;
    if isjson(@mon) <> 1 throw 50023, 'trong', 1;

    insert @dong (MaMon, SoLuong, GhiChu)
    select m, sl, nullif(ltrim(rtrim(gc)), N'')
    from openjson(@mon) with (m int '$.m', sl int '$.sl', gc nvarchar(200) '$.gc');
    if not exists (select 1 from @dong) throw 50023, 'trong', 1;
    if exists (select 1 from @dong d where d.SoLuong is null or d.SoLuong < 1
                  or not exists (select 1 from Mon m where m.MaMon = d.MaMon and m.DangBan = 1))
        throw 50024, 'mon', 1;

    begin tran;
    -- holdlock: giá món và đợt voucher không đổi được cho tới khi đơn ghi xong
    select @tong = sum(d.SoLuong * m.DonGia) from @dong d join Mon m with (holdlock) on m.MaMon = d.MaMon;
    if @maphieu is not null
    begin
        declare @dangbat bit = (select l.DangBat from Phieu p with (updlock, holdlock)
                                join LoPhieu l with (holdlock) on l.MaLo = p.MaLo where p.Ma = @maphieu);
        select @loi = Loi, @giam = TienGiam from dbo.fn_phieu(@maphieu, @luc, @tong);
        if @loi is not null throw @loi, 'phieu', 1;
        if @giam = 0 set @maphieu = null; -- không giảm được gì thì giữ mã cho lần sau
    end
    if @tong - @giam <> @tongdaxem throw 50013, 'tongdoi', 1;

        -- khóa riêng việc cấp thẻ: hai máy cùng tạo đơn thì máy sau chờ, không lấy trùng số
        exec sp_getapplock @Resource = 'StudyCafe_TheRung', @LockMode = 'Exclusive', @LockOwner = 'Transaction';
        select top 1 @the = n.so
        from (select top 30 row_number() over (order by (select null)) as so from sys.all_objects) n
        where not exists (select 1 from HoaDon h where h.SoTheRung = n.so and h.TrangThaiPhaChe in ('Cho', 'DangLam', 'Xong'))
        order by n.so;
        if @the is null throw 50022, 'hetthe', 1;

        insert HoaDon (MaPhien, LoaiHD, TienMon, GiamGia, TongTien, HinhThucTT, NgayLap, TrangThai, SoTheRung, TrangThaiPhaChe, MaNV)
        values (null, 'Quay', @tong, @giam, @tong - @giam, @hinhthuc, @luc, 'DaTT', @the, 'Cho', @MaNV);
        set @mahd = scope_identity();

        -- gạch mã trong cùng transaction; MaHD đã có = lượt khác vừa dùng mất
        if @maphieu is not null
        begin
            update Phieu set MaHD = @mahd, NgayDung = @luc where Ma = @maphieu and MaHD is null;
            if @@rowcount = 0 throw 50035, 'phieu', 1;
        end

        insert ChiTietHoaDon (MaHD, MaMon, SoLuong, DonGia, GhiChu)
        select @mahd, d.MaMon, d.SoLuong, m.DonGia, d.GhiChu from @dong d join Mon m on m.MaMon = d.MaMon;
    commit;

    select @mahd as MaHD, @the as SoTheRung, cast(@tong - @giam as decimal(12,0)) as TongTien;
end
go

-- b3: chuyển bước pha chế, chỉ được đi tới đúng bước kế tiếp: Cho → DangLam → Xong → DaGiao (thu hồi thẻ)
create or alter procedure sp_doitrangthaipha @MaHD int, @trangthai varchar(10), @MaNV int = null
as
begin
    set nocount on;
    if @MaNV is not null exec sp_kiemtranhanvien @MaNV;
    update HoaDon set TrangThaiPhaChe = @trangthai
    where MaHD = @MaHD and LoaiHD = 'Quay'
      and (   (TrangThaiPhaChe = 'Cho' and @trangthai = 'DangLam')
           or (TrangThaiPhaChe = 'DangLam' and @trangthai = 'Xong')
           or (TrangThaiPhaChe = 'Xong' and @trangthai = 'DaGiao'));
    if @@rowcount = 0 throw 50025, 'phache', 1;
end
go

-- b4: gia hạn phiên đang ngồi thêm @phut phút, tính từ giờ dự kiến về; chưa rõ hoặc đã quá giờ thì tính từ bây giờ.
-- chặn khi quá giờ đóng cửa (ca muộn nhất trong CaLam) hoặc đè lên lịch đặt kế tiếp của chỗ đó.
-- phiên nhận từ lịch đặt thì dời luôn giờ kết thúc lịch (DatCho.GioKT) để sơ đồ và lịch khớp nhau.
create or alter procedure sp_giahan @MaPhien int, @phut int, @MaNV int = null
as
begin
    set nocount on;
    set xact_abort on;
    if @MaNV is not null exec sp_kiemtranhanvien @MaNV;
    declare @macho int, @madat int, @cu datetime2(0), @moi datetime2(0), @dong datetime2(0),
            @now datetime2(0) = sysdatetime();
    if @phut is null or @phut < 1 or @phut > 240 throw 50002, 'Gio', 1;
    exec sp_capnhatkhongden; -- lịch khách không đến không được giữ chỗ nữa

    begin tran;
        select @macho = MaCho, @madat = MaDat, @cu = case when GioDuKienRa > @now then GioDuKienRa else @now end
        from PhienSuDung with (updlock, holdlock) where MaPhien = @MaPhien and TrangThai = 'DangDung';
        if @macho is null throw 50012, 'phien', 1;
        -- khóa dòng chỗ như sp_DatCho: không ai đặt chen vào chỗ này trong lúc đang gia hạn
        select @macho = MaCho from ChoNgoi with (updlock, holdlock) where MaCho = @macho;

        set @moi = dateadd(minute, @phut, @cu);
        select @dong = dateadd(second, datediff(second, cast('00:00' as time(0)), max(GioKT)), cast(cast(@now as date) as datetime2(0)))
        from CaLam;
        if @dong is not null and @moi > @dong throw 50020, 'dongcua', 1;

        if exists (select 1 from DatCho d
                   where d.MaCho = @macho and (@madat is null or d.MaDat <> @madat)
                     and d.TrangThai = 'DaDat' and d.GioBD < @moi and d.GioKT > @now)
            throw 50021, 'lichke', 1;

        update PhienSuDung set GioDuKienRa = @moi where MaPhien = @MaPhien;
        if @madat is not null update DatCho set GioKT = @moi where MaDat = @madat and GioKT < @moi;
    commit;
    select @moi as GioDuKienRa;
end
go

-- b4: sp_CheckIn bản upd1.2 = bản upd1.1 (lenhcosodulieu.sql) + ghi giờ dự kiến về.
--   phiên từ lịch đặt: giờ kết thúc lịch. vãng lai: @GioDuKienRa nhân viên chọn (null = chưa rõ).
--   tham số cũ giữ nguyên tên và thứ tự, @GioDuKienRa thêm ở cuối nên app và test cũ vẫn gọi được.
--   ngoài giờ mở cửa (CaLam) thì từ chối: 50044. chỗ đã đặt còn đang giữ cho lịch khác: 50009.
create or alter procedure sp_CheckIn
    @MaNV int, @MaCho int = null, @MaDat int = null, @SDT varchar(15) = null, @HoTen nvarchar(100) = null,
    @MaChoMoi int = null, @GioDuKienRa datetime2(0) = null
as
begin
    set nocount on;
    set xact_abort on;
    exec sp_kiemtranhanvien @MaNV;
    declare @mo time(0), @dong time(0), @gio time(0) = cast(sysdatetime() as time(0));
    select @mo = min(GioBD), @dong = max(GioKT) from CaLam;
    if @mo is not null and (@gio < @mo or @gio >= @dong) throw 50044, 'NgoaiGio', 1;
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
                update DatCho set MaCho = @MaChoMoi where MaDat = @MaDat;
                set @MaCho = @MaChoMoi;
            end
            -- đến sớm mà chỗ còn đang giữ cho lịch khác (kể cả chỗ đã đặt) thì chưa vào được; lỗi thì cả transaction bị hủy
            if exists (select 1 from DatCho d
                       where d.MaCho = @MaCho and d.MaDat <> @MaDat and d.TrangThai = 'DaDat'
                         and @now < d.GioKT and @giokt > d.GioBD)
            begin
                if @MaChoMoi is null throw 50009, 'CoLich', 1;
                throw 50005, 'TrungLich', 1;
            end
            set @GioDuKienRa = @giokt;
        end
        else if @GioDuKienRa is not null and @GioDuKienRa <= @now
            throw 50002, 'Gio', 1;
        -- shortcut: chỉ so trong cùng ngày; hẹn về qua nửa đêm không chặn ở đây (app không tạo được giờ đó)
        else if cast(@GioDuKienRa as date) = cast(@now as date) and cast(@GioDuKienRa as time(0)) > @dong
            throw 50045, 'QuaGioDong', 1;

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
            -- hẹn về muộn hơn lịch kế tiếp thì từ chối; chưa rõ giờ về (null) thì vẫn cho vào, app nhắc trả chỗ
            declare @ke datetime2(0) = (select min(GioBD) from DatCho
                                        where MaCho = @MaCho and TrangThai = 'DaDat' and GioBD < @GioDuKienRa);
            declare @giotra nvarchar(5) = convert(nvarchar(5), @ke, 108);
            if @ke is not null throw 50042, @giotra, 1;
            if nullif(@SDT, '') is not null exec sp_LayKhach @SDT, @HoTen, @makh output;
        end

        -- gói theo ngày miễn tiền chỗ chung nên chỉ cho ngồi một chỗ một lúc; khóa dòng khách để hai máy không cùng nhận.
        declare @khoakhach int = (select MaKH from KhachHang with (updlock, holdlock) where MaKH = @makh);
        if exists (select 1 from ChoNgoi where MaCho = @MaCho and Loai = 'Cho')
           and exists (select 1 from PhienSuDung p join ChoNgoi c on c.MaCho = p.MaCho
                       where p.MaKH = @makh and p.TrangThai = 'DangDung' and c.Loai = 'Cho')
           and exists (select 1 from DangKyGoi where MaKH = @makh and GioConLai is null
                       and cast(@now as date) between NgayBD and NgayHetHan)
            throw 50046, 'GoiNgay', 1;

        insert PhienSuDung (MaCho, MaNV, MaKH, MaDat, GioDuKienRa) values (@MaCho, @MaNV, @makh, @MaDat, @GioDuKienRa);
        set @maphien = scope_identity();
        insert HoaDon (MaPhien) values (@maphien);
        if @MaDat is not null update DatCho set TrangThai = 'DaNhan' where MaDat = @MaDat;
    commit;
    select @maphien as MaPhien;
end
go

-- bản sp_DatCho cập nhật (ghi đè bản trong schema.sql):
--   1. chặn đặt ngoài giờ mở cửa (CaLam: min(GioBD)..max(GioKT)) → lỗi 50040.
--   2. chặn đặt chồng lên khách đang ngồi: @GioBD sớm hơn mốc muộn hơn giữa (now + 30 phút) và GioDuKienRa → lỗi 50006.
--   3. giờ bắt đầu và kết thúc phải đúng mốc 30 phút → lỗi 50043.
create or alter procedure sp_DatCho
    @MaDat int = null, @MaCho int, @SDT varchar(15), @HoTen nvarchar(100),
    @GioBD datetime2(0), @GioKT datetime2(0), @SoNguoi int, @MaNV int = null
as
begin
    set nocount on;
    set xact_abort on;
    if @MaNV is not null exec sp_kiemtranhanvien @MaNV;
    exec sp_capnhatkhongden;
    begin tran;
        declare @succhua int, @makh int, @makhcu int, @now datetime2(0) = sysdatetime(),
                @mo time(0), @dong time(0);
        -- khóa dòng chỗ ngồi: hai máy cùng đặt một chỗ phải xếp hàng
        select @succhua = SoNguoiToiDa from ChoNgoi with (updlock, holdlock) where MaCho = @MaCho and HoatDong = 1;
        if @succhua is null throw 50001, 'Cho', 1;
        if @GioKT <= @GioBD or cast(@GioKT as date) <> cast(@GioBD as date) throw 50002, 'Gio', 1;
        if @GioBD < dateadd(minute, -1, @now) throw 50003, 'QuaKhu', 1;
        if cast(@GioBD as date) > dateadd(day, 14, cast(@now as date)) throw 50019, 'QuaXa', 1;
        if @SoNguoi < 1 or @SoNguoi > @succhua throw 50004, 'SucChua', 1;

        select @mo = min(GioBD), @dong = max(GioKT) from CaLam;
        if @mo is not null and (cast(@GioBD as time(0)) < @mo or cast(@GioKT as time(0)) > @dong)
            throw 50040, 'NgoaiGio', 1;
        if datediff(second, cast(@GioBD as date), @GioBD) % 1800 <> 0 or datediff(second, cast(@GioKT as date), @GioKT) % 1800 <> 0
            throw 50043, 'Moc30', 1;

        -- trùng khi: batdaumoi < ketthuccu và ketthucmoi > batdaucu (chạm đầu mút vẫn hợp lệ)
        if exists (select 1 from DatCho d
                   where d.MaCho = @MaCho and (@MaDat is null or d.MaDat <> @MaDat)
                     and (d.TrangThai = 'DaDat'
                          or exists (select 1 from PhienSuDung p where p.MaDat = d.MaDat and p.TrangThai = 'DangDung'))
                     and @GioBD < d.GioKT and @GioKT > d.GioBD)
            throw 50005, 'TrungLich', 1;

        if exists (select 1 from PhienSuDung p
                   where p.MaCho = @MaCho and p.TrangThai = 'DangDung'
                     and (@GioBD < dateadd(minute, 30, @now) or @GioBD < p.GioDuKienRa))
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

/* =====================================================================================================
   giai đoạn c – vai trò, nhân viên, gói và khuyến mãi
     c1  NhanVien.PinHash (+ đếm sai PIN): đăng nhập quầy bằng PIN, sai 5 lần liên tiếp khóa 1 phút
     c2  ChamCong: vào ca / tan ca
     c3  khách hàng: thêm khách, sửa tên
     c4  thủ tục của chủ quán (nhân viên, PIN, phân ca, thực đơn, khuyến mãi) tự kiểm tra MaVaiTro = 1
     c5  bán gói (ghi doanh thu vào HoaDon loại 'Goi'), khuyến mãi tự chọn khi xem và chốt hóa đơn
   doanh thu bán gói ghi vào HoaDon (LoaiHD = 'Goi', TongTien = giá gói) thay vì bảng riêng:
     mọi báo cáo doanh thu (dashboard, thống kê) chỉ cần cộng một bảng, có sẵn HinhThucTT, NgayLap, MaNV.
   mã lỗi mới (app dịch trong Db.Describe):
     50026 chỉ chủ quán được làm              50027 PIN đang bị khóa (sai 5 lần)
     50028 đã vào ca, chưa tan ca             50029 chưa vào ca nên chưa tan ca được
     50030 số điện thoại đã có khách khác     50031 tên đăng nhập đã có
     50032 không tự ngừng tài khoản của mình  50033 dữ liệu nhập không hợp lệ
     50039 mật khẩu đang bị khóa (sai 5 lần)
     50040 khung giờ đặt ngoài giờ mở cửa    50041 nhân viên đã ngừng hoạt động
     50043 giờ đặt không đúng mốc 30 phút    50044 check-in ngoài giờ mở cửa
     50045 hẹn về sau giờ đóng cửa           50046 khách có gói theo ngày đang ngồi chỗ khác
     50047 tên món đã có                     50048 khách đang ngồi nhiều chỗ, chưa bán gói theo ngày được
   ===================================================================================================== */

-- c1: PIN quầy
if col_length('NhanVien', 'PinHash') is null alter table NhanVien add PinHash varchar(200) null;
if col_length('NhanVien', 'SoLanSaiPin') is null
    alter table NhanVien add SoLanSaiPin int not null constraint df_nhanvien_saipin default 0;
if col_length('NhanVien', 'KhoaPinDen') is null alter table NhanVien add KhoaPinDen datetime2(0) null;
-- khóa tạm khi sai mật khẩu, bộ đếm riêng với PIN
if col_length('NhanVien', 'SoLanSaiMK') is null
    alter table NhanVien add SoLanSaiMK int not null constraint df_nhanvien_saimk default 0;
if col_length('NhanVien', 'KhoaMKDen') is null alter table NhanVien add KhoaMKDen datetime2(0) null;
go
-- PIN dùng thử (đổi trước khi dùng thật): nhân viên 1234, chủ quán 9999. Băm PBKDF2 như mật khẩu.
update NhanVien set PinHash = '100000.zULsh22x7FIul4eUJ9ggtw==.gDkvr1PJ/p+KQkXCdt8wbws0GzHFl0yyCipI/vZpxsU='
where TenDangNhap = 'nhanvien' and PinHash is null;
update NhanVien set PinHash = '100000.VU0QVW7uZVG45jhnhlfOPg==.3GB9m/nznNVLDVTLgC4/h37x2p6HUTlXCy5YLE/Cmq4='
where TenDangNhap = 'chuquan' and PinHash is null;
go

-- ghi nhận kết quả nhập PIN (app so băm, database giữ bộ đếm). đang bị khóa thì từ chối kể cả PIN đúng.
-- sai 5 lần liên tiếp → khóa 1 phút. trả về số lần sai hiện tại (0 khi đúng).
create or alter procedure sp_ghinhanpin @MaNV int, @dung bit
as
begin
    set nocount on;
    set xact_abort on;
    declare @khoa datetime2(0), @sai int, @now datetime2(0) = sysdatetime();
    begin tran;
        select @khoa = KhoaPinDen, @sai = SoLanSaiPin
        from NhanVien with (updlock, holdlock) where MaNV = @MaNV and TrangThai = 1 and PinHash is not null;
        if @sai is null throw 50033, 'nhanvien', 1;
        if @khoa > @now throw 50027, 'khoapin', 1;
        if @dung = 1 set @sai = 0 else set @sai = @sai + 1;
        update NhanVien
        set SoLanSaiPin = case when @sai >= 5 then 0 else @sai end,
            KhoaPinDen = case when @sai >= 5 then dateadd(minute, 1, @now) else null end
        where MaNV = @MaNV;
    commit;
    select @sai as SoLanSai;
end
go

-- ghi nhận kết quả nhập mật khẩu, cùng luật với sp_ghinhanpin
create or alter procedure sp_ghinhanmatkhau @MaNV int, @dung bit
as
begin
    set nocount on;
    set xact_abort on;
    declare @khoa datetime2(0), @sai int, @now datetime2(0) = sysdatetime();
    begin tran;
        select @khoa = KhoaMKDen, @sai = SoLanSaiMK
        from NhanVien with (updlock, holdlock) where MaNV = @MaNV and TrangThai = 1;
        if @sai is null throw 50033, 'nhanvien', 1;
        if @khoa > @now throw 50039, 'khoamatkhau', 1;
        if @dung = 1 set @sai = 0 else set @sai = @sai + 1;
        update NhanVien
        set SoLanSaiMK = case when @sai >= 5 then 0 else @sai end,
            KhoaMKDen = case when @sai >= 5 then dateadd(minute, 1, @now) else null end
        where MaNV = @MaNV;
    commit;
    select @sai as SoLanSai;
end
go

-- c2: chấm công
if object_id('ChamCong') is null
    create table ChamCong (
        MaCC   int identity primary key,
        MaNV   int          not null references NhanVien,
        Ngay   date         not null,
        GioVao datetime2(0) not null,
        GioRa  datetime2(0) null,
        constraint ck_chamcong_gio check (GioRa is null or GioRa >= GioVao)
    );
go
-- mỗi nhân viên chỉ có một lượt đang làm (chưa tan ca)
if not exists (select 1 from sys.indexes where object_id = object_id('ChamCong') and name = 'ux_chamcong_dangmo')
    create unique index ux_chamcong_dangmo on ChamCong(MaNV) where GioRa is null;
go

create or alter procedure sp_vaoca @MaNV int
as
begin
    set nocount on;
    set xact_abort on;
    declare @now datetime2(0) = sysdatetime();
    begin tran;
        if not exists (select 1 from NhanVien with (updlock, holdlock) where MaNV = @MaNV and TrangThai = 1)
            throw 50033, 'nhanvien', 1;
        if exists (select 1 from ChamCong where MaNV = @MaNV and GioRa is null) throw 50028, 'daVaoCa', 1;
        insert ChamCong (MaNV, Ngay, GioVao) values (@MaNV, cast(@now as date), @now);
    commit;
end
go

create or alter procedure sp_tanca @MaNV int
as
begin
    set nocount on;
    update ChamCong set GioRa = sysdatetime() where MaNV = @MaNV and GioRa is null;
    if @@rowcount = 0 throw 50029, 'chuaVaoCa', 1;
end
go

-- c3: khách hàng
create or alter procedure sp_themkhach @SDT varchar(15), @HoTen nvarchar(100), @MaNV int = null
as
begin
    set nocount on;
    set xact_abort on;
    if @MaNV is not null exec sp_kiemtranhanvien @MaNV;
    declare @makh int;
    if @SDT is null or len(@SDT) < 8 or @SDT like '%[^0-9]%' throw 50011, 'SDT', 1;
    if nullif(ltrim(rtrim(@HoTen)), N'') is null throw 50007, 'HoTen', 1;
    begin tran;
        if exists (select 1 from KhachHang with (updlock, holdlock) where SDT = @SDT) throw 50030, 'trungSDT', 1;
        insert KhachHang (HoTen, SDT) values (ltrim(rtrim(@HoTen)), @SDT);
        set @makh = scope_identity();
    commit;
    select @makh as MaKH;
end
go

create or alter procedure sp_suakhach @MaKH int, @HoTen nvarchar(100), @MaNV int = null
as
begin
    set nocount on;
    if @MaNV is not null exec sp_kiemtranhanvien @MaNV;
    if nullif(ltrim(rtrim(@HoTen)), N'') is null throw 50007, 'HoTen', 1;
    update KhachHang set HoTen = ltrim(rtrim(@HoTen)) where MaKH = @MaKH;
    if @@rowcount = 0 throw 50033, 'khach', 1;
end
go


-- thêm (@MaNV null) hoặc sửa nhân viên. @MatKhauHash null khi sửa = giữ mật khẩu cũ.
create or alter procedure sp_luunhanvien
    @MaNVChu int, @MaNV int = null, @HoTen nvarchar(100), @SDT varchar(15) = null, @TenDangNhap varchar(50),
    @MatKhauHash varchar(200) = null, @MaVaiTro int, @TrangThai bit
as
begin
    set nocount on;
    set xact_abort on;
    exec sp_kiemtrachuquan @MaNVChu;
    if nullif(ltrim(rtrim(@HoTen)), N'') is null or nullif(ltrim(rtrim(@TenDangNhap)), '') is null
       or @MaVaiTro not in (1, 2) or @TrangThai is null
       or (nullif(@SDT, '') is not null and (len(@SDT) < 8 or @SDT like '%[^0-9]%'))
        throw 50033, 'nhanvien', 1;
    if @MaNV = @MaNVChu and (@TrangThai = 0 or @MaVaiTro <> 1) throw 50032, 'tuNgung', 1;
    begin tran;
        if exists (select 1 from NhanVien with (updlock, holdlock)
                   where TenDangNhap = ltrim(rtrim(@TenDangNhap)) and (@MaNV is null or MaNV <> @MaNV))
            throw 50031, 'trungTen', 1;
        if @MaNV is null
        begin
            if @MatKhauHash is null throw 50033, 'matkhau', 1;
            insert NhanVien (MaVaiTro, HoTen, SDT, TenDangNhap, MatKhauHash, TrangThai)
            values (@MaVaiTro, ltrim(rtrim(@HoTen)), nullif(@SDT, ''), ltrim(rtrim(@TenDangNhap)), @MatKhauHash, @TrangThai);
            set @MaNV = scope_identity();
        end
        else
        begin
            update NhanVien
            set MaVaiTro = @MaVaiTro, HoTen = ltrim(rtrim(@HoTen)), SDT = nullif(@SDT, ''),
                TenDangNhap = ltrim(rtrim(@TenDangNhap)), MatKhauHash = isnull(@MatKhauHash, MatKhauHash), TrangThai = @TrangThai,
                -- đặt mật khẩu mới thì mở khóa luôn
                SoLanSaiMK = case when @MatKhauHash is null then SoLanSaiMK else 0 end,
                KhoaMKDen = case when @MatKhauHash is null then KhoaMKDen end
            where MaNV = @MaNV;
            if @@rowcount = 0 throw 50033, 'nhanvien', 1;
            -- đã nghỉ thì không tự tan ca được nữa: chốt luôn lượt đang mở
            if @TrangThai = 0 update ChamCong set GioRa = sysdatetime() where MaNV = @MaNV and GioRa is null;
        end
    commit;
    select @MaNV as MaNV;
end
go

-- quản lý chốt giờ ra cho người quên tan ca
create or alter procedure sp_chottanca @MaNVChu int, @MaNV int, @GioRa datetime2(0)
as
begin
    set nocount on;
    exec sp_kiemtrachuquan @MaNVChu;
    update ChamCong set GioRa = @GioRa
    where MaNV = @MaNV and GioRa is null and @GioRa between GioVao and sysdatetime();
    if @@rowcount = 0 throw 50033, 'giora', 1;
end
go

-- đặt lại PIN (app kiểm tra PIN 4–6 số rồi gửi chuỗi băm), mở khóa luôn
create or alter procedure sp_datpin @MaNVChu int, @MaNV int, @PinHash varchar(200)
as
begin
    set nocount on;
    exec sp_kiemtrachuquan @MaNVChu;
    if nullif(@PinHash, '') is null throw 50033, 'pin', 1;
    update NhanVien set PinHash = @PinHash, SoLanSaiPin = 0, KhoaPinDen = null where MaNV = @MaNV;
    if @@rowcount = 0 throw 50033, 'nhanvien', 1;
end
go

-- bật (@co = 1) / tắt một ca của nhân viên trong một ngày
create or alter procedure sp_phanca @MaNVChu int, @MaNV int, @MaCa int, @Ngay date, @co bit
as
begin
    set nocount on;
    set xact_abort on;
    exec sp_kiemtrachuquan @MaNVChu;
    -- cùng khóa với sp_doichieuca: chốt và đổi ca của một người trong một ngày phải lần lượt
    begin tran;
    declare @khoa nvarchar(60) = concat(N'StudyCafe_Ca_', @MaNV, N'_', convert(char(8), @Ngay, 112));
    exec sp_getapplock @Resource = @khoa, @LockMode = 'Exclusive', @LockOwner = 'Transaction';
    if not exists (select 1 from NhanVien where MaNV = @MaNV and TrangThai = 1)
       or not exists (select 1 from CaLam where MaCa = @MaCa) or @Ngay is null
        throw 50033, 'phanca', 1;
    -- đã chốt tiền ngày đó thì không đổi nữa: đơn sẽ nhảy ca và số đã chốt sai
    if exists (select 1 from DoiChieuCa where MaNV = @MaNV and Ngay = @Ngay)
       and @co <> (select count(*) from PhanCa where MaNV = @MaNV and MaCa = @MaCa and Ngay = @Ngay)
        throw 50037, 'dachot', 1;
    if @co = 1 and not exists (select 1 from PhanCa where MaNV = @MaNV and MaCa = @MaCa and Ngay = @Ngay)
        insert PhanCa (MaNV, MaCa, Ngay) values (@MaNV, @MaCa, @Ngay);
    if @co = 0 delete PhanCa where MaNV = @MaNV and MaCa = @MaCa and Ngay = @Ngay;
    commit;
end
go

-- thêm (@MaMon null) hoặc sửa món; ngừng bán = @DangBan 0 (không xóa vì hóa đơn cũ còn tham chiếu)
create or alter procedure sp_luumon
    @MaNVChu int, @MaMon int = null, @MaLoai int, @TenMon nvarchar(100), @DonGia decimal(12,0),
    @HinhAnh varchar(100) = null, @DangBan bit
as
begin
    set nocount on;
    set xact_abort on;
    exec sp_kiemtrachuquan @MaNVChu;
    if nullif(ltrim(rtrim(@TenMon)), N'') is null or @DonGia is null or @DonGia < 0 or @DangBan is null
       or not exists (select 1 from LoaiMon where MaLoai = @MaLoai)
        throw 50033, 'mon', 1;
    begin tran;
    -- chỉ xét khi thêm hoặc đổi tên: món đã lỡ trùng từ trước vẫn sửa giá, ngừng bán được
    if exists (select 1 from Mon with (updlock, holdlock) where TenMon = ltrim(rtrim(@TenMon)) and (@MaMon is null or MaMon <> @MaMon))
       and not exists (select 1 from Mon where MaMon = @MaMon and TenMon = ltrim(rtrim(@TenMon)))
        throw 50047, 'trungMon', 1;
    if @MaMon is null
    begin
        insert Mon (MaLoai, TenMon, DonGia, DangBan, HinhAnh)
        values (@MaLoai, ltrim(rtrim(@TenMon)), @DonGia, @DangBan, nullif(ltrim(rtrim(@HinhAnh)), ''));
        set @MaMon = scope_identity();
    end
    else
    begin
        update Mon set MaLoai = @MaLoai, TenMon = ltrim(rtrim(@TenMon)), DonGia = @DonGia, DangBan = @DangBan,
                       HinhAnh = nullif(ltrim(rtrim(@HinhAnh)), '')
        where MaMon = @MaMon;
        if @@rowcount = 0 throw 50033, 'mon', 1;
    end
    commit;
    select @MaMon as MaMon;
end
go

-- c5: bán gói. doanh thu ghi vào HoaDon loại 'Goi'
declare @ck nvarchar(max) = (select definition from sys.check_constraints where name = 'ck_hoadon_loaihd');
if @ck is not null and @ck not like '%Goi%'
begin
    alter table HoaDon drop constraint ck_hoadon_loaihd;
    alter table HoaDon add constraint ck_hoadon_loaihd check (LoaiHD in ('Phien', 'Quay', 'Goi'));
end
set @ck = (select definition from sys.check_constraints where name = 'ck_hoadon_loai_phien');
if @ck is not null and @ck not like '%Goi%'
begin
    alter table HoaDon drop constraint ck_hoadon_loai_phien;
    alter table HoaDon add constraint ck_hoadon_loai_phien
        check ((LoaiHD = 'Phien' and MaPhien is not null) or (LoaiHD in ('Quay', 'Goi') and MaPhien is null));
end
if col_length('DangKyGoi', 'MaHD') is null
    alter table DangKyGoi add MaHD int null constraint fk_dangkygoi_hoadon references HoaDon(MaHD);
go

-- khách theo SĐT (khách mới thì cần họ tên, như đặt chỗ). NgayHetHan = hôm nay + SoNgayHL, GioConLai = SoGio
-- (gói theo ngày: null). @tongdaxem: giá nhân viên thấy trên màn hình.
create or alter procedure sp_bangoi
    @MaNV int, @SDT varchar(15), @HoTen nvarchar(100), @MaGoi int, @hinhthuc nvarchar(30), @tongdaxem decimal(12,0)
as
begin
    set nocount on;
    set xact_abort on;
    exec sp_kiemtranhanvien @MaNV;
    declare @gia decimal(12,0), @songay int, @sogio int, @mahd int, @madk int, @MaKH int,
            @now datetime2(0) = sysdatetime(), @homnay date = cast(sysdatetime() as date);
    if @hinhthuc is null or @hinhthuc not in (N'TienMat', N'ChuyenKhoan', N'The') throw 50014, 'hinhthuc', 1;
    select @gia = Gia, @songay = SoNgayHL, @sogio = SoGio from GoiThanhVien where MaGoi = @MaGoi;
    if @gia is null throw 50033, 'goi', 1;
    if @gia <> @tongdaxem throw 50013, 'tongdoi', 1;
    begin tran;
        exec sp_LayKhach @SDT, @HoTen, @MaKH output;
        -- đang ngồi từ hai chỗ chung mà mua gói theo ngày thì chỗ nào cũng thành miễn phí (cùng luật 50046 ở sp_CheckIn)
        if @sogio is null and (select count(*) from PhienSuDung p join ChoNgoi c on c.MaCho = p.MaCho
                               where p.MaKH = @MaKH and p.TrangThai = 'DangDung' and c.Loai = 'Cho') > 1
            throw 50048, 'NhieuCho', 1;
        insert HoaDon (MaPhien, LoaiHD, TienMon, TongTien, HinhThucTT, NgayLap, TrangThai, MaNV)
        values (null, 'Goi', 0, @gia, @hinhthuc, @now, 'DaTT', @MaNV);
        set @mahd = scope_identity();
        insert DangKyGoi (MaKH, MaGoi, NgayBD, NgayHetHan, GioConLai, MaHD)
        values (@MaKH, @MaGoi, @homnay, dateadd(day, @songay, @homnay), @sogio, @mahd);
        set @madk = scope_identity();
    commit;
    select @madk as MaDK, @mahd as MaHD;
end
go

-- c5: khuyến mãi
if object_id('KhuyenMai') is null
    create table KhuyenMai (
        MaKM         int identity primary key,
        TenKM        nvarchar(100) not null,
        LoaiGiam     varchar(10)   not null constraint ck_khuyenmai_loai check (LoaiGiam in ('PhanTram', 'SoTien')),
        GiaTri       decimal(12,0) not null,
        ApDung       varchar(10)   not null constraint ck_khuyenmai_apdung check (ApDung in ('Mon', 'Cho', 'TongHD')),
        ChiThanhVien bit           not null constraint df_khuyenmai_tv default 0,
        GioBD        time(0)       null,                    -- null = cả ngày
        GioKT        time(0)       null,
        NgayBD       date          not null,
        NgayKT       date          not null,
        DonToiThieu  decimal(12,0) not null constraint df_khuyenmai_toithieu default 0,
        DangBat      bit           not null constraint df_khuyenmai_bat default 1,
        constraint ck_khuyenmai_giatri check (GiaTri > 0 and (LoaiGiam = 'SoTien' or GiaTri <= 100)),
        constraint ck_khuyenmai_ngay check (NgayKT >= NgayBD),
        constraint ck_khuyenmai_gio check ((GioBD is null and GioKT is null) or (GioBD is not null and GioKT is not null and GioKT > GioBD)),
        constraint ck_khuyenmai_toithieu check (DonToiThieu >= 0)
    );
go
if col_length('HoaDon', 'MaKM') is null
    alter table HoaDon add MaKM int null constraint fk_hoadon_khuyenmai references KhuyenMai(MaKM);
if col_length('HoaDon', 'TienKM') is null
    alter table HoaDon add TienKM decimal(12,0) not null constraint df_hoadon_tienkm default 0;
go
-- khuyến mãi mẫu, để TẮT: chủ quán bật trong trang Gói & khuyến mãi (bật sẵn sẽ đổi số tiền hóa đơn đang có)
if not exists (select 1 from KhuyenMai)
    insert KhuyenMai (TenKM, LoaiGiam, GiaTri, ApDung, ChiThanhVien, GioBD, GioKT, NgayBD, NgayKT, DonToiThieu, DangBat)
    values (N'Giờ vàng 14–17h: giảm 10% tiền món', 'PhanTram', 10, 'Mon', 0, '14:00', '17:00',
            cast(sysdatetime() as date), dateadd(year, 1, cast(sysdatetime() as date)), 0, 0),
           (N'Thành viên: giảm 20.000đ, hóa đơn từ 100.000đ', 'SoTien', 20000, 'TongHD', 1, null, null,
            cast(sysdatetime() as date), dateadd(year, 1, cast(sysdatetime() as date)), 100000, 0);
go

-- thêm (@MaKM null) hoặc sửa khuyến mãi
create or alter procedure sp_luukhuyenmai
    @MaNVChu int, @MaKM int = null, @TenKM nvarchar(100), @LoaiGiam varchar(10), @GiaTri decimal(12,0),
    @ApDung varchar(10), @ChiThanhVien bit, @GioBD time(0) = null, @GioKT time(0) = null,
    @NgayBD date, @NgayKT date, @DonToiThieu decimal(12,0) = 0, @DangBat bit
as
begin
    set nocount on;
    exec sp_kiemtrachuquan @MaNVChu;
    if nullif(ltrim(rtrim(@TenKM)), N'') is null or @LoaiGiam not in ('PhanTram', 'SoTien') or @ApDung not in ('Mon', 'Cho', 'TongHD')
       or @GiaTri is null or @GiaTri <= 0 or (@LoaiGiam = 'PhanTram' and @GiaTri > 100)
       or @NgayBD is null or @NgayKT is null or @NgayKT < @NgayBD
       or not ((@GioBD is null and @GioKT is null) or (@GioBD is not null and @GioKT is not null and @GioKT > @GioBD))
       or isnull(@DonToiThieu, -1) < 0 or @ChiThanhVien is null or @DangBat is null
        throw 50033, 'khuyenmai', 1;
    if @MaKM is null
    begin
        insert KhuyenMai (TenKM, LoaiGiam, GiaTri, ApDung, ChiThanhVien, GioBD, GioKT, NgayBD, NgayKT, DonToiThieu, DangBat)
        values (ltrim(rtrim(@TenKM)), @LoaiGiam, @GiaTri, @ApDung, @ChiThanhVien, @GioBD, @GioKT, @NgayBD, @NgayKT, @DonToiThieu, @DangBat);
        set @MaKM = scope_identity();
    end
    else
    begin
        update KhuyenMai
        set TenKM = ltrim(rtrim(@TenKM)), LoaiGiam = @LoaiGiam, GiaTri = @GiaTri, ApDung = @ApDung, ChiThanhVien = @ChiThanhVien,
            GioBD = @GioBD, GioKT = @GioKT, NgayBD = @NgayBD, NgayKT = @NgayKT, DonToiThieu = @DonToiThieu, DangBat = @DangBat
        where MaKM = @MaKM;
        if @@rowcount = 0 throw 50033, 'khuyenmai', 1;
    end
    select @MaKM as MaKM;
end
go

-- chọn MỘT khuyến mãi hợp lệ giảm nhiều nhất cho một phiên (không cộng dồn). dùng chung cho xem và chốt hóa đơn.
-- hợp lệ: đang bật, trong ngày và khung giờ, tạm tính (tiền chỗ + tiền món) >= đơn tối thiểu,
--         khuyến mãi chỉ cho thành viên thì khách phải có gói còn hạn. số giảm không vượt phần được áp dụng.
create or alter function dbo.fn_khuyenmai(@maphien int, @luc datetime2(0), @tiencho decimal(12,0), @tienmon decimal(12,0))
returns table
as
return
select top 1 x.MaKM, x.TenKM, x.TienGiam
from (
    select km.MaKM, km.TenKM,
           cast(case when km.LoaiGiam = 'PhanTram' then round(cs.coso * km.GiaTri / 100.0, 0)
                     when km.GiaTri < cs.coso then km.GiaTri else cs.coso end as decimal(12,0)) as TienGiam
    from KhuyenMai km
    cross apply (select case km.ApDung when 'Mon' then @tienmon when 'Cho' then @tiencho
                                       else @tiencho + @tienmon end as coso) cs
    where km.DangBat = 1
      and cast(@luc as date) between km.NgayBD and km.NgayKT
      and (km.GioBD is null or (cast(@luc as time(0)) >= km.GioBD and cast(@luc as time(0)) < km.GioKT))
      and @tiencho + @tienmon >= km.DonToiThieu
      and (km.ChiThanhVien = 0 or exists (
            select 1 from PhienSuDung ps join DangKyGoi dk on dk.MaKH = ps.MaKH
            where ps.MaPhien = @maphien and cast(@luc as date) between dk.NgayBD and dk.NgayHetHan
              and (dk.GioConLai is null or dk.GioConLai > 0)))
) x
where x.TienGiam > 0
order by x.TienGiam desc, x.MaKM;
go

-- xem trước hóa đơn: như bản upd1.1, thêm 3 cột khuyến mãi ở cuối (MaKM, TenKM, TienKM)
create or alter procedure sp_xemhoadon @maphien int
as
begin
    set nocount on;
    if not exists (select 1 from PhienSuDung where MaPhien = @maphien and TrangThai = 'DangDung')
        throw 50012, 'phien', 1;
    declare @luc datetime2(0) = sysdatetime();

    -- tiền món tính lại từ chi tiết, không tin con số đang lưu
    select x.MaPhien, x.MaHD, x.TenCho, kh.HoTen, x.GioVao, @luc as luc,
           x.phutngoi, x.phuttinh, x.GiaGio, x.TienCho, m.TienMon,
           x.MaDK, x.TenGoi, x.giocon, x.giotrugoi,
           km.MaKM, km.TenKM, isnull(km.TienGiam, 0) as TienKM
    from dbo.fn_tinhtien(@maphien, @luc) x
    join PhienSuDung ps on ps.MaPhien = x.MaPhien
    left join KhachHang kh on kh.MaKH = ps.MaKH
    cross apply (select isnull(sum(ct.SoLuong * ct.DonGia), 0) as TienMon from ChiTietHoaDon ct where ct.MaHD = x.MaHD) m
    outer apply dbo.fn_khuyenmai(@maphien, @luc, x.TienCho, m.TienMon) km;
end
go

-- chốt hóa đơn: mỗi hóa đơn một loại giảm: voucher (@maphieu) hoặc khuyến mãi tự động. GiamGia lưu số đã giảm,
-- TienKM chỉ lưu phần khuyến mãi. giảm tay đã bỏ: @giamgia giữ lại để lời gọi cũ không gãy, khác 0 thì từ chối.
create or alter procedure sp_chothoadon
    @maphien int, @manv int, @hinhthuc nvarchar(30), @giamgia decimal(12,0) = 0, @tongdaxem decimal(12,0),
    @maphieu varchar(12) = null
as
begin
    set nocount on;
    set xact_abort on;
    exec sp_kiemtranhanvien @manv;
    declare @luc datetime2(0) = sysdatetime();
    declare @mahd int, @tiencho decimal(12,0), @tienmon decimal(12,0), @madk int,
            @giocon decimal(6,1), @giotru decimal(6,1), @makm int, @tienkm decimal(12,0) = 0,
            @tienphieu decimal(12,0) = 0, @loi int;
    set @maphieu = nullif(ltrim(rtrim(@maphieu)), '');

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

        if @giamgia is null or @giamgia <> 0
            throw 50015, 'GiamGia', 1;

        if @maphieu is null
            select @makm = MaKM, @tienkm = TienGiam from dbo.fn_khuyenmai(@maphien, @luc, @tiencho, @tienmon);
        else
        begin
            select @loi = Loi, @tienphieu = TienGiam from dbo.fn_phieu(@maphieu, @luc, @tiencho + @tienmon);
            if @loi is not null throw @loi, 'phieu', 1;
            if @tienphieu = 0 set @maphieu = null; -- hóa đơn 0đ: giữ mã cho lần sau
        end
        set @tienkm = isnull(@tienkm, 0);

        if @tiencho + @tienmon - @tienkm - @tienphieu <> @tongdaxem
            throw 50013, 'tongdoi', 1;

        -- chỉ gói theo giờ mới bị trừ giờ; điều kiện >= chặn trừ âm khi hai phiên cùng khách chốt cùng lúc
        if @madk is not null and @giocon is not null and @giotru > 0
        begin
            update DangKyGoi set GioConLai = GioConLai - @giotru
            where MaDK = @madk and GioConLai >= @giotru;
            if @@rowcount = 0 throw 50016, 'goi', 1;
        end

        update HoaDon
        set TienCho = @tiencho, GiamGia = @tienkm + @tienphieu, TongTien = @tiencho + @tienmon - @tienkm - @tienphieu,
            MaKM = @makm, TienKM = @tienkm, HinhThucTT = @hinhthuc, NgayLap = @luc, TrangThai = 'DaTT', MaNV = @manv
        where MaHD = @mahd;

        if @maphieu is not null
        begin
            update Phieu set MaHD = @mahd, NgayDung = @luc where Ma = @maphieu and MaHD is null;
            if @@rowcount = 0 throw 50035, 'phieu', 1;
        end

        update PhienSuDung
        set GioRa = @luc, TrangThai = 'DaDong', MaDK = @madk
        where MaPhien = @maphien;
    commit;

    select @mahd as MaHD, @luc as luc;
end
go

-- ===== đối chiếu ca: mỗi đơn đã thanh toán của một nhân viên trong ngày thuộc ca được phân nào =====
-- ca được phân có giờ bắt đầu gần nhất trước giờ bán; bán trước ca đầu thì tính vào ca đầu; không được phân ca thì MaCa null.
create or alter function dbo.fn_donca(@ngay date)
returns table
as
return
select h.MaHD, h.MaNV, c.MaCa, h.HinhThucTT, h.TongTien
from HoaDon h
outer apply (
    select top 1 pc.MaCa
    from PhanCa pc join CaLam cl on cl.MaCa = pc.MaCa
    where pc.MaNV = h.MaNV and pc.Ngay = @ngay
    order by case when cl.GioBD <= cast(h.NgayLap as time(0)) then 0 else 1 end,
             case when cl.GioBD <= cast(h.NgayLap as time(0)) then cl.GioBD end desc,
             cl.GioBD
) c
where h.TrangThai = 'DaTT' and h.MaNV is not null
  and h.NgayLap >= cast(@ngay as datetime2(0)) and h.NgayLap < dateadd(day, 1, cast(@ngay as datetime2(0)));
go
if object_id('DoiChieuCa') is null
    create table DoiChieuCa (
        MaNV     int           not null constraint fk_doichieu_nv references NhanVien(MaNV),
        Ngay     date          not null,
        MaCa     int           not null,   -- 0 = dòng "chưa phân ca" (không tham chiếu CaLam)
        TienDauCa decimal(12,0) not null,
        TienThu  decimal(12,0) not null,   -- tiền mặt bán được tại thời điểm chốt
        TienDem  decimal(12,0) not null,
        MaNVQL   int           not null constraint fk_doichieu_ql references NhanVien(MaNV),
        GhiLuc   datetime2(0)  not null,
        constraint pk_doichieuca primary key (MaNV, Ngay, MaCa),
        constraint ck_doichieu_tien check (TienDauCa >= 0 and TienThu >= 0 and TienDem >= 0)
    );
-- bản đã nâng cấp trước đó còn khóa ngoại này, ca 0 sẽ bị chặn
if exists (select 1 from sys.foreign_keys where name = 'fk_doichieu_ca')
    alter table DoiChieuCa drop constraint fk_doichieu_ca;
go
-- chốt ca: quản lý nhập tiền đầu ca và tiền đếm được; tiền mặt phải thu do database tự cộng. chốt lại thì ghi đè.
create or alter procedure sp_doichieuca
    @MaNVChu int, @MaNV int, @Ngay date, @MaCa int, @TienDauCa decimal(12,0), @TienDem decimal(12,0),
    @TienDaXem decimal(12,0) = null -- số phải thu quản lý đang thấy trên màn hình
as
begin
    set nocount on;
    set xact_abort on;
    exec sp_kiemtrachuquan @MaNVChu;
    -- khóa trước khi kiểm tra: máy khác không đổi được ca giữa lúc kiểm tra và lúc ghi
    begin tran;
    declare @khoa nvarchar(60) = concat(N'StudyCafe_Ca_', @MaNV, N'_', convert(char(8), @Ngay, 112));
    exec sp_getapplock @Resource = @khoa, @LockMode = 'Exclusive', @LockOwner = 'Transaction';
    -- @MaCa = 0: đơn "chưa phân ca" của người đó trong ngày (cả người đã nghỉ, không phân ca được nữa)
    if @TienDauCa is null or @TienDauCa < 0 or @TienDem is null or @TienDem < 0 or @MaCa is null
       or (@MaCa = 0 and not exists (select 1 from dbo.fn_donca(@Ngay) where MaNV = @MaNV and MaCa is null))
       or (@MaCa <> 0 and not exists (select 1 from PhanCa where MaNV = @MaNV and Ngay = @Ngay and MaCa = @MaCa))
        throw 50033, 'doichieu', 1;

    declare @thu decimal(12,0) = (select isnull(sum(TongTien), 0) from dbo.fn_donca(@Ngay)
                                  where MaNV = @MaNV and isnull(MaCa, 0) = @MaCa and HinhThucTT = N'TienMat');
    -- trang mở từ trước, máy khác đã đổi ca hoặc bán thêm: đừng khóa ngày theo con số quản lý chưa thấy
    if @TienDaXem <> @thu throw 50038, 'sotiendoi', 1;
        update DoiChieuCa with (updlock, serializable)
        set TienDauCa = @TienDauCa, TienThu = @thu, TienDem = @TienDem, MaNVQL = @MaNVChu, GhiLuc = sysdatetime()
        where MaNV = @MaNV and Ngay = @Ngay and MaCa = @MaCa;
        if @@rowcount = 0
            insert DoiChieuCa (MaNV, Ngay, MaCa, TienDauCa, TienThu, TienDem, MaNVQL, GhiLuc)
            values (@MaNV, @Ngay, @MaCa, @TienDauCa, @thu, @TienDem, @MaNVChu, sysdatetime());
    commit;
end
go
