<#
  Builds the lab and measures it. Run from the project folder, with Unity closed and the laptop on mains power:
    powershell -ExecutionPolicy Bypass -File Tools\run_lab.ps1            full protocol, about 25 minutes
    powershell -ExecutionPolicy Bypass -File Tools\run_lab.ps1 -Quick     smoke test, about 3 minutes plus the build
#>
param([string]$Unity = "", [switch]$Quick, [switch]$SkipBuild, [int]$Cap = 0)
$ErrorActionPreference = "Stop"
$project = Split-Path $PSScriptRoot -Parent
Set-Location $project

if (-not $Unity) {
    $found = Get-ChildItem "C:\Program Files\Unity\Hub\Editor\6000.3.*\Editor\Unity.exe" -ErrorAction SilentlyContinue | Sort-Object FullName | Select-Object -Last 1
    if ($found) { $Unity = $found.FullName }
}
if (-not $SkipBuild) {
    if (-not $Unity -or -not (Test-Path $Unity)) { throw "Unity 6.3 not found. Pass -Unity 'C:\path\to\Unity.exe'." }
    Write-Host "Building with $Unity (the first run imports everything and is slow)..."
    New-Item -ItemType Directory -Force "Logs" | Out-Null
    $log = Join-Path $project "Logs\build.log"
    $unityArgs = "-batchmode -quit -projectPath `"$project`" -executeMethod NprLab.EditorTools.LabSetup.SetUpAndBuild -logFile `"$log`""
    $p = Start-Process $Unity -ArgumentList $unityArgs -PassThru -Wait
    if ($p.ExitCode -ne 0) {
        Select-String -Path $log -Pattern "error CS|Shader error|NPR Lab|Exception" | Select-Object -First 20 | ForEach-Object { Write-Host $_.Line }
        throw "Unity exited with code $($p.ExitCode). Full log: $log"
    }
}
$exe = Join-Path $project "Builds\Release\NprLab.exe"
if (-not (Test-Path $exe)) { throw "Player not found at $exe" }

$out = Join-Path $project ("Results\" + (Get-Date -Format "yyyyMMdd-HHmmss"))
New-Item -ItemType Directory -Force $out | Out-Null
$ram = @(Get-CimInstance Win32_PhysicalMemory | Select-Object DeviceLocator, @{n="GB";e={$_.Capacity/1GB}}, ConfiguredClockSpeed)
ConvertTo-Json -InputObject $ram | Set-Content (Join-Path $out "memory.json")

function Invoke-Lab([string]$mode, [string]$extra) {
    $playerArgs = "-nprRun $mode -nprOut `"$out`" $extra -logFile `"$(Join-Path $out "$mode.log")`""
    $r = Start-Process $exe -ArgumentList $playerArgs -PassThru -Wait
    if ($r.ExitCode -ne 0) { throw "The $mode run failed. See $(Join-Path $out "$mode.log")" }
}
Write-Host "Stability capture..."
Invoke-Lab "capture" ""
Write-Host "Performance run. Leave the laptop alone until it finishes..."
if ($Quick) { Invoke-Lab "perf" "-nprWarmup 10 -nprRuns 1 -nprSeconds 20 -nprCap $Cap" } else { Invoke-Lab "perf" "-nprCap $Cap" }

$perf = Get-Content (Join-Path $out "metrics.json") -Raw | ConvertFrom-Json
$stab = Get-Content (Join-Path $out "stability.json") -Raw | ConvertFrom-Json
Write-Host ""
Write-Host "GPU: $($perf.machine.gpu)  API: $($perf.machine.api)"
$ram | Format-Table | Out-String | Write-Host
$perf.runs | Select-Object variant, run,
    @{n="frame p50";e={"{0:0.0}" -f $_.frameMs.median}}, @{n="frame p95";e={"{0:0.0}" -f $_.frameMs.p95}}, @{n="frame p99";e={"{0:0.0}" -f $_.frameMs.p99}},
    @{n="GPU p50";e={"{0:0.0}" -f $_.gpuMs.median}}, @{n="GPU p95";e={"{0:0.0}" -f $_.gpuMs.p95}},
    @{n="main p95";e={"{0:0.0}" -f $_.cpuMainMs.p95}}, @{n="render p95";e={"{0:0.0}" -f $_.cpuRenderMs.p95}} | Format-Table -AutoSize | Out-String | Write-Host
foreach ($g in ($perf.runs | Group-Object variant)) {
    $v = $g.Group | ForEach-Object { $_.frameMs.p95 }; $m = $v | Measure-Object -Minimum -Maximum
    if ($g.Count -gt 1 -and $m.Minimum -gt 0) { Write-Host ("{0}: p95 spread between runs {1:0.0}% (E0 needs 5% or less)" -f $g.Name, (100 * ($m.Maximum - $m.Minimum) / $m.Minimum)) }
}
Write-Host "Still test: $($stab.stillTest)"
$stab.scores | Select-Object variant, clip, @{n="jumping %";e={"{0:0.00}" -f $_.poppingPercent}}, @{n="excess %";e={"{0:0.00}" -f $_.excessPoppingPercent}} | Format-Table -AutoSize | Out-String | Write-Host
if (-not $perf.runs[0].gpuTimingAvailable) { Write-Warning "This driver returned no GPU timings. Use frame time, or capture with RenderDoc." }
if ($Quick) { Write-Warning "Quick run: useful as a smoke test, not as a measurement." }
Write-Host "Results: $out"
