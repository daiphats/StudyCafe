# Two managers acting at the same moment: closing shift cash vs changing that person's shifts.
# Needs several live sessions, so it cannot live in test.sql. Creates StudyCafe_Race, then drops it.
param([string]$Server = '.\SQLEXPRESS')
$ErrorActionPreference = 'Stop'
$db = 'StudyCafe_Race'
$dir = Join-Path $env:TEMP 'studycafe-race'
New-Item -ItemType Directory -Force $dir | Out-Null
$drop = "IF DB_ID('$db') IS NOT NULL BEGIN ALTER DATABASE $db SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE $db; END"

function Start-Sql($name, $sql, $stopOnError = $true) {
    $file = Join-Path $dir "$name.sql"
    Set-Content $file "set nocount on;`n$sql" -Encoding UTF8
    $b = if ($stopOnError) { '-b' } else { '' }
    $p = Start-Process sqlcmd -PassThru -NoNewWindow -ArgumentList "-S `"$Server`" -E -C -I $b -f 65001 -d $db -i `"$file`" -o `"$dir\$name.txt`""
    $null = $p.Handle # without this ExitCode stays empty
    $p
}
function Get-Value($sql) { (sqlcmd -S $Server -E -C -b -h -1 -d $db -Q "set nocount on; $sql" | Out-String).Trim() }

# Waits for a session state instead of guessing with sleeps (sqlcmd start-up time varies)
function Wait-Until($condition) {
    foreach ($i in 1..50) {
        if ((Get-Value "select count(*) from sys.dm_exec_requests where database_id = db_id() and $condition") -ne '0') { return }
        Start-Sleep -Milliseconds 100
    }
    throw "timed out waiting for a session with $condition"
}

# Session that keeps the reconciliation key range locked, so the close stops halfway through
function Start-Holder($day, $shift) {
    Start-Sql 'holder' "begin tran;
select count(*) from DoiChieuCa with (updlock, holdlock) where MaNV = 2 and Ngay = '$day' and MaCa = $shift;
waitfor delay '00:00:08';
commit;"
}

# Holder first, then the close (waits on the holder), then the shift change
function Invoke-Race($day, $shift, $counted, $change) {
    $holder = Start-Holder $day $shift
    Wait-Until "wait_type = 'WAITFOR'"
    $close = Start-Sql 'close' "exec sp_doichieuca 1, 2, '$day', $shift, 0, $counted;"
    Wait-Until "blocking_session_id <> 0"
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $other = Start-Sql 'change' $change
    $other.WaitForExit()
    $ms = $watch.ElapsedMilliseconds
    $close.WaitForExit()
    $holder.WaitForExit()
    [pscustomobject]@{ Close = $close.ExitCode; Change = $other.ExitCode; Ms = $ms; Text = (Get-Content "$dir\change.txt" -Raw) }
}

$failed = @()
sqlcmd -S $Server -E -C -b -Q $drop
try {
    foreach ($f in 'schema.sql', 'seed.sql', 'lenhcosodulieu.sql', 'upd1_2.sql') {
        $sql = (Get-Content (Join-Path $PSScriptRoot $f) -Raw -Encoding UTF8) -creplace '\bStudyCafe\b', $db
        Set-Content "$dir\setup.sql" $sql -Encoding UTF8
        sqlcmd -S $Server -E -C -b -I -f 65001 -i "$dir\setup.sql" | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "setup failed: $f" }
    }
    $data = Start-Sql 'data' "exec sp_phanca 1, 2, 1, '20260105', 1; exec sp_phanca 1, 2, 1, '20260107', 1;
