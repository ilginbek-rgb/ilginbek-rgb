# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
# Synthetic oxidation rates and explicit comparative yields. No dietary advice.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('WaterSourceRows', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include MetabolicWaterChecks.cs in the test build.' }
$table = Import-Csv -LiteralPath (Join-Path $PSScriptRoot '../body-evidence.csv')
function Read-WaterYield([string]$substrate) {
    $rows = @($table | Where-Object {
        $_.quantity -eq 'metabolic_water_yield' -and $_.condition -eq $substrate -and
        $_.species -eq 'Pezoporus occidentalis' -and $_.source -eq 'https://doi.org/10.1186/s40665-016-0027-y'
    })
    if ($rows.Count -ne 1 -or $rows[0].unit -ne 'g/g' -or
        $rows[0].basis -ne 'oxidised substrate' -or $rows[0].statistic -ne 'model assumption') {
        throw 'Missing or incompatible model yield'
    }
    return [double]::Parse($rows[0].value, [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture)
}
$protein = Read-WaterYield 'protein'
$lipid = Read-WaterYield 'lipid'
$carb = Read-WaterYield 'carbohydrate'
$i = 0
foreach ($row in $probe.Invoke($null, @($protein,$lipid,$carb))) {
    [pscustomobject]@{
        Example = @('By source','No drinking','Unknown drinking','Unknown lipid yield','Total only')[$i]
        DrinkingMgPerKg = $row[0]
        FoodWaterMgPerKg = $row[1]
        MetabolicWaterMgPerKg = $row[2]
        WaterInMgPerKg = $row[3]
        WaterChangeMgPerKg = $row[4]
        MetabolicJPerKg = $row[5]
        StoredJPerKg = $row[6]
        EvaporativeJPerKg = $row[7]
    }
    $i++
}
