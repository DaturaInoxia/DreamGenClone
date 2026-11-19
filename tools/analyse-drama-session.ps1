# analyse-drama-session.ps1 — read a harness transcript and report the metrics that decide
# whether a rendered session met its expected outcome.
#
#   .\tools\analyse-drama-session.ps1 -Path artifacts\review-sessions\nymphomaniac\run-0\transcript.md
param(
    [Parameter(Mandatory = $true)][string]$Path
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path $Path)) { throw "transcript not found: $Path" }

$lines = [System.IO.File]::ReadAllLines((Resolve-Path $Path), [System.Text.Encoding]::UTF8)

$beats = New-Object System.Collections.ArrayList
$gate = New-Object System.Collections.ArrayList
$intro = @{}

function Strip([string]$s) { return ($s -replace '`', '').Trim() }

$cur = $null
foreach ($line in $lines) {
    if ($line -match '^# Session (.+)$') { $intro.session = $Matches[1].Trim(); continue }
    if ($line -match '^- seed: (.+)$') { $intro.seed = (Strip $Matches[1]); continue }
    if ($line -match '^- steps played: (.+)$') { $intro.steps = $Matches[1].Trim(); continue }
    if ($line -match '^- wall time: (.+)$') { $intro.cost = $Matches[1].Trim(); continue }

    if ($line -match '^### Beat (\d+)') {
        if ($cur) { [void]$beats.Add([pscustomobject]$cur) }
        $tok = [regex]::Match($line, '`([^`]+)`')
        $cur = @{
            n        = [int]$Matches[1]
            storylet = if ($tok.Success) { $tok.Groups[1].Value } else { '?' }
            place    = ''
            rung     = ''
            staged   = ''
            arrived  = $false
            facts    = ''
            prop     = $null
        }
        continue
    }
    if (-not $cur) { continue }

    if (-not $cur.place -and $line -match ';\s*([^;()]+?)\s*\(`?([a-z0-9-]+)`?\);') {
        $cur.place = $Matches[2]
        continue
    }
    if (-not $cur.rung -and $line -match ';\s*rung\s+(\d+)') { $cur.rung = $Matches[1]; continue }
    if ($line -match '^- staged: (.+)$') {
        $cur.staged = $Matches[1].Trim()
        if ($cur.staged -match 'arrived:') { $cur.arrived = $true }
        continue
    }
    if ($line -match '^- facts: (.+)$') { $cur.facts = $Matches[1].Trim(); continue }
    if ($line -match '^- keep-distance gate: propensity ([0-9.]+) \(resistance ([0-9.]+), gate ([0-9.]+), appetite ([0-9.]+)\)') {
        $p = [double]$Matches[1]; $r = [double]$Matches[2]
        $cur.prop = $p
        [void]$gate.Add([pscustomobject]@{ beat = $cur.n; propensity = $p; resistance = $r; gate = [double]$Matches[3] })
        continue
    }
}
if ($cur) { [void]$beats.Add([pscustomobject]$cur) }

function Names([string]$staged) {
    if (-not $staged) { return @() }
    $left = ($staged -split ';')[0]
    return @($left -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
}

$esc   = @($beats | Where-Object { $_.facts -match 'intimacy-step' })
$rungs = @($beats | Where-Object { $_.storylet -like 'ladder.*' })
$circ  = @($beats | Where-Object {
        $_.storylet -match '^(om\.(more-time|brag|befriend|socialize|back-off)|wife\.(retire|conceal|socialize|get-air|keep-distance)|husband\.(check-in|watchful|drink|games|socialize))'
    })
$three = @($beats | Where-Object { (Names $_.staged).Count -ge 3 })
$two   = @($beats | Where-Object { (Names $_.staged).Count -eq 2 })

$codes = New-Object System.Collections.ArrayList
foreach ($b in $esc) {
    foreach ($m in [regex]::Matches($b.facts, "code=([A-Za-z0-9]+)")) {
        if (-not ($codes -contains $m.Groups[1].Value)) { [void]$codes.Add($m.Groups[1].Value) }
    }
}

$stagedWho = @{}
foreach ($b in $beats) {
    foreach ($n in (Names $b.staged)) {
        if ($stagedWho.ContainsKey($n)) { $stagedWho[$n] = $stagedWho[$n] + 1 } else { $stagedWho[$n] = 1 }
    }
}

"=== $Path"
if ($intro.session) { "session:     $($intro.session)" }
if ($intro.seed) { "seed:        $($intro.seed)" }
if ($intro.steps) { "played:      $($intro.steps)" }
if ($intro.cost) { "cost:        $($intro.cost)" }
"beats:       $($beats.Count)"
""
"--- escalation ---"
"intimacy-step beats: $($esc.Count)$(if ($esc.Count) { '  (beat ' + (($esc | ForEach-Object { $_.n }) -join ', ') + ')' })"
"ladder rungs:        $($rungs.Count)$(if ($rungs.Count) { '  [' + (($rungs | ForEach-Object { $_.storylet }) -join ', ') + ']' })"
"rung codes:          $(if ($codes.Count) { $codes -join ', ' } else { 'NONE' })"
"first contact beat:  $(if ($esc.Count) { $esc[0].n } else { 'NEVER' })"
if ($rungs.Count) { "rung intensities:    " + (($rungs | ForEach-Object { if ($_.rung) { $_.rung } else { '?' } }) -join ', ') }
""
"--- where ---"
foreach ($g in ($beats | Group-Object place | Sort-Object Count -Descending)) { "  {0,-16} {1}" -f $g.Name, $g.Count }
""
"--- who ---"
"three-handers: $($three.Count)    two-handers: $($two.Count)    beats with an arrival: $(@($beats | Where-Object { $_.arrived }).Count)"
foreach ($k in ($stagedWho.Keys | Sort-Object)) { "  {0,-18} staged on {1}" -f $k, $stagedWho[$k] }
""
"--- circling vs escalation ---"
$escCount = $esc.Count + $rungs.Count
"circling:   $($circ.Count) of $($beats.Count)  ($([math]::Round(100.0 * $circ.Count / [math]::Max(1, $beats.Count), 1))%)"
"escalation:$escCount of $($beats.Count)"
""
"--- keep-distance gate ---"
if ($gate.Count) {
    $first = $gate | Where-Object { $_.propensity -ge 0.5 } | Select-Object -First 1
    "samples            : $($gate.Count)  (beats $($gate[0].beat)..$($gate[-1].beat))"
    "propensity min/max : $(($gate | Measure-Object propensity -Minimum).Minimum) / $(($gate | Measure-Object propensity -Maximum).Maximum)"
    "resistance min/max : $(($gate | Measure-Object resistance -Minimum).Minimum) / $(($gate | Measure-Object resistance -Maximum).Maximum)"
    "first >= 0.5       : $(if ($first) { 'beat ' + $first.beat + ' (' + $first.propensity + ')' } else { 'never' })"
} else { "not evaluated in this transcript" }
""
"--- sequence (* intimacy-step, + ladder) ---"
foreach ($b in $beats) {
    $mark = if ($b.facts -match 'intimacy-step') { '*' } elseif ($b.storylet -like 'ladder.*') { '+' } else { ' ' }
    " {0,2}{1} {2,-36} {3,-12} rung {4}" -f $b.n, $mark, $b.storylet, $b.place, $b.rung
}
