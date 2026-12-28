# Offline sensitivity analysis for Windows PowerShell 5.1 after build.ps1.
# No entry point runs. Only the aggregate calibration reads synthetic values.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path $root 'Tunek.exe'))
$type = $assembly.GetType('Tunek.ContextTransfer', $true)
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$predict = $type.GetMethod('Forecast', $flags)
$learn = $type.GetMethod('Observe', $flags)

# Hold the existing forecast fixed. Alternate presentation order and enumerate
# all twelve-pair outcomes exactly, then weight each path by its probability.
$raw = 0.8
$length = 12
$loss = [double[]]::new($length + 1)
$counts = [int[]]::new($length + 1)
for ($path = 0; $path -lt (1 -shl $length); $path++) {
    $fit = [Activator]::CreateInstance($type)
    $hits = 0
    $sum = 0.0
    for ($step = 0; $step -lt $length; $step++) {
        $first = $step % 2 -eq 0
        $value = $predict.Invoke($fit, @($first, $raw))
        if (($null -eq $value) -ne ($step -lt 6)) { throw 'Unexpected evidence boundary' }
        $outcome = ($path -shr $step) -band 1
        if ($null -ne $value) {
            if (-not ($value -ge 0 -and $value -le $raw)) { throw 'Invalid attenuation' }
            $sum += ($value - $outcome) * ($value - $outcome)
        }
        $learn.Invoke($fit, @($first, $raw, [bool]$outcome, $false))
        $hits += $outcome
    }
    $counts[$hits]++
    $loss[$hits] += $sum / ($length - 6)
}
foreach ($p in 0.0, 0.25, 0.50, 0.75, 1.0) {
    $mass = 0.0
    $errorSum = 0.0
    for ($i = 0; $i -le $length; $i++) {
        $weight = [Math]::Pow($p, $i) * [Math]::Pow(1 - $p, $length - $i)
        $mass += $counts[$i] * $weight
        $errorSum += $loss[$i] * $weight
    }
    if ([Math]::Abs($mass - 1) -gt 1e-10) { throw 'Probability mass lost' }
    [pscustomobject]@{
        CueProbability = $p
        FixedMSE = [Math]::Round($p * (1 - $raw) * (1 - $raw) + (1 - $p) * $raw * $raw, 5)
        AdaptedMSE = [Math]::Round($errorSum, 5)
    }
}
