$ErrorActionPreference = "Stop"
Set-Location "${PSScriptRoot}\.."

Add-Type -AssemblyName System.IO.Compression.FileSystem

$godotVersion = "4.8"
$godotRelease = "stable"
$godotVersionSlug = "${godotVersion}-${godotRelease}"
$godotBaseName = "Godot_v${godotVersionSlug}_mono_win64"

$godotZipName = "${godotBaseName}.zip"
$godotUrl = "https://github.com/godotengine/godot/releases/download/${godotVersionSlug}/${godotZipName}"
$godotZipPath = ".\tmp\${godotZipName}"
$godotInstallPath = ".\Godot"

$templatesZipName = "Godot_v${godotVersionSlug}_mono_export_templates.tpz"
$templatesUrl = "https://github.com/godotengine/godot/releases/download/${godotVersionSlug}/${templatesZipName}"
$templatesZipPath = ".\tmp\${templatesZipName}"
$templatesZipGlob = 'windows_*_x86_64*.exe'
$templatesInstallPath = "${env:APPDATA}\Godot\export_templates\${godotVersion}.${godotRelease}.mono"

New-Item -Path ".\tmp" -ItemType Directory -Force | Out-Null

# Downloads to a temporary name first, so that an interrupted download isn't taken for a finished one next time.
function Get-Download($description, $url, $path) {
    if (!(Test-Path -Path $path)) {
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Write-Host "Downloading ${description}..."
        Invoke-WebRequest -Uri $url -OutFile "${path}.part"
        Move-Item -Path "${path}.part" -Destination $path -Force
    }
}

# PowerShell doesn't stop on a native command's failure, so check its exit code.
function Invoke-Native([scriptblock] $command) {
    & $command
    if ($LASTEXITCODE -ne 0) {
        throw "Failed with exit code ${LASTEXITCODE}: $command"
    }
}

Get-Download "Godot" $godotUrl $godotZipPath
Get-Download "Godot export templates" $templatesUrl $templatesZipPath

Write-Host "Extracting Godot runtime+editor binaries into ${godotInstallPath}..."
Expand-Archive -Path $godotZipPath -DestinationPath "." -Force
Remove-Item -Path $godotInstallPath -Recurse -Force -ErrorAction SilentlyContinue
Rename-Item -Path $godotBaseName -NewName $godotInstallPath
Rename-Item -Path "${godotInstallPath}\${godotBaseName}.exe" -NewName "Godot.exe"
Rename-Item -Path "${godotInstallPath}\${godotBaseName}_console.exe" -NewName "Godot_console.exe"
Write-Host "- Successfully extracted Godot" -ForegroundColor Green

Write-Host "Extracting export templates into ${templatesInstallPath}..."
if (-not (Test-Path -Path $templatesInstallPath)) {
    New-Item -Path $templatesInstallPath -ItemType Directory -Force | Out-Null
}
# .NET methods are best passed absolute paths (hence Convert-Path) because they resolve paths relative to
# *PowerShell's launch directory* rather than the current working directory.
$zip = [System.IO.Compression.ZipFile]::OpenRead((Convert-Path $templatesZipPath))
try {
    $zip.Entries | Where-Object { $_.Name -like $templatesZipGlob } | ForEach-Object {
        $destPath = Join-Path -Path $templatesInstallPath -ChildPath $_.Name
        [System.IO.Compression.ZipFileExtensions]::ExtractToFile($_, $destPath, $true)
        Write-Host "- Successfully extracted $($_.Name)" -ForegroundColor Green
    }
}
finally {
    $zip.Dispose()
}

Invoke-Native { dotnet restore }
# CI makes no commits, so it needs no Git hooks. Husky, which installs them, is the only tool to restore.
if ($env:CI -ne "true") {
    Invoke-Native { dotnet tool restore }
    Invoke-Native { dotnet husky install }
}

# Imports the game's assets and scans its scripts' classes. gdUnit4Net imports a project it finds unimported by
# running the editor for 100 frames, which is too short with Dialogue Manager's editor plugin.
Write-Host "Importing the game's assets..."
Invoke-Native { & "${godotInstallPath}\Godot_console.exe" --headless --path game --import }
