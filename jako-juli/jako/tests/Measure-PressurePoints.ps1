# Synthetic point samples only, using the default tissue path in an isolated build.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,[switch]$Cadence,[switch]$PressureCost,[switch]$RelayCost,[switch]$BoundedCost,[switch]$AdditionalRates,[switch]$LearnedCost,[switch]$ReleaseEstimate)
if ($ReleaseEstimate) { $LearnedCost = $true }
if ($AdditionalRates -or $LearnedCost) { $BoundedCost = $true }
if ($BoundedCost) { $RelayCost = $true }
if ($RelayCost) { $PressureCost = $true }
if ($PressureCost) { $Cadence = $true }
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$foot = $tests.GetType('Tunek.PlantarAfferents', $true)
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$start = $foot.GetMethod('Observe',$flags)
$clear = $foot.GetMethod('Clear',$flags)
$memory = $foot.GetMethod('Persistence',$flags)
$zero = [double[]]::new(24)
# Replay each triangle at each cadence. Sample the curve at the point,
# without treating internal 1 ms interpolation as another observation.
$rates = 1,4,8,16
# Additional fixed intervals reuse the shapes, each with a fresh history.
$plans = if ($AdditionalRates) { 6..8 } elseif ($Cadence) { 0..5 } else { 0..3 }
foreach ($plan in $plans) {
    $stream = [Activator]::CreateInstance($foot,$true)
    $state = $memory.Invoke($stream,@(0))
    $last = $state.GetType().GetProperty('Last',$flags)
    if ($PressureCost) {
        $burst = $foot.GetMethod('Bursts',$flags).Invoke($stream,@(0))
        $timing = $burst.GetType().GetField('Timing',$flags).GetValue($burst)
    }
    # Plan 4 rotates rates between contacts, showing each triangle once
    # at each rate. Plan 5 alternates 1 and 16 ms within each contact.
    $count = if ($plan -eq 4) { 1536 } else { 384 }
    for ($position=0; $position -lt $count; $position++) {
        $i = $position % 384
        $spacing = if ($plan -ge 6) { @(2,6,12)[$plan-6] }
            elseif ($plan -lt 4) { $rates[$plan] }
            elseif ($plan -eq 4) { $rates[($i+[int][Math]::Floor($position/384))%4] }
            else { 1 }
        $duration = 9 + (($i * 13) % 34)
        $peak = .2 + (($i * 17) % 65) * .01
        $turn = .2 + (($i * 19) % 61) * .01
        $offset = 32 + (($i * 23) % 32) + .375
        $null = $clear.Invoke($stream,$null)
        $null = $start.Invoke($stream,@(0.0,$zero))
        $inputRow = [double[]]::new(24)
        $step = $spacing
        for ($t=$step; $t -le 160; $t+=$step) {
            $part = ($t-$offset)/$duration
            $value = if ($part -gt 0 -and $part -lt 1) {
                $peak*[Math]::Min($part/$turn,(1-$part)/(1-$turn))
            } else { 0.0 }
            $inputRow[0]=$inputRow[1]=$inputRow[2]=$value
            $null = $start.Invoke($stream,@(($t*.001),$inputRow))
            if ($plan -eq 5) { $step = 17-$step }
        }
        $estimate = $last.GetValue($state,$null)
        $row = [ordered]@{SpacingMs=$spacing; Position=$i+1; DurationMs=$duration; OffsetMs=$offset;
            Peak=$peak; Turn=$turn}
        foreach ($name in 'Onset','Start','Examples','Drop','Prior','Forecast','Observed') {
            $row[$name] = if ($null -eq $estimate) { $null }
                elseif ($name -in 'Prior','Forecast' -and !$row.Examples) { $null }
                else { $estimate.GetType().GetField($name,$flags).GetValue($estimate) }
        }
        foreach ($name in 'Compared','PriorMse','ForecastMse') {
            $row[$name] = if ($name -eq 'Compared' -or $row.Compared) {
                $state.GetType().GetProperty($name,$flags).GetValue($state,$null)
            } else { $null }
        }
        if ($Cadence) {
            $row.Plan = $plan
            $row.Sequence = $position+1
            if ($plan -eq 5) { $row.SpacingMs = $null }
            $row.SpanMs = if ($null -ne $estimate) { $estimate.GetType().GetField('SpanMs',$flags).GetValue($estimate) }
            $row.Timed = if ($row.Examples) { $estimate.GetType().GetField('Timed',$flags).GetValue($estimate) }
            $row.TimedMse = if ($row.Compared) { $state.GetType().GetProperty('TimedMse',$flags).GetValue($state,$null) }
        }
        if ($PressureCost) {
            $cost = $timing.GetType().GetProperty('Last',$flags).GetValue($timing,$null)
            $link = if ($null -ne $cost) { $cost.GetType().GetField('Pressure',$flags).GetValue($cost) }
            foreach ($name in 'Onset','Start','Examples','Loaded','Incoming','Calibrated','Actual') {
                $value = if ($null -ne $cost) { $cost.GetType().GetField($name,$flags).GetValue($cost) }
                if ($name -eq 'Calibrated' -and !$row.CostExamples) { $value = $null }
                if ($name -eq 'Loaded' -and $null -ne $value) { $value = [int]$value }
                $row['Cost'+$name] = $value
            }
            if ($null -ne $link -and ($row.Onset -ne $row.CostOnset -or $row.Start -ne $row.CostStart)) {
                throw 'Mismatched pressure and cost windows.'
            }
            foreach ($name in 'Examples','BiasOnly','WithPressure') {
                $row['Linked'+$name] = if ($null -ne $link -and ($name -eq 'Examples' -or $row.LinkedExamples)) {
                    $link.GetType().GetField($name,$flags).GetValue($link)
                }
            }
            foreach ($name in 'PressureCompared','BeforeMse','BiasMse','PressureMse') {
                $row[$name] = if ($name -eq 'PressureCompared' -or $row.PressureCompared) {
                    $timing.GetType().GetProperty($name,$flags).GetValue($timing,$null)
                }
            }
        }
        if ($RelayCost) {
            foreach ($name in 'FixedRelays','ExpectedRelays','WithRelays') {
                $row[$name] = if ($null -ne $cost -and ($name -eq 'FixedRelays' -or $row.CostExamples)) {
                    $cost.GetType().GetField($name,$flags).GetValue($cost)
                }
            }
            $row.FixedCost = if ($null -ne $cost) { $cost.GetType().GetProperty('FixedCost',$flags).GetValue($cost,$null) }
            $row.CostCompared = $timing.GetType().GetProperty('Compared',$flags).GetValue($timing,$null)
            foreach ($name in 'CalibratedMse','WithRelaysMse') {
                $row[$name] = if ($row.CostCompared) {
                    $timing.GetType().GetProperty($name,$flags).GetValue($timing,$null)
                }
            }
        }
        if ($BoundedCost) {
            $reached = $null -ne $cost -and $row.CostStart-$row.CostOnset -le 28
            foreach ($name in 'MinSent','MaxSent','ExpectedSent','MinFourth','MaxFourth','ExpectedFourth','WithBounds') {
                $known = $name -in 'MinSent','MaxSent','MinFourth','MaxFourth' -or $row.CostExamples
                $row[$name] = if ($null -ne $cost -and $known -and ($reached -or $name -notlike '*Fourth')) {
                    $cost.GetType().GetField($name,$flags).GetValue($cost)
                }
            }
            $row.MinimumCost = if ($null -ne $cost) { $cost.GetType().GetProperty('MinimumCost',$flags).GetValue($cost,$null) }
            $row.BoundedMse = if ($row.CostCompared) { $timing.GetType().GetProperty('BoundedMse',$flags).GetValue($timing,$null) }
        }
        if ($LearnedCost) {
            foreach ($name in 'BoundContext','BoundSamples','BoundShare','MinimumOnly','AdaptiveCost') {
                $row[$name] = if ($row.CostExamples) {
                    if ($name -eq 'MinimumOnly') { $cost.GetType().GetProperty($name,$flags).GetValue($cost,$null) }
                    else { $cost.GetType().GetField($name,$flags).GetValue($cost) }
                }
            }
            foreach ($name in 'MinimumOnlyMse','AdaptiveMse') {
                $row[$name] = if ($row.CostCompared) { $timing.GetType().GetProperty($name,$flags).GetValue($timing,$null) }
            }
        }
        if ($ReleaseEstimate) {
            foreach ($name in 'ReleaseContext','SentIfReleased','ArrivedIfReleased','RelayedIfReleased',
                'IfReleased','ReleaseSamples','ReleaseShare','WithRelease') {
                $row[$name] = if ($null -ne $cost -and ($row.CostExamples -or
                    $name -notin 'ReleaseSamples','ReleaseShare','WithRelease')) {
                    $cost.GetType().GetField($name,$flags).GetValue($cost)
                }
            }
            foreach ($name in 'ReleasedMse','HalfReleaseMse','WithReleaseMse') {
                $row[$name] = if ($row.CostCompared) { $timing.GetType().GetProperty($name,$flags).GetValue($timing,$null) }
            }
        }
        [pscustomobject]$row
    }
}
