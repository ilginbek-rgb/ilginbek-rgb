# Run in the isolated test build. The two limits need not both be reachable.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$rows = @(& "$PSScriptRoot/Measure-SupportEdge.ps1" -ChecksFolder $ChecksFolder -Fourth)
if (!$rows.Count -or $rows.Count % 2) { throw 'Incomplete speed pairs' }
$byDuration = @{}
for ($i=0; $i -lt $rows.Count; $i+=2) {
    $low = $rows[$i]
    $high = $rows[$i+1]
    $ms = [int]$low.DurationMs
    if ($low.Upper -ne 0 -or $high.Upper -ne 1 -or $low.ClosingWorkRow -ne $high.ClosingWorkRow -or
        $ms -ne $high.DurationMs -or $low.RelativeMps -gt $high.RelativeMps) {
        throw "Unmatched limits at index $i"
    }
    if (!$byDuration.ContainsKey($ms)) {
        $byDuration[$ms] = [pscustomobject]@{
            DurationMs = $ms
            Pairs = 0
            BothBy20 = 0
            UpperOnlyBy20 = 0
            LowerOnlyBy20 = 0
            NeitherBy20 = 0
            MoreHeatLowerPartialCost = 0
        }
    }
    $counts = $byDuration[$ms]
    foreach ($r in $low,$high) {
        $heat = $r.RelativeMps * $r.RelativeMps / 16.0
        if ([math]::Abs($heat - $r.HeatJPerKg) -gt 1e-12 -or
            [math]::Abs($heat / 2.0 - $r.CoolingEquivalentMgPerKg) -gt 1e-12) {
            throw "Energy conversion at index $i"
        }
    }
    $a = $low.FirstMs -gt 0 -and $low.FirstMs -le 20
    $b = $high.FirstMs -gt 0 -and $high.FirstMs -le 20
    $counts.Pairs++
    if ($a -and $b) { $counts.BothBy20++ }
    elseif ($b) { $counts.UpperOnlyBy20++ }
    elseif ($a) { $counts.LowerOnlyBy20++ }
    else { $counts.NeitherBy20++ }
    if ($high.HeatJPerKg -gt $low.HeatJPerKg -and $high.PartialCost -lt $low.PartialCost) {
        $counts.MoreHeatLowerPartialCost++
    }
}
$byDuration.Values | Sort-Object DurationMs