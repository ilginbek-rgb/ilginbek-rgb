# Static pellet fixture. Default indices count 10 ms. With -Lift use
# the indicated rate and the integrated neck. Empty fields are missing.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,[switch]$Lift,[switch]$Inclination,[switch]$Profile)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
if (@($Lift,$Inclination,$Profile | Where-Object { $_ }).Count -gt 1) { throw 'Choose one comparison.' }
if ($Profile) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('BackProfileRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            Fill = $row[0]
            Start = $row[1]
            TimeMs = [int]$row[2]
            ViewDegrees = [int]$row[3]
            Visit = [int]$row[4]
            Inside = [bool]$row[5]
            AxisDegrees = $row[6]
            ProfileDegrees = $row[7]
            ShortProfileDegrees = $row[8]
        }
    }
    return
}
if ($Inclination) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('BillInclinationRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            Fill = $row[0]
            Start = $row[1]
            FirstSampleMs = [int]$row[2]
            InsideSamples = [int]$row[3]
            BetweenSamples = [int]$row[4]
            InsideMedianDegrees = $row[5]
            BetweenMedianDegrees = $row[6]
            DifferenceDegrees = $row[7]
        }
    }
    return
}
if ($Lift) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('BillLiftRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            Hz = [int]$row[0]
            Fill = $row[1]
            Start = $row[2]
            ReturnNumber = [int]$row[3]
            TrunkChangeDegrees = $row[4]
            RisePctBowlDiameter = $row[5]
            PelvisPctBowlDiameter = $row[6]
            RotationPctBowlDiameter = $row[7]
            NeckPctBowlDiameter = $row[8]
            UpdatedMean = $row[9]
            ErrorAgainstPriorMean = $(if ($row[3] -gt 1) { $row[10] })
            PelvisError = $(if ($row[3] -gt 1) { $row[11] })
            RotationError = $(if ($row[3] -gt 1) { $row[12] })
            NeckError = $(if ($row[3] -gt 1) { $row[13] })
            CancelledError = $(if ($row[3] -gt 1) { $row[14] })
        }
    }
    return
}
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
        # These are gaps in bill-food overlap. A bill can be below the
        # lip without touching food, or overlap a piece above the lip.
        FoodGaps100Hz = [int]$row[14]
        LastFoodGapMinMs100Hz = $(if ($row[14]) { 1000*$row[15] })
        LastFoodGapMaxMs100Hz = $(if ($row[14]) { 1000*$row[16] })
        MinSpreadMs100Hz = $(if ($row[14] -ge 2) { 1000*$row[17] })
        FoodGaps25Hz = [int]$row[18]
        LastFoodGapMinMs25Hz = $(if ($row[18]) { 1000*$row[19] })
        LastFoodGapMaxMs25Hz = $(if ($row[18]) { 1000*$row[20] })
        MinSpreadMs25Hz = $(if ($row[18] -ge 2) { 1000*$row[21] })
    }
}
