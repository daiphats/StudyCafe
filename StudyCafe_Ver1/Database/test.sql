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

PRINT 'ALL TESTS PASSED';
