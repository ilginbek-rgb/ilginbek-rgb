# Windows PowerShell 5.1. Point samples of two synthetic pressure pulses.
# Uses only the isolated test assembly. No device input or motor output.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$flags = [Reflection.BindingFlags]'Instance,NonPublic,Public'
$type = $tests.GetType('Tunek.PlantarAfferents',$true)
$observe = $type.GetMethod('Observe',$flags)
$padCount = $type.GetField('Pads',[Reflection.BindingFlags]'Static,NonPublic').GetRawConstantValue()
function Get-PadSample([int]$Elapsed,[int]$Width) {
    if ($Elapsed -le 0 -or $Elapsed -ge $Width) { return 0.0 }
    # Half sine with integral 0.15 N s/kg, scaled by 40 N/kg.
    75 * [Math]::PI / $Width / 40 * [Math]::Sin([Math]::PI * $Elapsed / $Width)
}
foreach ($step in 1,2,4,8,12,16,24,32) {
    foreach ($width in 16,32) {
        foreach ($offset in 0,$(if ($width -eq 16) { -2 } else { -12 })) {
            foreach ($side in 0,1) {
                for ($phase=0; $phase -lt $step; $phase++) {
                    $pads = [Activator]::CreateInstance($type,$true)
                    $values = [double[]]::new($padCount)
                    $start = 285 + $phase
                    $left = [int]($side * $padCount / 2)
                    $right = [int]((1 - $side) * $padCount / 2)
                    for ($t=0; $t -le 492; $t+=$step) {
                        $a = Get-PadSample ($t - $start) 8
                        $b = Get-PadSample ($t - $start - $offset) $width
                        for ($k=0; $k -lt 3; $k++) {
                            $values[$left+$k] = $a
                            $values[$right+$k] = $b
                        }
                        $null = $observe.Invoke($pads,[object[]]@(($t * 0.001),$values))
                    }
                    $memory = $type.GetField('Opposite',$flags).GetValue($pads)
                    $reader = $memory.GetType()
                    $done = $reader.GetProperty('Completed',$flags).GetValue($memory)
                    $joint = $reader.GetProperty('Bilateral',$flags).GetValue($memory)
                    if ($done + $joint -gt 1) { throw 'Unexpected repeat' }
                    $delay = $reader.GetProperty('LastDelay',$flags).GetValue($memory)
                    [pscustomobject]@{
                        StepMs = $step
                        PhaseMs = $phase
                        ShortPulseFoot = $side
                        OtherDurationMs = $width
                        OtherOffsetMs = $offset
                        SingleOpening = $done
                        JointOpening = $joint
                        InFlight = $reader.GetProperty('LastTransit',$flags).GetValue($memory)
                        DelayMs = if ($delay -gt 0) { $delay } else { $null }
                    }
                }
            }
        }
    }
}
