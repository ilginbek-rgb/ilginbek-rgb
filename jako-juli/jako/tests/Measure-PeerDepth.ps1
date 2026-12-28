# Windows PowerShell 5.1. Test the compiled reader against a synthetic nest.
# No running desktop program, live sensor or private record is involved.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore
$path = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($path.ProviderPath)
$flags = [Reflection.BindingFlags]'Static,NonPublic'
$instance = [Reflection.BindingFlags]'Instance,NonPublic'
$read = $tests.GetType('Tunek.NeighbourHabitat',$true).GetMethod('Read',$flags,$null,
    [type[]]@([string],[string],[datetime]),$null)
$contact = $tests.GetType('Tunek.VentContact',$true)
$observe = $contact.GetMethod('Observe',$instance)
$local = $contact.GetProperty('Local',$instance)
$overlap = $contact.GetProperty('MutualOverlapMs',$instance)
$eyes = $tests.GetType('Tunek.Checks',$true).GetMethod('EyeSample',$flags).Invoke($null,@(0.0,0.0,0.0))
$project = $eyes.GetType().GetMethod('SetProjection',$instance)
$nestFile = Join-Path $PSScriptRoot 'nest-wall.synthetic.json'
$stamp = [long](Get-Content -Raw -LiteralPath $nestFile | ConvertFrom-Json).utcMs
$clock = [DateTimeOffset]::FromUnixTimeMilliseconds($stamp).UtcDateTime
$nest = $read.Invoke($null,@([string]$nestFile,'observer',$clock))
if (!$nest) { throw 'Synthetic nest rejected' }
$report = @{
    version=1; id='sample'; session='visitor'; inNest=$true; pose='perched'
    body=@{x=-1000; y=200; width=140; height=160}
    bodyParts=@(
        @{part='body'; x=-975; y=240; width=95; height=90}
        @{part='head'; x=-936; y=200; width=76; height=58}
        @{part='neck'; x=-928; y=237; width=32; height=42}
        @{part='tail'; x=-1000; y=300; width=62; height=60}
        @{part='foot'; x=-945; y=326; width=16; height=29}
        @{part='foot'; x=-919; y=326; width=16; height=29}
    )
    perch=@{x0=-600; y0=680; x1=-340; y1=680}
    support=@{y=351; depthPx=-320}
    bodyDepth=@{nearPx=-269; farPx=-379}
}
$temp = [IO.Path]::GetTempFileName()
try {
    foreach ($degrees in -27,-11,0,13,21) {
        $angle = $degrees * [Math]::PI / 180
        $c = [Math]::Cos($angle)
        $s = [Math]::Sin($angle)
        $normal = [Windows.Media.Media3D.Vector3D]::new(0,$s,$c)
        $right = [Windows.Media.Media3D.Vector3D]::new(1,0,0)
        $null = $project.Invoke($eyes,@($right,$normal,[Windows.Media.Media3D.Point3D]::new(0,0,0)))
        $aligned = 0
        $outside = 0
        for ($i=0; $i -lt 20; $i++) {
            $x = -950+2*$i
            $y = 250+$i
            $z = $i-10
            $report.vent = @{x=$x; y=$y; z=$z}
            $on = [Activator]::CreateInstance($contact,$true)
            $off = [Activator]::CreateInstance($contact,$true)
            # Derive the target independently of EyePose.FromJuli.
            $up = 351-$y+0.30*$z
            $py = 351-$c*$up+$s*$z
            $pz = -320+$s*$up+$c*$z
            $same = [Windows.Media.Media3D.Point3D]::new($x,$py,$pz)
            $front = [Windows.Media.Media3D.Point3D]::new($x,$py,$pz+320)
            foreach ($ms in 0,500) {
                $report.utcMs = $stamp+$ms
                [IO.File]::WriteAllText($temp,($report | ConvertTo-Json -Compress -Depth 6))
                $peer = $read.Invoke($null,@([string]$temp,'observer',$clock.AddMilliseconds($ms)))
                if (!$peer) { throw 'Synthetic body rejected' }
                foreach ($case in @(@{trace=$on; p=$same},@{trace=$off; p=$front})) {
                    $argv = @('observer',$peer,$report.utcMs,$case.p,$eyes)
                    if ($observe.GetParameters().Length -eq 6) { $argv += $nest }
                    $null = $observe.Invoke($case.trace,$argv)
                    if ($overlap.GetValue($case.trace,$null) -ne 0) { throw 'Missing peer confirmation' }
                }
            }
            if ($local.GetValue($on,$null)) { $aligned++ }
            if ($local.GetValue($off,$null)) { $outside++ }
        }
        [pscustomobject]@{Degrees=$degrees; Cases=20; SamePoint=$aligned; InFront=$outside}
    }
} finally {
    Remove-Item -LiteralPath $temp
}
