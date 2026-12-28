# Windows PowerShell 5.1. Use the directory printed by build.ps1 -Test.
# Only synthetic contact and colour samples enter the in-memory fixture.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('GripBoundary', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include GripAmbiguityChecks.cs in the test build.' }

# The two learned pressure patterns are at -1 and +1. Add two points
# very close to the midpoint to measure the change across the boundary.
$offsets = @(-20..20 | ForEach-Object { $_ / 20.0 }) + @(-0.0001, 0.0001)
foreach ($pair in $false,$true) {
    foreach ($side in 0,1) {
        foreach ($offset in $offsets) {
            foreach ($reversed in $false,$true) {
                $values = @($pair, $side, $reversed, [double]$offset, $false, $false)
                $forecast = $probe.Invoke($null, $values)
                [pscustomobject]@{
                    Paired = $pair
                    Foot = $side
                    Offset = $offset
                    Reversed = $reversed
                    Pressure = $forecast
                    Assigned = $values[4]
                }
            }
        }
    }
}
