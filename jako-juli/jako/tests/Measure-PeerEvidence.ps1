# Use a fresh Windows PowerShell process for each build. Only synthetic
# observations and memory entries are compared. No app or input devices.
param([Parameter(Mandatory=$true)][string]$ChecksFolder, [switch]$MissingHistory)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$name = if ($MissingHistory) { 'MissingHistorySweep' } else { 'PeerEvidenceSweep' }
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod($name, [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include PeerEvidenceFixture.cs in the test build.' }

# A zero in a result column means the comparison stayed unresolved.
foreach ($r in $probe.Invoke($null, @())) {
    $values = [ordered]@{
        Channel = @('Pigment','Head','Body')[[int]$r[0]]
        PriorSamples = $r[1]
        MotionDistance = $r[2]
    }
    if ($MissingHistory) {
        $values.Reversed = [bool]$r[3]
        $values.CallSource = $r[4]
        $values.Match = $r[5]
        $values.AlsoInRoom = if ($r[4] -ne 0) { $r[6] } else { $null }
    } else {
        $values.ColourDistance = $r[3]
        $values.MatchingMotion = $r[4]
        $values.Order = @('ABC','ACB','BAC','BCA','CAB','CBA')[[int]$r[5]]
        $values.Expected = $r[6]
        $values.Match = $r[7]
        $values.ThirdOccupied = $r[8]
    }
    [pscustomobject]$values
}
