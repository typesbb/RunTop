# 构建 Windows x64 自包含单文件并打 zip
# 用法: .\scripts\publish-windows.ps1 [-Version 0.1.0]

param(
    [string]$Version = "",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
Set-Location $Root

if ([string]::IsNullOrWhiteSpace($Version)) {
    $Version = (Select-Xml -Path "Directory.Build.props" -XPath "//Version").Node.InnerText.Trim()
}

$OutDir = Join-Path $Root "artifacts\publish\$Runtime"
$ZipDir = Join-Path $Root "artifacts"
$ZipName = "runtop-$Runtime-v$Version.zip"
$ZipPath = Join-Path $ZipDir $ZipName

Write-Host "Publishing RunTop $Version ($Runtime) ..."

if (Test-Path $OutDir) { Remove-Item $OutDir -Recurse -Force }
New-Item -ItemType Directory -Path $OutDir -Force | Out-Null

dotnet publish src/RunTop/RunTop.csproj `
    -c Release `
    -r $Runtime `
    --self-contained true `
    -o $OutDir

Copy-Item LICENSE.txt $OutDir -ErrorAction SilentlyContinue
Copy-Item README.md $OutDir -ErrorAction SilentlyContinue

if (Test-Path $ZipPath) { Remove-Item $ZipPath -Force }
Compress-Archive -Path (Join-Path $OutDir "*") -DestinationPath $ZipPath -Force

Write-Host "Done:"
Write-Host "  Folder: $OutDir"
Write-Host "  Zip:    $ZipPath"
