# Windows PowerShell 5.1. Use only a separate public test build.
# Geometry of prescribed approaches. No life ticks or food transfers.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('BillSweepRows', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include BillSenseChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        Food = @('Pellet','Vegetable','Fruit','Walnut')[[int]$row[0]]
        Fill = $row[1]
        Hz = [int]$row[2]
        Approaches = [int]$row[3]
        WithCrossing = [int]$row[4]
        WithoutCrossing = [int]($row[3]-$row[4])
        # First approach in bit zero, then in chronological order per start.
        CrossingMask = [int]$row[5]
    }
}
