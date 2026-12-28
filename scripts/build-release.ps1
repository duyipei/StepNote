param(
    [string]$Version = "",
    [switch]$SkipTests,
    [switch]$SkipInstaller,
    [switch]$VerifyDesktop
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

function Set-MediumIntegrity([string]$Path) {
    if (Test-Path -LiteralPath $Path) {
        icacls $Path /setintegritylevel Medium | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Failed to set Medium integrity on $Path" }
    }
}

[xml]$project = Get-Content -LiteralPath 'src\StepNote\StepNote.csproj' -Raw
$projectVersion = [string]($project.Project.PropertyGroup.Version | Select-Object -First 1)
if ([string]::IsNullOrWhiteSpace($projectVersion)) { throw 'StepNote.csproj has no Version property.' }
if ($Version -and $Version -ne $projectVersion) {
    throw "Version mismatch: release '$Version' does not match StepNote.csproj '$projectVersion'."
}
$Version = $projectVersion
Write-Host "Building StepNote $Version"

if (Test-Path -LiteralPath 'dist') { Remove-Item -LiteralPath 'dist' -Recurse -Force }

if (-not $SkipTests) {
    dotnet test StepNote.sln -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Unit tests failed.' }
}

dotnet publish src\StepNote\StepNote.csproj -c Release -p:DebugType=None -p:DebugSymbols=false -o dist
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }
if (-not (Test-Path -LiteralPath 'dist\StepNote.exe')) { throw 'Published dist\StepNote.exe is missing.' }
# Workspace files may inherit a Low integrity label; a Low-IL process cannot write the user's Medium-IL database.
Set-MediumIntegrity 'dist\StepNote.exe'
Set-MediumIntegrity 'src\StepNote\bin\Release\net9.0-windows\win-x64\StepNote.exe'

if (-not $SkipInstaller) {
    $candidates = @(
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
        "${env:ProgramFiles(x86)}\Inno Setup 7\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 7\ISCC.exe",
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 7\ISCC.exe')
    )
    $iscc = $candidates | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
    if (-not $iscc) {
        $command = Get-Command ISCC.exe -ErrorAction SilentlyContinue
        if ($command) { $iscc = $command.Source }
    }
    if (-not $iscc) {
        throw 'ISCC.exe (Inno Setup 6 or newer) was not found. Install Inno Setup or pass -SkipInstaller.'
    }
    & $iscc 'installer\StepNote.iss' "/DAppVersion=$Version"
    if ($LASTEXITCODE -ne 0) { throw 'Inno Setup compilation failed.' }
    if (-not (Test-Path -LiteralPath 'dist\StepNote-Setup.exe')) { throw 'Installer dist\StepNote-Setup.exe is missing.' }
    Set-MediumIntegrity 'dist\StepNote-Setup.exe'
}

$artifacts = @('dist\StepNote.exe', 'dist\StepNote-Setup.exe') | Where-Object { Test-Path -LiteralPath $_ }
$checksums = foreach ($file in $artifacts) {
    $hash = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $([IO.Path]::GetFileName($file))"
}
$checksums | Set-Content -LiteralPath 'dist\SHA256SUMS.txt' -Encoding ascii

if ($VerifyDesktop) {
    # The app needs a normal-integrity location for HKCU autostart checks and bundle extraction.
    $tempDir = Join-Path $env:TEMP ('StepNoteVerify-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tempDir | Out-Null
    try {
        $copy = Join-Path $tempDir 'StepNote.exe'
        Copy-Item -LiteralPath 'dist\StepNote.exe' -Destination $copy
        Set-MediumIntegrity $copy
        & "$PSScriptRoot\verify.ps1" -Exe $copy
        if ($LASTEXITCODE -ne 0) { throw 'Desktop verification failed.' }
    }
    finally {
        Remove-Item -LiteralPath $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Get-ChildItem -LiteralPath 'dist' | Select-Object Name, Length
