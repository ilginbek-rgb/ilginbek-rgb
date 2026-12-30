# Selection of synthetic evidence in a test assembly. No devices or saved data.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,[switch]$Reliability,[switch]$CommonReturns,[switch]$CompleteReturns,[switch]$ContrastClock,[switch]$CombinedClock,[switch]$Effect,[switch]$Calibrated,
    [ValidateRange(0,1000000)][int]$Offset=0)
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
if (@($CommonReturns,$CompleteReturns,$Reliability | Where-Object { $_ }).Count -gt 1) {
    throw 'Choose one comparison.'
}
$second = $CommonReturns -or $CompleteReturns
if ($Calibrated -and !$CombinedClock) { throw 'Calibrated requires CombinedClock.' }
if ($Effect -and !$CombinedClock) { throw 'Effect requires CombinedClock.' }
if ($ContrastClock -and $CombinedClock) { throw 'Choose one clock.' }
if (($ContrastClock -or $CombinedClock) -and !$second) { throw 'Choose CommonReturns or CompleteReturns with a clock.' }
if ($second) {
    $observed = $fit.GetProperty('LastCoherentLoss',$flags)
    $extra = $fit.GetProperty('LastWithPartialLoss',$flags)
    $lossName = if ($ContrastClock) { 'LastContrastLoss' } else { 'LastCheckedLoss' }
    $shareName = if ($ContrastClock) { 'ContrastShare' } else { 'EvidenceShare' }
    if ($CombinedClock) {
        $lossName = 'LastCombinedLoss'
        $shareName = 'CombinedShare'
        $fraction = $fit.GetMethod('ContrastFraction',$flags)
        if ($Calibrated) {
            $trust = $fit.GetMethod('PartialShare',$flags)
            $adjusted = $fit.GetProperty('LastCalibratedLoss',$flags)
            $total = $fit.GetProperty('CalibratedError',$flags)
        }
        if ($Effect) {
            $lower = $fit.GetProperty('LowerCombined',$flags)
            $higher = $fit.GetProperty('HigherCombined',$flags)
            $tied = $fit.GetProperty('TiedCombined',$flags)
            $average = $fit.GetProperty('CombinedError',$flags)
        }
    }
    $checked = $fit.GetProperty($lossName,$flags)
    $weight = $fit.GetMethod($shareName,$flags)
}
if ($Reliability) {
    $half = $fit.GetProperty('HalfError',$flags)
    $learned = $fit.GetProperty('CheckedError',$flags)
    $contrasts = $fit.GetProperty('PartialContrasts',$flags)
    $weight = $fit.GetMethod('EvidenceShare',$flags)
}
foreach ($run in ($Offset+1)..($Offset+32)) {
    $later = New-BalancedOrder (11311 + $run)
    $keep = New-BalancedOrder (53117 + $run)
    if ($second) {
        # The second block is identical for the three histories in a run.
        $later += New-BalancedOrder (73181 + $run)
        $keep += New-BalancedOrder (93739 + $run)
    }
    $reference = $null
    foreach ($pattern in 'Balanced','AlignedOnly','ContraryOnly') {
        $model = [Activator]::CreateInstance($fit,$true)
        for ($i=0; $i -lt $later.Length; $i++) {
            # One aligned and one contrary result exist. Resolve only one.
            # The second object stays uncertain on both partial returns.
            $accept = if ($i -ge 128 -or $pattern -eq 'Balanced') { $keep[$i] } else { $pattern -eq 'AlignedOnly' }
            # Keep the same number of windows in both replays. In the
            # control neither partial window resolves either detector.
            if ($CompleteReturns -and $i -ge 128) { $accept = $null }
            foreach ($value in $true,$false) {
                $known = if ($null -ne $accept -and $value -eq $accept) { $value } else { $null }
                [void]$start.Invoke($model,@(-1))
                [void]$add.Invoke($model,@(41,1.0,1.0,0.5,0.5,$known))
                [void]$add.Invoke($model,@(42,0.0,0.0,0.5,0.5,$null))
                [void]$end.Invoke($model,@())
            }
            if ($i -ge 128) {
                $prior = $weight.Invoke($model,@(-1,41))
                if ($Calibrated) { $before = $trust.Invoke($model,@(-1,41)) }
                if ($CombinedClock) { $mix = $fraction.Invoke($model,@(-1,41)) }
            }
            # The complete returns are identical in all three conditions.
            [void]$start.Invoke($model,@(-1))
            [void]$add.Invoke($model,@(41,1.0,1.0,0.5,0.5,$later[$i]))
            [void]$add.Invoke($model,@(42,0.0,0.0,0.5,0.5,(!$later[$i])))
            [void]$end.Invoke($model,@())
            if ($i -ge 128) {
                $row = [ordered]@{
                    Run = $run
                    FirstBlock = $pattern
                    ReturnNumber = $i - 127
                    PartialAligned = $accept
                    CompleteAligned = $later[$i]
                    PriorShare = $prior
                    FullOnlyLoss = $observed.GetValue($model)
                    WithPartialLoss = $extra.GetValue($model)
                    CheckedLoss = $checked.GetValue($model)
                    NextShare = $weight.Invoke($model,@(-1,41))
                }
                if ($CombinedClock) {
                    $row.PriorContrastFraction = $mix
                    $row.NextContrastFraction = $fraction.Invoke($model,@(-1,41))
                }
                if ($Calibrated) {
                    $row.PriorTrust = $before
                    $row.NextTrust = $trust.Invoke($model,@(-1,41))
                    $row.CalibratedLoss = $adjusted.GetValue($model)
                    $row.CalibratedMean = $total.GetValue($model)
                }
                if ($Effect) {
                    # Session totals include the first block.
                    $row.Lower = $lower.GetValue($model)
                    $row.Higher = $higher.GetValue($model)
                    $row.Tied = $tied.GetValue($model)
                    $row.CumulativeError = $average.GetValue($model)
                }
                [pscustomobject]$row
            }
        }
        $a = $full.GetValue($model)
        $b = $more.GetValue($model)
        if ($null -eq $reference) { $reference = $a }
        $expectedUpdates = if ($CompleteReturns) { 128 } else { $later.Length }
        if ($a -ne $reference -or $scored.GetValue($model) -ne $later.Length -or $updates.GetValue($model) -ne $expectedUpdates) {
            throw 'Mismatched complete returns or evidence counts'
        }
        if ($second) { continue }
        $summary = [ordered]@{
            Run = $run
            Visibility = $pattern
            FullOnlyError = $a
            WithPartialError = $b
            Difference = $b - $a
        }
        if ($Reliability) {
            $summary.HalfError = $half.GetValue($model)
            $summary.CheckedError = $learned.GetValue($model)
            $summary.PartialContrasts = $contrasts.GetValue($model)
            $summary.NextShare = $weight.Invoke($model,@(-1,41))
        }
        [pscustomobject]$summary
    }
}