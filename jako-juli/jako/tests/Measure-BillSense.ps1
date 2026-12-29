# Windows PowerShell 5.1. Use only a separate public test build.
# Geometry of prescribed approaches. No life ticks or food transfers.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('BillSweepRows', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include BillSenseChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    $point = [int]$row[5]
    $patch = [int]$row[6]
    $both = $point -band $patch
    $any = $point -bor $patch
    [pscustomobject]@{
        Food = @('Pellet','Vegetable','Fruit','Walnut')[[int]$row[0]]
        Fill = $row[1]
        Hz = [int]$row[2]
        Approaches = [int]$row[3]
        WithCrossing = [int]$row[4]
        WithoutCrossing = [int]($row[3]-$row[4])
        # First approach in bit zero, then in chronological order per start.
        CrossingMask = $point
        PatchMask = $patch
        WorldChecks = $(if ($row[2] -eq 25) { [int]$row[7] })
        MinimumLeadMs = $(if ($patch) { 1000*$row[8]/$row[2] })
        MaximumLeadMs = $(if ($patch) { 1000*$row[9]/$row[2] })
        WithPatch = ([Convert]::ToString($patch, 2) -replace '0','').Length
        Both = ([Convert]::ToString($both, 2) -replace '0','').Length
        Neither = [int]$row[3] - ([Convert]::ToString($any, 2) -replace '0','').Length
    }
}
