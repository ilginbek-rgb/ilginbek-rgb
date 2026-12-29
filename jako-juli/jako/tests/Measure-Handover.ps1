# Windows PowerShell 5.1. Use a fresh process for each build.
# Synthetic retinal patches and temporary local packets only.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('HandoverSweep', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include HandoverFixture.cs in the test build.' }
$cases = 'uninterrupted','earlier','later','cache','withdrawn','malformed','missing','session','expired','stale'
foreach ($r in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        SharedBranch = [bool]$r[0]
        SharedCover = [bool]$r[1]
        Phase = @('first','covered','return')[[int]$r[2]]
        Scenario = $cases[[int]$r[3]]
        Background = @('unknown','wood','farther')[[int]$r[4]]
        Changed = [bool]$r[5]
        EarlyScore = [bool]$r[6]
        Evidence = $r[7]
        Matches = $r[8]
        DurationBand = $r[9]
    }
}
