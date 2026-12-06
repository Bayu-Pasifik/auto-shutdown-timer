# Membuat paket rilis: exe tunggal self-contained + zip portabel (+ installer bila Inno Setup terpasang).
param([string]$Version = "1.1.0")
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$out = Join-Path $root "dist"
Remove-Item $out -Recurse -Force -ErrorAction SilentlyContinue
dotnet publish "$root\src\AutoShutdownTimer.App\AutoShutdownTimer.App.csproj" -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=none -p:Version=$Version -o "$out\app"
Copy-Item "$root\README.md" "$out\app\README.md"
Compress-Archive -Path "$out\app\*" -DestinationPath "$out\AutoShutdownTimer-$Version-win-x64-portable.zip"
$iscc = Get-Command iscc -ErrorAction SilentlyContinue
if (-not $iscc) { $p = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"; if (Test-Path $p) { $iscc = $p } }
if ($iscc) { & $iscc "/DAppVersion=$Version" "/DSourceDir=$out\app" "/O$out" "$root\installer\AutoShutdownTimer.iss" }
else { Write-Host "Inno Setup tidak ditemukan: installer dilewati (zip portabel tetap dibuat)." }
Get-ChildItem $out -File | Select-Object Name, @{n='MB';e={[math]::Round($_.Length/1MB,1)}}
