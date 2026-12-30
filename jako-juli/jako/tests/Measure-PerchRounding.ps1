# Synthetic input to Electron's Point converter, before display scaling.
# No Electron instance, device data, live habitat or installed app needed.
# Use integers in sixteenths of a DIP until the input conversion.
$ErrorActionPreference = 'Stop'
foreach ($side in -1, 1) {
    foreach ($peak in -1, 1) {
        for ($offset = 0; $offset -lt 16; $offset++) {
            $previous = $null
            $previousRounded = $null
            $hidden = 0
            $net = 0
            for ($i = 0; $i -le 8; $i++) {
                $x = $side * (600 + ($offset + $peak * $i * (8 - $i)) / 16.0)
                $rounded = [Math]::Round($x, [MidpointRounding]::AwayFromZero)
                if ($i -gt 0) {
                    $step = $x - $previous
                    $integerStep = $rounded - $previousRounded
                    $net += $integerStep
                    if ($integerStep -eq 0) { $hidden++ }
                    if ($step -eq 0 -or [Math]::Abs($integerStep) -gt 1 -or $step * $integerStep -lt 0) {
                        throw 'Unexpected step in the synthetic sweep.'
                    }
                    [pscustomobject]@{
                        DirectionX = $side
                        PeakAlongDip = $peak
                        OffsetSixteenths = $offset
                        EndMs = 1500 + 25 * $i
                        InputDip = $x
                        IntegerDip = $rounded
                        InputDeltaDip = $step
                        IntegerDeltaDip = $integerStep
                        InputMeanDipPerSec = 40 * $step
                        IntegerMeanDipPerSec = 40 * $integerStep
                    }
                }
                $previous = $x
                $previousRounded = $rounded
            }
            if ($net -ne 0 -or $hidden -ne 6) { throw 'Unexpected round trip.' }
        }
    }
}
