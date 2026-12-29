# Compare two ways of estimating evaporative loss using the public table.
# All intervals here are comparison windows. No living or simulated bird input.
param(
    [Parameter(Mandatory=$true)][string]$ChecksFolder,
    [double]$LatentJPerMg = 2.4
)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('RouteExample', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include EvaporationChecks.cs in the test build.' }
$table = Import-Csv -LiteralPath (Join-Path $PSScriptRoot '../body-evidence.csv')

function Read-RouteValue($records, $quantity) {
    $rows = @($records | Where-Object { $_.quantity -eq $quantity })
    if ($rows.Count -ne 1) { throw "Expected one rate for $quantity" }
    $r = $rows[0]
    if ($quantity -eq 'cutaneous_fraction') {
        if ($r.unit -ne 'percent' -or $r.basis -ne 'total evaporation' -or $r.statistic -ne 'model estimate') {
            throw 'Unexpected basis for the modelled percentage'
        }
    } elseif ($quantity -eq 'oxygen_consumption') {
        if ($r.unit -cne 'mL/(g h)' -or $r.basis -ne 'body mass' -or $r.statistic -ne 'mean') {
            throw 'Unexpected oxygen units or statistic'
        }
    } elseif ($r.unit -ne 'mg/(g h)' -or $r.basis -ne 'body mass' -or $r.statistic -ne 'mean') {
        throw 'Unexpected rate units or statistic'
    }
    $value = [double]::Parse($r.value, [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture)
    if ($value -lt 0 -or [double]::IsInfinity($value) -or [double]::IsNaN($value)) { throw 'Invalid measurement' }
    return $value
}

function Measure-RoutePair($species, $source, $condition, [double]$seconds, [bool]$estimated) {
    $records = @($table | Where-Object {
        $_.species -eq $species -and $_.condition -eq $condition -and $_.source -eq $source -and
        $_.source_scope -eq 'methods_and_results'
    })
    $total = Read-RouteValue $records 'evaporative_water_loss'
    $oxygen = $null
    $ratio = $null
    if ($estimated) {
        $oxygen = Read-RouteValue $records 'oxygen_consumption'
        if ($oxygen -le 0) { throw 'Positive mean oxygen consumption required' }
        $ratio = $total / $oxygen
    }
    if ($estimated) {
        $fraction = (Read-RouteValue $records 'cutaneous_fraction') / 100
        if ($fraction -gt 1) { throw 'Invalid percentage' }
        $skin = $total * $fraction
        $breath = $total - $skin
        $basis = 'modelled share'
    } else {
        $skin = Read-RouteValue $records 'cutaneous_evaporation'
        $breath = Read-RouteValue $records 'respiratory_evaporation'
        $basis = 'corrected compartments'
    }
    $m = $probe.Invoke($null, @($seconds, $skin, $breath, $LatentJPerMg))
    [pscustomobject]@{
        Species = $species; Condition = $condition; Basis = $basis; Seconds = $seconds
        SkinMgPerKg = $m[0]; RespiratoryMgPerKg = $m[1]; EvaporatedMgPerKg = $m[2]
        PublishedRateMgPerGramHour = $total; LatentJPerMg = $LatentJPerMg
        OxygenMlPerGramHour = $oxygen; RatioOfMeansMgPerMl = $ratio
        EvaporativeJPerKg = $m[3]; StoredJPerKg = $m[4]; WaterChangeMgPerKg = $m[5]
    }
}

foreach ($temp in 20,30) {
    Measure-RoutePair 'Melopsittacus undulatus' 'https://doi.org/10.1098/rspb.2017.1478' `
        "overnight rest at $temp C pooled humidities" 1200 $true
}
foreach ($group in 'cool','heat') {
    Measure-RoutePair 'Zenaida asiatica mearnsii' 'https://doi.org/10.1242/jeb.00757' `
        "$group-acclimated at 45 C nominal (45.9 C mean)" 3600 $false
}
