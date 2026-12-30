# Windows PowerShell 5.1. Use a separate public test build.
# Only a temporary synthetic packet is written. No running publisher needed.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$type = $tests.GetType('Tunek.NeighbourHabitat', $true)
$read = $type.GetMethod('Read', [Reflection.BindingFlags]'Static,NonPublic', $null,
    [type[]]@([string],[string],[datetime]), $null)
$flags = [Reflection.BindingFlags]'Instance,NonPublic,Public'
$precise = $type.GetMethod('PerchAt', $flags)
$now = [datetime]::new(2026,1,1,0,0,0,[DateTimeKind]::Utc)
$received = [DateTimeOffset]::new($now).ToUnixTimeMilliseconds()
$sample = $received - 20
$temp = [IO.Path]::GetTempFileName()
try {
    foreach ($s in 1.125,1.375,1.625) {
        foreach ($origin in -1920,1920) {
            foreach ($offset in 0..15) {
                $x = 100 + $offset / 16.0
                $exact = $origin + $s * $x
                $legacy = $origin + $s * [Math]::Round($x, [MidpointRounding]::AwayFromZero)
                $width = 256 * $s
                foreach ($report in $s,[Math]::Round($s,2)) {
                    $packet = @{
                        version=1; id='visitor'; session='fixture'; utcMs=($received - 10)
                        body=@{x=$origin; y=240; width=200; height=100}; scaleFactor=$report
                        perch=@{x0=$legacy; y0=680; x1=($legacy + $width); y1=680}
                        perchExactPx=@{x0=$exact; y0=680; x1=($exact + $width); y1=680; sampledUtcMs=$sample}
                    }
                    [IO.File]::WriteAllText($temp, ($packet | ConvertTo-Json -Compress))
                    $peer = $read.Invoke($null, @($temp,'reader',$now))
                    if (!$peer) { throw 'Synthetic report rejected.' }
                    $reading = $precise.Invoke($peer, @($received))
                    if (!$reading) { throw 'Exact endpoints missing.' }
                    $shape = $reading.GetType()
                    $a = $shape.GetField('Start',$flags).GetValue($reading)
                    $b = $shape.GetField('End',$flags).GetValue($reading)
                    $gap = $shape.GetField('MaxAxisDifference',$flags).GetValue($reading)
                    if ($a.X -ne $exact -or $b.X -ne ($exact + $width) -or $a.Y -ne 680 -or $b.Y -ne 680 -or
                        $gap -ne [Math]::Abs($exact - $legacy) -or $type.GetField('Left',$flags).GetValue($peer).X -ne $legacy) {
                        throw 'Reader moved an endpoint or applied a second scale.'
                    }
                    [pscustomobject]@{
                        Scale=$s; ReportedScale=$report; OriginPx=$origin; OffsetSixteenths=$offset
                        LegacyX=$legacy; ExactX=$a.X; MaxAxisDifferencePx=$gap
                    }
                }
            }
        }
    }
} finally {
    [IO.File]::Delete($temp)
}
