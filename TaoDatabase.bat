@echo off
rem Bam dup file nay de tao database StudyCafe tren may nay (can cai SQL Server Express truoc).
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0StudyCafe_Ver1\Database\setup.ps1" %*
echo.
pause
