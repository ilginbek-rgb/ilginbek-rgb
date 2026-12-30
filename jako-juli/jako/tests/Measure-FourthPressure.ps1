# Synthetic loads only. Use an isolated test build.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$pads = $tests.GetType('Tunek.PlantarAfferents', $true)
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$observe = $pads.GetMethod('Observe', $flags)
$range = $pads.GetMethod('FourthStep', $flags)
$foot = $pads.GetMethod('RisingFoot', $flags)
$required = $range.ReturnType.GetGenericArguments()[0].GetField('RequiredRising', $flags)
$possible = $range.ReturnType.GetGenericArguments()[0].GetField('PossibleRising', $flags)
$count = $foot.ReturnType.GetField('RelayPulses', $flags)
$size = $pads.GetField('Pads', [Reflection.BindingFlags]'Static,NonPublic').GetRawConstantValue()
foreach ($i in 0..1000) {
    $stream = [Activator]::CreateInstance($pads, $true)
    $load = [double[]]::new($size)
    [void]$observe.Invoke($stream, @(0.0, $load))
    $load[0] = $load[1] = 0.4
    foreach ($t in 1..17) { [void]$observe.Invoke($stream, @((0.001 * $t), $load)) }

    # Save the range before providing the only value that varies.
    $before = $range.Invoke($stream, @(0))
    $load[0] = $load[1] = $i / 1000.0
    [void]$observe.Invoke($stream, @(0.018, $load))
    $load[0] = $load[1] = 0.0
    foreach ($t in 19..125) { [void]$observe.Invoke($stream, @((0.001 * $t), $load)) }

    $first = $null
    foreach ($t in 1..125) {
        $reading = $foot.Invoke($stream, @([long]$t, 0))
        if ($count.GetValue($reading) -gt 0) {
            $first = $t
            break
        }
    }
    [pscustomobject]@{
        LoadAt18 = $i / 1000.0
        RequiredAt21 = $required.GetValue($before)
        PossibleAt21 = $possible.GetValue($before)
        FirstMs = $first
    }
}
