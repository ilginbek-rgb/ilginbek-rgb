# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,[switch]$Controls,[switch]$Pairs,[switch]$Matched,[switch]$Timing)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
if (@($Controls,$Pairs,$Matched,$Timing | Where-Object { $_ }).Count -gt 1) { throw 'Choose one comparison.' }
$method = if ($Timing) { 'TimedSightRows' } elseif ($Matched) { 'MatchedSightRows' } elseif ($Pairs) { 'SightPairRows' } elseif ($Controls) { 'SightControlRows' } else { 'SightForecastRows' }
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod($method, [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include SightForecastChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    if ($Timing) {
        [pscustomobject]@{
            Series = @('Stable','AlternatingBlocks','Reversal')[[int]$row[0]]
            Event = [int]$row[1]
            Symbol = @('A','B')[[int]$row[2]-1]
            FirstSeenSeconds = $row[3]
            WithKey = $row[4]
            WithoutKey = $row[5]
        }
        continue
    }
    if ($Matched) {
        [pscustomobject]@{
            Series = @('Alternating','Four','Stable','Balanced','Reversal')[[int]$row[0]]
            Event = [int]$row[1]
            Symbol = @('A','B')[[int]$row[2]-1]
            Confirmed = [bool]$row[3]
            WithKey = $row[4]
            WithoutKey = $row[5]
        }
        continue
    }
    if ($Pairs) {
        [pscustomobject]@{
            Cycle = @('XY','XYYX','XXXYXYYY','XXYXZXZYXX')[[int]$row[0]]
            Event = [int]$row[1]
            Symbol = @('X','Y','Z')[[int]$row[2]-1]
            Confirmed = [bool]$row[3]
            RecentWord = $row[4]
            PreviousOutcome = $row[5]
            PreviousPair = $row[6]
        }
        continue
    }
    if ($Controls) {
        [pscustomobject]@{
            Series = @('Stable','Reversal','Balanced','Reordered','Uneven')[[int]$row[0]]
            Event = [int]$row[1]
            Symbol = @('X','Y','Z')[[int]$row[2]-1]
            Confirmed = [bool]$row[3]
            RecentPool = $row[4]
            RecentWord = $row[5]
            PreviousOutcome = $row[6]
        }
        continue
    }
    [pscustomobject]@{
        Series = @('Stable','Reversal','Balanced')[[int]$row[0]]
        Event = [int]$row[1]
        Symbol = @('X','Y')[[int]$row[2]-1]
        Confirmed = [bool]$row[3]
        Pooled = $row[4]
        PerWord = $row[5]
    }
}
