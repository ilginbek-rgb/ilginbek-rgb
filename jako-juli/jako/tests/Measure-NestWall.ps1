# Windows PowerShell 5.1, STA. Emit one synthetic version 1 packet to stdout.
# No running application, screen, real clock or shared folder is used.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,
      [ValidateSet(306,458)][int]$Width=458,
      [ValidateScript({$_ -in 1.0,1.25,1.75,2.0})][double]$Scale=1)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$type = $tests.GetType('Tunek.NestHollow', $true)
$nest = [Activator]::CreateInstance($type,$true)
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$view = $type.GetField('View',$flags).GetValue($nest)
$height = [int][Math]::Floor($Width * 308 / 458)
$size = [Windows.Size]::new($Width,$height)
$view.Measure($size)
$view.Arrange([Windows.Rect]::new([Windows.Point]::new(0,0),$size))
$view.UpdateLayout()

function Get-NestPoint([string]$Method,[object[]]$Values=@()) {
    $type.GetMethod($Method,$flags).Invoke($nest,$Values)
}
# A fixed negative desktop X exercises the monitor to the left.
$pixel = [Func[Windows.Point,object]]{
    param($point)
    @{x=-1157+$Scale*$point.X; y=119+$Scale*$point.Y}
}
function Get-NestBox([string]$Method) {
    $bounds = Get-NestPoint $Method
    $box = $pixel.Invoke($bounds.TopLeft)
    $box.width = $Scale*$bounds.Width
    $box.height = $Scale*$bounds.Height
    $box
}
function Get-NestSegment([string]$Method) {
    $left = $pixel.Invoke((Get-NestPoint $Method @($false)))
    $right = $pixel.Invoke((Get-NestPoint $Method @($true)))
    @{x0=$left.x; y0=$left.y; x1=$right.x; y1=$right.y}
}
$depth = -320.0*$Scale
$wall = Get-NestPoint 'FrontWall' @($Scale,$depth,$pixel)
$perch = Get-NestSegment 'Grip'
$perch.radius = (Get-NestPoint 'GripRadius')*$Scale
$opening = Get-NestBox 'Opening'
$packet = @{
    version=1; id='shared-hollow-v1'; session='synthetic'; utcMs=1700000000000
    projection=@{x=-1157; y=119; width=$Width*$Scale; height=$height*$Scale}
    scaleFactor=$Scale; opacity=0.22; depthPx=$depth; frontWall=$wall
    body=Get-NestBox 'Outline'; entrance=$opening
    entranceShape=@{cx=$opening.x+$opening.width/2; cy=$opening.y+$opening.height/2
                    rx=$opening.width/2; ry=$opening.height/2}
    entranceRim=Get-NestSegment 'EntranceRim'
    floor=$pixel.Invoke((Get-NestPoint 'Floor')); perch=$perch
    interior=@{floor=Get-NestSegment 'FloorEnd'; bough=$perch
               clearHeight=((Get-NestPoint 'Floor').Y-(Get-NestPoint 'Ceiling').Y)*$Scale}
}
$raw = $packet | ConvertTo-Json -Compress -Depth 10
if ([Text.Encoding]::UTF8.GetByteCount($raw) -gt 16384) { throw 'Packet too large' }
$raw
