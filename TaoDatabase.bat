@echo off
rem Bam dup file nay de tao database StudyCafe tren may nay (can cai SQL Server Express truoc).
rem File tu tim schema.sql va seed.sql trong folder du an, de o dau trong folder cung duoc.
rem Phan PowerShell nam o cuoi file nay, sau dong danh dau o duoi.
set "SC_BAT=%~f0"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$s = [IO.File]::ReadAllText($env:SC_BAT); iex $s.Substring($s.LastIndexOf('#' + 'PS_START'))"
echo.
pause
exit /b

#PS_START
# Tao database StudyCafe cho may moi: chay schema.sql roi seed.sql.
# Khong can sqlcmd hay SSMS. Database da co thi khong xoa, khong ghi de.
$ErrorActionPreference = 'Stop'
$Server = if ($env:SC_SERVER) { $env:SC_SERVER } else { '.\SQLEXPRESS' }
$Database = if ($env:SC_DATABASE) { $env:SC_DATABASE } else { 'StudyCafe' }   # doi ten chi de thu nghiem

function Stop-WithHelp($text) {
    Write-Host ''
    Write-Host "  LOI: $text" -ForegroundColor Red
    Write-Host ''
    exit 1
}

Write-Host ''
Write-Host '  ===== TAO DATABASE STUDY CAFE =====' -ForegroundColor Green
Write-Host ''

# 1. Tim schema.sql va seed.sql: trong folder chua file nay, khong thay thi tim o folder cha
$here = Split-Path -Parent $env:SC_BAT
$schema = $null
foreach ($dir in @($here, (Split-Path -Parent $here))) {
    if (-not $dir) { continue }
    $schema = Get-ChildItem -Path $dir -Filter schema.sql -Recurse -Depth 4 -File -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -notmatch '\\(bin|obj|\.git)\\' -and (Test-Path (Join-Path $_.DirectoryName 'seed.sql')) } |
        Select-Object -First 1
    if ($schema) { break }
}
if (-not $schema) {
    Stop-WithHelp ("Khong tim thay schema.sql va seed.sql.`n" +
        "  Hay dat file nay trong folder du an StudyCafe (folder co StudyCafe_Ver1\Database).")
}
Write-Host "  Dung script trong: $($schema.DirectoryName)"

# Chay mot file .sql, tach theo dong GO nhu SSMS
function Invoke-SqlFile($connection, $name) {
    $sql = [IO.File]::ReadAllText((Join-Path $schema.DirectoryName $name), [Text.Encoding]::UTF8)
    if ($Database -ne 'StudyCafe') { $sql = $sql -creplace '\bStudyCafe\b', $Database }
    foreach ($batch in [regex]::Split($sql, '^\s*GO\s*$', 'Multiline, IgnoreCase')) {
        if ($batch.Trim().Length -eq 0) { continue }
        $command = $connection.CreateCommand()
        $command.CommandText = $batch
        $command.CommandTimeout = 120
        [void]$command.ExecuteNonQuery()
    }
}

# 2. Ket noi SQL Server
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
Write-Host "  Da ket noi SQL Server $Server"

# 3. Tao bang, thu tuc (chi khi chua co database) va du lieu mau (seed.sql tu bo qua neu da co du lieu)
try {
    $check = $connection.CreateCommand()
    $check.CommandText = 'SELECT DB_ID(@name)'
    [void]$check.Parameters.AddWithValue('@name', $Database)
    if ($check.ExecuteScalar() -is [DBNull]) {
        Write-Host '  Dang tao database, bang va thu tuc...'
        Invoke-SqlFile $connection 'schema.sql'
        Write-Host '  Da tao xong'
    } else {
        Write-Host "  Database $Database da co san, giu nguyen du lieu cu"
    }
    Invoke-SqlFile $connection 'seed.sql'
    Write-Host '  Da kiem tra du lieu mau va tai khoan dung thu'
} catch {
    Stop-WithHelp ('Chay script bi loi: ' + $_.Exception.InnerException.Message)
} finally {
    $connection.Close()
}

Write-Host ''
Write-Host '  XONG! Mo app va dang nhap bang tai khoan dung thu:' -ForegroundColor Green
Write-Host '    Chu quan : chuquan  / owner@123'
Write-Host '    Nhan vien: nhanvien / staff@123'
Write-Host ''
