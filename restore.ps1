param([string]$Cache=(Join-Path $PSScriptRoot 'deps'))
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force $Cache | Out-Null
$Cache=(Resolve-Path -LiteralPath $Cache).Path

$packages=@(
    @{
        Url='https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.2903.40/microsoft.web.webview2.1.0.2903.40.nupkg'
        Hash='EF128016DD1E51C59178C827ED5B8AA3322C57AFA8675D930F8109505542AD74'
        Extension='zip'
        Files=@{
            'lib/net462/Microsoft.Web.WebView2.Core.dll'='Microsoft.Web.WebView2.Core.dll'
            'lib/net462/Microsoft.Web.WebView2.WinForms.dll'='Microsoft.Web.WebView2.WinForms.dll'
            'runtimes/win-x64/native/WebView2Loader.dll'='WebView2Loader.dll'
            'LICENSE.txt'='LICENSE.txt'
            'NOTICE.txt'='NOTICE.txt'
        }
    },
    @{
        Url='https://registry.npmjs.org/@xterm/xterm/-/xterm-5.5.0.tgz'
        Hash='BD954FA721872170188CC5D7E83E88DB3C83C9A18A4E8D24C2783D26491F59D2'
        Extension='tgz'
        Files=@{
            'package/lib/xterm.js'='xterm.js'
            'package/css/xterm.css'='xterm.css'
            'package/LICENSE'='xterm-LICENSE'
        }
    },
    @{
        Url='https://registry.npmjs.org/@xterm/addon-fit/-/addon-fit-0.10.0.tgz'
        Hash='917AC44972453D5EED52EDC1E50260C76398CE48CF2290C2E60671102BBA0B33'
        Extension='tgz'
        Files=@{
            'package/lib/addon-fit.js'='addon-fit.js'
            'package/LICENSE'='fit-LICENSE'
        }
    }
)

foreach($package in $packages) {
    $missing=@($package.Files.Values | Where-Object { !(Test-Path -LiteralPath (Join-Path $Cache $_) -PathType Leaf) })
    if($missing.Count -eq 0) { continue }

    $tempRoot=[IO.Path]::GetFullPath([IO.Path]::GetTempPath())
    $tempDir=Join-Path $tempRoot ('k8slab-restore-'+[Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    try {
        $archive=Join-Path $tempDir ('package.'+$package.Extension)
        Invoke-WebRequest $package.Url -OutFile $archive -UseBasicParsing
        if((Get-FileHash -LiteralPath $archive).Hash -ne $package.Hash) { throw 'Dependency checksum failed' }
        $extracted=Join-Path $tempDir 'extracted'
        New-Item -ItemType Directory $extracted | Out-Null
        if($package.Extension -eq 'zip') {
            Expand-Archive -LiteralPath $archive -DestinationPath $extracted
        } else {
            & tar.exe -xzf $archive -C $extracted
            if($LASTEXITCODE -ne 0) { throw 'Dependency extraction failed' }
        }
        foreach($entry in $package.Files.GetEnumerator()) {
            Copy-Item -LiteralPath (Join-Path $extracted $entry.Key) -Destination (Join-Path $Cache $entry.Value) -Force
        }
    } finally {
        $resolved=(Resolve-Path -LiteralPath $tempDir).Path
        if([IO.Path]::GetDirectoryName($resolved).TrimEnd('\') -eq $tempRoot.TrimEnd('\') -and
            [IO.Path]::GetFileName($resolved).StartsWith('k8slab-restore-')) {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}
