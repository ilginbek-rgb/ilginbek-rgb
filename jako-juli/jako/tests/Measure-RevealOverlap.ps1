# Windows PowerShell 5.1. Use the directory printed by build.ps1 -Test.
# Read synthetic histories without starting the application or its sensors.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('OverlapScan', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include RevealOverlapFixture.cs in the test build.' }

$delays = [double[]](8..82 | ForEach-Object { $_ / 20.0 })
foreach ($shared in $false,$true) {
    foreach ($rotation in 0..3) {
        foreach ($invert in $false,$true) {
            foreach ($channel in 1,3) {
                $values = @($shared, $rotation, $invert, $channel, $delays)
                $forecast = $probe.Invoke($null, $values)
                for ($i=0; $i -lt $delays.Length; $i++) {
                    [pscustomobject]@{
                        Shared = $shared
                        Rotation = $rotation
                        Inverted = $invert
                        Channel = $channel
                        Seconds = $delays[$i]
                        Expected = $forecast[$i]
                    }
                }
            }
        }
    }
}
