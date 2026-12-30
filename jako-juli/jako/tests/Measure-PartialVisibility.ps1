# Selection of synthetic evidence in a test assembly. No devices or saved data.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$fit = $tests.GetType('Tunek.SightForecast+ReturnBlend', $true)
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$start = $fit.GetMethod('Begin',$flags)
$add = $fit.GetMethod('ObserveTarget',$flags)
$end = $fit.GetMethod('Complete',$flags)
$full = $fit.GetProperty('FullOnlyError',$flags)
$more = $fit.GetProperty('WithPartialError',$flags)
$scored = $fit.GetProperty('Rechecked',$flags)
$updates = $fit.GetProperty('PartialUpdates',$flags)

function New-BalancedOrder([long]$seed) {
    $values = [bool[]]::new(128)
    for ($i=0; $i -lt 64; $i++) { $values[$i] = $true }
    for ($i=127; $i -gt 0; $i--) {
        $seed = ($seed * 48271L) % 2147483647L
        $j = [int]($seed % ($i+1))
        $values[$i],$values[$j] = $values[$j],$values[$i]
    }
    return ,$values
}
foreach ($run in 1..32) {
    $later = New-BalancedOrder (11311 + $run)
    $keep = New-BalancedOrder (53117 + $run)
    $reference = $null
    foreach ($pattern in 'Balanced','AlignedOnly','ContraryOnly') {
        $model = [Activator]::CreateInstance($fit,$true)
        for ($i=0; $i -lt 128; $i++) {
            # One aligned and one contrary result exist. Resolve only one.
            # The second object stays uncertain on both partial returns.
            $accept = if ($pattern -eq 'Balanced') { $keep[$i] } else { $pattern -eq 'AlignedOnly' }
            foreach ($value in $true,$false) {
                $known = if ($value -eq $accept) { $value } else { $null }
                [void]$start.Invoke($model,@(-1))
                [void]$add.Invoke($model,@(41,1.0,1.0,0.5,0.5,$known))
                [void]$add.Invoke($model,@(42,0.0,0.0,0.5,0.5,$null))
                [void]$end.Invoke($model,@())
            }
            # The complete returns are identical in all three conditions.
            [void]$start.Invoke($model,@(-1))
            [void]$add.Invoke($model,@(41,1.0,1.0,0.5,0.5,$later[$i]))
            [void]$add.Invoke($model,@(42,0.0,0.0,0.5,0.5,(!$later[$i])))
            [void]$end.Invoke($model,@())
        }
        $a = $full.GetValue($model)
        $b = $more.GetValue($model)
        if ($null -eq $reference) { $reference = $a }
        if ($a -ne $reference -or $scored.GetValue($model) -ne 128 -or $updates.GetValue($model) -ne 128) {
            throw 'Mismatched complete returns or evidence counts'
        }
        [pscustomobject]@{
            Run = $run
            Visibility = $pattern
            FullOnlyError = $a
            WithPartialError = $b
            Difference = $b - $a
        }
    }
}