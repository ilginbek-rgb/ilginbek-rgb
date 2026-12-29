# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
# Synthetic fluxes. The conversion assumptions come from one study.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('OxygenRows', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include MetabolicWaterChecks.cs in the test build.' }
$table = Import-Csv -LiteralPath (Join-Path $PSScriptRoot '../body-evidence.csv')
function Read-OxygenFactor([string]$name,[string]$unit,[string]$basis) {
    $rows = @($table | Where-Object {
        $_.quantity -eq $name -and $_.source -eq 'https://doi.org/10.2307/1370011' -and $_.species -eq 'Dune Lark'
    })
    if ($rows.Count -ne 1 -or $rows[0].basis -ne $basis -or $rows[0].unit -cne $unit -or
        $rows[0].statistic -ne 'model assumption') { throw "Incompatible coefficient for $name" }
    return [double]::Parse($rows[0].value, [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture)
}
$energy = Read-OxygenFactor 'oxygen_energy' 'J/mL' 'oxygen'
$water = Read-OxygenFactor 'oxygen_water' 'mg/mL' 'oxygen'
$latent = Read-OxygenFactor 'evaporative_heat' 'J/mg' 'water'
$i = 0
foreach ($row in $probe.Invoke($null, @($energy,$water,$latent))) {
    [pscustomobject]@{
        Example = @('Reference','Half oxygen','Unknown oxygen','Unknown energy factor','Unknown water yield','Unknown evaporation','Two intervals')[$i]
        MetabolicJPerKg = $row[0]
        MetabolicWaterMgPerKg = $row[1]
        EvaporatedMgPerKg = $row[2]
        EvaporativeJPerKg = $row[3]
        StoredJPerKg = $row[4]
        WaterChangeMgPerKg = $row[5]
    }
    $i++
}
