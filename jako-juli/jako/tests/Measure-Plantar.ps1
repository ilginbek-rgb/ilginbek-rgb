# Windows PowerShell 5.1. Use the folder printed by build.ps1 -Test.
# Loads only the test assembly. No app, state, sensors or camera involved.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('PlantarSweep', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include PlantarAfferentFixture.cs in the test build.' }
foreach ($r in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        Hz = $r[0]
        Foot = $r[1]
        EndMs = $r[2] * 250
        Pressure = $r[3]
        Strain = $r[4]
        Tonic = $r[5]
        Rising = $r[6]
        Falling = $r[7]
        Opposite = $r[8]
        TonicInput = $r[9]
        RisingInput = $r[10]
        FallingInput = $r[11]
    }
}
