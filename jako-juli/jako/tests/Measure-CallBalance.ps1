# Windows PowerShell 5.1. Use the directory printed by build.ps1 -Test.
# Generated spectra only. No microphone, playback or stored observations.
param([Parameter(Mandatory=$true)][string]$ChecksFolder, [switch]$Choice)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$name = if ($Choice) { 'CallChoiceSweep' } else { 'CallBalanceSweep' }
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod($name, [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include CallBalanceFixture.cs in the test build.' }

foreach ($r in $probe.Invoke($null, @())) {
    if ($Choice) {
        [pscustomobject]@{
            First = $r[0]
            Middle = $r[1]
            Last = $r[2]
            Rotation = $r[3]
            Ambient = [bool]$r[4]
            Reversed = [bool]$r[5]
            ChangedThird = [Math]::Abs($r[6])
            Expected = @('A','Tie','B')[[Math]::Sign($r[6])+1]
            DistanceA = $r[7]
            DistanceB = $r[8]
            AddedA = $r[9]
            AddedB = $r[10]
            Correct = ($r[9] -eq [int]($r[6] -lt 0) -and $r[10] -eq [int]($r[6] -gt 0))
        }
    } else {
        [pscustomobject]@{
            BandsA = $r[0]
            BandsB = $r[1]
            Shift = $r[2]
            Expected = $r[3]
            Forward = $r[4]
            Reverse = $r[5]
            AbsoluteError = [Math]::Abs($r[3] - $r[4])
        }
    }
}
