# Windows PowerShell 5.1. Use a fresh process for each test build.
# Only synthetic retinal patches and two independent capture clocks.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('PoseIntervalSweep', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include PoseIntervalFixture.cs in the test build.' }

foreach ($r in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        Surface = @('Mesh','RaisedMesh','Crop')[[int]$r[0]]
        GapTicks = [long]$r[1]
        GapSeconds = $r[1] / [TimeSpan]::TicksPerSecond
        FirstLagMs = $r[2]
        Scene = @('Single','Held','Mixed')[[int]$r[3]]
        Region = if ($r[4]) { 'Head' } else { 'Tail' }
        SameTrack = [bool]$r[5]
        Motion = $r[6]
        TimedChange = [bool]$r[7]
        OtherContinuous = if ($r[3] -eq 2) { [bool]$r[8] } else { $null }
        NewInterval = [bool]$r[9]
        SamplesAfter = $r[10]
    }
}
