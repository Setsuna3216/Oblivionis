@echo off
REM Right-click this file and choose "Run as administrator"
netsh advfirewall firewall add rule name="Oblivionis 5080" dir=in action=allow protocol=TCP localport=5080 profile=private
pause
