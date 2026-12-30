# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,[switch]$Timing,[switch]$Pairs)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
if ($Timing -and $Pairs) { throw 'Choose one comparison.' }
$method = if ($Pairs) { 'DigitPairRows' } elseif ($Timing) { 'ToeTimingRows' } else { 'ToeSequenceRows' }
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod($method, [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include ToeSequenceChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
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
