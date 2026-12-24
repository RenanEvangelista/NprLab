<#
  Builds the fight, tests its rules, takes the pictures and measures it. Run from the project folder, with Unity closed and the laptop on mains power:
    powershell -ExecutionPolicy Bypass -File Tools\run_fight.ps1                    every step with the full protocol, about 20 minutes
    powershell -ExecutionPolicy Bypass -File Tools\run_fight.ps1 -Quick             same steps, with up to 1 minute of measurement
    powershell -ExecutionPolicy Bypass -File Tools\run_fight.ps1 -Only Tests        one step: Build, Tests, Shots or Measure
    powershell -ExecutionPolicy Bypass -File Tools\run_fight.ps1 -Only Shots,Measure -Quick
  -Rehearsal measures even with Blender or Unity open, and marks the numbers as not official.
#>
param([string]$Unity = "", [string[]]$Only = @("Build", "Tests", "Shots", "Measure"), [switch]$Quick, [switch]$Rehearsal, [int]$Cap = 0, [string]$Out = "")
$ErrorActionPreference = "Stop"
$project = Split-Path $PSScriptRoot -Parent
Set-Location $project
$Only = @($Only | ForEach-Object { $_ -split "," } | ForEach-Object { $_.Trim() })          # -File passes a list as one text
foreach ($step in $Only) { if (@("Build", "Tests", "Shots", "Measure") -notcontains $step) { throw "Unknown step '$step'. Use Build, Tests, Shots or Measure." } }

$exe = Join-Path $project "Builds\Fight\NprLabLuta.exe"
if (-not $Out) { $Out = Join-Path $project ("Results\fight-" + (Get-Date -Format "yyyyMMdd-HHmmss")) }
$Out = [IO.Path]::GetFullPath($Out)
New-Item -ItemType Directory -Force $Out | Out-Null

function Assert-EditorClosed {
    # The Unity CLI passes the signed-in session to the editor. Started directly, Unity.exe finds no Personal license (exit code 198).
    if (-not (Get-Command unity -ErrorAction SilentlyContinue)) { throw "Unity CLI not found. Install it with: irm https://unity.com/install.ps1 | iex" }
    if ($Unity -and -not (Test-Path $Unity)) { throw "Unity not found at $Unity" }
    $open = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -match "-projectpath" -and $_.CommandLine -like "*$project*" }
    if ($open) { throw "The project is open in Unity (process $(@($open)[0].ProcessId)). Close it first." }
}
function Get-EditorArgs { if ($Unity) { @("--editor-path", $Unity) } else { @() } }                 # default: the version in ProjectVersion.txt
function Show-Log([string]$log, [string]$pattern) {
    if (Test-Path $log) { Select-String -Path $log -Pattern $pattern | Select-Object -First 20 | ForEach-Object { Write-Host $_.Line } }
}
function Invoke-Fight([string]$name, [string]$playerArgs) {
    if (-not (Test-Path $exe)) { throw "Player not found at $exe. Run the Build step." }
    $log = Join-Path $Out "$name.log"
    $r = Start-Process $exe -ArgumentList "$playerArgs -logFile `"$log`"" -PassThru -Wait
    Show-Log $log "Exception|Shader error|NPR Lab"
    if ($r.ExitCode -ne 0) { throw "The $name run failed with code $($r.ExitCode). See $log" }
}

if ($Only -contains "Build") {
    Assert-EditorClosed
    Write-Host "Building the fight..."
    $log = Join-Path $Out "build.log"
    $cli = @("run", $project, "--log-file", $log, "--no-tail", "--non-interactive") + (Get-EditorArgs) + @("--", "-executeMethod", "NprLab.EditorTools.LabSetup.SetUpAndBuildFight")
    & unity $cli
    $code = $LASTEXITCODE
    Show-Log $log "error CS|Shader error|NPR Lab|Exception|No valid Unity"
    if ($code -ne 0) { throw "The build failed with code $code. Full log: $log" }
}

if ($Only -contains "Tests") {
    Assert-EditorClosed
    Write-Host "Testing the rules (EditMode)..."
    $log = Join-Path $Out "tests.log"; $xml = Join-Path $Out "tests.xml"
    $cli = @("test", $project, "--mode", "EditMode", "--output", $xml, "--non-interactive") + (Get-EditorArgs) + @("--", "-logFile", $log)
    & unity $cli | Out-Null
    $code = $LASTEXITCODE
    if (-not (Test-Path $xml)) { Show-Log $log "error CS|Exception|No valid Unity"; throw "The tests did not run (code $code). Full log: $log" }
    $tests = New-Object Xml.XmlDocument
    $tests.Load($xml)
    $run = $tests.DocumentElement
    Write-Host ("Tests: {0} passed, {1} failed, {2} in all" -f $run.passed, $run.failed, $run.total)
    foreach ($t in $tests.SelectNodes("//test-case[@result='Failed']")) { Write-Host "FAILED $($t.fullname)"; Write-Host $t.failure.message.InnerText }
    if ($code -ne 0 -or [int]$run.total -eq 0) { throw "The tests did not pass. Report: $xml" }
}

if ($Only -contains "Shots") {
    Write-Host "Pictures..."
    Invoke-Fight "shots" "-nprFightShots `"$(Join-Path $Out "shots")`""
}

