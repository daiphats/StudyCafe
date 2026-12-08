/* STUDY CAFE – tạo database, bảng và thủ tục (theo ERD của nhóm).
   Chạy file này TRƯỚC, rồi chạy seed.sql.
   Nếu database đã có, script dừng lại và không đụng gì. Muốn làm lại từ đầu (MẤT HẾT DỮ LIỆU):
     ALTER DATABASE StudyCafe SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE StudyCafe;           */

IF DB_ID(N'StudyCafe') IS NOT NULL
BEGIN
    RAISERROR(N'Database StudyCafe đã tồn tại, không tạo lại.', 16, 1);
    SET NOEXEC ON;
END
GO
CREATE DATABASE StudyCafe;
GO
USE StudyCafe;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE TABLE VaiTro (
    MaVaiTro   int          NOT NULL PRIMARY KEY,           -- 1 = chủ quán, 2 = nhân viên
    TenVaiTro  nvarchar(50) NOT NULL UNIQUE
);
CREATE TABLE NhanVien (
    MaNV        int IDENTITY PRIMARY KEY,
    MaVaiTro    int           NOT NULL REFERENCES VaiTro,
    HoTen       nvarchar(100) NOT NULL,
    SDT         varchar(15)   NULL,
    TenDangNhap varchar(50)   NOT NULL UNIQUE,
    MatKhauHash varchar(200)  NOT NULL,                     -- PBKDF2-SHA256: soVong.salt.hash
    TrangThai   bit           NOT NULL DEFAULT 1            -- 0 = đã nghỉ, không đăng nhập được
);
CREATE TABLE CaLam (
    MaCa  int IDENTITY PRIMARY KEY,
    TenCa nvarchar(50) NOT NULL,
    GioBD time(0) NOT NULL,
    GioKT time(0) NOT NULL
);
CREATE TABLE PhanCa (
    MaNV int  NOT NULL REFERENCES NhanVien,
    MaCa int  NOT NULL REFERENCES CaLam,
    Ngay date NOT NULL,
    PRIMARY KEY (MaNV, MaCa, Ngay)
);
CREATE TABLE KhachHang (
    MaKH    int IDENTITY PRIMARY KEY,
    HoTen   nvarchar(100) NOT NULL,
    SDT     varchar(15)   NOT NULL UNIQUE,
    NgayTao datetime2(0)  NOT NULL DEFAULT SYSDATETIME()
);
CREATE TABLE ChoNgoi (
    MaCho        int IDENTITY PRIMARY KEY,
    TenCho       nvarchar(50)  NOT NULL UNIQUE,
    Loai         varchar(5)    NOT NULL CHECK (Loai IN ('Cho', 'Phong')),
    SoNguoiToiDa int           NOT NULL CHECK (SoNguoiToiDa > 0),
    GiaGio       decimal(12,0) NOT NULL CHECK (GiaGio >= 0),
    HoatDong     bit           NOT NULL DEFAULT 1
);
CREATE TABLE GoiThanhVien (
    MaGoi     int IDENTITY PRIMARY KEY,
    TenGoi    nvarchar(100) NOT NULL,
    LoaiGoi   nvarchar(20)  NOT NULL,
    SoGio     int           NULL,
    SoNgayHL  int           NOT NULL,
    Gia       decimal(12,0) NOT NULL
);
CREATE TABLE DangKyGoi (
    MaDK       int IDENTITY PRIMARY KEY,
    MaKH       int  NOT NULL REFERENCES KhachHang,
    MaGoi      int  NOT NULL REFERENCES GoiThanhVien,
    NgayBD     date NOT NULL,
    NgayHetHan date NOT NULL,
    GioConLai  decimal(6,1) NULL
);
CREATE TABLE DatCho (
    MaDat     int IDENTITY PRIMARY KEY,
    MaCho     int          NOT NULL REFERENCES ChoNgoi,
    MaKH      int          NOT NULL REFERENCES KhachHang,
    GioBD     datetime2(0) NOT NULL,
    GioKT     datetime2(0) NOT NULL,
    SoNguoi   int          NOT NULL CHECK (SoNguoi > 0),
    TrangThai varchar(10)  NOT NULL DEFAULT 'DaDat' CHECK (TrangThai IN ('DaDat', 'DaNhan', 'DaHuy')),
    CHECK (GioKT > GioBD)
);
CREATE TABLE PhienSuDung (
    MaPhien   int IDENTITY PRIMARY KEY,
    MaCho     int          NOT NULL REFERENCES ChoNgoi,
    MaNV      int          NOT NULL REFERENCES NhanVien,
    MaKH      int          NULL REFERENCES KhachHang,       -- NULL = khách vãng lai
    MaDat     int          NULL REFERENCES DatCho,
    MaDK      int          NULL REFERENCES DangKyGoi,
    GioVao    datetime2(0) NOT NULL DEFAULT SYSDATETIME(),
    GioRa     datetime2(0) NULL,
    TrangThai varchar(10)  NOT NULL DEFAULT 'DangDung' CHECK (TrangThai IN ('DangDung', 'DaDong'))
);
-- Mỗi chỗ chỉ có tối đa một phiên đang mở
CREATE UNIQUE INDEX UX_PhienDangMo ON PhienSuDung(MaCho) WHERE TrangThai = 'DangDung';

