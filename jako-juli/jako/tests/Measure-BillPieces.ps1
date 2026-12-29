# Static fixture only. Two samples per approach, with continuity
# calculated over the intervening 25 Hz frames in the test build.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('BillPieceRows', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include BillPieceChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        Food = @('Pellet','Vegetable','Fruit','Walnut','EqualMix','PelletMix')[[int]$row[0]]
        Fill = $row[1]
        Start = [int]$row[2]
        Approach = [int]$row[3] + 1
        Stage = @('First','Full')[[int]$row[4]]
        TimeSeconds = $row[5]
        GapeDegrees = $row[6]
        Bed = @('None','Fixed','Flexible','Both')[[int]$row[7]]
        FixedPieces = [int]$row[8]
        FlexiblePieces = [int]$row[9]
        BothGroups = [int]$row[10]
        DistinctPieces = [int]$row[11]
        PresentEverySample = [int]$row[12]
        SampleSpanSeconds = $row[13]
    }
}
