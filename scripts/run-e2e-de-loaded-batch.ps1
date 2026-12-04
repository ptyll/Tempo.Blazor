# Loaded DocumentEditor E2E batch: the 12 stable DocumentEditor E2E classes, N rounds, under artificial CPU load.
# Busy-loop processes are pinned to a core set (taskset on Linux, ProcessorAffinity on Windows) and the dotnet test
# runs on the same cores, so the specs see the contention a shared CI/dev machine produces. Reports how many
# rounds in a row were green. Linux twin with the same contract: scripts/run-e2e-de-loaded-batch.sh.
# See docs/e2e-test-lanes.md ("Loaded DocumentEditor batch").
#
#   scripts/run-e2e-de-loaded-batch.ps1 [-Rounds 10] [-BusyProcesses 20] [-Cores 8-23] [-Target 10] [-Build] [-KeepGoing] [-MaxMinutes n] [-Filter <vstest>]
#
# Output: artifacts/e2e-loaded/<timestamp>/round-<n>.trx + round-<n>.log + summary.json + summary.txt
# Exit code: 0 when the consecutive green streak reached -Target, 1 otherwise.
param(
    [int]$Rounds = 10,
    [int]$BusyProcesses = 20,
    # Core list ("8-23" or "0,2,4-7"). Default: 8-23 on a machine with >= 24 cores, else every core.
    [string]$Cores = '',
    # Consecutive green rounds that count as acceptance.
    [int]$Target = 10,
    # Build the E2E project first (default: --no-build, the tree must be built already).
    [switch]$Build,
    # Keep running after a red round (default: stop at the first red round).
    [switch]$KeepGoing,
    # Wall-clock budget in minutes: no new round starts once it is used up (0 = unlimited).
    [int]$MaxMinutes = 0,
    # Replace the 12-class filter.
    [string]$Filter = ''
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'tests/Tempo.Blazor.E2E/Tempo.Blazor.E2E.csproj'
$isWin = $env:OS -eq 'Windows_NT'
$cpuCount = [Environment]::ProcessorCount
if (-not $Cores) { $Cores = if ($cpuCount -ge 24) { '8-23' } else { "0-$($cpuCount - 1)" } }

$deClasses = @(
    'DocumentEditorRibbonE2ETests', 'DocumentEditorRedesignPhase2E2ETests', 'DocumentEditorPhase5ReviewE2ETests',
    'DocumentEditorCanvasContentControlsE2ETests', 'DocumentEditorCanvasCommandRegistryE2ETests', 'DocumentEditorModalityE2ETests',
    'DocumentEditorTokenMenuE2ETests', 'DocumentEditorCanvasTableE2ETests', 'DocumentEditorOverlayBoxesE2ETests',
    'DocumentEditorRedesignPhase6E2ETests', 'DocumentEditorRedesignPhase7E2ETests', 'DocumentEditorRedesignPhase9E2ETests'
)
if (-not $Filter) { $Filter = ($deClasses | ForEach-Object { "ClassName~$_" }) -join '|' }

# The demo hosts inherit the process culture; several specs assert English text.
$env:LANG = 'en_US.UTF-8'
if ($isWin) { $env:LC_ALL = 'en_US.UTF-8' }
elseif ((& locale -a 2>$null) -match '^en_US\.utf-?8$') { $env:LC_ALL = 'en_US.UTF-8' }
else { Remove-Item Env:LC_ALL, Env:LC_MESSAGES, Env:LC_CTYPE -ErrorAction SilentlyContinue }
if (-not $isWin -and -not $env:PLAYWRIGHT_HOST_PLATFORM_OVERRIDE -and (Test-Path /etc/os-release)) {
    $os = @{}; Get-Content /etc/os-release | ForEach-Object { if ($_ -match '^(\w+)="?([^"]*)"?$') { $os[$Matches[1]] = $Matches[2] } }
    if ($os['ID'] -eq 'ubuntu' -and [version]($os['VERSION_ID']) -ge [version]'25.0') { $env:PLAYWRIGHT_HOST_PLATFORM_OVERRIDE = 'ubuntu24.04-x64' }
}

function Get-AffinityMask([string]$list) {
    [long]$mask = 0
    foreach ($part in $list.Split(',')) {
        if ($part -match '^(\d+)-(\d+)$') { $Matches[1]..$Matches[2] | ForEach-Object { $mask = $mask -bor (1L -shl [int]$_) } }
        else { $mask = $mask -bor (1L -shl [int]$part) }
    }
    $mask
}

$runId = Get-Date -Format 'yyyyMMdd-HHmmss'
$out = Join-Path $repoRoot "artifacts/e2e-loaded/$runId"
New-Item -ItemType Directory -Force -Path $out | Out-Null
$summaryTxt = Join-Path $out 'summary.txt'
function Say([string]$m) { Write-Host "[e2e-loaded] $m"; Add-Content -Path $summaryTxt -Value "[e2e-loaded] $m" }

$script:busy = @()
function Start-Load {
    for ($i = 0; $i -lt $BusyProcesses; $i++) {
        if ($isWin) {
            $p = Start-Process -FilePath (Get-Process -Id $PID).Path -ArgumentList '-NoProfile', '-Command', 'while ($true) {}' -WindowStyle Hidden -PassThru
            $p.ProcessorAffinity = [IntPtr](Get-AffinityMask $Cores)
        } else {
            $p = Start-Process -FilePath taskset -ArgumentList "-c $Cores bash -c `"while :; do :; done`"" -PassThru
        }
        $script:busy += $p
    }
}
function Stop-Load {
    foreach ($p in $script:busy) { try { Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue } catch { } }
    $script:busy = @()
}
function Get-LoadAvg([int]$Fields = 3) {
    if ($isWin -or -not (Test-Path /proc/loadavg)) { return $null }
    ((Get-Content /proc/loadavg -TotalCount 1) -split ' ' | Select-Object -First $Fields) -join ' '
}

# PIDs listening on a TCP port (Linux): lsof, else ss, else fuser.
$script:portTool = @('lsof', 'ss', 'fuser') | Where-Object { Get-Command $_ -ErrorAction SilentlyContinue } | Select-Object -First 1
$script:portToolWarned = $false
function Get-ListenerPids([int]$port) {
    try {
        switch ($script:portTool) {
            'lsof' { & lsof -ti "tcp:$port" -sTCP:LISTEN 2>$null }
            'ss' { & ss -H -ltnp "sport = :$port" 2>$null | ForEach-Object { [regex]::Matches($_, 'pid=(\d+)') | ForEach-Object { $_.Groups[1].Value } } | Sort-Object -Unique }
            'fuser' { (& fuser -n tcp $port 2>$null) -split '\s+' | Where-Object { $_ -match '^\d+$' } }
        }
    } catch { }
}
function Clear-Hosts {
    # A host left behind by a killed test process keeps its port; the next round would adopt it half-dead.
    # Never throws (it also runs from `finally`, where a failure would hide the real result).
    if ($env:TM_E2E_SELF_HOST -eq 'false') { return }
    $ErrorActionPreference = 'Continue'
    if ($isWin) {
        try { . (Join-Path $PSScriptRoot 'e2e-lane-common.ps1'); [void](Clear-E2EOrphanedHosts -Reason 'between loaded rounds') } catch { Write-Warning "host reaping failed: $_" }
        return
    }
    if (-not $script:portTool) {
        if (-not $script:portToolWarned) { $script:portToolWarned = $true; Say 'warning: none of lsof, ss or fuser is installed - leftover demo hosts cannot be reaped between rounds' }
        return
    }
    foreach ($port in 5100, 7106, 5010, 7107, 7108) {
        foreach ($id in @(Get-ListenerPids $port)) {
            Say "reaping leftover listener on $port (pid $id)"
            try { & kill -TERM $id 2>$null; Start-Sleep -Seconds 1; & kill -KILL $id 2>$null } catch { }
        }
    }
}

# The test run's whole process tree (dotnet test, testhost, the demo hosts, every Playwright browser). Killing only the dotnet pid orphans the
# browsers, so a Ctrl+C / terminating error / finished-but-leaky round ends the whole tree. Linux: the run starts through setsid, so it leads its
# own process group (a child started by pwsh is never a group leader, setsid execs in place, the group id IS the pid) - the id is recorded at
# launch and the group is killed with `kill -- -pgid`, never looked up later. Windows: `taskkill /T` walks the tree from the launcher pid, which
# only works while the launcher is alive - once dotnet test has exited its children are re-parented and the tree is gone, so a leaky finished
# round is cleaned by Clear-Hosts (the fixed ports) and e2e-lane-common.ps1, not by this function. Never throws (it also runs from `finally`).
$script:testProc = $null
$script:testPgid = $null
function Stop-TestTree {
    $p = $script:testProc
    if (-not $p) { return }
    $ErrorActionPreference = 'Continue'
    try {
        if ($isWin) {
            & taskkill /T /F /PID $p.Id 2>&1 | Out-Null
        } else {
            $pgid = $script:testPgid
            & kill -TERM -- "-$pgid" 2>$null
            if (-not $p.HasExited) { [void]$p.WaitForExit(5000) }
            & kill -KILL -- "-$pgid" 2>$null
        }
    } catch { }
    $script:testProc = $null
    $script:testPgid = $null
}

if (-not $isWin -and -not (Get-Command taskset -ErrorAction SilentlyContinue)) { throw 'taskset is required on Linux' }

try {
    if ($Build) { Say "building $project"; dotnet build "$project" --nologo -v q; if ($LASTEXITCODE -ne 0) { throw 'build failed' } }
    $loadStart = Get-LoadAvg 3
    Say ("run ${runId}: $Rounds round(s), $BusyProcesses busy loops + test pinned to cores $Cores" + $(if ($loadStart) { ", load average at start: $loadStart" } else { '' }))
    Say "filter: $Filter"

    $streak = 0; $best = 0; $green = 0; $red = 0; $results = @()
    $t0 = Get-Date
    for ($round = 1; $round -le $Rounds; $round++) {
        if ($MaxMinutes -gt 0 -and ((Get-Date) - $t0).TotalMinutes -ge $MaxMinutes) { Say "wall-clock budget of $MaxMinutes min used up - not starting round $round"; break }
        Clear-Hosts
        Start-Load
        Start-Sleep -Seconds 2
        $sw = [Diagnostics.Stopwatch]::StartNew()
        # Start-Process joins the arguments with spaces, so every path (and the filter) is quoted.
        $dotnetArgs = @('test', "`"$project`"", '--no-build', '--filter', "`"$Filter`"", '--logger', "`"trx;LogFileName=round-$round.trx`"",
                  '--results-directory', "`"$out`"", '--logger', '"console;verbosity=normal"')
        $log = Join-Path $out "round-$round.log"
        $errLog = Join-Path $out "round-$round.err.log"
        if ($isWin) {
            $proc = Start-Process -FilePath dotnet -ArgumentList $dotnetArgs -RedirectStandardOutput $log -RedirectStandardError $errLog -NoNewWindow -PassThru
            $proc.ProcessorAffinity = [IntPtr](Get-AffinityMask $Cores)
        } else {
            # setsid: the run leads its own process group, which Stop-TestTree kills as a whole (no orphaned Playwright browsers).
            $proc = Start-Process -FilePath setsid -ArgumentList (@("taskset", "-c", $Cores, "dotnet") + $dotnetArgs) -RedirectStandardOutput $log -RedirectStandardError $errLog -PassThru
        }
        $script:testProc = $proc
        $script:testPgid = $proc.Id
        $proc.WaitForExit()
        $code = $proc.ExitCode
        # A finished run can still leave browsers / demo hosts behind (a crashed testhost): end its tree before the next round.
        Stop-TestTree
        $loadEnd = Get-LoadAvg 1
        Stop-Load
        $trx = Join-Path $out "round-$round.trx"
        $executed = 0; $passed = 0; $failed = 0
        if (Test-Path $trx) {
            $c = ([xml](Get-Content $trx -Raw)).TestRun.ResultSummary.Counters
            $executed = [int]$c.executed; $passed = [int]$c.passed; $failed = [int]$c.failed
        }
        # TRX counters are authoritative: exit 0 with 0 passed (a filter that matched nothing) is not green.
        $isGreen = ($code -eq 0 -and $failed -eq 0 -and $passed -gt 0)
        if ($isGreen) { $green++; $streak++; if ($streak -gt $best) { $best = $streak } }
        else {
            $red++; $streak = 0
            Select-String -Path $log -Pattern '^\s*(Failed|Nezdařilo se) ' | ForEach-Object { $_.Line.Trim() } | Sort-Object -Unique | ForEach-Object { Say "    $_" }
        }
        $verdict = if ($isGreen) { 'green' } else { 'red' }
        $results += [pscustomobject]@{ round = $round; verdict = $verdict; exit = $code; executed = $executed; passed = $passed; failed = $failed; seconds = [int]$sw.Elapsed.TotalSeconds; loadAtEnd = $loadEnd }
        Say "round $round/${Rounds}: $verdict (exit $code, passed $passed / executed $executed, failed $failed, $([int]$sw.Elapsed.TotalSeconds)s$(if ($loadEnd) { ", load $loadEnd" })) - streak $streak"
        if (-not $isGreen -and -not $KeepGoing) { Say 'stopping at the first red round (use -KeepGoing to continue)'; break }
    }

    $accepted = $streak -ge $Target
    [pscustomobject]@{
        runId = $runId; roundsPlanned = $Rounds; roundsRun = $results.Count; green = $green; red = $red
        consecutiveGreenAtEnd = $streak; bestStreak = $best; target = $Target; accepted = $accepted
        cores = $Cores; busyLoops = $BusyProcesses; results = $results
    } | ConvertTo-Json -Depth 4 | Set-Content (Join-Path $out 'summary.json')
    Say "rounds run $($results.Count), green $green, red $red, consecutive green at end $streak (best streak $best, target $Target)"
    Say "artifacts: $out"
    exit ($(if ($accepted) { 0 } else { 1 }))
}
finally {
    Stop-TestTree
    Stop-Load
    Clear-Hosts
}
