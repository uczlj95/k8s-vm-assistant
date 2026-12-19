param([switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    New-Item -Force -ItemType Directory bin | Out-Null
    & $compiler /nologo /codepage:65001 /target:winexe /r:Microsoft.VisualBasic.dll /out:bin\Lab.exe src\Lab.cs src\Connections.cs
    if ($LASTEXITCODE) { throw 'Application build failed' }
    if ($Test) {
        & $compiler /nologo /codepage:65001 /out:bin\Check.exe tests\Check.cs
        if ($LASTEXITCODE) { throw 'Test build failed' }
        & .\bin\Check.exe
        if ($LASTEXITCODE) { throw 'Output verification failed' }
    }
} finally { Pop-Location }
