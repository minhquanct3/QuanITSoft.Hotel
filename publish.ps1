param(
    [string]$Version = "1.0.0",
    [string]$Runtime = "win-x64",
    [switch]$NoRestore
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

$rootDir = $PSScriptRoot
$projectPath = Join-Path $rootDir "src\QuanITSoft.Hotel.Desktop\QuanITSoft.Hotel.Desktop.csproj"
$publishRoot = Join-Path $rootDir "publish"
$outputDir = Join-Path $publishRoot "QuanITSoft.Hotel"
$zipPath = Join-Path $publishRoot "QuanITSoft.Hotel_v${Version}_${Runtime}.zip"

Write-Host "=== DONG GOI PHAN MEM QUANITSOFT HOTEL (v$Version - $Runtime) ===" -ForegroundColor Cyan

if (Test-Path $outputDir) {
    Remove-Item $outputDir -Recurse -Force
}

if (Test-Path $zipPath) {
    Remove-Item $zipPath -Force
}

New-Item -ItemType Directory -Path $outputDir -Force | Out-Null

$publishArgs = @(
    $projectPath,
    "-c", "Release",
    "-r", $Runtime,
    "--self-contained", "true",
    "-p:PublishSingleFile=true",
    "-p:IncludeNativeLibrariesForSelfExtract=true",
    "-p:DebugType=None",
    "-p:DebugSymbols=false",
    "-m:1",
    "/nr:false",
    "-o", $outputDir
)

if ($NoRestore) {
    $publishArgs += "--no-restore"
}

& dotnet publish @publishArgs

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish that bai (ExitCode: $LASTEXITCODE)"
}

# Bao dam goi gui khach hang KHONG chua Data/Logs/PDB
foreach ($folder in @("Data", "Logs")) {
    $target = Join-Path $outputDir $folder
    if (Test-Path $target) {
        Remove-Item $target -Recurse -Force
    }
}

Get-ChildItem $outputDir -Filter "*.pdb" -ErrorAction SilentlyContinue | Remove-Item -Force

$guideContent = @"
HUONG DAN CAI DAT & CAP NHAT - LE VAN HOTEL (v$Version)
======================================================

1. CAI DAT LAN DAU:
   - Giai nen thu muc nay vao o D:\QuanITSoft.Hotel\
     (Khong nen dat trong C:\Program Files\ de tranh Windows chan quyen ghi du lieu)
   - Chay file QuanITSoft.Hotel.Desktop.exe (co the Send to -> Desktop de tao shortcut).
   - Lan dau mo len, phan mem se tu tao thu muc Data\QuanITSoft.Hotel.db va Logs\.

2. CAP NHAT PHIEN BAN MOI (KHONG MAT DU LIEU):
   - Tat hoan toan phan mem dang chay.
   - Chep de file QuanITSoft.Hotel.Desktop.exe moi vao dung thu muc D:\QuanITSoft.Hotel\.
   - Giu nguyen thu muc Data\ de bao toan 100% du lieu khach hang va phong.

3. TAI KHOAN MAC DINH LAN DAU:
   - Quan tri (Admin): admin / 123456
   - Le tan (User):    levan / 123456
"@

$guidePath = Join-Path $outputDir "HUONG_DAN_CAI_DAT.txt"
Set-Content -Path $guidePath -Value $guideContent -Encoding UTF8

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($outputDir, $zipPath, [System.IO.Compression.CompressionLevel]::Optimal, $false)

Write-Host ""
Write-Host "Dong goi thanh cong!" -ForegroundColor Green
Write-Host "Thu muc publish: $outputDir"
Write-Host "File nen gui khach: $zipPath"
Get-ChildItem $outputDir | Select-Object Name, Length
Get-Item $zipPath | Select-Object Name, Length
