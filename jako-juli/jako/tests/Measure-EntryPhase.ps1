# Shift both impacts by the same fraction of a millisecond relative to
# the sampling grid. No earlier contacts or learned forecasts are needed.
param(
    [Parameter(Mandatory=$true)][string]$ChecksFolder,
    [ValidateRange(170,330)][int]$InitialPxPerSec=240,
    [ValidateSet(4,7)][int]$NominalMs=4,
    [ValidateSet(-400,400)][int]$InitialGain=-400,
    [ValidateRange(0.25,1.0)][double]$Restitution=1,
    [ValidateRange(1,1024)][int]$Steps=64
)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$checks = $tests.GetType('Tunek.Checks',$true)
$foot = $tests.GetType('Tunek.PlantarAfferents',$true)
$static = [Reflection.BindingFlags]'Static,NonPublic'
$instance = [Reflection.BindingFlags]'Instance,NonPublic'
$contact = $checks.GetMethod('TransferContact',$static)
$solve = $checks.GetMethod('SwitchedEntry',$static)
$read = $foot.GetMethod('RawFoot',$instance)
$sent = $read.ReturnType.GetField('Emitted',$instance)
$arrived = $read.ReturnType.GetField('Arrivals',$instance)
$relayed = $read.ReturnType.GetField('RelayPulses',$instance)
$gap = $InitialPxPerSec*$NominalMs*.001
$changed = $solve.Invoke($null,@($gap,[double]$InitialPxPerSec,0.0,[double]$InitialGain,.003))
for ($i=0; $i -lt $Steps; $i++) {
    $phase = $i/[double]$Steps
    # Bit 0 selects changed time, bit 1 selects changed speed.
    for ($mode=0; $mode -lt 4; $mode++) {
        $t = if ($mode -band 1) { $changed[0] } else { [double]$NominalMs }
        $v = if ($mode -band 2) { $changed[1]*.001 } else { $InitialPxPerSec*.001 }
        $pads = [Activator]::CreateInstance($foot,$instance,$null,@($true),$null)
        $null = $contact.Invoke($null,@($pads,$v,($t+$phase),$Restitution,0))
        $first = $onset = $null
        $total = 0.0
        $remaining = $null
        for ($tick=1; $tick -le 96; $tick++) {
            $cost = 0.0
            for ($channel=0; $channel -lt 3; $channel++) {
                $sample = $read.Invoke($pads,@([long](32+$tick),0,$channel))
                $outgoing = $sent.GetValue($sample)
                $pulses = $relayed.GetValue($sample)
                if ($channel -eq 1) {
                    if ($outgoing -and !$first) { $first=$tick }
                    if ($pulses -and !$onset) { $onset=$tick; $remaining=0.0 }
                }
                $cost += $outgoing+2*$arrived.GetValue($sample)+.5*$pulses
            }
            $total += $cost
            if ($onset -and $tick -gt $onset -and $tick -le $onset+32) { $remaining+=$cost }
        }
        [pscustomobject]@{
            PhaseMs=$phase; Mode=$mode; EntryMs=$t; RelativeMps=$v
            FirstRisingMs=$first; FirstRelayMs=$onset; Cost96Ms=$total; AfterRelay32Ms=$remaining
        }
    }
}
