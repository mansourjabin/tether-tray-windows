$ErrorActionPreference = 'Stop'
$root=$PSScriptRoot; $src=Join-Path $root 'src'; $dist=Join-Path $root 'dist'; $icon=Join-Path $root 'assets\app.ico'
$csc=@("$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe","$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe") | Where-Object {Test-Path $_} | Select-Object -First 1
if(-not $csc){throw 'C# compiler not found'}
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$app=Join-Path $dist 'TetherTray.exe'; $setup=Join-Path $dist 'TetherTray-Setup.exe'
& $csc /nologo /target:winexe /optimize+ /platform:anycpu "/win32icon:$icon" "/out:$app" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll (Join-Path $src 'TetherTray.cs')
if($LASTEXITCODE -ne 0){throw 'Application build failed'}
& $csc /nologo /target:winexe /optimize+ /platform:anycpu "/win32icon:$icon" "/resource:$app,TetherTray.exe" "/out:$setup" /reference:System.dll /reference:System.Core.dll /reference:System.Windows.Forms.dll (Join-Path $src 'Setup.cs')
if($LASTEXITCODE -ne 0){throw 'Setup build failed'}
Get-FileHash $app,$setup -Algorithm SHA256 | ForEach-Object {'{0}  {1}' -f $_.Hash.ToLowerInvariant(),(Split-Path $_.Path -Leaf)} | Set-Content -Encoding ASCII (Join-Path $dist 'SHA256SUMS.txt')
Write-Host "Build complete: $dist" -ForegroundColor Green
