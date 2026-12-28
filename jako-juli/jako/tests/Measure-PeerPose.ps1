# Windows PowerShell 5.1. Supply the directory printed by build.ps1 -Test.
# Loads the offline checks only. Outputs one object per synthetic pose.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('PoseAgreement', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include PeerPoseFixture.cs in the test build.' }

foreach ($scale in 1.0,1.25,1.5,2.0) {
    foreach ($origin in -900,300) {
        foreach ($side in -1,1) {
            foreach ($tilt in -80,-60,-40,-20,0,20,40,60,80) {
                $values = $probe.Invoke($null, @($scale,$origin,$side,$tilt))
                [pscustomobject]@{
                    Scale = $scale
                    Origin = $origin
                    Side = $side
                    Tilt = $tilt
                    Same = $values[0]
                    HeadAcross = $values[1]
                    NeckAcross = $values[2]
                    Repeated = $values[3]
                    Unchanged = $values[4]
                    NoTorso = $values[5]
                }
            }
        }
    }
}
