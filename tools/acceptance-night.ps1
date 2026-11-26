#requires -Version 5.1
<#
.SYNOPSIS
    One command that plays a real Drama night and prints the acceptance items it checks.

.DESCRIPTION
    D-010 in the remediation backlog: "no one-command acceptance script". Every checkpoint in this programme was measured
    with a hand-typed `drama-create` command line plus a hand-written PowerShell analysis, which is why the numbers were
    re-derived each round and why a mis-typed flag cost a 25-minute night.

    This script does both halves:
      * runs `drama-create` against the dev database, and
      * reads the run's `run.json` and prints one line per acceptance item, exiting non-zero if a HARD item fails.

    `-From <night dir>` analyses an existing night instead of playing a new one, so a recorded run can be re-checked
    without spending model calls.

.PARAMETER From
    An existing `artifacts/analysis/night-*` directory. Nothing is played when this is given.

.EXAMPLE
    powershell -File tools\acceptance-night.ps1 -From artifacts\analysis\night-20261125-082416
#>
[CmdletBinding(DefaultParameterSetName = 'Play')]
param(
    [Parameter(ParameterSetName = 'Analyse', Mandatory = $true)]
    [string]$From,

    [Parameter(ParameterSetName = 'Play')]
    [long]$Seed = 51,

    [Parameter(ParameterSetName = 'Play')]
    [int]$MaxSteps = 60,

    [Parameter(ParameterSetName = 'Play')]
    [string]$Out,

    [Parameter(ParameterSetName = 'Play')]
    [string]$SourceDb = 'DreamGenClone.Web\data\dreamgenclone.dev.db',

    [Parameter(ParameterSetName = 'Play')]
    [string]$Scenario = 'The Party'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
Push-Location $repoRoot
try {
    $nightDir = $From
    if ($PSCmdlet.ParameterSetName -eq 'Play') {
        $harness = 'DreamGenClone.SessionHarness\artifacts\verify-build\Debug\net9.0\DreamGenClone.SessionHarness.dll'
        if (-not (Test-Path $harness)) {
            throw "The harness is not built at '$harness'. Build it with: dotnet build DreamGenClone.SessionHarness\DreamGenClone.SessionHarness.csproj -p:BaseOutputPath=artifacts\verify-build\"
        }

        if (-not (Test-Path $SourceDb)) {
            throw "The source database '$SourceDb' does not exist. The repo-root data/dreamgenclone.db has zero Scenarios rows; the dev database is the one with the Party."
        }

        if ([string]::IsNullOrWhiteSpace($Out)) {
            $Out = "artifacts\analysis\night-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
        }

        New-Item -ItemType Directory -Path $Out -Force | Out-Null
        Write-Host "Playing one real night -> $Out" -ForegroundColor Cyan
        Write-Host "  scenario '$Scenario', seed $Seed, max-steps $MaxSteps, source '$SourceDb'"

        & dotnet $harness drama-create --source-db $SourceDb --out $Out --scenario $Scenario `
            --max-steps $MaxSteps --seed $Seed `
            --wife-personality wife.uninhibited --wife-sexual-self sexself.exhibitionist `
            --husband-personality husband.oblivious *> (Join-Path $Out 'run.log')

        # drama-create exits 4 when the run played but did NOT complete (the beat cap stopped it), which is a verdict
        # this script reports itself rather than a failure to run. Only a missing report is a hard stop here.
        if (-not (Test-Path (Join-Path $Out 'run-0\run.json'))) {
            Write-Host "drama-create exited $LASTEXITCODE and wrote no report; tail of run.log:" -ForegroundColor Red
            Get-Content (Join-Path $Out 'run.log') -Tail 20
            exit 1
        }

        if ($LASTEXITCODE -ne 0) {
            Write-Host "note: drama-create exited $LASTEXITCODE (played but did not complete); analysing the report" -ForegroundColor Yellow
        }

        $nightDir = $Out
    }

    $runPath = Join-Path $nightDir 'run-0\run.json'
    if (-not (Test-Path $runPath)) {
        throw "No run-0/run.json under '$nightDir'. A night that crashed before the report has its cause in run.log."
    }

    $run = Get-Content $runPath -Raw | ConvertFrom-Json
    $beats = @($run.beats)
    $silent = @($beats | Where-Object { [string]::IsNullOrEmpty($_.scene) -and [string]::IsNullOrEmpty($_.close) })
    $last = $beats[-1]
    $ver = $run.deviationsByClass.'DRAMA-VER-002'
    if ($null -eq $ver) { $ver = 0 }
    $finite = @($run.deviationsByClass.PSObject.Properties | Where-Object { $_.Name -ne 'DRAMA-VER-002' } |
        ForEach-Object { "$($_.Name)=$($_.Value)" }) -join ' '

    $g2 = @{}
    foreach ($gate in @($run.g2)) { $g2[$gate.id] = [bool]$gate.passed }

    $hardFailures = New-Object System.Collections.Generic.List[string]
    function Report([string]$item, [bool]$pass, [string]$detail, [bool]$hard = $true) {
        $mark = if ($pass) { 'PASS' } else { 'FAIL' }
        $colour = if ($pass) { 'Green' } elseif ($hard) { 'Red' } else { 'Yellow' }
        Write-Host ("  [{0}] {1,-46} {2}" -f $mark, $item, $detail) -ForegroundColor $colour
        if (-not $pass -and $hard) { $hardFailures.Add($item) }
    }

    Write-Host ''
    Write-Host "Night: $nightDir" -ForegroundColor Cyan
    Write-Host "Session: $((Get-Content (Join-Path $nightDir 'run-0\session-id.txt') -Raw).Trim())"
    Write-Host "  status=$($run.status) beats=$($beats.Count) clock=$($last.clockEnd) calls=$($run.llmCalls) last=$($last.storyletId)@$($last.locationId)"
    Write-Host ''
    Write-Host 'Definition of done' -ForegroundColor Cyan

    Report 'ends by itself (Completed, not capped)' ($run.status -eq 'Completed' -and -not $run.limitReached) "status=$($run.status) limitReached=$($run.limitReached)"
    Report 'every beat renders prose' ($silent.Count -eq 0) "$($silent.Count) silent beat(s)"
    Report 'last beat is a Closing' ($last.kind -eq 'Closing') "kind=$($last.kind) storylet=$($last.storyletId)"
    Report 'no hard must-not published' ($ver -eq 0) "$ver DRAMA-VER-002"
    Report 'no failed step' ($null -eq $run.failureCode) "failureCode=$($run.failureCode)"
    Report 'G2-2 completion' ($g2['g2-2-autorun-completion']) '' $false
    Report 'G2-4 boundaries and leaks' ($g2['g2-4-boundaries']) '' $false
    Report 'G2-5 replay hash' ($g2['g2-5-replay']) '' $false

    Write-Host ''
    Write-Host '  other deviation buckets: ' -NoNewline
    Write-Host $finite

    if ($silent.Count -gt 0) {
        Write-Host ''
        Write-Host '  silent beats:' -ForegroundColor Yellow
        foreach ($beat in $silent) { Write-Host "    step $($beat.stepIndex): $($beat.storyletId)" }
    }

    Write-Host ''
    if ($hardFailures.Count -gt 0) {
        Write-Host "ACCEPTANCE: FAILED ($($hardFailures.Count) hard item(s): $($hardFailures -join '; '))" -ForegroundColor Red
        exit 1
    }

    Write-Host 'ACCEPTANCE: PASSED on the items above' -ForegroundColor Green
    Write-Host 'Not covered here (and must be read by a human): the prose reading as one continuous story, and the app path.'
}
finally {
    Pop-Location
}
