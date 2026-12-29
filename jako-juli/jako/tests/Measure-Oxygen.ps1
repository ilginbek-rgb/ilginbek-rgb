# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
# Synthetic fluxes. The default, -Order and -Shared use study coefficients.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,[switch]$Order,[switch]$Area,[switch]$Overlap,[switch]$Shared,[switch]$Runs,[switch]$Balanced,[switch]$Work,[switch]$Budget,[switch]$Envelope,[switch]$Pair,[switch]$HeatWork,[switch]$LinkedAir,[switch]$TotalAir,[switch]$WaterGap,[switch]$Middle,[switch]$Speed,[switch]$Peak)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
if (@($Shared,$Overlap,$Order,$Area,$Runs,$Balanced,$Work,$Budget,$Envelope,$Pair,$HeatWork,$LinkedAir,$TotalAir,$WaterGap,$Middle,$Speed,$Peak | Where-Object { $_ }).Count -gt 1) { throw 'Choose one comparison.' }
if ($Peak) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('PeakRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            MinFinalNetMgPerKg = $row[0]
            MaxFinalNetMgPerKg = $row[1]
            MinPeakMgPerKg = $row[2]
            MaxPeakMgPerKg = $row[3]
        }
    }
    return
}
if ($Speed) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('MiddleSpeedRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            MinPotentialJPerKg = $row[0]
            MaxPotentialJPerKg = $row[1]
            Component = [int]$row[2]
            MinSpeedMPerSec = $row[3]
            MaxSpeedMPerSec = $row[4]
        }
    }
    return
}
if ($Middle) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('InferredEnergyRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            Constraints = @('Local','Oxygen','Water','Both')[[int]$row[0]]
            Component = [int]$row[1]
            MinMiddleJPerKg = $row[2]
            MaxMiddleJPerKg = $row[3]
        }
    }
    return
}
if ($WaterGap) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('WaterGapRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            FirstWaterMgPerMl = .5
            SecondWaterMgPerMl = $row[0]
            MinTotalMlPerKg = $row[1]
            MaxTotalMlPerKg = $row[2]
            Component = [int]$row[3]
            MinNetMgPerKg = $row[4]
            MaxNetMgPerKg = $row[5]
        }
    }
    return
}
if ($TotalAir) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('TotalAirRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            StartJPerKg = $row[0]
            MiddleJPerKg = $row[1]
            EndJPerKg = $row[2]
            FirstMlPerKg = $row[3]
            SecondMlPerKg = $row[4]
            TotalMlPerKg = $row[5]
            MinTotalMlPerKg = $row[6]
            MaxTotalMlPerKg = $row[7]
        }
    }
    return
}
if ($LinkedAir) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('LinkedAirRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            MiddleJPerKg = $row[0]
            FirstWorkJPerKg = $row[1]
            SecondWorkJPerKg = $row[2]
            FirstMlPerKg = $row[3]
            SecondMlPerKg = $row[4]
            FirstMinMlPerKg = $row[5]
            FirstMaxMlPerKg = $row[6]
            SecondMinMlPerKg = $row[7]
            SecondMaxMlPerKg = $row[8]
        }
    }
    return
}
if ($HeatWork) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('HeatWorkRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            FirstMaxDryAndStorageJPerKg = $row[0]
            SecondMaxDryAndStorageJPerKg = $row[1]
            FirstMinWorkJPerKg = $row[2]
            FirstMaxWorkJPerKg = $row[3]
            SecondMinWorkJPerKg = $row[4]
            SecondMaxWorkJPerKg = $row[5]
            MiddleMinJPerKg = $row[6]
            MiddleMaxJPerKg = $row[7]
            CompatibleMiddleJPerKg = $row[8]
        }
    }
    return
}
if ($Pair) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('CoolingPairRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            FirstMinMgPerKg = $row[0]
            FirstMaxMgPerKg = $row[1]
            SecondMinMgPerKg = $row[2]
            SecondMaxMgPerKg = $row[3]
            FirstWorkCeilingJPerKg = $row[4]
            SecondWorkCeilingJPerKg = $row[5]
            Feasible = $null -ne $row[6]
            MiddleMinJPerKg = $row[6]
            MiddleMaxJPerKg = $row[7]
            FirstWorkOnPathJPerKg = $row[8]
            SecondWorkOnPathJPerKg = $row[9]
            FirstOxygenMlPerKg = $row[10]
            FirstEvaporationMgPerKg = $row[11]
            FirstNetWaterMgPerKg = $row[12]
            FirstDryAndStorageJPerKg = $row[13]
            SecondOxygenMlPerKg = $row[14]
            SecondEvaporationMgPerKg = $row[15]
            SecondNetWaterMgPerKg = $row[16]
            SecondDryAndStorageJPerKg = $row[17]
            FirstMinOxygenMlPerKg = $row[18]
            FirstMaxOxygenMlPerKg = $row[19]
            SecondMinOxygenMlPerKg = $row[20]
            SecondMaxOxygenMlPerKg = $row[21]
            # Same work as above. Combined dry loss and storage in [6,6.25] J/kg.
            CappedFirstMinOxygenMlPerKg = $row[22]
            CappedFirstMaxOxygenMlPerKg = $row[23]
            CappedFirstOxygenMlPerKg = $row[24]
            CappedFirstDryAndStorageJPerKg = $row[25]
        }
    }
    return
}
if ($Envelope) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('FlightEnvelopeRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            Interval = [int]$row[0]
            StartMinJPerKg = $row[1]
            StartMaxJPerKg = $row[2]
            EndMinJPerKg = $row[3]
            EndMaxJPerKg = $row[4]
            WorkCeilingJPerKg = $row[5]
            RequiredMinJPerKg = $row[6]
            EvaporationMinMgPerKg = $row[7]
            EvaporationMaxMgPerKg = $row[8]
        }
    }
    return
}
if ($Budget) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('FlightBudgetRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            NetWaterMovedEarlierMgPerKg = $row[0]
            FirstWorkCeilingJPerKg = $row[1]
            SecondWorkCeilingJPerKg = $row[2]
            PooledWorkCeilingJPerKg = $row[3]
            HighestReachableMiddleJPerKg = $row[4]
            LowestRequiredMiddleJPerKg = $row[5]
            Compatible = [bool]$row[6]
        }
    }
    return
}
if ($Work) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('FlightWorkRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            Trace = @('Steady','SharedMiddle','SpeedPeak','Climb','Descent','LevelAcceleration')[[int]$row[0]]
            MinimumWorkJPerKg = $row[1]
            Compatible = [bool]$row[2]
            MinimumEvaporationMgPerKg = $row[3]
            MaximumEvaporationMgPerKg = $row[4]
        }
    }
    return
}
if ($Balanced) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('BalancedExposureRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            Hz = [int]$row[0]
            Intervals = [int]$row[1]
            MaxAbsHeatJPerKg = $row[2]
            MaxAbsWaterMgPerKg = $row[3]
            JointSeconds = $row[4]
            LongestJointSeconds = $row[5]
            HeatAreaJsPerKg = $row[6]
            WaterAreaMgsPerKg = $row[7]
        }
    }
    return
}
if ($Runs) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('JointRunRows', [Reflection.BindingFlags]'Static,NonPublic')
    $i=0
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            Pattern = @('+00-0+-','+0-0+0-')[[int]($i -ge 7)]
            Seconds = $row[0]
            StoredJPerKg = $row[1]
            ChangeMgPerKg = $row[2]
            JointSeconds = $row[3]
            JointHeatAreaJsPerKg = $row[4]
            JointWaterAreaMgsPerKg = $row[5]
            CurrentJointSeconds = $row[6]
            LongestJointSeconds = $row[7]
            MetabolicJPerKg = $row[8]
            EvaporatedMgPerKg = $row[9]
            GainMgPerKg = $row[10]
            PeakJPerKg = $row[11]
            LowMgPerKg = $row[12]
        }
        $i++
    }
    return
}
if ($Overlap) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('OverlapRows', [Reflection.BindingFlags]'Static,NonPublic')
    $i=0
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            HeatProfile = @('Wide','Wide','Early','Late')[$i]
            DeficitProfile = @('Early','Late','Wide','Wide')[$i]
            MetabolicJPerKg = $row[0]
            EvaporatedMgPerKg = $row[1]
            HeatAreaJsPerKg = $row[2]
            WaterAreaMgsPerKg = $row[3]
            JointSeconds = $row[4]
            JointHeatAreaJsPerKg = $row[5]
            JointWaterAreaMgsPerKg = $row[6]
        }
        $i++
    }
    return
}
if ($Area) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('BalanceAreaRows', [Reflection.BindingFlags]'Static,NonPublic')
    $i=0
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            SignedSeconds = @('4 -6 2','4 2 -6','-6 4 2','-6 2 4','2 4 -6','2 -6 4','4 -2 2 -4','4 -1 1 -1 1 -4')[$i]
            StoredJPerKg = $row[0]
            ChangeMgPerKg = $row[1]
            PeakJPerKg = $row[2]
            LowMgPerKg = $row[3]
            HeatAreaJsPerKg = $row[4]
            WaterAreaMgsPerKg = $row[5]
            JointSeconds = $row[6]
        }
        $i++
    }
    return
}
$name = if ($Shared) { 'SharedOxygenRows' } elseif ($Order) { 'BalanceOrderRows' } else { 'OxygenRows' }
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod($name, [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include MetabolicWaterChecks.cs in the test build.' }
$table = Import-Csv -LiteralPath (Join-Path $PSScriptRoot '../body-evidence.csv')
function Read-OxygenFactor([string]$name,[string]$unit,[string]$basis) {
    $rows = @($table | Where-Object {
        $_.quantity -eq $name -and $_.source -eq 'https://doi.org/10.2307/1370011' -and $_.species -eq 'Dune Lark'
    })
    if ($rows.Count -ne 1 -or $rows[0].basis -ne $basis -or $rows[0].unit -cne $unit -or
        $rows[0].statistic -ne 'model assumption') { throw "Incompatible coefficient for $name" }
    return [double]::Parse($rows[0].value, [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture)
}
$energy = Read-OxygenFactor 'oxygen_energy' 'J/mL' 'oxygen'
$water = Read-OxygenFactor 'oxygen_water' 'mg/mL' 'oxygen'
$latent = Read-OxygenFactor 'evaporative_heat' 'J/mg' 'water'
$i = 0
foreach ($row in $probe.Invoke($null, @($energy,$water,$latent))) {
    if ($Shared) {
        [pscustomobject]@{
            OxygenMinMlPerKg = $row[0]
            OxygenMaxMlPerKg = $row[1]
            DryMinJPerKg = $row[2]
            DryMaxJPerKg = $row[3]
            MarginalMinMgPerKg = $row[4]
            MarginalMaxMgPerKg = $row[5]
            Feasible = [bool]$row[6]
            SharedMinMgPerKg = $row[7]
            SharedMaxMgPerKg = $row[8]
        }
        continue
    }
    if ($Order) {
        [pscustomobject]@{
            Interval = @('A','A then B','B','B then A')[$i]
            Seconds = $row[0]
            MetabolicJPerKg = $row[1]
            StoredJPerKg = $row[2]
            PeakStoredJPerKg = $row[3]
            PeakSeconds = $row[4]
            WaterChangeMgPerKg = $row[5]
            LowWaterMgPerKg = $row[6]
            LowSeconds = $row[7]
        }
        $i++
        continue
    }
    [pscustomobject]@{
        Example = @('Reference','Half oxygen','Unknown oxygen','Unknown energy factor','Unknown water yield','Unknown evaporation','Two intervals')[$i]
        MetabolicJPerKg = $row[0]
        MetabolicWaterMgPerKg = $row[1]
        EvaporatedMgPerKg = $row[2]
        EvaporativeJPerKg = $row[3]
        StoredJPerKg = $row[4]
        WaterChangeMgPerKg = $row[5]
    }
    $i++
}
