# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,[switch]$Timing,[switch]$Pairs,[switch]$AcrossFeet)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
if (@($Timing,$Pairs,$AcrossFeet | Where-Object { $_ }).Count -gt 1) { throw 'Choose one comparison.' }
$method = if ($AcrossFeet) { 'AcrossFeetRows' } elseif ($Pairs) { 'DigitPairRows' } elseif ($Timing) { 'ToeTimingRows' } else { 'ToeSequenceRows' }
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod($method, [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include ToeSequenceChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    if ($AcrossFeet) {
        [pscustomobject]@{
            Series = @('Stable','Reversal','Balanced')[[int]$row[0]]
            Event = [int]$row[1]
            Side = @('Left','Right')[[int]$row[2]]
            Digit = [int]$row[3]
            OtherFirstMs = $(if ($row[4] -gt 0) { [int]$row[4] })
            LeftSpikes = [int]$row[5]
            RightSpikes = [int]$row[6]
            SideLoss = $(if ($row[7] -ge 0) { $row[7] })
            GroupLoss = $(if ($row[8] -ge 0) { $row[8] })
            RecentLoss = $(if ($row[9] -ge 0) { $row[9] })
            InputAboveBaseline = $row[10]
            StoredJPerKg = $row[11]
            WaterChangeMgPerKg = $row[12]
        }
        continue
    }
    if ($Pairs) {
        [pscustomobject]@{
            LeadMask = [int]$row[0]
            TogetherInTraining = [bool]$row[1]
            ReverseOrder = [bool]$row[2]
            FollowingMask = [int]$row[3]
            SeparatedInTime = [bool]$row[4]
            MatchesTraining = [bool]$row[5]
            Independent = $row[6]
            Joint = $row[7]
        }
        continue
    }
    if ($Timing) {
        [pscustomobject]@{
            Series = @('Stable','Reversal','Balanced')[[int]$row[0]]
            Event = [int]$row[1]
            LeadMask = [int]$row[2]
            FirstMs = [int]$row[3]
            Pooled = $row[4]
            ByLead = $row[5]
            Recent = $row[6]
            TimingPooled = $row[7]
            TimingByLead = $row[8]
            TimingRecent = $row[9]
        }
        continue
    }
    [pscustomobject]@{
        Series = @('Stable','Reversal','Balanced')[[int]$row[0]]
        Event = [int]$row[1]
        LeadMask = [int]$row[2]
        FollowingMask = [int]$row[3]
        Pooled = $row[4]
        ByLead = $row[5]
        Recent = $row[6]
    }
}
