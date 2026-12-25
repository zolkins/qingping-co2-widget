# Tests, publishes and packs everything into dist\QingpingWidget-Setup.exe.
# Needs the .NET 10 SDK and Inno Setup 6.5+ (winget install JRSoftware.InnoSetup).
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Set-Location $PSScriptRoot

$iscc = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 not found' }

dotnet run --project tests -c Release
if (Test-Path dist) { Remove-Item dist -Recurse -Force }
dotnet publish src -c Release --self-contained -o dist\app -v q --nologo   # users do not need to install .NET
& $iscc /Qp installer\setup.iss
Get-FileHash dist\QingpingWidget-Setup.exe | Format-List Hash, Path
