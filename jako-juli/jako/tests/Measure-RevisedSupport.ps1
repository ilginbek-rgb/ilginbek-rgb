# Controlled geometry only. Compare stale and recomputed entry rates
# on the SAME revised straight path. No bird, route choice or obstacle.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName WindowsBase
$tests = [Reflection.Assembly]::LoadFrom((Resolve-Path (Join-Path $ChecksFolder 'Dogrulama.exe')).ProviderPath)
$roomType = $tests.GetType('Tunek.RoomTravel',$true)
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$setup = $roomType.GetMethod('ProjectionErrors',$flags)
$length = $roomType.GetMethod('IntegratePath',$flags)
$rate = $roomType.GetField('entryRate',$flags)
$top = $roomType.GetMethod('UnraisedBody',$flags)
$body = [Windows.Rect]::new(-88,-176,176,176)
# Initial 1232 px in 3.2 s, velocity (385,0) px/s, normalized entry rate 1.
foreach ($dx in -88,0,88) {
    foreach ($dy in -88,0,88) {
        $point = [Windows.Point]::new((1232+$dx),$dy)
        $revised = 385.0*3.2*$point.X / ($point.X*$point.X+$point.Y*$point.Y)
        $profiles = foreach ($speed in 1.0,$revised) {
            $r = [Activator]::CreateInstance($roomType,$true)
            $null = $setup.Invoke($r,@(0,3,1,[double]176))
            $null = $length.Invoke($r,@($point,[double]0))
            $rate.SetValue($r,[double]$speed)
            for ($k=0;$k -le 80;$k++) {
                $span = $top.Invoke($r,@($point,$body,[double]0,0.31,($k/80.0)))
                $span.Top
            }
        }
        if ($profiles.Count -ne 162) { throw 'Incomplete profile' }
        if ($dx -ne 0 -and [math]::Abs($profiles[56]-$profiles[137]) -lt 1e-8) {
            throw 'The projection needs the lift profile in ProjectionErrors.'
        }
        for ($k=0;$k -le 80;$k++) {
            $delta = $profiles[$k+81]-$profiles[$k]
            if ([double]::IsNaN($delta) -or [double]::IsInfinity($delta)) { throw 'Non-finite projection' }
            if (($k -eq 0 -or $k -eq 80 -or ($dx -eq 0 -and $dy -eq 0)) -and [math]::Abs($delta) -gt 1e-8) {
                throw 'Fixed control or endpoint mismatch'
            }
            [pscustomobject]@{
                ShiftX=$dx; ShiftY=$dy; Entry=$revised; Fraction=$k/80.0
                StaleTopPx=$profiles[$k]; RevisedTopPx=$profiles[$k+81]; DeltaPx=$delta
            }
        }
    }
}
