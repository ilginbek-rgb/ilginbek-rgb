# Build first. Windows PowerShell 5.1. Reads no habitat or save files.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path $root 'Tunek.exe'))
$sample = $assembly.CreateInstance('Tunek.Bird')
$sample.Id = 'public-synthetic-example-01'
$sample.Sex = 'Male'
$midpoint = $sample.Traits.MaturityMidYears
$function = $assembly.GetType('Tunek.ReproductiveState',$true).GetMethod('Maturation',[Reflection.BindingFlags]'Static,NonPublic')
$last = -1.0
foreach ($i in 0..120) {
    $relative = ($i - 60) / 80.0
    $age = $midpoint + $relative
    $sample.Time = ($age - 1) * 365.25 * 86400
    $value = $function.Invoke($null, @($sample))
    $x = [Math]::Max(0.0, [Math]::Min(1.0, $relative+0.5))
    $reference = 3*$x*$x - 2*$x*$x*$x
    if ([Math]::Abs($value - $reference) -gt 1e-10 -or $value -lt $last) { throw "Unexpected value at $relative" }
    $last = $value
    [PSCustomObject]@{
        SimulatedYears = [Math]::Round($age,6)
        YearsFromMidpoint = $relative
        Maturation = [Math]::Round($value,8)
    }
}
