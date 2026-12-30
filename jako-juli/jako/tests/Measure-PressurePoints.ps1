# Synthetic point samples only, using the default tissue path in an isolated build.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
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
foreach ($spacing in 1,4,8,16) {
    $stream = [Activator]::CreateInstance($foot,$true)
    $state = $memory.Invoke($stream,@(0))
    $last = $state.GetType().GetProperty('Last',$flags)
    for ($i=0; $i -lt 384; $i++) {
        $duration = 9 + (($i * 13) % 34)
        $peak = .2 + (($i * 17) % 65) * .01
        $turn = .2 + (($i * 19) % 61) * .01
        $offset = 32 + (($i * 23) % 32) + .375
        $null = $clear.Invoke($stream,$null)
        $null = $start.Invoke($stream,@(0.0,$zero))
        $inputRow = [double[]]::new(24)
        for ($t=$spacing; $t -le 160; $t+=$spacing) {
            $part = ($t-$offset)/$duration
            $value = if ($part -gt 0 -and $part -lt 1) {
                $peak*[Math]::Min($part/$turn,(1-$part)/(1-$turn))
            } else { 0.0 }
            $inputRow[0]=$inputRow[1]=$inputRow[2]=$value
            $null = $start.Invoke($stream,@(($t*.001),$inputRow))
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
        [pscustomobject]$row
    }
}
