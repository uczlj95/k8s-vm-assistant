param([switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    New-Item -Force -ItemType Directory bin,bin/ui | Out-Null
    & .\restore.ps1
    Copy-Item deps/Microsoft.Web.WebView2.Core.dll,deps/Microsoft.Web.WebView2.WinForms.dll,deps/WebView2Loader.dll,deps/LICENSE.txt,deps/NOTICE.txt bin -Force
    Copy-Item deps/xterm.js,deps/xterm.css,deps/addon-fit.js,deps/xterm-LICENSE,deps/fit-LICENSE,ui/* bin/ui -Force
    $options=@('/nologo','/platform:x64','/r:bin\Microsoft.Web.WebView2.Core.dll','/r:bin\Microsoft.Web.WebView2.WinForms.dll','/r:Microsoft.VisualBasic.dll','/codepage:65001')
    & $compiler @options /target:winexe /out:bin\Lab.exe src\*.cs
    if($LASTEXITCODE) { throw 'Application build failed' }
    if($Test) {
        $testExe=Join-Path $PSScriptRoot 'bin\Check.exe'
        try {
            & $compiler @options /main:Check "/out:$testExe" src\*.cs tests\Check.cs
            if($LASTEXITCODE) { throw 'Test build failed' }
            & $testExe
            if($LASTEXITCODE) { throw 'Test failed' }
        } finally {
            if(Test-Path -LiteralPath $testExe) { Remove-Item -LiteralPath $testExe }
        }
    }
} finally { Pop-Location }
