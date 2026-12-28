# Windows PowerShell 5.1. Use the directory printed by build.ps1 -Test.
# Loads the offline synthetic observations only.
param([Parameter(Mandatory=$true)][string]$ChecksFolder, [switch]$Grid)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
# For the diagram, reproduce the first projection as row-major 12 x 18 cells.
# Zero marks an unavailable cell. The remaining values are pigment bins.
if ($Grid) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('PlumageView', [Reflection.BindingFlags]'Static,NonPublic')
    $private=[Reflection.BindingFlags]'Instance,NonPublic,Public'
    function Read-GridMember($o,$name){
        return $o.GetType().GetField($name,$private).GetValue($o)
    }
    foreach($mode in 'still','mask','head','tail'){
        $f=$probe.Invoke($null,@(10,0,$mode))
        $e=Read-GridMember $f 'Evidence'
        $t=Read-GridMember $e 'Birds'
        $s=Read-GridMember $t 'Surface'
        $p=Read-GridMember $s 'Pigments'
        if($p.Count -ne 216){throw 'bad grid'}
        [pscustomobject]@{Mode=$mode;Grid=($p -join '')}
    }
    return
}
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('HeldPlumageSweep', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include HeldPlumageFixture.cs in the test build.' }

foreach ($r in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        Source = @('Mesh','Oblique','Crop')[[int]$r[0]]
        SecondStream = [bool]$r[1]
        Renders = $r[2]
        First = [bool]$r[3]
        Covered = [bool]$r[4]
        Change = @('Still','Head','Tail')[[int]$r[5]]
        HeldMask = $r[6]
        NewMask = $r[7]
        Motion = $r[8]
        TimingEvidence = $r[9]
        HeadChange = $r[10]
        BodyChange = $r[11]
        HeadSamples = $r[12]
        BodySamples = $r[13]
        HeadMemory = $r[14]
        Hits = $r[15]
        Measurements = $r[16]
        FollowingMotion = $r[17]
        FollowingMask = $r[18]
    }
}