CREATE TABLE HoaDon (
    MaHD       int IDENTITY PRIMARY KEY,
    MaPhien    int           NOT NULL UNIQUE REFERENCES PhienSuDung,
    TienCho    decimal(12,0) NOT NULL DEFAULT 0,
    TienMon    decimal(12,0) NOT NULL DEFAULT 0,
    GiamGia    decimal(12,0) NOT NULL DEFAULT 0,
    TongTien   decimal(12,0) NOT NULL DEFAULT 0,
    HinhThucTT nvarchar(30)  NULL,
    NgayLap    datetime2(0)  NOT NULL DEFAULT SYSDATETIME(),
    TrangThai  varchar(10)   NOT NULL DEFAULT 'Mo' CHECK (TrangThai IN ('Mo', 'DaTT'))
);
CREATE TABLE LoaiMon (
    MaLoai  int IDENTITY PRIMARY KEY,
    TenLoai nvarchar(50) NOT NULL UNIQUE
);
CREATE TABLE Mon (
    MaMon   int IDENTITY PRIMARY KEY,
    MaLoai  int           NOT NULL REFERENCES LoaiMon,
    TenMon  nvarchar(100) NOT NULL,
    DonGia  decimal(12,0) NOT NULL CHECK (DonGia >= 0),
    DangBan bit           NOT NULL DEFAULT 1
);
CREATE TABLE ChiTietHoaDon (
    MaCT    int IDENTITY PRIMARY KEY,                       -- khóa riêng: cùng món, khác ghi chú không bị gộp
    MaHD    int           NOT NULL REFERENCES HoaDon,
    MaMon   int           NOT NULL REFERENCES Mon,
    SoLuong int           NOT NULL CHECK (SoLuong > 0),
    DonGia  decimal(12,0) NOT NULL,
    GhiChu  nvarchar(200) NULL
);
GO

/* Mã lỗi (app dịch sang EN/VI trong Db.cs):
   50001 chỗ không tồn tại/ngưng dùng   50002 khung giờ không hợp lệ   50003 giờ đã qua
   50004 quá sức chứa                   50005 trùng lịch đặt           50006 chỗ đang có người
   50007 khách mới cần họ tên           50008 lịch đặt không còn hiệu lực
   50009 chỗ có lịch sắp tới            50010 chưa tới hoặc đã quá giờ nhận chỗ
   50011 số điện thoại không hợp lệ                                                                    */

-- Tìm khách theo số điện thoại, chưa có thì tạo mới
CREATE PROCEDURE sp_LayKhach @SDT varchar(15), @HoTen nvarchar(100), @MaKH int OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    IF @SDT IS NULL OR LEN(@SDT) < 8 OR @SDT LIKE '%[^0-9]%' THROW 50011, 'SDT', 1;
    SELECT @MaKH = MaKH FROM KhachHang WITH (UPDLOCK, HOLDLOCK) WHERE SDT = @SDT;
    IF @MaKH IS NULL
    BEGIN
        IF NULLIF(LTRIM(RTRIM(@HoTen)), N'') IS NULL THROW 50007, 'HoTen', 1;
        INSERT KhachHang (HoTen, SDT) VALUES (LTRIM(RTRIM(@HoTen)), @SDT);
        SET @MaKH = SCOPE_IDENTITY();
    END
END
GO

