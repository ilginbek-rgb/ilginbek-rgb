# Static pellet fixture. Each index counts 10 ms from the start of
# this series. Empty fields denote missing or split visits.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('MealWindowRows', [Reflection.BindingFlags]'Static,NonPublic')
foreach ($row in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        Fill = $row[0]
        Start = $row[1]
        Cycle = [int]$row[2]
        DipBeginMs = 10*$row[3]
        DipEndMs = 10*$row[4]
        RimVisits = [int]$row[5]
        BelowRimTotalMs = 10*$row[6]
        FoodIntersections = [int]$row[7]
        FoodOverlapTotalMs = 10*$row[8]
        FullDipTotalMs = 10*$row[9]
        RimEntryMs = $(if ($row[10] -ge 0) { 10*$row[10] })
        RimExitMs = $(if ($row[11] -ge 0) { 10*$row[11] })
        EntryToEntryMs = $(if ($row[12] -ge 0) { 10*$row[12] })
        ExitToEntryMs = $(if ($row[13] -ge 0) { 10*$row[13] })
    }
}
