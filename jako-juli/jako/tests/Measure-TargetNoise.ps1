# Windows PowerShell 5.1. Replay directly into the estimator of a
# separate public test build. No camera, microphone, bird or files used as input.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,
    [switch]$SignedTarget, [switch]$CoherentTarget, [ValidateRange(0,2147483447)][int]$FirstSeed = 177000)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$type = $tests.GetType('Tunek.SightForecast+ReturnBlend', $true)
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$start = $type.GetMethod('Begin',$flags)
$observe = $type.GetMethod('ObserveTarget',$flags)
$finish = $type.GetMethod('Complete',$flags)
$first = [object[]]@(41,0.75,0.75,0.5,0.5,$false)
$second = [object[]]@(42,0.75,0.75,0.5,0.5,$false)
foreach ($pattern in 'Stable','Random','BothChange','OnlyBRandom') {
    for ($seed = $FirstSeed; $seed -lt ($FirstSeed + 200); $seed++) {
        $fit = [Activator]::CreateInstance($type,$true)
        $rng = [Random]::new($seed)
        $normal = $true
        for ($step = 0; $step -lt 256; $step++) {
            # Same draws in every condition. A reversal can last many windows.
            $isA = $rng.Next(2) -eq 0
            if ($rng.NextDouble() -lt 0.12) { $normal = !$normal }
            $coin = $rng.NextDouble() -lt 0.5
            $left = switch ($pattern) {
                Stable { $isA }
                Random { $coin }
                BothChange { $isA -eq $normal }
                OnlyBRandom { $isA -or $coin }
            }
            if ($rng.NextDouble() -lt 0.08) { $left = !$left }
            $first[5] = [bool]$left
            $second[5] = !$left
            if ($rng.NextDouble() -lt 0.15) { $second[5] = $null }
            $cue = if ($isA) { -1 } else { -2 }
            $null = $start.Invoke($fit, [object[]]@($cue))
            $null = $observe.Invoke($fit, $first)
            $null = $observe.Invoke($fit, $second)
            $null = $finish.Invoke($fit, $null)
        }
        $result = [ordered]@{
            Pattern = $pattern
            Seed = $seed
            Complete = $type.GetProperty('TargetWindows',$flags).GetValue($fit)
            SharedError = $type.GetProperty('SharedError',$flags).GetValue($fit)
            TargetError = $type.GetProperty('TargetError',$flags).GetValue($fit)
            AdaptiveError = $type.GetProperty('AdaptiveError',$flags).GetValue($fit)
        }
        if ($CoherentTarget) {
            $result.CoherentError = $type.GetProperty('CoherentError',$flags).GetValue($fit)
        }
        if ($SignedTarget -or $CoherentTarget) {
            $result.SignedError = $type.GetProperty('SignedError',$flags).GetValue($fit)
            $result.OpposingWindows = $type.GetProperty('OpposingWindows',$flags).GetValue($fit)
        }
        [pscustomobject]$result
    }
}
