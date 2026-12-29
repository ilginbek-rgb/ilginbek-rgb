# Synthetic geometry only. Run against a separate public test build.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('SupportEdgeRows', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include SupportEdgeChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        SupportAxis = @('Fixed','X','Y')[[int]$row[0]]
        Direction = [int]$row[1]
        SpeedChangePxPerSec = $row[2]
        PreviousRate = $row[3]
        StripFraction = $row[4]
        SignedGapPx = $row[5]
        DirectBottomPx = $row[6]
        DenseBottomPx = $row[7]
        DirectRate = $row[8]
        EarlierAddedHeightPx = $row[9]
        RevisedAddedHeightPx = $row[10]
        EarlierFinalRate = $row[11]
        RevisedFinalRate = $row[12]
        EarlierClear = [bool]$row[13]
        RevisedClear = [bool]$row[14]
        EarlierLengthPx = $row[15]
        RevisedLengthPx = $row[16]
    }
}
