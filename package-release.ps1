param(
    [string]$GameDir = "C:\Program Files (x86)\Steam\steamapps\common\Casualties Unknown Demo",
    [string]$Version = "0.2.0"
)

$ErrorActionPreference = "Stop"
$ProjectVersion = "0.2.0"
if ($Version -ne $ProjectVersion) {
    throw "Package version $Version does not match project release version $ProjectVersion."
}

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$dist = Join-Path $root "dist"
$stage = Join-Path $dist "Scav.ExtremeSettings-$Version"
$project = Join-Path $root "Scav.ExtremeSettings.csproj"

dotnet msbuild $project /p:Configuration=Release /p:GameDir="$GameDir"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if (Test-Path -LiteralPath $stage) { Remove-Item -Recurse -Force -LiteralPath $stage }
New-Item -ItemType Directory -Force -Path (Join-Path $stage "BepInEx\patchers") | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $stage "BepInEx\config") | Out-Null
Copy-Item -Force (Join-Path $root "bin\Release\Scav.ExtremeSettings.Patcher.dll") (Join-Path $stage "BepInEx\patchers")
Copy-Item -Force (Join-Path $root "config\extreme-settings.template.json") (Join-Path $stage "BepInEx\config\Scav.ExtremeSettings.json")
Copy-Item -Force (Join-Path $root "install-extreme-settings.cmd") (Join-Path $stage "install-extreme-settings.cmd")
Copy-Item -Force (Join-Path $root "README.md") (Join-Path $stage "README.md")
Copy-Item -Force (Join-Path $root "CHANGELOG.md") (Join-Path $stage "CHANGELOG.md")
Copy-Item -Force (Join-Path $root "RELEASE_NOTES.md") (Join-Path $stage "RELEASE_NOTES.md")

$archive = Join-Path $dist "Scav.ExtremeSettings-$Version.zip"
if (Test-Path -LiteralPath $archive) { Remove-Item -Force -LiteralPath $archive }
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $archive
Write-Host "Created $archive"
