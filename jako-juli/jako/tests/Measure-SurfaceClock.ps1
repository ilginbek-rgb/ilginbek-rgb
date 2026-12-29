# Windows PowerShell 5.1. Use a fresh process for each build.
# Generated geometry and temporary synthetic reports only.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('SurfaceClockSweep', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include SurfaceClockFixture.cs in the test build.' }

foreach ($r in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        OffsetX = $r[0]
        AgeMs = $r[1]
        ReportAgeMs = $r[2]
        Recessed = [bool]$r[3]
        BinaryMinusMarkerMs = $r[4]
        Accepted = [bool]$r[5]
        HasMesh = [bool]$r[6]
        PerchPixels = $r[7]
        WaterPixels = $r[8]
        WaterMeasured = [bool]$r[9]
        Obstacle = [bool]$r[10]
        RoomTimestamp = [bool]$r[11]
    }
}
