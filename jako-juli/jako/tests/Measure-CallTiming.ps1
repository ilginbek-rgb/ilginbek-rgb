# Windows PowerShell 5.1. Run each build in a fresh process. Only generated
# frequency sweeps in memory are used. No player, sensor or app entry point.
param([string]$BuildFolder = (Split-Path -Parent $PSScriptRoot), [string]$CompareFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $BuildFolder 'Tunek.exe')
$assembly = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$ear = $assembly.GetType('Tunek.Acoustics', $true)
$call = $assembly.GetType('Tunek.PeerCall', $true)
$describe = $call.GetMethod('Describe', [Reflection.BindingFlags]'Static,NonPublic')
$distance = $call.GetMethod('Distance', [Reflection.BindingFlags]'Instance,NonPublic')
$trace = [Activator]::CreateInstance($call)
$rate = $ear::Rate

if ($CompareFolder) {
    # Two local builds may have the same assembly name. Keep their types separate.
    $otherFile = Resolve-Path -LiteralPath (Join-Path $CompareFolder 'Tunek.exe')
    $other = [Reflection.Assembly]::LoadFile($otherFile.ProviderPath)
    $otherEar = $other.GetType('Tunek.Acoustics', $true)
    $otherCall = $other.GetType('Tunek.PeerCall', $true)
    $otherDescribe = $otherCall.GetMethod('Describe', [Reflection.BindingFlags]'Static,NonPublic')
    if ($otherEar::Rate -ne $rate) { throw 'Incompatible sampling rates.' }
}

function Get-CallShape([int16[]]$samples, $encoder = $ear, $reader = $describe) {
    $features = $encoder::Encode($samples)
    $shape = $reader.Invoke($null, @($samples, $features))
    if ($null -eq $shape) { throw 'Synthetic sweep outside the accepted range.' }
    return ,$shape
}

function Get-CallDifference([byte[]]$a, [byte[]]$b) {
    $trace.Shape = $a
    return $distance.Invoke($trace, (, $b))
}

# Each interval is 10 ms. Use a linear or quadratic frequency trajectory
# and a 5 ms taper at both ends. Reverse the samples for the falling sweep.
foreach ($range in @(@(800,2000), @(1100,3200), @(1800,4600))) {
    foreach ($power in 1,2) {
        $priorUp = $priorDown = $null
        for ($frames = 18; $frames -le 60; $frames++) {
            $count = [int]($frames * $rate / 100)
            $samples = [int16[]]::new($count)
            for ($i = 0; $i -lt $count; $i++) {
                $t = $i / ($count - 1.0)
                $taper = [Math]::Min(1.0, [Math]::Min($i, ($count-1-$i)) / (0.005*$rate))
                $mean = $range[0] + ($range[1]-$range[0]) * [Math]::Pow($t, $power) / ($power + 1)
                $samples[$i] = [int16](9000 * $taper * [Math]::Sin(2 * [Math]::PI * $i * $mean / $rate))
            }
            $up = Get-CallShape $samples
            if ($CompareFolder) { $otherUp = Get-CallShape $samples $otherEar $otherDescribe }
            [Array]::Reverse($samples)
            $down = Get-CallShape $samples
            if ($CompareFolder) {
                $otherDown = Get-CallShape $samples $otherEar $otherDescribe
                [pscustomobject]@{
                    StartHz = $range[0]
                    EndHz = $range[1]
                    Power = $power
                    DurationMs = 10*$frames
                    RisingBuildGap = Get-CallDifference $up $otherUp
                    FallingBuildGap = Get-CallDifference $down $otherDown
                }
                continue
            }
            if ($null -ne $priorUp) {
                [pscustomobject]@{
                    StartHz = $range[0]
                    EndHz = $range[1]
                    Power = $power
                    DurationMs = 10*$frames
                    RisingGap = Get-CallDifference $priorUp $up
                    FallingGap = Get-CallDifference $priorDown $down
                    OppositeGap = Get-CallDifference $up $down
                }
            }
            $priorUp = $up
            $priorDown = $down
        }
    }
}
