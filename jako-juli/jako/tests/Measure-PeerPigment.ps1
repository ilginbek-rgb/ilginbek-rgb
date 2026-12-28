# Windows PowerShell 5.1. Use the directory printed by build.ps1 -Test.
# Only the synthetic stripe fixture runs. No application entry point runs.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$runner = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($runner.ProviderPath)
$static = [Reflection.BindingFlags]'Static,NonPublic'
$fields = [Reflection.BindingFlags]'Instance,NonPublic'
$render = $tests.GetType('Tunek.Checks', $true).GetMethod('StripeSight', $static)
$frame = $tests.GetType('Tunek.SpatialFrame', $true)
$evidence = $tests.GetType('Tunek.EyeEvidence', $true)
$read = $evidence.GetMethod('Read', $static)
$birds = $evidence.GetField('Birds', $fields)
$fractions = $frame.GetField('LidFractions', $fields)
$surface = $tests.GetType('Tunek.ParrotSight', $true).GetField('Surface', $fields)
$pigments = $tests.GetType('Tunek.RetinalMotion', $true).GetField('Pigments', $fields)
$equal = [Collections.StructuralComparisons]::StructuralEqualityComparer
$stamp = [DateTime]::new(2026,1,1,0,0,0,[DateTimeKind]::Utc)

function Get-StripeGrid($sample) {
    $observations = $birds.GetValue($read.Invoke($null, @($sample)))
    if ($observations.Count -ne 1) { throw 'Expected one visible pattern.' }
    $grid = $pigments.GetValue($surface.GetValue($observations[0]))
    if ($grid.Length -ne 216 -or $grid -contains 0) { throw 'Incomplete view.' }
    return ,$grid
}

# One mismatch anywhere counts as one changed view. Use the very same
# dimmed frame twice, dropping only the sublevels on the second read.
foreach ($red in 0,28,29) {
    foreach ($closure in 0.02,0.37,0.50,0.55) {
        $rounded = 0
        $precise = 0
        for ($i = 0; $i -lt 64; $i++) {
            $step = if ($red -eq 0) { 64 } else { 50 }
            [int[]]$stripes = foreach ($j in 0..3) {
                ($i + $step * $j) * 0x010101 + $red * 0x010000
            }
            $clear = $render.Invoke($null, @($stamp, 0.0, $stripes, $null))
            $dim = $render.Invoke($null, @($stamp, $closure, $stripes, $null))
            $reference = Get-StripeGrid $clear
            if ($null -eq $fractions.GetValue($dim)) { throw 'Missing 3D measurement.' }
            if (!$equal.Equals($reference, (Get-StripeGrid $dim))) { $precise++ }
            $fractions.SetValue($dim, $null)
            if (!$equal.Equals($reference, (Get-StripeGrid $dim))) { $rounded++ }
        }
        [pscustomobject]@{
            RedOffset = $red
            Closure = $closure
            Views = 64
            RoundedChanges = $rounded
            PreciseChanges = $precise
        }
    }
}
