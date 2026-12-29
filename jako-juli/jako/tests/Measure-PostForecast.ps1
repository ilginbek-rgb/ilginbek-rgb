# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,[switch]$Sampled,[switch]$Predict,[switch]$Hidden)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
if (($Predict -and $Sampled) -or ($Hidden -and ($Predict -or $Sampled))) { throw 'Choose one comparison.' }
$name = if ($Hidden) { 'HiddenSpeedRows' } elseif ($Predict) { 'TangentRows' } elseif ($Sampled) { 'ArrivalSpeedRows' } else { 'PostForecastRows' }
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod($name, [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include VariableSpeedChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    if ($Hidden) {
        [pscustomobject]@{
            Support = @('Fixed','Horizontal','Vertical')[[int]$row[0]]
            IssueSeconds = $row[1]
            GapMs = [int]$row[2]
            SlowPxPerSec = $row[3]
            FastPxPerSec = $row[4]
            MidpointGapPx = $row[5]
            ProjectionGapPx = $row[6]
            HeldWorstPx = $row[7]
            MidpointWorstPx = $row[8]
        }
        continue
    }
    if ($Predict) {
        [pscustomobject]@{
            Support = @('Fixed','Horizontal','Vertical')[[int]$row[0]]
            IssueSeconds = $row[1]
            ElapsedMs = [int]($row[2]*1000)
            ChangePxPerSec = $row[3]
            LatencyMs = [int]$row[4]
            SecantPxPerSec = $row[5]
            PredictedPxPerSec = $row[6]
            CurrentPxPerSec = $row[7]
            SecantPeakPx = $row[8]
            PredictedPeakPx = $row[9]
        }
        continue
    }
    if ($Sampled) {
        [pscustomobject]@{
            Support = @('Fixed','Horizontal','Vertical')[[int]$row[0]]
            IssueSeconds = $row[1]
            ElapsedMs = [int]($row[2]*1000)
            ChangePxPerSec = $row[3]
            LatencyMs = [int]$row[4]
            EstimatedPxPerSec = $row[5]
            CurrentPxPerSec = $row[6]
            PeakPx = $row[7]
            MeanPx = $row[8]
        }
        continue
    }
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
