<#
.SYNOPSIS
    Builds everything and makes the release zip, laid out to unpack over an SPT folder.

.EXAMPLE
    .\scripts\package.ps1 -SPTPath C:\SPT

.NOTES
    -SPTPath is an SPT 5 install that has been launched once: the client plugin compiles
    against the interop assemblies BepInEx generates on first start, the server mod against SPT_Runtime. Needs the
    .NET 10 SDK.

    The zip leaves out icons.json on purpose: unpacking over an existing install would replace
    the user's own icons. The plugin runs without one, and the editor writes it on first save.
#>
param(
    [string] $SPTPath = $env:SPT_PATH,
    # Defaults to the version in Directory.Build.props, the one all three parts are built with
    [string] $Version
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent

$builtVersion = ([xml](Get-Content (Join-Path $root "Directory.Build.props") -Raw)).Project.PropertyGroup.Version
if (-not $Version) {
    $Version = $builtVersion
}
elseif ($Version -ne $builtVersion) {
    throw "-Version $Version doesn't match Directory.Build.props ($builtVersion): bump it there instead."
}

if (-not $SPTPath -or -not (Test-Path (Join-Path $SPTPath "BepInEx\interop\Assembly-CSharp.dll"))) {
    throw "Pass -SPTPath: an SPT 5 install folder that has been launched once (e.g. -SPTPath H:\SPT5.X)."
}

# The .NET 10 SDK: on PATH, or a user-local install
$dotnet = "dotnet"
$local = Join-Path $env:USERPROFILE ".dotnet\dotnet.exe"
if (Test-Path $local) {
    $dotnet = $local
}

function Invoke-Step([string] $title, [scriptblock] $step) {
    Write-Host "== $title" -ForegroundColor Cyan
    & $step
    if ($LASTEXITCODE -ne 0) {
        throw "$title failed"
    }
}

Invoke-Step "Server mod" { & $dotnet build "$root\src\NamePlate\NamePlate.csproj" -c Release -v q -nologo "-p:SPTPath=$SPTPath" }
Invoke-Step "Client plugin" { & $dotnet build "$root\src\NamePlate.Client\NamePlate.Client.csproj" -c Release -v q -nologo "-p:SPTPath=$SPTPath" }
# A folder of its own, emptied each run, so an editor someone has open elsewhere can't block it
$editorOut = Join-Path $root "dist\build\editor"
Remove-Item $editorOut -Recurse -Force -ErrorAction SilentlyContinue
Invoke-Step "Editor" { & $dotnet publish "$root\src\NamePlate.Editor\NamePlate.Editor.csproj" -c Release -v q -nologo -o $editorOut }

# The layout of an SPT install
$staging = Join-Path $root "dist\staging"
Remove-Item $staging -Recurse -Force -ErrorAction SilentlyContinue
$server = New-Item -ItemType Directory -Force (Join-Path $staging "SPT_Runtime\user\mods\NamePlate")
$plugin = New-Item -ItemType Directory -Force (Join-Path $staging "BepInEx\plugins\NamePlate")
$library = New-Item -ItemType Directory -Force (Join-Path $plugin "icons\library")

Copy-Item "$root\src\NamePlate\bin\Release\net10.0\NamePlate.dll" $server
Copy-Item "$root\LICENSE" $server
Copy-Item "$root\src\NamePlate.Client\bin\Release\NamePlate.Client.dll" $plugin
# The editor goes in the SPT folder itself, next to EscapeFromTarkov.exe, where people find it.
# It finds its SPT install by looking at the folder it's in and the ones above.
Copy-Item (Join-Path $editorOut "NamePlate.Editor.exe") (Join-Path $staging "Name Plate.exe")
Copy-Item "$root\src\NamePlate.Client\icons\library\*.png" $library
Copy-Item "$root\LICENSE" $plugin

$zip = Join-Path $root "dist\NamePlate-$Version-SPT5.0.zip"
Remove-Item $zip -Force -ErrorAction SilentlyContinue

# Each file added by hand with a "/" path: in Windows PowerShell 5.1 both Compress-Archive and
# ZipFile.CreateFromDirectory write "\" into entry names, which some extractors and mod managers
# get wrong.
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::Open($zip, [IO.Compression.ZipArchiveMode]::Create)
try {
    Get-ChildItem $staging -Recurse -File | ForEach-Object {
        $entry = $_.FullName.Substring($staging.Length + 1).Replace("\", "/")
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $_.FullName, $entry, [IO.Compression.CompressionLevel]::Optimal)
    }
}
finally {
    $archive.Dispose()
}
Remove-Item $staging -Recurse -Force

Write-Host ""
Write-Host "Release archive: $zip" -ForegroundColor Green
$archive = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    if ($archive.Entries | Where-Object { $_.FullName.Contains("\") }) {
        throw "The zip has backslashes in its paths"
    }

    $archive.Entries | Where-Object { $_.Length -gt 0 -and $_.FullName -notlike "*/icons/library/*" } | ForEach-Object { "  $($_.FullName)  ($([math]::Round($_.Length / 1KB)) KB)" }
    "  BepInEx/plugins/NamePlate/icons/library/  ($(@($archive.Entries | Where-Object { $_.FullName -like '*/icons/library/*.png' }).Count) icons)"
}
finally {
    $archive.Dispose()
}
