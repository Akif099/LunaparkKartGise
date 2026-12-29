@echo off
rem Sunum icin: yonetici, gise ve el terminali pencerelerini acar.
cd /d "%~dp0"
rem Acik kalan pencereleri kapatir. Kayitlar veritabaninda durur.
taskkill /f /im LunaparkKartGise.exe >nul 2>&1 && timeout /t 1 /nobreak >nul
dotnet build src\Lunapark.UI -v q
if errorlevel 1 (
  echo Derleme basarisiz. Acik uygulama penceresi varsa kapatip tekrar deneyin.
  pause
  exit /b 1
)
set UYGULAMA=src\Lunapark.UI\bin\Debug\net10.0-windows\LunaparkKartGise.exe
start "" "%UYGULAMA%"
timeout /t 3 /nobreak >nul
start "" "%UYGULAMA%"
start "" "%UYGULAMA%" --terminal
