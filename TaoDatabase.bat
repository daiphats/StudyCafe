@echo off
rem Bam dup file nay de tao database StudyCafe tren may nay (can cai SQL Server truoc).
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
# Cac kieu cai SQL Server hay gap, thu theo thu tu giong app (Db.cs). Ten la thi dat SC_SERVER.
$Servers = if ($env:SC_SERVER) { @($env:SC_SERVER) } else { @('.\SQLEXPRESS', 'localhost', '(localdb)\MSSQLLocalDB') }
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

# 2. Do SQL Server: uu tien may chu da co database, khong thi lay may chu dau tien vao duoc
$connection = $null
$errors = @()
foreach ($candidate in $Servers) {
    $try = New-Object System.Data.SqlClient.SqlConnection "Server=$candidate;Database=master;Integrated Security=true;Connect Timeout=10"
    try { $try.Open() } catch { $errors += "    $candidate : " + $_.Exception.InnerException.Message; continue }
    $check = $try.CreateCommand()
    $check.CommandText = 'SELECT DB_ID(@name)'
    [void]$check.Parameters.AddWithValue('@name', $Database)
    $hasDatabase = -not ($check.ExecuteScalar() -is [DBNull])
    if ($null -eq $connection -or $hasDatabase) {
        if ($connection) { $connection.Close() }
        $connection = $try
        $Server = $candidate
        if ($hasDatabase) { break }
    } else {
        $try.Close()
    }
}
if ($null -eq $connection) {
    $services = @(Get-Service -Name 'MSSQL*' -ErrorAction SilentlyContinue | Where-Object { $_.Name -ne 'MSSQLFDLauncher' -and $_.Name -notlike 'MSSQLFDLauncher$*' })
    if ($services.Count -eq 0) {
        Stop-WithHelp ("May nay chua cai SQL Server.`n" +
            "  Tai ban Express mien phi tai https://www.microsoft.com/sql-server/sql-server-downloads,`n" +
            "  cai dat giu ten mac dinh SQLEXPRESS, roi bam dup lai file nay.")
    }
    $stopped = @($services | Where-Object { $_.Status -ne 'Running' })
    if ($stopped.Count -gt 0) {
        Stop-WithHelp ("SQL Server da cai nhung chua chay: " + (($stopped | ForEach-Object { $_.DisplayName }) -join ', ') + ".`n" +
            "  Mo 'Services' (bam Windows, go services.msc), bam chuot phai vao dong tren, chon Start, roi bam dup lai file nay.")
    }
    Stop-WithHelp ("Khong ket noi duoc SQL Server nao. May co: " + (($services | ForEach-Object { $_.Name }) -join ', ') + ".`n" +
        "  Neu ten khong phai SQLEXPRESS hay MSSQLSERVER, xem muc 'Loi thuong gap' trong README.`n" +
        "  Chi tiet:`n" + ($errors -join "`n"))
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
    # Ban cap nhat UPD1.1 (Check-out & thanh toan): chay lai bao nhieu lan cung duoc
    if (Test-Path (Join-Path $schema.DirectoryName 'lenhcosodulieu.sql')) {
        Invoke-SqlFile $connection 'lenhcosodulieu.sql'
        Write-Host '  Da cap nhat thu tuc Check-out & thanh toan (UPD1.1)'
    }
    # Ban cap nhat UPD1.2: chay lai bao nhieu lan cung duoc
    if (Test-Path (Join-Path $schema.DirectoryName 'upd1_2.sql')) {
        Invoke-SqlFile $connection 'upd1_2.sql'
        Write-Host '  Da cap nhat ban UPD1.2 (phong nhom, thuc don, don quay, gia han, PIN quay, nhan vien & ca, goi, khuyen mai)'
    }
} catch {
    Stop-WithHelp ('Chay script bi loi: ' + $_.Exception.InnerException.Message)
} finally {
    $connection.Close()
}

Write-Host ''
Write-Host '  XONG! Mo app va dang nhap bang tai khoan dung thu:' -ForegroundColor Green
Write-Host '    Quan ly  : chuquan  / owner@123'
Write-Host '    Nhan vien: nhanvien / staff@123'
Write-Host '    PIN quay : nhan vien 1234, quan ly 9999 (doi o trang Nhan vien & ca)'
Write-Host ''
