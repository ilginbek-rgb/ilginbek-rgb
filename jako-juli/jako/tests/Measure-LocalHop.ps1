# Windows PowerShell 5.1. Sample only the local flight curve of a
# separate public build. Artificial durations, no bird or room solver.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$path = $tests.GetType('Tunek.FlightPath',$true)
$plan = $tests.GetType('Tunek.FlightPlan',$true)
$flags = [Reflection.BindingFlags]'Instance,NonPublic,Public'
$ctor = $path.GetConstructors($flags) | Where-Object { $_.GetParameters().Length -eq 2 }
$travel = $path.GetMethod('Travel',$flags,$null,[type[]]@([double]),$null)
foreach ($direction in -1,1) {
    $p = [Activator]::CreateInstance($plan)
    $p.Mass = 380.0
    $p.FromGrip = 0.5
    $p.ToGrip = 0.5 + $direction * 0.5 * 490 / (441 * 6.32)
    $curve = $ctor.Invoke([object[]]@($p,$null))
    $span = $path.GetField('Destination',$flags).GetValue($curve) - $path.GetField('Source',$flags).GetValue($curve)
    if ([Math]::Abs($span - $direction * 0.5) -gt 1e-10) { throw 'Unexpected span.' }
    foreach ($ms in 600,1200) {
        $last = 0.0
        for ($t=0; $t -le $ms; $t+=50) {
            $s = $travel.Invoke($curve,[object[]]@([double]$t/$ms))
            $x = $span * $s
            if ($t -gt 0) {
                [pscustomobject]@{
                    Direction = $direction
                    DurationMs = $ms
                    EndMs = $t
                    Offset = $x
                    Step = $x - $last
                    Distance = [Math]::Abs($x - $last)
                }
            }
            $last = $x
        }
        if ([Math]::Abs($last-$span) -gt 1e-10) { throw 'Unexpected endpoint.' }
    }
}
