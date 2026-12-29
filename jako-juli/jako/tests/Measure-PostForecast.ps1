# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('PostForecastRows', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include VariableSpeedChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        Support = @('Fixed','Horizontal','Vertical')[[int]$row[0]]
        IssueSeconds = $row[1]
        DelayMs = [int]($row[2]*1000)
        ChangePxPerSec = $row[3]
        CurrentPxPerSec = $row[4]
        ExtraPx = $row[5]
        SpanX = $row[6]
        SpanY = $row[7]
        HeldEntry = $row[8]
        CurrentEntry = $row[9]
        PeakPx = $row[10]
        MeanPx = $row[11]
    }
}
