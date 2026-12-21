param(
    [Parameter(Mandatory = $true)]
    [string]$Exe,
    [int]$TimeoutSeconds = 120
)
$ErrorActionPreference = 'Stop'
$exePath = (Resolve-Path -LiteralPath $Exe).Path
$work = Join-Path (Get-Location) 'verify-run'
if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force }
New-Item -ItemType Directory -Path $work | Out-Null
$p = Start-Process -FilePath $exePath -ArgumentList '--verify' -WorkingDirectory $work -PassThru
if (-not $p.WaitForExit($TimeoutSeconds * 1000)) {
    try { $p.Kill($true) } catch { }
    Write-Host "FAIL: verification timed out after $TimeoutSeconds seconds"
    foreach ($name in 'verify.log', 'failure.txt') {
        $file = Join-Path $work $name
        if (Test-Path -LiteralPath $file) { Write-Host "--- $name ---"; Get-Content -LiteralPath $file }
    }
    exit 1
}
$exit = $p.ExitCode
foreach ($name in 'verify.log', 'failure.txt') {
    $file = Join-Path $work $name
    if (Test-Path -LiteralPath $file) { Write-Host "--- $name ---"; Get-Content -LiteralPath $file }
}
if ($exit -ne 0 -or -not (Test-Path -LiteralPath (Join-Path $work 'verify.log'))) {
    Write-Host "FAIL: verification exited with code $exit"
    exit 1
}
Write-Host "PASS: desktop verification exited with code 0"
