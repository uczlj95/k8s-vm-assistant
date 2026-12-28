param([switch]$Test)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$exe=Join-Path $PSScriptRoot 'bin\Lab.exe'
$required=@('bin/Lab.exe','bin/WebView2Loader.dll','bin/Microsoft.Web.WebView2.Core.dll','bin/Microsoft.Web.WebView2.WinForms.dll','bin/ui/xterm.js','bin/ui/xterm.css','bin/ui/addon-fit.js','bin/ui/index.html','bin/ui/app.js','bin/ui/style.css')
$build=$Test -or @($required | Where-Object {!(Test-Path -LiteralPath $_ -PathType Leaf)}).Count -gt 0
if(!$build){
    $timestamp=(Get-Item $exe).LastWriteTimeUtc
    $build=@(Get-ChildItem src/*.cs,ui/*,build.ps1,restore.ps1 -File | Where-Object LastWriteTimeUtc -gt $timestamp).Count -gt 0
}
if($build){
    Write-Host 'Preparing K8s Lab...'
    [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
    & .\build.ps1 -Test:$Test
}
if(!$Test){Start-Process -FilePath $exe -WorkingDirectory $PSScriptRoot}
