# Two synthetic approaches in a test assembly. Hold the pressure history
# fixed while varying the lag between replenishment and evaporation.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$checks = $tests.GetType('Tunek.Checks',$true)
$foot = $tests.GetType('Tunek.PlantarAfferents',$true)
$capture = $tests.GetType('Tunek.HeatWaterBalance+FreeCapture',$true)
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$static = [Reflection.BindingFlags]'Static,NonPublic'
$rows = $checks.GetMethod('EntryPulseRows',$static).Invoke($null,@())
$impact = $capture.GetMethod('Impact',$static)
$force = $capture.GetMethod('MeanLoad',$flags)
$size = $foot.GetField('Pads',$static).GetRawConstantValue()
$observe = $foot.GetMethod('Observe',$flags)
$factory = $checks.GetMethod('BreathingFeet',$static)
$read = $factory.ReturnType.GetMethod('Read',$flags)
$remaining = $factory.ReturnType.GetMethod('Outstanding',$flags)
$balance = $factory.ReturnType.Assembly.GetType('Tunek.HeatWaterBalance+FootBalance',$true)
$body = $balance.GetField('Body',$flags)
$net = $body.FieldType.GetProperty('WaterChangeMg',$flags)
$heat = $body.FieldType.GetProperty('StoredJ',$flags)
$pending = $balance.GetField('PendingBreathMg',$flags)
$limit = $remaining.ReturnType.GetGenericArguments()[0]
$afterWater = $limit.GetField('WaterMg',$flags)
$afterHeat = $limit.GetField('HeatJ',$flags)
foreach ($r in $rows) {
    if ($r[0] -notin 75,79) { continue }
    $hit = $impact.Invoke($null,@($r[3],-0.15,1.0,0.0,0.25,2.0))
    foreach ($tau in 0.0,10.0,40.0,160.0) {
        $p = [Activator]::CreateInstance($foot,$true)
        $load = [double[]]::new($size)
        $series = $factory.Invoke($null,@($p,$tau))
        [void]$observe.Invoke($p,@(0.0,$load))
        $firstDeficit = $null
        for ($t=1; $t -le 128; $t++) {
            $now = $t * 0.001
            $mean = $force.Invoke($hit,@(($r[2] * 0.001),(($t-1) * 0.001),$now))
            $load[0] = $load[1] = $load[2] = $mean / 40.0
            [void]$observe.Invoke($p,@($now,$load))
            $snapshot = $read.Invoke($series,@($now))
            $state = $body.GetValue($snapshot)
            $water = $net.GetValue($state)
            if ($null -eq $firstDeficit -and $water -lt -1e-12) { $firstDeficit = $t }
        }
        # Extra exchanges relative to baseline. Exclude all later charges.
        $tail = $remaining.Invoke($series,@($now,2.0))
        $stored = $heat.GetValue($state) - 0.75 * $now
        [pscustomobject]@{
            ClosingWorkRow = $r[0]
            Upper = $r[1]
            DurationMs = $r[2]
            RelativeMps = $r[3]
            LagMs = $tau
            FirstNegativeMs = $firstDeficit
            PendingMgPerKg = $pending.GetValue($snapshot)
            WaterAt128MgPerKg = $water
            HeatAt128JPerKg = $stored
            SettledWaterMgPerKg = $water + $afterWater.GetValue($tail)
            SettledHeatJPerKg = $stored + $afterHeat.GetValue($tail)
        }
    }
}