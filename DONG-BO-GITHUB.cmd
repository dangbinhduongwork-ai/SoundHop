@echo off
setlocal
cd /d "%~dp0" || exit /b 1
where git >nul 2>&1 || goto failed
set "remote="
set "branch="
set "localHash="
set "remoteHash="
for /f "delims=" %%i in ('git remote get-url --push origin') do set "remote=%%i"
if /i not "%remote%"=="https://github.com/dangbinhduongwork-ai/SoundHop.git" goto failed
for /f "delims=" %%i in ('git branch --show-current') do set "branch=%%i"
if not "%branch%"=="main" goto failed
for /f %%i in ('git rev-parse refs/heads/main') do set "localHash=%%i"
if not defined localHash goto failed
echo SoundHop ^| Gui cac commit da luu den %remote%
echo Khong gui file chua commit. Khong ghi de lich su khac.
git push -u origin main || goto failed
for /f %%i in ('git ls-remote --heads origin refs/heads/main') do set "remoteHash=%%i"
if not "%remoteHash%"=="%localHash%" goto failed
echo Da xac minh main tren GitHub: %remoteHash%
pause
exit /b 0
:failed
echo Chua the xac minh dong bo. Kiem tra Git, ket noi mang, tai khoan va lich su nhanh main.
echo Lich su Git tai may van duoc giu nguyen. Khong dung force push.
pause
exit /b 1
