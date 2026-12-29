# Windows PowerShell 5.1. Use a fresh process for each build.
# Only synthetic projections and the room solver, without a running bird.
param([Parameter(Mandatory=$true)][string]$ChecksFolder, [switch]$Profile, [switch]$Timing)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('EdgeVelocitySweep', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include EdgeVelocityFixture.cs in the test build.' }
if ($Timing -and $Profile) { throw 'Choose either Timing or Profile.' }
if ($Profile -or $Timing) {
    # Two adjacent intervals of the double crest. Keep this location
    # fixed for both builds, even if a different join has the largest error.
    $flags = [Reflection.BindingFlags]'Instance,NonPublic'
    $roomType = $tests.GetType('Tunek.RoomTravel', $true)
    $room = [Activator]::CreateInstance($roomType, $true)
    $row = $roomType.GetMethod('EdgeVelocity', $flags).Invoke($room, @(3, 1, [double]176, [double]1.9))
    if ($Timing) {
        # Time only the inverse calculation, outside the PowerShell loop.
        $inverse = $roomType.GetMethod('TimeAtDistance', $flags).CreateDelegate([Func[double,double]], $room)
        Add-Type -TypeDefinition @"
using System;
using System.Diagnostics;
public static class EdgeVelocityTimer {
    public static double Sweep(Func<double,double> phase) {
        double sum = 0;
        var watch = Stopwatch.StartNew();
        for (int j = 0; j < 80; j++)
            for (int i = 0; i <= 512; i++) sum += phase(i / 512.0);
        watch.Stop();
        if (!(sum > 0 && sum < 80 * 513)) throw new Exception("Invalid phase");
        return watch.Elapsed.TotalMilliseconds * 1000 / 80;
    }
}
"@
        $null = [EdgeVelocityTimer]::Sweep($inverse)
        foreach ($batch in 1..7) {
            [pscustomobject]@{ Batch = $batch; MicrosecondsPerSweep = [EdgeVelocityTimer]::Sweep($inverse) }
        }
        return
    }
    $clock = $roomType.GetField('turnTime', $flags).GetValue($room)
    $phase = $roomType.GetMethod('EdgePhase', $flags)
    $distance = $roomType.GetMethod('DistanceSample', $flags)
    $t = @(282..284 | ForEach-Object { $phase.Invoke($room, @(($clock[$_] / $clock[512]))) })
    $step = [math]::Min($t[1] - $t[0], $t[2] - $t[1])
    $h = $step / 1000
    foreach ($side in -1, 1) {
        for ($i = 0; $i -le 48; $i++) {
            $offset = $side * $i / 50.0
            $x = $t[1] + $offset * $step
            $p = $distance.Invoke($room, @($x))
            $a = $distance.Invoke($room, @(($x + $side * $h)))
            $b = $distance.Invoke($room, @(($x + $side * 2 * $h)))
            $speed = $side * (4 * ($a - $p) - ($b - $p)) / (2 * $h)
            [pscustomobject]@{
                Side = $side
                Offset = $offset
                Speed = $speed / (176 * $row[4])
            }
        }
    }
    return
}
$shapes = 'level','slope','arch','double','depth','crest'
foreach ($r in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        Shape = $shapes[[int]$r[0]]
        Side = $r[1]
        Scale = $r[2]
        Height = $r[3]
        Length = $r[4]
        Clock = $r[5]
        PeakMismatch = $r[6]
        Edge = $r[7]
        InverseErrorPx = $r[8]
        KnotError = $r[9]
        Start = $r[10]
        Finish = $r[11]
    }
}
