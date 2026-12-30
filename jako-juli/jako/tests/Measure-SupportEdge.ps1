# Synthetic geometry only. Run against a separate public test build.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,[switch]$Rail,[switch]$Packet,[switch]$Fine,[switch]$Return,[switch]$Response,[switch]$Occupied,[switch]$Slope,[switch]$Lateral,[switch]$Braking,[switch]$Along,[switch]$Burst,[switch]$DepthGuard,[switch]$Timing,[switch]$Sampling,[switch]$Span,[switch]$MovingGate,[switch]$TurningGate,[switch]$Direction,[switch]$EntryBounds,[switch]$BeforeEntry,[switch]$ChangingEntry,[switch]$GridEntry,[switch]$AfterReport,[switch]$FirstReport,[switch]$DeliveryMargin,[switch]$JointMargin,[switch]$DelayedChange,[switch]$Reversal,[switch]$ApproachChange,[switch]$SpeedBin,[switch]$TotalSpeed,[switch]$AgedSpeed,[switch]$UncertainSpeed,[switch]$PairedSpeed,[switch]$DiscreteSpeed,[switch]$ContinuousSpeed,[switch]$EntrySpeed,[switch]$SwitchedEntry,[switch]$RoundedGap,[switch]$RoundedPair,[switch]$PairedGap,[switch]$ChangingGap,[switch]$IntervalGap,[switch]$ThirdGap,[switch]$SharedGap,[switch]$UnevenGap,[switch]$DeliveryGap,[switch]$ReceiptGap,[switch]$JitterGap,[switch]$MiddleGap,[switch]$DelayBox,[switch]$ClosingWork,[switch]$SupportWork,[switch]$FreeCapture,[switch]$Rebound,[switch]$Pulse,[switch]$PadPulse,[switch]$Transit,[switch]$EntryPulse,[switch]$Delivery,[switch]$Receipt,[switch]$Upcoming,[switch]$Committed,[switch]$Fourth,[switch]$RecoveryCost,[switch]$Yielding,[switch]$SignalTime,[switch]$ContactPhase,[switch]$TissueLag,[switch]$RelaySupport,[switch]$BurstDemand,[switch]$BurstTiming,[switch]$PressureLag,[switch]$LagCalibration,[switch]$ContactEnergy,[switch]$NextPressure,[switch]$PressureClock,[switch]$PressureCost,[switch]$RelayCost,[switch]$BoundedCost,[switch]$LearnedCost,[switch]$EntryTransfer,[switch]$ReleaseEstimate,[switch]$ReleaseTransfer)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
if (@($Rail,$Packet,$Fine,$Return,$Response,$Occupied,$Slope,$Lateral,$Braking,$Along,$Burst,$DepthGuard,$Timing,$Sampling,$Span,$MovingGate,$TurningGate,$Direction,$EntryBounds,$BeforeEntry,$ChangingEntry,$GridEntry,$AfterReport,$FirstReport,$DeliveryMargin,$JointMargin,$DelayedChange,$Reversal,$ApproachChange,$SpeedBin,$TotalSpeed,$AgedSpeed,$UncertainSpeed,$PairedSpeed,$DiscreteSpeed,$ContinuousSpeed,$EntrySpeed,$SwitchedEntry,$RoundedGap,$RoundedPair,$PairedGap,$ChangingGap,$IntervalGap,$ThirdGap,$SharedGap,$UnevenGap,$DeliveryGap,$ReceiptGap,$JitterGap,$MiddleGap,$DelayBox,$ClosingWork,$SupportWork,$FreeCapture,$Rebound,$Pulse,$PadPulse,$Transit,$EntryPulse,$Delivery,$Receipt,$Upcoming,$Committed,$Fourth,$RecoveryCost,$Yielding,$SignalTime,$ContactPhase,$TissueLag,$RelaySupport,$BurstDemand,$BurstTiming,$PressureLag,$LagCalibration,$ContactEnergy,$NextPressure,$PressureClock,$PressureCost,$RelayCost,$BoundedCost,$LearnedCost,$EntryTransfer,$ReleaseEstimate,$ReleaseTransfer | Where-Object { $_ }).Count -gt 1) { throw 'Choose one comparison.' }
if ($EntryTransfer -or $ReleaseTransfer) {
    $method = $tests.GetType('Tunek.Checks',$true).GetMethod('EntryTransferRows',[Reflection.BindingFlags]'Static,NonPublic')
    $names = 'Pair','InitialPxPerSec','NominalMs','Restitution','BatchMs','InitialGain','Mode',
        'EntryMs','RelativeMps','History','OnsetMs','DeliveryMs','CostExamples','BoundContext',
        'BoundSamples','BoundShare','WithRelays','MinimumOnly','WithBounds','AdaptiveCost','Actual',
        'RefillJPerKg','SignalHeatJPerKg','SignalWaterMgPerKg'
    if ($ReleaseTransfer) {
        $names += 'ReleaseContext','SentIfReleased','ArrivedIfReleased','RelayedIfReleased',
            'IfReleased','ReleaseSamples','ReleaseShare','WithRelease'
    }
    foreach ($row in $method.Invoke($null,@())) {
        $result = [ordered]@{}
        for ($i=0; $i -lt $names.Length; $i++) {
            $result[$names[$i]] = if ($i -lt 10 -or
                ($row[10] -gt 0 -and ($i -lt 13 -or ($i -ge 20 -and $i -le 28) -or $row[12] -gt 0))) { $row[$i] }
        }
        [pscustomobject]$result
    }
    return
}
if ($LagCalibration) { $PressureLag = $true }
if ($ReleaseEstimate) { $LearnedCost = $true }
if ($LearnedCost) { $BoundedCost = $true }
if ($BoundedCost) { $RelayCost = $true }
if ($RelayCost) { $PressureCost = $true }
if ($PressureCost) { $PressureClock = $true }
if ($PressureClock) { $NextPressure = $true }
if ($NextPressure -or $ContactEnergy -or $Pulse -or $PadPulse -or $Transit -or $EntryPulse -or $Delivery -or $Receipt -or $Upcoming -or $Committed -or $Fourth -or $RecoveryCost -or $Yielding -or $SignalTime -or $ContactPhase -or $TissueLag -or $RelaySupport -or $BurstDemand -or $BurstTiming -or $PressureLag) {
    if ($NextPressure) {
        $which = if ($PressureClock) { 'PressureClockRows' } else { 'NextPressureRows' }
        $names = 'DelayMs','Order','ShiftMs','Position','RelativeMps','Restitution','RisingTick',
            'DeliveryTick','ToeMask','Examples','Drop','Prior','Forecast','Observed','Compared',
            'PriorMse','ForecastMse','RefillJPerKg','SignalHeatJPerKg','SignalWaterMgPerKg'
        if ($PressureClock) { $names += 'Cycle','SpanMs','Timed','TimedMse' }
        if ($PressureCost) {
            $names += 'Loaded','Incoming','CostExamples','Calibrated','Actual','LinkedExamples',
                'BiasOnly','WithPressure','PressureCompared','BeforeMse','BiasMse','PressureMse'
        }
        if ($RelayCost) {
            $names += 'FixedRelays','FixedCost','ExpectedRelays','WithRelays','CostCompared',
                'CalibratedMse','WithRelaysMse'
        }
        if ($BoundedCost) {
            $names += 'MinSent','MaxSent','ExpectedSent','MinFourth','MaxFourth','ExpectedFourth',
                'MinimumCost','WithBounds','BoundedMse'
        }
        if ($LearnedCost) {
            $names += 'BoundContext','BoundSamples','BoundShare','MinimumOnly','AdaptiveCost',
                'MinimumOnlyMse','AdaptiveMse'
        }
        if ($ReleaseEstimate) {
            $names += 'ReleaseContext','SentIfReleased','ArrivedIfReleased','RelayedIfReleased',
                'IfReleased','ReleaseSamples','ReleaseShare','WithRelease',
                'ReleasedMse','HalfReleaseMse','WithReleaseMse'
        }
    } elseif ($ContactEnergy) {
        $which = 'ContactEnergyRows'
        $names = 'DelayMs','RelativeMps','Restitution','Tick','ContactAgeMs','MeanNPerKg','EndNPerKg',
            'ClearanceM','RelativeJPerKg','ElasticJPerKg','ReturnedJPerKg','LossJPerKg','ContactHeatJPerKg',
            'RisingEmitted','RisingArrivals','RisingRelays','SignalUnits','RefillJPerKg','DebtJPerKg',
            'SignalHeatJPerKg','ExtraEvaporationMgPerKg','PendingMgPerKg','SignalWaterMgPerKg'
    } elseif ($PressureLag) {
        $which = 'PressureLagRows'
        $names = 'DelayMs','Order','ShiftMs','Position','RelativeMps','Restitution','RisingTick',
            'PositiveAtRise','AgeMs','Incoming','PriorMatching','PressureLagMs','PriorSameLag',
            'Timed','ByLag','Actual','RefillJPerKg','SignalHeatJPerKg','SignalWaterMgPerKg',
            'Compared','Matched','TimedMse','ByLagMse'
        if ($LagCalibration) { $names += 'LagShare','Calibrated','EqualMse','CalibratedMse' }
    } elseif ($BurstTiming) {
        $which = 'BurstTimingRows'
        $names = 'Order','ShiftMs','Position','RelativeMps','Restitution','RisingTick',
            'PositiveAtRise','AgeMs','Incoming','PriorMatching','Uniform','Timed','Actual',
            'RefillJPerKg','SignalHeatJPerKg','SignalWaterMgPerKg','Compared','UniformMse','TimedMse'
    } elseif ($BurstDemand) {
        $which = 'BurstDemandRows'
        $names = 'DelayMs','Reverse','Position','RelativeMps','Restitution','RisingTick',
            'PositiveAtRise','Incoming','PriorMatching','Pooled','ByPressure','Actual',
            'RefillJPerKg','SignalHeatJPerKg','SignalWaterMgPerKg','Compared','PooledMse','ByPressureMse'
    } elseif ($RelaySupport) {
        $which = 'RelaySupportRows'
        $names = 'ClosingWorkRow','Upper','Restitution','RelativeMps','EndMs','Rising','RisingWithoutPressure',
            'AllRelays','RelaysWithoutPressure','FirstLoaded','FirstInFinalBin','FirstUnloaded',
            'Cost','SignalHeatJPerKg','SignalWaterMgPerKg'
    } elseif ($TissueLag) {
        $which = 'TissueLagRows'
        $names = 'ClosingWorkRow','Upper','Restitution','RelativeMps','EndMs','Both','Neither','Added','Lost',
            'Earlier','Later','LoadedBefore','LoadedCoupled','HigherCost','LowerCost','MeanCostBefore',
            'MeanCostCoupled','MeanHeatBeforeJPerKg','MeanHeatCoupledJPerKg',
            'MeanWaterBeforeMgPerKg','MeanWaterCoupledMgPerKg'
    } elseif ($ContactPhase) {
        $which = 'ContactPhaseRows'
        $names = 'ClosingWorkRow','Upper','Restitution','RelativeMps','EndMs','Loaded','AtRelease','Separated',
            'Quiet','FirstMs','LastMs','MaxGapMm','MinCost','MaxCost','MinHeatJPerKg','MaxHeatJPerKg',
            'MinWaterMgPerKg','MaxWaterMgPerKg'
    } elseif ($SignalTime) {
        $which = 'SignalTimeRows'
        $names = 'ClosingWorkRow','Upper','Restitution','RelativeMps','EndMs','EmissionMs','ArrivalMs','RelayMs',
            'ForceAtEmission','ForceAtArrival','ForceAtRelay','BodyMm','SupportMm','BodyMps','SupportMps',
            'DeflectionMm','ClearanceMm','Cost','CostAfterRelease','SignalHeatJPerKg','SignalWaterMgPerKg',
            'PendingMgPerKg'
    } elseif ($Yielding) {
        $which = 'YieldingRows'
        $names = 'ClosingWorkRow','Upper','Restitution','RelativeMps','DurationMs','CentroidMs','PeakNPerKg',
            'ImpulseNsPerKg','MaxDeflectionMm','ResidualMm','ImpactHeatJPerKg','CoolingEquivalentMgPerKg',
            'SymmetricFirstMs','YieldingFirstMs','SymmetricCost','YieldingCost',
            'SymmetricPendingMgPerKg','YieldingPendingMgPerKg','SymmetricSignalHeatJPerKg','YieldingSignalHeatJPerKg',
            'SymmetricSignalWaterMgPerKg','YieldingSignalWaterMgPerKg'
    } elseif ($RecoveryCost) {
        $which = 'RecoveryCostRows'
        $names = 'ClosingWorkRow','Upper','DurationMs','RelativeMps','ImpactHeatJPerKg','CoolingEquivalentMgPerKg',
            'CostAt20','Emissions','Arrivals','Relays','CostAt128','OutstandingJPerKg','PendingMgPerKg',
            'ExtraInputJPerKg','ExtraHeatJPerKg','ExtraWaterMgPerKg','FutureInputJPerKg','FutureProductionMgPerKg',
            'FutureEvaporationMgPerKg','FutureHeatJPerKg','FutureWaterMgPerKg',
            'OutstandingAt20JPerKg','PendingAt20MgPerKg','FutureInputAt20JPerKg','FutureHeatAt20JPerKg',
            'FutureWaterAt20MgPerKg'
    } elseif ($Fourth) {
        $which = 'FourthRows'
        $names = 'ClosingWorkRow','Upper','DurationMs','RelativeMps','HeatJPerKg','CoolingEquivalentMgPerKg',
            'FirstMs','RequiredRising','PossibleRising','ActualRising','MinArrivals','MaxArrivals','Arrivals',
            'MinPulses','MaxPulses','Pulses','MinPartialCost','MaxPartialCost','PartialCost'
    } elseif ($Committed) {
        $which = 'CommittedRows'
        $names = 'FirstFoot','Trial','ElapsedMs','InFlight','FirstDelayMs','Support','MemoryEnd',
            'PrefixMs','FirstInPrefixMs','LaterSupport','ProjectedEnd','DueArrivals','DueRelays',
            'CommittedCost','RemainingCost'
    } elseif ($Upcoming) {
        $which = 'UpcomingRows'
        $names = 'FirstFoot','Trial','ElapsedMs','InFlight','FirstDelayMs','Support','NearMs',
            'NearProbability','EndProbability','DueFromQueue','MeasuredIncoming','RemainingCost'
    } elseif ($Receipt) {
        $which = 'ReceiptRows'
        $names = 'PacketMs','FirstFoot','Trial','OpeningMs','OtherDurationMs','OtherStartMs','InFlight',
            'FirstDelayMs','BufferedMs','AlreadySeen','Prior','Surviving','OriginalLoss','ConditionalLoss',
            'Scored','AlreadySeenTotal','OriginalCost','FutureCost','Incoming','Emitted','Arrived','Relayed'
    } elseif ($Delivery) {
        $which = 'DeliveryRows'
        $names = 'StepMs','PhaseMs','ShortPulseFoot','OtherDurationMs','OtherOffsetMs','Mode',
            'ShortImpulseNsPerKg','OtherImpulseNsPerKg','SingleOpening','JointOpening','InFlight',
            'DelayMs','RisingEmitted','RisingArrived','RisingRelayed','RelativeCost','WidestMs',
            'BetweenPoints','FromMeans'
    } elseif ($Transit) {
        $which = 'TransitRows'
        $names = 'LeadingFoot','Changed','Window','OtherDurationMs','OtherStartMs','InFlight',
            'FirstDelayMs','PendingRising','Emitted','Arrived','Relayed','RelativeCost',
            'PooledLoss','TransitLoss','RecentLoss','Scored'
    } elseif ($EntryPulse) {
        $which = 'EntryPulseRows'
        $names = 'ClosingWorkRow','Upper','DurationMs','RelativeMps','ImpulseNsPerKg','HeatJPerKg',
            'CoolingEquivalentMgPerKg','PeakStrain','Pulses','FirstMs'
    } elseif ($Pulse) {
        $which = 'PulseRows'
        $names = 'ClosingWorkRow','Restitution','DurationMs','MinRelativeMps','MaxRelativeMps',
            'MinImpulseNsPerKg','MaxImpulseNsPerKg','MinPeakNPerKg','MaxPeakNPerKg',
            'MinHeatJPerKg','MaxHeatJPerKg','MinCoolingEquivalentMgPerKg','MaxCoolingEquivalentMgPerKg'
    } else {
        $which = 'PadPulseRows'
        $names = 'DurationMs','EndMs','MeanNPerKg','Strain','Tonic','Rising','Falling',
            'OtherTonic','OtherRising','OtherFalling'
    }
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod($which, [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $method.Invoke($null, @())) {
        $result = [ordered]@{}
        for ($i=0; $i -lt $names.Length; $i++) {
            $result[$names[$i]] = if (($ReleaseEstimate -and $row[6] -eq 0 -and $i -ge 59 -and $i -le 63) -or
                ($ReleaseEstimate -and $row[26] -eq 0 -and $i -ge 64 -and $i -le 66) -or
                ($ReleaseEstimate -and $row[40] -eq 0 -and $i -ge 67) -or
                ($LearnedCost -and $row[26] -eq 0 -and $i -ge 52 -and $i -le 56) -or
                ($LearnedCost -and $row[40] -eq 0 -and $i -in 57,58) -or
                ($BoundedCost -and $row[6] -eq 0 -and $i -in 43,44,46,47,49) -or
                ($BoundedCost -and $row[26] -eq 0 -and $i -in 45,48,50) -or
                ($BoundedCost -and $row[7]-$row[6] -gt 28 -and $i -in 46,47,48) -or
                ($BoundedCost -and $row[40] -eq 0 -and $i -eq 51) -or
                ($RelayCost -and $row[6] -eq 0 -and $i -in 36,37) -or
                ($RelayCost -and $row[26] -eq 0 -and $i -in 38,39) -or
                ($RelayCost -and $row[40] -eq 0 -and $i -in 41,42) -or
                ($PressureCost -and $row[6] -eq 0 -and $i -in 24,25,26,27,28) -or
                ($PressureCost -and $row[26] -eq 0 -and $i -eq 27) -or
                ($PressureCost -and $row[29] -lt 0 -and $i -eq 29) -or
                ($PressureCost -and $row[29] -le 0 -and $i -in 30,31) -or
                ($PressureCost -and $row[32] -eq 0 -and $i -in 33,34,35) -or
                ($PressureClock -and $row[8] -eq 0 -and $i -eq 21) -or
                ($PressureClock -and $row[9] -eq 0 -and $i -eq 22) -or
                ($PressureClock -and $row[14] -eq 0 -and $i -eq 23) -or
                ($NextPressure -and $row[6] -eq 0 -and $i -in 6,7,17,18,19) -or
                ($NextPressure -and $row[8] -eq 0 -and $i -ge 9 -and $i -le 13) -or
                ($NextPressure -and $row[9] -eq 0 -and $i -in 11,12) -or
                ($NextPressure -and $row[14] -eq 0 -and $i -in 15,16) -or
                ($PressureLag -and $row[6] -eq 0 -and $i -ge 6 -and $i -le 18) -or
                ($LagCalibration -and $row[10] -eq 0 -and $i -in 23,24) -or
                ($LagCalibration -and $row[19] -eq 0 -and $i -in 25,26) -or
                ($PressureLag -and $row[10] -eq 0 -and $i -in 13,14) -or
                ($PressureLag -and $row[19] -eq 0 -and $i -in 21,22) -or
                ($BurstTiming -and $row[5] -eq 0 -and $i -ge 5 -and $i -le 15) -or
                ($BurstTiming -and $row[9] -eq 0 -and $i -in 10,11) -or
                ($BurstTiming -and $row[16] -eq 0 -and $i -in 17,18) -or
                ($BurstDemand -and $row[5] -eq 0 -and $i -ge 5 -and $i -le 14) -or
                ($BurstDemand -and $row[8] -eq 0 -and $i -in 9,10) -or
                ($BurstDemand -and $row[15] -eq 0 -and $i -in 16,17) -or
                (($Upcoming -or $Committed) -and $i -ge 5 -and $row[$i] -eq -1) -or
                ($Receipt -and $i -ge 11 -and $row[$i] -eq -1) -or
                ($Transit -and $row[$i] -eq -1 -and $i -ge 12) -or
                ($Fourth -and $i -eq 6 -and $row[$i] -eq 0) -or
                ($Yielding -and $i -in 12,13 -and $row[$i] -eq 0) -or
                ($ContactPhase -and $i -in 9,10,11 -and $row[8] -eq 8) -or
                ($SignalTime -and $i -in 5,6,7 -and $row[$i] -eq 0) -or
                ($SignalTime -and $i -in 8,9 -and $row[$i-3] -eq 0) -or
                ($SignalTime -and $i -ge 10 -and $i -le 16 -and $row[7] -eq 0) -or
                ($EntryPulse -and $i -eq 9 -and $row[$i] -eq 0) -or
                ($Delivery -and (($i -eq 10 -and $row[$i] -lt 0) -or ($i -eq 11 -and $row[$i] -eq 0)))) { $null }
                elseif ($Delivery -and $i -eq 5) { @('Point','Interval','Packet')[[int]$row[$i]] }
                else { $row[$i] }
        }
        [pscustomobject]$result
    }
    return
}
if ($Rebound) {
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod('ReboundRows', [Reflection.BindingFlags]'Static,NonPublic')
    $names = 'ClosingWorkRow','Restitution','SupportMps','MinRelativeMps','MaxRelativeMps',
        'BodyAtMinSpeedMps','BodyAtMaxSpeedMps','SupportAtMinSpeedMps','SupportAtMaxSpeedMps',
        'BodyAtMinSpeedJPerKg','BodyAtMaxSpeedJPerKg','SupportAtMinSpeedJPerKg','SupportAtMaxSpeedJPerKg',
        'MinBodyDeltaJPerKg','MaxBodyDeltaJPerKg','RelativeSpeedAtPeakMps','MinLossJPerKg','MaxLossJPerKg',
        'MinHeatJPerKg','MaxHeatJPerKg','MinCoolingEquivalentMgPerKg','MaxCoolingEquivalentMgPerKg'
    foreach ($row in $method.Invoke($null, @())) {
        $result = [ordered]@{}
        for ($i=0; $i -lt $names.Length; $i++) { $result[$names[$i]] = $row[$i] }
        [pscustomobject]$result
    }
    return
}
if ($FreeCapture) {
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod('FreeCaptureRows', [Reflection.BindingFlags]'Static,NonPublic')
    $names = 'ClosingWorkRow','MassRatio','SupportMps','MinRelativeMps','MaxRelativeMps',
        'MinFinalMps','MaxFinalMps','BodyAtMinSpeedJPerKg','BodyAtMaxSpeedJPerKg',
        'SupportAtMinSpeedJPerKg','SupportAtMaxSpeedJPerKg','MinBodyDeltaJPerKg','MaxBodyDeltaJPerKg',
        'RelativeSpeedAtPeakMps','MinLossJPerKg','MaxLossJPerKg','MinHeatJPerKg','MaxHeatJPerKg',
        'MinCoolingEquivalentMgPerKg','MaxCoolingEquivalentMgPerKg'
    foreach ($row in $method.Invoke($null, @())) {
        $result = [ordered]@{}
        for ($i=0; $i -lt $names.Length; $i++) { $result[$names[$i]] = $row[$i] }
        [pscustomobject]$result
    }
    return
}
if ($SupportWork) {
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod('SupportWorkRows', [Reflection.BindingFlags]'Static,NonPublic')
    $names = 'ClosingWorkRow','SupportMps','MinRelativeMps','MaxRelativeMps','SupplyAtMinSpeedJPerKg',
        'SupplyAtMaxSpeedJPerKg','MinGroundDeltaJPerKg','MaxGroundDeltaJPerKg','RelativeSpeedAtPeakMps',
        'MinDissipatedJPerKg','MaxDissipatedJPerKg','MinHeatJPerKg','MaxHeatJPerKg',
        'MinCoolingEquivalentMgPerKg','MaxCoolingEquivalentMgPerKg'
    foreach ($row in $method.Invoke($null, @())) {
        $result = [ordered]@{}
        for ($i=0; $i -lt $names.Length; $i++) { $result[$names[$i]] = $row[$i] }
        [pscustomobject]$result
    }
    return
}
if ($ClosingWork) {
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod('ClosingWorkRows', [Reflection.BindingFlags]'Static,NonPublic')
    $names = 'DirectionX','Hz','GapGridPx','OldestPx','PreviousPx','ReportedPx','LatestIntervalMs',
        'EarlierIntervalMs','SlowingPxPerSec2','AgeMs','EarliestFromNowMs','LatestFromNowMs',
        'MinimumPxPerSec','MaximumPxPerSec','MinNormalJPerKg','MaxNormalJPerKg','MinHeatJPerKg',
        'MaxHeatJPerKg','MinOtherJPerKg','MaxOtherJPerKg','MinCoolingEquivalentMgPerKg','MaxCoolingEquivalentMgPerKg'
    foreach ($row in $method.Invoke($null, @())) {
        $result = [ordered]@{}
        for ($i=0; $i -lt $names.Length; $i++) { $result[$names[$i]] = $row[$i] }
        [pscustomobject]$result
    }
    return
}
if ($DelayBox -or $MiddleGap -or $JitterGap -or $ReceiptGap -or $DeliveryGap -or $UnevenGap -or $SharedGap -or $ThirdGap -or $IntervalGap -or $ChangingGap -or $PairedGap -or $RoundedPair -or $RoundedGap -or $SwitchedEntry -or $EntrySpeed -or $ContinuousSpeed -or $DiscreteSpeed -or $PairedSpeed -or $UncertainSpeed -or $AgedSpeed -or $TotalSpeed -or $SpeedBin -or $ApproachChange) {
    $name = if ($DelayBox) { 'DelayBoxRows' } elseif ($MiddleGap) { 'MiddleGapRows' } elseif ($JitterGap) { 'JitterGapRows' } elseif ($ReceiptGap) { 'ReceiptGapRows' } elseif ($DeliveryGap) { 'DeliveryGapRows' } elseif ($UnevenGap) { 'UnevenGapRows' } elseif ($SharedGap) { 'SharedGapRows' } elseif ($ThirdGap) { 'ThirdGapRows' } elseif ($IntervalGap) { 'IntervalGapRows' } elseif ($ChangingGap) { 'ChangingGapRows' } elseif ($PairedGap) { 'PairedGapRows' } elseif ($RoundedPair) { 'RoundedPairRows' } elseif ($RoundedGap) { 'RoundedGapRows' } elseif ($SwitchedEntry) { 'SwitchedEntryRows' } elseif ($EntrySpeed) { 'EntrySpeedRows' } elseif ($ContinuousSpeed) { 'ContinuousSpeedRows' } elseif ($DiscreteSpeed) { 'DiscreteSpeedRows' } elseif ($PairedSpeed) { 'PairedSpeedRows' } elseif ($UncertainSpeed) { 'UncertainSpeedRows' } elseif ($AgedSpeed) { 'AgedSpeedRows' } elseif ($TotalSpeed) { 'TotalSpeedRows' } elseif ($SpeedBin) { 'SpeedBinRows' } else { 'ApproachChangeRows' }
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod($name, [Reflection.BindingFlags]'Static,NonPublic')
    if ($DeliveryGap -or $ReceiptGap -or $JitterGap -or $MiddleGap -or $DelayBox) {
        $classes = 'InitialContactPossible','AlreadyCrossed','PossiblyCrossed','Upcoming','Beyond','Unresolved'
        $names = 'DirectionX','Hz','GapGridPx','OldestPx','PreviousPx','ReportedPx','LatestIntervalMs',
            'EarlierIntervalMs','SlowingPxPerSec2','LowerPx','UpperPx','LowerPxPerSec','UpperPxPerSec',
            'AgeMs','AgeErrorMs','EarliestFromCaptureMs','LatestFromCaptureMs','ExactAge','RoundedAge',
            'EarliestFromNowMs','LatestFromNowMs','MinimumPxPerSec','MaximumPxPerSec'
        if ($JitterGap -or $MiddleGap -or $DelayBox) {
            $names = $names[0..8] + @('AgeMs','AgeErrorMs','FeasibleMask','CommonLag','SeparateLags',
                'EarliestFromNowMs','LatestFromNowMs','MinimumPxPerSec','MaximumPxPerSec')
        }
        if ($MiddleGap) {
            $names[12] = 'EndpointDelays'
            $names[13] = 'ThreeDelays'
            $names += 'EndpointFirstMs','EndpointLastMs','EndpointMinPxPerSec','EndpointMaxPxPerSec'
        }
        if ($DelayBox) {
            $names[11] = 'DiscreteFeasibleMask'
            $names[12] = 'DiscreteClass'
            $names[13] = 'IntervalClass'
            $names += 'DiscreteFirstMs','DiscreteLastMs','DiscreteMinPxPerSec','DiscreteMaxPxPerSec',
                'Cells','MaxDelayMs','FirstShiftMs','LastShiftMs'
        }
        if ($ReceiptGap) {
            $names[17] = 'WithoutDelay'
            $names[18] = 'WithDelay'
            $names += 'MaxReceiptDelayMs','MinimumAgeMs','MaximumAgeMs'
        }
    }
    foreach ($row in $method.Invoke($null, @())) {
        if ($JitterGap -or $MiddleGap -or $DelayBox) {
            $result = [ordered]@{}
            for ($i = 0; $i -lt $names.Length; $i++) {
                $result[$names[$i]] = if ($i -in 12,13) { $classes[[int]$row[$i]] } else { $row[$i] }
            }
            [pscustomobject]$result
            continue
        }
        if ($DeliveryGap -or $ReceiptGap) {
            $result = [ordered]@{}
            for ($i = 0; $i -lt $names.Length; $i++) {
                $result[$names[$i]] = if ($i -in 17,18) { $classes[[int]$row[$i]] }
                    elseif ($i -gt 18 -and $row[$i] -lt 0) { $null }
                    else { $row[$i] }
            }
            [pscustomobject]$result
            continue
        }
        $result = [ordered]@{
            DirectionX = [int]$row[0]
            Hz = [int]$row[1]
            GridPx = $row[2]
            InitialClosingPxPerSec = $row[3]
            InitialSlowingPxPerSec2 = $row[4]
            NominalTimeMs = $row[5]
            FirstPerturbationPxPerSec2 = $row[6]
            ExtraDelayMs = $row[7]
            SwitchFraction = $row[8]
            ApproachChangePxPerSec2 = $row[9]
            ReferenceClosingPxPerSec = $row[10]
            PerchOnlyFloorPx = $row[11]
            JointFloorPx = $row[12]
            ReferenceGapPx = $row[13]
            PerchOnlyRule = [bool]$row[14]
            JointRule = [bool]$row[15]
        }
        if ($UnevenGap -or $SharedGap -or $ThirdGap -or $IntervalGap -or $ChangingGap -or $PairedGap -or $RoundedGap -or $RoundedPair) {
            $result['GapGridPx'] = $row[16]
            $result['ReportedPx'] = $row[17]
            $result['LowerPx'] = $row[18]
            $result['UpperPx'] = $row[19]
            $result['Crossing'] = @('Certain','Beyond','PossibleContact','Uncertain')[[int]$row[20]]
            $names = 'EarliestMs','LatestMs','MinimumPxPerSec','MaximumPxPerSec'
            for ($k = 0; $k -lt $names.Length; $k++) {
                $result[$names[$k]] = $(if ($row[21+$k] -ge 0) { $row[21+$k] })
            }
        }
        if ($ChangingGap) {
            $result['PriorSlowingMarginPxPerSec2'] = 400
            $result['ExtraSpeedMarginPxPerSec'] = 0.2 * $row[25]
        }
        if ($IntervalGap) {
            $result['IntervalErrorMs'] = $row[31]
            $result['ShortestMs'] = $row[25] - $row[31]
            $result['LongestMs'] = $row[25] + $row[31]
        }
        if ($UnevenGap) {
            $result['EarlierMs'] = $row[41]
            $result['EqualIntervals'] = @('Certain','Beyond','PossibleContact','Uncertain')[[int]$row[36]]
        }
        if ($SharedGap) {
            $result['IndependentHistory'] = @('Certain','Beyond','PossibleContact','Uncertain')[[int]$row[36]]
            $result['PriorLowerPx'] = $row[37]
            $result['PriorUpperPx'] = $row[38]
            $result['PriorLowerPxPerSec'] = $row[39]
            $result['PriorUpperPxPerSec'] = $row[40]
        }
        if ($UnevenGap -or $SharedGap -or $ThirdGap) {
            $result['OldestGapPx'] = $row[31]
            $result['OldestReportPx'] = $row[32]
            $result['WithoutThird'] = @('Certain','Beyond','PossibleContact','Uncertain')[[int]$row[33]]
            $result['OriginalLowerPx'] = $row[34]
            $result['OriginalUpperPx'] = $row[35]
        }
        if ($UnevenGap -or $SharedGap -or $ThirdGap -or $IntervalGap -or $ChangingGap -or $PairedGap) {
            $result['LookbackMs'] = $row[25]
            $result['PreviousGapPx'] = $row[26]
            $result['PreviousReportPx'] = $row[27]
            $result['LowerPxPerSec'] = $row[28]
            $result['UpperPxPerSec'] = $row[29]
            $result['IndependentMaximumPxPerSec'] = $(if ($row[30] -ge 0) { $row[30] })
        }
        if ($RoundedPair) {
            $result['SpeedGridPxPerSec'] = $row[25]
            $result['ReportedPxPerSec'] = $row[26]
            $result['LowerPxPerSec'] = $row[27]
            $result['UpperPxPerSec'] = $row[28]
            $result['WithExactSpeed'] = @('Certain','Beyond','PossibleContact','Uncertain')[[int]$row[29]]
        }
        if ($SwitchedEntry) {
            $result['ReversalMs'] = 3
            $names = 'NeutralMs','NeutralPxPerSec','EarliestMs','LatestMs','MinimumPxPerSec','MaximumPxPerSec','ActualMs','ActualPxPerSec'
            for ($k = 0; $k -lt $names.Length; $k++) {
                $result[$names[$k]] = $(if ($row[18+$k] -ge 0) { $row[18+$k] })
            }
        }
        if ($EntrySpeed) {
            $result['GapAt10MsPx'] = $row[16]
            $result['ClosingAt10MsPxPerSec'] = $row[17]
            $result['EntryMs'] = $(if ($row[18] -ge 0) { $row[18] })
            $result['EntryPxPerSec'] = $(if ($row[19] -ge 0) { $row[19] })
        }
        if ($ContinuousSpeed) {
            for ($k = 0; $k -lt 2; $k++) {
                $base = 16 + 21 * $k
                $width = if ($k -eq 0) { 1 } else { 4 }
                $result['Width' + $width + 'EndFloor'] = $row[$base]
                for ($j = 0; $j -lt 5; $j++) {
                    $label = 'Width' + $width + 'AgeUs' + (4000 + 500 * $j)
                    $result[$label + 'One'] = $row[$base + 1 + 4 * $j]
                    $result[$label + 'Eight'] = $row[$base + 2 + 4 * $j]
                    $result[$label + 'Sixteen'] = $row[$base + 3 + 4 * $j]
                    $result[$label + 'Known'] = $row[$base + 4 + 4 * $j]
                }
            }
        }
        if ($DiscreteSpeed) {
            for ($k = 0; $k -lt 6; $k++) {
                $width = if ($k -lt 3) { 1 } else { 4 }
                $label = 'Width' + $width + 'Age' + (4 + $k % 3)
                $result[$label + 'EndFloor'] = $row[16 + 5 * $k]
                $result[$label + 'JointFloor'] = $row[17 + 5 * $k]
                $result[$label + 'FixedFloor'] = $row[18 + 5 * $k]
                $result[$label + 'KnownFloor'] = $row[19 + 5 * $k]
                $result[$label + 'Candidates'] = [int]$row[20 + 5 * $k]
            }
        }
        if ($PairedSpeed) {
            for ($k = 0; $k -lt 4; $k++) {
                $label = 'Width' + (1 -shl $k)
                $result[$label + 'EarlierFloor'] = $row[16 + 3 * $k]
                $result[$label + 'LatestFloor'] = $row[17 + 3 * $k]
                $result[$label + 'PairedFloor'] = $row[18 + 3 * $k]
            }
        }
        if ($UncertainSpeed) {
            for ($k = 0; $k -lt 6; $k++) {
                $width = if ($k -lt 3) { 1 } else { 4 }
                $label = 'Width' + $width + 'Age' + (4 + $k % 3)
                $result[$label + 'Reading'] = $row[16 + 3 * $k]
                $result[$label + 'Floor'] = $row[17 + 3 * $k]
                $result[$label + 'FixedFloor'] = $row[18 + 3 * $k]
            }
        }
        if ($SpeedBin -or $TotalSpeed -or $AgedSpeed) {
            $result.Floor1 = $row[16]
            $result.Accept1 = [bool]$row[17]
            $result.Floor2 = $row[18]
            $result.Accept2 = [bool]$row[19]
            $result.Floor4 = $row[20]
            $result.Accept4 = [bool]$row[21]
            $result.Floor8 = $row[22]
            $result.Accept8 = [bool]$row[23]
            if ($AgedSpeed) {
                $result.RequestedAgeMs = $row[24]
                $result.ActualAgeMs = $row[25]
                $result.IgnoredAgeFloor1 = $row[26]
                $result.IgnoredAgeFloor2 = $row[27]
                $result.IgnoredAgeFloor4 = $row[28]
                $result.IgnoredAgeFloor8 = $row[29]
            }
        }
        [pscustomobject]$result
    }
    return
}
if ($Reversal) {
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod('ReversalRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $method.Invoke($null, @())) {
        [pscustomobject]@{
            DirectionX = [int]$row[0]
            Hz = [int]$row[1]
            GridPx = $row[2]
            InitialClosingPxPerSec = $row[3]
            InitialSlowingPxPerSec2 = $row[4]
            NominalTimeMs = $row[5]
            FirstPerturbationPxPerSec2 = $row[6]
            ExtraDelayMs = $row[7]
            SwitchFraction = $row[8]
            DeliverySec = $row[9]
            SingleChangeFloorPx = $row[10]
            ReversalFloorPx = $row[11]
            ReferenceGapPx = $row[12]
            Available = [bool]$row[13]
            SingleChangeRule = [bool]$row[14]
            ReversalRule = [bool]$row[15]
        }
    }
    return
}
if ($DelayedChange) {
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod('DelayedChangeRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $method.Invoke($null, @())) {
        [pscustomobject]@{
            DirectionX = [int]$row[0]
            Hz = [int]$row[1]
            GridPx = $row[2]
            InitialClosingPxPerSec = $row[3]
            InitialSlowingPxPerSec2 = $row[4]
            NominalTimeMs = $row[5]
            ActualChangePxPerSec2 = $row[6]
            ExtraDelayMs = $row[7]
            OnsetFraction = $row[8]
            DeliverySec = $row[9]
            OriginalFloorPx = $row[10]
            BoundedFloorPx = $row[11]
            ReferenceGapPx = $row[12]
            Available = [bool]$row[13]
            ImmediateOnsetRule = [bool]$row[14]
            UnknownOnsetRule = [bool]$row[15]
        }
    }
    return
}
if ($JointMargin) {
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod('JointMarginRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $method.Invoke($null, @())) {
        [pscustomobject]@{
            DirectionX = [int]$row[0]
            Hz = [int]$row[1]
            GridPx = $row[2]
            InitialClosingPxPerSec = $row[3]
            InitialSlowingPxPerSec2 = $row[4]
            NominalTimeMs = $row[5]
            ActualChangePxPerSec2 = $row[6]
            ExtraDelayMs = $row[7]
            ThreePointGapPx = $row[8]
            JointLowerGapPx = $row[9]
            Available = [bool]$row[10]
            EarlierWithMargin = [bool]$row[11]
            EarlierWithJointMargin = [bool]$row[12]
            AtOrAfterCrossing = [bool]$row[13]
            ReferenceGapPx = $row[14]
            FrozenClosingPxPerSec = $row[15]
            ProposedClosingPxPerSec = $row[16]
            ReferenceClosingPxPerSec = $row[17]
        }
    }
    return
}
if ($DeliveryMargin) {
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod('DeliveryMarginRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $method.Invoke($null, @())) {
        [pscustomobject]@{
            DirectionX = [int]$row[0]
            Hz = [int]$row[1]
            GridPx = $row[2]
            InitialClosingPxPerSec = $row[3]
            InitialSlowingPxPerSec2 = $row[4]
            NominalTimeMs = $row[5]
            ActualChangePxPerSec2 = $row[6]
            ExtraDelayMs = $row[7]
            DeliverySec = $row[8]
            LowerGapPx = $row[9]
            EarlierThanForecasts = [bool]$row[10]
            EarlierWithMargin = [bool]$row[11]
            AtOrAfterCrossing = [bool]$row[12]
            ReferenceGapPx = $row[13]
            FrozenClosingPxPerSec = $row[14]
            ProposedClosingPxPerSec = $row[15]
            ReferenceClosingPxPerSec = $row[16]
        }
    }
    return
}
if ($FirstReport) {
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod('FirstReportRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $method.Invoke($null, @())) {
        [pscustomobject]@{
            DirectionX = [int]$row[0]
            Hz = [int]$row[1]
            GridPx = $row[2]
            InitialClosingPxPerSec = $row[3]
            InitialSlowingPxPerSec2 = $row[4]
            NominalTimeMs = $row[5]
            ActualChangePxPerSec2 = $row[6]
            ReportSeconds = $row[7]
            LowerPxPerSec2 = $row[8]
            UpperPxPerSec2 = $row[9]
            MinimumChangePxPerSec2 = $row[10]
            FrozenTimeSec = $row[11]
            UpdatedTimeSec = $row[12]
            ReferenceTimeSec = $row[13]
            FrozenClosingPxPerSec = $row[14]
            UpdatedClosingPxPerSec = $row[15]
            ReferenceClosingPxPerSec = $row[16]
        }
    }
    return
}
if ($AfterReport) {
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod('AfterReportRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $method.Invoke($null, @())) {
        [pscustomobject]@{
            DirectionX = [int]$row[0]
            Hz = [int]$row[1]
            GridPx = $row[2]
            InitialClosingPxPerSec = $row[3]
            InitialSlowingPxPerSec2 = $row[4]
            NominalTimeMs = $row[5]
            ActualGapPx = $row[6]
            AddedSupportPxPerSec2 = $row[7]
            Samples = [int]$row[8]
            MeasuredGapPx = $row[9]
            FittedClosingPxPerSec = $row[10]
            FittedSlowingPxPerSec2 = $row[11]
            FrozenTimeSec = $row[12]
            FrozenClosingPxPerSec = $row[13]
            InformedTimeSec = $row[14]
            InformedClosingPxPerSec = $row[15]
            ReferenceTimeSec = $row[16]
            ReferenceClosingPxPerSec = $row[17]
        }
    }
    return
}
if ($GridEntry) {
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod('GridEntryRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $method.Invoke($null, @())) {
        [pscustomobject]@{
            InitialPxPerSec = $row[0]
            WithDepth = [bool]$row[1]
            PeakAlongPx = $row[2]
            DirectionX = [int]$row[3]
            GridPx = $row[4]
            Hz = [int]$row[5]
            FrameOffset = $row[6]
            IssuedAt = $row[7]
            GapPx = $row[8]
            ShortDecelerationPxPerSec2 = $row[9]
            RoundingRadiusPxPerSec2 = $row[10]
            Samples = [int]$row[11]
            AdjustedGapPx = $row[12]
            ClosingPxPerSec = $row[13]
            DecelerationPxPerSec2 = $row[14]
            FixedSeconds = $row[15]
            ShortSeconds = $row[16]
            AdjustedSeconds = $row[17]
            ReferenceSeconds = $row[18]
            ShortClosingPxPerSec = $row[19]
            AdjustedClosingPxPerSec = $row[20]
            ReferenceClosingPxPerSec = $row[21]
        }
    }
    return
}
if ($ChangingEntry) {
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod('ChangingEntryRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $method.Invoke($null, @())) {
        [pscustomobject]@{
            InitialPxPerSec = $row[0]
            WithDepth = [bool]$row[1]
            PeakAlongPx = $row[2]
            DirectionX = [int]$row[3]
            GridPx = $row[4]
            Hz = [int]$row[5]
            FrameOffset = $row[6]
            IssuedAt = $row[7]
            GapPx = $row[8]
            ClosingPxPerSec = $row[9]
            DecelerationPxPerSec2 = $row[10]
            FixedSeconds = $row[11]
            ChangingSeconds = $row[12]
            ReferenceSeconds = $row[13]
            ForecastClosingPxPerSec = $row[14]
            ReferenceClosingPxPerSec = $row[15]
            Bracketed = [bool]$row[16]
        }
    }
    return
}
if ($BeforeEntry) {
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod('BeforeEntryRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $method.Invoke($null, @())) {
        [pscustomobject]@{
            InitialPxPerSec = $row[0]
            WithDepth = [bool]$row[1]
            PeakAlongPx = $row[2]
            DirectionX = [int]$row[3]
            GridPx = $row[4]
            Hz = [int]$row[5]
            FrameOffset = $row[6]
            IssuedAt = $row[7]
            PreviousDistance = $row[8]
            OutsideDistance = $row[9]
            InsideDistance = $row[10]
            TwoPointSpeed = $row[11]
            FittedSpeed = $row[12]
            TwoPointSeconds = $row[13]
            ForecastSeconds = $row[14]
            ReferenceSeconds = $row[15]
            ReferenceClosingSpeed = $row[16]
            RetrospectiveSeconds = $row[17]
            Bracketed = [bool]$row[18]
            ReferenceDistanceAtIssue = $row[19]
            DistanceErrorSeconds = $row[20]
            SpeedErrorSeconds = $row[21]
        }
    }
    return
}
if ($EntryBounds) {
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod('EntryBoundsRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $method.Invoke($null, @())) {
        $values = [ordered]@{
            InitialPxPerSec = $row[0]
            WithDepth = [bool]$row[1]
            PeakAlongPx = $row[2]
            DirectionX = [int]$row[3]
            GridPx = $row[4]
            Hz = [int]$row[5]
            FrameOffset = $row[6]
            ReferenceSeconds = $row[7]
            ReferenceVx = $row[8]
            Bracketed = [bool]$row[9]
        }
        $i = 10
        foreach ($name in 'FrameEndSeconds','DistanceBefore','DistanceAfter','EarliestSeconds','LatestSeconds',
            'WholeMinVx','WholeMaxVx','EntryMinVx','EntryMaxVx') {
            $values[$name] = if ($row[9]) { $row[$i] } else { $null }
            $i++
        }
        [pscustomobject]$values
    }
    return
}
if ($Direction) {
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod('DirectionRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $method.Invoke($null, @())) {
        [pscustomobject]@{
            InitialPxPerSec = $row[0]
            WithDepth = [bool]$row[1]
            PeakAlongPx = $row[2]
            DirectionX = [int]$row[3]
            GridPx = $row[4]
            Hz = [int]$row[5]
            FrameOffset = $row[6]
            EntrySeconds = $row[7]
            EstimatedSeconds = $row[8]
            ActualSupportPxPerSec = $row[9]
            FitSupportPxPerSec = $row[10]
            Bracketed = [bool]$row[11]
            SupportedSign = if ($row[12] -ne 0) { [int]$row[12] } else { $null }
            FrameEndSeconds = $row[13]
        }
    }
    return
}
if ($MovingGate -or $TurningGate) {
    $name = if ($TurningGate) { 'TurningGateRows' } else { 'MovingGateRows' }
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod($name, [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $method.Invoke($null, @())) {
        $values = [ordered]@{
            InitialPxPerSec = $row[0]
            WithDepth = [bool]$row[1]
            SupportAlongPxPerSec = if ($TurningGate) { $row[15] } else { $row[2] }
            DirectionX = [int]$row[3]
            OriginalBoundarySeconds = $row[4]
            MovingBoundarySeconds = $row[5]
            LateBoundarySeconds = $row[6]
            BirdAlongRadiusPxPerSec = $row[7]
            ClosingPxPerSec = $row[8]
            GridPx = $row[9]
            Hz = [int]$row[10]
            FrameOffset = $row[11]
            SampledEntrySeconds = $row[12]
            ChordClosingPxPerSec = $row[13]
            FitClosingPxPerSec = $row[14]
        }
        if ($TurningGate) {
            $values['PeakAlongPx'] = $row[2]
            $values['SupportMean25msPxPerSec'] = $row[16]
            $values['FitSupportPxPerSec'] = $row[17]
        }
        [pscustomobject]$values
    }
    return
}
if ($Sampling -or $Span) {
    $name = if ($Span) { 'GateSpanRows' } else { 'GateSamplingRows' }
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod($name, [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $method.Invoke($null, @())) {
        $values = [ordered]@{
            InitialPxPerSec = $row[0]
            DirectionX = [int]$row[1]
            WithDepth = [bool]$row[2]
            ReportSeconds = $row[3]
            ShiftPx = $row[4]
            Hz = [int]$row[5]
            FrameOffset = $row[6]
            FixedSeconds = $row[7]
            ShiftedSeconds = $row[8]
            FixedPxPerSec = $row[9]
            ShiftedPxPerSec = $row[10]
            ShiftedAtFixedTimePxPerSec = $row[11]
            ChordDeltaMs = 1000*($row[13]-$row[12])
            ChordDeltaPxPerSec = $row[15]-$row[14]
            QuadraticDeltaMs = 1000*($row[17]-$row[16])
            QuadraticDeltaPxPerSec = $row[19]-$row[18]
            GridPx = $row[20]
        }
        if ($Span) {
            $values['Delta50msPxPerSec'] = $row[22]-$row[21]
            $values['Delta75msPxPerSec'] = $row[24]-$row[23]
        }
        [pscustomobject]$values
    }
    return
}
if ($Timing) {
    $method = $tests.GetType('Tunek.Checks', $true).GetMethod('RevisedTimingRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $method.Invoke($null, @())) {
        [pscustomobject]@{
            InitialPxPerSec = $row[0]
            DirectionX = [int]$row[1]
            WithDepth = [bool]$row[2]
            ReportSeconds = $row[3]
            ShiftPx = $row[4]
            ReportPxPerSec = $row[5]
            ChordPxPerSec = $row[6]
            ChordSeconds = $row[7]
            SupportEvidence = $row[8]
            SeparateEvidence = $row[9]
            SeparateSeconds = if ($row[9]) { $row[10] } else { $null }
            SeparateMidflight = [bool]$row[11]
            SeparateTouchdown = [bool]$row[12]
            Frame = [int]$row[13]
            Continued = [bool]$row[14]
            PathSeconds = $row[15]
            LocalPxPerSec = $row[16]
            ObservedShiftedSeconds = if ($row[17]) { $row[17] } else { $null }
        }
    }
    return
}
if ($Braking -or $Along -or $Burst -or $DepthGuard) {
    $method = if ($DepthGuard) { 'DepthGuardRows' } elseif ($Burst) { 'BurstRows' } elseif ($Along) { 'AlongBrakingRows' } else { 'BrakeTangentRows' }
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod($method, [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        $fields = [ordered]@{
            LastAlongPx = $row[0]
            LastAcrossPx = $row[1]
            MeanAlongRatio = $row[2]
            MeanSpatialRatio = $row[3]
            CurrentAlongRatio = $row[4]
            CurrentSpatialRatio = $row[5]
            Continued = [bool]$row[6]
            InitialPxPerSec = $row[7]
            WithDepth = [bool]$row[8]
            DirectionX = [int]$row[9]
            DirectionY = [int]$row[10]
            ForwardBeforePxPerSec = $row[11]
            ForwardAfterPxPerSec = $row[12]
            ReportSeconds = $row[13]
            Sequence = if ($DepthGuard) { 'Depth' } elseif ($Burst) { if ($row[14] -eq 17) { 'LateFourth' } else { 'Five' } } else { 'Uniform' }
        }
        if ($DepthGuard) {
            $fields['Returning'] = [bool]$row[14]
            $fields['DepthBeforePxPerSec'] = $row[15]
            $fields['DepthAfterPxPerSec'] = $row[16]
        }
        [pscustomobject]$fields
    }
    return
}
if ($Lateral) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('LateralGripRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            DirectionX = [int]$row[0]
            DirectionY = [int]$row[1]
            InitialPxPerSec = $row[2]
            WithDepth = [bool]$row[3]
            MovingBody = $row[4] -eq 3
            AlongPx = $row[5]
            AcrossPx = $row[6]
            XAt1500MsPx = $row[7]
            YAt1500MsPx = $row[8]
            PeakForwardVsFixedPx = $row[9]
            PeakLateralErrorPx = $row[10]
            PeakDepthVsFixed = $row[11]
            PeakForwardErrorPx = $row[12]
            FinalForwardPx = $row[13]
        }
    }
    return
}
if ($Slope) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('SlopedGripRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            DirectionX = [int]$row[0]
            DirectionY = [int]$row[1]
            InitialPxPerSec = $row[2]
            WithDepth = [bool]$row[3]
            MovingBody = $row[4] -eq 3
            XAt1500MsPx = $row[5]
            YAt1500MsPx = $row[6]
            PeakVsFixedPx = $row[7]
            PeakLateralPx = $row[8]
            PeakDepthVsFixed = $row[9]
            PeakAxisErrorPx = $row[10]
            FinalDistancePx = $row[11]
        }
    }
    return
}
if ($Occupied) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('OccupiedGripRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            Direction = [int]$row[0]
            InitialPxPerSec = $row[1]
            WithDepth = [bool]$row[2]
            Scene = @('FixedBody','Fixture','MovingBody')[[int]$row[3]-1]
            ProvisionalReports = [int]$row[4]
            FixedAt1500MsPx = $row[5]
            RevisedAt1500MsPx = $row[6]
            PeakForwardVsFixedPx = $row[7]
            PeakDepthVsFixed = $row[8]
            PeakCorrectionErrorPx = $row[9]
        }
    }
    return
}
if ($Response) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('GripResponseRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            Direction = [int]$row[0]
            InitialPxPerSec = $row[1]
            StaticAt1500MsPx = $row[2]
            ReplannedAt1500MsPx = $row[3]
            CandidateAt1500MsPx = $row[4]
            ReplannedPeakDeviationPx = $row[5]
            CandidatePeakDeviationPx = $row[6]
            CandidateEarlySpeedLowerBoundPxPerSec = $row[7]
            CandidateMinSpeedOverSquaredSecondsLeft = $row[8]
            CandidateEndPx = $row[9]
            StaticFirst10MsPx = $row[10]
            ReplannedFirst10MsPx = $row[11]
            CandidateFirst10MsPx = $row[12]
            PriorAt1500MsPx = $row[13]
            PeakReferenceErrorPx = $row[14]
        }
    }
    return
}
if ($Return) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('ReturnedRailRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        if ($row[3] -eq 0) { $reference = $row }
        # The unchanged grip precedes the two other cases per speed,
        # direction and depth. Keep it separate from the packet control.
        if ($row[2] -eq 0 -and $row[3] -eq 0) { $fixedGrip = $row }
        if (!$fixedGrip -or $row[0] -ne $fixedGrip[0] -or $row[1] -ne $fixedGrip[1] -or
            $row[4] -ne $fixedGrip[4]) { throw 'Missing fixed grip for this approach.' }
        $along = 0.0
        $depth = 0.0
        $peak = 0.0
        for ($i = 13; $i -lt $row.Length; $i += 3) {
            $along = [Math]::Max($along, [Math]::Abs($row[$i] - $fixedGrip[$i]))
            $depth = [Math]::Max($depth, [Math]::Abs($row[$i+2] - $fixedGrip[$i+2]))
            $dx = $row[$i] - $reference[$i]
            $dy = $row[$i+1] - $reference[$i+1]
            $dz = $row[$i+2] - $reference[$i+2]
            $peak = [Math]::Max($peak, [Math]::Sqrt($dx*$dx + $dy*$dy + $dz*$dz))
        }
        [pscustomobject]@{
            Direction = [int]$row[0]
            InitialPxPerSec = $row[1]
            Scene = @('ForwardReturn','DiagonalReturn','AlternatingGrip')[[int]$row[2]]
            ProvisionalReports = [int]$row[3]
            WithDepth = [bool]$row[4]
            AdvanceOver10MsPx = $row[6]
            ForwardAt1500MsPx = $row[7]
            PeakDifferencePx = $peak
            PeakForwardVsFixedPx = $along
            PeakDepthVsFixed = $depth
        }
    }
    return
}
if ($Fine) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('FineRailRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            Direction = [int]$row[0]
            StepPx = $row[1]
            InitialPxPerSec = $row[2]
            Axis = @('Forward','Down')[[int]$row[3]]
            ProvisionalReport = [bool]$row[4]
            ForwardAtSecondPollPx = $row[5]
            GripForwardPx = $row[6]
            IncomingPxPerSec = $row[7]
            JumpAtSecondPollPx = $row[8]
            ForwardAfter10MsPx = $row[9]
            LargestJumpPx = $row[10]
            PhaseDifference = $row[11]
            RevisedPxPerSec = $row[12]
        }
    }
    return
}
if ($Packet) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('RailPacketRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            Direction = [int]$row[0]
            ElapsedSeconds = $row[1]
            Reports = [int]$row[2]
            FirstForwardPx = $row[3]
            FinalForwardPx = $row[4]
            DisplayedForwardPx = $row[5]
            IncomingPxPerSec = $row[6]
            JumpPx = $row[7]
            ForwardAfter10MsPx = $row[8]
            RevisedPxPerSec = $row[9]
            StrokeChange = $row[10]
            FootDirectionChange = $row[11]
            FootReachChange = $row[12]
            PathLengthPx = $row[14]
        }
    }
    return
}
if ($Rail) {
    $probe = $tests.GetType('Tunek.Checks', $true).GetMethod('FollowRailRows', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($row in $probe.Invoke($null, @())) {
        [pscustomobject]@{
            Direction = [int]$row[0]
            RailShift = @('Away','Closer','Down')[[int]$row[1]]
            InitialPxPerSec = $row[2]
            Hz = [int]$row[3]
            SameTimeRevision = [bool]$row[4]
            Updates = [int]$row[14]
            FirstPxPerSec = $row[5]
            LastPxPerSec = $row[6]
            ReferenceLastPxPerSec = $row[7]
            ForwardPx = $row[8]
            DownPx = $row[9]
            ReferenceForwardPx = $row[10]
            ReferenceDownPx = $row[11]
            MaxSpeedErrorPxPerSec = $row[12]
            MaxPositionErrorPx = $row[13]
        }
    }
    return
}
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod('SupportEdgeRows', [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include SupportEdgeChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    [pscustomobject]@{
        SupportAxis = @('Fixed','X','Y')[[int]$row[0]]
        Direction = [int]$row[1]
        SpeedChangePxPerSec = $row[2]
        PreviousRate = $row[3]
        StripFraction = $row[4]
        SignedGapPx = $row[5]
        DirectBottomPx = $row[6]
        DenseBottomPx = $row[7]
        DirectRate = $row[8]
        EarlierAddedHeightPx = $row[9]
        RevisedAddedHeightPx = $row[10]
        EarlierFinalRate = $row[11]
        RevisedFinalRate = $row[12]
        EarlierClear = [bool]$row[13]
        RevisedClear = [bool]$row[14]
        EarlierLengthPx = $row[15]
        RevisedLengthPx = $row[16]
    }
}
