# Windows PowerShell 5.1. Use the directory printed by build.ps1 -Test.
# Only synthetic spectra and arrays in memory. No playback or microphone.
param([Parameter(Mandatory=$true)][string]$ChecksFolder, [switch]$Gain, [string]$CompareFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$name = if ($Gain) { 'CallGainSweep' } else { 'CallFloorSweep' }
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod($name, [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include CallFloorFixture.cs in the test build.' }

# Store only the louder synthetic shape, then query the quieter one.
# Replaying the first visit cannot increase its authority.
function Measure-VisitEvidence($assembly, $values) {
    $type = $assembly.GetType('Tunek.PeerCall', $true)
    $flags = [Reflection.BindingFlags]'Static,NonPublic'
    $record = $type.GetMethod('Record', $flags)
    $readout = $type.GetMethod('Evidence', $flags)
    $calls = [Activator]::CreateInstance($record.GetParameters()[0].ParameterType)
    $quiet = [byte[]]$values[8..43]
    $loud = [byte[]]$values[44..79]
    foreach ($visit in 10.0,10.0,80.0,150.0) {
        [void]$record.Invoke($null, @($calls,$loud,$visit))
        if ($visit -eq 10) {
            if ($calls[0].Votes -ne 1) { throw 'Duplicate visit counted.' }
            $first = $readout.Invoke($null, @($calls,$quiet))
        }
    }
    if ($calls.Count -ne 1 -or $calls[0].Votes -ne 3) { throw 'Incorrect visit count.' }
    return @($first,$readout.Invoke($null, @($calls,$quiet)))
}

$table = $probe.Invoke($null, @())
if ($CompareFolder) {
    if (!$Gain) { throw 'Use -CompareFolder with -Gain.' }
    $other = Resolve-Path -LiteralPath (Join-Path $CompareFolder 'Dogrulama.exe')
    $prior = [Reflection.Assembly]::LoadFile($other.ProviderPath)
    $read = $prior.GetType('Tunek.Checks', $true).GetMethod($name, [Reflection.BindingFlags]'Static,NonPublic')
    if (!$read) { throw 'Build the comparison with the same CallFloorFixture.cs.' }
    $baseline = $read.Invoke($null, @())
    if ($baseline.Length -ne $table.Length) { throw 'Different sweeps.' }
}
for ($i=0; $i -lt $table.Length; $i++) {
    $r = $table[$i]
    if ($Gain) {
        $score = Measure-VisitEvidence $tests $r
        if ($score.Count -ne 2 -or $score[1] -le 0) { throw 'Missing readout.' }
        $item = [ordered]@{
            Hz = $r[0]
            Amplitude = $r[1]
            Ratio = $r[2]
            QuietFirst = [bool]$r[3]
            Distance = $r[4]
            Families = $r[5]
            OtherDistance = $r[6]
            OtherFamilies = $r[7]
            OneVisit = $score[0]
            ThreeVisits = $score[1]
        }
        if ($CompareFolder) {
            $old = $baseline[$i]
            if ($old.Length -ne 80 -or ($old[0..3] -join ',') -ne ($r[0..3] -join ',')) { throw 'Different inputs.' }
            $item.Before = $old[4]
            $item.BeforeThreeVisits = (Measure-VisitEvidence $prior $old)[1]
            # Distance between the historical and new 36-byte shapes.
            foreach ($start in 8,44) {
                $sum = 0
                for ($j=$start; $j -lt $start+36; $j++) { $sum += [Math]::Abs($r[$j]-$old[$j]) }
                if ($start -eq 8) { $item.Drift = $sum / 1530.0 }
                else { $item.DriftAt4x = $sum / 1530.0 }
            }
        }
        [pscustomobject]$item
    } else {
        [pscustomobject]@{
            LeadBand = $r[0]
            Level = $r[1]
            SameDistance = $r[2]
            SwappedDistance = $r[3]
            SameFamilies = $r[4]
            SwappedFamilies = $r[5]
            NonzeroBins = $r[6]
        }
    }
}
