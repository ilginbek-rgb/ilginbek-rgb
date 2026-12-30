# Synthetic loads only. Run against an isolated test build.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,
    [ValidateRange(1,1000000)][int]$Seed=731,[switch]$Calibrated,[switch]$Details)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$foot = $tests.GetType('Tunek.PlantarAfferents', $true)
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$start = $foot.GetMethod('Observe',$flags)
$clear = $foot.GetMethod('Clear',$flags)
$bins = $foot.GetMethod('ObserveBins',$flags)
$generation = $foot.GetProperty('Generation',$flags)
$rng = [Random]::new($Seed)
$zero = [double[]]::new(24)
$silent = [double[][]]::new(1)
$silent[0] = $zero

foreach ($shape in 'HalfSine','VariableTriangle','DurationStep') {
    $stream = [Activator]::CreateInstance($foot,$flags,$null,@($true),$null)
    $memory = $foot.GetMethod('Bursts',$flags).Invoke($stream,@(0))
    $timing = $memory.GetType().GetField('Timing',$flags).GetValue($memory)
    $last = $timing.GetType().GetProperty('Last',$flags)
    for ($i=0; $i -lt 384; $i++) {
        $duration = if ($shape -eq 'HalfSine') { 20 }
            elseif ($shape -eq 'VariableTriangle') { $rng.Next(9,43) }
            elseif ($i -lt 192) { 13 } else { 33 }
        $toe = $i % 4
        $quiet = 32 + $rng.Next(250)
        $width = $rng.Next(1,33)
        $peak = .19 + .68*$rng.NextDouble()
        $turn = .20 + .60*$rng.NextDouble()
        $null = $clear.Invoke($stream,$null)
        $null = $start.Invoke($stream,@(0.0,$zero))
        $id = $generation.GetValue($stream,$null)
        [long]$after = 0
        while ($quiet -gt 0) {
            $count = [Math]::Min(125,$quiet)
            if (!$bins.Invoke($stream,@($id,$after,$count,$silent))) { throw 'Quiet packet' }
            $after += $count
            $quiet -= $count
        }
        for ($t=0; $t -lt 128; $t+=$width) {
            $size = [Math]::Min($width,128-$t)
            $packet = [double[][]]::new($size)
            for ($j=0; $j -lt $size; $j++) {
                $part = ($t+$j+.5)/$duration
                $packet[$j] = $zero
                if ($part -ge 1) { continue }
                $value = if ($shape -eq 'HalfSine') { [Math]::Sin([Math]::PI*$part) }
                    else { [Math]::Min($part/$turn,(1-$part)/(1-$turn)) }
                $row = [double[]]::new(24)
                for ($d=0; $d -lt 3; $d++) { $row[3*$toe+$d] = $peak*$value }
                $packet[$j] = $row
            }
            if (!$bins.Invoke($stream,@($id,$after,1,$packet))) { throw 'Pressure packet' }
            $after += $size
        }
        if ($Details) {
            $p = $last.GetValue($timing,$null)
            $row = [ordered]@{Shape=$shape; Seed=$Seed; Position=$i+1; DurationMs=$duration; PacketMs=$width}
            foreach ($name in 'Loaded','Examples','Matching','Timed','ByLag','LagShare','Calibrated','Actual') {
                $row[$name] = if ($null -eq $p) { $null }
                    elseif ($name -in 'Timed','ByLag','LagShare','Calibrated' -and !$row.Examples) { $null }
                    else { $p.GetType().GetField($name,$flags).GetValue($p) }
            }
            [pscustomobject]$row
        }
    }
    if ($Details) { continue }
    $summary = [ordered]@{Shape=$shape}
    $fields = 'Completed','Compared','Matched','TimedMse','LagMse'
    if ($Calibrated) { $fields += 'EqualMse','CalibratedMse' }
    foreach ($name in $fields) {
        $summary[$name] = $timing.GetType().GetProperty($name,$flags).GetValue($timing,$null)
    }
    [pscustomobject]$summary
}
