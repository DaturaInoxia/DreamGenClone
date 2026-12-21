<#
.SYNOPSIS
Runs the smallest test group that answers the question being asked.

.DESCRIPTION
A full run is 5,800+ tests and about three and a half minutes, which is too slow to pay after every edit.
Pick the group that matches the change instead:

  drama   the RolePlay Drama suites (engine, catalogs, genesis, projection, LLM clients)
  arch    the architecture and no-fallback guards
  harness the SessionHarness command and runner suites
  fast    drama + arch; use this for most changes
  all     everything, reserved for a milestone or a gate

Builds once, then runs with --no-build so the project is not compiled twice.

.PARAMETER Group
Which group to run. Defaults to fast.

.PARAMETER Filter
An explicit dotnet test filter, overriding the group.

.PARAMETER NoBuild
Skip the build and use the assemblies already on disk.

.EXAMPLE
./tools/run-tests.ps1
./tools/run-tests.ps1 -Group drama
./tools/run-tests.ps1 -Group harness
./tools/run-tests.ps1 -Filter "FullyQualifiedName~DramaExtractionClientTests"
./tools/run-tests.ps1 -Group all
#>
param(
    [ValidateSet('drama', 'arch', 'harness', 'fast', 'all')]
    [string]$Group = 'fast',

    [string]$Filter = '',

    [switch]$NoBuild
)

$ErrorActionPreference = 'Stop'
$projectPath = Join-Path $PSScriptRoot '..\DreamGenClone.Tests\DreamGenClone.Tests.csproj'

$groupFilters = @{
    drama   = 'FullyQualifiedName~RolePlay.Drama'
    arch    = 'FullyQualifiedName~Architecture'
    harness = 'FullyQualifiedName~DreamGenClone.Tests.Harness'
    fast    = 'FullyQualifiedName~RolePlay.Drama|FullyQualifiedName~Architecture'
    all     = ''
}

$expression = if ($Filter) { $Filter } else { $groupFilters[$Group] }

if (-not $NoBuild) {
    dotnet build $projectPath -v q --nologo
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Build failed; not running tests." -ForegroundColor Red
        exit $LASTEXITCODE
    }
}

$testArguments = @('test', $projectPath, '--no-build', '--no-restore', '--nologo')
if ($expression) {
    $testArguments += @('--filter', $expression)
}

$started = Get-Date
& dotnet @testArguments
$exitCode = $LASTEXITCODE
$elapsed = (Get-Date) - $started

$label = if ($Filter) { 'custom filter' } else { $Group }
Write-Host ("Test group '{0}' finished in {1:n0}s." -f $label, $elapsed.TotalSeconds)
exit $exitCode
