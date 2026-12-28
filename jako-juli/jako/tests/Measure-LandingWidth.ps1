# Windows PowerShell 5.1. Use the directory printed by build.ps1 -Test.
# Query artificial pad readings without launching the desktop bird.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,
      [int[]]$Seeds=@(215396) + (1301..1312) + (4301..4316),
      [switch]$Summary)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('LandingWidthScan', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include LandingWidthFixture.cs in the test build.' }

$rows = foreach ($seed in $Seeds) {
    foreach ($foot in 0,1) {
        foreach ($independent in $false,$true) {
            $values = $probe.Invoke($null, @($foot,$independent,$seed))
            for ($i=0; $i -lt $values.GetLength(0); $i++) {
                [pscustomobject]@{
                    Seed = $seed
                    Foot = $foot
                    Independent = $independent
                    Hz = $values[$i,0]
                    Forecasts = $values[$i,1]
                    Changes = $values[$i,2]
                    InitialSum = $values[$i,3]
                    RevisedSum = $values[$i,4]
                }
            }
        }
    }
}

if (!$Summary) { $rows; return }
# Sum the absolute errors before dividing, as each rate can supply
# a different number of valid contacts. Missing revisions keep the prior.
foreach ($independent in $false,$true) {
    $cases = $rows | Where-Object { $_.Independent -eq $independent }
    foreach ($foot in 0,1,2) {
        $group = $cases | Where-Object { $foot -eq 2 -or $_.Foot -eq $foot }
        $count = ($group | Measure-Object -Property Forecasts -Sum).Sum
        if (!$count) { throw 'No forecasts for this selection.' }
        [pscustomobject]@{
            Independent = $independent
            Lead = ('Left','Right','Both')[$foot]
            Forecasts = $count
            Changes = ($group | Measure-Object -Property Changes -Sum).Sum
            InitialMAE = ($group | Measure-Object -Property InitialSum -Sum).Sum / $count
            RevisedMAE = ($group | Measure-Object -Property RevisedSum -Sum).Sum / $count
        }
    }
}
