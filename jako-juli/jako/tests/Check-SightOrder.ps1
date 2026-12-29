# Verify the symbol-only comparison file against the compiled Jako fixture.
# Run in Windows PowerShell with a separate test build, without a live session.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$table = @(Import-Csv -LiteralPath (Join-Path $PSScriptRoot 'sight-order.csv'))
$rows = @(& (Join-Path $PSScriptRoot 'Measure-SightForecast.ps1') -ChecksFolder $ChecksFolder -Controls)
if ($rows.Count -ne 200 -or $table.Count -ne 40) { throw 'Incomplete comparison' }
foreach ($key in 'Alternating','Reordered') {
    $source = if ($key -eq 'Alternating') { 'Stable' } else { 'Reordered' }
    $inputRows = @($rows | Where-Object { $_.Series -eq $source })
    $other = $key + 'Swap'
    if ($inputRows.Count -ne 40) { throw "Missing $source" }
    for ($i=0; $i -lt 40; $i++) {
        $r = $table[$i]
        $ref = $inputRows[$i]
        if ($r.Event -ne [string]($i+1) -or $ref.Event -ne ($i+1) -or $r.$key -cne $ref.Symbol -or
            ($r.$key + $r.$other) -cnotin @('XY','YX')) { throw "Bad cue in $key at index $i" }
    }
    foreach ($column in $key,$other) {
        $n = @($table | Where-Object { $_.$column -ceq 'X' }).Count
        if ($n -ne 20) { throw "Unbalanced cue list $column" }
        [pscustomobject]@{ Series=$column; X=$n; Y=40-$n }
    }
}
