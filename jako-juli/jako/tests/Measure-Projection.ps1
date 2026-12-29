# Windows PowerShell 5.1. Start a fresh process for each build.
param([Parameter(Mandatory=$true)][string]$ChecksFolder, [switch]$Timing, [switch]$EntryRates)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('ProjectionSweep', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include ProjectionFixture.cs in the test build.' }
$paths = 'straight','climb','crest'
$clocks = 'launch','reduced','turn','resume0','resume1.4','resume2.8','reopen','folded'
if ($Timing -and $EntryRates) { throw 'Choose either Timing or EntryRates.' }
if ($EntryRates) {
    # Compare three independent estimates at fixed positions. This holds
    # geometry constant and does not simulate a perch moving or a landing.
    Add-Type -AssemblyName WindowsBase
    $flags = [Reflection.BindingFlags]'Instance,NonPublic'
    $roomType = $tests.GetType('Tunek.RoomTravel', $true)
    $top = $roomType.GetMethod('UnraisedBody', $flags)
    $arrival = [Windows.Point]::new(1232, 0)
    $box = [Windows.Rect]::new(-88, -176, 176, 176)
    foreach ($motion in 3..5) {
        $room = [Activator]::CreateInstance($roomType, $true)
        $null = $roomType.GetMethod('ProjectionErrors', $flags).Invoke($room, @(0, $motion, 1, [double]176))
        for ($i = 0; $i -le 80; $i++) {
            $u = $i / 80.0
            $span = $top.Invoke($room, @($arrival, $box, [double]0, 0.31, $u))
            [pscustomobject]@{ Clock = $clocks[$motion]; Position = $u; TopPx = $span.Top }
        }
    }
    return
}
if ($Timing) {
    $flags = [Reflection.BindingFlags]'Instance,NonPublic'
    $roomType = $tests.GetType('Tunek.RoomTravel', $true)
    # Time only the inverse calculation, outside the PowerShell loop.
    Add-Type -TypeDefinition @"
using System;
using System.Diagnostics;
public static class ProjectionTimer {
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
    foreach ($motion in 0..7) {
        $room = [Activator]::CreateInstance($roomType, $true)
        $null = $roomType.GetMethod('ProjectionCase', $flags).Invoke($room, @(2, $motion, 1, [double]176))
        $inverse = $roomType.GetMethod('TimeAtDistance', $flags).CreateDelegate([Func[double,double]], $room)
        $null = [ProjectionTimer]::Sweep($inverse)
        foreach ($batch in 1..7) {
            [pscustomobject]@{ Clock = $clocks[$motion]; Batch = $batch; MicrosecondsPerSweep = [ProjectionTimer]::Sweep($inverse) }
        }
    }
    return
}
foreach ($r in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        Path = $paths[[int]$r[0]]
        Clock = $clocks[[int]$r[1]]
        Side = $r[2]
        Scale = $r[3]
        Sweep80 = $r[4]
        Sweep512 = $r[5]
        WorstPx = $r[6]
        At = $r[7]
        PhaseError = $r[8]
        Repeats = $r[9]
        EndpointMisses = $r[10]
        Top80Px = $r[11]
        Top512Px = $r[12]
        Phase37 = $r[13]
    }
}
