# Windows PowerShell 5.1. Load a local build in a fresh process for each comparison.
# No entry point runs. Only synthetic three-phase descriptors are supplied.
param([string]$BuildFolder = (Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $BuildFolder 'Tunek.exe')
$assembly = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$memory = $assembly.GetType('Tunek.PeerMemory', $true)
$peer = $assembly.GetType('Tunek.PlumageMemory', $true)
$call = $assembly.GetType('Tunek.PeerCall', $true)
$record = $call.GetMethod('Record', [Reflection.BindingFlags]'Static,NonPublic')
$ambient = $call.GetMethod('RecordAmbient', [Reflection.BindingFlags]'Static,NonPublic')
$score = $memory.GetMethod('VoiceEvidence', [Reflection.BindingFlags]'Instance,NonPublic')
$legacy = $record.GetParameters().Length -eq 4

function New-CallShape([int]$index) {
    $bands = [int[]]@([Math]::Floor($index / 12), ($index % 12), 0)
    $bands[2] = ($bands[0] + $bands[1]) % 12
    $shape = [byte[]]::new(36)
    for ($i = 0; $i -lt 3; $i++) { $shape[12 * $i + $bands[$i]] = 255 }
    return ,$shape
}

function Add-VisitSound($profile, [byte[]]$shape, [double]$time) {
    $values = @($profile.Calls, $shape, $time)
    if ($legacy) { $values += 6 }
    $null = $record.Invoke($null, $values)
}

# In A only the peer acquires more sounds. In B only the room does.
$a = [Activator]::CreateInstance($memory)
$b = [Activator]::CreateInstance($memory)
$first = [Activator]::CreateInstance($peer)
$second = [Activator]::CreateInstance($peer)
$a.Known.Add($first)
$b.Known.Add($second)
$target = New-CallShape 0
for ($n = 0; $n -le 16; $n++) {
    $shape = New-CallShape $n
    for ($j = 0; $j -lt 3; $j++) {
        $at = [double](1 + 180 * $n + 60 * $j)
        Add-VisitSound $first $shape $at
        if ($n -eq 0) { Add-VisitSound $second $shape $at }
        $values = @($b.Ambient, $shape, ($at + 5000))
        if (!$legacy) { $values += $false }
        $null = $ambient.Invoke($null, $values)
    }
    [pscustomobject]@{
        OtherSounds = $n
        PeerOnly = $score.Invoke($a, @($first, $target))
        SharedWithRoom = $score.Invoke($b, @($second, $target))
    }
}
