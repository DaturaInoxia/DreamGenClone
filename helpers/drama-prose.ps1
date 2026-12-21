# Extracts a readable prose transcript for a Drama engine session from the dev DB.
# Usage: powershell -ExecutionPolicy RemoteSigned -File helpers/drama-prose.ps1 -SessionId <guid> [-Out <path>] [-FromStep N] [-ToStep N]
param(
    [Parameter(Mandatory = $true)][string]$SessionId,
    [string]$Out,
    [int]$FromStep = 1,
    [int]$ToStep = -1
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$dbq = Join-Path $PSScriptRoot 'dbq.ps1'
$tmpDir = Join-Path $repoRoot 'artifacts\tmp\prose-analysis'
New-Item -ItemType Directory -Force -Path $tmpDir | Out-Null

function Invoke-DbqSql([string]$sqlText, [string]$id) {
    $sqlFile = Join-Path $tmpDir ("q_" + [guid]::NewGuid().ToString('N') + ".sql")
    Set-Content -Path $sqlFile -Value $sqlText -Encoding UTF8
    try {
        # Prefer the previously built binary: `dotnet run` would rebuild and fail
        # whenever the tree is mid-edit (analysis must not depend on build state).
        $exe = Join-Path $repoRoot 'DreamGenClone.DbQuery\bin\Debug\net9.0\DreamGenClone.DbQuery.exe'
        if (Test-Path $exe) {
            $lines = & $exe sql $sqlFile $id
        }
        else {
            $lines = & powershell -ExecutionPolicy RemoteSigned -File $dbq sql $sqlFile $id
        }
        return @($lines)
    }
    finally { Remove-Item $sqlFile -ErrorAction SilentlyContinue }
}

function Get-SingleJson([string]$sqlText, [string]$id) {
    $lines = Invoke-DbqSql $sqlText $id
    $joined = ($lines | Out-String)
    $idx = $joined.IndexOf('{')
    if ($idx -lt 0) { return $null }
    return $joined.Substring($idx).TrimEnd() | ConvertFrom-Json
}

# --- session row (scalars + setup json) ---
$sessionLines = Invoke-DbqSql "SELECT Status, HeadStepIndex, ScenarioId FROM DramaSessions WHERE SessionId = '{{id}}';" $SessionId
if ($sessionLines.Count -lt 2) { throw "No DramaSessions row for $SessionId" }
$sessionParts = $sessionLines[1] -split '\s*\|\s*'
$dramaStatus = $sessionParts[0]
$headStep = [int]$sessionParts[1]
$scenarioId = $sessionParts[2]

$setup = Get-SingleJson "SELECT ResolvedSetupJson FROM DramaSessions WHERE SessionId = '{{id}}';" $SessionId

# --- steps with renders ---
$stepLines = Invoke-DbqSql "SELECT StepIndex, Kind, Status, RendersJson FROM DramaSteps WHERE SessionId = '{{id}}' AND StepIndex >= 1 ORDER BY StepIndex, Attempt DESC;" $SessionId
$stepsByIndex = @{}
for ($i = 1; $i -lt $stepLines.Count; $i++) {
    $parts = $stepLines[$i] -split '\s*\|\s*', 4
    if ($parts.Count -lt 4) { continue }
    $sIdx = [int]$parts[0]
    if ($stepsByIndex.ContainsKey($sIdx)) { continue }   # first hit per StepIndex is the highest attempt
    $stepsByIndex[$sIdx] = [pscustomobject]@{
        StepIndex = $sIdx; Kind = $parts[1]; Status = $parts[2]; Renders = $null
    }
    if ($parts[3] -and $parts[3].Trim().StartsWith('{')) {
        $stepsByIndex[$sIdx].Renders = $parts[3] | ConvertFrom-Json
    }
}

# --- cast name map ---
$castMap = @{}
$castLines = @()
if ($setup -and $setup.cast) {
    foreach ($c in $setup.cast) {
        $castMap[$c.agentId] = $c.displayName
        $castLines += ("- **{0}** - {1}{2}" -f $c.displayName, $c.role, $(if ($c.principal) { " (principal)" } else { "" }))
    }
}
function Get-AgentName([string]$agentId) {
    if ($castMap.ContainsKey($agentId)) { return $castMap[$agentId] }
    return $agentId
}

# --- style/timeframe ---
$styleId = ''; $timeframeId = ''
if ($setup) {
    if ($setup.writingStyleId) { $styleId = $setup.writingStyleId }
    if ($setup.timeframeId) { $timeframeId = $setup.timeframeId }
}

if ($ToStep -lt 0) { $ToStep = $headStep }

# --- emit markdown ---
$sb = New-Object System.Text.StringBuilder
[void]$sb.AppendLine("# Drama Session Transcript - $SessionId")
[void]$sb.AppendLine("")
[void]$sb.AppendLine("- Scenario: $scenarioId")
[void]$sb.AppendLine("- Status: $dramaStatus | Head step: $headStep")
[void]$sb.AppendLine("- Writing style: $styleId | Timeframe: $timeframeId")
[void]$sb.AppendLine("")
[void]$sb.AppendLine("## Cast")
$castLines | ForEach-Object { [void]$sb.AppendLine($_) }
[void]$sb.AppendLine("")

foreach ($s in ($stepsByIndex.Values | Sort-Object StepIndex)) {
    if ($s.StepIndex -lt $FromStep -or $s.StepIndex -gt $ToStep) { continue }
    [void]$sb.AppendLine("")
    [void]$sb.AppendLine("## Step $($s.StepIndex) - $($s.Kind) [$($s.Status)]")
    [void]$sb.AppendLine("")
    if (-not $s.Renders) {
        [void]$sb.AppendLine("_(no render)_")
        continue
    }
    if ($s.Renders.scene) {
        [void]$sb.AppendLine($s.Renders.scene)
        [void]$sb.AppendLine("")
    }
    if ($s.Renders.positions) {
        foreach ($p in $s.Renders.positions) {
            $name = Get-AgentName $p.agentId
            if ($p.private) { [void]$sb.AppendLine("> **$name (internal):** $($p.private)") }
            foreach ($cv in $p.covert) {
                if ($cv) { [void]$sb.AppendLine("> **$name (covert):** $cv") }
            }
        }
    }
}

if (-not $Out) { $Out = Join-Path $tmpDir ("$SessionId.md") }
Set-Content -Path $Out -Value $sb.ToString() -Encoding UTF8
Write-Output "Transcript written: $Out"
Write-Output "Steps in dump: $($FromStep)..$ToStep (head=$headStep, status=$dramaStatus)"