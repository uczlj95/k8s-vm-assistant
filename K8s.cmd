@echo off
powershell.exe -NoProfile -Command "if (Get-NetIPAddress -AddressFamily IPv4 -ErrorAction Stop | Where-Object IPAddress -eq '192.168.79.100') {exit 1}; exit 0"
if errorlevel 1 (
 echo Check VMnet8: master IP 192.168.79.100 may belong to Windows.
 pause
 exit /b 1
)
wt.exe -w new new-tab --title master --suppressApplicationTitle cmd /k "color 0E & ssh root@192.168.79.100" ; split-pane -H --title node1 --suppressApplicationTitle cmd /k "color 0A & ssh node1" ; split-pane -V --title node2 --suppressApplicationTitle cmd /k "color 0B & ssh node2"
