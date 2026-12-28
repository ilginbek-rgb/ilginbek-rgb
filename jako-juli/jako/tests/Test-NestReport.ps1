# Offline contract probe. Run after building, in Windows PowerShell 5.1.
# Load the types without starting the application, using only synthetic test data.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path $root 'Tunek.exe'))
$reader = $assembly.GetType('Tunek.NeighbourHabitat', $true)
$read = $reader.GetMethod('Read', [Reflection.BindingFlags]'Static,NonPublic', $null,
    [type[]]@([string],[string],[datetime]), $null)
$occupied = $reader.GetProperty('OccupiedBody', [Reflection.BindingFlags]'Instance,NonPublic')
$fixture = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'vent-contact/juli-vent-t1.json') -Raw | ConvertFrom-Json
$stamp = [DateTimeOffset]::FromUnixTimeMilliseconds($fixture.utcMs).UtcDateTime
$file = [IO.Path]::GetTempFileName()
try {
    $cases = foreach ($flag in @($false, $true)) {
        $fixture | Add-Member -NotePropertyName inNest -NotePropertyValue $flag -Force
        [IO.File]::WriteAllText($file, ($fixture | ConvertTo-Json -Compress -Depth 10))
        $peer = $read.Invoke($null, @($file, 'test-observer', $stamp))
        if ($null -eq $peer) { throw 'Fixture rejected' }
        $parts = @($occupied.GetValue($peer, $null))
        if (!$parts.Count) { throw 'No occupied body' }
        $parts | ForEach-Object { $_.ToString([Globalization.CultureInfo]::InvariantCulture) } | Out-String
        if ($null -ne $read.Invoke($null, @($file, 'test-observer', $stamp.AddMilliseconds(3001)))) {
            throw 'Expired fixture accepted'
        }
    }
    if ($cases.Count -ne 2 -or $cases[0] -cne $cases[1]) { throw 'Flag changed occupied geometry' }
    'PASS: both flags preserve the same occupied geometry. Both expired samples are rejected.'
} finally {
    Remove-Item -LiteralPath $file
}
