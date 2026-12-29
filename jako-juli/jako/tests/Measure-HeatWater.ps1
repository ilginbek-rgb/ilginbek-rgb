# Read the repository table only. Report each observation separately.
# Body mass is the common denominator. Blank means unknown.
param(
    [Parameter(Mandatory=$true)][string]$ChecksFolder,
    [double]$LatentJPerMg = 2.4
)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$type = $tests.GetType('Tunek.Checks', $true)
$flags = [Reflection.BindingFlags]'Static,NonPublic'
$examples = $type.GetMethod('SyntheticBalances',$flags)
$measure = $type.GetMethod('EvaporationExample',$flags)
if (!$examples -or !$measure) { throw 'Include HeatWaterChecks.cs in the test build.' }

function New-BalanceRow($case, $r, $latent, $reportedNet) {
    [pscustomobject]@{
        Case = $case; Seconds = $r[0]
        MetabolicJPerKg = $r[1]; WorkOutJPerKg = $r[2]; DryOutJPerKg = $r[3]
        LatentJPerMg = $latent; EvaporativeJPerKg = $r[4]; StoredJPerKg = $r[5]
        EvaporatedMgPerKg = $r[6]; OtherLossMgPerKg = $r[7]; GainMgPerKg = $r[8]
        WaterChangeMgPerKg = $r[9]; ReportedNetLossMgPerKg = $reportedNet
    }
}
function Read-WaterRate($row) {
    if ($row.unit -ne 'mg/(g h)' -or $row.basis -ne 'body mass') { throw 'Unexpected units' }
    return [double]::Parse($row.value, [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture)
}

$i = 0
foreach ($r in $examples.Invoke($null,@())) {
    New-BalanceRow @('A','B','A+B')[$i] $r 2.4 $null
    $i++
}
$table = Import-Csv -LiteralPath (Join-Path $PSScriptRoot '../body-evidence.csv')
foreach ($row in $table) {
    if ($row.quantity -ne 'evaporative_water_loss' -or $row.species -ne 'Melopsittacus undulatus') { continue }
    # For resting rates, 1200 s is a comparison window, not a reported experimental duration.
    $seconds = [double]1200
    $rate = Read-WaterRate $row
    $r = $measure.Invoke($null,@($seconds,$rate,$LatentJPerMg))
    $paired = @($table | Where-Object {
        $_.quantity -eq 'net_water_loss' -and $_.condition -eq $row.condition -and
        $_.species -eq $row.species -and $_.source -eq $row.source
    })
    if ($paired.Count -gt 1) { throw 'Ambiguous net loss' }
    $net = $null
    if ($paired.Count -eq 1) { $net = (Read-WaterRate $paired[0]) * $seconds / 3.6 }
    New-BalanceRow $row.condition $r $LatentJPerMg $net
}
