# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
param([Parameter(Mandatory=$true)][string]$ChecksFolder, [switch]$Ramps)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
if ($Ramps) {
    $rampMethod = $tests.GetType('Tunek.Checks', $true).GetMethod('ToeBoundaryRamps', [Reflection.BindingFlags]'Static,NonPublic')
    if (!$rampMethod) { throw 'Include ToeBoundaryChecks.cs in the test build.' }
    foreach ($repeat in 1,7) {
        $r = $rampMethod.Invoke($null, @([int]$repeat,[double]0))
        [pscustomobject]@{
            Copies = $repeat; FirstToeMs = $r[0]; SecondToeMs = $r[1]
            SampleMs = 350; ForecastEndMs = 475
            LeadMask = $r[2]; FollowingMask = $r[3]
        }
    }
    return
}
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('ToeBoundaryRows', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include ToeBoundaryChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        PeriodMs = $row[0]
        LagMs = $row[1]
        Grouped = $row[2]
        InForecast = $row[3]
        BeyondForecast = $row[4]
    }
}
