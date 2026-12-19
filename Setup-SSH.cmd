@echo off
set "hosts=master node1 node2"
if "%~1"=="ready" set "hosts=master node2"
if "%~1"=="node1" set "hosts=node1"
for %%H in (%hosts%) do (
 echo Connecting to %%H - verify the host fingerprint before accepting.
 ssh %%H "umask 077 && mkdir -p .ssh && chmod 700 .ssh && touch .ssh/authorized_keys && chmod 600 .ssh/authorized_keys && key=$(tr -d '\r\n') && test -n \"$key\" && { grep -qxF \"$key\" .ssh/authorized_keys || echo \"$key\" >> .ssh/authorized_keys; }" < "%USERPROFILE%\.ssh\k8s_lab.pub"
 if not errorlevel 1 ssh -o BatchMode=yes %%H hostname
)
pause
