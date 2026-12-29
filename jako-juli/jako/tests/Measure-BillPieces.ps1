# Static fixture only. Two samples per approach, with continuity
# calculated over the intervening 25 Hz frames in the test build.
# Dense columns also use the three extra frames per 40 ms interval.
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
        FixedChanged = [bool]$row[14]
        FixedLow = $row[15]
        FixedHigh = $row[16]
        FlexibleChanged = [bool]$row[17]
        FlexibleLow = $row[18]
        FlexibleHigh = $row[19]
        DenseFixedLow = $row[20]
        DenseFixedHigh = $row[21]
        DenseFlexibleLow = $row[22]
        DenseFlexibleHigh = $row[23]
        DenseFirstFixedSeconds = $(if ($row[24] -ge 0) { $row[24] / 100 })
        DenseFirstFlexibleSeconds = $(if ($row[25] -ge 0) { $row[25] / 100 })
    }
}
