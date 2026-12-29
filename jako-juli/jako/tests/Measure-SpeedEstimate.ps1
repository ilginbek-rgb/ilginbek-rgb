# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
param([Parameter(Mandatory=$true)][string]$ChecksFolder, [switch]$PhaseSweep)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
if ($PhaseSweep) {
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod('SpeedPhaseRows', [Reflection.BindingFlags]'Static,NonPublic')
    if (!$method) { throw 'Include SpeedEstimateChecks.cs in the test build.' }
    foreach ($row in $method.Invoke($null, @())) {
        [pscustomobject]@{
            OffsetPx = $row[0]
            Method = @('Two','Three')[[int]$row[1]]
            SpeedRmsePxPerSec = $row[2]
            PeakPx = $row[3]
            MeanPx = $row[4]
        }
    }
    return
}
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('SpeedEstimateRows', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include SpeedEstimateChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        Axis = @('Fixed','X','Y')[[int]$row[0]]
        TimeSec = $row[1]
        Precision = @('Exact','Pixel')[[int]$row[2]]
        Method = @('Two','Three')[[int]$row[3]]
        MeasuredPxPerSec = $row[4]
        ActualPxPerSec = $row[5]
        MeasuredRate = $row[6]
        ActualRate = $row[7]
        PeakFraction = $row[8]
        PeakPx = $row[9]
        MeanPx = $row[10]
    }
}
