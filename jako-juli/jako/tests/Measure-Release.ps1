# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,[switch]$Recovery,[switch]$Budget)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
if ($Recovery -and $Budget) { throw 'Choose one comparison.' }
$name = if ($Budget) { 'SensoryBudgetRows' } elseif ($Recovery) { 'RecoveryRows' } else { 'ReleaseRows' }
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod($name, [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include ReleaseChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    if ($Budget) {
        [pscustomobject]@{
            EndMs = [int]$row[0]
            SameDigit = [bool]$row[1]
            ActivityRecovery = [bool]$row[2]
            Emitted = [int]$row[3]
            Arrivals = [int]$row[4]
            Weight = $row[5]
            RelayPulses = [int]$row[6]
            MetabolicJPerKg = $row[7]
            StoredJPerKg = $row[8]
            MetabolicWaterMgPerKg = $row[9]
            WaterChangeMgPerKg = $row[10]
        }
    } elseif ($Recovery) {
        [pscustomobject]@{
            SpacingMs = [int]$row[0]
            GapMs = [int]$row[1]
            Tenth = $row[2]
            Next = $row[3]
            ActivityTenth = $row[4]
            ActivityNext = $row[5]
        }
    } else {
        [pscustomobject]@{
            Series = @('Dense','Spaced','Split')[[int]$row[0]]
            Event = [int]$row[1]
            ArrivalMs = [int]$row[2]
            Weight = $row[3]
        }
    }
}
