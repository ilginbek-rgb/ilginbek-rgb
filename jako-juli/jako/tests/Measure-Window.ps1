# Use a separate public test build. -Profile gives the 513 sampled
# silhouettes and both solids for the illustrated moving-support case.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,[switch]$Profile)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$name = if ($Profile) { 'WindowProfile' } else { 'WindowRows' }
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod($name, [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include WindowChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    if ($Profile) {
        [pscustomobject]@{
            Seconds = $row[0]
            Left = $row[1]
            Top = $row[2]
            Width = $row[3]
            Height = $row[4]
            StripLeft = $row[5]
            CoverTop = $row[6]
            StripWidth = $row[7]
            CoverHeight = $row[8]
            PostTop = $row[9]
            PostHeight = $row[10]
        }
        continue
    }
    [pscustomobject]@{
        SupportAxis = @('Fixed','X','Y')[[int]$row[0]]
        Direction = [int]$row[1]
        SpeedPxPerSec = 385 + $row[2]
        StripFraction = $row[3]
        PostIntrusionPx = $row[4]
        HeadroomPx = $row[5]
        DirectBottomPx = $row[6]
        DirectTopPx = $row[7]
        PeakAddedHeightPx = $row[8]
        LengthPx = $row[9]
        EntryRate = $row[10]
        Clear = [bool]$row[11]
        PaddedClear = [bool]$row[12]
        PostMarginPx = $row[13]
        CoverMarginPx = $row[14]
        OverMarginPx = $row[15]
        DensePostMarginPx = $row[16]
        DenseCoverMarginPx = $row[17]
        DenseOverMarginPx = $row[18]
    }
}
