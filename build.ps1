param([switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    New-Item -Force -ItemType Directory bin | Out-Null
    & .\restore.ps1
    New-Item -ItemType Directory -Force bin/ui | Out-Null
    Copy-Item deps/wv/lib/net462/Microsoft.Web.WebView2.Core.dll,deps/wv/lib/net462/Microsoft.Web.WebView2.WinForms.dll,deps/wv/runtimes/win-x64/native/WebView2Loader.dll bin -Force
    Copy-Item deps/xterm/package/lib/xterm.js,deps/xterm/package/css/xterm.css,deps/addon-fit/package/lib/addon-fit.js,ui/* bin/ui -Force
    Copy-Item deps/wv/LICENSE.txt,deps/wv/NOTICE.txt bin -Force
    Copy-Item deps/xterm/package/LICENSE bin/ui/xterm-LICENSE
    Copy-Item deps/addon-fit/package/LICENSE bin/ui/fit-LICENSE
    & $compiler /nologo /platform:x64 /r:bin\Microsoft.Web.WebView2.Core.dll /r:bin\Microsoft.Web.WebView2.WinForms.dll /codepage:65001 /target:winexe /r:Microsoft.VisualBasic.dll /out:bin\Lab.exe src\*.cs
    if ($LASTEXITCODE) { throw 'Application build failed' }
    if ($Test) {
        & $compiler /nologo /codepage:65001 /out:bin\Check.exe tests\Check.cs
        if ($LASTEXITCODE) { throw 'Test build failed' }
        & .\bin\Check.exe
        if ($LASTEXITCODE) { throw 'Output verification failed' }
    }
} finally { Pop-Location }
