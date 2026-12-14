$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
$Project = Join-Path $Root "Monterssh.Windows\Monterssh.Windows.csproj"
$Output = Join-Path $Root "dist\win-x64"
dotnet publish $Project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $Output
Write-Host "Published: $Output\Monterssh.exe"