if ($Only -contains "Measure") {
    $notes = @()
    if ($Quick) { $notes += "quick run" }
    if ($Rehearsal) { $notes += "rehearsal" }
    $busy = @(Get-Process blender, Unity -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path -notlike "*\Unity\bin\*" })      # unity.exe there is the CLI
    if ($busy.Count) {
        $names = ($busy | ForEach-Object { "$($_.ProcessName) $($_.Id)" }) -join ", "
        if (-not $Rehearsal) { throw "Close these first, or use -Rehearsal: $names" }
        $notes += "open at the same time: $names"
    }
    $power = Get-CimInstance -Namespace root\wmi -ClassName BatteryStatus -ErrorAction SilentlyContinue
    if ($power -and -not @($power)[0].PowerOnline) {
        if (-not $Rehearsal) { throw "The laptop is on battery. Plug it in, or use -Rehearsal." }
        $notes += "on battery"
    }
    $ram = @(Get-CimInstance Win32_PhysicalMemory | Select-Object DeviceLocator, @{n="GB";e={$_.Capacity/1GB}}, ConfiguredClockSpeed)
    ConvertTo-Json -InputObject $ram | Set-Content (Join-Path $Out "memory.json")

    Write-Host "Measuring. Leave the laptop alone until it finishes..."
    $size = if ($Quick) { "-nprWarmup 5 -nprRuns 1 -nprSeconds 15 -nprCommands 20" } else { "" }
    Invoke-Fight "measure" "-nprFight perf,alloc,response,framing -nprOut `"$Out`" -nprCap $Cap $size -nprNote `"$($notes -join '; ')`""

    $m = Get-Content (Join-Path $Out "metrics.json") -Raw | ConvertFrom-Json
    $i = 0
    Write-Host ""
    Write-Host "GPU: $($m.machine.gpu)  API: $($m.machine.api)  $($m.machine.resolution)  power: $($m.machine.battery)"
    $m.runs | ForEach-Object {
        $r = $_; $cpu = $m.fightCpuMs[$i++]
        [pscustomobject]@{ run = $r.run; "frame p50" = "{0:0.0}" -f $r.frameMs.median; p95 = "{0:0.0}" -f $r.frameMs.p95; p99 = "{0:0.0}" -f $r.frameMs.p99; max = "{0:0.0}" -f $r.frameMs.max
            "GPU p50" = "{0:0.0}" -f $r.gpuMs.median; "GPU p99" = "{0:0.0}" -f $r.gpuMs.p99; "main p99" = "{0:0.0}" -f $r.cpuMainMs.p99; "render p99" = "{0:0.0}" -f $r.cpuRenderMs.p99; "fight p99" = "{0:0.00}" -f $cpu.p99 }
    } | Format-Table -AutoSize | Out-String | Write-Host
    $a = $m.allocation
    Write-Host ("Memory per frame: {0:0} bytes; {1:0} without the HUD, {2:0} with the fight stopped, {3:0} without both. Counter: {4}, works: {5}" -f $a.bytesPerFrame, $a.withoutHud, $a.fightStopped, $a.fightStoppedWithoutHud, $a.counter, $a.counterWorks)
    foreach ($r in $m.response) { Write-Host ("Command to new pose at {0} FPS: p50 {1:0.0} ms, p95 {2:0.0} ms ({3} commands, {4} missed). Target: p95 up to 50 ms" -f $r.fps, $r.toFrameEndMs.median, $r.toFrameEndMs.p95, $r.commands, $r.missed) }
    $f = $m.framing
    Write-Host ("Both whole in the picture, up to 4 m: {0:0.0}% of {1} samples (needs 95%); {2:0.0}% without counting the scarves. Contact pose in the frame of the hit: {3} of {4}" -f $f.bothWholePercent, $f.samplesUpTo4m, $f.bothWholeWithoutScarfPercent, $f.contactPoseSameFrame, $f.mainHits)
    $slow = @($m.runs | Where-Object { $_.frameMs.p99 -gt 33.33 })
    if ($slow.Count) { Write-Warning "p99 above 33.33 ms in $($slow.Count) of $(@($m.runs).Count) runs." }
    if (@($m.runs).Count -and -not $m.runs[0].gpuTimingAvailable) { Write-Warning "This driver returned no GPU timings. Use frame time, or capture with RenderDoc." }
    if (-not $m.official) { Write-Warning "NOT OFFICIAL. $($m.note)" }
}
Write-Host "Results: $Out"
