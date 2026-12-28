# Windows PowerShell 5.1. Use the directory printed by build.ps1 -Test.
# This probe reads only generated covers. It never starts the application.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('GeometryClockScan', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include GeometryClockFixture.cs in the test build.' }

$features = 'Place','Size','Outline'
foreach ($schedule in 'middle','interleaved','matched','jitter','constant') {
    foreach ($cue in 0..2) {
        foreach ($phase in 0..11) {
            foreach ($invert in $false,$true) {
                $values = @($cue, $schedule, $phase, $invert)
                $forecast = $probe.Invoke($null, $values)
                for ($i=0; $i -lt $forecast.Length; $i++) {
                    [pscustomobject]@{
                        Schedule = $schedule
                        Cue = $features[$cue]
                        Phase = $phase
                        Inverted = $invert
                        Trial = 73 + $i
                        Probability = $forecast[$i]
                    }
                }
            }
        }
    }
}
