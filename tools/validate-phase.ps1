# validate-phase.ps1 — run a real Drama session and judge it against a phase's expectation.
#
#   .\tools\validate-phase.ps1 -Name s1 -Seed 33 -Steps 60 -WifePersonality wife.uninhibited `
#       -WifeSexualSelf sexself.high-libido -Expect 'finish','finish','scene-open'
#
# What it does, in order:
#   1. runs `drama-create` (the real completion client) into artifacts\validation\<Name>
#   2. runs the session analyser and the prose analyser on the transcript
#   3. reports whether each -Expect fact/term actually appears in the committed facts
#   4. greps the rendered prompts (DramaLlmCalls.RequestJson) for -PromptLine patterns, so a
#      phase that changes the prompt (SCENE FRAME, RECENT INTIMACY, "you believe") is proven
#      to have reached the writer rather than merely to exist in code
#   5. prints the failure codes seen, so a rejected step is never mistaken for a quiet success
param(
    [Parameter(Mandatory = $true)][string]$Name,
    [int]$Seed = 33,
    [int]$Steps = 25,
    [string]$WifePersonality = 'wife.uninhibited',
    [string]$WifeSexualSelf = 'sexself.high-libido',
    [string[]]$Expect = @(),
    [string[]]$PromptLine = @(),
    [string]$SourceDb = 'DreamGenClone.Web\data\dreamgenclone.dev.db',
    [switch]$NoRun
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$out = Join-Path $repo "artifacts\validation\$Name"

if (-not $NoRun) {
    $harness = Join-Path $repo 'DreamGenClone.SessionHarness\bin\Debug\net9.0\DreamGenClone.SessionHarness.dll'
    if (-not (Test-Path $harness)) { throw "harness not built: $harness" }

    "=== running session ($Name, seed $Seed, $Steps steps)"
    & dotnet $harness drama-create --source-db (Join-Path $repo $SourceDb) --out $out `
        --max-steps $Steps --seed $Seed `
        --wife-personality $WifePersonality --wife-sexual-self $WifeSexualSelf 2>&1 |
        Select-String -Pattern 'session |report:|run 0:|DRAMA-|fail' | Select-Object -Last 6 |
        ForEach-Object { $_.Line }
}

$transcript = Join-Path $out 'run-0\transcript.md'
if (-not (Test-Path $transcript)) { throw "no transcript at $transcript" }

"`n=== session analysis"
& pwsh -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'analyse-drama-session.ps1') -Path $transcript

"`n=== prose analysis"
& pwsh -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'analyse-drama-prose.ps1') -Path $transcript

"`n=== expectation check"
$lines = [System.IO.File]::ReadAllLines($transcript, [System.Text.Encoding]::UTF8)
$factLines = $lines | Where-Object { $_ -like '- facts:*' }
$factText = $factLines -join "`n"
$failures = $lines | Where-Object { $_ -match 'DRAMA-[A-Z]+-\d+' } | ForEach-Object { $_.Trim() }
foreach ($e in $Expect) {
    $hit = $factText -match [regex]::Escape($e)
    "  {0,-28} {1}" -f $e, $(if ($hit) { 'PRESENT' } else { 'MISSING' })
}
"  failures in transcript: $(if ($failures.Count) { $failures.Count.ToString() + ' -> ' + (($failures | Select-Object -First 3) -join ' | ') } else { 'none' })"

if ($PromptLine.Count) {
    "`n=== prompt-line check (did the phase reach the writer?)"
    $report = Get-Content (Join-Path $out 'report.json') -Raw | ConvertFrom-Json
    $sessionIds = @($report.runs | ForEach-Object { $_.sessionId })
    foreach ($sid in $sessionIds) {
        $sqlFile = Join-Path $out 'prompt-grep.sql'
        $sql = "SELECT Purpose, substr(RequestJson, 1, 400000) AS Req FROM DramaLlmCalls WHERE SessionId = '$sid' AND Purpose LIKE '%Render%';"
        [System.IO.File]::WriteAllText($sqlFile, $sql, (New-Object System.Text.UTF8Encoding($false)))
        $rows = & dotnet run --project (Join-Path $repo 'DreamGenClone.DbQuery') --no-build -- sql $sqlFile 2>&1
        $joined = $rows -join "`n"
        foreach ($p in $PromptLine) {
            $count = ([regex]::Matches($joined, [regex]::Escape($p))).Count
            "  {0,-28} {1}" -f $p, $(if ($count -gt 0) { "PRESENT ($count prompts)" } else { 'MISSING' })
        }
    }
}

"`n=== output: $transcript"
