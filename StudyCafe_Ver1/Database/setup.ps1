# Tạo database StudyCafe cho máy mới: chạy schema.sql rồi seed.sql. Gọi từ TaoDatabase.bat.
# Không cần sqlcmd hay SSMS: dùng thư viện SQL có sẵn trong Windows PowerShell.
# Database đã có thì không xóa, không ghi đè.
param(
    [string]$Server = '.\SQLEXPRESS',
    [string]$Database = 'StudyCafe'   # đổi tên chỉ để thử nghiệm
)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8

function Write-Step($text) { Write-Host "  $text" }
function Stop-WithHelp($text) {
    Write-Host ''
    Write-Host "  LOI: $text" -ForegroundColor Red
    Write-Host ''
    exit 1
}

# Chạy một file .sql, tách theo dòng GO như SSMS
function Invoke-SqlFile($connection, $file) {
    $sql = [IO.File]::ReadAllText((Join-Path $PSScriptRoot $file), [Text.Encoding]::UTF8)
    if ($Database -ne 'StudyCafe') { $sql = $sql -creplace '\bStudyCafe\b', $Database }
    foreach ($batch in [regex]::Split($sql, '^\s*GO\s*$', 'Multiline, IgnoreCase')) {
        if ($batch.Trim().Length -eq 0) { continue }
        $command = $connection.CreateCommand()
        $command.CommandText = $batch
        $command.CommandTimeout = 120
        [void]$command.ExecuteNonQuery()
    }
}

Write-Host ''
Write-Host '  ===== TAO DATABASE STUDY CAFE =====' -ForegroundColor Green
Write-Host ''

# 1. Kết nối SQL Server
$connection = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=master;Integrated Security=true;Connect Timeout=10"
try {
    $connection.Open()
} catch {
    $service = Get-Service -Name 'MSSQL$SQLEXPRESS' -ErrorAction SilentlyContinue
    if ($null -eq $service) {
        Stop-WithHelp ("May nay chua cai SQL Server Express (ten SQLEXPRESS).`n" +
            "  Tai ban Express mien phi tai https://www.microsoft.com/sql-server/sql-server-downloads,`n" +
            "  cai dat giu ten mac dinh SQLEXPRESS, roi bam dup lai file nay.")
    }
    if ($service.Status -ne 'Running') {
        Stop-WithHelp ("SQL Server Express da cai nhung chua chay.`n" +
            "  Mo 'Services' (bam Windows, go services.msc), tim 'SQL Server (SQLEXPRESS)', bam Start, roi bam dup lai file nay.")
    }
    Stop-WithHelp ("Khong ket noi duoc SQL Server $Server.`n  Chi tiet: " + $_.Exception.InnerException.Message)
}
Write-Step "Da ket noi SQL Server $Server"

# 2. Tạo bảng và thủ tục (chỉ khi chưa có database)
try {
    $check = $connection.CreateCommand()
    $check.CommandText = "SELECT DB_ID(@name)"
    [void]$check.Parameters.AddWithValue('@name', $Database)
    if ($check.ExecuteScalar() -is [DBNull]) {
        Write-Step 'Dang tao database, bang va thu tuc...'
        Invoke-SqlFile $connection 'schema.sql'
        Write-Step 'Da tao xong'
    } else {
        Write-Step "Database $Database da co san, giu nguyen du lieu cu"
    }

    # 3. Dữ liệu mẫu (seed.sql tự bỏ qua nếu đã có dữ liệu)
    Invoke-SqlFile $connection 'seed.sql'
    Write-Step 'Da kiem tra du lieu mau va tai khoan dung thu'
} catch {
    Stop-WithHelp ("Chay script bi loi: " + $_.Exception.InnerException.Message)
} finally {
    $connection.Close()
}

Write-Host ''
Write-Host '  XONG! Mo app va dang nhap bang tai khoan dung thu:' -ForegroundColor Green
Write-Host '    Chu quan : chuquan  / owner@123'
Write-Host '    Nhan vien: nhanvien / staff@123'
Write-Host ''
