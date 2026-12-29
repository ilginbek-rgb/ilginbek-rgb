# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
# Supply an explicit constant heat capacity per unit of mass.
param(
    [Parameter(Mandatory=$true)][string]$ChecksFolder,
    [Parameter(Mandatory=$true)][double]$CapacityJPerKgK
)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('HeatStorageRows', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include HeatStorageChecks.cs in the test build.' }
$i = 0
foreach ($row in $probe.Invoke($null, @($CapacityJPerKgK))) {
    [pscustomobject]@{
        Example = @('A','B','A+B','Reduced dry loss','Unknown dry loss')[$i]
        Seconds = $row[0]
        CapacityJPerKgK = $CapacityJPerKgK
        StoredJPerKg = $row[1]
        MeanChangeK = $row[2]
        WaterChangeMgPerKg = $row[3]
        EvaporativeJPerKg = $row[4]
    }
    $i++
}
