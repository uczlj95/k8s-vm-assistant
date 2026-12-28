@echo off
setlocal
set "testflag="
if /i "%~1"=="-Test" set "testflag=-Test"
pushd "%~dp0" || exit /b 1
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -Command "$env:PSModulePath=([Environment]::GetEnvironmentVariable('PSModulePath','Machine')+';'+$PSHOME+'\Modules'); & '.\launch.ps1' %testflag%"
set "result=%errorlevel%"
if not "%result%"=="0" pause
popd
exit /b %result%
