# Windows PowerShell 5.1. Use a fresh process for each build.
# Projected geometry only. All costs are divided by the projection scale.
param([Parameter(Mandatory=$true)][string]$ChecksFolder, [switch]$Timing)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('PaceSamples', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include PaceSamplingFixture.cs in the test build.' }
if ($Timing) {
    # Six batches after warm-up, including the reflection call. This
    # measures one path calculation, not a frame of the renderer.
    $flags = [Reflection.BindingFlags]'Static,NonPublic'
    $source = $tests.GetType('Tunek.Checks', $true)
    $clock = $tests.GetType('Tunek.FlightPace', $true).GetMethod('Measure', $flags)
    $points = $source.GetMethod('PacePolylines', $flags).Invoke($null, @())[5]
    $geometry = New-Object 'object[]' 1
    $geometry[0] = $points
    $inputs = New-Object 'object[]' 3
    $inputs[0] = $points
    $inputs[1] = $source.GetMethod('KnotLengths', $flags).Invoke($null, $geometry)
    $inputs[2] = [double]1
    for ($batch = 0; $batch -le 6; $batch++) {
        $watch = [Diagnostics.Stopwatch]::StartNew()
        for ($i = 0; $i -lt 500; $i++) { $result = $clock.Invoke($null, $inputs) }
        $watch.Stop()
        if ($result.Count -ne 513) { throw 'Unexpected clock length.' }
        if ($batch -gt 0) {
            [pscustomobject]@{ Batch = $batch; MicrosecondsPerCall = $watch.Elapsed.TotalMilliseconds * 2 }
        }
    }
    return
}
$shapes = 'vertical','depth','rise','ridge','line','crest'
foreach ($r in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        Shape = $shapes[[int]$r[0]]
        Height = $r[1]
        Reversed = [bool]$r[2]
        Scale = $r[3]
        Cuts = @('original','even','uneven')[[int]$r[4]]
        Edges = $r[5]
        FirstEdge = $r[6]
        Total = $r[7]
        Reference = $r[8]
        RelativeError = $r[9]
    }
}
