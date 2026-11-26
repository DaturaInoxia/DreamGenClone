<#
.SYNOPSIS
  Prints the acceptance metrics for one Drama session, straight from the journal.

.DESCRIPTION
  This is the reviewer's tool. It answers, for a given session id:
    - beats, story clock span, session status
    - how many beats rendered NO prose (silent beats)
    - the longest run of consecutive beats from one act family
    - how many beats were bound to the husband (by role, from the genesis seed)
    - how many finish facts were written
    - the betrayal-act gravity sequence
    - the chooser verdicts
    - the last beat's storylet and whether a closing/ending fact exists

  A claim of "fixed" is only meaningful next to this output plus a read of the prose.

.EXAMPLE
  pwsh tools/drama-night-report.ps1 -SessionId 12caf9d3-5001-406f-bf33-c74be6c331d8
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$SessionId,
    [string]$DbQueryProject = 'DreamGenClone.DbQuery'
)

$ErrorActionPreference = 'Stop'
$root = (Get-Location).Path
$tmp = Join-Path $root 'tmp'
if (-not (Test-Path $tmp)) { New-Item -ItemType Directory -Path $tmp | Out-Null }

function Invoke-DbQuerySql {
    param([string]$Sql, [string]$Name)
    $file = Join-Path $tmp ("night-report-" + $Name + ".sql")
    [System.IO.File]::WriteAllText($file, $Sql, (New-Object System.Text.UTF8Encoding($false)))
    $out = & dotnet run --project $DbQueryProject --no-build -- sql $file 2>&1
    if ($LASTEXITCODE -ne 0) { throw "dbquery failed for $Name`n$out" }
    return $out
}

# --- beats, as one JSON array -------------------------------------------------
$beatsSql = @"
SELECT json_group_array(json_object(
  'step', StepIndex,
  'kind', Kind,
  'storylet', json_extract(PlanJson,'`$.storyletId'),
  'scene', json_extract(PlanJson,'`$.sceneLocationId'),
  'clockStart', ClockStart,
  'clockEnd', ClockEnd,
  'chars', COALESCE(length(RendersJson),0),
  'positions', json_extract(PlanJson,'`$.positions'),
  'verdict', json_extract(PlanJson,'`$.arenaChoice.card.verdict'),
  'facts', FactsJson,
  'lastPass', (SELECT json_extract(value,'`$.pass') FROM json_each(VerificationJson,'`$.attempts') ORDER BY json_extract(value,'`$.attempt') DESC LIMIT 1)
))
FROM (SELECT * FROM DramaSteps WHERE SessionId='$SessionId' ORDER BY StepIndex);
"@
$raw = (Invoke-DbQuerySql -Sql $beatsSql -Name 'beats') -join "`n"
$line = ($raw -split "`n" | Where-Object { $_.TrimStart().StartsWith('[') } | Select-Object -Last 1)
if (-not $line) { throw "could not read the beat array from dbquery output:`n$raw" }
$beats = $line | ConvertFrom-Json

# --- genesis roles ------------------------------------------------------------
$rolesSql = @"
SELECT json_group_array(json_object(
  'agentId', json_extract(value,'`$.agentId'),
  'role', json_extract(value,'`$.role'),
  'name', json_extract(value,'`$.displayName')))
FROM DramaGenesisSeeds, json_each(json_extract(SeedJson,'`$.agents'))
WHERE SessionId='$SessionId';
"@
$rolesRaw = (Invoke-DbQuerySql -Sql $rolesSql -Name 'roles') -join "`n"
$rolesLine = ($rolesRaw -split "`n" | Where-Object { $_.TrimStart().StartsWith('[') } | Select-Object -Last 1)
$roles = if ($rolesLine) { $rolesLine | ConvertFrom-Json } else { @() }
$husbandId = ($roles | Where-Object { $_.role -eq 'husband' } | Select-Object -First 1).agentId

# --- session row --------------------------------------------------------------
$sessionSql = "SELECT s.Status || '|' || COALESCE(min(d.StepIndex),0) || '|' || COALESCE(max(d.StepIndex),0) FROM DramaSessions s LEFT JOIN DramaSteps d ON d.SessionId=s.SessionId WHERE s.SessionId='$SessionId';"
$sessionRaw = (Invoke-DbQuerySql -Sql $sessionSql -Name 'session') -join "`n"
$sessionLine = ($sessionRaw -split "`n" | Where-Object { $_ -match '\|' } | Select-Object -Last 1)
$status = ($sessionLine -split '\|')[0]

# --- metrics ------------------------------------------------------------------
$silent = @($beats | Where-Object { [int]$_.step -gt 0 -and [int]$_.chars -eq 0 })
$families = @($beats | ForEach-Object { ($_.storylet -split '\.')[0] })
$maxRun = 0; $run = 0; $runFamily = ''
for ($i = 0; $i -lt $families.Count; $i++) {
    if ($i -gt 0 -and $families[$i] -eq $families[$i - 1]) { $run++ } else { $run = 1 }
    if ($run -gt $maxRun) { $maxRun = $run; $runFamily = $families[$i] }
}
$husbandBeats = if ($husbandId) { @($beats | Where-Object { ($_.positions | ConvertTo-Json -Compress) -match [regex]::Escape($husbandId) }) } else { @() }
$finishCount = 0; $gravity = @(); $closing = $false
foreach ($b in $beats) {
    if ($b.facts) {
        $facts = $b.facts | ConvertFrom-Json
        foreach ($f in $facts) {
            if ($f.factTypeId -eq 'finish') { $finishCount++ }
            if ($f.factTypeId -eq 'betrayal-act' -and $null -ne $f.args.gravity) { $gravity += [int]$f.args.gravity }
            if ($f.factTypeId -match '^(closing|ending|span-end|book-close)$') { $closing = $true }
        }
    }
}
$verdicts = @($beats | ForEach-Object { $_.verdict } | Where-Object { $_ } | Group-Object | ForEach-Object { "$($_.Name)=$($_.Count)" }) -join ', '
$firstClock = ($beats | Select-Object -First 1).clockStart
$lastClock = ($beats | Select-Object -Last 1).clockEnd
$lastStorylet = ($beats | Select-Object -Last 1).storylet
$failed = @($beats | Where-Object { $_.lastPass -eq $false })

# --- report -------------------------------------------------------------------
Write-Host ""
Write-Host "SESSION $SessionId"
Write-Host ("  status            : " + $status)
Write-Host ("  beats             : " + $beats.Count)
Write-Host ("  clock             : " + $firstClock + " -> " + $lastClock + "  (minutes after 19:00)")
Write-Host ("  silent beats      : " + $silent.Count + $(if ($silent.Count) { "   [steps " + (($silent | ForEach-Object { $_.step }) -join ',') + "]" } else { "" }))
Write-Host ("  longest family run: " + $maxRun + " x " + $runFamily)
Write-Host ("  husband-bound     : " + $husbandBeats.Count + " of " + $beats.Count + $(if ($husbandId) { "" } else { "   (no husband role in seed!)" }))
Write-Host ("  finish facts      : " + $finishCount)
Write-Host ("  gravity sequence  : " + ($gravity -join ' -> '))
Write-Host ("  verdicts          : " + $verdicts)
Write-Host ("  beats failing     : " + $failed.Count)
Write-Host ("  last storylet     : " + $lastStorylet)
Write-Host ("  closing/end fact  : " + $closing)
Write-Host ""
Write-Host "A claim of 'fixed' needs this output AND a read of the prose."
