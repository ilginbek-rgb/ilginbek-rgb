# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('SightForecastRows', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include SightForecastChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        Series = @('Stable','Reversal','Balanced')[[int]$row[0]]
        Event = [int]$row[1]
        Symbol = @('X','Y')[[int]$row[2]-1]
        Confirmed = [bool]$row[3]
        Pooled = $row[4]
        PerWord = $row[5]
    }
}
