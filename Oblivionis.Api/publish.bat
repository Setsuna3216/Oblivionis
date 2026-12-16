@echo off
cd /d "%~dp0"
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
echo.
echo Done. Double-click publish\Oblivionis.Api.exe to start. Your data will be in publish\data\
pause
