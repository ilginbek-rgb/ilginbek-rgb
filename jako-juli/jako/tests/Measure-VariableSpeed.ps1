# Isolated projections. Run against the test folder printed by build.ps1 -Test.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('VariableSpeedRows', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include VariableSpeedChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        Hz=$row[0]; Axis=@('Fixed','X','Y')[[int]$row[1]]; TimeSec=$row[2]
        Estimate=@('Previous','Mean25ms')[[int]$row[3]]
        MeasuredPxPerSec=$row[4]; ActualPxPerSec=$row[5]
        MeasuredRate=$row[6]; ActualRate=$row[7]; PeakFraction=$row[8]
        PeakPx=$row[9]; MeanPx=$row[10]
    }
}
