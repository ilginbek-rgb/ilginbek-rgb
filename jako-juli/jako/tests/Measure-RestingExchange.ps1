# Whole-bird group means. Each row is a separate comparison window.
param(
    [Parameter(Mandatory=$true)][string]$ChecksFolder,
    [double]$Seconds = 60
)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('ExchangeRow', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include RestingExchangeChecks.cs in the test build.' }
$table = Import-Csv -LiteralPath (Join-Path $PSScriptRoot '../body-evidence.csv')

function Read-WholePower($records, $quantity) {
    $rows = @($records | Where-Object { $_.quantity -eq $quantity })
    if ($rows.Count -ne 1) { throw "Expected a unique $quantity measurement" }
    $r = $rows[0]
    if ($r.unit -ne 'W' -or $r.basis -ne 'whole bird' -or $r.statistic -ne 'mean') { throw 'Unexpected basis' }
    return [double]::Parse($r.value, [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture)
}

# Conversion from the paper's methods. Do not divide by a population mass.
$latent = 2.406
foreach ($species in 'Psephotellus varius','Eolophus roseicapilla') {
    foreach ($phase in 'before','after') {
        $condition = "$phase panting onset at stable air temperature"
        $data = @($table | Where-Object {
            $_.source -eq 'https://doi.org/10.1242/jeb.168930' -and $_.condition -eq $condition -and
            $_.location -eq 'Table 2 footnote c' -and $_.species -eq $species -and
            $_.quantity -in 'resting_metabolic_power','evaporative_heat_loss'
        })
        if ($data.Count -ne 2 -or $data[0].animals_in_result -ne $data[1].animals_in_result) {
            throw 'Mismatched groups'
        }
        $m = Read-WholePower $data 'resting_metabolic_power'
        $e = Read-WholePower $data 'evaporative_heat_loss'
        $r = $probe.Invoke($null, @($Seconds, $m, $e, $latent))
        [pscustomobject]@{
            Species = $species; Phase = $phase; Birds = [int]$data[0].animals_in_result; Seconds = $Seconds
            RestingW = $m; EvaporativeW = $e; LatentJPerMg = $latent
            MetabolicJ = $r[0]; EvaporativeJ = $r[1]; EvaporatedMg = $r[2]; RatioOfMeans = $r[3]
        }
    }
}
