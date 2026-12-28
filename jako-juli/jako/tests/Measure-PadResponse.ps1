# Windows PowerShell 5.1. Compare each build in a separate process.
# Reproduce the one-pad example from PadStepChecks without launching Jako.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$type = $tests.GetType('Tunek.LandingUpdate', $true)
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$predict = $type.GetMethod('Predict', $flags)
$learn = $type.GetMethod('Learn', $flags)
$first = [double[]](@(0.5) * 24)
$actual = $first.Clone()
$cue = [double[]]::new(4)
$weights = [double[]]::new(12)
$candidate = [double[]]::new(12)
foreach ($sustained in $false,$true) {
    $fit = [Activator]::CreateInstance($type)
    for ($i=1; $i -le 257; $i++) {
        $cue[0] = if ($i % 2) { 0.2 } else { -0.2 }
        $slope = if ($i -eq 129 -or ($i -gt 129 -and $sustained)) { -0.8 } else { 0.8 }
        $actual[12] = 0.5 + $slope * $cue[0]
        $null = $predict.Invoke($fit, @($cue,$first,12,$candidate,$weights))
        $null = $learn.Invoke($fit, @($cue,$first,12,$candidate,$actual))
        if ($i -ge 128) {
            [pscustomobject]@{
                Sustained = $sustained
                Contacts = $i - 128
                Slope = $slope
                Link = $fit.Links[0]
            }
        }
    }
}
