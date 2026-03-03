# Publish VisualBlend Pro for Windows x64 (self-contained single-file)
# Run from: desktop-real-app\VisualBlendPro

$ErrorActionPreference = "Stop"
$outDir = ".\publish\win-x64"

Write-Host "Publishing VisualBlend Pro (win-x64, self-contained, single-file)..." -ForegroundColor Cyan
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o $outDir

Write-Host "`nDone. Output: $outDir" -ForegroundColor Green
Write-Host "Run: $outDir\VisualBlendPro.exe" -ForegroundColor Yellow
