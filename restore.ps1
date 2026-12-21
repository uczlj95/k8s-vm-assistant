$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Force deps | Out-Null
if(!(Test-Path deps/wv/lib/net462/Microsoft.Web.WebView2.Core.dll)){
 Invoke-WebRequest 'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.2903.40/microsoft.web.webview2.1.0.2903.40.nupkg' -OutFile deps/wv.zip -UseBasicParsing
 if((Get-FileHash deps/wv.zip).Hash -ne 'EF128016DD1E51C59178C827ED5B8AA3322C57AFA8675D930F8109505542AD74'){throw 'SDK checksum failed'}
 Expand-Archive deps/wv.zip deps/wv -Force
}
foreach($pair in @('xterm-5.5.0','addon-fit-0.10.0')){
 $name=$pair -replace '-[0-9.]+$',''
 if(!(Test-Path "deps/$name/package/lib/$name.js")){
 Invoke-WebRequest "https://registry.npmjs.org/@xterm/$name/-/$pair.tgz" -OutFile "deps/$name.tgz" -UseBasicParsing
 New-Item -ItemType Directory -Force "deps/$name" | Out-Null
 $hashes=@{'xterm'='BD954FA721872170188CC5D7E83E88DB3C83C9A18A4E8D24C2783D26491F59D2';'addon-fit'='917AC44972453D5EED52EDC1E50260C76398CE48CF2290C2E60671102BBA0B33'}
 if((Get-FileHash "deps/$name.tgz").Hash -ne $hashes[$name]){throw 'Terminal checksum failed'}
 tar.exe -xzf "deps/$name.tgz" -C "deps/$name"
 }
}
