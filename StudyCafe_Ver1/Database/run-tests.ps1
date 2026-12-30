# Creates a throwaway StudyCafe_Test database, runs schema + seed + test, then drops it.
param([string]$Server = '.\SQLEXPRESS')
$ErrorActionPreference = 'Stop'
$tmp = Join-Path $env:TEMP 'studycafe-test.sql'
$drop = "IF DB_ID('StudyCafe_Test') IS NOT NULL BEGIN ALTER DATABASE StudyCafe_Test SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE StudyCafe_Test; END"
sqlcmd -S $Server -E -C -b -Q $drop
$failed = $false
# test-rerun-*.sql: rename a dish and a room, run the upgrade again, nothing may come back
foreach ($f in 'schema.sql', 'seed.sql', 'lenhcosodulieu.sql', 'upd1_2.sql', 'test.sql',
              'test-rerun-before.sql', 'lenhcosodulieu.sql', 'upd1_2.sql', 'test-rerun-after.sql') {
    # Only the database name changes; the real StudyCafe database is never touched
    $sql = (Get-Content (Join-Path $PSScriptRoot $f) -Raw -Encoding UTF8) -creplace '\bStudyCafe\b', 'StudyCafe_Test'
    Set-Content $tmp $sql -Encoding UTF8
    sqlcmd -S $Server -E -C -b -I -f 65001 -i $tmp
    if ($LASTEXITCODE -ne 0) { $failed = $true; break }
}
sqlcmd -S $Server -E -C -b -Q $drop
Remove-Item $tmp -ErrorAction SilentlyContinue
if ($failed) { throw 'Database tests failed' }
