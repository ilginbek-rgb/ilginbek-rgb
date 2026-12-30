# Rebuild the comparison using completed synthetic trials in order.
# Each age has its own history so seven reads never become seven trials.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$rows = @(& "$PSScriptRoot/Measure-SupportEdge.ps1" -ChecksFolder $ChecksFolder -Upcoming)
foreach ($series in $rows | Group-Object -Property FirstFoot,ElapsedMs) {
    $values = @($series.Group | Sort-Object Trial)
    $elapsed = [int]$values[0].ElapsedMs
    $until = [Math]::Min(125, $elapsed + 3)
    $n = $seen = $empty = $incoming = 0
    $cost = $near = $nearAll = $end = $endAll = 0.0
    $past = @{}
    foreach ($r in $values) {
        $key = [int]$r.InFlight
        if (!$past.ContainsKey($key)) { $past[$key] = [Collections.Generic.List[int]]::new() }
        $prior = $past[$key]
        $delay = [int]$r.FirstDelayMs
        $cost += $r.RemainingCost
        $incoming += $r.DueFromQueue
        if ($r.DueFromQueue -ne $r.MeasuredIncoming) { throw 'Arrival mismatch.' }
        if ($null -eq $r.Support) {
            $seen++
        } elseif ($r.Support -eq 0) {
            $empty++
        } else {
            # Same future interval for both estimates. Only the denominator
            # changes when early responses are excluded from the history.
            $short = $long = 0
            foreach ($d in $prior) {
                if ($d -le $elapsed) { continue }
                if ($d -le $until) { $short++ }
                $long++
            }
            $y = [int]($delay -gt $elapsed -and $delay -le $until)
            $z = [int]($delay -gt $elapsed)
            $nearAll += [Math]::Pow((1 + $short) / (2 + $prior.Count) - $y, 2)
            $endAll += [Math]::Pow((1 + $long) / (2 + $prior.Count) - $z, 2)
            $near += [Math]::Pow($r.NearProbability - $y, 2)
            $end += [Math]::Pow($r.EndProbability - $z, 2)
            $n++
        }
        $prior.Add($delay)
    }
    if ($n -eq 0) { throw 'No scored readouts.' }
    [pscustomobject]@{
        FirstFoot = $values[0].FirstFoot
        ElapsedMs = $elapsed
        NearMs = $until - $elapsed
        AlreadyArrived = $seen
        NoHistory = $empty
        Scored = $n
        NearAll = $nearAll / $n
        NearGivenSilence = $near / $n
        EndAll = $endAll / $n
        EndGivenSilence = $end / $n
        DueFromQueue = $incoming
        RemainingCost = $cost
    }
}
