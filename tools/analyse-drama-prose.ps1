# analyse-drama-prose.ps1 — measure whether the prose at each intensity rung is actually explicit.
#
# The engine's IntensityRung entries define what "explicit" means (rung.4 = direct erotic content,
# rung.5 = pure explicit hardcore). This counts explicit vocabulary per beat and reports it by rung,
# so a high-rung beat cannot be passed on numbers alone while its prose stays at rung 1.
#
#   .\tools\analyse-drama-prose.ps1 -Path artifacts\review-sessions\escalation-nymphomaniac\run-0\transcript.md
param(
    [Parameter(Mandatory = $true)][string]$Path
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path $Path)) { throw "transcript not found: $Path" }
$lines = [System.IO.File]::ReadAllLines((Resolve-Path $Path), [System.Text.Encoding]::UTF8)

# The vocabulary the intensity rungs define as explicit. Two rules keep the count honest:
#   - `balls` was REMOVED (2026-11-19). It matched the billiard table in every game-room beat: 13 "explicit"
#     hits in loyal session 85d072d6 were all `balls` on a pool table, which inflated a chaste run.
#   - a term that is ALSO ordinary furniture of a party or a room is only counted when another explicit term
#     appears in the same beat: `shaft` (a shaft of light), `suck` (sucking a drink), `lick` (a lick of flame),
#     `groan` (a floorboard), `moan` (the wind), `cum` (a latin word), `ass` (a jackass), `hip` (rose hips).
#     The single unambiguous anatomy and act words are counted on their own.
$terms = @(
    'cock', 'cunt', 'pussy', 'clit', 'nipple', 'breast', 'arse', 'naked', 'nude', 'penis',
    'fuck', 'cum', 'semen', 'hard-on', 'erection',
    'thrust', 'orgasm', 'climax',
    'inside her', 'inside him', 'between her legs', 'between his legs', 'wetness'
)
$contextualTerms = @('shaft', 'suck', 'lick', 'moan', 'groan', 'ass', 'thigh', 'hip')

$beats = @()
$cur = $null
$text = ''
foreach ($line in $lines) {
    if ($line -match '^### Beat (\d+)') {
        if ($cur) { $cur.text = $text.Trim(); $beats += $cur }
        $tok = [regex]::Match($line, '`([^`]+)`')
        $cur = [pscustomobject]@{
            n        = [int]$Matches[1]
            storylet = if ($tok.Success) { $tok.Groups[1].Value } else { '?' }
            rung     = ''
            facts    = ''
            text     = ''
        }
        $text = ''
        continue
    }
    if (-not $cur) { continue }
    if (-not $cur.rung -and $line -match ';\s*rung\s+(\d+)') { $cur.rung = $Matches[1] }
    if ($line -match '^- facts: (.+)$') { $cur.facts = $Matches[1].Trim(); continue }
    if ($line -match '^- ' -or $line -match '^#') { continue }
    if ($line.Trim().Length -gt 0) { $text += ' ' + $line.Trim() }
}
if ($cur) { $cur.text = $text.Trim(); $beats += $cur }

$rows = @()
foreach ($b in $beats) {
    $hits = @()
    foreach ($t in $terms) { if ($b.text -match ('(?i)\b' + $t + '\b')) { $hits += $t } }
    # A contextual term counts only when the beat already carries an unambiguous one: "his hand on her hip"
    # in a rung-4 beat is explicit, "the pool table's hip-height rail" is not.
    if ($hits.Count -gt 0) {
        foreach ($t in $contextualTerms) { if ($b.text -match ('(?i)\b' + $t + '\b')) { $hits += $t } }
    }
    $rows += [pscustomobject]@{
        beat     = $b.n
        storylet = $b.storylet
        rung     = $b.rung
        hits     = $hits.Count
        terms    = ($hits -join ',')
        intimacy = ($b.facts -match 'intimacy-step')
        words    = ($b.text -split '\s+').Count
    }
}

"=== $Path"
"beats analysed:              $($rows.Count)"
"beats with any explicit term: $(@($rows | Where-Object { $_.hits -gt 0 }).Count) of $($rows.Count)"
"total explicit hits:         $(($rows | Measure-Object hits -Sum).Sum)"
""
"--- by intensity rung ---"
foreach ($g in ($rows | Where-Object { $_.rung } | Group-Object rung | Sort-Object { [int]$_.Name })) {
    $avg = [math]::Round((($g.Group | Measure-Object hits -Average).Average), 1)
    "  rung {0}: {1,2} beats   mean hits {2,5}   mean words {3}" -f $g.Name, $g.Count, $avg, [math]::Round((($g.Group | Measure-Object words -Average).Average), 0)
}
""
"--- intimacy-step beats (must be explicit if the rung is high) ---"
$esc = @($rows | Where-Object { $_.intimacy })
if ($esc.Count -eq 0) { "  none" }
foreach ($r in $esc) { "  beat {0,2}  rung {1,-2}  {2,-26}  hits {3,-2} [{4}]" -f $r.beat, $r.rung, $r.storylet, $r.hits, $r.terms }
""
"--- most explicit beats ---"
foreach ($r in ($rows | Sort-Object hits -Descending | Select-Object -First 5)) {
    "  beat {0,2}  rung {1,-2}  {2,-26}  hits {3,-2} [{4}]" -f $r.beat, $r.rung, $r.storylet, $r.hits, $r.terms
}
""
"verdict: $(if (($rows | Where-Object { $_.hits -gt 0 }).Count -eq 0) { 'NO explicit prose anywhere in this session' } elseif ((@($rows | Where-Object { [int]$_.rung -ge 4 -and $_.hits -gt 0 }).Count) -gt 0) { 'explicit prose present at rung 4-5' } else { 'explicit prose present, but not at rung 4-5' })"
