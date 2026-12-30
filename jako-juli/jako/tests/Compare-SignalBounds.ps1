# Run on generated contact sequences in an isolated checks build.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,[switch]$Points,[switch]$AdditionalRates)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$fit = $tests.GetType('Tunek.ForecastCalibration',$true)
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$share = $fit.GetProperty('Share',$flags)
$learn = $fit.GetMethod('Learn',$flags)
$predict = $fit.GetMethod('Predict',$flags)
$usePoints = $Points -or $AdditionalRates
$options = @{ChecksFolder=$ChecksFolder; BoundedCost=$true}
if ($usePoints) {
    $source = Join-Path $PSScriptRoot 'Measure-PressurePoints.ps1'
    $options.AdditionalRates = $AdditionalRates
} else {
    $source = Join-Path $PSScriptRoot 'Measure-SupportEdge.ps1'
}
& $source @options | ForEach-Object {
    $r = $_
    $index = if ($usePoints) { $r.Sequence } else { $r.Position }
    if ($index -eq 1) {
        # Keep a separate boxed struct for each context. Reset for each sequence.
        $fits = [object[]]::new(4)
        for ($i=0; $i -lt 4; $i++) { $fits[$i] = [Activator]::CreateInstance($fit) }
    }
    if ($r.CostExamples -gt 0) {
        $key = if ($usePoints) { [int]$r.CostLoaded } else { [int]$r.Loaded }
        if ($r.MinSent -gt 0 -or $r.MinFourth -gt 0) { $key += 2 }
        $basic = [Math]::Max([double]$r.WithRelays,[double]$r.MinimumCost)
        $extra = [double]$r.WithBounds
        $weight = $share.GetValue($fits[$key],$null)
        $value = $predict.Invoke($fits[$key],@($basic,$extra))
        # Reveal the outcome only after making the estimate.
        $actual = if ($usePoints) { [double]$r.CostActual } else { [double]$r.Actual }
        [pscustomobject]@{
            Plan=$r.Plan; DelayMs=$r.DelayMs; Order=$r.Order; Cycle=$r.Cycle
            Sequence=$index; Context=$key; WithRelays=$r.WithRelays; MinimumOnly=$basic
            WithBounds=$extra; Share=$weight; Learned=$value; Actual=$actual
        }
        $null = $learn.Invoke($fits[$key],@($basic,$extra,$actual,3.0))
    }
}
