# analyse-drama-session.ps1 - read a harness transcript and report the metrics that decide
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
            frame    = ''
            devs     = ''
            theme    = ''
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
    # S3: a journaled prose deviation (the prose/fact seam): printed in the frame section below.
    if ($line -match '^- deviation: (.+)$') { $cur.devs = ($cur.devs + ' | ' + $Matches[1].Trim()).TrimStart(' ', '|'); continue }
    # S2: the SCENE FRAME line the transcript carries verbatim from the plan's brief.
    if ($line -match '^- frame: (.+)$') { $cur.frame = $Matches[1].Trim(); continue }
    # LIVENESS (2026-11-22): the beat's theme reading (ignition / act / dud / no-act refusal).
    if ($line -match '^- theme: (.+)$') { $cur.theme = $Matches[1].Trim(); continue }
    # STEP 11 - THE CHOOSER: the activity's verdict and its four terms, e.g.
    # `- arena cards: pass (fit .2, opp 1, nov 1, pace .3) - worth a sentence, not a scene`.
    if ($line -match '^- arena ([A-Za-z0-9_-]+): (play|pass|skip|deviate) \(fit ([0-9.]+), opp ([0-9.]+), nov ([0-9.]+), pace ([0-9.]+)\)') {
        $cur.arena = $Matches[1]
        $cur.verdict = $Matches[2]
        $cur.fit = [double]$Matches[3]
        $cur.opp = [double]$Matches[4]
        $cur.nov = [double]$Matches[5]
        $cur.pace = [double]$Matches[6]
        $cur.arenaText = $line.Trim()
        continue
    }
    if ($line -match '^- montage: (.+)$') { $cur.montage = $Matches[1].Trim(); continue }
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
"--- finishes ---"
# S1 (FINISH-SYSTEM-DESIGN D.6): the finish section. One line per committed `finish` fact, parsed from the beat's facts
# line, plus the her/his counts. `tier` here is the WILLINGNESS tier the option was admitted in (will | comply, decision
# 24) and `intensity` is the H.7 her-side value with its band (`62 (strong)`) - two different axes, printed under two
# names on purpose. `scene` is the engine-stamped identity: the S1b boundary pass stamps it on every finish, so a finish
# with scene 0 (or none) means no scene was open for the pair and the section reports the finish-outside-scene deviation.
$finishes = New-Object System.Collections.ArrayList
foreach ($b in $beats) {
    foreach ($m in [regex]::Matches($b.facts, 'finish\(([^)]*)\)')) {
        $pairs = @{}
        foreach ($kv in ($m.Groups[1].Value -split ',')) {
            $parts = $kv -split '=', 2
            if ($parts.Count -eq 2) { $pairs[$parts[0].Trim()] = $parts[1].Trim() }
        }
        [void]$finishes.Add([pscustomobject]@{
            beat        = $b.n
            a           = $pairs['a']
            b           = $pairs['b']
            place       = $pairs['place']
            position    = $pairs['position']
            type        = $pairs['type']
            tier        = $pairs['willingness']
            intensity   = $pairs['intensity']
            band        = $pairs['tier']
            act         = $pairs['act']
            register    = $pairs['herRegister']
            scene       = $pairs['scene']
            hers        = [bool]($pairs['herRegister'] -or $pairs['type'] -or $pairs['intensity'])
        })
    }
}
$herFinishes = @($finishes | Where-Object { $_.hers })
$hisFinishes = @($finishes | Where-Object { -not $_.hers })
"total finishes:      $($finishes.Count)   (her $($herFinishes.Count) / his $($hisFinishes.Count))"
if ($finishes.Count -eq 0) {
    "none in this run"
} else {
    $outOfScene = @($finishes | Where-Object { -not $_.scene -or $_.scene -eq '0' })
    if ($outOfScene.Count) { "finish-outside-scene: $($outOfScene.Count) (scene 0; never counted into a scene)" }
    "  {0,-4} {1,-6} {2,-5} {3,-16} {4,-26} {5,-10} {6,-8} {7,-12} {8}" -f 'beat', 'scene', 'who', 'place', 'position', 'type', 'tier', 'intensity', 'act'
    foreach ($f in $finishes) {
        $who = if ($f.hers) { 'her' } else { 'him' }
        $intensity = if ($f.intensity) { if ($f.band) { "$($f.intensity) ($($f.band))" } else { $f.intensity } } else { '-' }
        "  {0,-4} {1,-6} {2,-5} {3,-16} {4,-26} {5,-10} {6,-8} {7,-12} {8}" -f $f.beat, $(if ($f.scene) { $f.scene } else { '-' }), $who, $f.place, $(if ($f.position) { $f.position } else { '-' }), $(if ($f.type) { $f.type } else { '-' }), $(if ($f.tier) { $f.tier } else { '-' }), $intensity, $(if ($f.act) { $f.act } else { '-' })
        "         a=$($f.a) b=$($f.b)$(if ($f.register) { " herRegister=$($f.register)" })"
    }
    foreach ($g in ($finishes | Group-Object scene | Sort-Object Name)) {
        "  scene {0}: {1} finish(es)" -f $g.Name, $g.Count
    }
}
""
"--- scene frame (S2: the brief each beat was written under) ---"
# S2 (SCENE-FRAMING DESIGN E.6, section D.13). The brief is plan data: the transcript carries it verbatim, so this section
# is a REPORT and never a failure. The budget is printed as used-of-total and a `scene-ran-past-budget` line appears when a
# scene outlives its own printed budget - which is allowed, and is the point of D.13 (the budget is narrative, never a cap).
$framed = @($beats | Where-Object { $_.frame })
if ($framed.Count -eq 0) {
    "no frame line in this transcript (a pre-S2 pack, or the run built no brief)"
} else {
    "beats with a frame: $($framed.Count) of $($beats.Count)"
    # S3: the dyad state columns (opportunity / concealment / noise) are the pair's own readings, printed per beat so a
    # window that moved mid-scene or a cover that failed is visible in the table, next to the prose it shaped.
    # S4: the `recording` column is the fourth axis: a standing recording exists for the pair whether or not anyone is in
    # the room, so it is printed beside concealment where the other axes say `hidden`.
    "  {0,-4} {1,-6} {2,-8} {3,-10} {4,-9} {5,-8} {6,-7} {7,-7} {8,-8} {9,-9} {10,-8} {11,-7} {12,-9} {13}" -f `
        'beat', 'scene', 'opport', 'urgency', 'interrup', 'conceal', 'noise', 'undress', 'exposure', 'budget', 'must-not', 'audib', 'recording', 'moved'
    foreach ($b in $framed) {
        $f = $b.frame
        $m = [regex]::Match($f, 'scene (\d+), environment ([^ ]+) \(([^)]*)\), opportunity (\w+), urgency (\w+), interruption (\w+), exposure (\w+), undress (\w+), concealment (\w+), noise (\w+), cover (\w+), audibility (\w+), budget (\d+)/(\d+) \(([^)]+)\), beats left (\d+), density (\d+)-(\d+) stage\(s\), allowed (\d+) act\(s\) / (\d+) position\(s\) / (\d+) finish\(es\), must-not (\d+)(?:, window moved: (.*?))?(?:, cover event: (.*?))?(?:, recording (present|none)(?: \(([^)]*)\))?)?$')
        if (-not $m.Success) { "  {0,-4} {1}" -f $b.n, $f; continue }
        $allowed = "$($m.Groups[19].Value)/$($m.Groups[20].Value)/$($m.Groups[21].Value)"
        $moved = (@($m.Groups[23].Value, $m.Groups[24].Value) | Where-Object { $_ }) -join '; '
        $recording = $m.Groups[25].Value
        if ($m.Groups[26].Value) { $recording = "$recording ($($m.Groups[26].Value))" }
        "  {0,-4} {1,-6} {2,-8} {3,-10} {4,-9} {5,-8} {6,-7} {7,-7} {8,-8} {9,-9} {10,-8} {11,-7} {12,-9} {13}" -f `
            $b.n, $m.Groups[1].Value, $m.Groups[4].Value, $m.Groups[5].Value, $m.Groups[6].Value, `
            $m.Groups[9].Value, $m.Groups[10].Value, $m.Groups[8].Value, $m.Groups[7].Value, `
            ("$($m.Groups[13].Value)/$($m.Groups[14].Value)"), $m.Groups[22].Value, $m.Groups[12].Value, $recording, $moved
    }

    ""
    "  --- per scene ---"
    # A scene's printed budget is the ceiling its beats carried; the used count is how many beats it played. Scene 0 is
    # not a scene: the boundary had not opened one yet, so each beat printed its own budget and there is nothing to compare
    # against. A scene that played more beats than its printed ceiling gets the `scene-ran-past-budget` REPORT - never a
    # failure and never a close (SCENE-FRAMING section D.13).
    foreach ($g in ($framed | Group-Object { if ($_.frame -match 'scene (\d+)') { $Matches[1] } else { '?' } } | Sort-Object { [int]$_.Name })) {
        $first = $g.Group[0]
        $last = $g.Group[-1]
        $places = (($g.Group | ForEach-Object { if ($_.place) { $_.place } }) | Select-Object -Unique) -join ', '
        if (-not $places) { $places = '?' }
        $env = if ($first.frame -match 'environment ([^ ]+)') { $Matches[1] } else { '?' }
        $total = if ($last.frame -match 'budget \d+/(\d+)') { [int]$Matches[1] } else { 0 }
        $pace = if ($last.frame -match 'budget \d+/\d+ \(([^)]+)\)') { $Matches[1] } else { '?' }
        # The beat the scene reached is the highest beat NUMBER any of its beats printed; a number above the printed
        # ceiling is the overrun, whether or not the beats are contiguous (another pair's beats are interleaved).
        $reached = 0
        foreach ($b in $g.Group) {
            if ($b.frame -match 'budget (\d+)/\d+') {
                $beatNo = [int]$Matches[1]
                if ($beatNo -gt $reached) { $reached = $beatNo }
            }
        }

        if ($g.Name -eq '0') {
            "  scene 0 (no scene open yet): places {0}, environment {1}, pacing {2}, {3} beat(s); each beat printed its own budget" -f `
                $places, $env, $pace, $g.Count
            continue
        }

        "  scene {0}: places {1}, environment {2}, pacing {3}, beats {4}-{5} ({6} played), budget used {7} of up to {8}{9}" -f `
            $g.Name, $places, $env, $pace, $first.n, $last.n, $g.Count, $reached, $total, `
            $(if ($reached -gt $total) { " - scene-ran-past-budget" } else { '' })
    }
}
""

"--- scenes (engine-written boundary, decision 10) ---"

# S1b (FINISH-SYSTEM-DESIGN A.1, D.6): the boundary facts the commit stage wrote. A scene OPENS on the first intimacy-step
# for a pair with no scene open and CLOSES on separation, satiety, an interruption or a declared end; the clock is never
# read. Each fact carries the pair's scene ordinal (`scene`) and the close carries its reason.
$sceneOpen = New-Object System.Collections.ArrayList
$sceneClose = New-Object System.Collections.ArrayList
foreach ($b in $beats) {
    foreach ($m in [regex]::Matches($b.facts, 'scene-open\(([^)]*)\)')) {
        [void]$sceneOpen.Add([pscustomobject]@{ beat = $b.n; args = $m.Groups[1].Value })
    }
    foreach ($m in [regex]::Matches($b.facts, 'scene-close\(([^)]*)\)')) {
        [void]$sceneClose.Add([pscustomobject]@{ beat = $b.n; args = $m.Groups[1].Value })
    }
}
"scene-open:  $($sceneOpen.Count)   scene-close: $($sceneClose.Count)"
foreach ($s in $sceneOpen) { "  open  beat {0,-4} {1}" -f $s.beat, $s.args }
foreach ($s in $sceneClose) { "  close beat {0,-4} {1}" -f $s.beat, $s.args }
$concealed = 0
foreach ($b in $beats) {
    $concealed += ([regex]::Matches($b.facts, '(?<![\w-])(cover|concealed)\(')).Count
}
"concealment facts:   $concealed   (cover/concealed; the first content writers are S1b's two beats)"
""
# S3 (SCENE-FRAMING DESIGN E.3/E.6): the recorded frame changes. A cover or window change is an EVENT in the transcript,
# not a silent number: each line names the beat, the fact, and its to/how-or-why arguments.
"--- frame events (S3: recorded cover and window changes) ---"
$frameEvents = 0
foreach ($b in $beats) {
    foreach ($m in [regex]::Matches($b.facts, 'cover-change\(([^)]*)\)')) {
        "  beat {0,-4} cover-change {1}" -f $b.n, $m.Groups[1].Value
        $frameEvents++
    }
    foreach ($m in [regex]::Matches($b.facts, 'opportunity-change\(([^)]*)\)')) {
        "  beat {0,-4} opportunity-change {1}" -f $b.n, $m.Groups[1].Value
        $frameEvents++
    }
}
if ($frameEvents -eq 0) { "  none recorded in this run" }
""
# S4 (SCENE-FRAMING DESIGN D.5/F.4): the watcher's own arc. The engine records the response it chose from the watcher's
# dimensions (channel Backstory, so no character perceives it) and the watch.* beats are gated on it. `drive` and
# `reading` are printed with the response: the choice is state, not a name.
"--- watcher's arc (S4: the recorded response and what decided it) ---"
$watchCount = 0
foreach ($b in $beats) {
    foreach ($m in [regex]::Matches($b.facts, 'watch-response\(([^)]*)\)')) {
        "  beat {0,-4} watch-response {1}" -f $b.n, $m.Groups[1].Value
        $watchCount++
    }
    if ($b.storylet -like 'watch.*') { "  beat {0,-4} beat {1} carried out" -f $b.n, $b.storylet }
}
if ($watchCount -eq 0) { "  no watch-response recorded in this run (no concealed observer witnessed an intimacy event)" }
""
# S4 (SCENE-FRAMING DESIGN D.2/D.3): suspicion vs discovery. `how` is the evidence each near miss / suspicion was formed
# from; a near miss is a risk raiser and only a `saw` (or a `discovered`) closes the scene. The scene-close section below
# says which actually closed.
"--- suspicion and discovery (S4: what the evidence was worth) ---"
$knowledgeCount = 0
foreach ($b in $beats) {
    foreach ($type in @('suspected', 'near-discovery', 'discovered', 'evidence-found', 'hides-knows')) {
        foreach ($m in [regex]::Matches($b.facts, "$type\(([^)]*)\)")) {
            "  beat {0,-4} {1}({2})" -f $b.n, $type, $m.Groups[1].Value
            $knowledgeCount++
        }
    }
}
if ($knowledgeCount -eq 0) { "  no knowledge fact committed in this run" }
""
# S4 (SCENE-FRAMING DESIGN D.6): the fourth axis. A `recorded` fact is a standing proposition: it exists after the moment,
# can be found, kept, shown and used as leverage, and it sees when nobody is in the room.
"--- recordings (S4: the standing proposition, a fourth axis) ---"
$recordingCount = 0
foreach ($b in $beats) {
    foreach ($m in [regex]::Matches($b.facts, 'recorded\(([^)]*)\)')) {
        "  beat {0,-4} recorded {1}   (standing: it exists after this beat, and nobody has to be in the room)" -f $b.n, $m.Groups[1].Value
        $recordingCount++
    }
}
if ($recordingCount -eq 0) { "  no recording exists in this run" }
""
# S3 (the prose/fact seam): the prose deviations each step journaled, with the prose/fact place note first among them.
"--- prose deviations (S3: what the prose did that the plan overrode) ---"
$deviationCount = 0
foreach ($b in $beats) {
    if (-not $b.devs) { continue }
    foreach ($d in ($b.devs -split ' \| ')) {
        if ($d) { "  beat {0,-4} {1}" -f $b.n, $d; $deviationCount++ }
    }
}
if ($deviationCount -eq 0) { "  none journaled in this run" }
""
# SESSION SURVIVAL: the per-class count of the committed deviations, so a sweep reports which survival class a night
# needed (DRAMA-EXT-010 refused outcome, DRAMA-EXT-011 plan-decided contradiction, DRAMA-VER-002 forbidden phrase).
"--- prose deviation counts (SESSION SURVIVAL: per class) ---"
$deviationCodes = [ordered]@{ 'DRAMA-EXT-010' = 0; 'DRAMA-EXT-011' = 0; 'DRAMA-VER-002' = 0; 'other' = 0 }
foreach ($b in $beats) {
    if (-not $b.devs) { continue }
    foreach ($d in ($b.devs -split ' \| ')) {
        if (-not $d) { continue }
        if ($d -match '^DRAMA-EXT-010\b') { $deviationCodes['DRAMA-EXT-010']++ }
        elseif ($d -match '^DRAMA-EXT-011\b') { $deviationCodes['DRAMA-EXT-011']++ }
        elseif ($d -match '^DRAMA-VER-002\b') { $deviationCodes['DRAMA-VER-002']++ }
        else { $deviationCodes['other']++ }
    }
}
foreach ($code in $deviationCodes.Keys) {
    "  {0,-16} {1}" -f $code, $deviationCodes[$code]
}
""
# ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): the ending events the transcript carries from the debug journal.
# `available` is the FIRST beat an ending was offered on (the night keeps running past it), `taken` is the beat the
# operator's closing committed, and `resumed` counts the Completed->Running resumes. A transcript with no such lines
# (a run that never reached a terminal basin) reports `never` / `0`; that is a report, never a failure.
$endingAvailable = $null
$endingAvailableBeats = New-Object System.Collections.ArrayList
$endingTaken = $null
$endingResumed = 0
foreach ($line in $lines) {
    if ($line -match '^- ending available at beat (\d+): `([^`]+)`') {
        $beatNo = [int]$Matches[1]
        [void]$endingAvailableBeats.Add($beatNo)
        if (-not $endingAvailable) { $endingAvailable = [pscustomobject]@{ beat = $beatNo; id = $Matches[2] } }
    }
    elseif ($line -match '^- ending taken at beat (\d+): `([^`]+)`') {
        $endingTaken = [pscustomobject]@{ beat = [int]$Matches[1]; id = $Matches[2] }
    }
    elseif ($line -match '^- session resumed at head step (\d+)') {
        $endingResumed++
    }
}

"--- endings ---"
$availableText = if ($endingAvailable) {
    "beat $($endingAvailable.beat) '$($endingAvailable.id)'" + $(if ($endingAvailableBeats.Count -gt 1) { " (+$($endingAvailableBeats.Count - 1) more beat(s))" } else { '' })
} else { 'never' }
$takenText = if ($endingTaken) { "beat $($endingTaken.beat) '$($endingTaken.id)'" } else { 'never' }
"available: $availableText   taken: $takenText   resumed: $endingResumed"
""

# LIVENESS (2026-11-22): an ignited theme must act or give the slot back. Four numbers decide whether it did:
# ignitions (themes that took a slot), acts (theme acts committed, by family), duds (themes released because no act
# landed within ThemeArc.DudBeats = 6 beats of going live) and no-act (spark tests the capability gate refused with
# `no-act-available`). SECONDARY-THEMES (2026-11-23) adds `secondary=N`: how many of the acts came from the secondary
# slot. The transcript header carries the session totals as one line written by the same ThemeCounters the journal
# records; the per-beat `- theme:` lines are the detail and the fallback for a transcript without the header.
$themeHeader = $null
foreach ($line in $lines) {
    if ($line -match '^- themes: ignitions=(\d+) acts=(\d+)(?: \(([^)]*)\))? duds=(\d+) no-act=(\d+)(?: secondary=(\d+))?\s*$') {
        $themeHeader = [pscustomobject]@{
            ignitions = [int]$Matches[1]
            acts      = [int]$Matches[2]
            families  = if ($Matches[3]) { $Matches[3] } else { '' }
            duds      = [int]$Matches[4]
            noAct     = [int]$Matches[5]
            secondary = if ($Matches[6]) { [int]$Matches[6] } else { $null }
        }
        break
    }
}

$themeEvents = New-Object System.Collections.ArrayList
foreach ($b in $beats) {
    if ($b.theme) { [void]$themeEvents.Add([pscustomobject]@{ beat = $b.n; text = $b.theme }) }
}

# SECONDARY-THEMES (2026-11-23): a theme act is journaled `theme-act:<reason>:<family>` (reason: dominant, secondary or
# no-dominant-act-eligible). Older transcripts carry the plain `act <families>` list, which is still read as a fallback.
function Get-ThemeActFamilies([string]$text) {
    $families = New-Object System.Collections.ArrayList
    foreach ($m in [regex]::Matches($text, 'theme-act:(?:dominant|secondary|no-dominant-act-eligible):([A-Za-z0-9_-]+)')) {
        [void]$families.Add($m.Groups[1].Value)
    }
    if ($families.Count -eq 0 -and $text -match '(?:^|; )act ([^;]+)') {
        foreach ($f in ($Matches[1] -split ',')) {
            $name = $f.Trim()
            if ($name) { [void]$families.Add($name) }
        }
    }
    return $families
}

"--- themes ---"
if (-not $themeHeader -and $themeEvents.Count -eq 0) {
    "not reported in this transcript (a pre-liveness pack, or a session with no ignition report)"
} else {
    $tIgnitions = 0
    $tDuds = 0
    $tNoAct = 0
    $tSecondary = 0
    $tByFamily = @{}
    foreach ($e in $themeEvents) {
        if ($e.text -match 'ignited ') { $tIgnitions++ }
        if ($e.text -match 'released dud ') { $tDuds++ }
        if ($e.text -match 'refused no-act-available (\d+)') { $tNoAct += [int]$Matches[1] }
        foreach ($familyName in (Get-ThemeActFamilies $e.text)) {
            if ($tByFamily.ContainsKey($familyName)) { $tByFamily[$familyName]++ } else { $tByFamily[$familyName] = 1 }
        }
        if ($e.text -match 'theme-act:secondary:') { $tSecondary++ }
    }

    if ($themeHeader) {
        "ignitions:      $($themeHeader.ignitions)"
        $familyText = if ($themeHeader.families) { $themeHeader.families } elseif ($tByFamily.Count) { (($tByFamily.Keys | Sort-Object | ForEach-Object { "$_=$($tByFamily[$_])" }) -join ',') } else { '' }
        $actText = if ($familyText) { "$($themeHeader.acts)   ($familyText)" } else { "$($themeHeader.acts)" }
        "acts:           $actText"
        "duds:           $($themeHeader.duds)"
        "no-act refused: $($themeHeader.noAct)"
        $secondaryText = if ($null -ne $themeHeader.secondary) { "$($themeHeader.secondary)" } else { "$tSecondary   (counted from the per-beat lines; the header has no secondary count)" }
        "secondary acts: $secondaryText"
    } else {
        # No header (an older run, or a caller that did not write one): count what the per-beat lines say.
        $tActs = 0
        foreach ($f in $tByFamily.Keys) { $tActs += $tByFamily[$f] }
        $familyText = if ($tByFamily.Count) { (($tByFamily.Keys | Sort-Object | ForEach-Object { "$_=$($tByFamily[$_])" }) -join ',') } else { '' }
        $actText = if ($familyText) { "$tActs   ($familyText)" } else { "$tActs" }
        "ignitions:      $tIgnitions   (counted from the per-beat lines; the header is absent)"
        "acts:           $actText"
        "duds:           $tDuds"
        "no-act refused: $tNoAct"
        "secondary acts: $tSecondary   (counted from the per-beat lines; the header is absent)"
    }

    if ($themeEvents.Count -gt 0) {
        foreach ($e in $themeEvents) { "  beat {0,-4} {1}" -f $e.beat, $e.text }
    }
}
""

# STEP 11 - THE CHOOSER. The timetable gives the clock and the place; the chooser decides which activities get real
# beats. Four numbers decide a night's shape: how many activities were PLAYED (the beat played normally, possibly
# rerouted), PASSED (one sentence, the clock jumped to the activity's end, one or two facts), SKIPPED (it did not happen;
# no prose, a fact) and DEVIATED (played where its people were, not where the timetable said). The per-beat `- arena`
# lines are the journal's own verdicts; the `- montage:` line is the sentence a pass committed. A transcript with no
# `- arena` line is a scenario with no schedule (the campground) or a pre-chooser run.
"--- arenas ---"
$arenaBeats = @($beats | Where-Object { $_.verdict })
if ($arenaBeats.Count -eq 0) {
    "not reported in this transcript (a scenario with no schedule, or a pre-chooser run)"
} else {
    $played = @($arenaBeats | Where-Object { $_.verdict -eq 'play' })
    $passed = @($arenaBeats | Where-Object { $_.verdict -eq 'pass' })
    $skipped = @($arenaBeats | Where-Object { $_.verdict -eq 'skip' })
    $deviated = @($arenaBeats | Where-Object { $_.verdict -eq 'deviate' })
    "played:   $($played.Count)   passed: $($passed.Count)   skipped: $($skipped.Count)   deviated: $($deviated.Count)"
    "beats judged: $($arenaBeats.Count) of $($beats.Count)"
    if ($passed.Count -gt 0) {
        "montage sentences: $((@($arenaBeats | Where-Object { $_.montage })).Count)"
    }
    "  verdicts (beat, activity, fit, opp, nov, pace):"
    foreach ($b in $arenaBeats) {
        $sentence = if ($b.montage) { "  '" + $b.montage + "'" } else { '' }
        "   {0,2}  {1,-7} {2,-8} fit {3,-4} opp {4,-4} nov {5,-4} pace {6,-4}{7}" -f $b.n, $b.verdict, $b.arena, $b.fit, $b.opp, $b.nov, $b.pace, $sentence
    }
    $first = $arenaBeats[0].n
    $last = $arenaBeats[$arenaBeats.Count - 1].n
    "first verdict beat $first, last verdict beat $last"
}
""

"--- sequence (* intimacy-step, + ladder, F finish) ---"
foreach ($b in $beats) {
    $mark = if ($b.facts -match 'finish\(') { 'F' } elseif ($b.facts -match 'intimacy-step') { '*' } elseif ($b.storylet -like 'ladder.*') { '+' } else { ' ' }
    " {0,2}{1} {2,-36} {3,-12} rung {4}" -f $b.n, $mark, $b.storylet, $b.place, $b.rung
}