insert HoaDon (MaPhien, LoaiHD, TienMon, TongTien, HinhThucTT, NgayLap, TrangThai, MaNV)
values (null, 'Quay', 70000, 70000, N'TienMat', '2026-01-06T09:00:00', 'DaTT', 2);"
    $data.WaitForExit()
    if ($data.ExitCode -ne 0) { throw "test data failed: $(Get-Content "$dir\data.txt" -Raw)" }

    # A: close a shift while another machine removes it
    $r = Invoke-Race '20260105' 1 70000 "exec sp_phanca 1, 2, 1, '20260105', 0;"
    $kept = Get-Value "select concat((select count(*) from DoiChieuCa where MaNV = 2 and Ngay = '20260105'), '/', (select count(*) from PhanCa where MaNV = 2 and Ngay = '20260105'))"
    if ($r.Close -ne 0 -or $r.Text -notmatch '50037' -or $kept -ne '1/1') { $failed += "A (close vs remove shift): close=$($r.Close) change=$($r.Change) rows=$kept" }

    # B: close the no-shift row while another machine assigns a shift
    $r = Invoke-Race '20260106' 0 70000 "exec sp_phanca 1, 2, 1, '20260106', 1;"
    $shifts = Get-Value "select count(*) from PhanCa where MaNV = 2 and Ngay = '20260106'"
    if ($r.Close -ne 0 -or $r.Text -notmatch '50037' -or $shifts -ne '0') { $failed += "B (close no-shift vs assign): close=$($r.Close) change=$($r.Change) shifts=$shifts" }

    # C: someone else's shift does not wait
    $r = Invoke-Race '20260107' 1 0 "exec sp_phanca 1, 1, 1, '20260107', 1;"
    if ($r.Change -ne 0 -or $r.Ms -ge 2000) { $failed += "C (other person waits): change=$($r.Change) ms=$($r.Ms)" }

    # D: a refused change leaves no lock behind, even while its connection stays open
    $refused = Start-Sql 'refused' "exec sp_phanca 1, 2, 2, '20260105', 1;`ngo`nwaitfor delay '00:00:06';" $false
    Wait-Until "wait_type = 'WAITFOR'"
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $next = Start-Sql 'next' "exec sp_phanca 1, 2, 1, '20260105', 1;"
    $next.WaitForExit()
    $ms = $watch.ElapsedMilliseconds
    $refused.WaitForExit()
    if ((Get-Content "$dir\refused.txt" -Raw) -notmatch '50037' -or $next.ExitCode -ne 0 -or $ms -ge 2000) { $failed += "D (lock left behind): next=$($next.ExitCode) ms=$ms" }

    # E, F: a price change / voucher switch-off lands while a counter order is waiting for its pager number
    $hold = "begin tran; exec sp_getapplock @Resource = 'StudyCafe_TheRung', @LockMode = 'Exclusive', @LockOwner = 'Transaction'; waitfor delay '00:00:04'; commit;"
    function Invoke-OrderRace($order, $change) {
        $holder = Start-Sql 'holder' $hold
        Wait-Until "wait_type = 'WAITFOR'"
        $o = Start-Sql 'order' $order
        Wait-Until "blocking_session_id <> 0"
        $c = Start-Sql 'change' $change
        $c.WaitForExit(); $o.WaitForExit(); $holder.WaitForExit()
    }
    $price = [int](Get-Value "select DonGia from Mon where MaMon = 1")
    Invoke-OrderRace "exec sp_taodonquay 2, N'[{`"m`":1,`"sl`":1}]', N'TienMat', $price;" "update Mon set DonGia = DonGia + 70000 where MaMon = 1;"
    $bad = Get-Value "select count(*) from HoaDon h where h.LoaiHD = 'Quay' and exists (select 1 from ChiTietHoaDon c where c.MaHD = h.MaHD) and h.TienMon <> (select sum(SoLuong * DonGia) from ChiTietHoaDon c where c.MaHD = h.MaHD)"
    if ($bad -ne '0') { $failed += "E (price change during order): $bad invoice(s) do not match their lines" }

    $v = Start-Sql 'voucher' "declare @d date = sysdatetime(); exec sp_taophieu 1, N'Race', 'SoTien', 5000, @d, @d, N'[`"RACE1234`"]';"
    $v.WaitForExit()
    $price = [int](Get-Value "select DonGia from Mon where MaMon = 1")
    Invoke-OrderRace "exec sp_taodonquay 2, N'[{`"m`":1,`"sl`":1}]', N'TienMat', $($price - 5000), 'RACE1234';" "declare @l int = (select MaLo from Phieu where Ma = 'RACE1234'); exec sp_batlophieu 1, @l, 0; select concat('used-before-off=', count(*)) from Phieu where Ma = 'RACE1234' and MaHD is not null;"
    $seen = Get-Content "$dir\change.txt" -Raw
    $used = Get-Value "select count(*) from Phieu where Ma = 'RACE1234' and MaHD is not null"
    if ($seen -match 'used-before-off=0' -and $used -ne '0') { $failed += "F (voucher applied after it was switched off)" }
}
finally {
    sqlcmd -S $Server -E -C -b -Q $drop
    Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue
}
if ($failed) { $failed | ForEach-Object { "RACE FAIL: $_" }; exit 1 }
'RACE OK'
