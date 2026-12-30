# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,[switch]$Timing,[switch]$Pairs,[switch]$AcrossFeet,[switch]$AcrossTiming,[switch]$AcrossDigits,[switch]$AcrossOrder,[switch]$SupportContext,[switch]$AcrossTransfer,[switch]$LoadedReserve,[switch]$TransferWeights,[switch]$SteadyFoot,[switch]$RecentTransfer,[switch]$Unloading,[switch]$Response,[switch]$ReleasedFoot,[switch]$SharedLoad,[switch]$RepeatFoot,[switch]$CueHistory,[switch]$CloseFoot,[switch]$TimedFlux,[switch]$Breathing,[switch]$QuietTail,[switch]$PressureRelease,[switch]$PressureShift,[switch]$SignedDemand,[switch]$PairedDemand,[switch]$RecentDemand,[switch]$CombinedDemand,[switch]$ExpectedDemand,[switch]$MarginDemand)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
if (@($Timing,$Pairs,$AcrossFeet,$AcrossTiming,$AcrossDigits,$AcrossOrder,$SupportContext,$AcrossTransfer,$LoadedReserve,$TransferWeights,$SteadyFoot,$RecentTransfer,$Unloading,$Response,$ReleasedFoot,$SharedLoad,$RepeatFoot,$CueHistory,$CloseFoot,$TimedFlux,$Breathing,$QuietTail,$PressureRelease,$PressureShift,$SignedDemand,$PairedDemand,$RecentDemand,$CombinedDemand,$ExpectedDemand,$MarginDemand | Where-Object { $_ }).Count -gt 1) { throw 'Choose one comparison.' }
$method = if ($MarginDemand) { 'MarginDemandRows' } elseif ($ExpectedDemand) { 'ExpectedDemandRows' } elseif ($CombinedDemand) { 'CombinedDemandRows' } elseif ($RecentDemand) { 'RecentDemandRows' } elseif ($PairedDemand) { 'PairedDemandRows' } elseif ($SignedDemand) { 'SignedDemandRows' } elseif ($PressureShift) { 'PressureShiftRows' } elseif ($PressureRelease) { 'PressureReleaseRows' } elseif ($QuietTail) { 'QuietTailRows' } elseif ($Breathing) { 'BreathingRows' } elseif ($TimedFlux) { 'TimedFluxRows' } elseif ($CueHistory) { 'CueHistoryRows' } elseif ($CloseFoot) { 'CloseFootRows' } elseif ($SharedLoad) { 'SharedLoadRows' } elseif ($RepeatFoot) { 'RepeatFootRows' } elseif ($Response) { 'ResponseRows' } elseif ($ReleasedFoot) { 'ReleasedFootRows' } elseif ($RecentTransfer) { 'RecentTransferRows' } elseif ($Unloading) { 'UnloadingRows' } elseif ($SteadyFoot) { 'SteadyFootRows' } elseif ($TransferWeights) { 'TransferWeightRows' } elseif ($AcrossTransfer) { 'AcrossTransferRows' } elseif ($LoadedReserve) { 'LoadedReserveRows' } elseif ($SupportContext) { 'SupportContextRows' } elseif ($AcrossOrder) { 'AcrossOrderRows' } elseif ($AcrossDigits) { 'AcrossDigitRows' } elseif ($AcrossTiming) { 'AcrossTimingRows' } elseif ($AcrossFeet) { 'AcrossFeetRows' } elseif ($Pairs) { 'DigitPairRows' } elseif ($Timing) { 'ToeTimingRows' } else { 'ToeSequenceRows' }
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod($method, [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include ToeSequenceChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    if ($PairedDemand -or $RecentDemand -or $CombinedDemand -or $ExpectedDemand -or $MarginDemand) {
        $result = [ordered]@{
            SampleMs = [int]$row[0]
            Repeated = [bool]$row[1]
            HeldFoot = @('Left','Right')[[int]$row[2]]
            Schedule = @('Other','Reversed','Alternating','Own')[[int]$row[3]]
            Event = [int]$row[4]
        }
        $names = 'HeldPressure','InitialPressure','FinalPressure','EndMs','HeldPrior','ChangingPrior',
            'OwnHeld','OwnChanging','PairedHeld','PairedChanging','HeldEmissions','ChangingEmissions',
            'HeldCost','ChangingCost','ChangingCarriedIn','ChangingInTransit','OwnError','PairedError',
            'TotalCost','MetabolicJPerKg','StoredJPerKg','NetWaterMgPerKg','PendingBreathMgPerKg','DebtUnits'
        if ($RecentDemand -or $CombinedDemand -or $ExpectedDemand -or $MarginDemand) {
            $names += 'RecentHeld','RecentChanging','RecentError','HeldDebtUnits','ChangingDebtUnits',
                'QuietFullMs','QuietMetabolicJPerKg','QuietStoredJPerKg','QuietWaterMgPerKg','QuietPendingMgPerKg',
                'TailFullMs','TailMetabolicJPerKg','TailStoredJPerKg','TailWaterMgPerKg','TailPendingMgPerKg','TailTotalCost'
        }
        if ($CombinedDemand -or $ExpectedDemand -or $MarginDemand) {
            $names += 'RecentWeight','CombinedHeld','CombinedChanging','CombinedError',
                'PendingWhenFullMgPerKg','ReleasedTo1200MgPerKg','WaterWhenFullMgPerKg','StoredWhenFullJPerKg',
                'PendingAfter831MgPerKg','PendingAfter832MgPerKg'
        }
        if ($ExpectedDemand -or $MarginDemand) {
            $names += 'HeldCarriedIn','HeldInTransit','HeldRelays','ChangingRelays',
                'MeanHeldCost','MeanChangingCost','EmissionHeldCost','EmissionChangingCost',
                'WithIncomingHeldCost','WithIncomingChangingCost','ExpectedHeldCost','ExpectedChangingCost'
        }
        if ($MarginDemand) {
            $names += 'EarlierErrors','Allowance','LargestShortfall','Exceeded','HeldUpper','ChangingUpper'
        }
        for ($i = 0; $i -lt $names.Length; $i++) {
            $result[$names[$i]] = if ($row[4] -eq 1 -and $i -in 6,7,8,9,16,17,24,25,26,40,41,42,43,54,55,56,57,58,59,60,61) { $null }
                elseif ($i -ge 63 -and $row[5+$i] -lt 0) { $null }
                else { $row[5+$i] }
        }
        [pscustomobject]$result
        continue
    }
    if ($SignedDemand) {
        $result = [ordered]@{
            SampleMs = [int]$row[0]
            Repeated = [bool]$row[1]
            ReverseLater = [bool]$row[2]
            Block = 1 + [int]$row[3]
            TestFoot = @('Left','Right')[[int]$row[4]]
            Change = @('HighHold','Fall','Rise','MidHold')[[int]$row[5]]
            OpeningMs = [int]$row[6]
            SignedMask = [int]$row[7]
            Scored = [bool]$row[8]
        }
        $names = 'ActiveLeft','ActiveRight','RisingLeft','RisingRight','SignedLeft','SignedRight',
            'LeftEmitted','RightEmitted','LeftCost','RightCost','LeftCarried','RightCarried',
            'LeftInTransit','RightInTransit','Comparisons','ActiveError','RisingError','SignedError',
            'TotalCost','MetabolicJPerKg','StoredJPerKg','NetWaterMgPerKg','PendingBreathMgPerKg',
            'LeftDebtUnits','RightDebtUnits','PriorLeft','PriorRight','AdjustedLeft','AdjustedRight','AdjustedError'
        for ($i = 0; $i -lt $names.Length; $i++) {
            $result[$names[$i]] = if (($i -lt 6 -or $i -in 27,28) -and !$result.Scored) { $null } else { $row[9+$i] }
        }
        [pscustomobject]$result
        continue
    }
    if ($PressureShift) {
        [pscustomobject]@{
            FromFoot = @('Left','Right')[[int]$row[0]]
            TransferPerPad = $row[1]
            DurationMs = [int]$row[2]
            RisingEmissions = [int]$row[3]
            FallingEmissions = [int]$row[4]
            LaterEmissions = [int]$row[5]
            LaterArrivals = [int]$row[6]
            LaterRelays = [int]$row[7]
            TotalDemandUnits = $row[8]
            SourceDebtUnits = $row[9]
            DestinationDebtUnits = $row[10]
            MetabolicJPerKg = $row[11]
            StoredJPerKg = $row[12]
            NetWaterMgPerKg = $row[13]
            PendingBreathMgPerKg = $row[14]
            HeatAreaJsPerKg = $row[15]
        }
        continue
    }
    if ($PressureRelease) {
        [pscustomobject]@{
            StartingFoot = @('Left','Right')[[int]$row[0]]
            LoadedFoot = @('Left','Right')[[int]$row[1]]
            CutMs = [int]$row[2]
            ReleaseMs = [int]$row[3]
            LaterEmissions = [long]$row[4]
            LaterArrivals = [long]$row[5]
            LaterRelays = [long]$row[6]
            LastChargeMs = [int]$row[7]
            RechargedMs = [int]$row[8]
            PendingEndMgPerKg = $row[9]
            TotalUnits = $row[10]
            HeatJPerKg = $row[11]
            WaterMgPerKg = $row[12]
            HeatAreaJsPerKg = $row[13]
            JointSeconds = $row[14]
            QuietRechargedMs = [int]$row[15]
            QuietTotalUnits = $row[16]
        }
        continue
    }
    if ($QuietTail) {
        [pscustomobject]@{
            StartingFoot = @('Left','Right')[[int]$row[0]]
            LoadedFoot = @('Left','Right')[[int]$row[1]]
            SpacingMs = [int]$row[2]
            TauMs = [int]$row[3]
            CutMs = [int]$row[4]
            IncludeTail = [bool]$row[5]
            LeftDebtUnits = $row[6]
            RightDebtUnits = $row[7]
            PendingAtCutMgPerKg = $row[8]
            LaterArrivals = [long]$row[9]
            LaterRelays = [long]$row[10]
            LastChargeMs = [int]$row[11]
            RechargedMs = [int]$row[12]
            PendingAtRechargeMgPerKg = $row[13]
            PendingEndMgPerKg = $row[14]
            MetabolicJPerKg = $row[15]
            HeatJPerKg = $row[16]
            WaterMgPerKg = $row[17]
            JointSeconds = $row[18]
            ReferenceWaterMgPerKg = $row[19]
            ReferenceHeatJPerKg = $row[20]
        }
        continue
    }
    if ($Breathing) {
        [pscustomobject]@{
            StartingFoot = @('Left','Right')[[int]$row[0]]
            LoadedFoot = @('Left','Right')[[int]$row[1]]
            SpacingMs = [int]$row[2]
            TauMs = [int]$row[3]
            Milliseconds = [int]$row[4]
            SkinMgPerKg = $row[5]
            RespiratoryMgPerKg = $row[6]
            PendingMgPerKg = $row[7]
            MetabolicJPerKg = $row[8]
            HeatJPerKg = $row[9]
            WaterMgPerKg = $row[10]
            HeatAreaJsPerKg = $row[11]
            WaterAreaMgsPerKg = $row[12]
            JointSeconds = $row[13]
            JointHeatAreaJsPerKg = $row[14]
            DebtUnits = $row[15]
        }
        continue
    }
    if ($TimedFlux) {
        [pscustomobject]@{
            StartingFoot = @('Left','Right')[[int]$row[0]]
            LoadedFoot = @('Left','Right')[[int]$row[1]]
            SpacingMs = [int]$row[2]
            ElevatedSecond = 1 + [int]$row[3]
            Milliseconds = [int]$row[4]
            EvaporatedMgPerKg = $row[5]
            MetabolicJPerKg = $row[6]
            HeatJPerKg = $row[7]
            WaterMgPerKg = $row[8]
            LowestWaterMgPerKg = $row[9]
            HeatAreaJsPerKg = $row[10]
            WaterAreaMgsPerKg = $row[11]
            JointSeconds = $row[12]
            JointHeatAreaJsPerKg = $row[13]
            DebtUnits = $row[14]
        }
        continue
    }
    if ($Response -or $SharedLoad -or $CueHistory) {
        $record = [ordered]@{
            Schedule = @('Always','Selective','Reversed','ByMask','SwitchCue')[[int]$row[0]]
            StartingFoot = @('Left','Right')[[int]$row[1]]
            Round = [int]$row[2]
            OpeningMask = [int]$row[3]
            Load = [int]$row[4]
            FirstMask = [int]$row[5]
            AnyError = $row[6]
            LoadedAnyError = $row[7]
            JointError = $row[8]
            LoadedJointError = $row[9]
            ConditionalOnlyError = $row[10]
            Windows = [int]$row[11]
            Quiet = [int]$row[12]
        }
        if ($SharedLoad -or $CueHistory) {
            $fields = 'LongProbability','ShortProbability','ShortWeight','MixedProbability','LongLoss','ShortLoss','MixedLoss','MixedJoint'
            if ($CueHistory) {
                $fields += 'MaskWeight','BothWeight','LoadWeight','RecentWeight','CueProbability','CueLoss','CueJoint'
            }
            for ($k=0; $k -lt $fields.Count; $k++) { $record[$fields[$k]] = $row[13+$k] }
        }
        [pscustomobject]$record
        continue
    }
    if ($SteadyFoot -or $Unloading -or $ReleasedFoot -or $RepeatFoot -or $CloseFoot) {
        $record = [ordered]@{
            StartingFoot = @('Left','Right')[[int]$row[0]]
            LoadedFoot = @('Left','Right')[[int]$row[1]]
            Share = $row[2]
            Milliseconds = [int]$row[3]
            LeftMinimum = $row[4]
            RightMinimum = $row[5]
            LeftDebt = $row[6]
            RightDebt = $row[7]
            InputAboveBaseline = $row[8]
            MetabolicJPerKg = $row[9]
            HeatJPerKg = $row[10]
            WaterMgPerKg = $row[11]
            HeatAreaJsPerKg = $row[12]
        }
        if ($RepeatFoot -or $CloseFoot) {
            $record['Share'] = 0.5
            $record['SpacingMs'] = [int]$row[2]
            $record['LastDrawMs'] = $(if ($row[13] -ge 0) { [int]$row[13] })
            $record['FullAgainMs'] = $(if ($row[14] -ge 0) { [int]$row[14] })
            $record['LeftDebtUnitSeconds'] = $row[15]
            $record['RightDebtUnitSeconds'] = $row[16]
        }
        if ($CloseFoot) {
            $record['Emissions'] = [long]$row[17]
            $record['Arrivals'] = [long]$row[18]
            $record['Relays'] = [long]$row[19]
        }
        if ($ReleasedFoot) {
            $record['LastDrawMs'] = $(if ($row[16] -ge 0) { [int]$row[16] })
            $record['FullAgainMs'] = $(if ($row[17] -ge 0) { [int]$row[17] })
        }
        if ($Unloading -or $ReleasedFoot) {
            $record['FallingEmissions'] = [int]$row[13]
            $record['FallingArrivals'] = [int]$row[14]
            $record['FallingRelays'] = [int]$row[15]
        }
        [pscustomobject]$record
        continue
    }
    if ($AcrossTransfer -or $TransferWeights -or $RecentTransfer) {
        $record = [ordered]@{
            Mapping = @('Same','Shift','Changing','Switch')[[int]$row[0]]
            Source = @('Left','Right')[[int]$row[1]]
            FirstTrial = [int]$row[2]
            OpeningMask = [int]$row[3]
            SourceLoad = [int]$row[4]
            SourceToe = [int]$row[5]
            TargetToe = [int]$row[6]
            SideError = $row[7]
            MirrorError = $row[8]
            LearnedError = $row[9]
        }
        if ($TransferWeights -or $RecentTransfer) {
            $record['CombinedError'] = $row[10]
            $record['SideWeight'] = $row[11]
            $record['MirrorWeight'] = $row[12]
            $record['LearnedWeight'] = $row[13]
        }
        if ($RecentTransfer) {
            $record['DiscountedError'] = $row[14]
            $record['RecentSideWeight'] = $row[15]
            $record['RecentMirrorWeight'] = $row[16]
            $record['RecentLearnedWeight'] = $row[17]
        }
        [pscustomobject]$record
        continue
    }
    if ($LoadedReserve) {
        [pscustomobject]@{
            StartingFoot = @('Left','Right')[[int]$row[0]]
            LoadedFoot = @('Left','Right')[[int]$row[1]]
            Share = $row[2]
            TonicEmissions = $row[3]
            TonicArrivals = $row[4]
            TonicPulses = $row[5]
            LeftMinimum = $row[6]
            RightMinimum = $row[7]
            LeftDebt = $row[8]
            RightDebt = $row[9]
            InputAboveBaseline = $row[10]
            RecoveryMs = $row[11]
            FinalInputJPerKg = $row[12]
            FinalHeatJPerKg = $row[13]
            FinalWaterMgPerKg = $row[14]
            HeatAreaJsPerKg = $row[15]
        }
        continue
    }
    if ($SupportContext) {
        [pscustomobject]@{
            Series = @('Stable','Reversal','Balanced')[[int]$row[0]]
            Event = [int]$row[1]
            Side = @('Left','Right')[[int]$row[2]]
            Digit = [int]$row[3]
            TonicMask = [int]$row[4]
            FirstMask = [int]$row[5]
            WithoutTonic = $(if ($row[6] -ge 0) { $row[6] })
            WithTonic = $(if ($row[7] -ge 0) { $row[7] })
            RecentTonic = $(if ($row[8] -ge 0) { $row[8] })
            Share = $row[9]
            LeftMinimum = $row[10]
            RightMinimum = $row[11]
            LeftDebt = $row[12]
            RightDebt = $row[13]
            InputAboveBaseline = $row[14]
            StoredJPerKg = $row[15]
            WaterChangeMgPerKg = $row[16]
            RecoveryMs = $row[17]
            FinalInputJPerKg = $row[18]
            FinalHeatJPerKg = $row[19]
            FinalWaterMgPerKg = $row[20]
            HeatAreaJsPerKg = $row[21]
        }
        continue
    }
    if ($AcrossFeet -or $AcrossTiming -or $AcrossDigits -or $AcrossOrder) {
        $result = [ordered]@{
            Series = @('Stable','Reversal','Balanced')[[int]$row[0]]
            Event = [int]$row[1]
            Side = @('Left','Right')[[int]$row[2]]
            Digit = [int]$row[3]
            OtherFirstMs = $(if ($row[4] -gt 0) { [int]$row[4] })
            LeftSpikes = [int]$row[5]
            RightSpikes = [int]$row[6]
            SideLoss = $(if ($row[7] -ge 0) { $row[7] })
            GroupLoss = $(if ($row[8] -ge 0) { $row[8] })
            RecentLoss = $(if ($row[9] -ge 0) { $row[9] })
        }
        if ($AcrossTiming -or $AcrossDigits -or $AcrossOrder) {
            $result.SideTime = $(if ($row[10] -ge 0) { $row[10] })
            $result.GroupTime = $(if ($row[11] -ge 0) { $row[11] })
            $result.RecentTime = $(if ($row[12] -ge 0) { $row[12] })
            $result.MinimumReserve = $row[13]
            $result.Debt = $row[14]
            $result.InputAboveBaseline = $row[15]
            $result.StoredJPerKg = $row[16]
            $result.WaterChangeMgPerKg = $row[17]
            $result.DirectCost = $row[18]
            if ($AcrossDigits -or $AcrossOrder) {
                $result.OtherDigitMask = [int]$row[19]
                $result.SideDigits = $(if ($row[20] -ge 0) { $row[20] })
                $result.GroupDigits = $(if ($row[21] -ge 0) { $row[21] })
                $result.RecentDigits = $(if ($row[22] -ge 0) { $row[22] })
                $result.LeftMinimum = $row[23]
                $result.RightMinimum = $row[24]
                $result.LeftDebt = $row[25]
                $result.RightDebt = $row[26]
                $result.SplitInput = $row[27]
                $result.SplitHeatJPerKg = $row[28]
                $result.SplitWaterMgPerKg = $row[29]
                $result.SplitDebt = $row[30]
                if ($AcrossOrder) {
                    $result.FirstMask = [int]$row[31]
                    $result.SideFirst = $(if ($row[32] -ge 0) { $row[32] })
                    $result.GroupFirst = $(if ($row[33] -ge 0) { $row[33] })
                    $result.RecentFirst = $(if ($row[34] -ge 0) { $row[34] })
                    $result.SharedRecoveryMs = $row[35]
                    $result.SplitRecoveryMs = $row[36]
                    $result.FinalSharedInputJPerKg = $row[37]
                    $result.FinalSplitInputJPerKg = $row[38]
                    $result.FinalSharedHeatJPerKg = $row[39]
                    $result.FinalSplitHeatJPerKg = $row[40]
                    $result.FinalSharedWaterMgPerKg = $row[41]
                    $result.FinalSplitWaterMgPerKg = $row[42]
                    $result.SharedHeatAreaJsPerKg = $row[43]
                    $result.SplitHeatAreaJsPerKg = $row[44]
                }
            }
        } else {
            $result.InputAboveBaseline = $row[10]
            $result.StoredJPerKg = $row[11]
            $result.WaterChangeMgPerKg = $row[12]
        }
        [pscustomobject]$result
        continue
    }
    if ($Pairs) {
        [pscustomobject]@{
            LeadMask = [int]$row[0]
            TogetherInTraining = [bool]$row[1]
            ReverseOrder = [bool]$row[2]
            FollowingMask = [int]$row[3]
            SeparatedInTime = [bool]$row[4]
            MatchesTraining = [bool]$row[5]
            Independent = $row[6]
            Joint = $row[7]
        }
        continue
    }
    if ($Timing) {
        [pscustomobject]@{
            Series = @('Stable','Reversal','Balanced')[[int]$row[0]]
            Event = [int]$row[1]
            LeadMask = [int]$row[2]
            FirstMs = [int]$row[3]
            Pooled = $row[4]
            ByLead = $row[5]
            Recent = $row[6]
            TimingPooled = $row[7]
            TimingByLead = $row[8]
            TimingRecent = $row[9]
        }
        continue
    }
    [pscustomobject]@{
        Series = @('Stable','Reversal','Balanced')[[int]$row[0]]
        Event = [int]$row[1]
        LeadMask = [int]$row[2]
        FollowingMask = [int]$row[3]
        Pooled = $row[4]
        ByLead = $row[5]
        Recent = $row[6]
    }
}