-- Tạo lịch đặt mới (@MaDat NULL) hoặc đổi lịch (@MaDat có giá trị)
CREATE PROCEDURE sp_DatCho
    @MaDat int = NULL, @MaCho int, @SDT varchar(15), @HoTen nvarchar(100),
    @GioBD datetime2(0), @GioKT datetime2(0), @SoNguoi int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
        DECLARE @SucChua int, @MaKH int, @Now datetime2(0) = SYSDATETIME();
        -- Khóa dòng chỗ ngồi: hai máy cùng đặt một chỗ phải xếp hàng
        SELECT @SucChua = SoNguoiToiDa FROM ChoNgoi WITH (UPDLOCK, HOLDLOCK) WHERE MaCho = @MaCho AND HoatDong = 1;
        IF @SucChua IS NULL THROW 50001, 'Cho', 1;
        IF @GioKT <= @GioBD OR CAST(@GioKT AS date) <> CAST(@GioBD AS date) THROW 50002, 'Gio', 1;
        IF @GioBD < DATEADD(MINUTE, -1, @Now) THROW 50003, 'QuaKhu', 1;
        IF @SoNguoi < 1 OR @SoNguoi > @SucChua THROW 50004, 'SucChua', 1;

        -- Trùng khi: batDauMoi < ketThucCu && ketThucMoi > batDauCu (chạm đầu mút vẫn hợp lệ)
        IF EXISTS (SELECT 1 FROM DatCho d
                   WHERE d.MaCho = @MaCho AND (@MaDat IS NULL OR d.MaDat <> @MaDat)
                     AND (d.TrangThai = 'DaDat'
                          OR EXISTS (SELECT 1 FROM PhienSuDung p WHERE p.MaDat = d.MaDat AND p.TrangThai = 'DangDung'))
                     AND @GioBD < d.GioKT AND @GioKT > d.GioBD)
            THROW 50005, 'TrungLich', 1;

        IF @GioBD < DATEADD(MINUTE, 30, @Now)
           AND EXISTS (SELECT 1 FROM PhienSuDung WHERE MaCho = @MaCho AND TrangThai = 'DangDung')
            THROW 50006, 'DangDung', 1;

        EXEC sp_LayKhach @SDT, @HoTen, @MaKH OUTPUT;

        IF @MaDat IS NULL
            INSERT DatCho (MaCho, MaKH, GioBD, GioKT, SoNguoi) VALUES (@MaCho, @MaKH, @GioBD, @GioKT, @SoNguoi);
        ELSE
        BEGIN
            UPDATE DatCho SET MaCho = @MaCho, MaKH = @MaKH, GioBD = @GioBD, GioKT = @GioKT, SoNguoi = @SoNguoi
            WHERE MaDat = @MaDat AND TrangThai = 'DaDat';
            IF @@ROWCOUNT = 0 THROW 50008, 'Lich', 1;
        END
    COMMIT;
END
GO

CREATE PROCEDURE sp_HuyDat @MaDat int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE DatCho SET TrangThai = 'DaHuy' WHERE MaDat = @MaDat AND TrangThai = 'DaDat';
    IF @@ROWCOUNT = 0 THROW 50008, 'Lich', 1;
END
GO

-- Check-in từ lịch đặt (@MaDat) hoặc khách đến thẳng (@MaCho, SĐT bỏ trống = vãng lai)
CREATE PROCEDURE sp_CheckIn
    @MaNV int, @MaCho int = NULL, @MaDat int = NULL, @SDT varchar(15) = NULL, @HoTen nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
        DECLARE @MaKH int, @MaPhien int, @GioBD datetime2(0), @GioKT datetime2(0), @Now datetime2(0) = SYSDATETIME();

        IF @MaDat IS NOT NULL
        BEGIN
            SET @MaCho = NULL;
            SELECT @MaCho = MaCho, @MaKH = MaKH, @GioBD = GioBD, @GioKT = GioKT
            FROM DatCho WITH (UPDLOCK, HOLDLOCK) WHERE MaDat = @MaDat AND TrangThai = 'DaDat';
            IF @MaCho IS NULL THROW 50008, 'Lich', 1;
            IF @Now < DATEADD(MINUTE, -30, @GioBD) OR @Now >= @GioKT THROW 50010, 'GioNhan', 1;
        END

        IF NOT EXISTS (SELECT 1 FROM ChoNgoi WITH (UPDLOCK, HOLDLOCK) WHERE MaCho = @MaCho AND HoatDong = 1)
            THROW 50001, 'Cho', 1;
        IF EXISTS (SELECT 1 FROM PhienSuDung WHERE MaCho = @MaCho AND TrangThai = 'DangDung')
            THROW 50006, 'DangDung', 1;

        IF @MaDat IS NULL
        BEGIN
            -- Chỗ có người đặt sắp tới (30 phút) hoặc đang trong 15 phút giữ chỗ thì không cho khách khác vào
            IF EXISTS (SELECT 1 FROM DatCho WHERE MaCho = @MaCho AND TrangThai = 'DaDat'
                       AND GioBD <= DATEADD(MINUTE, 30, @Now) AND @Now <= DATEADD(MINUTE, 15, GioBD))
                THROW 50009, 'CoLich', 1;
            IF NULLIF(@SDT, '') IS NOT NULL EXEC sp_LayKhach @SDT, @HoTen, @MaKH OUTPUT;
        END

        INSERT PhienSuDung (MaCho, MaNV, MaKH, MaDat) VALUES (@MaCho, @MaNV, @MaKH, @MaDat);
        SET @MaPhien = SCOPE_IDENTITY();
        INSERT HoaDon (MaPhien) VALUES (@MaPhien);
        IF @MaDat IS NOT NULL UPDATE DatCho SET TrangThai = 'DaNhan' WHERE MaDat = @MaDat;
    COMMIT;
    SELECT @MaPhien AS MaPhien;
END
GO
SET NOEXEC OFF;
GO
