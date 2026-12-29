# Windows PowerShell 5.1. Separate public test build only.
# Each row represents a pair of poses on the same prescribed path.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('BillClearanceRows', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include BillSenseChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        Food = @('Pellet','Vegetable','Fruit','Walnut')[[int]$row[0]]
        Fill = $row[1]
        Hz = [int]$row[2]
        Start = [int]$row[3]
        Approach = [int]$row[4] + 1
        FirstRatio = $(if ($row[5] -ge 0) { $row[5] / $row[9] })
        DeepRatio = $row[6] / $row[9]
        PeakRatio = $row[10] / $row[9]
        LastRunRatio = $(if ($row[11] -ge 0) { $row[11] / $row[9] })
        MoreLiftHit = [bool]$row[7]
        LessLiftHit = [bool]$row[8]
        RimDiameter = $row[9]
    }
}
