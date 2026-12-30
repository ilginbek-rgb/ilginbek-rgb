# Synthetic pressure only. Identical histories up to the first possible
# return. Rebuild the input stream in each arm, without a running bird.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$foot = $tests.GetType('Tunek.PlantarAfferents',$true)
$contact = $tests.GetType('Tunek.HeatWaterBalance+YieldingContact',$true)
$checks = $tests.GetType('Tunek.Checks',$true)
$instance = [Reflection.BindingFlags]'Instance,NonPublic'
$static = [Reflection.BindingFlags]'Static,NonPublic'
$seed = $checks.GetMethod('TransferContact',$static)
$observe = $foot.GetMethod('Observe',$instance)
$bins = $foot.GetMethod('ObserveBins',$instance)
$clear = $foot.GetMethod('Clear',$instance)
$generation = $foot.GetProperty('Generation',$instance)
$sample = $contact.GetMethod('SampleLoad',$instance)
$initial = [Activator]::CreateInstance($contact,$instance,$null,@(.24,-.15,1.0,.5,.01025,.25,2.0),$null)
$zero = [double[]]::new(24)
foreach ($speed in 0.0,.18,.27,.36) {
    $pads = [Activator]::CreateInstance($foot,$instance,$null,@($true),$null)
    $burst = $foot.GetMethod('Bursts',$instance).Invoke($pads,@(0))
    $timing = $burst.GetType().GetField('Timing',$instance).GetValue($burst)
    $last = $timing.GetType().GetProperty('Last',$instance)
    $pending = $timing.GetType().GetProperty('Pending',$instance)
    for ($i=0; $i -lt 24; $i++) {
        $v = .175+.009*(($i*7)%17)
        $t = if ($i%2 -eq 0) { 3.375 } else { 6.875 }
        $packet = if ($i%4 -eq 0) { 21 } else { 0 }
        $e = @(.25,.5,1.0)[$i%3]
        $null = $seed.Invoke($null,@($pads,$v,$t,$e,$packet))
    }
    $second = if ($speed -gt 0) {
        [Activator]::CreateInstance($contact,$instance,$null,@($speed,-.15,1.0,.5,.01025,.25,2.0),$null)
    }
    for ($trial=1; $trial -le 24; $trial++) {
        $null = $clear.Invoke($pads,$null)
        $null = $observe.Invoke($pads,@(0.0,$zero))
        $id = $generation.GetValue($pads,$null)
        $onset = 0
        # Trials 17 to 24 restore the single load in every arm.
        $repeat = $trial -le 16 -and $speed -gt 0
        for ($i=0; $i -lt 128; $i++) {
            $a = ($i-36)*.001
            $value = $sample.Invoke($initial,@($a,($a+.001)))/40
            if ($onset -and $repeat) {
                $b = ($i-$onset-4.375)*.001
                $value += $sample.Invoke($second,@($b,($b+.001)))/40
            }
            $data = [double[][]]::new(1)
            $data[0] = [double[]]::new(24)
            $data[0][0]=$data[0][1]=$data[0][2]=$value
            if (!$bins.Invoke($pads,@($id,[long]$i,1,$data))) { throw 'Invalid pressure bin.' }
            if (!$onset -and $pending.GetValue($timing,$null)) { $onset=$i+1 }
            if ($onset -and $i+1 -eq $onset+32) { break }
        }
        $estimate = $last.GetValue($timing,$null)
        if (!$estimate -or !$onset) { throw 'Missing observation.' }
        $row = [ordered]@{ReturnMps=$speed; Trial=$trial; ReturnPresent=[int]$repeat}
        foreach ($name in 'Onset','Start','Examples','ReleaseContext','ReleaseSamples',
            'AdaptiveCost','IfReleased','ReleaseShare','WithRelease','Actual') {
            $row[$name] = $estimate.GetType().GetField($name,$instance).GetValue($estimate)
        }
        if ($row.Onset -ne $onset -or $row.Start -ne $onset -or $row.ReleaseContext -ne 2) {
            throw 'The first burst must be observed after the initial pressure ends.'
        }
        [pscustomobject]$row
    }
}
