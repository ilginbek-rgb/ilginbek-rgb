# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,[switch]$Recovery,[switch]$Budget,[switch]$Overlap,[switch]$Populations,[switch]$Reserve,[switch]$Efficiency,[switch]$PadPhase,[switch]$TonicTiming,[switch]$ArrivalCost,[switch]$RollingDemand,[switch]$Supply,[switch]$InFlight,[switch]$BurstGap,[switch]$WeightedBurst,[switch]$DigitCost,[switch]$DigitPhase,[switch]$PressurePhase,[switch]$FootPhase,[switch]$FootTrace)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
if (@($Recovery,$Budget,$Overlap,$Populations,$Reserve,$Efficiency,$PadPhase,$TonicTiming,$ArrivalCost,$RollingDemand,$Supply,$InFlight,$BurstGap,$WeightedBurst,$DigitCost,$DigitPhase,$PressurePhase,$FootPhase,$FootTrace | Where-Object { $_ }).Count -gt 1) { throw 'Choose one comparison.' }
$name = if ($FootTrace) { 'FootTraceRows' } elseif ($FootPhase) { 'FootPhaseRows' } elseif ($PressurePhase) { 'PressurePhaseRows' } elseif ($DigitPhase) { 'DigitPhaseRows' } elseif ($DigitCost) { 'DigitCostRows' } elseif ($WeightedBurst) { 'WeightedBurstRows' } elseif ($BurstGap) { 'BurstGapRows' } elseif ($InFlight) { 'InFlightRows' } elseif ($Supply) { 'SupplyRows' } elseif ($RollingDemand) { 'RollingDemandRows' } elseif ($ArrivalCost) { 'ArrivalCostRows' } elseif ($TonicTiming) { 'TonicTimingRows' } elseif ($PadPhase) { 'PadPhaseRows' } elseif ($Efficiency) { 'EfficiencyRows' } elseif ($Reserve) { 'ReserveRows' } elseif ($Populations) { 'PopulationRows' } elseif ($Overlap) { 'OverlapBudgetRows' } elseif ($Budget) { 'SensoryBudgetRows' } elseif ($Recovery) { 'RecoveryRows' } else { 'ReleaseRows' }
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod($name, [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include ReleaseChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    if ($FootTrace) {
        [pscustomobject]@{
            PeriodMs = [int]$row[0]
            OffsetMs = [int]$row[1]
            ActivityDependent = [bool]$row[2]
            LeftSpikes250 = [int]$row[3]
            RightSpikes250 = [int]$row[4]
            BilateralMs250 = [int]$row[5]
            Similarity250 = $(if ($row[6] -ge 0) { $row[6] })
            MinimumReserve750 = $row[7]
            Outstanding750 = $row[8]
            DeferredArrival750 = $row[9]
            InputAboveBaseline750 = $row[10]
            StoredJPerKg750 = $row[11]
            WaterChangeMgPerKg750 = $row[12]
        }
        continue
    } elseif ($FootPhase -or $PressurePhase) {
        $result = [ordered]@{
            PeriodMs = [int]$row[0]
            OffsetMs = [int]$row[1]
            ActivityDependent = [bool]$row[2]
            PressureSum = $row[3]
            Emitted = [int]$row[4]
            Arrivals = [int]$row[5]
            ReleaseWeight = $row[6]
            RelayPulses = [int]$row[7]
            ActiveMs = [int]$row[8]
            FirstRelayMs = $(if ($row[9] -gt 0) { [int]$row[9] })
            LastRelayMs = $(if ($row[10] -gt 0) { [int]$row[10] })
            InputAboveBaseline = $row[11]
            StoredJPerKg = $row[12]
            WaterChangeMgPerKg = $row[13]
        }
        if ($FootPhase) {
            $result.LeftSpikes = [int]$row[14]
            $result.RightSpikes = [int]$row[15]
            $result.BilateralMs = [int]$row[16]
            $result.PeakCostPerTick = $row[17]
        }
        [pscustomobject]$result
        continue
    } elseif ($DigitPhase) {
        [pscustomobject]@{
            ActivityDependent = [bool]$row[0]
            PeriodMs = [int]$row[1]
            OffsetMs = [int]$row[2]
            Emitted = [int]$row[3]
            Arrivals = [int]$row[4]
            ReleaseWeight = $row[5]
            RelayPulses = [int]$row[6]
            FirstRelayMs = $(if ($row[7] -gt 0) { [int]$row[7] })
            LastRelayMs = $(if ($row[8] -gt 0) { [int]$row[8] })
            InputAboveBaseline = $row[9]
            StoredJPerKg = $row[10]
            WaterChangeMgPerKg = $row[11]
        }
        continue
    } elseif ($DigitCost) {
        [pscustomobject]@{
            ActivityDependent = [bool]$row[0]
            PeriodMs = [int]$row[1]
            SeparateDigits = [bool]$row[2]
            Emitted = [int]$row[3]
            Arrivals = [int]$row[4]
            ReleaseWeight = $row[5]
            RelayPulses = [int]$row[6]
            PulsesAfter400Ms = [int]$row[7]
            InputAboveBaseline = $row[8]
            StoredJPerKg = $row[9]
            WaterChangeMgPerKg = $row[10]
        }
        continue
    } elseif ($WeightedBurst) {
        [pscustomobject]@{
            ActivityDependent = [bool]$row[0]
            OffsetMs = [int]$row[1]
            GapMs = [int]$row[2]
            DebtAtRestart = $row[3]
            DebtBeforeImpulse = $row[4]
            PeakUnits = $row[5]
            SettledAtMs = [int]$row[6]
            GrossUnitsAboveBaseline = $row[7]
            StoredJPerKg = $row[8]
            WaterChangeMgPerKg = $row[9]
        }
        continue
    } elseif ($BurstGap) {
        [pscustomobject]@{
            OffsetMs = [int]$row[0]
            GapMs = [int]$row[1]
            DebtAtRestart = $row[2]
            DebtBeforeImpulse = $row[3]
            PeakUnits = $row[4]
            FirstUncoveredTickMs = [int]$row[5]
            SettledAtMs = [int]$row[6]
            FixedWeight = $row[7]
            ActivityWeight = $row[8]
            GrossUnitsAboveBaseline = $row[9]
            StoredJPerKg = $row[10]
            WaterChangeMgPerKg = $row[11]
        }
        continue
    } elseif ($InFlight) {
        [pscustomobject]@{
            PadsPerFoot = [int]$row[0]
            OffsetMs = [int]$row[1]
            CutoffMs = [int]$row[2]
            AfterCutoffMs = [int]$row[3]
            InTransitAtCutoff = [int]$row[4]
            TailUnitsAtCutoff = $row[5]
            FutureUnitsAtCutoff = $row[6]
            DebtUnits = $row[7]
            PeakUnits = $row[8]
            GrossUnitsAboveBaseline = $row[9]
            StoredJPerKg = $row[10]
            WaterChangeMgPerKg = $row[11]
        }
    } elseif ($Supply) {
        [pscustomobject]@{
            PadsPerFoot = [int]$row[0]
            OffsetMs = [int]$row[1]
            WindowEndMs = [int]$row[2]
            SpentUnits = $row[3]
            OpeningDebt = $row[4]
            ClosingDebt = $row[5]
            ReplenishedUnits = $row[6]
            PeakBeforeRefill = $row[7]
            FirstPeakMs = [int]$row[8]
            OutstandingTicks = [int]$row[9]
            LongestRunTicks = [int]$row[10]
            RestartReplenished = $row[11]
            RestartPeak = $row[12]
            RestartFirstPeakMs = [int]$row[13]
            GrossInputUnitsAboveBaseline = $row[14]
            StoredJPerKg = $row[15]
            WaterChangeMgPerKg = $row[16]
        }
    } elseif ($RollingDemand) {
        [pscustomobject]@{
            OffsetMs = [int]$row[0]
            WindowEndMs = [int]$row[1]
            NominalUnits = $row[2]
            CarriedUnits = $row[3]
            DeferredUnits = $row[4]
            SpentUnits = $row[5]
            PeakUnitsIn1ms = $row[6]
            FirstPeakMsInWindow = [int]$row[7]
            OpeningDebtUnits = $row[8]
            ClosingDebtUnits = $row[9]
            GrossInputUnitsAboveBaseline = $row[10]
            StoredJPerKg = $row[11]
            WaterChangeMgPerKg = $row[12]
        }
    } elseif ($ArrivalCost) {
        [pscustomobject]@{
            Spread = [bool]$row[0]
            OffsetMs = [int]$row[1]
            EndMs = [int]$row[2]
            DeferredUnits = $row[3]
            UnreplenishedUnits = $row[4]
            MinimumUnits = $row[5]
            FirstPeakMs = [int][Math]::Round($row[6])
            GrossInputUnitsAboveBaseline = $row[7]
            StoredJPerKg = $row[8]
            WaterChangeMgPerKg = $row[9]
            HeatAreaJsPerKg = $row[10]
            ShortfallMsAtTwoAndHalfUnitsInFirst250ms = if ($row[11] -gt 0) { [int]$row[11] } else { $null }
        }
    } elseif ($TonicTiming) {
        [pscustomobject]@{
            PadsPerFoot = [int]$row[0]
            OffsetMs = [int]$row[1]
            OffsetSide = [int]$row[2]
            EndMs = [int]$row[3]
            ArrivalsIn250ms = [int]$row[4]
            PeakArrivalsIn1ms = [int]$row[5]
            FirstPeakInWindowMs = [int]$row[6]
            PeakToMean = $row[7]
            MinimumUnitsSinceStart = $row[8]
            StoredJPerKgSinceStart = $row[9]
            WaterChangeMgPerKgSinceStart = $row[10]
            HeatAreaJsPerKgSinceStart = $row[11]
        }
    } elseif ($PadPhase) {
        # The trial reports only the first shortfall. All full-trace
        # quantities use the comparison store with 300 units available.
        [pscustomobject]@{
            OffsetMs = [int]$row[0]
            Efficiency = $row[1]
            CapacityUnits = $row[2]
            ShortfallMs = if ($row[3] -gt 0) { [int]$row[3] } else { $null }
            MinimumCapacityUnits = $row[4]
            FirstPeakMs = [int][Math]::Round($row[5])
            FullUnreplenishedUnits = $row[6]
            FullStoredJPerKg = $row[7]
            FullWaterChangeMgPerKg = $row[8]
            FullHeatAreaJsPerKg = $row[9]
        }
    } elseif ($Efficiency) {
        $ok = $row[2] -eq 0
        [pscustomobject]@{
            Efficiency = $row[0]
            CapacityUnits = $row[1]
            ShortfallMs = if (!$ok) { [int]$row[2] } else { $null }
            UnreplenishedUnits = if ($ok) { $row[3] } else { $null }
            GrossInputUnits = if ($ok) { $row[4] } else { $null }
            StoredJPerKg = if ($ok) { $row[5] } else { $null }
            WaterChangeMgPerKg = if ($ok) { $row[6] } else { $null }
            HeatAreaJsPerKg = if ($ok) { $row[7] } else { $null }
        }
    } elseif ($Reserve) {
        $ok = $row[2] -eq 0
        [pscustomobject]@{
            CapacityUnits = [int]$row[0]
            RechargeUnitsPerMs = [int]$row[1]
            ShortfallMs = if (!$ok) { [int]$row[2] } else { $null }
            UnreplenishedJPerKg = if ($ok) { $row[3] } else { $null }
            MetabolicJPerKg = if ($ok) { $row[4] } else { $null }
            StoredJPerKg = if ($ok) { $row[5] } else { $null }
            WaterChangeMgPerKg = if ($ok) { $row[6] } else { $null }
            HeatAreaJsPerKg = if ($ok) { $row[7] } else { $null }
        }
    } elseif ($Populations) {
        [pscustomobject]@{
            EndMs = [int]$row[0]
            PollMs = [int]$row[1]
            ActivityRecovery = [bool]$row[2]
            IncludeReleaseAndRelay = [bool]$row[3]
            TonicStoredJPerKg = $row[4]
            SensitiveStoredJPerKg = $row[5]
            MetabolicJPerKg = $row[6]
            StoredJPerKg = $row[7]
            WaterChangeMgPerKg = $row[8]
            HeatAreaJsPerKg = $row[9]
            DeficitAreaMgsPerKg = $row[10]
            JointSeconds = $row[11]
            JointHeatAreaJsPerKg = $row[12]
            JointDeficitAreaMgsPerKg = $row[13]
        }
    } elseif ($Overlap) {
        [pscustomobject]@{
            EndMs = [int]$row[0]
            PollMs = [int]$row[1]
            ActivityRecovery = [bool]$row[2]
            IncludeReleaseAndRelay = [bool]$row[3]
            WindowEmitted = [int]$row[4]
            WindowArrivals = [int]$row[5]
            TotalMetabolicJPerKg = $row[6]
            TotalStoredJPerKg = $row[7]
            TotalWaterChangeMgPerKg = $row[8]
            HeatAreaJsPerKg = $row[9]
        }
    } elseif ($Budget) {
        [pscustomobject]@{
            EndMs = [int]$row[0]
            SameDigit = [bool]$row[1]
            ActivityRecovery = [bool]$row[2]
            Emitted = [int]$row[3]
            Arrivals = [int]$row[4]
            Weight = $row[5]
            RelayPulses = [int]$row[6]
            MetabolicJPerKg = $row[7]
            StoredJPerKg = $row[8]
            MetabolicWaterMgPerKg = $row[9]
            WaterChangeMgPerKg = $row[10]
        }
    } elseif ($Recovery) {
        [pscustomobject]@{
            SpacingMs = [int]$row[0]
            GapMs = [int]$row[1]
            Tenth = $row[2]
            Next = $row[3]
            ActivityTenth = $row[4]
            ActivityNext = $row[5]
        }
    } else {
        [pscustomobject]@{
            Series = @('Dense','Spaced','Split')[[int]$row[0]]
            Event = [int]$row[1]
            ArrivalMs = [int]$row[2]
            Weight = $row[3]
        }
    }
}
