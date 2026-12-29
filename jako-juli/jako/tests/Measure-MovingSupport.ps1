# Isolated projections. Run against the test folder printed by build.ps1 -Test.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('MovingSupportRows', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include MovingSupportChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        Hz=$row[0]; Axis=@('Fixed','X','Y')[[int]$row[1]]; TimeSec=$row[2]
        RemainingX=$row[3]; RemainingY=$row[4]
        PriorRate=$row[5]; RevisedRate=$row[6]; PeakFraction=$row[7]
        PeakPx=$row[8]; MeanPx=$row[9]
    }
}
