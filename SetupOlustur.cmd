@echo off
rem Uygulamayi paketleyip tek dosyalik kurulum programi uretir: cikti\LunaparkKartGise-Setup.exe
cd /d "%~dp0"
if exist cikti rmdir /s /q cikti
dotnet publish src\Lunapark.UI -c Release -r win-x64 --self-contained -p:DebugType=none -p:SatelliteResourceLanguages=tr -o cikti\uygulama -v q || exit /b 1
%SystemRoot%\System32\tar.exe -a -c -f setup\Lunapark.Setup\paket.zip -C cikti\uygulama . || exit /b 1
dotnet publish setup\Lunapark.Setup -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o cikti\setup -v q || exit /b 1
move /y cikti\setup\LunaparkKartGise-Setup.exe cikti\ >nul
del setup\Lunapark.Setup\paket.zip
echo Hazir: cikti\LunaparkKartGise-Setup.exe
