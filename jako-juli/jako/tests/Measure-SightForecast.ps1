# Read the public fixture from the directory printed by build.ps1 -Test.
# Windows PowerShell 5.1. No application, session or device input.
param([Parameter(Mandatory=$true)][string]$ChecksFolder,[switch]$Controls,[switch]$Pairs,[switch]$Matched,[switch]$Timing,[switch]$Delay,[switch]$Opening,[switch]$Unclear,[switch]$Field,[switch]$Coverage,[switch]$Members,[switch]$TurnDelay,[switch]$Twins,[switch]$Gap,[switch]$LastTwin,[switch]$Clipped,[switch]$Queue,[switch]$Change,[switch]$Return,[switch]$ReturnControl,[switch]$Distant,[switch]$Blend,[switch]$FirstPair,[switch]$Trust,[switch]$Order,[switch]$Glimpse,[switch]$PartialReturn,[switch]$Successor,[switch]$FailedOpening,[switch]$SeriesBoundary,[switch]$OpeningContext,[switch]$AcrossTurn,[switch]$PriorSight,[switch]$PriorFeature,[switch]$OpeningAge,[switch]$PairClosure,[switch]$PairedReports,[switch]$BothHidden,[switch]$BetweenLoss,[switch]$CompanionAge,[switch]$SoundReplay,[switch]$PartnerOnset,[switch]$WindowClock,[switch]$ReturnSound,[switch]$CueReturn,[switch]$SplitCue,[switch]$TransferClock,[switch]$ClockBounds,[switch]$CueBounds,[switch]$TargetGain,[switch]$AdaptiveTarget,[switch]$SignedTarget,[switch]$CoherentTarget,[switch]$ResolvedTarget,[switch]$ReliableTarget)
$ErrorActionPreference = 'Stop'
$file = Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')
$tests = [Reflection.Assembly]::LoadFrom($file.ProviderPath)
if (@($Controls,$Pairs,$Matched,$Timing,$Delay,$Opening,$Unclear,$Field,$Coverage,$Members,$TurnDelay,$Twins,$Gap,$LastTwin,$Clipped,$Queue,$Change,$Return,$ReturnControl,$Distant,$Blend,$FirstPair,$Trust,$Order,$Glimpse,$PartialReturn,$Successor,$FailedOpening,$SeriesBoundary,$OpeningContext,$AcrossTurn,$PriorSight,$PriorFeature,$OpeningAge,$PairClosure,$PairedReports,$BothHidden,$BetweenLoss,$CompanionAge,$SoundReplay,$PartnerOnset,$WindowClock,$ReturnSound,$CueReturn,$SplitCue,$TransferClock,$ClockBounds,$CueBounds,$TargetGain,$AdaptiveTarget,$SignedTarget,$CoherentTarget,$ResolvedTarget,$ReliableTarget | Where-Object { $_ }).Count -gt 1) { throw 'Choose one comparison.' }
$method = if ($ReliableTarget) { 'ReliableTargetRows' } elseif ($ResolvedTarget) { 'ResolvedTargetRows' } elseif ($CoherentTarget) { 'CoherentTargetRows' } elseif ($SignedTarget) { 'SignedTargetRows' } elseif ($AdaptiveTarget) { 'AdaptiveTargetRows' } elseif ($TargetGain) { 'TargetGainRows' } elseif ($CueBounds) { 'CueBoundsRows' } elseif ($ClockBounds) { 'ClockBoundsRows' } elseif ($TransferClock) { 'TransferClockRows' } elseif ($SplitCue) { 'SplitCueRows' } elseif ($CueReturn) { 'CueReturnRows' } elseif ($ReturnSound) { 'ReturnSoundRows' } elseif ($WindowClock) { 'WindowClockRows' } elseif ($PartnerOnset) { 'PartnerOnsetRows' } elseif ($SoundReplay) { 'SoundReplayRows' } elseif ($CompanionAge) { 'CompanionAgeRows' } elseif ($BetweenLoss) { 'BetweenLossRows' } elseif ($BothHidden) { 'BothHiddenRows' } elseif ($PairedReports) { 'PairedReportsRows' } elseif ($PairClosure) { 'PairClosureRows' } elseif ($OpeningAge) { 'OpeningAgeRows' } elseif ($PriorFeature) { 'PriorFeatureRows' } elseif ($PriorSight) { 'PriorSightRows' } elseif ($AcrossTurn) { 'AcrossTurnRows' } elseif ($OpeningContext) { 'OpeningContextRows' } elseif ($SeriesBoundary) { 'SeriesBoundaryRows' } elseif ($FailedOpening) { 'FailedOpeningRows' } elseif ($Successor) { 'SuccessorRows' } elseif ($PartialReturn) { 'PartialReturnRows' } elseif ($Glimpse) { 'GlimpseRows' } elseif ($Order) { 'OrderRows' } elseif ($Trust) { 'TrustRows' } elseif ($FirstPair) { 'FirstPairRows' } elseif ($Blend) { 'BlendRows' } elseif ($Distant) { 'DistantSceneRows' } elseif ($ReturnControl) { 'ReturnControlRows' } elseif ($Return) { 'ReturnedOpeningRows' } elseif ($Change) { 'ChangedOpeningRows' } elseif ($Queue) { 'QueuedWordRows' } elseif ($Clipped) { 'ClippedTwinRows' } elseif ($LastTwin) { 'LastTwinRows' } elseif ($Gap) { 'ForecastGapRows' } elseif ($Twins) { 'TwinTurnRows' } elseif ($TurnDelay) { 'TurnDelayRows' } elseif ($Members) { 'MemberLossRows' } elseif ($Coverage) { 'IncompleteCoverageRows' } elseif ($Field) { 'FieldOpeningRows' } elseif ($Unclear) { 'UnclearOpeningRows' } elseif ($Opening) { 'OpeningSightRows' } elseif ($Delay) { 'AcousticTimingRows' } elseif ($Timing) { 'TimedSightRows' } elseif ($Matched) { 'MatchedSightRows' } elseif ($Pairs) { 'SightPairRows' } elseif ($Controls) { 'SightControlRows' } else { 'SightForecastRows' }
$probe = $tests.GetType('Tunek.Checks', $true).GetMethod($method, [Reflection.BindingFlags]'Static,NonPublic')
if (!$probe) { throw 'Include SightForecastChecks.cs in the test build.' }
foreach ($row in $probe.Invoke($null, @())) {
    if ($ResolvedTarget -or $ReliableTarget) {
        $names = 'Distant','DelayedOpening','Mirror','Pattern','Window','Cue','FirstSightings',
            'SecondSightings','Complete','PartialUpdates','PartialLinks','Rechecked','FullOnlyError',
            'WithPartialError','FullOnlyLoss','WithPartialLoss'
        if ($ReliableTarget) {
            $names += 'HalfError','CheckedError','HalfLoss','CheckedLoss','PartialContrasts','PriorShare','NextShare'
        }
        $result = [ordered]@{}
        for ($i=0; $i -lt $names.Length; $i++) {
            $result[$names[$i]] = if ($i -lt 3) { [bool]$row[$i] }
                elseif ($i -eq 3) { @('CompleteOnly','Stable','SwapOnce','SwapEveryEight')[[int]$row[3]] }
                elseif ($i -eq 5) { @('A','B')[[int]$row[5]] }
                elseif (($i -ge 14 -and $row[$i] -lt 0) -or ($i -in 12,13,16,17 -and !$row[11])) { $null }
                else { $row[$i] }
        }
        [pscustomobject]$result
        continue
    }
    if ($AdaptiveTarget -or $SignedTarget -or $CoherentTarget) {
        $names = 'Distant','DelayedOpening','Mirror','Pattern','Window','Cue','FirstSightings',
            'SecondSightings','Complete','Contrasts','PriorShare','NextA','NextB','TargetError',
            'SharedError','AdaptiveError','TargetLoss','SharedLoss','AdaptiveLoss'
        if ($SignedTarget -or $CoherentTarget) { $names += 'SignedError','SignedLoss','OpposingWindows' }
        if ($CoherentTarget) { $names += 'CoherentError','CoherentLoss' }
        $result = [ordered]@{}
        for ($i=0; $i -lt $names.Length; $i++) {
            $result[$names[$i]] = if ($i -lt 3) { [bool]$row[$i] }
                elseif ($i -eq 3) { @('Separate','Together','SwapOnce','SwapEveryEight','Partial',
                    'ChangingB','ChangingA','RareChangingB')[[int]$row[3]] }
                elseif ($i -eq 5) { @('A','B')[[int]$row[5]] }
                elseif ($i -ge 16 -and $row[$i] -lt 0) { $null }
                else { $row[$i] }
        }
        [pscustomobject]$result
        continue
    }
    if ($TargetGain) {
        [pscustomobject]@{
            Distant = [bool]$row[0]
            DelayedOpening = [bool]$row[1]
            Mirror = [bool]$row[2]
            Pattern = @('Separate','Together','SwapOnce','SwapEveryEight','Partial')[[int]$row[3]]
            Window = [int]$row[4]
            Cue = @('A','B')[[int]$row[5]]
            FirstSightings = [int]$row[6]
            SecondSightings = [int]$row[7]
            Complete = [int]$row[8]
            Links = [int]$row[9]
            TargetError = $row[10]
            SharedError = $row[11]
            TargetLoss = $(if ($row[12] -ge 0) { $row[12] })
            SharedLoss = $(if ($row[13] -ge 0) { $row[13] })
        }
        continue
    }
    if ($CueBounds) {
        $names = 'Distant','DelayedOpening','Targets','Omit65To128','Window','FirstSightings',
            'SecondSightings','Complete','UnresolvedTargets','ReturnsA','UnresolvedA','LowerA','UpperA',
            'ReturnsB','UnresolvedB','LowerB','UpperB','BetterWithCue','BetterWithoutCue','CueCount'
        $result = [ordered]@{}
        for ($i=0; $i -lt $names.Length; $i++) {
            $result[$names[$i]] = if ($i -lt 2) { [bool]$row[$i] }
                elseif ($i -eq 3) { @('None','EveryFourth','EveryB','All','FirstTargetEveryFourth')[[int]$row[3]] }
                elseif (($i -eq 6 -and $row[2] -eq 1) -or ($i -in 15,16 -and !$row[13])) { $null }
                else { $row[$i] }
        }
        [pscustomobject]$result
        continue
    }
    if ($ClockBounds) {
        [pscustomobject]@{
            Distant = [bool]$row[0]
            DelayedOpening = [bool]$row[1]
            Targets = [int]$row[2]
            Omit65To128 = @('None','EveryFourth','EveryB','All','FirstTargetEveryFourth')[[int]$row[3]]
            Window = [int]$row[4]
            FirstSightings = [int]$row[5]
            SecondSightings = $(if ($row[2] -eq 2) { [int]$row[6] })
            Complete = [int]$row[7]
            UnresolvedTargets = [int]$row[8]
            CompleteDifference = $row[9]
            MinimumDifference = $row[10]
            MaximumDifference = $row[11]
        }
        continue
    }
    if ($TransferClock) {
        [pscustomobject]@{
            Distant = [bool]$row[0]
            DelayedOpening = [bool]$row[1]
            TargetMask = [int]$row[2]
            Schedule = @('Agree','Disagree','Diverge','Converge','DivergeBack','ConvergeBack','Every16')[[int]$row[3]]
            Window = [int]$row[4]
            Cue = @('A','B')[[int]$row[5]]
            Confirmed = [bool]$row[6]
            OwnWeight = $row[7]
            SplitWeight = $row[8]
            CumulativeShare = $row[9]
            RecentShare = $row[10]
            CumulativeLoss = $row[11]
            RecentLoss = $row[12]
            MeanCumulativeLoss = $row[13]
            MeanRecentLoss = $row[14]
            CompletedContrasts = [long]$row[15]
        }
        continue
    }
    if ($SplitCue) {
        [pscustomobject]@{
            Distant = [bool]$row[0]
            DelayedOpening = [bool]$row[1]
            TargetMask = [int]$row[2]
            Schedule = @('Stable','Opposite','Swap','Together','Uneven','Single','Blocks')[[int]$row[3]]
            Window = [int]$row[4]
            Cue = @('A','B')[[int]$row[5]]
            Confirmed = [bool]$row[6]
            OwnWeight = $row[7]
            OtherWeight = $row[8]
            SplitWeight = $row[9]
            TransferFraction = $row[10]
            TransferLoss = $row[11]
            MeanOwnLoss = $row[12]
            MeanSplitLoss = $row[13]
            MeanTransferLoss = $row[14]
            OverlappingLoss = $row[15]
        }
        continue
    }
    if ($CueReturn) {
        [pscustomobject]@{
            Distant = [bool]$row[0]
            DelayedOpening = [bool]$row[1]
            TargetMask = [int]$row[2]
            Schedule = @('Stable','Opposite','Swap','Together','Uneven')[[int]$row[3]]
            Window = [int]$row[4]
            Cue = @('A','B')[[int]$row[5]]
            Confirmed = [bool]$row[6]
            GlobalWeight = $row[7]
            CueWeight = $row[8]
            GlobalLoss = $row[9]
            CueLoss = $row[10]
            NextA = $row[11]
            NextB = $row[12]
            MeanCueLoss = $row[13]
        }
        continue
    }
    if ($ReturnSound) {
        [pscustomobject]@{
            Distant = [bool]$row[0]
            DelayedOpening = [bool]$row[1]
            TargetMask = [int]$row[2]
            Schedule = @('Stable','Reversal','Recovery','Alternating')[[int]$row[3]]
            Window = [int]$row[4]
            Confirmed = [bool]$row[5]
            FullWeight = $row[6]
            RecentWeight = $row[7]
            FullLoss = $row[8]
            RecentLoss = $row[9]
            NextFullWeight = $row[10]
            NextRecentWeight = $row[11]
            MeanFullLoss = $row[12]
            MeanRecentLoss = $row[13]
        }
        continue
    }
    if ($WindowClock) {
        [pscustomobject]@{
            OriginSeconds = [int]$row[0]
            PhaseSamples = [int]$row[1]
            FirstPacketSamples = [int]$row[2]
            Amplitude = [int]$row[3]
            Step = [int]$row[4]
            Activity = $(if ($row[5] -ge 0) { [bool]$row[5] })
        }
        continue
    }
    if ($PartnerOnset) {
        [pscustomobject]@{
            OriginSeconds = [int]$row[0]
            PhaseSamples = [int]$row[1]
            QueueSamples = [int]$row[2]
            WordOffsetUs = [int]$row[3]
            SightDeltaUs = [int]$row[4]
            Whole = [bool]$row[5]
            CoversWord = [bool]$row[6]
            Heard = [int]$row[7]
            Links = [int]$row[8]
            SecondsOnlyWhole = [bool]$row[9]
            SecondsOnlyCoversWord = [bool]$row[10]
        }
        continue
    }
    if ($SoundReplay) {
        [pscustomobject]@{
            OriginSeconds = [int]$row[0]
            PhaseSamples = [int]$row[1]
            QueueSamples = [int]$row[2]
            BoundarySeconds = [int]$row[3]
            StepSamples = [int]$row[4]
            Accepted = [bool]$row[5]
            Heard = [int]$row[6]
            Pairings = [int]$row[7]
            Locations = $row[8]
            Elapsed = $row[9]
        }
        continue
    }
    if ($PairClosure -or $PairedReports -or $BothHidden -or $BetweenLoss -or $CompanionAge) {
        $result = [ordered]@{
            Scene = [int]$row[0]
            Reversed = [bool]$row[1]
            LateDecoder = [bool]$row[2]
            Timed = [bool]$row[3]
            DelayedFrame = [bool]$row[4]
            QualifiedAtOpening = [bool]$row[5]
            HiddenMemberVisible = [bool]$row[6]
            Heard = [int]$row[7]
            ConceptMass = $row[8]
            PairLink = [bool]$row[9]
            PairClock = [int]$row[10]
        }
        if ($BothHidden -or $BetweenLoss -or $CompanionAge) {
            $result.Cover = [int]$row[11]
            $result.TwoReports = [bool]$row[12]
            $result.LeftVisible = [bool]$row[13]
            if ($BetweenLoss) { $result.OffsetMs = $row[14] }
            if ($CompanionAge) { $result.SecondMs = $row[15] }
        }
        [pscustomobject]$result
        continue
    } elseif ($OpeningAge -or $PriorFeature) {
        $result = [ordered]@{
            Scene = [int]$row[0]
            LateDecoder = [bool]$row[1]
            Timed = [bool]$row[2]
            DelayedFrame = [bool]$row[3]
            QualifiedAtOpening = [bool]$row[4]
            VisibleAfter = [int]$row[5]
            Heard = [int]$row[6]
            AttributeMass = $row[7]
            ConceptMass = $row[8]
            WordScene = $row[9]
            Hits = [int]$row[10]
        }
        if ($OpeningAge) {
            $result.WithdrawalSec = $row[11]
            $result.SecondReport = [bool]$row[12]
        }
        [pscustomobject]$result
        continue
    } elseif ($PriorSight) {
        [pscustomobject]@{
            Schedule = [int]$row[0]
            Interrupted = [bool]$row[1]
            LateDecoder = [bool]$row[2]
            InterveningEmpty = [bool]$row[3]
            ThirdImage = [bool]$row[4]
            FirstCaptureSec = $row[5]
            SecondCaptureSec = $row[6]
            LostSec = $row[7]
            DeliverySec = $row[8]
            VisibleAfter = [int]$row[9]
            WordScene = $row[10]
            WordSupport = $row[11]
            Background = $row[12]
            CueExposure = $row[13]
            Trials = [int]$row[14]
            Hits = [int]$row[15]
            WaterEvidence = $row[16]
            PeerEvidence = $row[17]
            Heard = [int]$row[18]
        }
        continue
    } elseif ($AcrossTurn) {
        [pscustomobject]@{
            Interrupted = [bool]$row[0]
            InEarlierFrame = [bool]$row[1]
            TwoFreshViews = [bool]$row[2]
            LateDecoder = [bool]$row[3]
            DeliveredSec = $row[4]
            ConfirmedAfterOne = [int]$row[5]
            OtherStillVisible = [int]$row[6]
            WordScene = $row[7]
            WordSupport = $row[8]
            Trials = [int]$row[9]
            CameraHits = [int]$row[10]
            WaterEvidence = $row[11]
            PeerEvidence = $row[12]
            Heard = [int]$row[13]
        }
        continue
    } elseif ($OpeningContext) {
        [pscustomobject]@{
            SceneCase = [int]$row[0]
            LateDecoder = [bool]$row[1]
            RepeatDuringWord = [bool]$row[2]
            LastCaptureSeconds = $row[3]
            DeliverySeconds = $row[4]
            WordScene = $row[5]
            WordSupport = $row[6]
            Background = $row[7]
            CueExposure = $row[8]
            CameraHits = [int]$row[9]
            WaterEvidence = $row[10]
            PeerEvidence = $row[11]
            Heard = [int]$row[12]
        }
        continue
    } elseif ($SeriesBoundary) {
        [pscustomobject]@{
            NewSeries = [bool]$row[0]
            EarlierConfirmation = [bool]$row[1]
            LaterViews = [bool]$row[2]
            LastCaptureSeconds = $row[3]
            DecodePhase = [int]$row[4]
            WordScene = $row[5]
            WordSupport = $row[6]
            Background = $row[7]
            CueExposure = $row[8]
            CameraHits = [int]$row[9]
            WaterEvidence = $row[10]
            PeerEvidence = $row[11]
            Heard = [int]$row[12]
        }
        continue
    } elseif ($FailedOpening) {
        [pscustomobject]@{
            Failure = @('Unresolved','Gap')[[int]$row[0]]
            Delayed = [bool]$row[1]
            CaptureSeconds = $row[2]
            VisibleAtOpening = [bool]$row[3]
            LaterSightings = [int]$row[4]
            AcceptedOpening = [bool]$row[5]
            CompletedWindows = [int]$row[6]
            ClassTrials = [int]$row[7]
            ClassHits = [int]$row[8]
            OtherClassTrials = [int]$row[9]
        }
        continue
    } elseif ($Successor) {
        [pscustomobject]@{
            ClosingFrame = @('None','Empty','Confirmation')[[int]$row[0]]
            OpeningDelaySeconds = $row[1]
            VisibleAtOpening = [bool]$row[2]
            LaterSightings = [int]$row[3]
            DecodeLagSeconds = $row[4]
            CompletedWindows = [int]$row[5]
            ClassTrials = [int]$row[6]
            ClassHits = [int]$row[7]
            Early = [int]$row[8]
            Late = [int]$row[9]
            UncertainOnsets = [int]$row[10]
        }
        continue
    } elseif ($PartialReturn) {
        [pscustomobject]@{
            Distant = [bool]$row[0]
            LateOpening = [bool]$row[1]
            PreviousHit = if ($row[2] -ge 0) { [bool]$row[2] } else { $null }
            FirstSightings = [int]$row[3]
            SecondSightings = [int]$row[4]
            WeightBefore = $row[5]
            WeightAfter = $row[6]
            CompleteWindows = [int]$row[7]
            IncompleteWindows = [int]$row[8]
            UnknownClasses = [int]$row[9]
            PossibleMin = if ($row[8]) { $row[10] } else { $null }
            PossibleMax = if ($row[8]) { $row[11] } else { $null }
            FirstClassUpdates = [int]$row[12]
            SecondClassUpdates = [int]$row[13]
            PairedClassScores = [int]$row[14]
        }
        continue
    } elseif ($Glimpse) {
        [pscustomobject]@{
            SoundHits = [int]$row[0]
            LateOpening = [bool]$row[1]
            InterveningScene = [bool]$row[2]
            FirstSightings = [int]$row[3]
            SecondSightings = [int]$row[4]
            CompleteWindows = [int]$row[5]
            IncompleteWindows = [int]$row[6]
            UnresolvedTargets = [int]$row[7]
            MinTransferMinusScene = $row[8]
            MaxTransferMinusScene = $row[9]
            NextStableWeight = $row[10]
            NextChangingWeight = $row[11]
            FirstClassUpdates = [int]$row[12]
            SecondClassUpdates = [int]$row[13]
        }
        continue
    } elseif ($Order) {
        [pscustomobject]@{
            Outcomes = [Convert]::ToString([int]$row[0], 2).PadLeft(6, '0')
            TargetMask = [int]$row[1]
            Window = [int]$row[2]
            Appeared = [bool]$row[3]
            StableWeight = $row[4]
            ChangingWeight = $row[5]
            StableLoss = $row[6]
            ChangingLoss = $row[7]
            NextChangingWeight = $row[8]
            StableMean = $row[9]
            ChangingMean = $row[10]
        }
        continue
    }
    if ($Trust) {
        [pscustomobject]@{
            SoundHitsOfTwo = [int]$row[0]
            DelayedOpening = [bool]$row[1]
            Distant = [bool]$row[2]
            TargetMask = [int]$row[3]
            Pattern = ([int]$row[4]).ToString('D6')
            Window = [int]$row[5]
            Appeared = [bool]$row[6]
            TransferWeight = $row[7]
            Loss = $row[8]
            NextTransferWeight = $row[9]
            MeanLoss = $row[10]
            EqualLoss = $row[11]
            SceneLoss = $row[12]
            TransferLoss = $row[13]
        }
        continue
    }
    if ($FirstPair) {
        [pscustomobject]@{
            PriorSceneHitsOfFour = [int]$row[0]
            OtherSceneSoundHitsOfTwo = [int]$row[1]
            DelayedOpening = [bool]$row[2]
            Distant = [bool]$row[3]
            TargetMask = [int]$row[4]
            AppearedMask = [int]$row[5]
            TransferLoss = $row[6]
            SceneLoss = $row[7]
            SoundLoss = $row[8]
            RecentPoolLoss = $row[9]
        }
        continue
    }
    if ($Blend) {
        [pscustomobject]@{
            Distant = [bool]$row[0]
            Inverted = [bool]$row[1]
            DelayedOpening = [bool]$row[2]
            TargetMask = [int]$row[3]
            InitialRunLength = [int]$row[4]
            Window = [int]$row[5]
            Appeared = [bool]$row[6]
            OldWeight = $row[7]
            Loss = $row[8]
            NextOldWeight = $row[9]
            MeanLoss = $row[10]
            EqualLoss = $row[11]
            WithoutWordLoss = $row[12]
            OldLoss = $row[13]
            LatestLoss = $row[14]
        }
        continue
    }
    if ($Distant) {
        [pscustomobject]@{
            InterveningScenes = [int]$row[0]
            KeySkippedInMiddle = [bool]$row[1]
            ReverseOrder = [bool]$row[2]
            Appeared = [bool]$row[3]
            Key = [int]$row[4]
            DelayedOpening = [bool]$row[5]
            FrequencyShift = [bool]$row[6]
            ErrorReturning = $row[7]
            ErrorRecent = $row[8]
            ErrorReturningPooled = $row[9]
            ErrorRecentPooled = $row[10]
        }
        continue
    }
    if ($ReturnControl) {
        [pscustomobject]@{
            OtherHitsInA = [int]$row[0]
            OtherHitsInB = [int]$row[1]
            Appeared = [bool]$row[2]
            ReverseOrder = [bool]$row[3]
            DelayedOpening = [bool]$row[4]
            Key = [int]$row[5]
            ErrorReturning = $row[6]
            ErrorRecent = $row[7]
            ErrorReturningPooled = $row[8]
            ErrorRecentPooled = $row[9]
        }
        continue
    }
    if ($Return) {
        [pscustomobject]@{
            PreviousPerKey = [int]$row[0]
            RecentPerKey = [int]$row[1]
            ReverseTraining = [bool]$row[2]
            ReverseOrder = [bool]$row[3]
            KeyIndex = [int]$row[4]
            Appeared = [bool]$row[5]
            DelayedOpening = [bool]$row[6]
            PreviousRelationHolds = [bool]$row[7]
            ErrorReturning = $row[8]
            ErrorRecent = $row[9]
        }
        continue
    }
    if ($Change) {
        [pscustomobject]@{
            ExamplesPerKey = [int]$row[0]
            TrainingClass = [int]$row[1]
            ReverseOrder = [bool]$row[2]
            ReverseTraining = [bool]$row[3]
            KeyIndex = [int]$row[4]
            ReverseOutcome = [bool]$row[5]
            DelayedOpening = [bool]$row[6]
            Appeared = [bool]$row[7]
            ErrorWithKey = $row[8]
            ErrorPooled = $row[9]
        }
        continue
    }
    if ($Queue) {
        [pscustomobject]@{
            Previous = @('Same','Other','Mixed','EndOnly','Discarded','TwoMentions')[[int]$row[0]]
            GapSeconds = $row[1]
            EndOffsetSamples = [int]$row[2]
            OlderClipPending = [bool]$row[3]
            Opened = [bool]$row[4]
            Completed = [int]$row[5]
            Trials = [int]$row[6]
            Hits = [int]$row[7]
            ExposuresIncludingSeed = [int]$row[8]
            LastEvidenceSeconds = $row[9]
        }
        continue
    }
    if ($LastTwin -or $Clipped) {
        $first = if ($Clipped) { 'BothClipped' } else { 'OneRemains' }
        [pscustomobject]@{
            Kind = [int]$row[0]
            Sequence = @($first,'BothHidden','ConfirmedLater','OneMsBefore','AtWithdrawal')[[int]$row[1]]
            Reversed = [bool]$row[2]
            NeighbourPresent = [bool]$row[3]
            RepeatedGaze = [bool]$row[4]
            Completed = [int]$row[5]
            Trials = [int]$row[6]
            Hits = [int]$row[7]
            NeighbourTrials = [int]$row[8]
            NeighbourHits = [int]$row[9]
            EarlyIncludingNeighbour = [int]$row[10]
            UncertainOnsets = [int]$row[11]
        }
        continue
    }
    if ($Gap) {
        [pscustomobject]@{
            Kind = [int]$row[0]
            Sequence = @('Unbroken','Separate','NewPair','BeforeTurnDelayed','AfterTurnPair',
                'AfterTurnSingle','ConfirmedBefore','OneTwinLeft','AtTurn','OneMsBefore')[[int]$row[1]]
            RepeatedGaze = [bool]$row[2]
            NeighbourPresent = [bool]$row[3]
            Completed = [int]$row[4]
            Trials = [int]$row[5]
            Hits = [int]$row[6]
            NeighbourTrials = [int]$row[7]
            NeighbourHits = [int]$row[8]
            EarlyIncludingNeighbour = [int]$row[9]
            LateIncludingNeighbour = [int]$row[10]
            UncertainOnsets = [int]$row[11]
        }
        continue
    }
    if ($Twins) {
        [pscustomobject]@{
            Arrangement = @('Unchanged','DistinctThird','SameClassThird')[[int]$row[0]]
            ReverseOrder = [bool]$row[1]
            DelayedWord = [bool]$row[2]
            RepeatedGaze = [bool]$row[3]
            EarlyWord = [bool]$row[4]
            VisibleClasses = [int]$row[5]
            Field = [bool]$row[6]
            Heard = [int]$row[7]
            ConceptMass = $row[8]
            PairLink = [bool]$row[9]
            IncompleteClassWindow = [bool]$row[10]
            FirstClass = [int]$row[11]
        }
        continue
    }
    if ($TurnDelay) {
        [pscustomobject]@{
            Interrupted = [bool]$row[0]
            InFlightCapture = [bool]$row[1]
            ClearViewsAfter = 1 + [int]$row[2]
            Word = @('Early','Later','Untimed')[[int]$row[3]]
            ReverseOrder = [bool]$row[4]
            DelayedWord = [bool]$row[5]
            VisibleClasses = [int]$row[6]
            Comparison = [bool]$row[7]
            Heard = [int]$row[8]
            ConceptMass = $row[9]
            PairLink = [bool]$row[10]
            IncompleteClassWindow = [bool]$row[11]
        }
        continue
    }
    if ($Members) {
        [pscustomobject]@{
            Arrangement = @('OneOutside','TwoOutside','SameClass')[[int]$row[0]]
            Sequence = @('CoveredAtCapture','FirstLoss','SecondLoss','BothLost','OneClearAfterLoss',
                'TwoClearAfterLoss','Turn','LateBefore','LateAt','LateAfter',
                'OneClearAfterTurn','TwoClearAfterTurn')[[int]$row[1]]
            ReverseOrder = [bool]$row[2]
            DelayedWord = [bool]$row[3]
            VisibleClasses = [int]$row[4]
            WordField = [bool]$row[5]
            SingleExample = [bool]$row[6]
            Comparison = [bool]$row[7]
            Heard = [int]$row[8]
            ConceptMass = $row[9]
            AttributeMass = $row[10]
            PairLink = [bool]$row[11]
            IncompleteClassWindow = [bool]$row[12]
            TimedWord = [bool]$row[13]
        }
        continue
    }
    if ($Coverage) {
        [pscustomobject]@{
            Scene = @('Clear','OnlyBridge','Bracketed','Opening','NewOpening','ConfirmedThenLost',
                'AtEnd','AfterEnd','LostTrack','ClearAfterTurn','LateOpening','LateReplacement')[[int]$row[0]]
            MissingFrameType = @('Conflict','DeliveryLoss')[[int]$row[1]]
            DelayedWord = [bool]$row[2]
            Comparisons = [int]$row[3]
            Hits = [int]$row[4]
            RawRate = $row[5]
            ResolvedRate = $row[6]
            ContextWeight = $row[7]
        }
        continue
    }
    if ($Field) {
        [pscustomobject]@{
            ObjectClass = [int]$row[0]
            Scene = @('Clear','Conflict','PartialAtDelivery','Visible','CoveredLater','NewEmpty',
                'ConflictThenEmpty','HiddenAtDelivery','HiddenBeforeCapture')[[int]$row[1]]
            AppearsLater = [bool]$row[2]
            Measured = [int]$row[3]
            Delivered = [int]$row[4]
            VisibleAtDecode = [int]$row[5]
            Opened = [bool]$row[6]
            Completed = [int]$row[7]
            Trials = [int]$row[8]
            Hits = [int]$row[9]
            Unresolved = [bool]$row[11]
            Dropped = [bool]$row[12]
        }
        continue
    }
    if ($Unclear) {
        $state = @('Empty','Present','Unresolved')
        [pscustomobject]@{
            PreviousClearFrame = [bool]$row[0]
            Outcome = @('Early','Late','Absent')[[int]$row[1]]
            First = $state[[int]$row[2]]
            Second = $state[[int]$row[3]]
            Last = $state[[int]$row[4]]
            DeliveredBeforeDecode = [int]$row[5]
            Completed = [int]$row[6]
            Trials = [int]$row[7]
            Hits = [int]$row[8]
            Early = [int]$row[9]
            Late = [int]$row[10]
            Uncertain = [int]$row[11]
        }
        continue
    }
    if ($Opening) {
        [pscustomobject]@{
            Outcome = @('Early','Late','Absent')[[int]$row[0]]
            FirstPresent = [bool]([int]$row[1] -band 1)
            SecondPresent = [bool]([int]$row[1] -band 2)
            LastPresent = [bool]([int]$row[1] -band 4)
            DeliveredBeforeDecode = [int]$row[2]
            Trials = [int]$row[3]
            Hits = [int]$row[4]
            Early = [int]$row[5]
            Late = [int]$row[6]
            Uncertain = [int]$row[7]
        }
        continue
    }
    if ($Delay) {
        [pscustomobject]@{
            Series = @('DecodeReference','WordEnd','WordEndChangedOnset')[[int]$row[0]]
            Block = [int]$row[1]
            TotalConfirmed = [int]$row[2]
            TotalEarly = [int]$row[3]
            TotalLate = [int]$row[4]
            TotalUncertain = [int]$row[5]
            BlockScored = [int]$row[6]
            BlockWithKey = $row[7]
            BlockWithoutKey = $row[8]
        }
        continue
    }
    if ($Timing) {
        [pscustomobject]@{
            Series = @('Stable','AlternatingBlocks','Reversal')[[int]$row[0]]
            Event = [int]$row[1]
            Symbol = @('A','B')[[int]$row[2]-1]
            FirstSeenSeconds = $row[3]
            WithKey = $row[4]
            WithoutKey = $row[5]
        }
        continue
    }
    if ($Matched) {
        [pscustomobject]@{
            Series = @('Alternating','Four','Stable','Balanced','Reversal')[[int]$row[0]]
            Event = [int]$row[1]
            Symbol = @('A','B')[[int]$row[2]-1]
            Confirmed = [bool]$row[3]
            WithKey = $row[4]
            WithoutKey = $row[5]
        }
        continue
    }
    if ($Pairs) {
        [pscustomobject]@{
            Cycle = @('XY','XYYX','XXXYXYYY','XXYXZXZYXX')[[int]$row[0]]
            Event = [int]$row[1]
            Symbol = @('X','Y','Z')[[int]$row[2]-1]
            Confirmed = [bool]$row[3]
            RecentWord = $row[4]
            PreviousOutcome = $row[5]
            PreviousPair = $row[6]
        }
        continue
    }
    if ($Controls) {
        [pscustomobject]@{
            Series = @('Stable','Reversal','Balanced','Reordered','Uneven')[[int]$row[0]]
            Event = [int]$row[1]
            Symbol = @('X','Y','Z')[[int]$row[2]-1]
            Confirmed = [bool]$row[3]
            RecentPool = $row[4]
            RecentWord = $row[5]
            PreviousOutcome = $row[6]
        }
        continue
    }
    [pscustomobject]@{
        Series = @('Stable','Reversal','Balanced')[[int]$row[0]]
        Event = [int]$row[1]
        Symbol = @('X','Y')[[int]$row[2]-1]
        Confirmed = [bool]$row[3]
        Pooled = $row[4]
        PerWord = $row[5]
    }
}
