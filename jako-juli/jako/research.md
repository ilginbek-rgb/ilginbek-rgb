# What reaches Jako?

**English** · [Deutsch](research.de.md) · [Türkçe](research.tr.md)

[← Jako & Juli](../README.md) · [Jako](README.md) · [Inside Jako](research.md) · [Field notes](diary.md) · [Juli](../juli/README.md) · [GitHub #1](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1)

Imagine a red object near a water bowl. Jako hears a sound. Later the bowl is gone and the object is still there. Which part of the first encounter, if any, did he retain? This is a question for the model. We have no observation of this particular scene.

| Question | What the program can measure | Where to look |
|---|---|---|
| Did the hollow enter the visual field? | Visible pixels and a separate signal for a usable support. A visible patch alone tells us little about recognition. | [Visual field](src/SpatialRetina.cs) · [Nest](src/NestObservation.cs) |
| Could a familiar form be picked out again? | A visual pattern and its last encounter. A single visit cannot establish familiarity. | [Form memory](src/FormMemory.cs) · [Occlusion checks](tests/CoverMemoryChecks.cs) |
| Did the word predict a context? | A time window links a sound event to eligible visual evidence. Repeated frames can belong to one event. The model includes predefined contexts such as food and water. | [Word traces](src/LanguageMemory.cs) · [Timing](src/ReceptiveMemory.cs) · [Checks](tests/ReceptiveChecks.cs) |
| How does a branch feel? | Twelve normalized pressure readings per foot. Two successive patterns can distinguish passages that initially feel alike. | [Grip](src/GripMemory.cs) · [Sequence](src/GripSequence.cs) |
| Did a landing happen? | Choosing a target, leaving a support and confirming a landing have separate timestamps. | [Flight](src/FlightMotor.cs) · [Landing](src/NestObservation.cs) |

## Half a second at two tempos

Two consecutive clips both last 500 ms. At one onset per second the first fills **half** the interval. At one every four seconds it fills **one eighth**. The duration change is zero in both cases. Can that difference help predict which frequency band comes next?

[The observer](src/CallFill.cs) divides the length of A by the time from the start of A to the start of B. The [capture path](src/CallTransition.cs) fixes the forecast after B, before C starts. Clip boundaries include padding, so the remaining fraction cannot measure silence. For each incoming spectral shift, the model removes the share explained by onset contrast, its square, duration contrast and its magnitude. Earlier errors set the weight of the remainder. The [read-only panel](src/CareReading.cs) can show the fraction and error. The model keeps its estimates in this session and sends no action.

**[Changing frequency bands and tempo](tests/CallFillChecks.cs)**

Each of 64 synthetic streams moved to new bands after 64 groups. In the linked condition two equal clips each lasting half an onset interval preceded a step up. Two lasting one eighth preceded a step down. The observer saw no group boundaries. Both columns include every subsequent forecast, including unchanged ones, with learning continuing after each outcome. Lower mean total variation across thirds of the next spectrum is better.

| Pattern | Forecasts | Previous model | With fraction |
|---|---:|---:|---:|
| Link retained | 9,216 | 0.65826 | 0.55698 |
| All times multiplied by four at transfer | 9,216 | 0.65844 | 0.56040 |
| Lengths drawn independently of direction | 9,216 | 0.66415 | 0.66416 |
| Link reversed at transfer | 9,216 | 0.66131 | 0.59266 |
| Fixed length throughout | 9,216 | 0.66986 | 0.66986 |

At the tempo change the first ending crossed an unfamiliar combination of intervals. All 64 forecasts kept the earlier estimate. On the second ending error fell from 0.631 to 0.371. Reversing the link instead exposed a cost. On the first ending error **rose from 0.715 to 0.983**.

[Generated sound waves](tests/CallLengthWave.cs) passed through segmentation and spectral encoding. Across 960 later clips, error fell from 0.6602 to 0.5781 with the link and rose from 0.6659 to 0.6670 without it. [A separate calculation](tests/CallLengthChecks.cs) replayed the full history for 42 multiband comparisons. The largest difference in weight or error was below 3 × 10⁻¹⁴.

[Alex transferred a relative size judgment to unfamiliar examples](https://pubmed.ncbi.nlm.nih.gov/1935007/). That inspired the transfer question. [Two parakeets discriminated tone durations](https://pubmed.ncbi.nlm.nih.gov/690338/). [Zebra finches in one regularity task failed to generalize across tempi](https://pubmed.ncbi.nlm.nih.gov/25725348/). The fraction and its weighting are engineering choices. The results establish no such ability in an African grey or in the running session.

## Same turn and a different path

Both ellipses turn 6° per step. Their last two images are identical. In A the centre continues down. In B it returns to its starting height. Can the history of the shape help tell which path was more predictable?

![Three captures 200 ms apart. A moves down three pixels twice. B moves up three pixels and back down.](form-drift.svg)

The [visual memory](src/FormDrift.cs) learns a multiplier between −1 and 1 for the last measured velocity. It compares steps using capture times. A positive multiplier predicts continuation and a negative one predicts reversal. Only three unambiguous direct views of a familiar elongated shape can teach a step pair. A replay earns no credit. The room and the shared scene have separate histories, held for this session.

**[Horizontal practice, vertical test](tests/FormDriftChecks.cs)**

We used 16 horizontal examples per shape, then the [same 991 final images](tests/FormTurnChecks.cs) with a vertical displacement. Every condition gave 480 direct matches and 329 tentative turns. The [panel](src/CareReading.cs) reports whether the predicted position fits a tentative turn better or worse than keeping the last position. It requires at least one pixel of difference.

| Horizontal history | Vertical path | Supports | Conflicts | No verdict among 329 |
|---|---|---:|---:|---:|
| Continue | A | 325 | 0 | 4 |
| Continue | B | 0 | 329 | 0 |
| Reverse | A | 0 | 329 | 0 |
| Reverse | B | 329 | 0 | 0 |
| Alternating | Either | 0 | 0 | 329 |

**What if the old prediction fails?** On a separate set of synthetic displacements the multiplier had to beat the last position on previous observations, with at least six effective samples. We compared counting errors on a 45 s decay clock alone with also requiring improvement on a 5 s clock. A failed check kept the last position. Each row includes 6,144 vertical forecasts after horizontal practice, averaged as squared distance in pixels².

| Second velocity relative to first | Last position | Constant velocity | 45 s alone | Both clocks |
|---|---:|---:|---:|---:|
| Remains at 70% | 3.111 | 0.621 | 0.070 | 0.070 |
| Reverses at transfer | 3.113 | 18.066 | 1.975 | 1.446 |
| Random sign throughout | 3.125 | 9.603 | 3.143 | 3.141 |
| Stops at transfer | 0.060 | 6.291 | 0.498 | 0.156 |

After reversal the two clocks still cost **1.848 pixels²** above holding position over the first eight predictions. Over the final eight they saved 2.990 pixels². Random changes and stops still favoured the last position overall.

[Alex transferred a comparison to new examples](https://pubmed.ncbi.nlm.nih.gov/1935007/). That motivated the change of axis. [Pigeons tracked predictable and mixed velocities differently](https://pubmed.ncbi.nlm.nih.gov/20658305/). The multiplier, timing and pixel thresholds are engineering assumptions. Eye motion also moves the image. This evidence cannot establish identity, train a shape from a prediction or steer movement.

## A gap the model has never seen

Two auditory alerts arrive 20 seconds apart for the first time. Can earlier gaps of 16 and 24 seconds help predict the next change in simulated stress?

The [observer](src/StressSpacing.cs) measures the time between the second body readings of consecutive episodes. It groups previous forecast errors by sensory channel, strength band, current leading signal and whether that signal repeated or changed. It leaves out the requested duration, interpolates the mean errors at the nearest supported gaps on either side and subtracts the weighted mean across all supported remaining gaps.

Each neighbour needs six effective examples. Older evidence retains 97% of its weight per eligible pair in the same channel, band and current signal. The observer tests interpolation even at familiar gaps, fixing its forecast at reading two. Six effective comparisons with confirmed outcomes are needed before earlier errors can give the correction any weight. The [panel](src/CareReading.cs) gives priority to the estimate for the exact interval when available.

**[First encounters in synthetic sequences](tests/StressBetweenChecks.cs)**

Each of 96 sequences began with 384 episodes using gaps of 8, 16, 24 and 32 seconds. The generator made another alert at reading five more likely after longer gaps. We then tried 12, 20 and 28 seconds once each, continuing to learn after each outcome. The table counts all 288 forecasts per row, including those left unchanged. Lower mean squared error for the change from reading four to five is better. Units are 10⁻⁸.

| Pattern | Earlier estimate | With interpolation | Corrections used |
|---|---:|---:|---:|
| Relationship continued | 5.919 | 5.603 | 199 |
| Relationship reversed at the new gaps | 5.946 | 6.338 | 188 |
| Relationship disappeared | 5.946 | 6.075 | 194 |
| Random throughout | 6.086 | 6.093 | 113 |
| Opposite relationships for repeats and switches throughout | 6.079 | 6.052 | 154 |

The first row improved in 65 of 96 sequences. An unexpected reversal made the average worse. In separate checks the observer made no adjustment outside the observed range, across incompatible signal sequences or after training on just two endpoints. An independent calculation reproduced 692 forecasts within 3 × 10⁻¹⁶.

**What transfers?** [Alex applied relative size to new examples](https://pubmed.ncbi.nlm.nih.gov/1935007/). The question of transfer informed our test design. In a separate task, [zebra finches did not generalize regularity across tempo changes](https://pubmed.ncbi.nlm.nih.gov/25725348/). [Research on African greys](https://pubmed.ncbi.nlm.nih.gov/27672512/) measured corticosterone metabolites in droppings. None of these studies calibrates this stress variable, interpolation or time scale. The observer runs in session memory and has no path to action selection.

## Longer or shorter

A short clip followed by a long one and a long clip followed by a short one have something in common. Both pairs contain a change. Can its size predict the spectrum of the next clip even when the direction tells us little?

![Four synthetic pairs. Lengthening and shortening give opposite contrasts of magnitude 0.60. Two equal clips give zero at either length.](call-magnitude.svg)

For two completed clips, `d = (second length − first length) / (second length + first length)`. The [auditory memory](src/CallLength.cs) learns from the part of `|d|` left after accounting for onset spacing, its square and the signed contrast. With just two distinct values of d, a straight line already fits both magnitudes. In that case the observer adds no correction. Previous prediction errors determine the weight before the next clip begins.

**[Transfer to a different frequency range](tests/CallMagnitudeChecks.cs)**

We generated groups of three spectra. The first two occupied the same band. In the first row the third stepped up one band after unequal lengths and down after equal lengths. Only the test generator knew this arrangement. Each row covers 64 streams and all 9,216 forecasts in the new range, including those without an extra correction. The error is total variation averaged over three parts of each clip. Smaller is better.

| Relation in the test stream | With signed contrast | Also using magnitude |
|---|---:|---:|
| A change in either direction predicts the step | 0.6708 | 0.5750 |
| Same relation, clips shortened by a quarter | 0.6708 | 0.5750 |
| Lengths drawn independently of the step | 0.6732 | 0.6737 |
| Direction predicts the step, equal lengths give a random step | 0.6319 | 0.6328 |
| Relation reversed on entering the new range | 0.6705 | 0.6089 |

**The first mistake matters.** When the relation reversed, error on the first group ending rose from 0.726 to 0.975. Over all 3,072 endings it fell from 0.673 to 0.489 as the memory kept learning. An [independent calculation from the full history](tests/CallLengthChecks.cs) reproduced the weights and errors for 43 forecasts within 2 × 10⁻¹³.

**[From generated audio samples](tests/CallLengthWave.cs)** the segmenter produced clips of 320 or 640 ms. On 960 later sounds, error fell from 0.667 to 0.593. All eight streams improved. With independently drawn lengths only two improved and average errors were 0.6697 and 0.6694.

[Alex transferred a relative size comparison to new objects](https://pubmed.ncbi.nlm.nih.gov/1935007/). That motivated testing new ranges. [Two budgerigars discriminated tone durations](https://pubmed.ncbi.nlm.nih.gov/690338/). Neither result establishes this mechanism in African greys. The [panel](src/CareReading.cs) can show the latest error. This session memory has no connection to action selection. The checks used synthetic data without playback or microphone access.

## When the same shape turns

An ellipse tilts 12°. The last image alone cannot tell us whether we saw the original ellipse turn or a second one at a different angle. Can the preceding images help?

[Alex compared attributes across objects](https://pubmed.ncbi.nlm.nih.gov/16812572/). [Griffin transferred shape labels to images with incomplete contours](https://pubmed.ncbi.nlm.nih.gov/27206312/). Both were African greys. A [study in pigeons](https://pubmed.ncbi.nlm.nih.gov/19364233/) found poorer recognition with increasing rotation in depth. Here the rotation is **in the image plane**. These studies motivate separate tests of discrimination and transfer. They supply no timing or angle thresholds for this model.

[Form memory](src/FormTurn.cs) estimates angular speed from two or more nearby, elongated views directly matched to a learned form. If the next view misses only on orientation, the remaining features must still point to one candidate. A prediction must be within 2° and have less than half the error of assuming no turn. The capture times count, even if the display redraws an old frame. These are engineering choices.

| [Same 991 final images](tests/FormTurnChecks.cs) | Direct matches | Additional tentative turns |
|---|---:|---:|
| Halfway angle, then another 200 ms | 480 | 329 |
| Same images, last interval 150 ms | 480 | 230 |
| Same images, last interval 60 ms | 480 | 0 |
| First step reversed, 200 ms | 480 | 0 |
| First image repeated, 200 ms | 480 | 0 |

We reused the [earlier ellipses](tests/FormAxisChecks.cs) with one orientation in memory and 7–15° total rotation. The first interval was 200 ms. Four halfway views fell below the extraction criteria and stayed in the denominator. The 150 ms case shows that a moderate speed change can still fit the tolerance. A substitution with the same visible sequence would also pass.

The [panel](src/CareReading.cs) reports the possibility separately for the current capture. It cannot seed another prediction, train the stored form or direct the bird. A check compared the saved memory before and after the probe. All results came from synthetic inputs.

## Eight seconds or twenty-four

Suppose two internal auditory alerts are eight seconds apart. Would the same alerts 24 seconds apart predict a different change in simulated stress? The [earlier comparison](src/StressOrder.cs) asked whether the **order** of two signals mattered at a fixed interval. It could miss a pattern shared by repeats and switches.

The [new observer](src/StressSpacing.cs) learns from the errors left over after the earlier forecast, including any contribution from order. It compares the average error at this interval with the average over all intervals for the same sensory channel, strength band and current leading input. Six effective examples at this interval and six at other intervals are required. The gap runs from the second body reading of one confirmed episode to the second of the next. It does not measure silence.

**[What the comparison found](tests/StressSpacingChecks.cs)**

Each row covers 48 fresh runs of 320 initial encounters followed by 160 forecasts at a new alert strength. The simulated probability of a later rise was 0.8 after 24 seconds and 0.2 after eight seconds unless indicated. The table shows mean squared error for the change from reading four to five in units of 10⁻⁸. All 7,680 forecasts count, including fallbacks.

| Later pattern | Earlier | With interval | Runs improved |
|---|---:|---:|---:|
| Same relationship | 5.444 | 3.774 | 48 |
| Reversed | 5.440 | 5.169 | 39 |
| Relationship disappeared | 5.459 | 5.691 | 0 |
| New gaps of 10 and 26 seconds | 5.437 | 4.153 | 48 |
| Random throughout | 5.452 | 5.461 | 7 |
| Order alone mattered | 3.656 | 3.655 | 13 |
| Order and duration always coincided | 5.411 | 3.733 | 48 |

**A misleading memory.** After reversal, error rose by 3.070 over the first 16 forecasts and fell by 1.522 over the last 16 in the same units. After disappearance the older forecast won in every run. When order and duration coincided, the model could predict the outcome but could not attribute it to either feature. On all 96 first encounters with new intervals the new adjustment was absent.

Each confirmed pair retains 97% of the earlier weight. Earlier paired errors set the adjustment between zero and the full measured difference. A penalty equivalent to four examples of baseline error was chosen in preliminary comparisons. An independent calculation reproduced 1,312 estimates within 2 × 10⁻¹⁵. The [panel](src/CareReading.cs) shows a prediction fixed at reading two. This session memory stores no audio and changes neither stress nor decisions.

[Alex’s transfer of size judgments](https://pubmed.ncbi.nlm.nih.gov/1935007/) inspired the unfamiliar examples. [Zebra finches](https://pubmed.ncbi.nlm.nih.gov/25725348/) had difficulty generalizing across tempo changes in a different task. [African grey researchers](https://pubmed.ncbi.nlm.nih.gov/27672512/) measured hormone metabolites in droppings. These studies do not establish the model’s timing or stress scale.

## The strip behind the screen

![Blue strips A and B have different slopes. A nearer screen hides ten of the 36 columns in X. The measured axes of A and X both round to 11.42 degrees.](form-axis.svg)

**X is a partial view of A.** A memory trained only on B used to accept X too. Adding the orientation of the visible area raised the distance between B and X from 0.241 to 0.354, above the 0.255 match threshold. After two visits with both strips visible, the [updated memory](src/FormMemory.cs) kept them separate and matched each one under cover.

| [768 synthetic scenes per comparison](tests/FormFlankChecks.cs) | Earlier memory | With orientation |
|---|---:|---:|
| Same strip under cover, direct matches | 591 | 591 |
| Same strip, tentative matches | 177 | 177 |
| Different slope under cover, direct matches | 638 | 221 |
| Different slope, tentative matches | 34 | 0 |

**The cost of distinguishing views.** We also presented [pairs of ellipses](tests/FormAxisChecks.cs) that differed by 7–15° in orientation, then reduced their size by a quarter and shifted their alignment with the pixel grid. In 33 of 1,024 pairs at least one view was too small to qualify. Among the remaining 991, correct recall of both views rose from **150 to 495 pairs**. No nearly circular pair was distinguished.

If the same object simply turns, that sensitivity can work against recognition. With only one orientation in memory, matches to the turned ellipse fell from 817 to 480. Matches at the original angle held at 985. Partial cover also cost three tentative matches in 1,024 irregular patches and one in 1,024 wavy bands.

**What is stored?** [Two numbers](src/FormAxis.cs) describe the long axis and how strongly it stands out. They come from the spread of the visible pixel area in the retinal plane. A circle contributes no direction. The [calculation across a gap](src/FormGap.cs) works on a copy. Only measured orientations from confirmed visits enter memory. Earlier records keep their own visit counts. The checks used synthetic data and left the running session and action selection untouched.

[Alex compared attributes of objects](https://pubmed.ncbi.nlm.nih.gov/16812572/). [Griffin was tested on partly hidden shapes](https://pubmed.ncbi.nlm.nih.gov/27206312/). A [pigeon study](https://pubmed.ncbi.nlm.nih.gov/3365942/) considered orientation and reflection. The software distances and angular sensitivity are engineering choices, with no measured African grey threshold implied.

## When the prediction stops fitting

Suppose thirst exceeds the stress signal and sleep pressure exceeds hunger. After one cue, large rises in some needs used to balance large falls in others. Now the same pattern predicts much smaller changes. How long does the old association mislead the observer?

In a [synthetic comparison](tests/OffsetFeedbackChecks.cs) we alternated two cues. Only the first could change its association. We varied six needs while keeping the total load fixed. The observer saw neither the pair of comparisons nor the switch times. Its first prediction was identical across all four schedules with the same history.

![Mean squared error by encounter after a reversal. The adjusted prediction starts worse. Its average error is lower in each group of 32.](order-feedback.svg)

**A** uses the established forecast. **B** adjusts it using recent errors for that cue. In the 256-encounter condition the first prediction after a switch was worse on average with B (**0.550** against **0.398**, 48 switches). The chart isolates this first encounter on the left and includes it in the first group on the right. By encounters 225–256 the errors were **0.113** and **0.163**.

| First cue | Mean squared error A | Mean squared error B | Runs favouring B |
|---|---:|---:|---:|
| Stable | 0.14263 | 0.10437 | 24/24 |
| Reversal every 8 encounters | 0.25811 | 0.25977 | 1/24 |
| Every 64 | 0.26023 | 0.25570 | 24/24 |
| Every 256 | 0.22606 | 0.18891 | 24/24 |

Each row covers 12,288 predictions after 480 initial observations per run across the two cues. Rapid switches hurt B even though the second cue still benefited on average. In a separate [random outcome control](tests/OffsetOrderStudy.cs), error rose slightly from 0.34115 to 0.34187.

**How the observer learns.** The [session memory](src/OffsetOrder.cs) reweights two contributions to the forecast, the relative levels of individual needs and their interactions. It fits both together. Repeated errors can change the sign of either weight. The short record retains 85% per unit of evidence. The [panel](src/CareReading.cs) compares the two root mean squared errors over the same earlier forecasts with 97% retention. These rates are design choices. Repeating events and increasing the sampling rate from 4 to 40 Hz left the tested estimates, saved circuit and action state unchanged.

[Alex’s transfer to new size comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/) and [colour reversals in two other parrot species](https://pubmed.ncbi.nlm.nih.gov/29656091/) motivated the tests. These experiments do not establish this mechanism in an African grey. The calculation describes modelled needs and has no path to action selection.

## How long the sound lasted

Three tones start at equal intervals. The second lasts three times as long as the first. Can that help predict the spectrum of the next sound? The [segmenter](src/Hearing.cs) keeps some quiet samples around each tone. The observer sees the length of the resulting clip.

![Synthetic pulses in green last 160, 480 and 280 ms. Their blue clips last 320, 640 and 440 ms. The gap after the middle clip is 480 ms.](call-length.svg)

**From samples to a prediction.** We passed [generated waveforms](tests/CallLengthWave.cs) through segmentation and spectral encoding in memory. Each of eight streams moved to a new frequency range after 56 groups. The observer saw no group boundaries. Across the next 960 sounds, adding clip lengths reduced average error from **0.638 to 0.523**. All eight streams improved. Randomly rotating the three lengths within each group gave 0.638 with either method. Error is total variation averaged across three parts of a sound. Zero is an exact match.

**A deadline matters.** We replayed one 288-clip sequence with two simulated processing delays. Finishing one sample before the shortest gap closed left 285 complete four-clip sequences. Finishing one sample late broke every fourth-sound prediction, although 191 pairs remained. The 480 ms gap belongs to this example. We did not measure latency on a live device.

**A pattern can mislead.** A separate [test with synthetic spectra](tests/CallLengthStudy.cs) used 64 streams per condition. With a repeating pattern the error fell from 0.656 to 0.522 across 9,216 forecasts, including 964 that kept the previous estimate. When the durations moved one position in the new range, the first group ending became harder to predict. Error rose from 0.649 to 0.936. Even across all 3,072 endings it rose from 0.549 to 0.556.

**Do both time cues help together?** In two matched series we lengthened the onset interval before roughly half the groups. Only the arrangement of clip lengths differed between rows. Each row covers 9,216 forecasts.

| Clip lengths | Spectrum | + onset spacing | + clip lengths |
|---|---:|---:|---:|
| Repeating | 0.656 | 0.620 | 0.542 |
| Rotated at random | 0.656 | 0.620 | 0.621 |

In a separate control where the onset model could already predict every length contrast, the observer made zero extra corrections.

The [session memory](src/CallLength.cs) divides the difference between the two completed clip lengths by their sum. For each phase and incoming band shift it removes what a quadratic fit to [onset spacing](src/CallSpacing.cs) already explains. Only the remaining variation can add evidence. Earlier errors set the weight before the next sound begins. [An independent reconstruction](tests/CallLengthChecks.cs) matched 44 forecasts within 6 × 10⁻¹⁵. Only the [readout](src/CareReading.cs) uses the result.

Species and tasks differ. [Two budgerigars](https://pubmed.ncbi.nlm.nih.gov/690338/) discriminated tone durations. [Alex’s relative size study](https://pubmed.ncbi.nlm.nih.gov/1935007/) inspired the transfer test. Neither study establishes this timing mechanism in an African grey.

## When two comparisons agree

Thirst exceeds social need. Does that tell us how much an increase in some needs will offset a decrease in others? In this synthetic example the answer also depends on whether fatigue exceeds the stress signal. All four cases have the same total load and zero net change.

![Cue A has larger forecasts in the top left and bottom right. Cue B has larger forecasts in the other two cells.](order-interaction.svg)

**Reading the grid.** Rows compare thirst with social need, columns compare fatigue with stress. The first row and column mean “less than”. Each number averages 48 forecasts in squared model units. In the history for A the larger offset went with matching signs. For B it went with opposite signs. The [observer](src/OffsetOrder.cs) received neither the relevant pairs nor the rule.

We excluded the four orders and their full reversals from [training](tests/OffsetJointStudy.cs). After 800 examples per run we changed the levels and supplied no feedback between the eight probes. Adding separate effects gave about 0.837 everywhere. Including interactions put both large offsets above both small ones in all 96 sets of four. It still underestimated the larger target of 1.631. The smaller target was 0.473.

**Do the results depend on those four orders?** With different pairs (hunger versus sleep need, social need versus fatigue) we split all 720 orders into five groups, keeping each order and its reverse together. For each unseen order we asked which cue predicted more offset. With separate effects, 290 rankings were correct. With interactions, 710 were correct. All ten misses came from the 384 orders with at least one pair adjacent in rank.

**What happens when the history is misleading?** In [three further series](tests/OffsetOrderStudy.cs) of 13,824 forecasts each, learning continued after each prediction. Mean squared error with a stable relation fell from 0.34177 to 0.24881. Independent outcomes gave 0.34107 and 0.34115. Reversing the relation raised error over the first 48 forecasts per run from 0.3465 to 0.3871. By the last 48 it fell from 0.3407 to 0.3153. The whole reversal series still slightly favoured the earlier estimate. Scores include fallbacks.

The model fits the remaining forecast error per cue using 21 products of the six relative levels, including squares. Only past paired errors determine the weight. With insufficient evidence it keeps the earlier estimate. An [independent calculation](tests/OffsetOrderChecks.cs) using all 36 products reproduced 231 forecasts within 5 × 10⁻¹⁵. This memory lasts one session and feeds the [readout](src/CareReading.cs) alone.

Testing new values follows the question of transfer in [Alex’s relative size study](https://pubmed.ncbi.nlm.nih.gov/1935007/). A separate [pigeon study](https://pubmed.ncbi.nlm.nih.gov/16812617/) tested multiple features in photographs and reversed one feature. Neither study measured internal load interactions. These software tests cannot establish what a parrot feels.

## Two ends of a band

![A familiar blue strip, its ends beside a nearer grey surface and a possible continuation shown in hatching.](form-flanks.svg)

**A** is the band on two earlier visits. **B** is the current evidence. There is no horizontal, vertical or 45° path across the gap that follows this narrow band. **C** shows one possible outline. A bend or even two separate pieces could give exactly the same view in B.

The [visual comparison](src/FormFlanks.cs) now checks whether both edges follow straight lines over **all** visible slices, within one pixel. It needs one gap, at least three slices on either side and the same nearer 3D surface over the proposed area. The added area cannot exceed the visible area. The [memory](src/FormMemory.cs) keeps the measured colour and counts agreement once. Competing matches cancel the suggestion. Repeating the comparison with the suggestion disabled produced identical saved records.

| [Synthetic views](tests/FormFlankChecks.cs) | Direct matches | Tentative matches before → after |
|---|---:|---:|
| Same band, centred cover, 384 | 196 | 20 → 188 |
| Opposite slope, 384 | 8 | 0 → 0 |
| Same band, off-centre cover, 768 | 591 | 49 → 177 |
| Changed slope, off-centre cover, 768 | 638 | 10 → 34 |

**The hardest control was a slight change in slope.** The extra 24 false suggestions all involved pairs the model already matched when fully visible. It distinguished only 24 of those 768 complete pairs. These counts compare one stored appearance at a time. The new comparison made no proposals for the earlier [wavy bands](tests/FormDiagonalStudy.cs) or [irregular patches](tests/FormBandChecks.cs).

[Alex’s comparisons](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated varying one feature. [Griffin’s study](https://pubmed.ncbi.nlm.nih.gov/27206312/) examined partly hidden shapes in a different African grey. [Imprinting experiments in chicks](https://pubmed.ncbi.nlm.nih.gov/8532500/) offer a separate comparison. The pixel rules are engineering choices. These isolated checks left the live session and decisions untouched.

## Two rings in memory

These two blue rings have nearly the same area. At the larger size, A occupies 340 pixels and B occupies 342. The difference is where the edge turns.

![Trial 24. A has three lobes and B has four. Both appear on a 33 by 33 grid and then on a 23 by 23 grid.](form-detail.svg)

In this example the distance between the larger shapes rose from 0.240 to 0.270. The threshold for combining similar appearances stayed at 0.255. The [visual memory](src/FormMemory.cs) kept two records and matched both smaller rings to their respective records.

**[How often did this work?](tests/FormDetailStudy.cs)** Each of 512 synthetic pairs appeared together on two visits. We reversed their presentation order between samples. We then showed each ring separately at the smaller scale. The observer retained two distinct records and matched both probes in **118 pairs**, up from **76**. No pair with two established records switched identities. In the other 394 cases the new signals still failed to separate the pair. This comparison does not establish that the model counts lobes.

**A cost when part of a shape disappears.** In the [earlier strip experiment](tests/FormDiagonalStudy.cs), we compared the same input against a single familiar shape with ten or thirteen outline measurements. Each row has 1,024 trials. The table counts direct matches and tentative continuations separately. The last two rows show different shapes, so fewer matches are preferable there.

| Behind a strip | Direct, 10 → 13 | Tentative, 10 → 13 |
|---|---:|---:|
| Same wavy band | 815 → 815 | 116 → 107 |
| Same irregular patch | 740 → 731 | 180 → 167 |
| Patch reflected | 85 → 44 | 0 → 0 |
| Bend reversed | 551 → 506 | 36 → 25 |

The [three new responses](src/FormOutline.cs) compare alternating rows between outer and inner columns, make the transposed comparison and measure a checkerboard contrast. Each uses area within the same four by four grid. Only confirmed visible views update them. [Storage checks](tests/FormDetailChecks.cs) verified that older records acquire these values on later visits, with no credit for earlier visits or redraws. A tentative outline cannot train the memory.

[Alex’s comparisons](https://pubmed.ncbi.nlm.nih.gov/16812572/) in the research behind *The Alex Studies* motivated changing one attribute. [Griffin](https://pubmed.ncbi.nlm.nih.gov/27206312/), a different grey, was tested on partly hidden polygons. [Pigeons](https://pubmed.ncbi.nlm.nih.gov/25447512/) were tested with images filtered at different spatial frequencies. The grid and thresholds are model choices. These isolated source checks did not change the live session or direct a response.

## Which need was stronger

Swap the starting levels of fatigue and the stress signal, which includes feather sensation. The total load stays the same. Could that swap change how much the observer expects a rise in some needs to cancel a fall in others?

**[Two opposing histories](tests/OffsetOrderStudy.cs)**

For cue A, more fatigue than stress went with a larger cancellation. For B, the relation ran the other way. After 600 synthetic episodes we tried four combinations at new levels, without giving the model any of the four outcomes. The table shows average forecasts over 48 runs. Within each row only the two indicated levels trade places.

| Cue | Earlier forecast in both cases | Fatigue higher | Stress signal higher |
|---|---:|---:|---:|
| A | 0.836 | 1.240 | 0.429 |
| B | 0.834 | 0.443 | 1.246 |

All 96 comparisons had the expected direction. The forecasts still underestimated the larger cancellation of 1.631. These are changes in squared model readings, with zero net change.

**When experience misleads.** A separate series used three cues and a different pair of needs per cue. After 600 examples we changed all six levels and scored the next 288 predictions in each of 48 runs. With a stable relation, mean squared error fell from 0.341 to 0.123. With independent outcomes both estimates scored 0.341. When the result depended on whether two comparisons agreed, the linear correction also gave no improvement.

![After a reversal, adding relative levels raises error in the first two blocks and reduces it from forecasts 97–144 onwards.](offset-order.svg)

Here every relation reversed. Each pair of bars covers 2,304 forecasts. Blue uses the [earlier estimate](src/OpposedLoad.cs), green adds [relative levels](src/OffsetOrder.cs). The model continued learning. The 35 forecasts without sufficient support kept the earlier estimate and stayed in the scores.

For each of six needs we average its comparisons with the other five. A difference below 0.04 in squared levels reduces that pair’s contribution linearly to zero at a tie. For each cue a centred ridge fit (penalty 0.02) predicts the remaining error as a fraction of the available capacity, weighting by capacity squared. Each unit of evidence retains 97% of history. Only earlier paired errors set the correction weight. [Independent QR calculations](tests/OffsetOrderChecks.cs) reproduced 319 forecasts within 4 × 10⁻¹⁵. This session memory feeds the [panel](src/CareReading.cs) and cannot select actions.

[Alex’s transfer of relative size](https://pubmed.ncbi.nlm.nih.gov/1935007/) in the research behind *The Alex Studies* motivated testing new levels. In [starlings](https://doi.org/10.1016/j.anbehav.2004.12.009), hunger during learning influenced later preference. Neither study tested these drive rankings. The equations are modelling choices and the scores cannot establish a bird’s feelings.

## Before the fourth sound

The [earlier comparison](#two-calls-before-the-next-one) showed that marking the ends of groups made the task much easier. What happens when we remove every marker and leave the timing intact?

The [observer](src/CallSpacing.cs) now compares the last two intervals between sound onsets. A and B have different speeds but the same relative change. In C the spacing stays constant. The question marks have no time stamp. The fourth sound has yet to begin.

![Three known onsets give two intervals. The contrast is minus one third in A and B and zero in C.](call-spacing.svg)

In [64 continuous runs per condition](tests/CallSpacingStudy.cs), the model heard synthetic spectra in bands 2–6, then in bands 7–11. Each row scores all 9,216 sounds in the second range. Lower error means a closer spectrum, measured by total variation averaged over three sections. Each column uses the same sounds.

| Onset intervals | Spectrum alone | With timing |
|---|---:|---:|
| A repeating | 0.656 | 0.534 |
| A changes to B | 0.656 | 0.534 |
| A with each interval varied by up to 30% | 0.656 | 0.570 |
| C repeating | 0.656 | 0.656 |
| Long interval in a random position | 0.656 | 0.656 |
| A with an extra peak per frame | 0.520 | 0.491 |

**Timing could mislead.** We moved the long interval from before the first sound to before the third. For the first ending in the new range, average error rose from 0.649 to 0.864 with timing. Across all 48 endings per run it fell from 0.549 to 0.381. With independent bands, timing helped in only 20 of 64 runs.

For each incoming band shift, the model learns how interval contrast and its square predict the distribution of outgoing shifts. It centres both inputs within that shift and keeps 95% of prior evidence per eligible update. The two ridge penalties are 0.1 and 0.1 × 4/15. Earlier errors set the weight of the correction. [Checks](tests/CallSpacingChecks.cs) reconstructed 39 predictions by QR decomposition. Changing only future onset, delivery speed, clip duration or repeated reads left the tested prediction unchanged.

[Alex’s transfer of relative size](https://pubmed.ncbi.nlm.nih.gov/1935007/) in the work behind *The Alex Studies* motivated testing new ranges. In [experiments with budgerigars and zebra finches](https://www.frontiersin.org/journals/psychology/articles/10.3389/fpsyg.2016.00730/full), tempo changes reduced discrimination. The equal contrasts here follow from the formula. They do not establish rhythm perception in a grey. The [panel](src/CareReading.cs) can report the error. This session memory cannot direct a response.

## Two calls before the next one

Suppose a sound shifts up one frequency band. Does that help predict where the next sound will fall? **The answer depended strongly on whether the simulation marked the breaks between groups.**

In [64 runs per condition](tests/CallShiftStudy.cs) each synthetic sound had three parts. In each part, the strongest band moved one step up or down and then another step in the same direction. The model learned on 64 groups of three sounds in bands 2–6. We moved to bands 7–11 for the next 48 groups. The observer continued learning after every eligible prediction.

![When the group boundaries disappeared, error on the same endings rose from 0.049 to 0.549 with a single peak, and from 0.387 to 0.486 with an extra peak.](call-shift.svg)

Lines show which neighbours the model could link. Filled circles mark the sounds included in the chart. **A** resets the immediate context between groups. **B** keeps the stream intact and scores the same 3,072 endings. **C** scores all 9,216 sounds in that stream. The second column adds a weaker peak in another random band to each frame. Error is total variation averaged across the three parts, from 0 to 1.

**How much did the earlier sound contribute?** With the extra peaks and all sounds scored, error was 0.537 using the [last sound](src/CallTransition.cs), 0.533 using pooled shifts and 0.520 with both sounds available. For independent bands in separate groups, adding context made error slightly worse, from 0.817 to 0.823.

The [new memory](src/CallShift.cs) learns which band shifts follow which others. For each third it counts a path through three bands by multiplying their three energy shares. Each group contributes one unit per third. A shift outside the measured range falls back to the less specific estimate. Two weights learned from earlier errors compare conditional shifts with pooled shifts, then that mixture with the original forecast. They retain 95% of prior evidence per scored triple. Both predictions between consecutive sounds must be ready by the next onset.

[Checks](tests/CallShiftChecks.cs) reconstructed 39 forecasts from scratch and tested late delivery on both links. The [panel](src/CareReading.cs) can show the latest error. This session memory stores no recordings and has no path to a response decision.

[Alex’s transfer of relative size](https://pubmed.ncbi.nlm.nih.gov/1935007/) in the work behind *The Alex Studies* motivated the change of range. [Giret et al.](https://pubmed.ncbi.nlm.nih.gov/21361465/) studied acoustic features of African grey calls. [Starlings](https://pubmed.ncbi.nlm.nih.gov/21911217/) differed in how well they recognized different kinds of sounds after pitch shifts. Our band offsets are a model assumption. These tests used synthetic spectra and do not establish pitch perception or understanding.

## The diagonal behind the strip

Two blue fragments line up across a grey strip. They share no row or column. Could they belong to the same shape?

![A has 232 blue squares. B shows 124 behind a nearer strip. Hatching in C marks 108 possible positions, all unseen.](form-diagonal.svg)

In [this 28 × 28 example](tests/FormDiagonalChecks.cs), **A** is the learned silhouette. **B** is the new input. **C** shows one possible continuation. Two separate fragments could produce exactly the same view. The model stores none of the hatched squares.

The [geometry check](src/FormGap.cs) now also follows both diagonals. It requires two visible samples at each end. A single foreground surface must run across the gap, more than 1% closer than all four samples. The second estimate combines these spans with the horizontal and vertical ones, counting each position once. The hidden area may be at most as large as the visible area. Colour comes only from the visible fragments.

Both estimates [compete against past views](src/FormMemory.cs). Disagreement or an ambiguous match blocks the suggestion. Agreement counts once. The same two confirmed visits, distance below 0.1275 and lead of 0.035 still apply. The model never learns from a proposed continuation.

**[How often the extra direction helped](tests/FormDiagonalStudy.cs)**

Each row has 1,024 synthetic comparisons. The columns count separate outcomes. Only the last column is new.

| Covered view | Direct match | Possible from rows or columns | Extra possibilities with diagonals |
|---|---:|---:|---:|
| [Earlier patch series](tests/FormBandChecks.cs) | 740 | 108 | 72 |
| Reflected patch | 85 | 0 | 0 |
| Wavy band | 815 | 55 | 61 |
| Reflected band | 0 | 0 | 0 |
| Different contour | 109 | 0 | 0 |
| Same slope with the bend reversed | 551 | 3 | 33 |

**A limit worth seeing.** The 33 extra suggestions in the last row concern different silhouettes. All 33 already matched the original when unobstructed. One covered wavy band yielded too little evidence for any comparison. The [memory check](tests/FormDiagonalChecks.cs) produced identical saved records with and without the inferred outline.

The research behind *The Alex Studies* motivates separating what is visible from what is inferred. [Object permanence in a grey parrot](https://pubmed.ncbi.nlm.nih.gov/9090138/) concerned tracking hidden objects. [Young chicks](https://pubmed.ncbi.nlm.nih.gov/8532500/) were tested with partly covered objects. The diagonal sampling rule is a model assumption. These comparisons ran separately from the live session and supplied no action signal.

## When one association changes

In one synthetic example, fatigue falls while stress rises. The two changes cancel in the total squared load. A cue that once went with a large cancellation now goes with a small one. Can the model revise that expectation without treating every other cue as unreliable?

**Only one association changed.** The [observer](src/OpposedLoad.cs) gave recent experience an average weight of **50.7%** for that cue and **0.34%** for the other four. Mean squared error on the changed cue fell from 0.14342 to 0.10452. On the other cues it rose slightly from 0.006051 to 0.006052. The model received no signal marking the switch.

The [comparison](tests/OffsetSwitchStudy.cs) used 48 synthetic runs per condition. In each, five cues appeared in shuffled blocks. After 1,200 observations the six drives changed places and we scored the next 500 forecasts before each update. The sum of squared drives stayed at three. Weights ranged from 0.06 to 0.22. Lower mean squared error is better.

| Condition | Previous estimate | Short estimate | Mixture |
|---|---:|---:|---:|
| Stable associations | 0.006121 | 0.006232 | 0.006122 |
| Order reversed | 0.082953 | 0.041296 | 0.060274 |
| One cue changed | 0.033525 | 0.019401 | 0.025744 |
| Only one block reversed | 0.009781 | 0.009947 | 0.009782 |
| Unrelated cues | 0.103993 | 0.106211 | 0.104006 |

![After reversal, the mixed estimate has lower error than the previous estimate in all five blocks. The short estimate has the lowest error here.](offset-switch.svg)

**The cost of caution.** After a lasting reversal the mixture improved on the previous estimate in all 48 runs. The short estimate adapted faster. But relying on it throughout raised error with unrelated cues. There the pooled forecast ignoring cue identity did best at 0.103430.

Each unit of evidence retains 85% of the short history and 97% of the longer fit. The short fit includes one observation at the previous estimate for the current capacity. Its share is the positive fraction of recent squared error saved, multiplied by the mean saving divided by its root mean square. This discounts isolated large gains. The [panel](src/CareReading.cs) shows the weight and past root mean squared errors. [Independent recomputation](tests/OffsetSwitchChecks.cs) matched 546 forecasts within 3 × 10⁻¹⁵. Repeating events and raising the sampling rate from 4 to 40 Hz left the aggregate correction and saved state unchanged.

[Alex’s transfer of relative size](https://pubmed.ncbi.nlm.nih.gov/1935007/) in the research behind *The Alex Studies* motivated changing the arrangement. [Kea](https://pubmed.ncbi.nlm.nih.gov/34110523/) faced reversals in a choice task. [Monkey cortical recordings](https://pubmed.ncbi.nlm.nih.gov/21317906/) showed different timescales for reward history. The rates above are simulation choices. This session memory estimates changes in simulated needs, without inferring feelings or controlling actions.

## Which tone comes next

A sound rises through three frequency bands. Another passes through the same bands in reverse. Can that difference help predict the *next* sound, even with an unfamiliar middle band?

In [64 synthetic runs per condition](tests/CallTransitionStudy.cs), the middle band changed after 64 pairs. On the first new pair with the old association intact, the mean error was **0.200** with the learned weight on order and **0.502** with the three input sections pooled. With unrelated endings across all 48 follow-up pairs the scores were **0.499** and **0.498**. Lower is better. The score measures how far apart the predicted and observed spectra are, using total variation averaged over three equal sections of the voiced frames.

**What if the association reverses?** The old expectation costs more than pooling for the first two blocks. The first block with a lower mean error spans pairs 17–24. Each point averages 512 predictions. The model keeps learning between pairs.

![After the switch, mean error with learned weighting falls from 0.706 to 0.262. Pooling stays near 0.50.](call-transition.svg)

The [session memory](src/CallTransition.cs) compares two forecasts for the next eligible tonal sound. Each tracks 12 bands per section. The model fits their relative weight from earlier errors, retaining 95% of prior evidence per pair. On the device clock the forecast must be ready by the next onset. A gap over eight seconds or a change in visual context breaks the sequence. [Checks](tests/CallTransitionChecks.cs) replayed the arithmetic from scratch on 63 forecasts. The [observation panel](src/CareReading.cs) can show the latest errors for up to eight seconds. This path saves no audio and sends no commands.

[Chapter 15 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/21) motivated the acoustic comparison. [Giret et al.](https://pubmed.ncbi.nlm.nih.gov/21361465/) tested automated classification of African grey vocalizations. [Cazala et al.](https://pubmed.ncbi.nlm.nih.gov/31147525/) measured sensitivity to local syllable order in zebra finch neurons. The timing, bands and weights are engineering choices. The synthetic results cannot identify a caller or establish what a living grey anticipates.

## When the same cue returns

Imagine five sounds in rotation. After one, fatigue often falls as the stress signal rises. The two changes can cancel in the total. Can the [observer](src/OpposedLoad.cs) learn how much cancels when a sound only has a weak link to the outcome?

**A threshold that was out of reach.** Give every observation weight 0.1. Previously, each erased 3% of the earlier evidence. Just before the same cue returned, its retained weight could never exceed 0.1 × 0.97⁴ / (1 − 0.97⁵) ≈ 0.63. The minimum is 1. Now [evidence of weight c](src/ReliefHistory.cs) retains 0.97ᶜ of prior evidence. Only the matching cue gains weight. With the same room for change every time, the [first forecast](tests/OpposedCreditChecks.cs) arrives at observation 326. There are enough earlier forecasts to compare errors at 651.

**What if the relationship reverses?** We also track squared errors of the pooled and cue estimates with retention 0.85ᶜ. When the cue has done worse recently, its learned share falls in proportion to pooled error divided by cue error. Only predictions made before the outcome count.

![After a reversal, adding the cue starts to help in the third block of 100 observations.](opposed-credit.svg)

The [synthetic study](tests/OpposedCreditStudy.cs) kept total squared load at three and varied which components changed. In each of 32 runs we scored 500 forecasts after 1,000 observations. At weight 0.1, the [previous version](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/58ac054abf9fd229245ff84de09f81dce1412c26/jako-juli/jako/src/OpposedLoad.cs) could score none. Lower mean squared error is better.

| Relation | Pooled | With cue |
|---|---:|---:|
| Stable | 0.10479 | 0.00612 |
| Reversed | 0.10464 | 0.10749 |
| Unrelated | 0.10454 | 0.10495 |

The cost of reversal persisted over the full 500 observations. Omitting the recent error adjustment raised that error to 0.11833. At weight 0.2 the old model adapted faster overall (0.02225 versus 0.06230). Splitting each observation into 2, 10 or 37 parts preserved the four underlying estimates to within 5 × 10⁻¹⁴ in 594 comparisons. Interim forecasts can change the error history.

[Alex’s comparisons](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) in the research behind *The Alex Studies* motivated varying the components while preserving a relation. [Monkey cortical recordings](https://pmc.ncbi.nlm.nih.gov/articles/PMC3079398/) show several timescales for reward history. Both rates are modeling choices. The observer estimates changes in simulated needs, makes no diagnosis of emotion and has no path to action selection. The live session was untouched.

## A mirror pair revisited

[Pair C](#the-direction-of-a-silhouette) used to produce the same eight outline readings. The left and right halves balance each other. So do the alternating columns. What changes if we compare the columns **above and below the middle**?

![The two reflected silhouettes in C. The first scores 0.25 for X and 0.75 for Y, the second 0.75 and 0.25. Only solid tiles count.](shape-bands.svg)

For **X**, the signs alternate by column and reverse in the bottom half. For **Y**, they alternate by row and reverse in the right half. Only occupied area contributes. In the first X diagram two squares count positively and six negatively. The reading is ½ + (2 − 6)/16 = ¼. The [two additional measurements](src/FormOutline.cs) bring the distance between the pair from zero to 0.707. The same matching radius of 0.255 applies.

**[How much carries over](tests/FormBandChecks.cs)**

We used [the 4 × 4 catalogue](tests/FormOutlineStudy.cs) to choose these directions. All 11,873 formerly matching pairs with different silhouettes now separate on that catalogue. All 76,304 single-tile removals that preserved the outer box still matched. A more demanding check used 1,024 new asymmetric patches grown one neighbouring square at a time on an 8 × 8 grid. Each query followed two confirmed visits.

| Matches to the original | [Eight measurements](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/7ecc33467e4a5c347231df4c6032abbd2efd7eca/jako-juli/jako/src/FormOutline.cs) | Ten measurements |
|---|---:|---:|
| Same patch resized from 32 to 23 pixels | 1,024 | 1,024 |
| Horizontal reflection | 245 | 129 |
| Original behind a strip two columns wide | 750 | 740 |
| Reflection behind the same strip | 174 | 85 |
| Covered original, including tentative matches | 860 | 848 |

The extra detail separated 116 more reflections. It also cost ten direct matches when part of the original disappeared. Including [tentative matches](#behind-the-strip), twelve previously supported views lost all support. A mirrored view can still depict the same object. These counts measure sensitivity to its appearance.

[Older records](src/FormMemory.cs) acquire the two values on a new confirmed encounter. Redrawing a frame adds nothing. If simultaneous views agree on the old outline but conflict in the new measurements, only the shared evidence updates. An inferred continuation behind a strip never enters memory. The two values store neither a picture nor a surface label.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) and [Pepperberg’s work with Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated the check on unfamiliar combinations. [Lohmann and colleagues](https://pubmed.ncbi.nlm.nih.gov/3365942/) studied reflection and orientation in pigeons. The measurements here are engineering choices. The check used synthetic scenes and left the running session and action selection untouched.

## Two calls at the same distance

A sound comes from a room shared by two birds. It fits two learned patterns equally well. Can the way the computer rounds numbers give one memory an extra vote?

In **3,520 of 5,120 deliberately tied comparisons**, the [previous version](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/57899c38a4411bc28fd2ed9202813f3a72d3994a/jako-juli/jako/src/PeerRecognition.cs#L145-L185) strengthened one memory. With the new calculation both remained unchanged in all 5,120. These are constructed cases. Their frequency in a room is unknown.

![In one third of the call, A narrows from four bands to three and B widens from four to six. Both end up at distance 0.3125 from Q.](call-shares.svg)

**[Where the extra vote came from](src/PeerRecognition.cs#L145-L201)**

Each call has three successive spectra. The picture shows eight of twelve bands in one spectrum. A and B each start with four equal bands. The next encounter contributes a quarter of the new memory. Rounding gives three bands a total of 255 and six bands a total of 252. Mixing the codes directly gave the six-band observation less influence. B then looked slightly closer to Q.

Jako now learns the **share of each band** in its own third, the same quantity he compares. If the stored and incoming codes sum to `a` and `b`, a desired share `g` requires a step of `g·a / ((1−g)·b + g·a)` on the codes. In the example both memories now overlap Q by 11/16. A smaller distance means a closer match. The existing tie rule can leave both alone.

| Synthetic comparison | Before | Now |
|---|---:|---:|
| [Equal matches](tests/CallMixStudy.cs) that gained an extra vote | 3,520 / 5,120 | 0 / 5,120 |
| Lower one band in one third. Only the closer memory gains one vote | 30,720 / 30,720 | 30,720 / 30,720 |
| [Equal visitor and room matches](tests/CallMixHistory.cs) with an apparent visitor advantage above 10⁻¹⁴ | 440 / 1,280 | 0 / 1,280 |

The old visitor advantage peaked below 0.00088. The extra vote mattered more because it could persist. We varied the frequency position, update order and memory order. In a separate check, 512 synthetic histories of 32 observations each faced five new spectra. Against a direct calculation using proportions, the largest distance error fell from 0.0005104 to below 3 × 10⁻¹⁶. Splitting 45 seconds of new room evidence into 180 steps and reloading midway preserved the learned proportions. Older memories keep their previous estimates until new evidence arrives.

[Chapter 15 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/21) motivated a closer look at acoustic comparisons. [Giret and colleagues](https://pubmed.ncbi.nlm.nih.gov/21361465/) classified African grey vocalizations computationally. [Budgerigar experiments](https://pubmed.ncbi.nlm.nih.gov/4075778/) tested sensitivity to spectral and temporal cues. The three spectra and their learning weights are design choices. We used no recordings and drew no conclusion about whether Jako recognizes Juli. No action rule or live session changed.

## When the useful clue changes

A sound used to predict more relief when hunger outweighed thirst. What if fatigue and sleep pressure become more informative instead? In this synthetic example we changed **which pair of needs carried information**. The forecast received neither the switch time nor the identity of the new pair.

![Six consecutive groups of 32 forecasts after the switch. With weak evidence the green bars become shorter later. With full credit they are shorter at first and slightly taller in the final four groups.](relief-switch.svg)

**[Reading the change](tests/ReliefResidualChecks.cs)**

A (blue) is the [earlier estimate](#when-small-observations-add-up). B (green) can also use recent errors. Lower bars mean smaller mean squared errors, multiplied by 1,000. Each group covers 32 outcomes in each of 64 histories. We varied the switch point between 260 and 380 initial encounters.

At credit 0.1, the first 32 estimates had the same mean error. Over the last 32, error fell from 0.008095 to 0.005126. At full credit, the benefit arrived early and then faded. Over 192 outcomes, B improved on A in **64 of 64** histories at low credit and **63 of 64** at full credit. When the old pair became useful again after just 48 weak observations, the two errors agreed to eight decimal places.

**[When the same clue changes sign](tests/ReliefCreditChecks.cs)**

We also repeated the previous reversal task with two new random seeds, 4791356 and 9270441. Each row averages 128 histories, each with 320 initial outcomes followed by 192 forecasts. On a reversal, B reduced the mean squared error in all 128 histories in each row. It also introduced a small cost when strong evidence stayed consistent or carried no useful information.

| Relation | Credit before → after | A | B |
|---|---:|---:|---:|
| Reverses | 0.1 → 0.1 | 0.012535 | 0.009583 |
| Reverses | 0.1 → 1 | 0.006808 | 0.006081 |
| Reverses | 1 → 0.1 | 0.012464 | 0.010010 |
| Reverses | 1 → 1 | 0.007073 | 0.006205 |
| Stable | 1 → 1 | 0.005260 | 0.005268 |
| Unrelated | 1 → 1 | 0.004130 | 0.004138 |

**[How recent evidence earns weight](src/ReliefComposition.cs)**

Each sensory channel keeps [six additional coefficients](src/ReliefResidual.cs). They learn from the part of the need distribution left after accounting for total load and previous relief. Both forecasts are frozen before the outcome. The weight on the faster estimate minimises past paired error with a penalty for using it. We chose a penalty factor of three in pilot runs to limit shifts under noise. It can reduce the weight to zero. The [panel](src/CareReading.cs) reports these estimates for observation only. The live session, saved memory and decisions were untouched.

Dividing a fixed update into 37 parts changed coefficients by less than 7 × 10⁻¹⁵. Independent numerical integration agreed within 7 × 10⁻⁹ across 768 comparisons. On [unfamiliar combinations](tests/ReliefCompositionStudy.cs) the number of correctly ordered pairs stayed at 190 out of 192.

[Alex’s work on unfamiliar pairs](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated the transfer check. [Pigeon experiments](https://pubmed.ncbi.nlm.nih.gov/26886221/) examined changes in reinforcement timing. [Monkey cortical recordings](https://www.nature.com/articles/nn.2752) found several timescales for reward history. The equations and rates here are engineering choices. These studies do not establish the dynamics of relief in African greys.

## When small observations add up

The same sound might be followed by relief only when one need is particularly strong. Could the model pick up that pattern from many weak links? Previously, if each outcome carried a weight of 0.1, the [comparison of six needs](src/ReliefComposition.cs) **could never qualify**, even with an unbroken run of informative examples.

![Retained mass M against the number n of paired observations. The old curve approaches two thirds. The new one reaches 4.386 after 66 comparisons.](relief-credit.svg)

Every confirmed outcome used to erase 15% of the weight of earlier comparisons. Adding 0.1 each time left a ceiling of 0.1 / 0.15, below the required 1. Now ten observations at 0.1 age the earlier evidence by the same amount as one at full weight. In the illustrated uninterrupted series, total weight reaches 1 at ten comparisons. The separate requirement of six effective observations is met at **66**. This only permits a comparison. The estimated contribution can still be zero.

**[What the estimates gained and lost](tests/ReliefCreditChecks.cs)**

We varied the split between two needs and the overall load. Each row covers 64 synthetic histories with 320 initial outcomes and 192 subsequent forecasts per history. We scored each forecast before updating the model. The numbers are mean squared errors on the last 192 outcomes with seed 7842169. The [earlier version](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/c300ab7544fd8e0ffc2c2cfbaa9161c03f2b8743/jako-juli/jako/src/ReliefComposition.cs) received the same observations. Lower is better.

| Relation to the split | Weight before → after | Earlier | Updated |
|---|---:|---:|---:|
| Stable | 0.1 → 0.1 | 0.011618 | 0.004187 |
| Absent | 0.1 → 0.1 | 0.004105 | 0.003991 |
| Reversed | 0.1 → 0.1 | 0.011625 | 0.012440 |
| Reversed | 0.1 → 1 | 0.006203 | 0.006795 |
| Reversed | 1 → 0.1 | 0.012131 | 0.012354 |

Retaining more evidence helped in the stable case. **All three reversals were harder.** When weight stayed at 0.1 after reversal, the average contribution of the split fell to 6.8%. Its error over the first 32 forecasts was 0.018275, falling to 0.011595 over the last 32. The earlier [new combination comparison](#same-load-with-different-needs) ranked 190 of 192 pairs correctly on this version.

**[What counts as experience](src/ReliefHistory.cs)**

The [sensory trace](src/SensoryCircuit.cs) assigns credit from salience and timing. For credit c and retention r, earlier mass is multiplied by rᶜ. New mass is (1 − rᶜ) / (1 − r). The second moment uses the same formula with r². The fit retains 0.97 per unit, comparative errors 0.85 and excess support above the prior 0.98. These constants are assumptions.

Splitting identical inputs into 2, 10 or 100 parts preserved readiness and the four basic estimates within 3 × 10⁻¹⁵ over 219 comparisons. Intermediate forecasts can change their own subsequent error history. Repeated frames add no outcomes. [An independent calculation](tests/ReliefCompositionChecks.cs) reproduced 436 forecasts within 4 × 10⁻¹⁴. This is a read-only estimate in session memory.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) and [Alex’s unfamiliar pairs](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated the check on new combinations. [Pigeon reversal experiments](https://pubmed.ncbi.nlm.nih.gov/32212774/) motivate measuring errors after a change. Neither task establishes how African greys experience relief.

## Behind the strip

Is there a blue square behind the grey strip? All three scenes produce identical colour images. The lower diagrams show depth across the image, with smaller numbers closer. In B, the strip is visible **through** the gap. In A and C it is in front. Even the visible depth and surface groups are identical in A and C. One contains a square, the other two separate pieces. [The rendered comparison](tests/FormGapChecks.cs) checks the arrays pixel by pixel.

![The top row shows three identical views. Below, a strip at depth 0.4 hides the centre of a square in A and lies over a gap in C. The strip at 0.8 in B lies behind the blue pieces.](shape-gap.svg)

**When a question mark is warranted**

The [geometry calculation](src/FormGap.cs) looks between visible ends of the same surface group along each row and column. Every intervening pixel must belong to one other 3D group and be more than 1% closer than both ends. Crossings count once. The estimate stays inside the visible box and can supply at most half the resulting area. Colour and contrast come entirely from the visible fragments.

Only a view with no direct match, no ambiguity and no colour shift candidate can produce this [tentative comparison](src/FormMemory.cs). It requires a silhouette seen on two confirmed visits, a distance below 0.1275 and a lead of at least 0.035 over any rival. These are engineering choices. The [panel](src/CareReading.cs) counts possibilities separately. Only the visible fragments can form a new memory. Replaying the same scenes with the estimate disabled gave identical learned features and visit counts.

**[The wider strip again](tests/FormOutlineStudy.cs)**

We repeated the [previous comparison](#the-direction-of-a-silhouette) with a nearer surface in the missing columns. Each row has 1,024 new shapes. Reflections keep the strip in place.

| Grid | Direct | Additional possibilities | Of the earlier losses, now tentative | Reflected, direct | Reflected, tentative |
|---|---:|---:|---:|---:|---:|
| 5 × 5 | 474 | 138 | — | 91 | 0 |
| 7 × 7 | 496 | 363 | 12 / 29 | 59 | 7 |
| 9 × 9 | 916 | 94 | 82 / 94 | 173 | 2 |

All 1,886 direct matches stood. Of 595 additional possibilities, 94 concerned the 123 lost matches. The nine extra suggestions for reflected shapes all involved reflections that already matched without a cover. C shows why a strong suggestion can still be wrong.

In [Pepperberg and Nakayama’s study of Griffin](https://www.ocf.berkeley.edu/~knakayama/wp-content/uploads/2019/03/186PepperbergNakayama.pdf#page=7), one African grey applied shape labels learned on 3D objects to partially covered drawings. Here the renderer supplies depth and grouping. The model compares appearances without naming shapes. A flat camera image alone cannot supply this cue. No live session or action selection changed.

## The direction of a silhouette

Look at A. Both shapes have the same colour, width, height and area. Even the average distances from the two centre lines agree. The earlier memory accepted the reflected L as familiar. Now the two views can be learned separately.

![Three silhouette pairs. A separates at 0.559. The moved notch in B scores 0.250, just inside the 0.255 matching radius. C still gives identical measurements.](visible-shapes.svg)

**[What the surface contributes](src/FormOutline.cs)**

Eight numbers describe where a visible surface fills its bounding box. We compare left with right, top with bottom, and different combinations of inner and outer quarters. The calculation reuses the visible areas measured for [colour contrast](src/FormContrast.cs). Missing colour supplies no pigment. The resulting gap can still change the visible shape. The larger of the shape distance and the earlier distance counts. A [shift of the colours](src/FormOffsets.cs) inside the same outline cannot explain a different silhouette.

**[What still looks familiar](tests/FormOutlineStudy.cs)**

We enumerated 7,943 connected shapes spanning a 4 × 4 square. Among the 64,771 pairs that agreed on the earlier shape measures, all matched before and **11,873** still matched. In 59 pairs even the new numbers agreed exactly, as in C. We used this catalogue to develop the measurements. All 7,943 originals still matched at a new position at both 13 and 20 pixels across, up from 12. All 76,304 single-tile removals that preserved the bounding box also matched.

Next we drew 1,024 asymmetric shapes per row, each with a vertical spine and different widths along it. Each query follows two confirmed visits. Counts show direct matches to the original.

| New grid | Reflection, old → new | Resized, new | One column hidden, new | Up to two columns hidden, old → new |
|---|---:|---:|---:|---:|
| 5 × 5 | 1,024 → 247 | 1,024 | 1,024 | 474 → 474 |
| 7 × 7 | 1,024 → 266 | 1,024 | 1,024 | 525 → 496 |
| 9 × 9 | 1,024 → 278 | 1,024 | 1,024 | 1,010 → 916 |

The wider cover cost 123 earlier matches. A visible gap can be a feature or an obstruction. The model cannot always tell them apart. [A previous memory](src/FormMemory.cs) acquires these numbers only from a new confirmed encounter. If two incompatible outlines match the same older trace, their shapes stay out of that update. [Independent area calculations](tests/FormOutlineChecks.cs) agreed for all 1,536 responses. No mask, image or object name enters this record.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) and [Pepperberg’s comparisons with Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated holding colour constant while changing shape. [Lohmann and colleagues](https://pubmed.ncbi.nlm.nih.gov/3365942/) studied mirror discrimination in pigeons. The grid and thresholds are engineering choices. This measures familiarity with a rendered view. It establishes neither object identity nor a concept of reflection. The running session and action selection were untouched.

## When a familiar pattern stops helping

Suppose a sound used to precede a drop in strain when thirst was high. Should that history still matter if the sound now predicts just as little as it does after a tiring flight? The [session model](src/ReliefComposition.cs) can now reduce the contribution of the six individual needs to its next estimate while keeping the underlying fit.

**One contrary observation.** Three copies saw the same synthetic history and the same unexpected outcome. With observation weights of 0.01, 0.5 and 1, the **next** forecast gave the distribution of needs weights of 0.871, 0.579 and 0.221. [The issued forecast stayed unchanged](tests/ReliefCompositionChecks.cs).

**[What happens over time](tests/ReliefCompositionStudy.cs)**

These are mean squared errors over the next 128 encounters after 192 initial ones. Each row covers 64 synthetic runs with a new seed of 3519741. The first numeric column ignores the distribution. The second uses the previous weighting on the same observations. Lower is better.

| Link to relief | Without split | Previous | Updated |
|---|---:|---:|---:|
| Stable | 0.019699 | 0.006605 | 0.006433 |
| One quarter as strong | 0.005774 | 0.005522 | 0.005367 |
| Disappears | 0.004901 | 0.005162 | 0.005128 |
| Returns after 32 encounters | 0.016127 | 0.007734 | 0.007585 |
| Reverses | 0.019848 | 0.012350 | 0.012369 |

After disappearance, the update beat the previous weighting in 41 runs but ignoring the split still won on average. After return, the update beat the previous weighting in 49 runs. After reversal, error fell from 0.023072 to 0.022772 over the first 16 encounters but rose slightly across all 128. On the [earlier first-combination task](#same-load-with-different-needs), correct order fell from 190 to 189 out of 192 while mean squared error fell from 0.000533 to 0.000424.

**How evidence changes.** Each sensory channel compares two forecasts fixed before the outcome. The difference in squared errors, divided by twice the recent mean of the smaller squared errors, changes log odds by at most four times the observation weight. The first pair uses the larger squared error as its scale. Each update moves support 2% back towards 1/8. Above that starting point, the excess scaled to the remaining range multiplies the midpoint of the previous share and full correction. The earlier sample and distance checks still apply. These are engineering choices from pilot runs. [Independent reconstruction](tests/ReliefCompositionChecks.cs) agreed within 5 × 10⁻¹⁴ on 436 forecasts.

[Pepperberg’s work with Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated the check on unfamiliar combinations. A [reversal study in pigeons](https://pubmed.ncbi.nlm.nih.gov/32212774/) provides a comparison for errors around a change. Neither measured these weights in African greys. The estimate feeds only the observation panel. The running session and action selection were untouched.

## Same load with different needs

A quiet afternoon with little water and a tiring flight could end with the same total strain in the model. Would the same sound predict the same relief in both cases? The new [session memory](src/ReliefComposition.cs) learns whether the six contributions to the total tell us anything more. It can give them zero weight.

**[The first unfamiliar combination](tests/ReliefCompositionStudy.cs)**

We grouped the six squared drives into three pairs. During 192 synthetic encounters only one pair at a time moved away from an even split. Next, two pairs changed together for the first time. Two copies of each history received opposite splits with equal totals and the same previous outcome. Neither copy saw the new outcome before scoring.

Across **192 pairs**, the forecast ranked the two outcomes correctly 190 times and reduced the average squared error within 186 pairs. The old forecast tied every pair. Mean squared error fell from 0.005760 to 0.000533. **Swapping the outcomes** while keeping the forecasts raised it to 0.017635. The synthetic training outcomes contained noise. The first comparison used the underlying rule without new noise.

**[When the pattern changes](tests/ReliefCompositionStudy.cs)**

Each row covers 64 new runs of 192 initial and 128 later encounters. These later scores include continued learning and fallbacks. Lower mean squared error is better.

| Later encounters | Earlier model | Full correction | Learned weight |
|---|---:|---:|---:|
| Stable link | 0.019927 | 0.005844 | 0.006843 |
| New combinations | 0.015028 | 0.005679 | 0.006551 |
| Reversed link | 0.019670 | 0.013679 | 0.012214 |
| Lost link | 0.004969 | 0.007156 | 0.005181 |
| No link throughout | 0.004902 | 0.005137 | 0.004901 |

After reversal the learned weight initially hurt. Over the first 16 encounters its error exceeded the earlier model by 0.003696. After the link disappeared it beat that model in just 5 of 64 runs. Its mean weight fell to 0.059 across that phase.

**[What the panel compares](src/CareReading.cs)**

[Relief](src/ReliefHistory.cs) is the hyperbolic tangent of the decrease in total squared load. Each sensory channel learns separately. We remove linear and quadratic contributions of starting load and previous relief, including their interaction, before fitting the remaining differences with ridge penalty 0.0001. A fixed or quadratic split determined by total load produced no comparison. We also skip distant splits above a regularised squared distance of 25.

Each eligible update retains 97% of the earlier weight in the fit and 85% in the error comparison. After six effective paired forecasts, the model chooses a weight from zero to one. It minimises mean squared error plus four times that weight times the baseline error divided by the effective count. Both candidates respect the range of possible relief. These numbers are design choices informed by preliminary runs. The panel shows the frozen comparison and earlier root mean square errors. [Independent calculations](tests/ReliefCompositionChecks.cs) reproduced 437 forecasts within 4 × 10⁻¹⁴. [Replaying the input](tests/ReliefHistoryChecks.cs) at 4 and 40 Hz left the scores and saved state unchanged.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) and [Pepperberg’s work with Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated the check on unfamiliar combinations. [Pompilio and Kacelnik](https://doi.org/10.1016/j.anbehav.2004.12.009) studied hunger during learning in starlings. Neither study establishes these weights or a subjective feeling of relief. The comparison has no path to action selection. The running session was untouched.

## When the corners change colour

Look at [pair D](colour-centres.svg). The corners and the centre trade colours with the remaining patches. The colour totals, centres and second moments stay the same. In saturated red and blue the model can now [learn both patterns separately](tests/FormSpreadChecks.cs).

**[How far that goes](tests/FormContrastStudy.cs)**

We drew every 4 × 4 arrangement with eight red and eight blue cells at 8 × 8 pixels. The 12,870 arrangements formed 8,663 groups by colour moments. We compared each distinct pair within a group once. For the controls we moved each original by one pixel in four directions, extending the edge inside the same outline.

| Synthetic query | Previous direct matches | With local contrast |
|---|---:|---:|
| Different patterns with equal moments | 7,263 / 7,263 | 2,276 / 7,263 |
| Original shifted by one pixel | 50,960 / 51,480 | 50,960 / 51,480 |
| Pair D with varied colours | 4,096 / 4,096 | 2,288 / 4,096 |
| Pair D swapped and shifted | 4,096 / 4,096 | 3,390 / 4,096 |
| Original D with a small colour cast | 3,975 / 4,096 | 3,975 / 4,096 |
| Random black and white patterns shifted | 3,977 / 4,096 | 3,977 / 4,096 |

The first shift control also gave 512 tentative matches in both versions. Eight shifts went unmatched. We used the catalogue to choose the weighting. An early version gave local differences too much weight and kept only 40,608 direct matches on that control. These are development results. A finer pattern with both colours balanced inside each small cell [still fools the model](tests/FormContrastChecks.cs).

**[What enters memory](src/FormContrast.cs)**

Inside each quadrant we compare the left–right colour difference at the top with the one at the bottom. This gives twelve signed RGB responses encoded between zero and one. A change common to all channels counts once. The squared distance has weight 0.05. [The larger distance counts](src/FormSignal.cs) so a difference also visible at another scale is not added twice. Both [independent shift estimates](src/FormOffsets.cs) must also fit the local contrast. Direct area calculations agreed within 10⁻¹² for 3,840 values. If less than half of any cell is visible, the new measurement is absent. [An older trace](src/FormMemory.cs) gains it only after another confirmed encounter. No frame or identity label is saved in this trace.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) and [Pepperberg’s comparison task with Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivate checking unfamiliar pairs. [Cavoto and Cook](https://pubmed.ncbi.nlm.nih.gov/11199512/) studied local and global letters in four pigeons. The grid and weights are engineering choices. The comparisons establish neither an African grey’s visual thresholds nor an understanding of sameness. No live session or decision rule changed.

## When the order stops helping

Suppose a repeat often precedes a rise in simulated stress. Then the association disappears. How long does the model keep using it? In the first 16 encounters after the change the new estimate made **larger errors** than the previous one. Over the next phase as a whole, its error was lower in **52 of 64** synthetic runs. Leaving order out entirely still worked best on average in that condition.

A repeat means that the same internal input led twice, either sound pattern or word novelty. The [earlier estimate](src/StressTransferHistory.cs) uses similar time intervals when evidence at the exact gap is insufficient. We now ask how much of that estimate’s departure from the forecast without order has been useful. The [scale](src/StressOrderScale.cs) can fall to zero or rise to 1.25. It cannot reverse the correction. In the disappearance condition it was zero in 6,356 of 11,463 eligible comparisons. The model keeps fading summaries within the current session. A zero multiplier leaves the earlier association intact.

**[How the calculation learns](src/StressOrder.cs)**

For each sensory channel and strength band we keep separate histories for the two leading inputs. Six effective examples and a measurable correction are required on the current side. The other side then contributes at quarter weight to the fit. Each confirmed pair retains 97% of earlier weight. The fit minimizes squared forecast error with a penalty on squared scale equal to one quarter of past weighted squared error divided by effective sample size. These choices came from preliminary comparisons. Pooling both sides equally had made estimates worse when only the word side lost its association.

The [panel](src/CareReading.cs) gives one forecast, frozen at reading two for the change from reading four to five. All three past errors use the same earlier cases for the current leading input, with no contribution from the current outcome. They are root mean square errors. [Independent reconstruction](tests/StressOrderScaleChecks.cs) checked 686 estimates and 657 three-way comparisons within 3 × 10⁻¹⁵. This is a read-only estimate. It sets neither stress nor any action.

**[Fresh synthetic sequences](tests/StressOrderScaleStudy.cs)**

We used 384 initial and 192 later encounters per run. Initially a rise usually followed a repeat (probability 0.8) and less often a switch (0.2). When the link disappeared both probabilities became 0.5. Each row includes all 12,288 later forecasts, including fallbacks. Values are mean squared errors in units of 10⁻⁸. Lower is better.

| Later encounters | Without order | Previous | Calibrated | Runs improved out of 64 |
|---|---:|---:|---:|---:|
| Stable relationship | 5.408 | 3.976 | 3.925 | 52 |
| Relationship reversed | 5.418 | 4.785 | 4.721 | 59 |
| Relationship disappeared | 5.425 | 5.554 | 5.509 | 52 |
| Unrelated throughout | 5.421 | 5.453 | 5.436 | 44 |
| Opposite signs below and above 20 s | 5.405 | 4.507 | 4.446 | 54 |
| Lost when word novelty led | 5.415 | 4.754 | 4.744 | 37 |
| Lost when sound pattern led | 5.417 | 4.776 | 4.765 | 35 |
| Even to odd gaps | 5.408 | 3.749 | 3.751 | 28 |
| Even to odd gaps with reversal | 5.418 | 4.820 | 4.745 | 61 |

For stable associations, moving to odd gaps slightly worsened the overall error. The first sight of each odd gap alone went the other way, from 3.880 to 3.849 across 768 forecasts. When the gap or strength at a given gap determined order, neither control used the multiplier.

[Alex’s transfer of relative size](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivated testing unfamiliar intervals. [Two other parrot species](https://pubmed.ncbi.nlm.nih.gov/29656091/) took part in reversal tasks. [African grey data](https://pubmed.ncbi.nlm.nih.gov/27672512/) concern hormone metabolites. The auditory relationships and the constants above are simulation assumptions.

## A stripe in the middle

Follow each column down. Half of every square is gold. The centre of that colour stays put, even when the stripe splits in two. The previous visual memory matched every inverted pattern in A–C. In the new comparison **600 of 6,144** still looked familiar.

![The top and bottom patterns swap colours. A and B exchange the middle and edges, C reverses a diagonal, D exchanges the corners and centre with the remaining patches.](colour-centres.svg)

**[Synthetic comparisons](tests/FormSpreadChecks.cs)**

Each trial used an 8 × 8 surface, two prior encounters and one query. Each row uses 2,048 new colour pairs. The diagram illustrates the layouts. The last column keeps the layout and shifts red and blue in opposite directions by four levels. Both versions gave the same counts in that control.

| Layout | Inverted, before | Inverted, now | Same layout under a colour cast |
|---|---:|---:|---:|
| A · left and right | 2,048 | 176 | 1,996 |
| B · top and bottom | 2,048 | 176 | 1,981 |
| C · diagonals | 2,048 | 248 | 1,973 |

None of the inversions produced a tentative displacement match. **D fooled the model at this stage** even in saturated red and blue. Every row and column is balanced and both axes are mirror symmetric. All three new measurements cancel. The model cannot infer identity from this evidence alone. [Local contrast](#when-the-corners-change-colour) adds evidence within each quarter.

[The new measurements](src/FormSpread.cs) compare each of 13 colour responses with x², y² and xy over visible pixels. The coordinates span −1 to 1. The model uses the larger of the old distance and the new distance, with half amplitude for the more edge-sensitive measurement. [Displacement estimates](src/FormOffsets.cs) still come from colour amounts and positions. Both estimates must also fit the spread. [Direct recalculation](tests/FormOffsetChecks.cs) agreed within 10⁻¹² on 39,936 changes across irregular masks. [Earlier memories](src/FormMemory.cs) acquire the 39 numbers only on a confirmed new encounter. No image or action is stored in this trace.

[Alex’s comparisons](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) concerned colour, shape and material. [Orientation responses in pigeons](https://pubmed.ncbi.nlm.nih.gov/20463233/) come from another species. The equations and weights are engineering choices. The counts describe an isolated program run, with no test on the running birds.

## When the meaning of a repeat changes

At first, a repeated auditory signal usually preceded a rise in simulated stress. Later, the other signal taking the lead predicted that rise. Across **40 new runs**, a short history of confirmed outcomes reduced the mean squared error in every run after this reversal. When the association simply vanished, the short history made the average error slightly worse.

**[What changes with experience](src/StressTransferHistory.cs).** The two inputs are sound pattern and word novelty. A repeat means the same input was stronger twice. The [earlier interval comparison](src/StressOrderTransfer.cs) estimates how unexpected the repeat or switch is after allowing for the two peak strengths. We now keep this difference even when older outcomes cancel each other. We measure how it covaries with the error of the forecast that omitted the preceding input. Either sign can emerge. An exact interval estimate still takes precedence.

The recent calculation retains 80% of its weight per eligible comparison. It needs both orders, variation and six effective examples. We add 0.25 to the sum of squared deviations to stabilize the slope. A second comparison retains 97% of its weight and learns how much to use the recent estimate from paired errors. Its penalty equals six times the previous mean squared error of the established forecast. These are engineering choices. The [panel](src/CareReading.cs) shows the recent weight and both past errors on the same examples. The forecast freezes at reading two, before the change from reading four to five. It never sets stress, attention or behaviour.

**[Fresh synthetic sequences](tests/StressTransferHistoryStudy.cs).** We compared several ways to weight recent evidence before using new random streams for this table. Each condition had 40 runs of 384 initial and 192 subsequent encounters. The table covers all 7,680 later forecasts per row, retaining the previous estimate whenever the comparison lacked support. Errors are mean squares in units of 10⁻⁸. Gaps ranged from 8 to 32 seconds. In the first condition a rise followed a repeat with probability 0.8 and a switch with 0.2.

| Later encounters | Earlier model | With recent evidence |
|---|---:|---:|
| Same relationship | 3.918 | 3.881 |
| Relationship reversed | 5.467 | 4.727 |
| Reversed and moved from even to odd gaps | 5.657 | 4.753 |
| Relationship disappeared | 5.506 | 5.507 |
| Opposite relationships below and above the 20 s boundary | 4.486 | 4.493 |
| Unrelated outcomes throughout | 5.407 | 5.409 |

On the first encounter with each odd gap alone, the reversed case still had high error, 7.451 versus 7.970 previously. With a stable relationship those 480 first encounters worsened from 3.782 to 3.801. [Independent reconstruction](tests/StressTransferHistoryChecks.cs) reproduced 442 recent estimates, including 428 paired comparisons, within 6 × 10⁻¹².

[Alex’s transfer of relative size](https://pubmed.ncbi.nlm.nih.gov/1935007/) inspired the new examples. [Reversal learning in two other parrot species](https://pubmed.ncbi.nlm.nih.gov/29656091/) concerned colour choices. [African grey stress research](https://pubmed.ncbi.nlm.nih.gov/27672512/) measured hormone metabolites. None of these studies establishes a link between repeated sounds and stress in a grey parrot.

## When the last stripe disappears

In the [first comparison](#a-stripe-on-the-other-side), sliding four stripes by one pixel inside a fixed square cost 888 direct matches out of 4,096. Could the same colours still account for the difference? [FormOffsets](src/FormOffsets.cs) measures the contributions at the edges of the visible patch, including holes. It estimates the effect of shifting the colours up, down, left or right by at most one pixel. At a newly exposed edge the calculation keeps the visible edge colour. It never samples behind an occluder.

**Two checks on the same view.** Colour averages and spatial moments each give a displacement estimate. Each estimate must reduce the error in the other set of measurements. [Form memory](src/FormMemory.cs) only tries this outside the direct match radius. It requires a residual below 0.19125, a lead of at least 0.035 over the next candidate and two prior visits with spatial colour data. A close contest stays unresolved. The [observation panel](src/CareReading.cs) counts possible matches separately. A hypothesis cannot add visits or train a stored appearance. The new view can still be learned from its own encounters.

**[Two bands of stripes](tests/FormOffsetStudy.cs).** Each row covers 2,048 synthetic squares with two palettes, four possible directions and a variable dividing line. The colour cast changes red and blue in opposite directions by four levels. The width of the final stripe before the shift determines whether any of it survives.

| After a one-pixel shift | Direct | Possible | Unresolved |
|---|---:|---:|---:|
| One pixel of the stripe remains | 2,030 | 18 | 0 |
| One remains, with cast | 1,752 | 248 | 48 |
| Stripe gone | 1,776 | 2 | 270 |
| Stripe gone, with cast | 1,234 | 8 | 806 |

[Recomputing 19,968 coefficients from moved pixels](tests/FormOffsetChecks.cs) gave a maximum absolute discrepancy below 7 × 10⁻¹⁶. In the [original set](tests/GradedFormStudy.cs) all 888 missed shifts became possible matches. Reversal and total palette replacement produced no extra matches. Changing a single stripe without moving it produced one possible match. A resemblance alone cannot establish motion or identity.

[Alex’s comparisons](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivate separating colour from shape. [Four pigeons tested on drawings](https://pubmed.ncbi.nlm.nih.gov/9438964/) provide a separate comparison for rearranging or removing parts. The displacement model and thresholds are engineering assumptions. The checks used no live birds or sessions and changed no action selection.

## A stripe on the other side

A grey surface changed from 127 to 128 on each RGB channel. The [old colour bins](src/Flock.cs) put all its pixels in a different group. Meanwhile four stripes in reverse order produced exactly the same histogram. In the [new form memory](src/FormMemory.cs), adjacent colours can share a response. Each appearance also carries a coarse record of where its colours were strongest.

**[What the surface contributes](src/EyeSurfaces.cs).** Visible pixels vote in overlapping brightness and hue channels. Hue wraps around red. The two sets blend as the spread between the highest and lowest RGB components rises from 16.5 to 40.5. We centre horizontal and vertical positions on the visible part of the patch. The [additional trace](src/FormSignal.cs) holds ten mean responses and 26 spatial moments, two for each response and each RGB component. It stores no pictures. The original profile remains usable. A saved form gains the new trace only after another qualifying encounter. Repainting one capture adds no visit.

**[First look after two visits](tests/GradedFormStudy.cs).** Each model learned the same square with four equal stripes. The table counts familiar readings on the next presentation in a second set of 4,096 synthetic palettes. A colour cast adds the indicated number of levels to red and subtracts it from blue, or vice versa.

| Change to the square | Original | With colour and position |
|---|---:|---:|
| Cast of 4 levels | 2,129 | 4,057 |
| Cast of 8 levels | 1,169 | 2,363 |
| Replace one stripe | 414 | 363 |
| Replace all four colours | 7 | 0 |
| Reverse stripe order | 4,096 | 31 |
| Shift stripes one pixel within eight columns | 4,096 | 3,208 |
| Change outline to a wide rectangle | 0 | 0 |

**The tradeoff.** The shift hid part of the last stripe and extended the first. The new comparison lost 888 matches. A familiar appearance is evidence about a view. It cannot establish the identity of an object that has turned around.

In [120 local and shared 3D comparisons](tests/GradedFormChecks.cs) a one-level step across a bin boundary split all 120 appearances in the original memory and none in the new one. Separate checks covered 8,192 colours and 6,656 spatial coefficients on partly covered surfaces. The tests used synthetic input. The change leaves flight, attention and speech selection untouched.

[Alex’s comparisons of colour, shape and material](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated the separate controls. [Chicken experiments](https://pubmed.ncbi.nlm.nih.gov/25609782/) measured colour thresholds under different illumination. The RGB widths and spatial weights are engineering choices. The display supplies no ultraviolet measurement.

## When the pause changes

If two sound alerts arrive ten seconds apart, what can nine and eleven seconds tell us? In the [earlier comparison](#which-signal-came-before), gaps varied from 8 to 32 seconds and **none of 5,120 forecasts** had enough evidence at the exact interval. The [new observer](src/StressOrderTransfer.cs) could compare 4,779 of those forecasts using other intervals. A repeat here means that the same pathway led twice, either sound pattern or word novelty. It says nothing about whether two words were identical.

The observer compares repeats with switches **inside each earlier interval**. It first removes the effects of both signal strengths and their squares and product. One strength could otherwise indicate a repeat at ten seconds and a switch at eleven. In all three controls where timing, strength or their combination determined the order, it withheld every estimate. An exact estimate takes priority. A well sampled interval with only one order also blocks transfer.

For a sparse interval we exclude its own observations. The two estimates give progressively less weight to gaps as their ratio to the query approaches a factor of √2 or 2 in either direction. A comparison loses weight as the strengths explain more of the order. Each side needs six effective examples and a total weight of one. Earlier errors set the weights of the two estimates and the original forecast. At reading two we freeze a forecast of the stress change from reading four to five. Only confirmed outcomes update the observer. [The panel](src/CareReading.cs) marks transferred estimates. They never enter stress or action selection.

**[Synthetic study](tests/StressOrderTransferStudy.cs).** In 32 runs we used 320 initial episodes and kept learning over 160 more per run. A repeat predicted a rise with probability 0.8 and a switch with 0.2 unless specified. The table gives mean squared error in units of 10⁻⁸, including cases where the original forecast stood.

| Later episodes | Count | Original | With transfer |
|---|---:|---:|---:|
| Variable gaps, 8 to 32 seconds | 5,120 | 5.368 | 3.945 |
| Association changes direction at 20 seconds | 5,120 | 5.393 | 4.525 |
| Association disappears | 5,120 | 5.370 | 5.477 |
| First encounter with each odd gap after even gaps | 384 | 5.314 | 3.694 |
| Same first encounters with the association reversed | 384 | 5.381 | 7.332 |

Transfer had support on 380 of the 384 first encounters. With just two initial gaps of 8 and 32 seconds, there was no record of transfer errors and the first forecasts at 9 and 33 seconds stayed unchanged. [Rebuilding 483 estimates from individual observations](tests/StressOrderTransferChecks.cs) reproduced both corrections within 9 × 10⁻¹⁶.

[Alex’s work on relative size](https://pubmed.ncbi.nlm.nih.gov/1935007/) inspired the test on new examples. [Zebra finches in a rhythm study](https://pubmed.ncbi.nlm.nih.gov/25725348/) did not generalize across changes of tempo. [African grey researchers](https://pubmed.ncbi.nlm.nih.gov/27672512/) measured corticosterone metabolites in droppings. The intervals, weights and stress scale here are model assumptions. The errors show how easily a familiar relationship can mislead the observer.

## Which signal came before

At the second body reading the stronger auditory signal comes from a sound pattern or from word novelty. Does it help to know which one was stronger last time? After a simulated reversal, using that history reduced error in **28 of 32 runs** over 160 forecasts. Mean squared error increased by 3.458 × 10⁻⁸ over the first 16 forecasts and fell by 1.270 × 10⁻⁸ over the last 16, relative to the earlier forecast. When the association disappeared completely, keeping that history cost accuracy in all 32 runs.

**[What the observer learns](src/StressOrder.cs).** Take two consecutive confirmed five-reading windows from the same sensory channel with both peaks in one 0.05 band. Compare repeats and switches at the same gap between second readings, holding the current dominant input fixed. A repeat means the same pathway dominated. Two different words can count as a repeat. The [panel](src/CareReading.cs) can show the two pathways, elapsed seconds, predicted stress change from reading 4 to 5 and past errors on matched cases. The session keeps no recordings or word identities here. These estimates have no path to action selection or stress itself.

Each pair contributes the product of its two weights. The observer learns from errors of the [earlier forecast](src/StressStrength.cs), removing linear, squared and joint effects of both strengths from error and repetition. Each order needs six effective examples and a weight of at least one. Long and recent histories retain 97% over ten and one eligible pairs respectively. Earlier paired errors determine the mixture with the original forecast. Learning waits for confirmation. [Rebuilding the estimates](tests/StressOrderChecks.cs) from individual examples reproduced 794 pairs of corrections within 7 × 10⁻¹⁷.

**[Changing the sequence](tests/StressOrderStudy.cs).** Each run started with 320 episodes at four alert levels from 0.821 to 0.824. We then used 0.8225 and kept learning. Gaps were 8 or 32 seconds. A later rise had an 80% chance with the listed feature and 20% without it. Independent outcomes had a 50% chance. Each row gives mean squared errors over 5,120 later forecasts in units of 10⁻⁸. The recent estimate uses the longer history where recent evidence is insufficient.

| Predictor of a later rise | Earlier forecast | Long | Recent | Mixture |
|---|---:|---:|---:|---:|
| Repeat | 5.368 | 3.428 | 3.586 | 3.474 |
| Switch | 5.370 | 3.558 | 3.692 | 3.600 |
| Repeat at 8 s, switch at 32 s | 5.392 | 3.547 | 3.700 | 3.592 |
| Repeat, then switch after training | 5.393 | 7.639 | 5.100 | 5.150 |
| Repeat, then no association | 5.370 | 6.351 | 5.734 | 5.720 |
| No association throughout | 5.354 | 5.413 | 5.466 | 5.408 |

**Limits.** Changing the gaps to 9 and 33 seconds left 2,957 supported comparisons out of 5,120. With gaps drawn uniformly from 8 to 32 whole seconds there were none. The observer also withheld every comparison in five controls where timing, either peak or their combination determined the order. More complicated dependencies can remain.

[Alex’s transfer to new examples](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivated the new level. [Zebra finch recordings](https://pmc.ncbi.nlm.nih.gov/articles/PMC7217825/) show that the response to a repeated sound can depend on the preceding sequence. [African grey research](https://pubmed.ncbi.nlm.nih.gov/27672512/) measured hormone metabolites in droppings. Our intervals, stress scale and memory rates are assumptions. This comparison cannot determine what a bird feels.

## When the old cue points the wrong way

A familiar word used to predict a repeat of the last visual detection. After a longer pause it predicts a change instead. In [48 simulated runs](tests/SightTransferStudy.cs) the observer learned from its own errors without receiving the switch time. At 96 seconds the mean squared error over the first 16 pairs fell from **0.2933 to 0.2755**. Omitting transfer scored 0.2851. When the old association held, the new estimate initially cost a little accuracy (0.1996 to 0.2004).

**[What changes with experience](src/SightResidual.cs).** Before the outcome arrives, the observer records whether evidence from other pauses points toward a detection or a miss. It compares earlier prediction errors for those two directions at similar pauses. It removes the trend with log pause separately after hits and misses, then shares a slope across the two states. Stronger contrasts receive more weight. Evidence halves over 32 confirmed transitions. The correction cannot exceed the current contrast. When timing alone distinguishes the directions at 96 and 100 seconds, [all 160 forecasts](tests/SightResidualChecks.cs) stay unchanged.

**[Two new pause ranges](tests/SightResidualStudy.cs).** In 160 initial pairs, X predicted an 80% chance of repetition and Y predicted 20%, except in the random control. We moved the familiar word to the other position, used a new companion every time and interleaved pauses of 88–104 and 176–208 seconds. Each row covers all 5,120 later forecasts across 32 runs. The pooled control uses the full earlier history without weighting by pause similarity. The separate control fits different slopes after a hit and a miss. Lower is better.

| Later association | Earlier estimate | Pooled ranges | Separate slopes | Local correction |
|---|---:|---:|---:|---:|
| Unchanged | 0.1795 | 0.1720 | 0.1778 | 0.1765 |
| Reversed | 0.2118 | 0.2094 | 0.2100 | 0.2094 |
| Reversed only after longer pauses | 0.2144 | 0.2037 | 0.2058 | 0.2016 |
| Reversed only after detections | 0.1766 | 0.1785 | 0.1763 | 0.1770 |
| Disappears | 0.2572 | 0.2593 | 0.2580 | 0.2578 |
| Random throughout | 0.2552 | 0.2555 | 0.2553 | 0.2553 |
| Only pause range predicts repetition | 0.1963 | 0.1980 | 0.1968 | 0.1969 |

When the relationship stayed stable, pooling all pauses worked best. Local correction beat the earlier estimate in all 32 runs with a reversal confined to longer pauses, but lost accuracy when the association disappeared. The [panel](src/CareReading.cs) compares only eligible classes with equal weight per speech window. Session totals inform observation only.

[Alex’s transfer to unfamiliar object features](https://pubmed.ncbi.nlm.nih.gov/16812572/) and [pigeon reversal experiments with altered intervals](https://pubmed.ncbi.nlm.nih.gov/23066981/) motivate distinct controls. These synthetic forecasts measure detector prediction. They cannot establish word comprehension.

## When strength gives away the source

At four successive alert levels, **0.821 to 0.824**, the stronger input alternated between a sound pattern and word novelty. The [previous estimate](#when-two-alerts-almost-coincide) allowed all 3,840 comparisons even though strength alone identified the input. The [new estimate](src/StressStrength.cs) held back all 3,840. When source varied independently and predicted later stress, it retained all 3,840 comparisons. These were [synthetic sequences](tests/StressStrengthStudy.cs).

**How prior experience counts.** Within each sensory channel the [observer](src/StressNeighbours.cs) searches earlier confirmed internal alerts less than 0.01 away, nearest first, including ties. In the first six effective observations each source must contribute at least half a typical weight (sum of squared weights divided by total weight). It looks for 24 effective observations overall and requires six per source with at least one unit of weight each. The effective count is total weight squared divided by the sum of squared weights. If comparison fails, past errors near this strength can still refine the body forecast, pooled across sources. The wider estimate can still use source information. The [panel](src/CareReading.cs) distinguishes missing local evidence. This session memory records neither audio nor word identities. It cannot select an action.

**How much history helps?** In [16 runs](tests/StressNeighbourChecks.cs) we varied 64 levels by up to 4% of their spacing. Each row counts fine comparisons over the next 120 episodes per run. Learning continued after every confirmed outcome.

| Relation and order | Earlier episodes per run | Wider neighbourhood alone | Both neighbourhoods |
|---|---:|---:|---:|
| Fixed by strength, cyclic | 240 | 1,920 | 1,920 |
| Fixed by strength, cyclic | 960 | 1,920 | 0 |
| Fixed by strength, random | 240 | 1,884 | 1,531 |
| Fixed by strength, random | 960 | 1,853 | 50 |
| Independent, random | 960 | 1,917 | 1,882 |

The 50 remaining comparisons show what sparse exposure can hide. In the four-level example the mean squared error for the stress change from reading 4 to 5 fell from 3.118 to 3.104 in units of 10⁻⁸. With a fading alert it rose from 3.486 to 3.501. A separate calculation reproduced 492 neighbourhood histories to within 6 × 10⁻¹⁴.

[Alex’s transfer tests](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated the use of unfamiliar values. [African grey researchers](https://pubmed.ncbi.nlm.nih.gov/27672512/) measured hormone metabolites in droppings. [Zebra finch recordings](https://pubmed.ncbi.nlm.nih.gov/18287545/) distinguished surprise from acoustic intensity. The thresholds and stress variable here are model choices. [Matching research](https://pubmed.ncbi.nlm.nih.gov/4005368/) explains why retaining more comparisons can weaken their interpretation.

## When two alerts almost coincide

In 3,840 simulated episodes the word signal was stronger only at the middle of three alert levels, 0.821, 0.822 and 0.823. The earlier observer allowed a source comparison every time. The [finer estimate](src/StressStrength.cs) allowed **none**. Knowing the strength already identified the source. It could still predict the later change in simulated stress.

**Learning from one encounter.** Above 0.65 the internal alert activates up to two neighbouring sites spaced 0.005 apart. They split one observation by distance. The [fit](src/StressSignal.cs) accounts for initial stress, the auditory rise, the rest of the first change and a quadratic response to strength. For a source comparison, both inputs need six effective observations each at the same site, covering at least half the query weight. The wider comparison must also be possible. We retain 97% of the fine history over ten eligible episodes. Prediction errors retain 97% per episode. One confirmed outcome updates those errors once. The [panel](src/CareReading.cs) flags missing support. No forecast drives a response.

**[Changing conditions](tests/StressStrengthStudy.cs).** In 32 runs of 240 initial and 120 later episodes, starting stress changed from 0.31 or 0.54 to 0.34 or 0.57. The middle of three levels (0.810, 0.822 and 0.834) or a stronger word signal predicted an 80% chance of another rise versus 20% otherwise. Joint trials averaged those probabilities. In the two “then” rows, source and strength varied independently after initially coinciding. In the shifted row all three levels increased by 0.007. The table gives mean squared errors for change from reading 4 to 5 in units of 10⁻⁸. Both fine columns use the earlier forecast when the new blend lacks evidence. Short memory retains 97% per episode. Counts refer to comparisons available with longer memory.

| What predicts the later rise | Earlier | Fine, short memory | Fine, longer memory | Source comparisons |
|---|---:|---:|---:|---:|
| Linked | 3.302 | 3.275 | 3.126 | 0 |
| Linked, levels shifted | 3.300 | 3.323 | 3.232 | 0 |
| Then strength | 4.513 | 3.300 | 3.134 | 2542 |
| Then source | 3.367 | 3.464 | 3.481 | 2542 |
| Strength throughout | 4.421 | 3.271 | 3.107 | 3840 |
| Source throughout | 3.361 | 3.373 | 3.261 | 3840 |
| Both | 4.390 | 4.172 | 3.968 | 3840 |
| Random | 4.615 | 4.641 | 4.537 | 3840 |
| Three close levels | 3.302 | 3.275 | 3.126 | 0 |
| Four alternating levels | 3.211 | 3.242 | 3.118 | 3840 |
| Decaying alert | 3.739 | 3.739 | 3.486 | 6 |

**A limit.** With four alternating levels from 0.821 to 0.824 the source was again predictable from strength alone. The quadratic adjustment missed that pattern in all 3,840 cases. When only source remained informative after separation, longer memory beat the earlier estimate in only one of 32 runs.

**A fading signal.** We sampled a unit alert at random ages up to 0.45 s using the [existing decay law](src/Cognition.cs). A value between 0.78 and 0.88 predicted the later rise. Of 3,840 cases, 3,561 had an earlier comparison. On those same cases longer memory supported 2,089 combined forecasts versus zero with short memory. Only six offered a fine source comparison. [Independent equations](tests/StressStrengthChecks.cs) reproduced 417 forecasts in two channels.

[Alex’s comparisons with unfamiliar features](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated the change of conditions. [African grey research](https://pmc.ncbi.nlm.nih.gov/articles/PMC5028759/) measured corticosterone metabolites in droppings. [Zebra finch recordings](https://pubmed.ncbi.nlm.nih.gov/18287545/) compared surprise and acoustic intensity. Our internal alert, spacing and memory times are simulation choices. They give no measure of a bird’s subjective experience.

## After a longer pause

A familiar word moves to the end of a new pair. The pause stretches to 96 seconds for the first time. Should the observer still expect the visual detector to repeat its last result? Across 48 simulated reversals the new blend made smaller errors than the earlier estimate in all 48 runs over the first 16 pairs. **Omitting the transferred prediction did even better on average.** When the association held, the earlier estimate remained best.

**Where the evidence comes from.** In each distant [pause band](src/SightNeighbours.cs), compare this word to others after a detection and separately after a miss. Both comparisons must survive adjustment for log pause length in the same band. A shared observation splits its weight between bands. Excluding bands within two grid steps keeps the local observations out of the distant contrast. The [observer](src/SightTransfer.cs) pools only the difference between the two word effects, with a unit penalty. It learns the size of the correction from earlier errors.

**[Changing the pause](tests/SightTransferStudy.cs).** Every companion word was new. In the first 160 pairs, X predicted an 80% chance of repetition and Y predicted 20%. At the position change we kept, reversed or removed that relationship. In the timing controls, the middle pause (22–26 s) took the role of X and both extremes (11–13 and 44–52 s) took the role of Y. Word and timing agreed by chance, with 90% probability or always. These controls switched to 50% repetition at 96 s. The random case used 50% throughout.

| Pattern | Earlier | Transfer | Without transfer | New blend | Eligible / 7,680 |
|---|---:|---:|---:|---:|---:|
| Stable | 0.1915 | 0.1919 | 0.2039 | 0.1996 | 406 |
| Reversed | 0.3142 | 0.3440 | 0.2851 | 0.2933 | 418 |
| Disappears | 0.2808 | 0.2848 | 0.2718 | 0.2740 | 394 |
| Timing | 0.2867 | 0.2873 | 0.2868 | 0.2869 | 395 |
| Timing, 90% linked | 0.2745 | 0.2754 | 0.2745 | 0.2746 | 429 |
| Timing, fully linked | 0.2751 | 0.2813 | 0.2751 | 0.2751 | 0 |
| Random | 0.2638 | 0.2642 | 0.2639 | 0.2639 | 406 |

Errors are mean squared errors over the first 16 new pairs per run. Counts cover **all 160** per run. The new blend uses the earlier prediction, a local timing baseline and its transfer correction only while a distant comparison exists and a local one is missing. Previous errors at similar pauses determine the weights. The control removes the third option. Without distant evidence the transfer column equals the timing baseline. The blend keeps the earlier estimate outside eligible cases. [Independent calculations](tests/SightTransferChecks.cs) reproduced 599 distant contrasts across three camera sequences. Statistics stay in the session and feed the [readout](src/CareReading.cs) only.

[Alex compared objects with unfamiliar features](https://pubmed.ncbi.nlm.nih.gov/16812572/). [Pigeon matching experiments](https://pubmed.ncbi.nlm.nih.gov/7175446/) varied time between trials and delay within trials separately. The pauses and forecasts here are simulation choices. Predicting a detector reading cannot establish word comprehension.

## When the middle signal always comes from a word

Suppose word novelty supplies every medium alert and sound patterns supply every low and high alert. The [pooled forecast](#two-reasons-for-the-same-rise) could compare sources in all 3,840 test episodes. The [new comparison](src/StressSignal.cs) found **zero** examples with enough evidence to separate them at similar strengths. It could still forecast the later change in simulated stress.

**What reaches memory.** At the second body reading the observer takes the larger internal alert before the body scales its effect by the remaining stress range. This value is distinct from microphone volume. Within each sensory channel we estimate a separate baseline in seven bands, each 0.05 wide above 0.65. Only deviations within bands contribute to the shared slopes. Both sources need six effective observations each in the current band. Ties and zero rises provide no evidence. The [panel](src/CareReading.cs) flags a lack of local support. Its combined forecast can still use the pooled estimate. The mixing weight comes from previous errors on the same episodes.

**[Changing conditions](tests/StressPeakStudy.cs).** In 32 runs, starting stress changed from 0.31 or 0.54 to 0.34 or 0.57 after 240 episodes. Alert levels 0.72, 0.82 and 0.92 rose by 0.007. For 120 more episodes, learning continued. A medium alert or a stronger word signal predicted an 80% chance of a later rise versus 20% otherwise. Joint trials averaged those probabilities. In the two “then” rows, strength and source first travelled together and then varied independently. Mean squared errors for change from reading 4 to 5 are in units of 10⁻⁸. Wins count runs where the blend beat pooling.

| Predictor | Pooled | By band | Blend | Wins / 32 |
|---|---:|---:|---:|---:|
| Linked | 3.125 | 3.053 | 3.102 | 22 |
| Then strength | 4.445 | 3.061 | 3.132 | 32 |
| Then source | 3.152 | 4.143 | 3.231 | 1 |
| Strength throughout | 4.339 | 3.059 | 3.099 | 32 |
| Source throughout | 3.155 | 3.244 | 3.174 | 6 |
| Both | 4.218 | 3.994 | 4.015 | 29 |
| Independent | 4.524 | 4.617 | 4.552 | 4 |
| Linked within one band | 3.129 | 3.129 | 3.129 | 0 |

**Where it fails.** When source alone remained predictive after separation, the blend lost 30 runs and tied one. When all three initial levels (0.810, 0.822, 0.834) fitted in one band, both models missed the ambiguity. [Independent equations](tests/StressPeakChecks.cs) reproduced 442 comparisons. The statistics last one session and cannot drive a response.

[Alex’s comparisons with unfamiliar features](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated the transfer check. [African grey stress research](https://pubmed.ncbi.nlm.nih.gov/27672512/) measured hormone metabolites in droppings. [Zebra finch work](https://pubmed.ncbi.nlm.nih.gov/26407661/) compared responses to calls from different males. The bands and stress equation are simulation choices. These forecasts cannot establish what a bird feels.

## Two reasons for the same rise

Two sounds can raise simulated stress by the same amount. Does it help to know which input was stronger, acoustic pattern or word novelty? Within each selected sensory channel, [the observer](src/StressSignal.cs) freezes two forecasts at reading 2 for the change from reading 4 to 5. Both use the starting level, auditory rise and remaining change from 1 to 2. Only the second distinguishes the two inputs. The [body equation](src/Life.cs) stays the same.

**Evidence.** Each confirmed five-reading episode retains 97% of earlier weight in its channel. Ties and zero rises do not advance this comparison. Each side needs at least six effective observations. If a linear combination of the controls fully identifies the source, the observer abstains. Nonlinear confounding remains possible. The blend learns from previous errors with a margin for noisy estimates. It keeps only session statistics and never directs an action.

**[Synthetic sequences](tests/StressSignalStudy.cs).** In 32 runs, starting levels shifted from 0.36 and 0.54 to 0.38 and 0.56 after 240 episodes. A final rise had probability 0.8 after a stronger word signal and 0.2 after a stronger pattern, or 0.5 throughout the independent condition. We kept learning for 120 more episodes, maintaining, reversing or dropping the association. The shuffle changes only the source within each phase, starting level and early peak. All five stress readings stay fixed. Mean squared errors below are in units of 10⁻⁸ over 3,840 forecasts per row. Wins count runs where the blend beat the body baseline.

| Association | Body | With source | Blend | Shuffled blend | Wins / 32 |
|---|---:|---:|---:|---:|---:|
| Stable | 4.250 | 2.850 | 2.935 | 4.261 | 32 |
| Reversed | 4.247 | 3.703 | 3.726 | 4.257 | 32 |
| Lost | 4.249 | 4.455 | 4.346 | 4.254 | 4 |
| Independent | 4.246 | 4.295 | 4.262 | 4.247 | 0 |

After reversal, the blend cost 1.671 extra units in the first 12 forecasts and saved 1.213 in the last 60. When the link vanished, it still cost 0.018 in the last 60. [Independent calculations](tests/StressSignalChecks.cs) checked 277 forecasts across two channels. All figures describe software.

**Scope.** [African grey research](https://pubmed.ncbi.nlm.nih.gov/27672512/) measured excreted corticosterone metabolites in relation to feather damage. [Zebra finch work](https://pubmed.ncbi.nlm.nih.gov/26407661/) compared responses to a mate’s and an unfamiliar male’s calls. [Alex’s unfamiliar comparisons](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated changing the test conditions. The time scale, source distinction and weights are modelling choices. The display cannot identify a speaker, measure hormones or establish a cause.

## When the middle pause matters

Suppose X follows a pause of 22–26 seconds, while Y follows 11–13 or 44–52 seconds. Knowing the pause tells you the word. The [earlier linear comparison](#a-word-or-a-pause) still found an estimable word contrast in all 5,120 test pairs. A line through the three groups misses the middle peak. The [new local comparison](src/SightNeighbours.cs) found **zero** opportunities to separate word and timing in those same pairs.

**What is learned.** For each visual detector, the observer compares speech intervals near the current one. It keeps separate totals after detections and misses. Each log interval contributes to the two neighbouring points on a grid spaced by a factor of 1.25, anchored to the first completed transition. Linear weights are normalized to unit length. The dot product gives equal intervals weight one and intervals a factor of 1.5625 or more apart weight zero. Evidence halves every 32 confirmed transitions. We remove the remaining linear timing trend within each local comparison. Both preceding outcomes must still allow a word comparison. This can miss structure finer than the grid.

**[Synthetic sequences](tests/SightNeighbourStudy.cs).** In 32 runs of 320 pairs, each familiar word acquired a different companion each time and changed position halfway through. A middle pause or X predicted an 80% chance of repeating the previous detection result, versus 20% for the alternative. In the joint condition we averaged the two probabilities. The table shows mean squared error over the last 160 forecasts per run. The new blend weights the old forecast and the local one using only past errors. Wins count runs in which that blend improved on the old forecast.

| What predicted repetition | Old blend | Nearby pauses | Nearby pauses with word | New blend | Wins |
|---|---:|---:|---:|---:|---:|
| Word and pause inseparable | 0.18067 | 0.18392 | 0.18392 | 0.18134 | 10/32 |
| After separation, pause | 0.25962 | 0.17889 | 0.17885 | 0.18198 | 32/32 |
| After separation, word | 0.17583 | 0.24364 | 0.21717 | 0.17859 | 0/32 |
| Pause throughout | 0.25634 | 0.17784 | 0.17781 | 0.17798 | 32/32 |
| Word throughout | 0.17682 | 0.24075 | 0.20201 | 0.17882 | 0/32 |
| Both throughout | 0.24309 | 0.24124 | 0.23542 | 0.23565 | 24/32 |
| Independent results | 0.25623 | 0.25635 | 0.25640 | 0.25628 | 8/32 |

**The tradeoff.** When only the word mattered, splitting by pause left less evidence per comparison. The old forecast won every run. The [panel](src/CareReading.cs) keeps both results. [Independent matrix checks](tests/SightNeighbourChecks.cs) reproduced 327 local contrasts. Only session statistics are added. The observer chooses no speech or action.

[Alex’s comparisons with unfamiliar pairs](https://pubmed.ncbi.nlm.nih.gov/16812572/) inspired the new companions. [Pigeon experiments](https://pubmed.ncbi.nlm.nih.gov/7175446/) varied time between trials and delay within trials. The pauses and weights here are simulation choices. Predicting a detector reading cannot establish comprehension.

## When the old pattern stops working

Should four surprising encounters outweigh a long history? In our [stress forecast](#the-same-rise-with-two-endings), a second, shorter memory helped when a relationship stayed reversed. When it reversed for only four encounters, the original estimate had lower mean error. Both memories remain available throughout.

**[How they compete](src/StressRetention.cs).** Three estimates predict the change from reading 4 to 5 at reading 2. They use the initial level, the previous blend with 97% retention, and a recent fit for the current channel. The recent fit retains 80% of prior evidence after each validated five-reading encounter on that channel and 97% after other complete encounters. Repeated frames add no evidence.

For each pair of squared errors *a*, *b*, the first estimate earns (*b* − *a*) / (*a* + *b*), or zero if the sum is at most 10⁻²⁸. Multiply each share by the exponential of its two scores summed and weighted by cue strength. Normalize, then move 3% toward equal shares. Without a matched comparison only that last step applies. The [panel](src/CareReading.cs) compares prior errors on the same examples and falls back to the original estimate when recent evidence is insufficient. [Independent calculations](tests/StressRetentionChecks.cs) rebuild the fit and shares from past data. Nothing feeds back to stress or action selection.

**[Synthetic comparison](tests/StressRetentionStudy.cs).** Two channels initially have opposite slopes, except in the independent condition. After 256 encounters we change starting levels and vary the relationship without telling the observer. Each row gives mean squared error in units of 10⁻⁸ across 32 new runs of 128 forecasts. The last column counts runs where adaptive weighting beat the long history.

| Relationship | Level | Long | Recent | Equal shares | Adaptive | Wins |
|---|---:|---:|---:|---:|---:|---:|
| Stable | 1.09533 | 0.01540 | 0.01919 | 0.13770 | 0.01800 | 0 |
| Lost | 0.02700 | 0.11247 | 0.09743 | 0.05456 | 0.05937 | 32 |
| Reversed | 1.09849 | 0.60737 | 0.33194 | 0.48417 | 0.29715 | 32 |
| Reversed for four encounters | 1.09200 | 0.16849 | 0.21472 | 0.27520 | 0.17480 | 9 |
| Lost for 48 encounters | 0.68428 | 0.22177 | 0.15394 | 0.22768 | 0.12908 | 32 |
| Independent throughout | 0.01453 | 0.01481 | 0.01919 | 0.01500 | 0.01593 | 0 |
| Lost in one channel | 0.57048 | 0.05928 | 0.05820 | 0.09680 | 0.04009 | 31 |
| Gradual reversal | 0.38895 | 0.16654 | 0.04742 | 0.11422 | 0.04710 | 32 |

The adaptive estimate still made more than twice the error of the level model when the link disappeared. In a separate reversal with unequal cue frequencies, variable strengths and noisier changes, recent evidence qualified for **362 of 1,010** rare encounters and **3,059 of 3,086** frequent ones. Including all 675 fallbacks, mean error fell from 0.29037 to 0.21799.

**Scope.** [Alex’s transfer of size relations](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivated changing starting levels. [Two other parrot species](https://pubmed.ncbi.nlm.nih.gov/29656091/) learned reversals in a color discrimination task. [Human reaching experiments](https://journals.plos.org/plosbiology/article?id=10.1371%2Fjournal.pbio.0040179) explored learning at different rates. Our time scales and weights are simulation choices. These studies supply no calibration for stress in African greys.

## The same rise with two endings

Two simulated stress traces begin at 0.5000, 0.5001, 0.5002. One ends at 0.5003, 0.5004. The other ends at 0.5009, 0.5008. Both [earlier deviation scores](#what-short-encounters-can-teach) are zero in each trace. Yet one final step rises and the other falls. Can the sensory channel help predict which happens?

**[A forecast at reading two](src/StressTrends.cs).** We use the change from reading 1 to 2 to predict the change from 4 to 5. No measurement occurs in both differences. On a flat trace, a disturbance confined to reading 2 would automatically give adjacent changes opposite signs. The two separate intervals avoid that artifact.

The baseline fits the last change to the starting level within each channel. After removing the linear contribution of that level from both changes, we estimate a slope across channels and a slope for this channel alone. At least two channels need independent variation in their first changes, weight of at least one and effective sample size of six or more. The blend learns nonnegative weights summing to one from earlier errors for the current channel. A small penalty on the two slope weights is proportional to the squared differences from the baseline. Each confirmed five-reading encounter retains 97% of previous weight. [Independent checks](tests/StressTrendChecks.cs) solve all three regressions again and test the blend against every feasible direction of improvement.

**[Synthetic comparison](tests/StressTrendStudy.cs).** All trajectories have zero deviation on both older scores. The first step is ±0.0001. The last includes a channel offset, a linear starting effect, noise and the relationship in the table. After 256 encounters, starting levels move from 0.42 and 0.58 to 0.32 and 0.68. Each row gives mean squared error in units of 10⁻⁸ over 32 × 128 new forecasts with learning continuing. The last column shuffles first changes within channel, starting level and phase, preserving late outcomes.

| Relationship | Level | Shared slope | Channel slope | Blend | Shuffled blend |
|---|---:|---:|---:|---:|---:|
| Both slopes +1 | 1.09389 | 0.01457 | 0.01480 | 0.01503 | 1.11379 |
| Slopes +1 and −1 | 1.09732 | 1.12797 | 0.01480 | 0.01516 | 1.11337 |
| Opposite slopes switch signs | 1.09908 | 1.12555 | 0.65412 | 0.60967 | 1.11385 |
| Opposite slopes vanish | 0.02688 | 0.02944 | 0.17471 | 0.11211 | 0.02930 |
| Both slopes zero | 0.01434 | 0.01457 | 0.01480 | 0.01456 | 0.01456 |

With opposite slopes the blend beat the shared slope in all 32 runs. A stable shared slope was better when both channels behaved alike. After reversal the blend initially increased error against the baseline. After the link disappeared, its mean error remained over four times the baseline across the new encounters. The [panel](src/CareReading.cs) shows both measured changes and, once supported, the earlier prediction and historical errors. Only complete, validated encounters train this session model. It has no output to mood, care or decisions.

**Scope.** [Alex’s transfer of size relations](https://pubmed.ncbi.nlm.nih.gov/1935007/) inspired the change of starting levels. [African grey research](https://pubmed.ncbi.nlm.nih.gov/27672512/) measured corticosterone metabolites in droppings. [A study of European starlings](https://www.sciencedirect.com/science/article/abs/pii/S0031938416301500) found no correlation between the measured behavioral and heart rate responses to novelty. Our five simulation steps and sensory slopes are modeling choices. They cannot establish a hormone level or a felt emotion.

## A word or a pause

Suppose X always follows a short pause and Y a long one. The visual detector tends to repeat its last result after X and switch after Y. Both words have followed both detections and misses. All four cells in the [earlier comparison](#when-a-familiar-word-predicts-a-change) are full. What happens when X follows a long pause for the first time?

**The comparison.** The [observer](src/SightIntervals.cs) measures the time between eligible speech captures. It learns a linear trend in log time separately after a detection and a miss. For each group it removes this trend from both the detector outcome and the indicator for the current word. If either group has no word variation left, the extra interaction cannot be estimated. The [panel](src/CareReading.cs) counts windows with an estimable contrast separately. This check can miss nonlinear confounding.

The [forecasts](src/SightContinuity.cs) start from the same context and detector history. The old model adds the interaction of word and previous result. The time model adds the interval correction instead. The next column adds the remaining interaction to the time model. The blend weights the old and this last forecast by past performance. Its log odds for the latter are twice the discounted sum of old minus new squared errors. Evidence halves every 32 completed transitions. Forecasts precede scoring and keep learning in the second half.

**[Synthetic sequences](tests/SightIntervalStudy.cs).** In every pair X or Y has a new companion. After 160 pairs the familiar word moves from first to second position for 160 more. The first three rows start with X after 12 seconds and Y after 48. In rows two and three, timing then varies independently of the word. In the remaining rows they vary independently throughout. The chance of repeating a result is 80% for X or a short gap and 20% for Y or a long gap, according to which cue applies. The joint condition averages the two chances. Each row gives the mean squared error for 5,120 second-half forecasts across 32 runs. Lower is better.

| Pattern | Old | Time | Time plus interaction | Blend |
|---|---:|---:|---:|---:|
| Always paired | 0.18501 | 0.18510 | 0.18510 | 0.18482 |
| Split, time predicts | 0.25943 | 0.17787 | 0.17794 | 0.18040 |
| Split, word predicts | 0.18501 | 0.24896 | 0.19969 | 0.18769 |
| Time throughout | 0.25599 | 0.17624 | 0.17632 | 0.17650 |
| Word throughout | 0.18501 | 0.24457 | 0.18599 | 0.18527 |
| Both throughout | 0.24553 | 0.24400 | 0.23369 | 0.23568 |
| Independent outcomes | 0.25607 | 0.25610 | 0.25613 | 0.25608 |

With perfect pairing the observer found **0 of 5,120** independent word contrasts. After the split the blend beat the old model in all 32 runs when timing predicted repetition and in none when the word did. In that second case the excess error fell from 0.01714 over the first 16 pairs to 0.00053 over the last 80. After shuffling words within position, interval and current outcome, the extra interaction changed mean error by less than 0.0003 in every row. [Independent matrix fits](tests/SightIntervalChecks.cs) check the online calculation. The added estimates stay in the session and never select an action.

**Evidence limits.** [Pepperberg (1988)](https://pubmed.ncbi.nlm.nih.gov/16812572/) tested Alex’s same and different judgments with new object pairs. We borrow the idea of varying the pairing. In [pigeons](https://pubmed.ncbi.nlm.nih.gov/6842137/), longer intervals improved accuracy while the association between successive choices showed no detectable dependence on interval length. Our timings, probabilities and weights are engineering choices. Predicting a detector reading cannot establish word comprehension.

## What short encounters can teach

Imagine stress readings of 0.50, 0.56, 0.50, 0.44 and 0.50. The [five-reading score](#what-happened-between-two-equal-stress-readings) is zero. The first three readings show a rise of 0.06 above the mean of their endpoints. We can also observe that rise when the encounter ends after the third reading.

**[Two independent forecasts](src/StressCourse.cs).** At the first body sample the observer freezes both estimates. Each uses the same regression and error history method described below, with its own statistics. A validated encounter with three or four samples updates only the short estimate. Five samples update each estimate once. A missing tick invalidates the interval. The [panel](src/CareReading.cs) waits for confirmation and dates each result to the last sample it used. It never joins readings from different encounters. Only these two fits use cue strength frozen at selection instead of discounting it further for time spent waiting for the outcome. Neither feeds back into the bird’s decisions.

**How a pattern appears or disappears.** In the [synthetic comparison](tests/EarlyCourseStudy.cs), one cue typically went with a positive deviation and the other with a negative one. Agreement was 80% in the stable and hidden rows and 50% in the other two. In the hidden row, the probability of continuing was 20% after agreement and 80% after disagreement, leaving a 50% agreement rate in the long subset in expectation. In the spurious row those continuation probabilities were 90% and 10%. The expected agreement among long encounters was then 90%, although the cue was no better than chance overall. In the other rows continuation was independent.

**Mean squared error on the same three readings.** Each row covers 32 new synthetic runs of 256 initial encounters followed by 128 at new starting values, giving 4,096 forecasts scored before learning each outcome. The starting levels changed from 0.42 and 0.58 to 0.33 and 0.67. Long encounters had an equal and opposite fourth deviation, so every five-reading score was zero.

| Pattern | Start alone | All triples | Long only | Shuffled | Duration weight |
| --- | ---: | ---: | ---: | ---: | ---: |
| Stable | 0.001682 | 0.001127 | 0.001129 | 0.001143 | 0.001154 |
| Hidden | 0.001682 | 0.001127 | 0.001713 | 0.001155 | 0.001084 |
| Spurious | 0.001691 | 0.001706 | 0.002415 | 0.001718 | 0.001853 |
| Independent | 0.001691 | 0.001706 | 0.001732 | 0.001739 | 0.001724 |

Long only learned the early deviation solely from encounters that later reached five samples. Shuffling eligibility retained the same number per phase. Duration weight used every triple but multiplied 0.8 by exp(−duration / 30), with durations of 3 or 35 simulated seconds. It had the lowest average error in the hidden row. All triples beat long only in 32 of 32 runs in both selection cases, while the starting level alone did slightly better when the cue was unrelated. Encounters shorter than three readings remain unmeasured.

[Alex’s transfer to new examples](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivated changing starting levels. [A study of African greys](https://pmc.ncbi.nlm.nih.gov/articles/PMC5028759/) measured corticosterone metabolites in droppings. [Research on selective dropout](https://pmc.ncbi.nlm.nih.gov/articles/PMC6114233/) concerns a statistical problem in another setting. Our short windows and stress scores are simulation choices. They provide no hormonal or emotional diagnosis.

## What happened between two equal stress readings

A sequence of 0.40, 0.46, 0.46, 0.46, 0.40 ends where it started. The [new observer](src/StressCourse.cs) still records a deviation of +0.06. It subtracts the mean of the two ends from the mean of the three middle readings. A straight trend scores zero. Different paths can give the same score.

**When learning happens.** After a sensory cue qualifies and Jako selects an action, the first of five successive [body steps](src/Life.cs) fixes the forecast. We use the raw simulation stress variable. A step lasts one simulated second. Only a [validated outcome](src/ReliefHistory.cs) with all five readings updates the fit. This excludes short episodes and can bias which cues are represented. The [panel](src/CareReading.cs) dates the measurement to step five and compares earlier prediction errors. The fit lasts one session and has no path back into stress, mood or action selection.

**What the cue adds.** The baseline fits a line to the first reading. A second fit adds an indicator for the current cue, with a penalty of one on its squared coefficient. If starting level already explains the indicator exactly, we withhold the comparison. Both groups need weight of at least one and effective sample size of at least six. Once the same support thresholds are met for past forecasts, their errors set a mixing weight between zero and one. The panel reports root mean squared errors for this cue. Each eligible completion retains 97% of earlier weight. Additional camera frames add no observations.

**[Transfer to new starting levels](tests/StressCourseChecks.cs).** In 32 fresh synthetic runs per row we trained on levels 0.41 and 0.59, then switched to 0.32 and 0.68. Given the cue, the chance of starting above 0.5 was either 75% or 25%. Both ends were always identical. The three middle values shared a linear start effect, noise and, depending on the row, an offset of ±0.04. Each row gives mean squared error for 4,096 forecasts after the switch, with learning continuing.

| Pattern | Start alone | Learned blend | Runs with lower error |
| --- | ---: | ---: | ---: |
| Stable cue effect | 0.001269 | 0.000091 | 32/32 |
| Cue effect reverses | 0.001448 | 0.000927 | 32/32 |
| Cue effect disappears | 0.000139 | 0.000196 | 3/32 |
| Starting level only | 0.000049 | 0.000049 | 6/32 |
| Independent offset | 0.001721 | 0.001736 | 4/32 |

The reversal hurt at first. The blended error exceeded the baseline by 0.001289 over the first eight new episodes and fell below it by 0.001072 over the last 64. When the relationship disappeared, the old cue still hurt on average. Replays at 4 and 40 Hz, including duplicate readings, gave the same predictions and identical serialized sensory memory.

**Evidence.** [Alex’s relative-size comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivated testing a relation on new examples. A [study in African greys](https://pmc.ncbi.nlm.nih.gov/articles/PMC5028759/) examined feather damage and corticosterone metabolite excretion. A [zebra finch study](https://pmc.ncbi.nlm.nih.gov/articles/PMC11193425/) followed metabolite changes over hours. Neither calibrates this five-step score. It cannot establish a hormone level, a felt emotion or the cause of the change.

## When a familiar word predicts a change

Could a familiar sound help predict **whether the last visual result will repeat**, even if it says little about what will be visible? We gave the model synthetic decoded tokens and a single detector. X usually accompanied a repeat, Y a switch. After training we moved the familiar token from the first to the second position. Each companion was new.

**[What the observer learns](src/SightContinuity.cs).** In eligible [word pairs](src/SoloVision.cs), the observer groups earlier transitions by familiar word (this one or others) and previous detector result (hit or miss). The previous result comes from the preceding eligible pair for that detector, even if the word was different. Both positions contribute. The four groups let us distinguish a joint pattern from separate effects of the word and the previous result. A hit means that the detector reported its class. A miss requires usable evidence.

Within each word group we subtract the hit rate following a miss from the hit rate following a hit. Let *D* be the difference between these two contrasts, current word first. Let *S* be the sum of the four inverse group weights and *n* the weight of the group matching the current input. The correction *d* is *D* / [*nS*(1 + *S*)] after a hit and its negative after a miss. It is withheld when any group weighs less than 10⁻⁸. A [separate calculation](tests/SightBindingChecks.cs) recovers it by subtracting an additive regression from a regression with a unit penalty on the interaction coefficient.

The baseline already uses word context and visual sequence. A detector learns how much correction to add from earlier errors. Its gain is the weighted sum of *d* times the baseline residual divided by one plus the weighted sum of *d*². Gain and probability stay within [0, 1]. Evidence halves in 32 completed transitions. Forecasts freeze at decoding. Pending or unclear results interrupt the sequence. Changing camera series starts a new fit. The [panel](src/CareReading.cs) counts each speech window once and shows both errors over the same windows. This addition keeps only session statistics and cannot trigger a reaction.

**[Transfer check](tests/SightBindingChecks.cs).** After eight exploratory runs, we used 32 new seeds and 320 pairs per run. Each row gives mean squared error over the 5,120 predictions in the second position, with learning continuing. The last column gives the change from adding the interaction after shuffling the word labels within each position and outcome. This preserves the entire detector sequence and the hit counts for each word. Negative changes indicate lower error.

| Synthetic pattern | Baseline | With interaction | Runs with lower error | Change after shuffling |
|---|---:|---:|---:|---:|
| X repeats, Y switches | 0.246098 | 0.185185 | 32/32 | −0.000010 |
| Relationship reverses | 0.244268 | 0.224389 | 32/32 | +0.000100 |
| Relationship gives way to word alone | 0.168303 | 0.171833 | 1/32 | +0.000021 |
| Word alone | 0.165073 | 0.165070 | 6/32 | −0.000026 |
| Previous result alone | 0.179929 | 0.179995 | 2/32 | +0.000022 |
| Separate additive effects | 0.220234 | 0.220305 | 2/32 | +0.000084 |
| Independent | 0.255976 | 0.256039 | 6/32 | +0.000016 |

The repeat or switch rule held with probability 0.8. For the word alone, the hit probability was 0.8 with X and 0.2 with Y. With the previous result alone, it repeated with probability 0.8. The independent case used 0.5. The additive case started at 0.2 and added 0.3 each for X and a previous hit. With the relation preserved, error fell by 0.054731 on average on the very first pair in the new position. **After reversal, the history hurt at first.** Error rose by 0.069339 over the first 16 pairs and fell by 0.046362 over the last 80, relative to baseline.

[Alex’s comparisons with unfamiliar objects](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated the transfer question. [Crow recordings](https://pubmed.ncbi.nlm.nih.gov/27864088/) address audiovisual associations in another species. The rule, decay and penalty here are engineering choices. Predicting a detector bit does not establish that Jako understands a word or the concepts of same and different.

## When relief and strain cancel

Fatigue falls from 0.8 to 0.2 while the stress channel rises from 0.2 to 0.8. Each squared reading changes by 0.6. Net relief is zero, just as if both had stayed still. The [new observer](src/OpposedLoad.cs) measures the part that cancels, 0.6 in this example. The [panel](src/CareReading.cs) also names the largest rise and fall when each has a unique leader at display precision.

**What can cancel?** We use the six [drive levels](src/Brain.cs) that already enter the relief signal. The stress channel includes feather sensation. Add the decreases in squared levels and separately add the increases. The smaller total is the offset. To find its upper bound from the starting state, assign the largest *k* squared levels to the falling group. This maximizes both the room to fall and the remaining group’s room to rise. Take the best split over *k* from 1 to 5. Searching all 64 assignments gave the same maximum for each of [729 starting states](tests/OpposedLoadChecks.cs).

**Learning from earlier errors.** At selection, the [sensory trace](src/SensoryCircuit.cs) freezes two forecasts. One uses the earlier mean offset capped at the current maximum. The other multiplies that maximum by a fraction fitted by least squares through the origin. Past errors determine the blend. The same blend is applied to the history of the current cue. A second learned weight controls how far the baseline moves toward that cue estimate. Both weights use the weighted sum of forecast differences times prior residuals divided by the weighted sum of squared differences plus 0.0001 times total weight, bounded to [0, 1]. The initial version retained 97% of previous weight per informative outcome. [Fractional weights](#when-the-same-cue-returns) now control how fast evidence fades. Only session statistics survive an episode.

**[Equal net load](tests/OpposedLoadChecks.cs).** In 32 synthetic sequences of 256 episodes per row, the squared levels sum to three at both endpoints. At episode 129 the three falling drives exchange roles with the other three. We report mean squared error over episodes 129–256 in each run, 4,096 predictions per row, while learning continues. Values below 0.0000005 round to zero.

| What determines the offset? | Mean | Mean by cue | Fixed fraction fit | Learned baseline | With cue |
|---|---:|---:|---:|---:|---:|
| Always 35% of capacity | 0.035002 | 0.000972 | 0.000000 | 0.000000 | 0.000000 |
| Same fraction, swapped capacities | 0.035134 | 0.019065 | 0.000000 | 0.000000 | 0.000000 |
| Always 0.6 | 0.000000 | 0.000000 | 0.020775 | 0.000000 | 0.000000 |
| 15% or 55% by cue | 0.214847 | 0.025665 | 0.196964 | 0.198212 | 0.002127 |
| Cue relation reverses | 0.217044 | 0.128704 | 0.197102 | 0.198920 | 0.101915 |
| Independent random fraction | 0.085544 | 0.086854 | 0.066897 | 0.067537 | 0.068248 |

In the first row the cue identified the range of starting capacities. That alone helped a cue-specific mean. A single proportion explained the result even when the ranges switched. With independent fractions, adding the cue made the average error worse. When the cue relationship reversed, the added error averaged +0.365306 over the first eight new episodes and −0.191942 over the last 64.

[Alex’s size comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivated testing a relation on new examples. [Zebra finch recordings](https://pmc.ncbi.nlm.nih.gov/articles/PMC5464363/) show performance error signals during singing. Neither study measures this offset or supplies the parameters. The observer sees two endpoints. It cannot infer the path between them or establish a felt emotion. Replays at 4 and 40 Hz, including duplicate reports, left saved sensory and affective memory and the selected action unchanged.

## When the last sighting predicts the next

If a detector usually repeats its last result, how much of a successful forecast belongs to the spoken word? [Alex’s comparisons of relative size](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivate changing examples while keeping a relation intact. In a separate [pigeon experiment](https://pmc.ncbi.nlm.nih.gov/articles/PMC11450055/), the last stimulus alone often guided choices in a sequence task. These are different species and tasks. Here we predict one binary detector result.

**[What the observer learns](src/SightContinuity.cs).** In a pair with a familiar word and a new companion, the [word model](src/SoloVision.cs) uses the history available for that position. For each eligible detector, a second estimate ignores word identity and position. It compares the overall detection rate with the rate following a result of the same kind as the preceding observation (detection or miss). Both use the same transitions between eligible pairs. Each rate is (weighted hits + 0.5) / (weight + 1). The difference *d* stays zero until both starting states have been observed.

For an earlier context prediction *p* and outcome *y*, the learned weight is the discounted sum of *d* × (*y* − *p*) divided by one plus the discounted sum of *d*². The new estimate adds the weighted difference to the context forecast. We bound the weight and forecast to [0, 1]. Counts and sums halve in 32 completed transitions. All settings are model assumptions.

**[Synthetic comparison](tests/SightContinuityChecks.cs).** Each row scores encounters 161–320 in 32 runs with fresh seeds, after an exploratory comparison at 90% reliability. Each pair contains X or Y in either position beside a new companion. At 80% reliability the result repeats, alternates or follows the word cue (X first or Y second predicts a detection). Independent results have even odds. With both cues, we average the repeat and word probabilities. The last two rows switch rules halfway. Entries are mean squared errors over 5,120 predictions.

| Pattern | Word context | Rate | Previous result | Combined | Wins over context / 32 |
|---|---:|---:|---:|---:|---:|
| Repeat | 0.239825 | 0.245309 | 0.160254 | 0.173726 | 32 |
| Alternate | 0.253551 | 0.254697 | 0.159646 | 0.166323 | 32 |
| Word and position | 0.160772 | 0.252137 | 0.254879 | 0.160791 | 2 |
| Independent | 0.253710 | 0.253469 | 0.256212 | 0.253904 | 1 |
| Both cues | 0.234783 | 0.251297 | 0.231437 | 0.221470 | 32 |
| Repeat → word | 0.191217 | 0.253078 | 0.267354 | 0.196119 | 3 |
| Word → repeat | 0.248376 | 0.244402 | 0.174341 | 0.202502 | 32 |

**Order control.** We shuffled results separately within each word, position and half, preserving the spoken sequence and detection counts. With both cues the combined advantage over context fell from 0.013313 to 0.000119. When repetition gave way to the word cue, the old pattern initially hurt. The added error averaged 0.031688 over the first 16 encounters after the switch and 0.000179 over the last 80.

The [panel](src/CareReading.cs) weights each speech window equally. Predictions freeze before the outcome. A pending or unclear predecessor breaks the chain for that detector. Late responses can score their own prediction but cannot replace a newer result. Camera changes reset this observer. It saves no recordings or learned weights and has no path to speech or movement. These comparisons cannot establish comprehension.

## When two changes share a measurement

The load falls from 0.8 to 0.2 and then rises to 0.6. Does relief tend to precede discomfort? The middle measurement alone can create that impression. It enters the first difference with a minus sign and the next with a plus sign. Even for independent levels with the same variance, the correlation between adjacent raw differences is −0.5.

**What the observer learns.** After a choice, the [sensory trace](src/SensoryCircuit.cs) receives the six initial drive levels already used by the [body calculation](src/Brain.cs). Their squared sum is the starting load. The target is the signed drop in load, bounded by the same hyperbolic tangent used in affective memory. Positive values indicate relief in the model. The previous completed result must predate the current cue, even if the cue took time to confirm.

For each cue, [five predictions](src/ReliefHistory.cs) share the same episodes. The first uses the mean. Three linear fits use the previous result, starting load or both. The fifth learns how far to move from the start-only forecast toward the joint forecast. For each earlier prediction let *d* be the joint forecast minus the start forecast and *e* the outcome minus the start forecast. The fraction is the weighted mean of *d × e* divided by (the weighted mean of *d²* + 0.0001), clipped to [0, 1]. Each update uses the episode’s sensory weight and retains 97% of earlier weights. Slopes also use a 0.0001 penalty.

**[Synthetic comparison](tests/ReliefHistoryChecks.cs).** In each of 32 runs per row we scored the last 128 of 256 changes as they arrived. Loads followed 0.5 + 0.3 cos(θ). The angle was drawn independently or advanced by a fixed step between 0.45 and 1.35 radians per run. In the last row it became random halfway through. The five errors are mean squared errors over 4,096 predictions. The last column gives the mean learned fraction.

| Load sequence | Mean | Previous | Start | Both | Learned | Fraction |
|---|---:|---:|---:|---:|---:|---:|
| Separate random endpoints | 0.083181 | 0.084322 | 0.040520 | 0.041118 | 0.040788 | 0.162 |
| Random levels, shared endpoint | 0.082673 | 0.061642 | 0.040823 | 0.041393 | 0.041087 | 0.151 |
| Smooth oscillation | 0.035448 | 0.025812 | 0.026964 | 0.000009 | 0.000009 | 1.000 |
| Oscillation, then random levels | 0.083027 | 0.069805 | 0.043551 | 0.049154 | 0.047099 | 0.418 |

With shared random endpoints, the previous result beat the mean in all 32 runs. Adding it to the starting load helped in only three. The learned fraction reduced the average penalty but still lost to the starting load alone. Once the smooth pattern broke, the adaptive forecast beat the joint forecast in all 32 runs and beat the start forecast in only one.

The [panel](src/CareReading.cs) shows the latest adaptive prediction, measurement and absolute error for up to five seconds. Typical errors are weighted root mean squares from **earlier** forecasts. The fit and the error history each need an effective sample size of six and weight of at least one. Missing outcomes break the sequence. Clearing the sensory trace removes the fits. Replays at 4 Hz and 40 Hz with duplicate reports preserved the saved sensory circuit. The observer never sets mood or selects an action.

**Scope.** [Recordings in zebra finches](https://pmc.ncbi.nlm.nih.gov/articles/PMC5464363/) show performance error signals sensitive to the probability of distorted song feedback. [Alex’s comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/) concerned relative size in new situations. These studies motivate questions about expectation and transfer. They supply no measurements of relief in African greys. All settings here are numerical assumptions.

## What carries over to another word

Suppose a visual detector stops following the familiar pattern for word X. Should its next result for word Y also be harder to predict? The [earlier comparison](#when-a-familiar-clue-fades) considered each word and position separately.

The [new observer](src/SightBackground.cs) compares the original word forecast with seven fixed detection rates from 1/8 through 7/8. All eligible words for one detector contribute to the **shared** estimate. A second estimate learns how much to use that information **for each word and position**. Both predictions are [fixed before the visual outcome](src/SoloVision.cs). The [panel](src/CareReading.cs) reports mean squared errors. Neither estimate selects speech or movement.

**[Transfer check](tests/SightBackgroundChecks.cs).** In 48 synthetic runs, X and Y each appeared in both positions, always beside a new companion. Initially, the detector usually gave the opposite of its result two encounters earlier for that word and position, with 5% exceptions. Only X appeared at encounters 161–224, with independent detections at 25%. Then only Y returned. We scored all 96 returns per run. Lower error is better.

| What happened with Y? | Original | Same filter kept separate | Shared | Half original and half shared | Learned weight |
|---|---:|---:|---:|---:|---:|
| 25%, like X | 0.226888 | 0.225633 | 0.200702 | 0.209969 | 0.206943 |
| Original pattern | 0.058280 | 0.058818 | 0.061008 | 0.059260 | 0.059263 |
| 75% | 0.228434 | 0.226989 | 0.219733 | 0.222620 | 0.222496 |

The forecasts for Y’s first return were identical across the three possible futures in every run. When Y also changed to 25%, sharing reduced error over the first eight returns from 0.327399 to 0.229928. When Y kept its original pattern, sharing raised error from 0.067818 to 0.092475. Learning a local weight reduced the latter error to 0.075808. **Transfer still had a cost.**

In 48 further runs we varied the starting patterns, the new detection rate of 25% or 75% and the absence of Y over 24, 40 or 80 encounters. With a common new rate, sharing beat the original in all 48. When Y stayed unchanged, sharing did worse in 47. In the first experiment, when both patterns stayed stable throughout, sharing raised error in all 48 runs.

**Timing control.** With both words present throughout and a change to 25% at encounter 161, the shared estimate scored 0.210192 over the final 160 encounters. Retrospectively applying its average weights across those same encounters scored 0.196090. That control uses future information. The results support pooling in some settings. They leave the timing of the adjustment open.

**Model choices.** Each clear outcome weights candidates by the probability they gave it. The shared estimate starts with the word forecast alone. After each update 1/64 of the weight returns to a prior assigning 7/8 to the word forecast, 1/16 to equal odds and 1/96 to each other rate. The local comparison starts evenly and uses the same renewal fraction. These are engineering choices. The new weights stay in memory for one camera series. Uncertain detections contribute no evidence. Late results can score a frozen prediction without overwriting newer weights.

[Alex’s transfer to new examples](https://pubmed.ncbi.nlm.nih.gov/1935007/) and [selection by combined attributes](https://pubmed.ncbi.nlm.nih.gov/1395498/) motivated testing what information survives a change of context. This calculation predicts a simulated detector. It cannot establish that Jako understands a word.

## A pause can change what the past predicts

In a synthetic example, stress and fatigue moved together after a sound and in opposite directions after a face appeared. The cue predicted every outcome. So did a second rule. After a short pause the previous relation held, after a long pause it flipped. Checking the pause and the previous relation separately missed this explanation.

For each of 21 pairs of body measurements, the [observer](src/BodyOrder.cs) now also learns how often they change in the same direction, change in opposite directions or leave at least one reading unchanged given the previous relation and the length of the pause. The clock runs from the preceding completed measurement to cue onset. An unfamiliar duration can draw on nearby durations. A familiar duration with an unfamiliar predecessor gives no comparison. The panel says when evidence is missing.

The observer compares forecasts made before the outcome, using the same evidence weight for both. In addition to lower squared error, the cue needs recent successes where it alone gave the observed direction more than half the probability. A win contributes +1, a loss −1 and a tie zero. Each comparable outcome halves earlier contributions. A sum above 1/256 passes this last check. Both numbers are simulation settings.

[Sixteen runs per condition](tests/BodyJointChecks.cs) used 160 initial episodes and 160 further episodes scored as they arrived. Each entry counts **correct forecasts / displayed forecasts** in those 2,560 later episodes. A zero denominator means the panel withheld every attribution.

| What predicted the relation? | Previous checks | Including joint forecast error | Also requiring distinct wins |
|---|---|---|---|
| Both explanations throughout | 2560/2560 | 0/0 | 0/0 |
| Only the cue after timing varied independently | 2560/2560 | 2382/2382 | 2364/2364 |
| Only the previous relation and pause together | 52/101 | 0/0 | 0/0 |
| Neither explanation after the change | 57/108 | 6/12 | 6/12 |
| The cue predicted the opposite relation | 1562/1594 | 1501/1501 | 1490/1490 |
| Timing and history became equally predictive later | 2560/2560 | 2560/2560 | 494/494 |

In the last condition the cue retained a confidence advantage. The final check still allowed 289 reports in the first 320 opportunities and none in the last 320. In the independent cue condition the cost was 196 correct reports withheld. [Replaying the same episodes](tests/BodyIntervalChecks.cs) at 4 and 40 Hz, with four reads per instant at 40 Hz, preserved the comparison.

[Alex’s transfer to new size comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivated changing the examples. In a separate [pigeon experiment](https://pmc.ncbi.nlm.nih.gov/articles/PMC1790872/), the correct choice depended on both sample and delay. Neither study measures this simulated stress–fatigue relationship. The observer changes what the panel can report. It cannot establish an emotional cause or alter a decision.

## When a familiar clue fades

The [reversal study](#when-the-pattern-reverses) left a problem. When a familiar word stopped predicting what a visual detector would report, the reversal estimate did worse than the earlier rate estimate in 45 of 48 runs. Could the observer notice its own errors in time?

The [new comparison](src/SightPolarity.cs) tracks how much squared error the original reversal estimate saves over always predicting 50%. For each word, position and detector, it keeps two weighted averages with half-lives of 4 and 64 hearings. If the slower average is positive and the recent advantage falls below half of it, a separate estimate moves toward 50%. It never switches sides. The adjustment fades across gaps. Only the original forecast earns evidence, so the adjustment cannot reward itself.

Both estimates are [frozen before detection](src/SightTriples.cs). Older saves start with no reconstructed scores. The [panel](src/CareReading.cs) compares errors. Neither estimate selects actions or speech.

**[Synthetic comparison](tests/SightPolarityChecks.cs).** The first eleven rows reuse the earlier design. Each row scores encounters 161–320 in 48 runs, with a new companion word each time. The last four rows share fresh random seeds. In the first three of those rows the pattern gives way to independent outcomes at encounter 161, with a hit rate of 50%, 50% or 25%. In the last row the signal goes random only during encounters 81–160. Lower mean squared error is better. The final column counts runs with lower or higher adjusted error than the reversal estimate. Ties are omitted.

| Detection pattern | Eligible / clear | Rate mix | Reversal | Adjusted | Uniform¹ | Lower / higher |
|---|---:|---:|---:|---:|---:|---:|
| Stable | 7680/7680 | 0.070078 | 0.059244 | 0.061274 | 0.060375 | 0/48 |
| One reversal | 7680/7680 | 0.114178 | 0.106903 | 0.108393 | 0.108619 | 0/48 |
| Reversals every 40 | 7680/7680 | 0.223429 | 0.182023 | 0.182525 | 0.182207 | 2/46 |
| Irregular reversals | 7680/7680 | 0.215487 | 0.181123 | 0.181667 | 0.181334 | 1/47 |
| 16 starting rules | 7680/7680 | 0.201045 | 0.181010 | 0.181590 | 0.181169 | 2/46 |
| Unrelated rules | 7680/7680 | 0.163032 | 0.162680 | 0.163111 | 0.163204 | 11/37 |
| Signal lost | 7680/7680 | 0.262841 | 0.264230 | 0.263336 | 0.262035 | 44/4 |
| Independent 25% | 7680/7680 | 0.200198 | 0.199807 | 0.200113 | 0.199769 | 14/34 |
| Independent 50% | 7680/7680 | 0.256188 | 0.254518 | 0.254517 | 0.254517 | 17/3 |
| Reversals, 20% missing | 3864/6097 | 0.233639 | 0.226357 | 0.226352 | 0.226357 | 17/31 |
| Reversals, 50% missing | 968/3822 | 0.246744 | 0.246751 | 0.246638 | 0.246680 | 23/16 |
| Loss, fresh runs | 7680/7680 | 0.261389 | 0.262775 | 0.262014 | 0.260745 | 41/7 |
| Loss, 20% missing | 3826/6073 | 0.258184 | 0.260112 | 0.259914 | 0.259243 | 32/16 |
| Loss to 25% | 7680/7680 | 0.224213 | 0.229436 | 0.229689 | 0.228785 | 24/24 |
| Signal restored | 7680/7680 | 0.124255 | 0.122473 | 0.122700 | 0.122812 | 4/44 |

¹ After each run we spread its total adjustment evenly over the scored encounters. This comparison uses future information. It is only a check on timing.

**What held up?** After signal loss the adjusted estimate improved on the reversal estimate in 41 of 48 fresh runs. The rate estimate and the uniform comparison both had lower average error still. With a stable signal the adjustment increased error in all 48 runs. We have evidence that less confidence sometimes helps. We have yet to show that the observer picks the right moments.

**Model choices.** For a positive long average *b*, recent average *r* and hearing gap *g*, the fraction moved toward 50% is *2^(−g/4) × 4b × clamp(8 × (b/2 − r), 0, 1)*. We chose the time scales and gain in pilot runs. The scores describe a simulated detector. They cannot establish word comprehension, emotion or biological equivalence.

## When the pattern reverses

A familiar word appears beside a new one. The visual detector was silent twice. Last time that happened it fired next. If the pattern has reversed elsewhere, can the observer use that evidence before it sees the answer here?

[Alex transferred a relative size comparison to new examples.](https://pubmed.ncbi.nlm.nih.gov/1935007/) In a separate study, [kea faced reversals at different points in a session](https://link.springer.com/article/10.1007/s10071-021-01524-1). We borrowed two questions about generalization and change. The [simulation](tests/SightPolarityChecks.cs) predicts a detector response. It gives no measure of word comprehension in an African grey.

**How it works.** Two prior detections give four possible histories. There are 16 ways to assign a yes or no prediction to all four. The [new observer](src/SightPolarity.cs) keeps two copies of each. In one, support can move directly to the opposite answers for all four histories. In the other, it stays with the same answers. A result can weaken a pattern without favoring its opposite. Equal odds, twelve constant rates and the [earlier forecast](#how-much-does-order-tell-us) compete for weight too.

The observer receives no change signal. Each prediction is frozen before the visual result. Hearing the familiar word advances the clock. Extra camera frames add no trials. Missing results interrupt the history. Older saves start the new comparison without retrospective scores. The [panel](src/CareReading.cs) shows errors separately. These predictions have no role in speech or action selection.

**New companions.** Each row uses 48 runs with two familiar words in both positions, a fresh companion on every encounter and random seeds separate from development. We scored encounters 161–320 while learning continued. The starting rule usually predicts the opposite of the older result, with 5% noise. Irregular changes occur after 16–64 encounters. The two controls keep the transferable weight in place or share it among the 15 other mappings. Lower mean squared error is better. The last column compares the reversal model with the earlier forecast across runs.

| Detection pattern | Eligible / clear | Earlier | Stay | Redistribute | Reverse | Lower / higher |
|---|---:|---:|---:|---:|---:|---:|
| Stable | 7680/7680 | 0.070078 | 0.057684 | 0.059298 | 0.059244 | 48/0 |
| Reverses once | 7680/7680 | 0.114178 | 0.119825 | 0.111580 | 0.106903 | 48/0 |
| Reverses every 40 | 7680/7680 | 0.223429 | 0.224473 | 0.219533 | 0.182023 | 48/0 |
| Irregular reversals | 7680/7680 | 0.215487 | 0.217235 | 0.212484 | 0.181123 | 48/0 |
| All 16 starting rules, irregular reversals | 7680/7680 | 0.201045 | 0.200633 | 0.199119 | 0.181010 | 48/0 |
| New random rule each change | 7680/7680 | 0.163032 | 0.164519 | 0.157304 | 0.162680 | 25/23 |
| Becomes random at 161 | 7680/7680 | 0.262841 | 0.264359 | 0.264353 | 0.264230 | 3/45 |
| Independent 25% | 7680/7680 | 0.200198 | 0.199793 | 0.199801 | 0.199807 | 38/10 |
| Independent 50% | 7680/7680 | 0.256188 | 0.254539 | 0.254527 | 0.254518 | 46/2 |
| Every 40, 20% missing | 3864/6097 | 0.233639 | 0.235143 | 0.234539 | 0.226357 | 40/8 |
| Every 40, 50% missing | 968/3822 | 0.246744 | 0.247136 | 0.247014 | 0.246751 | 23/25 |

**What transferred?** Consider a history seen in the preceding phase. We scored its first return after at least one other history had been observed in the new phase for that word and position. Across 791 such returns after irregular reversals, error fell from 0.300634 to 0.252282. With a fresh random rule the error on 688 returns rose from 0.272648 to 0.273804. When the signal disappeared entirely, the new forecast did worse in 45 of 48 runs. With half the observations missing, only 968 of 3,822 clear outcomes were eligible.

**Assumptions.** Half the starting weight goes to the earlier forecast, a quarter to constant rates, an eighth to equal odds and an eighth to the 32 copies. Each mapping assigns 15/16 to its expected answer. The difference between opposite weights in the switching group has a 16-hearing half-life from switching alone. The half-lives for fading to equal odds and returning toward the prior are 64 and 256 hearings. The new estimate contributes *n / (16 + n)*, where *n* counts eligible observations discounted over the same 256-hearing half-life. We chose these parameters in pilot comparisons.

## What the pause predicts

A simulated sound always arrived half a second after the last body reading. For a face, the gap was always two seconds. Stress and fatigue changed together after the sound and in opposite directions after the face. The cue predicted every outcome. So did the pause.

The [session observer](src/BodyOrder.cs) now compares those two forecasts for all 21 pairs of body signals. It measures the gap up to cue onset, freezes both estimates with equal evidence weight, then scores them on the same later outcome before learning from it. The [panel](src/CareReading.cs) requires a sustained advantage for the cue that also holds over recent comparisons before it reports a more frequent direction. The separate magnitude summary remains visible. Older estimates without session history still carry an unknown-order notice.

| Second half of the [synthetic replay](tests/BodyIntervalChecks.cs) | Correct / shown before the timing check | Correct / shown with it |
|---|---:|---:|
| Cue and gap stay linked | 1,920 / 1,920 | No reports |
| Gaps shuffled, cue remains predictive | 1,920 / 1,920 | 1,803 / 1,803 |
| Cues shuffled, gap remains predictive | 50 / 103 | No reports |
| Both independent of outcome | 59 / 115 | 6 / 9 |
| Cue relationship reverses with independent gaps | 1,176 / 1,227 | 1,171 / 1,195 |

Each row covers 12 runs of 160 initial and 160 later episodes. Learning continues during scoring. After reversal, errors fell from 51 to 24 and five correct reports were also lost. A report can still occur by chance. Repeated intervals use millisecond rounding. New intervals draw on nearby examples with eight steps per doubling. Recent evidence halves its weight per scored comparison. These are engineering choices. The comparison stays in session memory and has no path to action selection.

Alex transferred relative size comparisons to unfamiliar examples. [Pepperberg, 1991](https://pubmed.ncbi.nlm.nih.gov/1935007/). That transfer question inspired the shuffle here. In a separate pigeon experiment, other predictive cues reduced the influence of time. [McMillan & Roberts, 2013](https://pubmed.ncbi.nlm.nih.gov/23627800/). Neither study establishes how an African grey experiences these simulated body changes.

## When the feet slipped after landing

During descent a feather grazed the other head. The later shift had a different source. As the model leaned towards the water, its tail reached the right edge of the stationary torso. With bending after landing disabled, the first overlap measured just 0.16–0.68 px across six runs. The [previous version](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/835d1d6a33923c556a8885a91ffcfe7b0fe4a67a) let the shafts flex in flight. Once the toes held the branch, the tail could only relax. The next contact displaced the whole bird.

With a recent grip and a measured neighbour, the [placement calculation](src/RoomTravel.cs) now checks whether the [tail feathers](src/TailFeathers.cs) can bend enough to clear that edge. It tests the path at full precision and again at screen pixels. A coarse wing envelope alone cannot start the bend. The body still has to clear the scene, and the feet remain free to move if the tail cannot make room.

| Other body during descent | Foot drift at 471 ms before, 24 / 30 / 60 Hz | Now, through 941 ms |
|---|---:|---:|
| 1 px left | 1 / 1 / 1 px | 0 / 0 / 0 px |
| 3 px left | 3 / 4 / 3 px | 0 / 0 / 0 px |

[Six simulated landings](tests/FlightRecoveryChecks.cs) on a fixed branch. Zero means the foot reference stayed within 0.000001 px of touchdown at each sample. Repeating a loaded frame left the feather panels unchanged. This measures position only. The live session and action choices were untouched.

[Dickinson and colleagues](https://pmc.ncbi.nlm.nih.gov/articles/PMC10170200/) compared tail shafts across species by bending them between supports. That work informs the distinction between feather deformation and body motion. The shared 12° range, 180°/s rate limit and 70 ms relaxation time are model assumptions. We have no African grey calibration for this contact.

## When the other bird shifts during descent

The [six rectangles representing the other bird](tests/FlightRecoveryChecks.cs) moved one pixel left during descent. At 30 Hz a feather rotated towards the corner of the head while the trunk was already moving away. The previous solver stopped the descent by lifting the entire bird. Moving the same silhouette three pixels left produced a larger reversal at 24 Hz.

We replayed both shifts at 24, 30 and 60 Hz with the [earlier solver](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/0ba13b7c8c7a02d0830c18ccbd41d1903957a6b6) and the [revised one](src/TailTangent.cs). All six body regions move together in whole pixels over 240 ms starting at 1.90 s. The branch stays fixed. We measured the distance the centre of the trunk retraced vertically between successive frames in the 1.90–2.42 s window. The last column gives the largest two-dimensional departure from a straight line between the adjacent samples.

| Leftward shift | Rate | Vertical reversal in px | Deviation in px |
|---|---:|---:|---:|
| 1 px | 30 Hz | 3.80 → 0 | 6.46 → 4.72 |
| 3 px | 24 Hz | 10.21 → 0 | 10.76 → 3.04 |

The other four runs showed zero vertical reversal with either solver. A strip must straddle the same exposed edge before and after the rotation. The [solver](src/RoomTravel.cs) can keep the trunk moving outwards only if the whole bird clears both segments of the slide, before and after pixel rounding. The shift cannot exceed the strip width or the original vertical correction. If the bird is still descending but the old slide went too far sideways, a nearer clear column can shorten it. [Geometry checks](tests/FlightBendChecks.cs) bound travel in both projections.

**What happened after landing?** The foot reference stayed still for the first eight supported frames in all six runs. At 60 Hz that covers only 133 ms. We followed each run for the same 471 ms after the flight ended. The first later shift appeared at 400–467 ms. The model attributed each shift to overlap with the other body’s projected shape, which was stationary by then.

| Other body | Foot reference moved right at 24 / 30 / 60 Hz |
|---|---:|
| 1 px left | 1 / 1 / 1 px |
| 3 px left | 3 / 4 / 3 px |

The 30 Hz run moved one pixel farther than the others. The [longer follow-up](research.md#when-the-feet-slipped-after-landing) tracks the tail as the bird leans forward. The contact calculation checks each received pose. It cannot reconstruct the other body’s path between reports. [Pacific parrotlet experiments](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) measured foot forces on instrumented perches. These simulated coordinates cannot establish toe force or grip quality in an African grey. We left the live session and decisions untouched.

## How much does order tell us

Imagine hearing the same word next to a different word each time. The camera detector fires in one encounter out of four. Would the order of the last two results help predict the next one? [Alex transferred a comparison of relative size to new examples.](https://pubmed.ncbi.nlm.nih.gov/1935007/) That question about transfer in *The Alex Studies* motivated changing the accompanying word. Our model predicts a binary detection. The score cannot establish word comprehension.

The [comparison](src/SightPatterns.cs) assigns half the initial weight to the existing sequence forecast and splits the rest equally across twelve constant rates, 1/24, 3/24, …, 23/24. Every candidate makes a prediction before the result arrives. Each new result in order multiplies the weights by its predicted likelihood, then we normalize. Weights drift halfway back to their starting values over 256 hearings of that word. The count of usable observations decays at the same rate. Multiply that count by the combined weight of the constant rates to get *s*. We move a fraction *s / (16 + s)* from the original prediction towards the weighted mean. These are engineering assumptions selected in pilot runs.

The [test](tests/SightPatternChecks.cs) interleaves two words in two positions. Each row uses 64 runs with fresh seeds, except the 16 rules with 16 runs each and 11% noise. We learn throughout and compare mean squared errors over encounters 161–320. Lower is better. A reversal starts at encounter 161. “Switch” means the detector disagrees with its result two observations earlier in the same stream. A missing result interrupts the sequence. The last column counts runs with lower or higher error.

| Detection | Usable / clear | Sequence | With rates | Lower / higher |
|---|---:|---:|---:|---:|
| 5% | 10240/10240 | 0.052299 | 0.050972 | 63/1 |
| 95% | 10240/10240 | 0.052251 | 0.050823 | 64/0 |
| 25% | 10240/10240 | 0.195154 | 0.192350 | 63/1 |
| 50% | 10240/10240 | 0.253993 | 0.254122 | 25/39 |
| 5% → 50% | 10240/10240 | 0.277491 | 0.278803 | 3/61 |
| 95% → 50% | 10240/10240 | 0.275329 | 0.276479 | 4/60 |
| 5% → 95% | 10240/10240 | 0.108825 | 0.105975 | 60/4 |
| 81% → 17% | 10240/10240 | 0.192038 | 0.190836 | 49/15 |
| Switch 95% | 10240/10240 | 0.070419 | 0.070473 | 0/64 |
| Switch 95% → 5% | 10240/10240 | 0.112297 | 0.112237 | 27/37 |
| Switch 95% → 50% | 10240/10240 | 0.260458 | 0.260595 | 7/57 |
| Switch rate reverses every 40 | 10240/10240 | 0.221665 | 0.222453 | 2/62 |
| Switch reversal, 20% missing | 5326/8240 | 0.139826 | 0.140068 | 16/48 |
| Switch reversal, 50% missing | 1301/5105 | 0.173623 | 0.175292 | 10/54 |
| 16 rules | 40960/40960 | 0.125502 | 0.125495 | 61/195 |
| 25%, 20% missing | 5326/8240 | 0.195506 | 0.193433 | 54/10 |
| 25%, 50% missing | 1301/5105 | 0.193714 | 0.192762 | 38/26 |

At a constant 25% hit rate, error fell in 63 of 64 runs. When half the results were hidden, only 1,301 of 5,105 clear observations had two usable predecessors. Counting every clear observation, including the identical fallback estimates, error fell from 0.195433 to 0.195190 at that constant rate. With the same gaps and a reversing sequence it rose from 0.198330 to 0.198756. The [panel](src/CareReading.cs) keeps both scores separate. Neither one selects an action.

[Older saves](tests/SightTripleChecks.cs) retain the sequence model. The new comparison starts with zero support. For each eligible word, position and detector it saves 13 weights and one support value. Late arrivals contribute their original forecast errors but cannot revise this newer state.

## When two earlier changes explain the next one

In a simulated sequence the panel made 1,440 correct statements about changes in stress and fatigue. A predictor that never received the current cue was just as accurate. Both had learned a schedule.

We labelled each episode **A** when both readings changed in the same direction, **B** when at least one stayed still and **C** when they changed in opposite directions. Repeat A B C A C B. After A alone, either B or C can follow. After C then A, the next sign is C. Every run lasts one episode.

[Session memory](src/BodyOrder.cs) now compares the cue with the nine possible ordered pairs of earlier signs for each of 21 pairs of readings. The estimates use the same eligible episodes. Each update discounts the relevant row by 5%. Before adding half a vote per outcome we scale the two rows to the same weight. On the first occurrence of a transition the comparison uses the last sign alone and the [panel](src/CareReading.cs) withholds the frequency statement. A gap breaks the sequence. Predictions are scored before updating either row. The comparison has no path to mood, motion or choices.

**[Changing the order](tests/BodyTransitionChecks.cs).** In 12 synthetic runs per row we trained for 180 episodes and scored the next 180 while learning continued. The counts show correct statements divided by all statements made, out of 2,160 opportunities. A dash means no statement. The earlier check already accounted for the starting state, last change and run length.

| Later episodes | Earlier check | With two changes |
|---|---:|---:|
| Continue the schedule | 1,440 / 1,440 | — |
| Shuffle cues, preserve the relationship | 1,440 / 1,440 | 1,335 / 1,335 |
| Shuffle cues, preserve the body schedule | 44 / 145 | — |
| Shuffle cues and swap A with C | 918 / 983 | 876 / 876 |
| Shuffle cues and outcomes separately | 53 / 166 | 1 / 4 |

The extra comparison withheld 105 correct statements when the relationship survived. Three errors remained under independent shuffles. The estimates at 4 Hz matched those at 40 Hz with four reads per frame in a separate replay. These are simulated indicators. They cannot establish cause or feelings.

*The Alex Studies* motivated asking what survives a change of presentation. [Alex’s relative-size task](https://pubmed.ncbi.nlm.nih.gov/1935007/) used novel examples. [A study in four pigeons](https://pubmed.ncbi.nlm.nih.gov/36650396/) examined timing and feedback in a colour sequence. The nine histories and discount rate here are engineering choices.

## The width of the tail

In the [previous crossing](#when-a-straight-line-cuts-a-corner), the tail had already cleared the head but the box enclosing the fan still demanded a sideways step. In the short-first 24 Hz example, the old correction was 21.5 px, displayed as 22. The [nearest whole shift](src/TailTangent.cs) clearing every measured feather strip was 20 px. Starting the release there aligns the correction with what was drawn. The shorter slide still has to clear every surface on both legs and fit within the original travel allowance before and after rounding.

| Timing, short interval first | Sideways reversal (px) | Upward reversal (px) | Two-axis deviation (px) |
|---|---:|---:|---:|
| 24 Hz | 1.12 → 0.13 | 0 → 0 | 4.78 → 3.52 |
| 30 Hz | 0.81 → 0.38 | 0.87 → 0 | 5.64 → 4.04 |

The [landing check](tests/FlightRecoveryChecks.cs) now includes both orders of 80% and 120% frame intervals at six rates alongside twelve steady rates. In all 24 crossings the foot reference stayed put for eight samples after landing. Earlier notes mistakenly attributed the 24 samples across three landings to each landing. The [measurements](tests/FlightBendChecks.cs) cover the same 1.90–2.42 s window. At a steady 17 Hz, 2.38 px of sideways reversal remains. A separate run covered 12 additional rates in both orders. All 24 passed the same checks. A moving neighbour is a separate question.

## When a straight line cuts a corner

At 24 Hz, the trunk descended 11.30 pixels and then rose 9.21. In the revised [crossing](tests/FlightRecoveryChecks.cs) it descended 11.30 and then 3.79. The head under the tail stayed still in both runs. Nothing changed in the flight target.

A segment connecting two clear positions can cut through a corner. When the [solver](src/RoomTravel.cs) has already found a valid outward tail slide but its vertical correction reverses a descent, it now checks a [second path](src/TailTangent.cs). Every projected part must be able to travel sideways at its old height and then vertically at the new column. Only the feather strips can replace an obstructed diagonal. Other parts must also clear their original diagonals. The two legs together may travel no farther at the trunk centre than the original corrected step, both before and after rounding. This is a geometric check between samples. No extra frame is drawn.

The [comparison](tests/FlightBendChecks.cs) covers 1.90–2.42 s of the same synthetic crossing at 12 fixed rates. At 24 Hz the largest two-dimensional deviation fell from 10.51 to 4.41 pixels. The lateral reversal remained 0.98 px. Across all twelve rates the largest vertical reversal in that interval was 0.022 px. All twelve landings held through eight subsequent poses. This says nothing about a particular live encounter.

**Uneven intervals at [9b79abf](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/9b79abf8aa00bb900a5629a3418496ea454384bd).** In the isolated test harness call `ResidentOverflightChecks(MeasuredVisitor(dir,-18,-8),LandingEdge.Tail,new[]{24,40,60},-.2)`. Then repeat separately with `new[]{30,50,68}`. The short interval first gave 1.12 px of lateral reversal and 4.78 px of combined deviation at nominal 24 Hz. At nominal 30 Hz the vertical reversal was 0.87 px. Both series stopped at the first failing rate. Reversing the interval order with `+.2` passed all six checks. The limits are specific to this geometry.

## A feather clears the corner

At 17 Hz the trunk kept descending as the tail passed the stationary head. The [earlier replay](#a-missed-bounce-before-touchdown) had reversed upward by 12.44 pixels at that corner. There is a trade-off. The largest sideways reversal in the same interval grew from 1.64 to 2.38 pixels. We now check both axes together.

| Updates per second | Vertical reversal before → after (px) | Deviation in two dimensions before → after (px) |
|---|---:|---:|
| 17 | 12.44 → 0.00 | 15.63 → 7.22 |
| 24 | 10.21 → 9.21 | 10.84 → 10.51 |
| 30 | 3.81 → 1.81 | 6.48 → 5.60 |

The [two-axis check](tests/FlightBendChecks.cs) uses the rounded trunk projection from 1.90 to 2.42 s of the same synthetic flight. Reversal counts the distance retraced in one step. Deviation measures how far a point lies from the midpoint of its two neighbours. Each column gives its own maximum. At 17 Hz the largest vertical reversal over the **entire** flight was still 1.88 px.

When a feather is already sliding outwards, [the geometry](src/TailTangent.cs) looks for a line through the corner with the tail on its free side at both ends of the interval. It checks continuous and rounded placement separately. A smaller correction must also keep the trunk step within the previous bound and pass a fresh sweep against every solid. The [release calculation](src/RoomTravel.cs) now includes the distance the free path advanced while the body was constrained. That distance had been missing when a light brush was followed by a fast descent.

The [landing check](tests/FlightRecoveryChecks.cs) now runs at nine rates from 17 to 144 Hz. All nine retained the landing and eight further supported poses. Peak foot-reference speeds fell from 509.88 to 432.64 px/s at 68 Hz, 513.67 to 438.57 at 90 Hz and 537.55 to 486.41 at 144 Hz. The 500 px/s limit belongs to this fixture. At this stage the 24 Hz bounce remained. We changed contact mechanics only, without selecting a flight or testing on the running birds.

## A missed bounce before touchdown

The feet reached the branch and stayed there for eight more poses. A few frames earlier the trunk had risen 12.44 pixels and dropped 18.76. Both observations come from **one isolated crossing** at 17 Hz. The [fixture](tests/FlightRecoveryChecks.cs) brings the tail past the head of a stationary six-part neighbour. A successful grip and a peak speed under 500 px/s had let the bounce go undetected.

The [new observer](src/FlightBend.cs) follows the centre of the projected trunk bounds, even during a blocked approach or a return. For three consecutive samples it compares the middle height with a straight line between the outer two at the same time. Down is positive. We also measure how much of a step the next step retraces. A rapidly accelerating descent can have a large deviation and zero reversal.

At 2.118 s the undisturbed foot reference had advanced 14.89 px down. The [placement pass](src/RoomTravel.cs) corrected it by 27.39 px up in that single sample. The next sample still carried 24.11 px of upward displacement.

| Update rate | Steps at the largest deviation (px) | Deviation (px) | Previous contact and fresh placement together (px) | Reversal before rounding (px) |
|---|---:|---:|---:|---:|
| 17 Hz | −12.44, +18.76 | −15.60 | −15.34 | 12.10 |
| 30 Hz | +9.05, −3.81 | +6.43 | +6.08 | 3.53 |
| 60 Hz | −5.78, +1.41 | −3.60 | −3.14 | 0.98 |

At 17 Hz the other contributions were +1.00 from the free path, −0.63 from posture and −0.63 from rounding. [Independent checks](tests/FlightBendChecks.cs) separate the terms across 4,374 geometries. Observing every other frame of the 60 Hz run gave an 8.31 px peak deviation in magnitude. Recomputing the whole crossing at 30 Hz gave 6.43 px.

**Baseline at [fc9f83f](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/fc9f83f99df3505561a620d07476d0e7f3a52aba)**

To reproduce the extra series in the test harness, run `ResidentOverflightChecks(MeasuredVisitor(dir,-18,-8),LandingEdge.Tail,new[]{34,120,68})`. At 68 Hz the foot reference reached 509.88 px/s. The existing limit for this geometry is 500 px/s. In the interval ending at 2.176 s there was no new vertical correction. Downward speed included 205.73 px/s of free descent and 304.02 px/s from the release of an earlier offset. These are differences between successive samples of `Path` and `Carry` multiplied by 68.

The [panel](src/CareReading.cs) reports the current or last crossing. Nothing feeds back into steering. These are screen coordinates in a model. A [study of peach-faced lovebirds](https://pubmed.ncbi.nlm.nih.gov/40260591/) recorded both flight trajectories and perch forces. These pixels cannot establish grip force, a biological speed limit for African greys or what happened in a live session.

## A turn hidden by the closing speed

The gap fell from 6 to 4 pixels in 25 ms. In one approach the foot reference continued straight. In another it turned upward. In a third it turned downward. All three produced exactly the same [closing rate and shares](#which-end-of-the-gap-moved). What could tell them apart?

The [observer](src/FlightTiming.cs) keeps the last two reports outside the circle marking the final 5% of the original flight distance. It measures the projected velocities of the foot reference and landing point separately. When the next report lands inside the circle, we compare both positions with where those velocities would have taken them over the actual interval. The table shows observed minus projected position in screen pixels. Positive values point right and down.

| [Constructed approach](tests/ApproachResidualChecks.cs) | Closing rate | Foot horizontal | Foot vertical | Landing point, both axes |
|---|---:|---:|---:|---:|
| Straight | 80 px/s | 0 | 0 | 0 |
| Upward | 80 px/s | +0.80 | −2.40 | 0 |
| Downward | 80 px/s | +0.80 | +2.40 | 0 |

In 648 isolated geometries we changed the two velocities independently after the forecast. We varied orientation and both intervals. In 144 cases equal changes cancelled in the relative position. In another 144, opposite changes doubled the relative deviation. A missing outside sample, a gap over 180 ms or an immediate return after an exit leaves the earlier two-point reading available without the extra comparison.

**How much can rounding explain?** A point moving steadily through 91.5, 94.5 and 97.5 pixels at equal intervals can be reported at 92, 94 and 98 pixels. The first step now predicts 96. This alone gives a +2 pixel deviation. If each coordinate is rounded to the nearest pixel and the new interval is *r* times the previous one, the three errors enter with weights *r*, −(1 + *r*) and 1. The bound is 1 + *r* pixels per axis per point. We checked 576 combinations of endpoint errors. Subtracting two points can double the bound.

**[Simulated landings](tests/RelativeApproachChecks.cs).** In all 72 eligible approaches the landing point had already stopped. The foot reference fell 0.473–0.634 pixels short of the constant-velocity projection horizontally. We saw no vertical deviation at this entry in these cases. This cannot rule out a jump elsewhere in a flight or a problem in the running application.

The [panel](src/CareReading.cs) shows the comparison after landing, with a conditional rounding bound. [Bhagavatula and Biewener](https://pubmed.ncbi.nlm.nih.gov/40260591/) recorded motion and forces during peach-faced lovebird landings on a swinging perch. Our screen coordinates cannot establish contact force, claw grip or the cause of a turn. These measurements do not affect the route, timing memory or decisions.

## Which end of the gap moved?

The [earlier flight clock](#when-the-perch-moves-after-the-forecast) measured entry into a circle around the original landing point. When a branch shifts, that circle can stay behind. The [observer](src/FlightTiming.cs) now also records the last pair of samples that went from outside to inside a circle centred on the updated landing point. Both radii are 5% of the original flight distance.

In [120 isolated examples](tests/RelativeApproachChecks.cs) the gap shrank by 1.25 pixels in 25 ms. Each row covers 24 combinations of direction, scale and clock origin. Positive contributions close the gap. A negative value widens it.

| Projected foot reference (px/s) | Landing point (px/s) | Mean closing rate (px/s) |
|---:|---:|---:|
| −10 | +60 | 50 |
| 0 | +50 | 50 |
| +30 | +20 | 50 |
| +70 | −20 | 50 |
| +110 | −60 | 50 |

For a turn, take the two vectors from the foot reference to the landing point. Divide their sum by the sum of their lengths. Take the dot product of this vector with the foot displacement and with the negative landing point displacement, then divide each by elapsed time. The two contributions sum to the measured decrease in distance per second. They describe the sampled projection. The path between reports and the instant of toe contact remain unknown.

**A missed interval.** In [120 simulated approaches](tests/ReturnedRailChecks.cs), 72 small shifts qualified for comparison. In two mirrored cases, the original clock reported 1.59715 s. Entry relative to the updated point fell between 1.600 and 1.625 s. The moving point had already stopped, so it contributed zero during that interval. Twelve separate diagonal examples at a distant screen origin also exposed a rounding error at the 1.5 px limit. The observation now survives that error. All 48 excursions to 1.5000015 px still invalidated it.

The [panel](src/CareReading.cs) shows a time interval and both contributions after a confirmed landing. It withholds the extra reading across a sampling gap over 180 ms at entry or during confirmation. No value enters flight control or timing memory. [Bhagavatula and Biewener](https://pubmed.ncbi.nlm.nih.gov/40260591/) recorded peach-faced lovebirds landing on a swinging perch. These pixel limits and simulated rates have no calibration for African greys.

## When a landing vanished every other frame

A stationary strip of the other bird’s outline fitted into a gap between the skull and bill. On first foot contact, the [collision solver](src/RoomTravel.cs) discarded those separate outlines. Their enclosing rectangle filled the gap, pushed the body sideways and broke contact. Losing contact restored the outlines. The cycle repeated with both poses held still.

We replayed the same [synthetic landing](tests/LandingHeadChecks.cs) from both sides at 19, 40 and 80 Hz. In each replay we counted the next eight samples after first contact. A separate [timing trace](src/FlightTiming.cs) received the measured positions and contact flags at unit learning weight. It could not influence the flight.

| Measure | [Before](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/73450eae0bb1be43672da57d431fc77bc70cb829) | With continuous head measurements |
|---|---:|---:|
| Lost contacts per replay | 4 of 8 | 0 of 8 |
| Largest sideways offset | 4.64 px | 0 px |
| Replays contributing one confirmed landing interval | 0 of 6 | 6 of 6 |

The solver now keeps matching head, upper bill and jaw surfaces through the last flight frame. Small grip adjustments must clear the full path in both fractional and rounded screen coordinates. All 18 interruptions by an actual surface remained ineligible for [fine timing memory](src/TouchdownTiming.cs). Missing or inconsistent measurements restore the conservative boundary. Target, intention, action and random seed stayed the same. This accounts for one source of sideways jitter in the simulation.

**Biological comparison.** [Roderick and colleagues](https://elifesciences.org/articles/46415) filmed Pacific parrotlets and measured forces on the perch. After contact feet and claws moved differently on different surfaces. Our timing signal records alignment alone. It cannot tell us whether an African grey has a secure grip.

## A shorter slide on the home branch

A wing rectangle arrived while both feet were planted. A nearby grip was clear, but moving the whole torso along the slope would take the bill through the wing. The [contact solver](src/RoomTravel.cs) used to slide the bird much farther until rounding put the torso back at its original height.

In [36 paired layouts](tests/ShiftedSoleChecks.cs) we compared that calculation with one that lets the two legs absorb the change in height. Six placements changed, all in one direction at a camera elevation of 13°. Each column below shows the horizontal displacement in physical screen pixels for the same three wing positions.

| Display scale | Rigid placement | With both legs checked first |
|---|---|---|
| 1× | 180, 180, 180 | 26, 51, 67 |
| 2× | 381, 381, 381 | 52, 102, 134 |

The [additional check](src/ShiftedSoles.cs) keeps both endpoint and path checks for obstacles. It samples leg reach and opposing toe contact at one-pixel intervals and checks both fitted legs and claw vertices at the destination before accepting the shorter shift. Only the final joint angles reach the existing sensory circuit. The trial supplies no pressure measurement.

In a separate 14-frame sequence at each scale, a second contact moved the torso another 25 or 50 pixels. Both feet held their new position after the wing left. These corrections still occur within a frame. Sampling cannot establish continuous clearance or show how a live approach, flight or landing looks.

## When the next sighting breaks the pattern

A familiar word has a different neighbour each time. Can the model revise what it expects to see if the relationship reverses? In [Pepperberg and Brezinsky’s study](https://pubmed.ncbi.nlm.nih.gov/1935007/), Alex applied a relative size comparison to new examples. That question of transfer in *The Alex Studies* motivated the changing neighbour here. A [separate experiment in pigeons](https://pubmed.ncbi.nlm.nih.gov/25227939/) found differences between visual and spatial tasks when rewards changed. We only forecast a detector result. Neither paper supplies the model’s rates.

The [new estimate](src/SightPatterns.cs) considers all 16 ways to predict a binary result from the last two clear results. Each table gets two possible error rates, 1/16 and 1/4. The [previous estimate](#when-a-familiar-cue-loses-its-value) starts with 80% of the weight, equal odds with 4% and each of the 32 alternatives with 0.5%. The weights drift halfway back to those values per 16 hearings of the familiar word. These are engineering choices from pilot runs.

For each word, position and detector, both estimates are fixed before resolving the image. We multiply each weight by the probability it assigned to the outcome, then normalize the weights. An older result arriving out of order still counts in the error comparison but cannot rewrite the newer sequence. [Older saves](tests/SightTripleChecks.cs) start with no reconstructed scores. The [read-only panel](src/CareReading.cs) counts each clear window once, averaging errors across eligible classes within it. No choice uses the new estimate.

**[Synthetic comparison](tests/SightPatternChecks.cs).** In each of 32 runs with fresh seeds we interleaved two words in two positions, trained throughout and scored encounters 161–320. Lower mean squared error is better. The first eight rows give independent detection rates. “Switch” means differing from two observations earlier in the same stream. A single reversal occurs after encounter 160. Repeated reversals alternate the switch rate between 95% and 5%. The last row covers eight runs per table with 11% noise. The last column counts runs with lower or higher error.

| Detection | Old | Mixture | Better / worse |
|---|---:|---:|---:|
| 5% | 0.048541 | 0.051211 | 0 / 32 |
| 95% | 0.049826 | 0.052321 | 0 / 32 |
| 25% | 0.191517 | 0.194139 | 1 / 31 |
| 50% | 0.253508 | 0.254816 | 3 / 29 |
| 5% → 50% | 0.279336 | 0.275006 | 32 / 0 |
| 95% → 50% | 0.284564 | 0.279860 | 32 / 0 |
| 5% → 95% | 0.114807 | 0.109233 | 32 / 0 |
| 81% → 17% | 0.193136 | 0.190306 | 31 / 1 |
| Switch 95% | 0.073572 | 0.069307 | 30 / 2 |
| Switch 95% → 5% | 0.126965 | 0.113501 | 32 / 0 |
| Switch 95% → 50% | 0.261430 | 0.263272 | 5 / 27 |
| Reversal every 40 | 0.231041 | 0.223360 | 32 / 0 |
| Reversal, 20% hidden | 0.150063 | 0.141438 | 31 / 1 |
| Reversal, 50% hidden | 0.176760 | 0.176617 | 13 / 19 |
| All 16 tables | 0.145014 | 0.129012 | 96 / 32 |

An unclear result interrupts the sequence. With 20% hidden, 2,594 of 4,093 visible outcomes had two clear predecessors. Across **all** visible outcomes, keeping the previous estimate elsewhere, error fell from 0.165753 to 0.160287. At 50% hidden only 672 of 2,579 qualified and the difference almost vanished (0.198601 to 0.198564). Stable independent rates favoured the previous estimate in all four comparisons. A reversal and a loss of predictability have different costs.

## When a familiar cue loses its value

Suppose a visual detector used to fire almost every time a sound occurred. Now the result is as unpredictable as a coin toss. How long should that old expectation persist? The [earlier comparison](#when-the-association-reverses) exposed a problem when a pattern disappeared. We added a [parallel estimate](src/SightRecurrence.cs) so we can measure the cost of becoming less certain.

For each complete sequence the model scores the probability *p* it assigned to the outcome before seeing it. It adds `ln(2p)` to a running sum *E*, clipping *p* to 0.01–0.99 for this calculation. Evidence halves every eight hearings of the familiar word. A late observation keeps its original age. When *E* falls below zero the new estimate multiplies the old forecast’s distance from 0.5 by `exp(2E)`. It preserves the direction and leaves the original estimate available for comparison. [Older saves](tests/SightTripleChecks.cs) start with zero evidence.

**[32 fresh sequences per condition](tests/SightRecurrenceChecks.cs).** Each hearing paired a familiar symbol with a new one. We scored the last 160 of 320 encounters, 5,120 predictions per row. Lower mean squared error is better. The first seven rows give independent detection rates. In the next five, “switch” means a change from the result two encounters earlier for the same symbol and position. The last column counts runs for the parallel estimate against the previous blend.

| Detection pattern | Previous | Adjusted | Better / tied / worse |
|---|---:|---:|---:|
| 5% → 50% | 0.293349 | 0.282850 | 30 / 0 / 2 |
| 95% → 50% | 0.292802 | 0.280867 | 32 / 0 / 0 |
| 5% → 95% | 0.114032 | 0.117345 | 3 / 0 / 29 |
| 5% | 0.045097 | 0.045904 | 0 / 10 / 22 |
| 25% | 0.186698 | 0.189805 | 1 / 0 / 31 |
| 50% | 0.254507 | 0.254147 | 21 / 0 / 11 |
| 95% | 0.050795 | 0.051500 | 0 / 9 / 23 |
| 95% switch → independent 50% | 0.258861 | 0.258730 | 23 / 0 / 9 |
| 95% → 5% switch | 0.120199 | 0.120304 | 0 / 8 / 24 |
| 5% → 95% switch | 0.155674 | 0.155459 | 14 / 0 / 18 |
| 95% switch | 0.076452 | 0.076491 | 1 / 21 / 10 |
| Switch rate changes every 40 encounters | 0.224818 | 0.225339 | 7 / 0 / 25 |
| Two preceding results differ, 5% exceptions | 0.095988 | 0.095925 | 9 / 3 / 20 |

The clearest gains came when a strong bias vanished. Even then, both estimates still lost to a constant 0.5, which scores 0.25. For the original problem of a disappearing two-step pattern the improvement was small. When a rare event became frequent, the adjustment hurt in 29 runs. With 20% or 50% of views missing during a reversal, error over all visible results changed from 0.15719 to 0.15743 and from 0.19595 to 0.19590 respectively.

The [panel](src/CareReading.cs) compares both errors. Neither score controls a response. [Alex’s transfer to unfamiliar examples](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivated changing the companion each time. The parameters are simulation choices. These synthetic detector results cannot establish word comprehension.

## When the association reverses

In the [previous experiment](#two-earlier-sightings), the model learned four different histories for a familiar word in a particular position. When a relationship reversed, some histories took a long time to recur. A [second estimate](src/SightRecurrence.cs) now asks a simpler question. How often did the detector give the same result as it did two encounters earlier? It can pool observations even when the intervening results differ.

Each prediction uses only complete histories from the same word, position and detector class. We halve the weight of evidence every four hearings of the familiar word. With weighted counts *C* of changes in *N* complete triples, the estimated probability of change is (*C* + 0.5) / (*N* + 1). The estimate gains influence only when it has reduced squared error against the ordered estimate over both a short and a longer history. The longer comparison discounts uncertain gains and halves its weights every 32 hearings. These intervals are model settings. The [panel](src/CareReading.cs) displays the errors. No movement or vocal decision reads them.

**[32 fresh replays per condition](tests/SightRecurrenceChecks.cs).** Two familiar words appeared in either position with a different companion each time. The percentages below give the probability that a result differs from the one two encounters earlier in that stream. We scored the last 160 of 320 encounters, 5,120 outcomes per row. Lower mean squared error is better. The final column compares the new blend with the ordered estimate on the same sequences.

| Pattern | Ordered estimate | Recurrence alone | New blend | Better / tied / worse |
|---|---:|---:|---:|---:|
| 95% → 5% | 0.1571 | 0.1060 | 0.1310 | 32 / 0 / 0 |
| 5% → 95% | 0.2646 | 0.0971 | 0.1508 | 32 / 0 / 0 |
| 95% throughout | 0.0727 | 0.0640 | 0.0682 | 32 / 0 / 0 |
| Switch every 40 encounters | 0.2339 | 0.1920 | 0.2293 | 27 / 0 / 5 |
| Hit if the two differed, 5% exceptions | 0.1131 | 0.2509 | 0.1131 | 0 / 32 / 0 |
| Independent, 5% hits | 0.0548 | 0.1110 | 0.0548 | 0 / 32 / 0 |
| Independent, 50% hits | 0.25415 | 0.27277 | 0.25417 | 0 / 29 / 3 |
| 95% → independent, 50% hits | 0.2581 | 0.2728 | 0.2594 | 2 / 0 / 30 |

**Recovery took time.** In the first 24 encounters after the 95% → 5% reversal, error rose slightly from 0.2779 to 0.2793. Across the full second half the blend improved on the ordered estimate and also beat the older estimate based on one previous outcome (0.1468). When the relationship simply disappeared, the blend lost to the ordered estimate in 30 of 32 runs.

**Missing views.** We hid results at random in the same 95% → 5% replays. A gap breaks the sequence. With a 20% chance of omission, 2,613 of 4,113 visible outcomes had two clear predecessors. Across all visible outcomes error fell from 0.1754 to 0.1681. At 50% omission just 619 of 2,547 remained eligible. The mean barely changed (0.2002 to 0.2001), and more runs got worse than improved.

[Transfer to new examples in an African grey](https://pubmed.ncbi.nlm.nih.gov/1935007/) and [colour reversals in two other parrot species](https://pubmed.ncbi.nlm.nih.gov/29656091/) motivated separate comparisons. The simulated observations here are tokens and detector flags. They cannot establish comprehension or measure an African grey’s flexibility.

## Two earlier sightings

A detector reports two hits, then two misses, over and over. A hit can precede either outcome. The last **two** results identify the next one. Can the memory learn this distinction when each new utterance pairs a familiar word with a different companion?

In the [earlier replay](tests/PairedSightChecks.cs) the association changed every eight utterances, with four streams interleaved. In the first 96 observations, mean squared error fell from 0.2643 to 0.1957. In the last 96 it fell from 0.2522 to 0.0075. The predictor receives neither a cycle length nor a rule for what comes next.

[The new memory](src/SightTriples.cs) groups observations by familiar word, position and detector class. For each of the four possible histories it estimates the next detection rate, starting with half a hit and half a miss. It also pools histories ending in the same result. The longer history can contribute once both alternatives have occurred and its predictions have beaten both this pooled rate and the [existing estimate](#when-the-pace-of-change-shifts). A penalty discounts uncertain gains. Counts used for prediction and error comparisons have a half-life of 32 hearings of this word. A shorter comparison over four hearings per half-life can reduce the contribution when the benefit fades.

[At decoding](src/SoloVision.cs) the estimates are fixed before the new image result arrives. An unresolved class, pending predecessor, camera change or restart breaks the chain. A late result keeps its original hearing number. Only aggregate history is saved. The [panel](src/CareReading.cs) compares errors on the same eligible observations. These estimates do not select an action.

**[Random order](tests/SightTripleChecks.cs).** In each replay we randomly interleaved two words in two positions, always with a new companion. Each stream had its own history. After exploratory runs we used 32 new seeds and scored the final 160 of 320 encounters while learning continued. Each row covers 5,120 outcomes. Lower mean squared error is better.

| How the next result was generated | Existing estimate | Two results alone | New blend | Replays better / tied / worse than existing |
|---|---:|---:|---:|---:|
| Opposite of two steps ago | 0.2528 | 0.0077 | 0.0082 | 32 / 0 / 0 |
| Same pattern, 5% exceptions | 0.2530 | 0.0584 | 0.0800 | 32 / 0 / 0 |
| Hit if the two differed, 5% exceptions | 0.2056 | 0.0597 | 0.1017 | 32 / 0 / 0 |
| Opposite of the last result, 5% exceptions | 0.0595 | 0.0573 | 0.0595 | 0 / 32 / 0 |
| Independent, 50% hits | 0.25456 | 0.26866 | 0.25459 | 0 / 29 / 3 |
| Independent, 5% hits | 0.0503 | 0.0573 | 0.0503 | 0 / 32 / 0 |
| Opposite of two steps ago with probability 95%, then 5% | 0.1421 | 0.1967 | 0.1534 | 0 / 0 / 32 |

**The reversal still fooled the model.** Without the shorter comparison its error reached 0.1593. Limiting the old association helped, yet the blend lost to the existing estimate in every replay after reversal.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) and [Pepperberg’s work with Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivate checking transfer on unfamiliar examples. [Budgerigars were tested on new sound sequences](https://pubmed.ncbi.nlm.nih.gov/27325756/). Here the words are synthetic tokens and the observations are binary detector outputs. Success on these sequences cannot establish word comprehension or abstract reasoning in an African grey.

## How long has the pattern lasted?

Suppose stress and fatigue move together four times, then in opposite directions four times. After the third repetition we can predict one more. After the fourth we expect a switch. Knowing only the last outcome misses that distinction. A sound that follows the same schedule can appear to explain everything.

The [session memory](src/BodyOrder.cs) now asks how often earlier stretches of the same pattern continued past the current length. A stretch counts only if both its beginning and its end were observed. Missing data break the chain. The model tracks 21 pairs of readings. The [panel](src/CareReading.cs) can show the current length and raw counts for the selected pair. A longer stretch than any on record takes us back to the last outcome alone. The panel marks this limitation when it reports a majority.

Both forecasts are fixed before the next outcome. Each completed stretch discounts older stretches of that pattern by 5%. Before adding half a vote per category, we scale both estimates to the smaller total weight so that more frequent updates alone cannot win. The panel retains the [earlier checks](#could-the-order-alone-predict-the-pattern) and also asks whether the cue historically beat this length comparison. These settings are modelling choices.

**[Isolated comparison](tests/BodyOrderChecks.cs).** Eight runs at each of three lengths (2, 4 and 8) began with 160 regular episodes. We scored the next 160 in each run, giving 3,840 forecasts per row. The columns count correct frequency statements out of all those shown. A dash means none appeared. The last column counts forecasts where the current stretch exceeded all previous examples.

| Later episodes | Previous check | With length | Beyond known lengths |
|---|---:|---:|---:|
| Fixed stretches continue | 3,840 / 3,840 | — | 0 |
| Shuffle cues, preserve the relationship | 3,840 / 3,840 | 3,588 / 3,588 | 136 |
| Shuffle cues, keep the body schedule | 110 / 220 | — | 0 |
| Shuffle cues, reverse the relationship | 2,344 / 2,460 | 2,234 / 2,234 | 128 |
| Shuffle both independently | 124 / 241 | 9 / 17 | 145 |

When the relationship held, the extra check withheld 252 correct statements. With independent shuffles it still made eight errors. The rows reuse constructed histories. They do not measure causation or a bird’s feelings. The comparison stays in memory for the session and sends no signal to movement or mood.

*The Alex Studies* motivated testing what transfers when the presentation changes. [Alex’s relative size study](https://pubmed.ncbi.nlm.nih.gov/1935007/) used novel examples with an African grey. In a separate [study of four pigeons](https://pubmed.ncbi.nlm.nih.gov/36650396/), timing and outcome feedback both contributed to a colour sequence task. Here we count completed observations, without estimating elapsed time.

## Could the order alone predict the pattern?

Imagine a sound and a face alternating. Stress and fatigue move together after the sound and in opposite directions after the face. The cue predicts the pattern perfectly. So does knowing what happened last time. What would happen if the cues arrived in a different order?

The [session memory](src/BodyOrder.cs) now compares those two predictions for each pair of body readings. One table uses the current cue. The other sees only the previous completed outcome for that pair. Both tables learn from the same transitions. Each row starts with half a vote for each of three possibilities, with changes in the same direction, changes in opposite directions or at least one unchanged reading. On each visit to a row, its earlier observations keep 95% of their weight. The half votes stay fixed.

[At cue onset](src/SensoryCircuit.cs) the comparison freezes both forecasts. It scores them on the same later outcome before learning. The [panel](src/CareReading.cs) checks whether the cue has an advantage over order, allowing for the spread of past error differences. The cue estimate must also support the same majority as the longer history. Without a predecessor the panel labels the order effect unknown. Missing readings break the chain. This comparison stays in the session and supplies no motor or mood signal.

**[Changing the order](tests/BodyOrderChecks.cs).** In 16 runs per condition, the first 160 episodes alternated perfectly. The next 160 episodes included each cue 80 times. We scored all 2,560 later episodes per condition while learning continued. The two error columns show mean half squared distance to the observed category. Lower is better. The last two columns count correct frequency statements out of all statements made. A dash means the panel withheld all of them.

| Later episodes | Cue error | Order error | Before the check | With the check |
|---|---:|---:|---:|---:|
| Alternation continues | 0.0016 | 0.0016 | 2,560 / 2,560 | — |
| Shuffled cues, relationship preserved | 0.0016 | 0.2837 | 2,560 / 2,560 | 2,389 / 2,389 |
| Shuffled cues, body pattern still alternates | 0.2875 | 0.0016 | 70 / 164 | — |
| Shuffled cues, relationship reversed | 0.1271 | 0.2833 | 1,617 / 1,707 | 1,503 / 1,503 |
| Cues and outcomes shuffled independently | 0.2844 | 0.2812 | 94 / 189 | 2 / 6 |

The check withheld 171 correct statements when the relationship held. After reversal it made no statement in the first 20 episodes of any run. With independent shuffles it still made four errors. These are overlapping histories from constructed sequences. Their counts cannot establish causation.

**Separate compatibility replay.** Across 640 synthetic trials with nonzero feedback, missing readings, duplicate outcomes and interruptions, 577 affective episodes were recorded. All 640 sampled action values and the serialized sensory circuit matched the [previous version](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/7c53dc801883684f12bba78f655756dd3f7f039b) exactly. This comparison covered those inputs only.

The question of transfer in *The Alex Studies* motivated changing the presentation order. [Pepperberg and Brezinsky](https://pubmed.ncbi.nlm.nih.gov/1935007/) studied an African grey’s transfer of relative size judgments to new examples. Stress and fatigue here are simulation variables. This exercise cannot establish what a parrot feels.

## Did the starting state already predict the change?

A sound precedes a rise in stress and a fall in fatigue. Did hearing it help predict that pattern? The [panel](src/CareReading.cs) now withholds the frequency claim unless the cue has also beaten a forecast based on the bird’s starting condition.

The [comparison](src/BodyContext.cs) uses seven squared body readings and their 21 pairwise products. It estimates the probabilities that two readings will move together, move apart or leave at least one unchanged. It learns across sensory channels without seeing the cue. We freeze the coefficients at cue onset and supply the initial body levels measured when a choice is registered. Both predictions are scored on the same later observation before learning. Each new complete episode retains 95% of the earlier weight in the pooled fit. [The comparison for each cue](src/BodyDirections.cs) discounts earlier scores only when that cue is scored again. Older saves keep their votes and start this comparison with fresh evidence.

**[Stress and fatigue in three simulations](tests/BodyDirectionChecks.cs).** Large changes followed the cue in every setup. They occurred with probability 0.2. The table varies what determined the more common small changes. The counts show how often a frequency statement qualified before and after the additional check. Error uses all 3,520 scored episodes per row, including those with no statement. Lower is better.

| Small changes followed | Previous count | New count | Cue error | Starting state error |
|---|---:|---:|---:|---:|
| The cue | 399 | 364 | 0.1668 | 0.2631 |
| Initial thirst | 70 | 0 | 0.2475 | 0.0938 |
| The combination of hunger and thirst | 47 | 0 | 0.2475 | 0.0977 |

The stricter comparison also withheld 35 statements in the first case. Of the 364 retained forecasts, 279 matched the next outcome. These are counts from constructed sequences. The calculation changes neither the simulated mood nor the choice.

**A separate transfer check.** Following the question of transfer in *The Alex Studies* and [Pepperberg and Brezinsky’s relative size study](https://pubmed.ncbi.nlm.nih.gov/1935007/), we kept four new combinations out of training. Squared hunger and thirst levels moved from 0.32 or 0.68 in training to 0.40 or 0.60 in the probes. The same predictions scored 0.1195 when the relationship held and 0.4281 when it reversed. The study involved relative size. It provides no calibration for this emotional model.

## Large changes and frequent changes

After a sound, stress and fatigue sometimes rise together sharply. On most other occasions one rises a little and the other falls a little. Which pattern should the panel describe?

[The existing estimate](#when-stress-and-fatigue-change-together) gives larger changes more influence. The [new memory](src/BodyDirections.cs) also estimates how often two readings move together, move apart or leave at least one unchanged. Each completed, eligible episode starts with one vote. Every subsequent episode for the same cue multiplies earlier votes by 0.95. Each category starts with half a vote for prediction. The sign of even a very small nonzero change counts. Older records cannot supply missing votes.

[The panel](src/CareReading.cs) still selects the pair using the magnitude test. It adds a frequency result only when one category has a clear majority and earlier predictions for this cue beat both a uniform forecast and a forecast pooled across cues. The estimates are frozen at onset and scored before updating. These checks reduce ambiguity but do not establish causality. The table below records this earlier comparison before the additional check against the starting state.

**[Stress and fatigue in synthetic histories](tests/BodyDirectionChecks.cs).** Large changes in squared levels had magnitude 0.18 and credit 1. Small changes had magnitude 0.02 and credit 0.08. Their directions were reversed relative to the large changes for each cue. We scored the last 220 episodes in 16 runs per condition. In the two middle columns we count correct directions on the **same subset** of episodes with both readouts. The last column uses all 3,520 episodes and half the sum of squared probability errors over three categories. Lower is better.

| Chance of a large change | Both readouts | Magnitude correct | Frequency correct | Cue error / pooled error |
|---|---:|---:|---:|---:|
| 12.5% | 125 | 11 | 114 | 0.1019 / 0.2516 |
| 25% | 770 | 194 | 576 | 0.1877 / 0.2524 |
| 50% | 32 | 12 | 20 | 0.2550 / 0.2534 |
| 75% | 1,056 | 762 | 762 | 0.2011 / 0.2525 |
| 87.5% | 3,107 | 2,685 | 2,685 | 0.1216 / 0.2513 |

At equal odds there was no true majority. The filter still let 32 results through, and pooling gave lower error overall. A separate control kept stress unchanged during small changes for one cue. On 809 episodes with both readouts for that cue, frequency matched 620 outcomes and magnitude matched 189.

[Research on African greys](https://pmc.ncbi.nlm.nih.gov/articles/PMC5028759/) measured corticosterone metabolites in droppings. Our stress variable has no calibration to those measurements. The simulation tests a memory of body readings. It changes no mood or decision.

## When the pace of change shifts

[The previous estimate](#what-the-last-sighting-adds) kept trusting an old pattern. We added a [shorter memory](src/SightChanges.cs) that asks how often a detection changed to a miss or a miss to a detection. It pools both directions within one word, position and detector class. Its evidence halves every four hearings of that word, including the gap before the next prediction. An old camera response keeps its original hearing time.

The two estimates are frozen before scoring. The shorter one gains weight when its departures from the longer one predict the latter’s errors. We subtract the strongest positive contribution from that sum and divide by the full sum of squared departures plus 0.25, limiting the weight to [0, 1]. One helpful observation cannot activate the correction alone. Only aggregate values persist. The [panel](src/CareReading.cs) compares errors on the same observations. No action depends on the score.

**[Irregular encounters](tests/IrregularSightChecks.cs).** In each replay we randomly interleaved two familiar words in both positions, with a new companion every time. Each of the four streams could change independently. We scored the last 120 of 240 encounters while learning continued, using 32 new seeds after exploratory runs. Each row gives mean squared errors over 3,840 detections or misses. Lower is better. The last two controls draw the result independently of its predecessor.

| Probability of change before and after the midpoint | Previous estimate | Short only | Mix without discount | New mix | Replays beating previous estimate |
|---|---:|---:|---:|---:|---:|
| 95% → 5% | 0.1706 | 0.1110 | 0.1405 | **0.1534** | 32/32 |
| 5% → 95% | 0.3147 | 0.1142 | 0.1593 | **0.2040** | 32/32 |
| 95% → 95% | 0.0624 | 0.0708 | 0.0625 | **0.0622** | 24/32 |
| Independent, 50% detected | 0.2553 | 0.2729 | 0.2578 | **0.2560** | 7/32 |
| Independent, 5% detected | 0.0505 | 0.0941 | 0.0525 | **0.0507** | 0/32 |

In the first 24 encounters after changes became more frequent, the previous estimate scored 0.3903, the new mix 0.3685 and the short trace alone 0.2687. Keeping the strongest contribution gave the mix 0.3414 but raised its error on both independent controls. With rare independent detections, the new mix **never beat the previous estimate**. In the [earlier fixed-order replay](tests/SightTransitionChecks.cs) with fewer changes, error fell from 0.1898 to 0.1765. Ignoring the preceding result still did better at 0.1465.

These are software settings and synthetic detector outcomes. [Research on reversal learning](https://pubmed.ncbi.nlm.nih.gov/29656091/) in two other parrot species measured behaviour in colour discrimination tasks. It supplies no time constant for this model or evidence of word comprehension in Jako.

## What the last sighting adds

In the [earlier replay](#a-familiar-word-in-a-changing-pair) each block of four trials contained the two familiar words in both positions, always with new companions. Swapping the word association every block made the detector result alternate for each familiar word in each position. The model never sees the block number or the schedule.

The [new memory](src/SightTransitions.cs) compares two detection rates on the same trials. One groups outcomes by whether the preceding eligible pair for that word and position had a detection. The other ignores that distinction. Their difference can adjust the earlier estimate when it has helped predict errors in **both** the earlier estimate and the ungrouped rate. The gain discounts scattered evidence. This filter has no statistical significance interpretation.

We freeze the comparison at decoding. If the preceding result was missing, unresolved or still pending, we keep the earlier estimate. An old camera response cannot replace a newer result. The last detection flag stays within the session and camera series. Only aggregate counts and weighted sums persist. [The panel](src/CareReading.cs) compares the two estimates on matched observations. The calculation issues no commands.

| [Synthetic mapping](tests/PairedSightChecks.cs) · first 96 observations | Earlier mean squared error | With the preceding result |
|---|---:|---:|
| Swap every four observations | 0.2652 | 0.0853 |
| Swap every eight observations | 0.2643 | 0.2643 |

The second pattern needs more history. The same previous result can precede either outcome. The table includes the initial observations before any predecessor was available.

**A change in how often the association flips.** In [16 additional sequences per condition](tests/SightTransitionChecks.cs) the mapping flipped with probability 0.95 at each block boundary during the first 96 observations. We scored the following 96 while learning continued. The last column uses the conditional rate by itself.

| Later flip probability | Earlier estimate | Adjusted estimate | Conditional rate |
|---|---:|---:|---:|
| 0.95 | 0.2529 | 0.0518 | 0.0390 |
| 0.50 | 0.2486 | 0.2689 | 0.3482 |
| 0.05 | 0.1465 | 0.1898 | 0.3820 |

When flips became rare the adjustment lost to the earlier estimate in all 16 sequences. A relationship that had been reliable kept influencing the estimate for too long. Even with frequent flips the simpler conditional rate beat the adjustment.

[Van Horik and Emery](https://pubmed.ncbi.nlm.nih.gov/29656091/) studied reversals in colour discrimination in two Neotropical parrot species. Our exercise asks how earlier experience carries over to new examples, a question also raised by [*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20). It tests detector predictions in software. It provides no species-specific estimate of cognitive flexibility in African greys.

## A familiar word in a changing pair

In one replay the camera detector kept reporting the same alternating sequence of misses and hits. We changed which familiar word went with each result. A new companion word appeared every time. Could the model pick up a reversal without any change in the overall detection rate?

[Paired sight memory](src/PairedSight.cs) keeps separate evidence for the familiar word coming first or second. For each eligible object class it compares the [earlier estimate](src/SoloVision.cs), the detection rate across previous pairs in that position, a recent rate, and the rate in the opposite position. Each rate starts with half a hit and half a miss. Until there is evidence for it, a candidate uses the earlier estimate. The four weights are proportional to exp(−2 × discounted squared error).

The recent counts have a half-life of four independent hearings of the familiar word. For the errors it is 32. We align contributions to the latest resolved hearing using their original hearing numbers. A late camera result never acquires the weight of a newer event. The estimates stay frozen from decoding to scoring. Missing observations and unresolved classes add no result. These are engineering choices. Old records supply no invented sequence.

| [Synthetic replay](tests/PairedSightChecks.cs) · mean squared error | Earlier estimate | All pairs in this position | Recent pairs | Adaptive mix |
|---|---:|---:|---:|---:|
| First 96 companions | 0.0537 | 0.0123 | 0.0226 | 0.0169 |
| Next 96 with the mapping reversed | 0.4554 | 0.5050 | 0.0876 | 0.1215 |
| Last 96 with the mapping restored | 0.1901 | 0.1707 | 0.0876 | 0.0876 |
| Separate run, mapping flips every four encounters, first 96 | 0.2589 | 0.2820 | 0.3276 | 0.2652 |

**Where the mix loses.** In 12 randomized replays with 80% agreement we reversed the mapping after 96 encounters and measured the next 96. The mix beat the earlier estimate in all 12, but its mean error of 0.2282 exceeded the recent rate’s 0.1948. With chance agreement the mix beat the earlier estimate in only 3 of 12. The constant 0.5 estimate scored 0.2500, better than the mix at 0.2555.

[The panel](src/CareReading.cs) averages class errors within each observation and gives each observation equal weight. It compares detector results around speech, including possible sightings before decoding. The model stores no new recording or companion identity in these statistics and sends no actions to the bird.

The question about context draws on [*The Alex Studies*, chapter 14](https://ereader.perlego.com/1/book/1812692/20) and [Pepperberg and Wilcox on learning colour labels for previously named objects](https://pubmed.ncbi.nlm.nih.gov/10994837/). Our detector comparison cannot establish label comprehension in a grey parrot.

## When stress and fatigue change together

Imagine a sound followed by stress and fatigue rising together on one occasion and falling together on another. After a different cue they move in opposite directions. Averages for each reading can cancel out. Can the memory still learn the relationship?

[Body memory](src/BodyCoupling.cs) now keeps the product of two changes from **the same episode** for each of the 21 pairs of its seven readings. Each change is the initial squared level minus the final squared level. A positive product means the changes had the same sign. Larger changes carry more weight. The [panel](src/CareReading.cs) can show the strongest supported pattern. It gives no instruction to act.

At cue onset we freeze the estimates. For each later outcome we compare the squared error with the best of five alternatives on that episode. These are zero, the other cues’ estimate, the product of the cue’s two separate means and [two estimates using the starting body readings](src/BodyContext.cs) at choice. One multiplies two predictions. The other predicts the product directly. We score before updating. The display checks the spread of both the product and the error advantage. These are model filters, with no guarantee against false positives across 21 pairs.

| [Synthetic history](tests/BodyCouplingChecks.cs) | Episodes showing the relationship out of 3,520 |
|---|---:|
| The cue alone reveals the relationship | 3,520 |
| Both cues precede the same relationship | 0 |
| The signs vary independently | 0 |
| Starting thirst reveals the relationship | 0 |
| Two starting levels reveal the individual signs | 0 |
| Two starting levels together reveal only the relationship | 0 |

Each row counts the last 220 events in 16 sequences of 320. No individual direction passed the display checks. In the thirst example, multiplying two separate body predictions gave a mean squared error of 0.000812. Predicting the product directly brought the error below 0.000000000001. The cue offered no measurable improvement.

**A limit on transfer.** The distinction between familiar and new examples in *The Alex Studies* and [Pepperberg’s study with Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated a separate check. We halved both changes from 0.18 to 0.09 in magnitude. In 64 probes without further learning the sign was correct every time, but the predicted product was four times too large. These artificial signals cannot establish what an African grey feels. Earlier records supply no invented pairings.

## Which foot takes the first load?

The [flight model](src/BirdMotion.cs#L482-L514) assigns the left foot the earlier contact phase. The [two phases](src/FlightMotor.cs#L127-L128) are 86.5% and 88.7% of the flight. On a two-second path the gap is **44 ms**. We found this while asking whether the preceding leg signals could predict the left foot’s share of pressure at the first positive reading.

We ran [all 20 directed routes](tests/HockReturnChecks.cs) between five local stations once each. One observer saw every frame. The other saw every fourth frame of the **same motion**. Both clocks started at flight phase zero.

| Sampling | First return of load, timed from flight start | Left share | Examples per route |
|---|---:|---:|---:|
| 40 Hz | 1.750 s | 100% in every case | 1 |
| 10 Hz | 1.800 s | 96.98–97.94% | 1 |

At 40 Hz the average alone predicted every outcome after the first. The later reading at 10 Hz already included pressure on the second foot. These runs give no evidence of a learned preference or of what happens beside Juli. [Pacific parrotlet landing experiments](https://pubmed.ncbi.nlm.nih.gov/31385573/) measured motion and forces separately. They do not establish this order or interval for African greys.

**What learns.** After a measured load disappears, the [session memory](src/HockReturn.cs) compares opening and closing relay counts from the [two legs](biology.md#a-leg-signal-in-flight). Every completed 250 ms without measured pressure supplies a new forecast. The cue is the left opening count minus closing count, less the corresponding difference on the right. A late frame can deliver a forecast but cannot add pulses beyond its boundary. Only the last forecast issued before pressure returns can earn one update. A later valid frame confirms the outcome. Missing measurements interrupt the episode.

The [panel](src/CareReading.cs) compares a weighted mean with a linear fit using the same history. Each confirmed example retains 95% of the previous weight. The slope has a unit ridge penalty. When the signal or outcome lacks variation, the panel flags the limitation. This calculation sends no movement command.

**A separate transfer check.** Following the question of transfer in *The Alex Studies* and [Pepperberg and Brezinsky’s study](https://pubmed.ncbi.nlm.nih.gov/1935007/), we reserved a new combination for the first forecast after 64 synthetic examples. Initially one joint changed by ±10° from 90° and the other stayed still. The left share alternated between 34% and 66%. In the new pair both joints changed by 8° in opposite directions, with shares of 26% or 74%. We tried both assignments and both signs.

The average missed by 23.59–24.41 percentage points. The joint forecast missed by about 0.08 points when the constructed relationship held and **47.92 points** when reversed. In a separate reversal using the original movements, the mean was closer for 14 returns and the joint forecast for the following 22. These are properties of a constructed learning problem.

## Where the claws meet the bark

Moving the whole bird sideways carried the feet along as if the branch were straight. A bend could put the tips of the claws inside the wood. The [standing pose](src/ShiftedSoles.cs) now keeps the displaced hips and the sideways position of each foot. It fits each foot to the local height, depth and radius of the home branch.

In [36 simulated layouts](tests/ShiftedSoleChecks.cs), we checked the same correction with and without neck contact fitting. In **all 72 comparisons** at least one claw vertex lay inside the modelled wood before fitting. After fitting we found **zero** such vertices. We also checked both leg lengths, toe attachment and the two contact shadows. Vertex samples cannot rule out every possible intersection between surfaces.

The [rig](src/Plumage.cs) applies both legs together. On a [separate grid of 250 poses](tests/BarkReachChecks.cs), it accepted 234. In 11 only one leg reached, and in five a claw extended past the cut end. [Blocking just one foot](tests/BarkPlacementChecks.cs) also kept both legs in their original pose. The visible and shared meshes use the same joint transforms.

A fitted stance supplies no pressure measurement. The [six long shifts](#a-long-slide-on-a-curved-branch) persisted when we fitted the feet only after placement. These checks cover standing geometry. Flight and landing in a live session remain unverified.

## Can the neck alone clear the wing?

In the [six long shifts](#a-long-slide-on-a-curved-branch), even a lower bound on the displacement needed to clear the wing along the curved perch exceeded the existing neck limit.

| Display scale | Straight line | Curved branch | Model limit |
|---|---:|---:|---:|
| 1× | 3.44 px | 6.00–8.99 px | 5.37 px |
| 2× | 6.87 px | 12.05–18.14 px | 10.75 px |

We held the projected wing and the orientation of the head fixed. For the crown and bill separately, the [calculation](src/HeadContact.cs) starts from the unloaded head. Along each straight section, the distances to the contact boundaries vary linearly. We check the ends and every point where two distances exchange order. The largest of the separate requirements is a lower bound because the head and bill must clear the wing together. Passing this test alone cannot establish that a path is possible. [512 geometries](tests/NeckAfferentChecks.cs) also checked the bound against fixed positions, reversed travel and subdivided sections.

In all six [simulated scenes](tests/ShiftedSoleChecks.cs) the applied offset was 0.03437 model units upwards. Over 75 ms the [neck circuit](biology.md#a-signal-from-the-neck) recorded five arrivals and one relay pulse in each scene. The larger hypothetical offsets never entered the circuit. We then [checked both legs before placement](#a-shorter-slide-on-the-home-branch).

## A long slide on a curved branch

In the original calculation, the [perch solver](src/RoomTravel.cs) can move a planted body sideways to clear a persistent wing rectangle. We replayed [36 synthetic layouts](tests/ShiftedSoleChecks.cs) with the projected body and the normal neck contact calculation. We varied the camera elevation, display scale, direction and how far the wing extended. We checked the position one horizontal pixel closer to the original grip on the same side.

| What happened at that closer position? | Cases |
|---|---:|
| The torso still overlapped the wing rectangle | 18 |
| The head still overlapped it | 12 |
| The position was clear. The path check rejected it | 6 |

All six came from one direction at 13° elevation. The correction reached **180 pixels at 1× and 381 physical pixels at 2×**. In each case the shorter path took the bill through the projected wing. The selected endpoints rounded to the same height, so the straight line cleared it. Following the bends of the branch between those same pixels put the bill back inside the rectangle in all six cases, and the crown in four.

The [path comparison](src/RailTrace.cs) holds the neck and wing fixed and checks every segment of the branch profile. It uses [separate outlines for crown and bill](src/HeadContact.cs). The [leg calculation](src/LegProjection.cs) found no extra leg crossings between clear endpoints in these 36 straight translations. A [separate narrow strip](tests/LegProjectionChecks.cs) did catch a leg only in the middle.

These are possible paths in a screen projection. We did not observe a live flight or measure pressure. The panel reports the difference without changing the route, grip or decisions. We later checked [the neck limit](#can-the-neck-alone-clear-the-wing).

## When the detector stays quiet

A detector reported the same object category in all 16 clear windows for an isolated word X and in none of the 16 for Y. Previously only X could contribute an object estimate when heard with a new companion. [The visual association model](src/SoloVision.cs) now gives Y a lower estimate too. Starting from a pooled rate of 1/2, shrinkage gives 5/6 for X and 1/6 for Y. The estimates concern detection around speech. An object outside the field of view could still be present.

A missing camera window supplies no evidence. For an unresolved glimpse, we check the extremes. Would the sign of the difference survive if all unresolved glimpses for Y were hits and all others were misses? What if we reversed those assignments? A tie or reversal withholds this comparison. The first isolated detection later joins the existing error history. It cannot change a prediction already waiting for camera data.

[An exhaustive check](tests/SoloContrastChecks.cs) covered all 315 ways of dividing four windows for one word and five for other words into detections, clear misses and unresolved views. The sign held in 65 cases each way. This admitted 34 previously excluded cases with zero detections and withheld 76 comparisons that depended on how the uncertain views resolved.

We then held the isolated history fixed and varied the detector result across 96 new companions per condition. Lower mean squared error is better. The combined estimate also uses earlier errors for the word’s position and [transfer from the other position](#one-word-with-a-new-companion).

| Detection in pairs containing Y | Pooled | Y alone | Combined |
|---|---:|---:|---:|
| Never | 0.2500 | 0.0278 | 0.0408 |
| Half the time in each position | 0.2500 | 0.3611 | 0.2556 |
| Only when Y came second | 0.2500 | 0.3611 | 0.1586 |
| Always | 0.2500 | 0.6944 | 0.2581 |

When the association reversed completely, the combined estimate still trailed the pooled rate. [Pepperberg studied how Alex reported the absence of similarity or difference between objects.](https://pubmed.ncbi.nlm.nih.gov/16812572/) Our simulation tests a narrower question about missing visual evidence. It establishes no concept of absence and does not select speech or movement.

## When the clearest cue precedes no change

The [sensory trace](src/SensoryCircuit.cs) gives more weight to salient events with short delays from cue to choice and from choice to outcome. For each of seven body readings, [body memory](src/BodyOutcomes.cs) now keeps a second score. Both scores use the same forecasts fixed at onset, the same later measurement and the same decay of 0.95 per scored encounter. Both compare the cue against the better of predicting no change and using the other cues. Only the second score also weights each error difference by sensory credit. The [learning rate](src/AffectiveMemory.cs) stays the same.

In [16 synthetic histories](tests/BodyCreditChecks.cs), each block of eight pairs had one pair with unchanged stress. The other seven shifted the squared stress level by 0.15 in opposite directions for the two cues. We assigned weight 1 to one pair and 0.08 to the rest to isolate the effect of where the weight falls. Each history had 320 pairs. We counted forecasts after the first 100 pairs. An unchanged outcome counted as a miss for either direction.

| Pair given full weight | Correct directions among displayed forecasts | Correct directions among forecasts also supported by the second score |
|---|---:|---:|
| Unchanged pair | 6,130 / 7,010 | 18 / 86 |
| Next pair in the block, wrapping at the end | 6,160 / 7,040 | 6,160 / 7,040 |

Using the second score to select forecasts would discard 6,112 correct directions in the first case. The delay to the next outcome is still unknown at onset. The [panel](src/CareReading.cs) keeps the original directions and flags sensitivity to timing and salience when the weighted advantage is unclear after more than two effective observations. Older saves start accumulating this evidence on the next scored encounter. This is a check on a simulated stress signal. It changes no action or mood.

## A different pattern on the same feet

[In Pepperberg’s study with Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/), some object pairs were outside the training set. We borrowed the question of transfer to a new example. [Our comparison](biology.md#first-forecast-on-a-different-grip) concerns simulated pressure. It establishes no concept learning or African grey physiology.

Across three [synthetic pressure curves](tests/GripForecastChecks.cs), each of 96 forecasts per curve agreed within 10⁻¹⁰ at 20 Hz, 100 Hz and an irregular schedule with eight readings of every frame. The schedules preserved each change of slope. Irregular readings supplied the boundary values 17 ms late through interpolation, leaving 233 ms until the next boundary. A change hidden between readings could still be lost.

## Which frame made the ripple?

The [renderer](src/FeatherRenderer.cs) used to sample the water and foot shadows before [desktop placement](src/Habitat.cs) finished. A correction could leave the shadow on the old patch of wood for one frame. In [36 simulated wing overlaps](tests/ShiftedSoleChecks.cs), both shadows were visible at the start of every case. The number of corrections with a lingering shadow fell from 36 to 0. This measures a drawing error. The underlying sideways displacement still occurs.

The [water surface](src/PerchFurniture.cs) now receives the same final beak tip as the bill sensor, once per pose. In [three separate scenes](tests/PlacedFurnitureChecks.cs), the first ripple in a control marked the frame to inspect. Shifting a second beak clear of the bowl on that frame left the water still. Bringing a third back into the water produced a ripple immediately. We also compared all 855 water vertex heights per scene at the input to the visual system. This checks the geometry before visibility and recognition. The checks leave the water quantity and the bird’s choices intact.

## When the combination predicts stress

In a [synthetic example](tests/BodyProductChecks.cs), stress eased when thirst and fatigue were both high or both low. It rose when one was high and the other low. A sensory cue always predicted the direction. Each body reading alone was ambiguous. Even adding their separate contributions missed the pattern.

[Body memory](src/BodyOutcomes.cs) now compares the cue against a [second pooled model](src/BodyContext.cs) with the seven squared starting levels and all 21 products of two different levels. The model learns the coefficients from experience. It freezes them at cue onset, uses starting measurements at choice and scores the prediction before learning the outcome. The previous comparisons remain in use. The new one can only withhold a forecast from the panel.

| Relationship of the two starting levels to the outcome | Forecasts passing the earlier comparisons | Also passing the new one |
|---|---:|---:|
| Together they always predict direction | 7,040 | 0 |
| They vary independently of the direction | 7,040 | 7,040 |
| They predict direction with probability 0.8 | 7,040 | 7,040 |

Each row covers 32 sequences of 320 events, counting the last 220 in each. The cues and stress outcomes were identical across rows. The first row leaves no way to separate the cue from the body pattern. No causal inference follows from these counts.

Following the distinction between familiar and new examples in *The Alex Studies* and [the relative size study](https://pubmed.ncbi.nlm.nih.gov/1935007/), we also froze each first-row fit and tried four new combinations without learning from them. At squared levels 0.41 and 0.59 instead of 0.32 and 0.68, the linear estimate matched the constructed direction in 65 of 128 probes and the product estimate in 128. Its predicted magnitude fell from 0.18 to about 0.045. Getting the sign right does not establish the size of the change.

**Adaptation takes time.** In 32 separate sequences we broke and restored the relationship. After it returned, the old cue forecast still appeared up to 80 times in 320 events. No such forecast remained in the final 80 events of any sequence.

Older saves retain previous scores. Product statistics start with fresh observations. [Research on corticosterone metabolites in African greys](https://pubmed.ncbi.nlm.nih.gov/27672512/) provides no calibration for this simulated stress variable. This calculation changes neither mood nor decisions.

## What fits between the feet?

This earlier comparison evaluated a proposed grip on copies. The [standing pose now uses that geometry](#where-the-claws-meet-the-bark) when both legs pass the checks.

A rectangle around two legs includes the gap between them. The [new observer](src/LegProjection.cs) compares the projected triangles of each leg, toes and claws with the obstacle rectangles saved at a correction on the home branch. A shared edge has zero area. When both legs can reach opposing sides of the wood, the panel compares three placements using the same pose and obstacles.

| Placement | Cases with at least one leg overlapping a screen obstacle |
|---|---:|
| Previous offset | 12 / 36 |
| Displayed offset | 0 / 36 |
| Feet fitted separately to the bark at the shifted hips, calculated only | 0 / 36 |

We ran the [same 36 synthetic cases](tests/ShiftedSoleChecks.cs) twice. The solver used a simplified body first, then the projected WPF body parts. Both runs gave the totals above. Other body parts can account for a correction. The table covers endpoints only. In [separate controls](tests/LegProjectionChecks.cs), a strip caught just one leg in the alternative placement, and an obstacle in the gap crossed only the bounding rectangle. The projected bounds agreed with WPF at three camera angles and three scales.

[Pacific parrotlet landing experiments](https://pubmed.ncbi.nlm.nih.gov/31385573/) measured foot movements and forces separately. Our comparison is purely geometric. It provides no force measurement, depth test or calibration for African greys. The observer never moves a foot or supplies a pressure signal.

## One word with a new companion

Can a visual association learned when a word was heard alone help the first time that word is heard with another? [Chapter 14 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) and [work on joint attention in grey parrots](https://pubmed.ncbi.nlm.nih.gov/8858848/) prompted a narrower test of how context affects prediction. Our detector reports support no conclusion about understanding a label.

[The new memory](src/SoloVision.cs) counts complete, timed one-word observations separately. A confirmed sighting counts once. An isolated glimpse leaves that class unresolved. A complete empty view counts as a negative detector result. The model learns from a two-word example only when the companion has its first independent hearing. It keeps totals for each position without saving the sequence in this trace.

At decoding, the model freezes three estimates for each eligible object. The first uses all isolated words. The second uses the familiar word, discounted for limited evidence. The third uses earlier pairs with the familiar word in the opposite position to scale the difference. The combined estimate weights the three by the exponential of their negative cumulative squared errors in the current position. Only a later score can change those weights. The comparison covers the observation window around speech, so a sighting may already have occurred before decoding.

[In the replay](tests/SoloVisionChecks.cs) the detector confirmed the object in all 16 isolated X windows and none of the 16 Y windows. We then used 96 new companions in each condition. Lower mean squared error is better.

| Object in the paired windows | All isolated words | X alone | Opposite position | Combined |
|---|---:|---:|---:|---:|
| Always | 0.2500 | 0.0278 | 0.0487 | 0.0408 |
| Half the time in each position | 0.2500 | 0.3611 | 0.2500 | 0.2556 |
| Only when X came first | 0.2500 | 0.3611 | 0.4444 | 0.1586 |

Only the last condition favoured the combined estimate. Position can even make transfer misleading. Eight additional cases through the camera queue distinguished a missing stream from an empty view at both decoder delays. Older records start without isolated-word evidence. These estimates have no path to speech or movement selection.

## When thirst also predicts stress

**Correction.** In [the earlier example](tests/BodyOutcomeChecks.cs), the sound always coincided with high initial thirst and the face with low initial thirst. Stress then fell or rose. Looking at initial stress alone made the cue look informative. Thirst predicted that same direction. Those observations cannot separate the two explanations.

[Body memory](src/BodyOutcomes.cs) now compares the cue with a [joint prediction](src/BodyContext.cs) using the initial levels of hunger, thirst, fatigue, sleep pressure, social need, stress and feather sensation. The model learns a linear relationship between squared levels across all cues. It freezes the coefficients at cue onset, uses the body readings at choice time and scores both predictions before learning the outcome. The joint comparison supplements the existing controls. The panel withholds a direction when the cue has no reliable advantage.

We [replayed the same cues and stress changes](tests/BodyContextChecks.cs) with different starting conditions. Each row counts displayed stress forecasts across 64 synthetic sequences, with 220 scored events per sequence after the first 100. The two columns differ only in which comparisons the forecast must pass.

| Information present at the start | Earlier controls | With joint comparison |
|---|---:|---:|
| Thirst and fatigue each reveal the direction | 14,080 | 0 |
| Their squared levels together reveal it | 14,080 | 0 |
| Both vary independently of the direction | 14,080 | 14,080 |

In the last row every displayed direction matched the constructed outcome. The cue was perfectly predictive by design. These counts measure how the display filters competing explanations. They do not measure a parrot’s emotional accuracy.

**What happens when the relationship changes?** In 64 separate sequences we broke the association between the starting levels and the cue, then restored it. The cue forecast appeared in all 5,120 events across the final 80 observations of the middle phase and none of the last 5,120 in the final phase. Adjustment took time. In one sequence the panel still allowed 86 forecasts during the 320 events after the relationship returned.

Older records retain the previous scores. The new comparison learns only from subsequent observations. This change leaves mood, choices and motion untouched. The [African grey study of corticosterone metabolites](https://pubmed.ncbi.nlm.nih.gov/27672512/) provides no calibration for this simulated stress variable.

## One continuous claw

The old claw narrowed to a point halfway along its length, then widened again. [The two pieces](src/Plumage.cs) now share a ring at the bend. The same taper appears in the desktop view, the visual input and the shared 3D scene. The toe paths and pressure signals keep their existing definitions.

We checked [119 positions on the home branch](tests/ClawProfileChecks.cs) with each foot at three grip settings. Each row counts single-foot poses with at least one hit among the four claws.

| 714 static poses | [Earlier profile](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/a35d2ffba5e9d299a57eccac906033bd54d55f26/jako-juli/jako) | Joined profile |
|---|---:|---:|
| A claw triangle crosses the drawn bark | 209 | 0 |
| A claw vertex lies inside the mathematical surface | 225 | 0 |

Another 130 samples cover opening and closing over sloped supports. The joint centres and the two edges of the seam agree within 10⁻¹² model units. These checks do not cover coplanar contact or every instant between samples.

**Sideways displacement is still an open problem.** In [239 shifted poses with both legs in reach](tests/BarkReachChecks.cs), 214 still had a claw vertex inside the wood. That count fell to zero only on copies fitted separately to the bark. The calculation does not reposition Jako.

[Pacific parrotlet landing data](https://pubmed.ncbi.nlm.nih.gov/31385573/) motivate examining the toes and claws at contact. We chose the taper for this model. Its dimensions have not been measured in African greys.

## Can both legs reach the wood?

The results below refer to the [earlier claw profile](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/a35d2ffba5e9d299a57eccac906033bd54d55f26/jako-juli/jako).

Two toes can appear to straddle the branch even when the leg would have to stretch beyond its length. [The reach estimate](src/BarkReach.cs) keeps the rendered hips and the lateral position of each foot fixed. It rebuilds the toes on copies at the local bark height, depth and radius. Both leg segments must keep their lengths. Only then do we check for possible pressure on opposing toes. The panel separates this estimate from the observed pose. A missing measurement still provides no evidence to the sensory network.

All [36 earlier synthetic corrections](tests/ShiftedSoleChecks.cs) allowed both legs to reach in that calculation. The earlier count of 5 out of 36 describes the geometry actually rendered. We did not apply the alternative to the bird.

Following the distinction in *The Alex Studies* and [Pepperberg and Brezinsky’s work on new examples](https://pubmed.ncbi.nlm.nih.gov/1935007/), we kept the [next 250 geometries](tests/BarkReachChecks.cs) separate. They cover five starting stations, five other camera inclinations and five new offsets in both directions. **Both legs reached in 239 cases. Only one reached in 11.** This checks a geometric constraint, with no inference about the bird’s intelligence.

We inspected vertices of both rigid claw pieces on each toe in the 239 paired cases. Refitting reduced the deepest intrusion in 238 cases. The maximum over the grid fell from 0.09734 to 0.00232 in model units. All 239 retained some overlap. Vertices beyond a cut end were excluded in five cases. The calculation samples the analytic bark surface and cannot establish collision-free motion between poses.

[Pacific parrotlets use their toe pads and claws differently during contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). We check them separately for that reason. The segment lengths and pressure estimates belong to Jako’s model. We have no equivalent African grey measurements.

## Where the feet meet the branch

A sideways correction can move the whole bird along the image of the branch. The wood also curves in depth. In one synthetic encounter the bird shifted 62 pixels left at a camera elevation of 21°. The same toes went from 24 sample points near the bark to five. Four more points were deep inside the wood.

The [new readout](src/ShiftedSoles.cs) compares two placements of the same pose on the home branch. It checks the rounded desktop translation against the rendered 3D transform. Each foot has four toes with three sampled segments each. We compare the radial gap at each midpoint with the segment radius. Points farther inside than one radius count as deep. An opposed foot has a surface sample on each side of the branch. The foot panel reports these estimates separately from pressure. Missing pressure stays unknown.

[36 WPF cases](tests/ShiftedSoleChecks.cs) combined two directions, two display scales, camera elevations of 13°, 21° and 29°, and three overlapping wing positions. A synthetic outline persisted across two reports. The renderer supplied the pose and the curved home branch. We also computed two alternatives along the viewing direction with identical screen coordinates.

| Placement | Near surface out of 864 | Deep inside | Both feet opposed out of 36 |
|---|---:|---:|---:|
| Rendered after correction | 236 | 185 | 5 |
| One depth based on both palms | 590 | 5 | 34 |
| Separate depth for each palm | 621 | 0 | 31 |

The last two rows exist only in the test. The common depth missed opposing contact twice at double scale. Separate depths removed the deep samples but lost opposing contact in five cases. Neither calculation checks leg reach, forces or the entire mesh. The result identifies a possible source of visible slipping during a stationary correction. It does not explain a particular flight.

[Pacific parrotlets adjusted their toes and claws on contact with different surfaces](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/). That comparative study motivates checking the contact itself. The 24 sample points and geometric criteria are simulation choices. We have no corresponding African grey measurements.

## What did the starting level already predict?

**Correction to our first test.** Every time thirst was high it fell, and every time it was low it rose. The cue could predict all 14,080 directions in one condition. So could the starting level alone. That result cannot show what the cue added.

[Body memory](src/BodyOutcomes.cs) now fits a separate line for each of the seven needs, pooling all cues. It predicts the final squared level from the initial squared level. With constant inputs it uses the mean final level. The coefficients and cue forecast freeze at sensory onset. The comparison uses the initial reading at the time of the choice. Both predictions face the same later reading before either model learns from it. The panel requires a reliable reduction in squared error over this additional comparison. Older records keep their sensory traces and start with no comparison scores.

[Replays](tests/BodyOutcomeChecks.cs) kept the same cue order and changes in squared load. Each cell below covers 64 streams of 220 scored events after 100 initial observations each. The figures count eligible thirst forecasts, with correct directions in parentheses.

| Starting levels | Perfect cue | 80% association | Random outcome | Common trend |
|---|---:|---:|---:|---:|
| Reveal the direction | 0 | 0 | 0 | 0 |
| Fixed | 14,080 (14,080) | 1,970 (1,588) | 4 (2) | 9 (8) |
| Alternate independently | 14,080 (14,080) | 1,945 (1,565) | 4 (2) | 9 (8) |

The two rightmost controls still produce occasional spurious forecasts. A linear comparison cannot rule out every confound.

Following the distinction in *The Alex Studies* and [Pepperberg and Brezinsky’s relative size study](https://pubmed.ncbi.nlm.nih.gov/1935007/), we also separated first encounters from further learning. At two unseen starting levels the earlier cue forecast got the direction of thirst wrong in two of four combinations. The single-need comparison withheld all four thirst indications but retained the stress forecast. The [joint comparison](#when-thirst-also-predicts-stress) also withholds the stress forecast. This synthetic exercise tests attribution. In 128 paired choices the action and random state stayed identical.

## Two needs at once

Thirst can ease while fatigue rises. A single score can hide both changes. [Body memory](src/BodyOutcomes.cs) retains increases and decreases separately for hunger, thirst, fatigue, sleep pressure, social need, stress and feather sensation. Earlier affect records stay intact. The model learns the new channels only from subsequent observations.

The model freezes its forecast at sensory onset and needs valid body readings bracketing its own choice. Repeated frames add no extra experience. To appear in the panel, a direction must beat both no change and the pooled forecast from other cues on the same later outcomes. The display also checks the spread of the readings. This path supplies no motor commands.

The [original replay](tests/BodyOutcomeChecks.cs) reproduced the opposing changes. Its starting levels also revealed the direction. The comparison above separates these effects.

[Costa et al. (2016)](https://pubmed.ncbi.nlm.nih.gov/27672512/) reported an association between feather damaging behaviour and corticosterone metabolites in African greys. The simulation’s feather sensation does not measure that behaviour. Its stress variable has no hormonal calibration. The seven channels and confidence criteria are engineering choices.

## Moving without a step

[Grip memory](src/GripContinuity.cs) tracks the distribution of pressure across 24 pads while both feet bear weight on the same support. Each foot needs measurable pressure on opposing toes. The previous pattern predicts the next sample. Elapsed time sets the rate of adaptation, so replaying the same frame adds no weight. The 250 ms time constant is an engineering choice.

At a position correction, the panel compares the last valid measurement before the gap with the first valid measurement afterward. It [scores the earlier forecasts separately](biology.md#when-the-feet-disagree-with-memory). Each side can be at most 125 ms away. Contact during the gap remains unknown. The comparison lasts for this session and supplies no input to target choice, stepping or flight.

[Pressure checks](tests/GripContinuityChecks.cs) · [Bowl and wing boundaries](tests/NamedContactChecks.cs)

## Two measurements, one landing

A quick first grip and a small load on the other foot can point to different landing times. [GripCoordination](src/GripCoordination.cs) now compares a forecast based on both signals with forecasts made from each one alone. They use the same confirmed contacts. The model scores each forecast only after a stable grip. If the cues always vary together, it cannot separate their effects and withholds the combined forecast.

In [controlled replays](tests/GripCoordinationChecks.cs) we deliberately made the delay depend on both inputs. After 64 examples, the mean absolute error across four previously unseen combinations was **0.453 ms**, compared with **14.300 ms** for the earlier estimate. With independent random delays across 32 runs of 384 examples each, the combined forecast never earned trust. These are tests of the estimator. They give no evidence of improved live landings. The panel reports which cues contributed, with no route from this prediction to movement or destination selection.

## Can pressure predict the second grip?

At 65% closure of the leading foot, how much pressure does the other foot already carry? [GripLoadTiming](src/GripLoadTiming.cs) compares two estimates of the time left until both feet grip. The first uses timing alone. The second uses the share of pressure on the trailing foot. Both predictions precede the outcome. A stable grip must confirm the landing before either receives a score. A change in the sign of the relationship clears the evidence for using pressure.

In a [controlled replay](tests/GripLoadTimingChecks.cs) we deliberately made the interval depend on pressure and kept the early movement identical. After 48 examples, mean absolute error across **two new pressure levels** fell from 18.857 ms to 0.600 ms. Both started from the same saved state. This measures interpolation in that constructed example. We still need to learn whether the signal helps during ordinary landings. The estimate can be read in the observation panel. It cannot change a foot position or pick a destination.

## When both feet take weight

The [foot sensors](src/PerchContact.cs) sample 12 pads on each foot. After both feet leave the wood, the [new timing memory](src/GripInterval.cs) measures how long the leading toes take to close from 25% to 65%. It then predicts the remaining interval until **both** feet are at least 90% closed and carry pressure on opposing digits. The reading needs another 50 ms of uninterrupted support. These thresholds define a simulation measurement. They have no calibration against a living bird.

After four completed examples the estimator can use the average delay. It compares this forecast with one scaled by the current closing time, freezing both before the outcome. The second estimate gains weight only if it consistently improves absolute error on later landings. Reversing the relation in the [sensor tests](tests/GripIntervalChecks.cs) removes that advantage. Reading the same frame eight times leaves identical saved statistics. The result is available in the foot panel. It has no connection to destination choice, steering or grip control.

In the [rendered return flights](tests/ChangingClearanceChecks.cs) this interval measured 112–119 ms in six landings across two directions and three frame rates. Six obstructed controls supplied no examples. A live position report alone cannot verify pressure or show what happened between reports.

## Clearance after takeoff

A moving body could enter a flight across the home rail or a return while the motor still used the space measured at launch. In the [paired WPF replay](tests/ChangingClearanceChecks.cs) both runs share the same destination, obstacle and clock. At 0.60 s the top edge rises by 88 pixels. **A** keeps the original arc and first meets the obstacle at 1.16 s. **B** updates the available space and reaches foot alignment at 2.60 s. The plot measures screen distance from the projected foot reference to the chosen grip. A toe pressure reading would be a separate measurement.

![A ends 420 pixels short. B reaches the same point at 2.60 seconds.](crossing-clearance.svg)

Both directions at 17, 25 and 60 frames per second gave six blocked controls and six arrivals with the update. The [clearance calculation](src/CrossingClearance.cs) spreads the missing height over the available horizontal run. It preserves horizontal travel, grip and wing phase. A correction must fit beneath ceilings and within the remaining travel budget. The body and articulated contact checks stay active.

A separate grid varies direction, route, height, lateral offset and report time. Each row has 120 synthetic cases. The last column counts paths left to the existing contact solver. Those cases can still stall.

| Fraction of flight elapsed | Already clear | Adjusted and clear | Left to contact solver |
|---:|---:|---:|---:|
| 12% | 28 | 68 | 24 |
| 20% | 28 | 52 | 40 |
| 26% | 28 | 44 | 48 |
| 30% | 28 | 40 | 52 |
| 34% | 36 | 28 | 56 |

Each accepted curve passed a second sweep over 2,000 intervals. [Timing memory](src/TravelLearning.cs) learns once from the measured remainder of a completed, unobstructed correction. Repeated reports add no flights. The estimate is separate from ordinary flight timing and cannot select a destination. Run `./build.ps1 -Test` on Windows with the [models installed](README.md).

For a separate timing check, we replayed the measured rightward return 64 times at two speeds. We then froze learning and tried two unseen speeds on the same path. From the last frame before correction, predicted times to foot alignment were 1.913 and 2.147 seconds. The first aligned frames arrived at 1.918 and 2.152 seconds. Reading each frame once or eight times yielded identical saved memory and predictions. Transfer to new geometry remains untested.

## When the same pressure comes back

The forecast ends 32 ms after the first rising relay pulse. At delivery, a copy of the foot receives zero pressure until that deadline. Tissue relaxation, membrane resets and signals in transit still count. Each foot learns the weight of this estimate from completed errors, separately for point samples and interval means, and for pressure present or absent at delivery. An interruption discards the pending forecast. The copy cannot move the foot.

In a separate checks build, use `-ChecksFolder <build> -ReleaseEstimate` on [branches](tests/Measure-SupportEdge.ps1) or [point samples](tests/Measure-PressurePoints.ps1). Add `-AdditionalRates` for the extra intervals. Use `-ReleaseTransfer` alone with the build path on branches for [the entry comparison](#first-contact-after-a-change-of-speed). The table shows mean squared error for rows with `CostExamples > 0`.

| Input | Scored | Earlier | No more load | Equal weights | Learned weight |
|---|---:|---:|---:|---:|---:|
| Moving branch | 14634 | 3.897 | 1.380 | 1.498 | 0.982 |
| Six sampling schedules | 2700 | 95.914 | 97.063 | 83.381 | 81.072 |
| Three additional intervals | 917 | 100.820 | 91.664 | 80.662 | 78.401 |
| Changed entry, both factors, immediate | 196 | 5.775 | 0.000 | 1.444 | 0.421 |

On branches the learned estimate improved on the earlier one in 9127 cases and worsened in 199. All 11,382 scored cases with pressure already absent stayed unloaded. A perfect score on those cases cannot tell us what happens if pressure returns.

Following *The Alex Studies* and [Pepperberg's use of new examples with Alex](https://pubmed.ncbi.nlm.nih.gov/1935007/), we kept the first forecast separate from later adaptation. Run [the return check](tests/Measure-PressureReturn.ps1) with `-ChecksFolder <build>`. Each sequence starts with the same 24 contacts. The first forecast is 0.053 in all four. In trials 1 to 16, a second load either stays absent or starts 4.375 ms after the forecast at 0.18, 0.27 or 0.36 m/s. The observed costs are 0, 9.5, 19 and 28.5.

[Trials 17 to 24](biology.md#after-the-pressure-disappears) all have zero remaining cost. In the fastest series the forecast falls from 20.77 to 15.76. The weight on zero further load stays at zero throughout those eight trials. That slow adjustment is a limitation of the model. Reusing the same pressure curves tests adaptation to a change in timing and load. It gives no measure of a bird's conceptual abilities.

## First contact after a change of speed

The [cost estimate](src/HeatWaterBalance.cs) now blends the minimum correction and the separate component corrections described [below](#when-does-a-tighter-bound-help). Each foot learns separate weights for point readings and interval means, pressure present or absent at onset, and whether a new event is already certain. The weight starts at one half. Only complete forecasts whose alternatives differ update it, after scoring. Interruptions discard pending forecasts.

In a separate checks build, use `-ChecksFolder <build> -LearnedCost` with the [branch](tests/Measure-SupportEdge.ps1) or [point](tests/Measure-PressurePoints.ps1) script. For all 18,251 scored cases, the integrated forecasts matched the [earlier replay](tests/Compare-SignalBounds.ps1) within 10⁻⁹. On 14,634 branch forecasts the mean squared error fell from 4.198 with the minimum alone to 3.897. Those sequences helped select the grouping.

Following the distinction in *The Alex Studies* and [Pepperberg's study of Alex with new examples](https://pubmed.ncbi.nlm.nih.gov/1935007/), we scored a changed input on first presentation. The branch script's `-EntryTransfer` starts each probe with the same 24 contacts, of which 23 opened a forecast. A hidden acceleration of ±400 px/s² reverses after 3 ms. Neither its sign nor the outcome is given to the estimator. This tests a numerical forecast, with no inference about concept learning.

| First probe | Scored | Minimum only | Components | Learned |
|---|---:|---:|---:|---:|
| Unchanged | 98 | 7.287 | 7.657 | 7.304 |
| Time only | 196 | 5.883 | 6.660 | 5.925 |
| Speed only | 196 | 7.141 | 7.478 | 7.154 |
| Both | 196 | 5.735 | 6.480 | 5.775 |

These are mean squared errors with immediate delivery. Of 714 probes, 28 had no rising relay pulse. With the same inputs delivered in packets at 21 ms and every 32 ms thereafter, all 686 scored remainders were zero. Pooling them would halve the error. The simple minimum won in every row above.

Run [the phase check](tests/Measure-EntryPhase.ps1) with `-ChecksFolder <build> -Steps 256` for [case 89](biology.md#one-millisecond-later). Moving both contacts together across a single 1 ms bin changed the difference in 96 ms cost. Time alone differed from baseline at 9 offsets, speed alone at 22 and both at 19. These are repeated measurements of one geometry.

## When does a tighter bound help?

Run [the branch](tests/Measure-SupportEdge.ps1) or [point sample](tests/Measure-PressurePoints.ps1) script with `-ChecksFolder <build> -BoundedCost` in an isolated checks build. The deadline stays 32 ms after the first rising channel relay pulse. An emission at the next tick costs one unit. Count another two for its arrival and half a unit per relay pulse at the fourth tick only if that tick falls within the window. Existing arrivals and earlier relay pulses are counted once.

For rows with `CostExamples > 0`, the table gives mean squared error in signal units squared. The floor only raises `WithRelays` to at least `MinimumCost`. The component estimate `WithBounds` limits the expected counts for emissions and fourth tick pulses separately. It preserves the original history weights and later terms. [Contact 801](biology.md#three-signals-and-two-later-pulses) shows the risk when later terms still anticipate more activity.

| Input | Scored | Earlier | Floor only | Components | Learned in replay |
|---|---:|---:|---:|---:|---:|
| Branch · 0.375 ms | 7308 | 8.051 | 6.808 | 6.350 | 6.358 |
| Branch · 0.875 ms | 7326 | 2.256 | 1.594 | 2.100 | 1.443 |
| 1 ms | 318 | 97.993 | 97.437 | 103.502 | 95.709 |
| 4 ms | 315 | 108.938 | 108.594 | 111.556 | 107.945 |
| 8 ms | 311 | 102.560 | 100.704 | 100.032 | 100.519 |
| 16 ms | 271 | 93.348 | 91.881 | 86.982 | 87.797 |
| Between contacts | 1221 | 98.338 | 97.340 | 98.503 | 95.955 |
| Within contacts | 264 | 96.859 | 91.640 | 84.088 | 84.525 |
| Added · 2 ms | 317 | 101.783 | 101.512 | 108.568 | 102.233 |
| Added · 6 ms | 311 | 116.326 | 114.664 | 106.496 | 107.627 |
| Added · 12 ms | 289 | 104.189 | 97.097 | 90.508 | 91.943 |

On the moving branch, 583 earlier forecasts fell below the minimum. Both corrections prevent this by construction. The pooled error fell from 5.150 to 4.198 with the floor alone and to 4.222 with the component correction. The latter helped in 14 of 18 sequences. All three ascending sequences at 0.875 ms got worse.

The [separate comparison](tests/Compare-SignalBounds.ps1) runs with `-ChecksFolder <build>` for branches, `-Points` for the six sampling schedules or `-AdditionalRates` for the last three rows. It blends the two corrections using [past errors](src/ForecastCalibration.cs), starting halfway with a scale of three units. Weights reset per sequence and vary with pressure at onset and whether either new lower count is positive. Each outcome is scored before learning.

We chose this grouping after comparing four variants on the first eight rows. In the three added schedules the blend improved on the earlier forecast at 6 and 12 ms and lost at 2 ms. Following the distinction in *The Alex Studies* and [Pepperberg's relative size study with Alex](https://pubmed.ncbi.nlm.nih.gov/1935007/), we report changed conditions separately. These schedules reuse the same pressure shapes. They test sensitivity to timing and say nothing about concept learning in a bird.

## How much was already decided at delivery?

[The estimate](src/HeatWaterBalance.cs) keeps the deadline 32 ms after the first rising pulse. For the next three ticks, or fewer if the deadline is closer, the signals in transit and the relay states determine the arrivals and relay pulses. New emissions can still cost energy during those ticks. We replace just the earlier estimate of these relay pulses, using the same weights that went into the original forecast.

Use `-RelayCost` for [point samples](tests/Measure-PressurePoints.ps1) and [moving branches](tests/Measure-SupportEdge.ps1). For rows with `CostExamples > 0`, compare the following mean squared errors in signal units squared. The middle column of errors uses the larger of the earlier estimate and `FixedCost`. The final column replaces the expected relay contribution with the calculated one. This comparison includes bursts even when no toe still carries pressure at delivery.

| Input | Scored | Earlier | Minimum enforced | Relay term replaced |
|---|---:|---:|---:|---:|
| 1 ms | 318 | 97.900 | 97.900 | 97.993 |
| 4 ms | 315 | 110.167 | 110.139 | 108.938 |
| 8 ms | 311 | 103.787 | 103.787 | 102.560 |
| 16 ms | 271 | 95.005 | 95.000 | 93.348 |
| Between contacts | 1221 | 99.282 | 99.277 | 98.338 |
| Within contacts | 264 | 98.726 | 98.723 | 96.859 |
| Branch, 0.375 ms offset | 7308 | 8.246 | 8.244 | 8.051 |
| Branch, 0.875 ms offset | 7326 | 2.301 | 2.299 | 2.256 |

Of 2127 branch forecasts with a fixed relay pulse, 940 had no incoming signal due in those ticks. In [contact 827](biology.md#one-pulse-after-contact) the earlier estimate was 0.298, the minimum 0.500 and the revised estimate 0.721. The observed cost was 0.500. A better average can still hide an individual miss.

An independent calculation checked 3456 synthetic contacts and 15,066 branch cases. [Pepperberg varied the examples in Alex's relative size comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/). Following the distinction in *The Alex Studies*, we show performance under changed sampling conditions separately. The repeated cases share trajectories, so the counts cannot be interpreted as independent animal observations.

## Does expected pressure help estimate the cost?

Run [point samples](tests/Measure-PressurePoints.ps1) and [moving branch contacts](tests/Measure-SupportEdge.ps1) with `-PressureCost`. Each row compares mean squared errors on the **same** forecasts, in squared signal units. The timing estimate includes pressure onset. The second estimate corrects its average bias. The third also uses the predicted share of toes that will retain pressure.

| Input | Scored | Timing | Bias correction | With pressure |
|---|---:|---:|---:|---:|
| 1 ms | 217 | 139.302 | 142.804 | 118.185 |
| 4 ms | 193 | 159.098 | 157.558 | 91.393 |
| 8 ms | 158 | 168.167 | 151.779 | 103.802 |
| 16 ms | 120 | 168.936 | 152.498 | 153.789 |
| Intervals change between contacts | 694 | 152.125 | 147.769 | 143.636 |
| 1 and 16 ms within contacts | 118 | 170.083 | 169.281 | 147.675 |
| Branch, 0.375 ms offset | 1731 | 9.900 | 9.302 | 9.154 |
| Branch, 0.875 ms offset | 1500 | 6.134 | 5.841 | 5.828 |

![Change in mean squared error when adding pressure to the bias correction. The order of impacts matters at both offsets.](pressure-cost.svg)

The chart uses separate scales. Negative values mean lower error. 0, 1 and 2 on the left mark ascending, descending and permuted impact orders. The second digits mark three rotations of the delivery schedule. At 0.375 ms the pooled error fell, yet only three of nine histories improved. At 0.875 ms six improved, three by less than 0.01%.

For remaining window fraction h and pressure estimate x, the correction is `h × (a + b × x)`. Fit earlier cost residuals by least squares with penalty `0.25 × b²`. The bias correction alone fixes b at zero. Both corrections preserve the cost of arrivals already due. Each foot separates point samples, mean durations and pressure status at the first pulse. Scoring requires prior examples for both predictions and a completed pair for the correction. An independent calculation reproduced 3456 synthetic contacts and 15,066 branch cases.

[Pepperberg varied the examples in Alex's size comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/). The distinction in *The Alex Studies* between performance on familiar and changed examples motivates reporting each order separately. Reordering the same impacts cannot establish transfer to new surfaces.

## Mixing the sampling intervals

The new estimate fits the pressure drop and `log2(1 + SpanMs)` together. Both slopes have a ridge penalty of 0.25. The intercept is free. We clip the estimate to [0, 1], score it before learning and pool squared errors over individual forecasts. The first example in each history trains the model.

| Sampling | Scored | Drop alone | With time |
|---|---:|---:|---:|
| 1 ms | 218 | 0.022040 | 0.022040 |
| 4 ms | 194 | 0.060884 | 0.061982 |
| 8 ms | 159 | 0.162344 | 0.160742 |
| 16 ms | 121 | 0.027533 | 0.027810 |
| Rate changes between contacts | 695 | 0.133208 | 0.102856 |
| 1 and 16 ms within contacts | 119 | 0.116262 | 0.077643 |
| Branch, onset offset 0.375 ms | 1740 | 0.018209 | 0.018608 |
| Branch, onset offset 0.875 ms | 1509 | 0.016534 | 0.015459 |

Compare columns within a row. The clock changes which contacts qualify. [The moving branch replay](tests/Measure-SupportEdge.ps1) with `-PressureClock` mixes immediate delivery and two packet boundaries at 19 and 21 ms. Three orders and three rotations give nine histories per offset. At 0.375 ms the new estimate reduced error 859 times, raised it 492 times and tied 389 times. The larger misses outweighed the gains. At 0.875 ms all nine histories improved.

An independent calculation reproduced the forecasts across 3456 synthetic contacts sampled at discrete times and 15,066 branch cases. Regrouping the latter left each case's signals, replenishment energy, heat and water changes intact. [Pepperberg varied the examples in Alex's size comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/). Following that distinction in *The Alex Studies*, we report changed conditions separately. Here the task is limited to predicting pressure.

## When a perfect score hides a problem

[The moving branch replay](tests/Measure-SupportEdge.ps1) with `-NextPressure` uses 279 speed bounds, three restitution values and three orders. Each sequence starts fresh. For immediate delivery (`ShiftMs = -4`), the target is whether the next 1 ms mean is positive. The first outcome trains the model. The table gives counts per order and mean squared errors averaged across orders.

| Touch offset | Eligible | Still positive | Historical mean | With pressure drop |
|---|---:|---:|---:|---:|
| 0.375 ms | 233 | 169 | 0.2033 | 0.0235 |
| 0.875 ms | 237 | 225 | 0.0494 | 0.0200 |

With 32 ms packets and a boundary at 21 ms, all **233** eligible cases at the first offset lost pressure in the next bin. All **225** at the second retained it. Both methods scored zero error after the first example. With a boundary at 19 ms, only 117 and 44 cases qualified. All retained pressure. Timing selected the examples.

The comparison uses the mean fractional drop across eligible toes between the last two measurements, counting an increase as zero drop. A linear fit estimates the next loaded fraction from earlier pairs. Its slope divides the centred sum of products by the centred sum of squared drops plus 0.25. We clip predictions to [0, 1]. Neither forecast is charged to the body. An independent calculation reproduced the signals, replenishment energy, heat and water changes across 15,066 rows.

[Pepperberg asked Alex to report when a comparison had no matching attribute](https://pubmed.ncbi.nlm.nih.gov/16812572/). We use a distinction from *The Alex Studies* here. An observed absence and missing evidence have different meanings. These scores measure a sensory prediction only.

## Can a pulse confirm support?

We varied the moment of first touch while holding mechanics fixed. [The isolated replay](tests/Measure-SupportEdge.ps1) with `-ContactEnergy` uses 279 distinct speed bounds from the moving branch calculation after a change in approach speed. We paired each bound with restitution 0.25, 0.5 and 1. Some bounds may be unreachable. These counts describe the model grid.

| Touch offset | First rising relay during unloading | After separation | No rising relay |
|---|---:|---:|---:|
| 0.375 ms | 169 | 645 | 23 |
| 0.875 ms | 225 | 591 | 21 |

In 56 pairs the classification changed from separated to loaded. All were elastic controls. Both members of each pair had a positive mean load over the last millisecond and identical emission, arrival and relay counts on the rising channel at every tick through tick 21. The instantaneous force differed. In two other pairs a previously absent relay appeared after separation.

[Pepperberg studied how Alex reported absence](https://pubmed.ncbi.nlm.nih.gov/16812572/), a topic in *The Alex Studies*. We keep missing sensory evidence separate from measured zero force. A silent channel is compatible with a real load in this replay. The comparison tests no concept or behaviour.

The exporter reports ticks 1–32 and 96 for each impact. For restitution e we assume a permanent fraction 1 − e² of each increase in compression. At peak load, e² of the initial relative energy is available for return. The assumed heat share is a quarter of the mechanical loss. Signal heat and net water change follow actual impulses in the model. The pressure and signal histories were independently recomputed for all 55,242 rows. No result feeds back into the flight controller.

## What does a partial view add?

[In African greys, earlier object naming affected learning colour labels](https://pubmed.ncbi.nlm.nih.gov/10994837/). Following the distinction in *The Alex Studies* between earlier experience and later assessment, we varied the partial evidence in the first 128 encounters. The following 128 complete outcomes stayed the same across histories. This synthetic comparison measures prediction error. It cannot establish word comprehension.

[The new estimate](src/SightForecast.cs) starts halfway between the forecast from complete views and the previous mixture that includes partial views. Only a later complete result can change the weight for that sound and detector. Unresolved returns cannot train it.

| Later resolved partial results | Complete views only | Previous mixture | Learned weight |
|---|---:|---:|---:|
| One per encounter | 0.265483 | 0.264564 | 0.264883 |
| None | 0.265483 | 0.265464 | 0.265459 |

Each row averages 36,864 squared errors across three histories and 96 orders. The extra adjustment hurt with fresh partial results and helped very little without them. Run [the replay](tests/Measure-PartialVisibility.ps1) with `-CombinedClock -Calibrated` and either `-CommonReturns` or `-CompleteReturns`, at offsets 0, 32 and 8192. Average the individual losses in the second block. The cumulative mean includes both blocks.

[The shared calculation](src/ForecastCalibration.cs) uses two sums per context. Let A and B be the two forecasts and y the result. With d = (B − A)/s and r = (y − A)/s, the weight of B is (0.5 + Σdr)/(1 + Σd²), clipped to [0, 1]. Only earlier pairs with |d| above 10⁻¹² contribute. The scale s is 1 for probabilities and 3 for the model cost of one emission and its arrival. The sums stay in session memory. Reading the panel changes neither the sums nor Jako’s decisions.

## Does the interval help on a new contact?

[The previous comparison](#how-much-of-the-burst-remains) had two exceptions at the 20 ms packet offset. On those same sequences, mean squared error fell from **12.178 to 8.476** in descending order and from **12.771 to 8.597** in the permuted order.

For each foot and pressure status, the model keeps a separate time profile for each observed delay. It adds the mean of the other observations in that pressure group with the weight of one example. This keeps a rare delay from relying entirely on one encounter. It excludes the matching examples from that extra mean. If no examples match or all match, the estimate stays unchanged. Both calculations charge the same known arrivals before the original deadline.

| First touch | Paired predictions | Earlier mean squared error | With delay | Lower / higher / tied error per prediction |
|---|---:|---:|---:|---:|
| 0.375 ms | 26,796 | 4.903 | 2.667 | 11,253 / 2,924 / 12,619 |
| 0.875 ms | 26,862 | 2.219 | 0.992 | 8,459 / 1,956 / 16,447 |

Run [the exporter](tests/Measure-SupportEdge.ps1) with `-PressureLag`. Each row of the table covers three orders and eleven offsets of the 32 ms packet boundary. We added offsets 19, 21 and 22 ms around the earlier exception. Each of the 66 sequences starts with empty memory and uses the same 279 speed bounds from the moving branch calculation with three restitution values. These are repeated simulations. The 0.875 ms run tests another sampling phase with fresh learning.

A separate [pressure replay](tests/Measure-PressureTransfer.ps1) shows where this failed. For triangular pulses lasting 9–42 ms with varying peak times, error **rose from 69.827 to 77.308** over 324 paired predictions. It fell from 17.756 to 2.925 for 20 ms half sine pulses and from 45.250 to 31.248 when triangular pulses switched from 13 to 33 ms halfway through. Each series has 384 inputs. The number scored depends on which inputs produced a rising pulse and had previous examples. These shapes and orders differ, so this comparison cannot isolate the cause.

[Pepperberg assessed Alex on new object pairs](https://doi.org/10.3758/BF03205051). We use the distinction between previous experience and the first evaluation of a new example. Each forecast is scored before its outcome updates either profile. These scores measure timing in the model and cannot establish conceptual learning.

## How much of the burst remains?

The panel now separates two intervals. [The earlier estimate](#can-pressure-improve-the-next-estimate) looks 32 ms ahead from receipt. The new estimate ends 32 ms after the first rising pulse. A packet received six milliseconds after that pulse leaves 26 ms to predict.

Each foot stores emission and relay totals for each millisecond after onset, grouped by pressure at the firing toes. Both forecasts count known incoming impulses due before or at the deadline. The uniform estimate spreads earlier costs evenly over eligible ticks. The timed estimate uses their learned distribution. Only emissions through tick 29 of the interval can also arrive by tick 32.

| Order | Paired scores | Uniform mean squared error | Timed mean squared error | Offsets with lower error |
|---|---:|---:|---:|---:|
| Ascending | 6,496 | 5.223 | 2.357 | 8 of 8 |
| Descending | 6,496 | 6.509 | 2.304 | 7 of 8 |
| Permuted | 6,496 | 4.579 | 2.365 | 7 of 8 |

At the 20 ms packet offset, mean squared error **rose** from 11.755 to 12.178 in descending order and from 12.506 to 12.771 in permuted order. With immediate delivery both methods gave the same predictions. The offset locates the packet boundary on the clock. The age of a particular pulse depends on when it fired.

The 20 ms case exposed a limitation. Among positive pressure readings in one order, 35 first pulses occurred at tick 18 and 82 at tick 19. After subtracting known arrivals (`Actual − 2 × Incoming`), their mean remaining costs were **11.357 and 1.927**. The learner pools these groups. One tick of difference also changes how much time is left. We cannot attribute the gap to a single cause.

Run [the exporter](tests/Measure-SupportEdge.ps1) with `-BurstTiming`. Each sequence combines 279 moving branch speed bounds with three restitution values. We deliver identical 1 ms means in packets of 32 ms with boundaries shifted by 0 to 28 ms in steps of four. `ShiftMs = -4` labels the separate immediate control. Each sequence starts fresh. Of 837 impacts, 23 had no rising pulse and two supplied first examples. The remaining 812 predictions were scored before updating memory.

[Pepperberg tested Alex with new object pairs](https://doi.org/10.3758/BF03205051). We use the methodological distinction between prior experience and first evaluation. These repeated simulations measure signal costs alone.

## Can pressure improve the next estimate?

For each foot, [the learner](src/PlantarAfferents.cs) waits for a rising relay pulse after 32 ms without one. Simultaneous toes count once. It remembers whether any firing toe had positive pressure input in that interval. Both estimates include the same arrivals already in transit. One averages the remaining cost over all earlier episodes, the other only over episodes with matching pressure status.

The forecast starts at the end of the received packet. A burst already 32 ms old is skipped. A gap cancels unfinished observations. The first example in each group teaches the model without receiving a score. A missing pulse supplies no example. This distinction draws on the question of [how Alex reported absence in comparisons](https://pubmed.ncbi.nlm.nih.gov/16812572/). Here we measure only prediction error.

![In ascending order, mean squared error is lower with pressure at all eight clock offsets. Both curves peak at 0.500 ms.](burst-demand.svg)

Orange circles use all prior bursts. Green squares use matching pressure. The horizontal axis gives the delay to contact in milliseconds. Errors are in squared signal cost units.

| Order | Paired scores | All bursts | Matching pressure | Lower / higher / tied error with pressure |
|---|---:|---:|---:|---:|
| Ascending | 6,504 | 17.138 | 11.835 | 4,390 / 1,178 / 936 |
| Descending | 6,504 | 17.105 | 11.991 | 5,210 / 1,294 / 0 |

Run [the exporter](tests/Measure-SupportEdge.ps1) with `-BurstDemand`. Each order uses 279 distinct speed bounds from the moving branch calculation, three restitution values and eight clock offsets. Each offset starts with empty memory. The reverse order reuses the same impacts. Each order has 176 cases without a rising pulse and 16 first examples. We score each forecast before updating the means. This exercise cannot establish whether a bird secured a grip.

## Did the partial view help on the same return?

The object tooltip now compares [the learned mixture](#can-earlier-errors-help-choose-a-memory-weight) with the prediction using complete views alone. We score both over the same targets on a later complete return. Each eligible return counts once. The display reports lower, higher and tied squared error, plus mean error for the mixture. Differences within 10⁻¹² count as ties.

We kept the first 128 encounters balanced. Across 96 orders of the next 128 encounters, we varied how many partial results were available. The complete observations stayed identical.

| Later partial results | Lower error | Higher error | Tie | Mean error with partial history |
|---|---:|---:|---:|---:|
| One per encounter | 5,776 | 5,492 | 1,020 | 0.264370 |
| None | 4,696 | 4,696 | 2,896 | 0.265481 |

The complete-only mean was 0.265483 in both conditions. With no new partial results the counts were evenly split, yet the error magnitudes differed slightly. Neither count alone measures how much the memory helped.

Run [the replay](tests/Measure-PartialVisibility.ps1) with `-CombinedClock -Effect`, separately with `-CommonReturns` and `-CompleteReturns`, at offsets 0, 32 and 8192. For the table compare `CheckedLoss` with `FullOnlyLoss` on each exported row for `Balanced`. The final four columns include the earlier block too. [Pepperberg varied the object pairs presented to Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/). Our paired scores evaluate forecasts only. They cannot establish that Jako recognises a word.

## Can earlier errors help choose a memory weight?

In the [previous comparison](#how-fast-should-a-link-forget), one rule aged a connection whenever two forecasts differed, while another used the size of the difference. We now keep a separate balance between those rules for each sound and visual feature. Both start with equal weight. After a complete observation, each rule’s weight is multiplied by exp(−0.5 × squared error) and the weights are normalised. Only future estimates can use the result. Unresolved views cannot change this balance.

The first 128 encounters below had partial views that agreed with the cue whenever resolved. The next 128 had the same complete outcomes in both conditions. We varied the information in the partial views. Values are mean squared errors over that second block across 96 orders. Lower is better.

| New partial results | Equal mix | Learned mix | Orders favouring learned mix |
|---|---:|---:|---:|
| Balanced | 0.264902 | 0.264956 | 11/96 |
| None | 0.265546 | 0.265539 | 78/96 |

The differences were small. The learned mix carried the earlier preference into a changed setting and often adapted too slowly when balanced observations resumed. We kept both rules available for comparison.

Run [the replay](tests/Measure-PartialVisibility.ps1) with `-CombinedClock` and either `-CommonReturns` or `-CompleteReturns`, using offsets 0, 32 and 8192. The equal mix averages the two forecasts before scoring. The last two columns report the share assigned to the rule based on forecast distance before and after each return. [Pepperberg assessed Alex on new object pairs](https://pubmed.ncbi.nlm.nih.gov/16812572/). We borrow the distinction between earlier experience and later evaluation. The numerical rule is experimental and cannot establish conceptual understanding.

## How fast should a link forget?

Two predictions can disagree by 0.001 or by 0.5. Should both comparisons age the link between a sound and an object feature equally? In a [parallel estimate](src/SightForecast.cs), earlier evidence now retains a fraction 2^(−d²/4), where *d* is the probability difference between the forecasts with and without partial observations. At a difference of 0.5, 16 comparisons halve the earlier evidence. Near agreement, it fades much more slowly. Both reliability weights change only after scoring the complete observation.

We used three sets of 32 orders. Each began with 128 encounters followed by [128 matched returns](#when-a-glimpse-reveals-nothing). The table counts orders where the new estimate had lower mean squared error than the previous one over the later block.

| Earlier partial evidence | One partial result per new encounter | No new partial results |
|---|---:|---:|
| Balanced | 54/96 | 44/96 |
| Only confirming | 18/96 | 79/96 |
| Only contrary | 77/96 | 83/96 |

After only confirming views, slow decay often kept a low weight on partial evidence even when balanced observations resumed. Neither method won across all conditions. These counts describe the selected orders, with no claim about statistical significance.

Run [the replay](tests/Measure-PartialVisibility.ps1) with `-CommonReturns` and `-CompleteReturns` separately, each with and without `-ContrastClock`, using offsets 0, 32 and 8192. Compare the mean of `CheckedLoss` per order and history. [Pepperberg and Wilcox](https://pubmed.ncbi.nlm.nih.gov/10994837/) studied how earlier labels affected later colour learning in grey parrots. Our synthetic comparison asks how earlier evidence affects later forecasts. It cannot establish label learning or a biological forgetting rate.

## When a glimpse reveals nothing

We repeated [the comparison of three histories](#how-long-does-earlier-visibility-matter) with the same sound cue, order of complete observations and two partial views per encounter. In the new block we left both partial views unresolved. An unknown outcome supplied no evidence for or against the cue. In the earlier comparison one partial result per encounter was available.

How much did the prediction error differ from using complete observations alone? Each entry is the mean absolute difference in squared error at that encounter over 32 orders and three histories.

| Encounter in the new block | Neither view resolved | One result available |
|---|---:|---:|
| 1 | 0.017064 | 0.015040 |
| 16 | 0.001519 | 0.012372 |
| 64 | 0.00000031 | 0.013839 |
| 128 | < 0.00000001 | 0.012702 |

With no new partial results, the two estimates grew close even though the mean weight on the estimate using partial history still ranged from 0.493 to 0.501 at the end. A weight alone tells us little about the difference it makes to a prediction.

Run [the replay](tests/Measure-PartialVisibility.ps1) separately with `-CompleteReturns -Offset 32` and `-CommonReturns -Offset 32`. Compare `CheckedLoss` and `FullOnlyLoss` in each of the 12,288 rows per run. [Pepperberg studied how Alex reported the absence of a shared or differing attribute](https://pubmed.ncbi.nlm.nih.gov/16812572/). Here we can distinguish an unavailable observation from a negative result in a detector. This supplies no evidence of concept learning in Jako.

## How long does earlier visibility matter?

We followed [the weight for partial observations](#how-much-should-a-glimpse-count) across two blocks. During the first 128 encounters the retained partial results were balanced, always agreed with the cue or always contradicted it. For each of 32 orders the three histories then received exactly the same 128 new encounters. We kept both the old histories and their weights. The new block was balanced overall.

| Earlier partial evidence | Before the new block | After 16 | After 64 | After 128 |
|---|---:|---:|---:|---:|
| Balanced | 0.528 | 0.537 | 0.530 | 0.562 |
| Only confirming | 0.215 | 0.326 | 0.493 | 0.559 |
| Only contrary | 0.505 | 0.527 | 0.529 | 0.562 |

These are mean weights on the estimate that includes partial evidence. The first prediction used the existing weight. The new encounter could change only the next one. Close final means do not establish that the histories became identical. The mean squared errors over the new block were 0.26375, 0.26391 and 0.26367 respectively.

Run [the replay](tests/Measure-PartialVisibility.ps1) with `-CommonReturns -Offset 32`. The 12,288 rows contain only the second block. Compare `PriorShare` at return 1 with `NextShare` at the three later checkpoints. [Pepperberg varied the pairs Alex encountered](https://pubmed.ncbi.nlm.nih.gov/16812572/). We use the distinction between earlier experience and later comparisons to examine a detector. This test cannot show that Jako understands an object name.

## How much should a glimpse count?

In [the earlier replay](#which-glimpses-become-evidence), partial views could be misleading even when every sequence contained the same number of observations. The [new estimate](src/SightForecast.cs) keeps a separate weight for each sound and object detector. It begins halfway between the two predictions. It scores the whole encounter before learning. Unresolved returns and identical predictions leave the weight and its history unchanged.

In the table, *w* is the share of the forecast that also uses partial observations. We mixed probabilities before computing the squared error. Lower scores are better. The first column describes how often the retained partial results agreed with the cue. In the complete encounters that proportion was always one half.

| Agreement | Complete only | Include partial | Equal mix | Learned mix | Mean final w |
|---|---:|---:|---:|---:|---:|
| Half | 0.26786 | 0.26599 | 0.26630 | 0.26646 | 0.544 |
| All | 0.26786 | 0.28568 | 0.27405 | 0.27196 | 0.209 |
| None | 0.26786 | 0.26753 | 0.26451 | 0.26635 | 0.501 |

![Squared error by agreement. The learned mix improves on an equal mix only in the middle row.](evidence-share.svg)

The middle row shows a benefit and a limit. The learned mix beat the equal mix in all 64 new orders. In the bottom row the equal mix won every time. The [panel](src/CareReading.cs) reports both scores. We cannot infer how well either method works in a room from these sequences.

For complete encounters with different forecasts, let *a* be the complete-only prediction, *d* the other prediction minus *a*, and *y* the observed result. The next weight is *(0.5 + Σ d(y − a)) / (1 + Σ d²)* clipped to [0, 1]. Each sum gives half as much weight to a comparison 16 informative encounters back. This is a numerical choice. [Pepperberg tested Alex with new object pairs](https://pubmed.ncbi.nlm.nih.gov/16812572/). We borrowed the distinction between earlier examples and new comparisons. Our metric is a detector score.

To reproduce the table, run [the visibility replay](tests/Measure-PartialVisibility.ps1) with `-Reliability` twice, using `-Offset 32` and `-Offset 8192`. Average the 64 orders per condition. We used the original 32 orders to compare two initial weight strengths and excluded them from this table. [The separate scene replay](tests/Measure-SightForecast.ps1) with `-ReliableTarget` exports the weight before and after each encounter.

## Which glimpses become evidence?

[The previous comparison](#can-one-clear-result-help-on-the-next-visit) let a resolved object contribute even when its companion was uncertain. What happens when visibility itself favors one result?

In [this replay](tests/Measure-PartialVisibility.ps1), a cue predicts one object and the scene alone gives each object a probability of 0.5. Before each complete return we offer two partial observations, one agreeing and one disagreeing with the cue. Only one result for the first object is available. The second object stays unresolved in both. Each of 32 orders uses the same 128 complete returns across all three conditions. Half agree with the cue.

| Share of retained results agreeing with the cue | Complete only | With extra evidence | Orders with higher error |
|---|---:|---:|---:|
| Half | 0.26862 | 0.26637 | 6 of 32 |
| All | 0.26862 | 0.28658 | 32 of 32 |
| None | 0.26862 | 0.26851 | 14 of 32 |

![Change in mean squared prediction error. All 32 points lie above zero when only confirming results are retained.](partial-visibility.svg)

Each dot shows one order. The white marks show mean changes. Orange indicates higher error. The model requires consistent evidence across encounters before it gives a cue a negative weight, so reversing the selection need not reverse the effect.

To reproduce the table, pass the isolated test build directory as `-ChecksFolder` and average the two error columns by `Visibility`. Each order has the same number of updates. This is a check on selection bias in an estimator. [Pepperberg varied the object pairs presented to Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/). Our synthetic outcomes do not measure a parrot’s understanding of a word.

## Can one clear result help on the next visit?

In [the comparison](src/SightForecast.cs), two consecutive detections confirm a target. A single glimpse leaves it unresolved. No detection in an eligible window counts as a negative detector result. That tells us little about an object outside the field of view.

For each sound cue and target, a second estimate starts as a copy of the complete history. It can also learn from a partial return **only for a target with a resolved result**. The weight changes only when predictions with and without the cue differ. A missing result cannot age that link. Both estimates use the same common prior. The [readout](src/CareReading.cs) reports session totals without recording images or audio.

On the next complete return involving such a link and distinct predictions, we score both estimates **before** learning. We average squared probability errors over both targets, including the unchanged one. Lower is better.

| Association | Full returns only | Including partial evidence | Lower error | Higher error |
|---|---:|---:|---:|---:|
| Stable | 0.15295 | 0.14787 | 63 | 0 |
| Reversed after 64 | 0.19598 | 0.18146 | 62 | 1 |
| Reversed every 8 | 0.26555 | 0.26275 | 46 | 17 |

![Change in squared error over 128 encounters. The last row shows repeated losses after switches.](visible-pair.svg)

Rows follow the table. Each bar is the error with extra evidence minus the full-only error. Teal falls below zero and orange rises above it. At encounter 66, the first scored return after the single reversal, the extra evidence raised the error by 0.00354.

Run [the exporter](tests/Measure-SightForecast.ps1) with `-ResolvedTarget` on an isolated test build. The [fixture](tests/SightForecastChecks.cs) alternates two cues. Each mixed series has 64 partial and 64 complete returns. One complete return precedes its cue’s first partial observation. The complete-only control never starts a comparison. Switching target identities, delaying the opening or introducing an intervening scene reproduced the scores. These repeated arrangements check symmetry and do not provide independent observations.

In [Pepperberg’s study with Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/), a grey parrot reported whether two objects shared or differed in an attribute. This motivated keeping a definite negative separate from uncertainty. Our task measures detector predictions. It cannot establish comprehension of absence.

## Which costs can we bound at the fourth step?

[Run the moving perch comparison](tests/Measure-SupportEdge.ps1) with `-Fourth`. We took both closing speed limits for each of 4,770 cases in which the approach could change after prediction. We stopped the input at 16 ms, calculated the limits, then supplied the next load. Each row describes 9,540 calculated endpoints. Some speed limits may be unreachable.

| Load duration | First pulse by 19 ms | First at 20 ms | Later | None through 128 ms | Partial cost uncertain |
|---:|---:|---:|---:|---:|---:|
| 8 ms | 7,780 | 210 | 140 | 1,410 | 280 |
| 16 ms | 60 | 1,680 | 5,760 | 2,040 | 1,080 |
| 32 ms | 0 | 0 | 4,890 | 4,650 | 0 |

Across the **20,780** endpoints still awaiting a first pulse after 19 ms, the model resolved whether one would occur at 20 ms in every case. The separate two pad example shows where that certainty ends.

The last column counts all endpoints where [three cost terms](src/HeatWaterBalance.cs) could still vary. We counted emissions at 17 ms, their arrivals at 20 ms and relay pulses at 20 ms, priced at 1, 2 and 0.5 relative units. This includes sustained and falling pressure channels. Earlier arrivals and intervening emissions have separate costs. Channel bounds can be wider than what a single load can produce.

[Pacific parrotlet landing experiments](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) measured forces on perches. In our calculation, mechanical heat and its cooling water equivalent stayed fixed for each speed limit. Relative signal costs have no assigned conversion to joules or water.

## What is already in the signal cost?

Run [Compare-Upcoming.ps1](tests/Compare-Upcoming.ps1) with `-Committed` and `-ChecksFolder` pointing to the test build. We read each of 128 contacts seven times, then swapped the feet. Results matched. The table gives mean squared error for a first rising pulse by 125 ms. Only trials where both methods produced an estimate enter the comparison. A lower value is better.

| Elapsed | Still open | Paired | History | Current state and history |
|---:|---:|---:|---:|---:|
| 0 ms | 128 | 126 | 0.10930 | 0.10930 |
| 4 ms | 96 | 93 | 0.12377 | 0.12456 |
| 6 ms | 64 | 62 | 0.18684 | 0.18140 |
| 8 ms | 48 | 47 | 0.23929 | 0.23929 |
| 19 ms | 48 | 46 | 0.23483 | 0.00734 |
| 20 ms | 16 | 15 | 0.02252 | 0.02252 |
| 124 ms | 16 | 15 | 0.02252 | 0 |

At 4 ms, **31** errors fell, **15** rose and **47** stayed equal. The increases outweighed the decreases. At 19 ms the test sequence often placed a pulse just one step away. That timing explains much of the gain.

At 19 ms the 32 pending relay pulses cost 16 relative units in total. The [cost calculation](src/HeatWaterBalance.cs) includes them once. It leaves future emissions open. The amounts have no assigned value in joules or water.

Separately, we replayed [moving perch speed limits](tests/Measure-SupportEdge.ps1) after possible changes in approach. With `-EntryPulse`, select 16 ms loads. Of 9,540 speed limits, 7,800 had no first pulse by 20 ms. In 4,080 of those, it came at 21–23 ms. Both limits of each range count, even when a bound may be unreachable. [Pacific parrotlet landing data](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) concern measured forces. These counts come from simulated loads.

## How far can the first response shift?

For each of 4,770 moving perch cases, we compared the lower and upper limits on closing speed when the approach can change after the initial estimate. We used the first rising relay pulse after contact at each limit. These limits can be conservative. They describe two calculations per case, not two observed flights.

![For 8, 16 and 32 ms loads, the two pulses were more than 3 ms apart in 330, 520 and 1260 cases respectively.](response-gap.svg)

Rows show load duration. Blue marks a difference of 1–3 ms, orange 4–7 ms. In grey, at least one limit gave no pulse. We left those differences undefined. To reproduce, pair the [`-EntryPulse` rows](tests/Measure-SupportEdge.ps1) by `ClosingWorkRow` and `DurationMs`, then compare the two nonempty `FirstMs` readings. For row 4769 with a 32 ms load, the first pulse came at 36 ms at the slower limit and 29 ms at the faster one.

[Pacific parrotlet experiments](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) measured contact forces on instrumented perches. Our pulse shapes, 3 ms delay and 125 ms horizon are model assumptions. The timing differences above are simulated.

In the separate [two foot replay](tests/Compare-Upcoming.ps1), the three sensory channels of the second foot had **144 arrivals** already on the way across 128 openings. Their arrival cost of 288 was included once in 632 relative units. The [queue](src/PlantarAfferents.cs) counts only signals due by the deadline. After 4 ms the queue was empty across these trials, yet 328 units of later activity remained. An arrival need not trigger a relay pulse. [The energy calculation](src/HeatWaterBalance.cs) keeps these counts separate from mechanical heat and the water equivalent. No conversion to a parrot’s metabolic expenditure is assumed.

## Which signals are still due?

[Replay with `-Receipt`](tests/Measure-SupportEdge.ps1). We moved the opening 1 ms later after every four contacts. The second relay followed after 6, 20, 4 or 8 ms. We repeated the sequence with the feet exchanged. On each eligible trial we averaged squared errors from the first deadline after the packet through millisecond 125. We then averaged those trial scores.

| Packet | Already delivered | Scored | Original error | Given silence so far | Remaining cost |
|---:|---:|---:|---:|---:|---:|
| 1 ms | 0 | 126 | 0.02465 | 0.02465 | 736 |
| 4 ms | 0 | 126 | 0.02487 | 0.02487 | 544 |
| 8 ms | 24 | 102 | 0.02339 | 0.02038 | 436 |
| 16 ms | 60 | 66 | 0.02579 | 0.02032 | 334 |
| 32 ms | 90 | 36 | 0.03013 | 0.02355 | 169 |

[The cost calculation](src/HeatWaterBalance.cs) covers the second foot across **all 128** trials per row. At 16 ms, 72 emissions, 114 arrivals and 68 relay pulses remained. Of those arrivals, 42 were already travelling. At relative prices of 1, 2 and 0.5 the total is 334. The earlier work has already occurred. No energy was saved. Mechanical heat and the water equivalent are unchanged. A separate calculation reproduced all 1,280 rows within 10⁻¹².

## How an average hides a missed contact

![Instantaneous sampling overestimates seven impulses and misses nine. The dashed line marks 0.15 N·s/kg.](sample-phase.svg)

The horizontal axis gives the time from the start of an 8 ms half sine to the next point sample, in milliseconds. Multiply each sample by the 16 ms interval. Across all sixteen alignments, the estimated impulse averages 0.1481 N·s/kg, close to the true 0.1500. **No individual alignment gives the correct value.** The range is zero to 0.4712 N·s/kg.

[Run `-Delivery`](tests/Measure-SupportEdge.ps1) to compare 792 cases under each of three input formats. Both formats using interval means preserve the impulse in every case. Only the packets retain the separate 1 ms observations. A point stream cannot recover them after the fact. The current renderer still uses [point samples](src/PerchContact.cs).

In [Pacific parrotlet landings](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) researchers synchronized 3,000 Hz perch measurements with high-speed video and filtered the force signal at 100 Hz. Our pulse shapes, durations and sensor thresholds are illustrative.

The [mechanical model](src/HeatWaterBalance.cs) uses equal masses with no rebound. At 0.30 m/s relative speed, its assumed heat share is 0.005625 J/kg and its cooling equivalent is 0.0028125 mg/kg. Changing the sampling cannot change either value. The packet replay counted 6 emissions, 6 arrivals and 2 relay pulses across both rising channels. That costs 19 relative units. These units do not debit the bird’s energy or water.

We also shifted each of the 28,620 [moving branch cases](#when-a-loaded-toe-stays-quiet) across 16 sampling phases. Summing the integrated load over 16 ms intervals preserved the mechanical impulse in all 457,920 comparisons. That result follows from integrating the known pulse. Impulse alone cannot determine heat if mass or rebound is unknown.

## When a loaded toe stays quiet

[Pacific parrotlet landing experiments](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) measured contact forces and foot motion. Here we ask a narrower question. Can a simulated toe deform without its rising relay firing?

We reused 4,770 ranges of relative speed for a moving branch with a possible change in approach after the prediction. The [calculation](tests/ReturnedRailChecks.cs) applied a half sine at each speed limit. These are outer limits. Some may be unreachable. The table counts endpoint responses and says nothing about a particular flight.

| Load duration | Both limits quiet | Only upper limit fired | Both fired |
|---|---:|---:|---:|
| 8 ms | 0 | 1,410 | 3,360 |
| 16 ms | 80 | 1,880 | 2,810 |
| 32 ms | 1,180 | 2,290 | 1,300 |

[Export with `-EntryPulse`](tests/Measure-SupportEdge.ps1). The 28,620 rows contain 837 distinct combinations of speed and duration. A blank time means no rising relay pulse in 128 ms. Peak strain was positive in every case. For speed `w` in m/s the assumed heat is `w²/16` J/kg and the cooling equivalent is `w²/32` mg/kg. Neither depends on whether the relay fired.

In the two-foot replay each side carries half the mass. Total impulse stays at 0.15 N·s/kg. Over the whole response, the second foot accounts for 3 emissions, 3 arrivals and 1 relay pulse in the three original channels. At relative prices of 1, 2 and 0.5 that costs 9.5 units. Starting the count at the leading relay leaves 0.5, 6.5 or 9.5 units depending on which events have already happened. Those units cannot be converted to joules or water loss here.

**Sampling matters.** A separate [point sampling replay](tests/Measure-PadCadence.ps1) reads instantaneous pressure instead of 1 ms means. We shifted the start in 1 ms steps across each sampling interval and exchanged feet. With 1 ms spacing all 8 cases showed a second relay response. With 16 ms spacing, 52 of 128 cases had a single leading foot, 20 opened together and 56 had no opening. None of the 52 showed a second relay response within 125 ms. Coarse samples can miss a short load entirely. The original timing scores cannot predict what the desktop will register.

## When does the toe send a signal?

[Pacific parrotlets](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) absorbed the landing impact before securing their grip. We examined the early load alone. The durations and sensor settings below are engineering assumptions. We have no equivalent measurements for African greys.

![Equal impulses over 8, 16 and 32 ms. Load per kilogram on the left. Simulated strain on the right, with dots marking the first rising relay pulse.](impulse-width.svg)

| Duration | Peak load (N/kg) | Peak simulated strain | First rising relay pulse |
|---:|---:|---:|---:|
| 8 ms | 29.45 | 0.234 at 7 ms | 16 ms |
| 16 ms | 14.73 | 0.186 at 13 ms | 22 ms |
| 32 ms | 7.36 | 0.131 at 24 ms | 36 ms |

For equal masses closing at 0.30 m/s without rebound, each [half sine](src/HeatWaterBalance.cs) delivers 0.15 N·s/kg. Its peak is π times the impulse divided by twice the duration. The plot shows 1 ms averages, slightly below the instantaneous peaks in the table. Three [pads on one toe](src/PlantarAfferents.cs) receive the same signal scaled by 40 N/kg. The dots include tissue filtering, threshold crossing and relay delay. The other foot stayed silent.

At an assumed 25% heat share and 2 J/mg, all three cases give 0.005625 J/kg of heat and a cooling equivalent of 0.0028125 mg/kg. No water was deducted. Run [the geometry script](tests/Measure-SupportEdge.ps1) separately with `-Pulse` for 42,930 contact cases and `-PadPulse` for 384 samples. These synthetic contacts cannot confirm a landing or change flight.

## How much motion remains after contact?

[Pigeon landings](https://pubmed.ncbi.nlm.nih.gov/9817828/) varied in approach energy and force. In [Pacific parrotlets](https://elifesciences.org/articles/46415), the feet absorbed momentum before the toes secured the grip. We can examine the first instant separately. The [previous calculation](#what-if-the-branch-can-move-after-contact) stopped relative motion at impact. Now a coefficient `e` specifies the fraction of closing speed retained as separation speed.

| Equal masses, bird initially +0.15 m/s, branch −0.15 m/s | Bird after (m/s) | Branch after (m/s) | Energy dissipated (J/kg of bird) |
|---:|---:|---:|---:|
| e = 0 | 0 | 0 | 0.02250 |
| e = 0.25 | −0.0375 | +0.0375 | 0.02109 |
| e = 0.50 | −0.0750 | +0.0750 | 0.01688 |
| e = 1 | −0.1500 | +0.1500 | 0 |

In this isolated model, momentum is conserved. The energy available for dissipation scales with `1 − e²`. At e = 0.50, assuming a quarter becomes heat in the bird gives 0.004219 J/kg. At 2 J/mg that corresponds to 0.002109 mg/kg of evaporation. The [calculation](src/HeatWaterBalance.cs) charges no water or energy to Jako.

[Export with `-Rebound`](tests/Measure-SupportEdge.ps1). We used 4,770 relative speed ranges at each of two branch speeds and four illustrative coefficients. A zero separation speed cannot confirm grip. These examples do not estimate restitution for African greys or model what the feet do next.

## What if the branch can move after contact?

[In the previous calculation](#when-the-branch-supplies-energy) the branch held a prescribed speed. This time it slides freely during contact. A bird approaching at +0.15 m/s meets a support moving at −0.15 m/s. If their masses are equal and they stick, both come to rest. Each loses 0.01125 J per kg of bird. Together they dissipate **0.0225 J/kg**. The prescribed-speed example at the same closing speed gave 0.045 J/kg.

With support mass divided by bird mass `m`, incoming support speed `U` and closing speed `w`, momentum conservation gives the common speed `U + w/(1 + m)`. The energy dissipated per kg of bird is `m/(1 + m) × w²/2`. For the example above, a hypothetical 25% share as heat in the bird is 0.005625 J/kg. At 2 J/mg the cooling equivalent is 0.0028125 mg/kg. The [model](src/HeatWaterBalance.cs) deducts no water. [Respiratory and skin losses](https://pubmed.ncbi.nlm.nih.gov/11719543/) require separate evidence.

| Support mass / bird mass, U = −0.15 m/s | Bird gains throughout | Loses throughout | Sign uncertain |
|---:|---:|---:|---:|
| 0.5 | 0 | 4,490 | 280 |
| 1 | 0 | 3,820 | 950 |
| 4 | 280 | 2,290 | 2,200 |

[Export with `-FreeCapture`](tests/Measure-SupportEdge.ps1). Each row reuses the same 4,770 closing-speed intervals. The separate −0.30 m/s series also checks cases where the greatest gain falls between the endpoints. [Diamond dove experiments](https://pmc.ncbi.nlm.nih.gov/articles/PMC6059395/) distinguish landing speed from stability after touchdown. This one-dimensional calculation stops at contact. It omits bending, oscillation, rebound and active stabilization. The mass ratios are illustrative.

## When the branch supplies energy

A branch moves toward a stationary bird at 0.30 m/s. Imagine the bird ends up moving with it. The bird gains **0.045 J/kg** in the room. In the [branch frame](#speed-relative-to-the-branch), it loses **0.045 J/kg** of relative motion. The moving support supplies 0.090 J/kg in this simplified example.

Take the closing direction as positive. Call the relative speed `w` and the prescribed branch speed `U`. The bird’s normal speed changes from `U + w` to `U`. Its change in kinetic energy per kg is `−Uw − w²/2`. Both terms depend on the same speed. The maximum can occur inside the interval at `w = −U`. This happened in 2,350 of 4,770 synthetic ranges at −0.30 m/s.

| Branch speed in m/s | Gain throughout | Loss throughout | Sign uncertain |
|---:|---:|---:|---:|
| −0.30 | 4,770 | 0 | 0 |
| −0.15 | 1,190 | 1,230 | 2,350 |
| 0 | 0 | 4,770 | 0 |
| +0.15 | 0 | 4,770 | 0 |

[Export with `-SupportWork`](tests/Measure-SupportEdge.ps1). We reused the same relative motion under four changes of reference speed. The [model](src/HeatWaterBalance.cs) keeps the hypothetical heat share and cooling equivalent unchanged. It books no metabolic income or water loss. The calculation assumes full normal arrest with no rebound. [Lovebirds on a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/) and [Pacific parrotlets on different surfaces](https://elifesciences.org/articles/46415) illustrate how much more real landings involve, including braking and toe adjustments. None of the example speeds calibrates Jako’s flight.

**Shared coordinates.** Juli’s [candidate format](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6aaeac2d4cfceee6ea2a7d59066d3e7b7a741bc0/jako-juli/juli/diary.md#L36-L41) sends optional endpoints in physical pixels. [The reader check](tests/Measure-PerchScale.ps1) uses 192 synthetic packets with positive and negative origins. Rounding the scale metadata to two decimals left both precise endpoints unchanged. At scales 1.125, 1.375 and 1.625, rounding the input position to a whole logical pixel instead gave maximum differences of 0.5625, 0.6875 and 0.8125 physical pixels. We tested Jako’s reader only.

## Speed relative to the branch

[Lovebird experiments](https://pubmed.ncbi.nlm.nih.gov/40260591/) recorded both approach motion and forces on a swinging perch. Here we have only [bounds on closing speed](#between-the-tested-delays). We can estimate kinetic energy in the direction normal to the support, in its instantaneous frame. We cannot infer grip, impulse or heat deposited in a foot.

For the 4,770 synthetic crossings guaranteed within 10 ms, we converted pixels to metres at an assumed 1,000 px/m. Squaring both nonnegative speed limits and dividing by two gives bounds in J/kg. Against an illustrative 0.04 J/kg, 1,170 ranges lie wholly below, 1,740 wholly above and 1,860 span that value. These are outer bounds. Some endpoints may be unreachable.

At 300 px/s, normal energy is 0.045 J/kg. If that motion stopped and a quarter became heat in the bird, the heat would be 0.01125 J/kg. At an assumed 2 J/mg that corresponds to 0.005625 mg/kg of evaporation. [Pigeon measurements](https://pubmed.ncbi.nlm.nih.gov/11719543/) distinguish respiratory and skin losses. This conversion measures neither. The [calculation](src/HeatWaterBalance.cs) changes no energy, heat or water store. All numerical assumptions belong to this example. [Export with `-ClosingWork`](tests/Measure-SupportEdge.ps1).

## Between the tested delays

[Three possible delays](#the-missing-millisecond) left open what happens at fractional milliseconds. We now cover all delays from 0 to 2 ms independently for each report. We split the newest delay into eight equal intervals. In each interval we use both earlier distances to bound the present closing speed, then allow slowing to vary over the stated range until crossing.

The [outer bounds](tests/ReturnedRailChecks.cs) enclose the earlier discrete cases. They can include combinations that no single movement could produce. In 13,470 of 43,200 cases the estimated time range widened. Among 4,770 crossings still guaranteed in the next 10 ms, 1,860 had wider windows. One upper limit moved from 8.530 to 8.688 ms.

[Export with `-DelayBox`](tests/Measure-SupportEdge.ps1). The delay range and acceleration bounds are assumptions. [Lovebirds landing on a swinging support](https://pubmed.ncbi.nlm.nih.gov/40260591/) motivated the question. A timing bound alone cannot establish that a bird gripped a branch.

## The missing millisecond

A branch appears 28.5, 13.75 and 4.75 pixels away, on a quarter-pixel grid. Reports are 40 then 25 ms apart. Assume an age of 5 ± 0.5 ms and slowing of 200 ± 400 px/s². Can we guarantee the line will be crossed in the next 10 ms?

![Crossing window with two possible delays, 4.875 to 9.916 ms. With three, 4.407 to 10.447 ms.](middle-delay.svg)

The left labels give the possible delays in ms for each report. With only 0 and 2, the answer was yes. Delays of 2, 1 and 0 ms in chronological order allow measurement intervals of 41 and 26 ms. The latest crossing now falls outside the window.

[Checking 27 combinations](tests/ReturnedRailChecks.cs) widened the time range in 9,420 of 43,200 synthetic cases. The count of guaranteed crossings fell from 4,800 to 4,770. All 30 changes used the same reported distances. In [`-MiddleGap`](tests/Measure-SupportEdge.ps1), bit `a + 3b + 9c` of `FeasibleMask` denotes a compatible history with delays *a*, *b*, *c* from newest to oldest in ms. Intermediate fractions remain open. [Research on lovebirds](https://pubmed.ncbi.nlm.nih.gov/40260591/) studied actual landings on moving supports. Our calculation covers the timing of a line crossing.

## After both stores refill

[The two pressure traces](#equal-water-balance-different-recovery) stopped producing new impulses at 600 ms. We let earlier signals finish travelling. Energy stores filled at 821 and 1,008 ms. At those instants, 0.03899 and 0.04155 mg/kg of additional respiratory water loss were still pending.

[The new calculation](src/HeatWaterBalance.cs) starts at refill. Without further metabolic input above baseline, after *t* ms the pending amount is multiplied by exp(−*t*/600). Another 832 ms brings it below one quarter. At 1,200 ms the two traces had released an additional 0.01826 and 0.01138 mg/kg since refill. We checked heat and water against a separate millisecond calculation in [1,024 synthetic cases](tests/ToeSequenceChecks.cs). [Research in pigeons](https://pubmed.ncbi.nlm.nih.gov/11719543/) separated respiratory and skin losses. The 600 ms constant is a model choice.

## Three measurements with separate delays

For each of three branch reports we allowed either 0 or 2 ms between measurement and receipt. Changing the middle delay shortens one interval and lengthens the other. We kept each history’s speed and age together, with ±0.5 ms rounding on the age. [The calculation](tests/ReturnedRailChecks.cs) excluded 38,610 of 345,600 assignments because their distances and timings were incompatible with the assumed acceleration range.

Of 43,200 cases, 4,800 still guaranteed a crossing within the next 10 ms, down from 5,980 with a common delay. In 530 additional cases the crossing could already have happened. In 650 it could come too late. [`-JitterGap`](tests/Measure-SupportEdge.ps1) covers only the two stated delay values. [Landing measurements in lovebirds](https://pubmed.ncbi.nlm.nih.gov/40260591/) motivate studying moving supports. The synthetic timing bounds give no measure of live device delay or landing success.

One example has reported gaps of 17, 7.5 and 2 px on a 0.5 px grid, spaced 40 then 25 ms apart. At an age of 2 ms and slowing of 200 ± 400 px/s², the latest crossing moves from 9.738 to 10.169 ms from now. All eight histories fit. In `FeasibleMask`, bit *i* marks a compatible history. The three bits of *i*, starting at the least significant, select the latest, middle and oldest delays. A set bit adds 2 ms.

## Equal water balance, different recovery

In [two pressure sequences](tests/Measure-ToeSequence.ps1) the load on one foot stayed at 0.50. The other began at 0.40 and ended at 0.10 or 0.90. At 600 ms both showed +0.01637 mg/kg net water change. The second still owed 249 more units of energy to its reserves. Each model unit equals 1/4096 J/kg.

We projected another 600 ms without new emissions. [Keeping the signals already in transit](src/HeatWaterBalance.cs) gave −0.00352 and +0.00070 mg/kg net water change since the start. In a control with all further signal costs removed, the two reserves were full by 815 and 998 ms respectively. Stored heat at 1,200 ms was 1.1821 and 1.2509 J/kg in that control. [Pigeon experiments](https://pubmed.ncbi.nlm.nih.gov/11719543/) distinguished respiratory and skin water losses. The model’s 600 ms respiratory time constant is an assumption.

## When did the branch position apply?

[Juli’s candidate format](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/21d3e06e3b90e54578147c107f62aa899a0420bf/jako-juli/juli/diary.md#L11-L18) timestamps receipt in her main process. A snapshot may be older. We added a common 0–2 ms delay to three synthetic measurements, keeping their intervals exact and allowing ±0.5 ms clock rounding. Of 43,200 cases, the number certain to cross a line in the next 10 ms fell from 11,590 to 5,980. All 5,610 lost cases could already have crossed.

[Lovebirds were observed landing on a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). Our [`-ReceiptGap` calculation](tests/Measure-SupportEdge.ps1) only tests the timing of a crossing. Independent delays between samples, actual device latency and live landings remain unmeasured.

## The cost of the last complete forecast

The [public panel](src/CareReading.cs) now keeps the signal counts and relative cost at the exact end of the last completed 125 ms forecast. A later screen refresh cannot move that boundary. A gap clears the display. [New impulses and arrivals](src/HeatWaterBalance.cs) can differ because signals take time to travel.

In two synthetic traces the changing foot emitted 84 impulses. Its cost was 268 units in one trace and 261 in the other, with 1 ms sampling. Arrivals cost two units and each relay pulse costs half a unit, in addition to one unit per emission. [Guinea fowl experiments](https://pubmed.ncbi.nlm.nih.gov/21502128/) recorded muscle activation and mechanical work separately. Our accounting covers sensory signals only. It cannot measure muscle work.

In another pair, the held foot stayed at 0.75 and the other began at 0.40. Changing the final load from 0.10 to 0.90 raised total demand by 249 units. Stored heat increased from 0.81441 to 0.87520 J/kg. Net water change at 600 ms was +0.01637 mg/kg in both traces because the same energy had been replenished. The remaining difference was a local deficit. The [comparison](tests/Measure-ToeSequence.ps1) assumes 1/4096 J/kg per unit. These are model outputs, with no calibration to African grey metabolism.

## Could the line already be behind us?

[Flights to a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/) motivate a question about measurement age. Consider three distances reported as 28, 12 and 2 px on a 2 px grid, taken 40 and 25 ms apart. Assume relative slowing of 1,000 ±400 px/s². The earliest crossing is 2.436 ms after capture. At exactly 2 ms the line is still ahead. With an age between 1.5 and 2.5 ms, it may already have been crossed.

[Using `-DeliveryGap`](tests/Measure-SupportEdge.ps1), we evaluated 14,400 synthetic paths at ages of 2, 5 and 8 ms. With exact ages, 13,840 of the 43,200 cases guaranteed a crossing in the next 10 ms. With ±0.5 ms uncertainty, 11,590 did. Of the 2,250 lost guarantees, 980 allowed an earlier crossing and 1,270 could miss the deadline. The [two sampling intervals](#three-distances-at-unequal-intervals) remain exact. The age error is an assumption. Crossing a line does not establish a landing.

## Which impulses belong to the next interval?

A new impulse counts toward the [sensory forecast](src/ToeSequence.cs) when it leaves a sensory cell. An impulse already travelling when the forecast starts still costs energy on arrival. The [energy calculation](src/HeatWaterBalance.cs) tracks both edges of the interval. Arrivals equal new emissions plus impulses carried in, less those still travelling at the end.

In one example, three pads on the right rose from 0.25 to 0.50 over 300–325 ms. On the left the load stayed at 0.75 or fell to 0.50. The first change relay fired at 335 ms. With 25 ms sampling that event became available at 350 ms. The two forecasts therefore cover different intervals.

| Left foot | Cost at 336–460 ms | Cost at 351–475 ms | Both feet through 600 ms |
|---|---:|---:|---:|
| Held | 164.5 | 171 | 1,350.5 |
| Fell | 170 | 154 | 1,313.5 |

The order flips between intervals. In both traces the metabolic input by 600 ms was 1.48556 J/kg and net water change was +0.01623 mg/kg. The extra 37 units in the held case remained as a local energy deficit. Stored heat was 0.81217 versus 0.80313 J/kg. Each unit represents 1/4096 J/kg in [this synthetic comparison](tests/Measure-ToeSequence.ps1).

## Three distances at unequal intervals

[Lovebird flights to a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/) motivate a separate geometry check. Keep the latest interval at 25 or 40 ms, then use 40 or 25 ms respectively for the earlier interval. The oldest distance now always dates from 65 ms ago. The nearer interval carries its own fraction of those 65 ms in the triangular average of slowing.

[Across 14,400 synthetic approaches](tests/Measure-SupportEdge.ps1), `-UnevenGap` resolved 80 crossings and 40 misses that [equal spacing](#one-motion-behind-three-measurements) left open. It also made 200 previously certain crossings uncertain. In total 6,650 crossed within 10 ms for all admissible histories, 3,640 were beyond the horizon, 400 allowed initial contact and 3,710 remained open. These are geometric bounds on crossing a line. No landing was commanded or observed.

## The same total pressure on two feet

[Lovebird experiments measured grip and pulling force separately](https://doi.org/10.1242/jeb.244818). [A study of laying hens measured foot contact area and peak force](https://doi.org/10.3382/ps.2010-01025). Our inputs are normalized pad readings. Their sum does not tell us the force in newtons or whether a parrot could keep its grip.

Three pairs of pads start at 0.75 on one foot and 0.25 on the other. At 400 ms a [detached copy](src/PlantarAfferents.cs) shifts the same amount across each pair. The [balance](src/HeatWaterBalance.cs) follows local energy use, heat and water through 1 s. The total pressure reading never changes.

| Shift per pair | Cost over 1 s with a 1 ms shift | Cost with a 100 ms shift |
|---|---:|---:|
| 0 | 2,001 | 2,001 |
| 0.25 | 2,179 | 2,138 |
| 0.50 | 2,216 | 2,249 |
| 0.75 | 2,063.5 | 2,141.5 |

A slower shift reduced demand in one case and increased it in two others. At 0.75, shifting over 1 or 25 ms cost the same. The receiving foot still owed 619.1875 or 614.4375 units respectively. Stored heat differed by 0.000324 J/kg and net water change by 0.000162 mg/kg. One model unit is 1/4096 J/kg. [All 24 traces](tests/Measure-ToeSequence.ps1) matched independent replay through the regular input path. Use `-PressureShift`. These values are assumptions and simulation outputs. No African grey was measured.

## One motion behind three measurements

[Lovebirds have been studied on a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). In our [earlier geometry](#three-distances-to-a-moving-perch) two overlapping intervals could imply incompatible slowing. The new calculation requires one history for the current distance *x* and earlier distances *u* and *w*, sampled *h* seconds apart. The second difference `(w−2u+x)/h²` averages relative slowing with triangular weights. It must lie within the assumed range of nominal slowing ±400 px/s².

Take reports of 18, 8 and 2 px on a 2 px grid, 25 ms apart. At nominal slowing of 1,600 px/s² the largest possible current distance falls from 2.75 to 2.25 px. Even the slowest case covers 2.35 px within 10 ms. [Across 14,400 cases](tests/Measure-SupportEdge.ps1), `-SharedGap` narrows 320 distance intervals. It resolves 50 additional crossings, for 6,770 certain crossings, 3,600 beyond the horizon, 400 possible initial contacts and 3,630 unresolved. Crossing the reference line cannot confirm a landing. The calculation has no connection to flight control.

## What happens when the load comes off?

[Pacific parrotlets adjusted their toes at surface contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Chicken ankle recordings](https://pubmed.ncbi.nlm.nih.gov/1436491/) provide comparative sensory data. Neither establishes the response of an African grey’s foot during unloading.

The [previous calculation](#what-outlasts-the-last-impulse) let existing impulses finish travelling but stopped new emissions. We now copy [tissue strain, the adapting reference, sensory cells and downstream signals](src/PlantarAfferents.cs) and reduce pressure linearly to zero. A falling load can itself excite sensory cells. Replaying all [48 pressure traces](tests/Measure-ToeSequence.ps1) through the ordinary input path reproduced the projected counts, heat integral and net water change. Use `-PressureRelease` to inspect them.

| Release starting at 400 ms | New impulses | Last charge | Both reserves full | Total cost in model units |
|---|---:|---:|---:|---:|
| No new emissions | 0 | 419 ms | 694 ms | 833.5 |
| Release over 1 ms | 111 | 520 ms | 945 ms | 1,188.5 |
| Release over 25 ms | 147 | 543 ms | 997 ms | 1,303.5 |
| Release over 100 ms | 231 | 591 ms | 1,223 ms | 1,572.5 |

The starting foot carried the earlier load. Each unit is 1/4096 J/kg. With a 1 ms release, 114 impulses arrived after the cut, including three already in transit. At 3 s the [balance](src/HeatWaterBalance.cs) showed 2.49427 J/kg of stored heat and a water change of −0.02295 mg/kg. All timings and costs are model assumptions.

## Three distances to a moving perch

[Lovebirds adjusted approach velocity on a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). We asked how much an earlier measurement can constrain the [speed inferred from two rounded distances](#the-speed-between-two-samples). Here the intervals are exact, 25 or 40 ms. Relative slowing can vary by ±400 px/s².

Take reports of 18, 8 and 2 px at 25 ms intervals, rounded to the nearest 2 px. The last report alone admits 3 px. At that gap, with nominal slowing of 1,000 px/s², the two intervals together would require at least 245 px/s and at most 232.5 px/s. Removing incompatible gaps leaves 1–2.375 px. Even the slowest remaining approach reaches the line within 10 ms.

[Export 14,400 synthetic cases with `-ThirdGap`](tests/Measure-SupportEdge.ps1). Of 4,200 uncertain cases, 330 became guaranteed crossings and 190 fell beyond 10 ms. The [calculation](tests/ReturnedRailChecks.cs) gives outer bounds. Compatible speed intervals alone cannot prove that one acceleration history produced all three reports. The flight controller is unchanged.

## What outlasts the last impulse?

[Chicken ankle recordings](https://pubmed.ncbi.nlm.nih.gov/1436491/) provide comparative sensory data. [A rodent brain energy model](https://pubmed.ncbi.nlm.nih.gov/11598490/) distinguished the costs of impulses and postsynaptic activity. [Verdin measurements](https://pubmed.ncbi.nlm.nih.gov/9318103/) distinguished respiratory and skin losses. None supplies the numerical parameters for an African grey.

We copied the [delay lines, currents and relay cells](src/PlantarAfferents.cs) at a chosen millisecond. In the copy we stopped new emissions. A second calculation stopped all new charges immediately. Both [energy budgets](src/HeatWaterBalance.cs) continued to replenish the two foot reserves and account for evaporative cooling. The original observation stream continued unchanged.

At 400 ms, three impulses were still travelling. They arrived at 403 ms. The relays fired eleven more times, the last at 419 ms. With two units per arrival and half a unit per relay spike, stopping all charges missed 11.5 units of demand (one unit is 1/4096 J/kg).

| Foot carrying the earlier load | Full reserves if all charges stop | Full reserves with residual activity | Respiratory loss still pending at refill, mg/kg |
|---|---:|---:|---:|
| Starting foot | 688 ms | 694 ms | 0.031512 |
| Responding foot | 680 ms | 690 ms | 0.031535 |

With the [600 ms respiratory time constant](#when-cooling-follows-a-signal) and the earlier load on the starting foot, 0.000675 mg/kg was still pending at 3 s. Stored heat was 2.42093 J/kg and water change was −0.01628 mg/kg. [Export all 144 comparisons with `-QuietTail`](tests/Measure-ToeSequence.ps1). At cuts of 900 and 1,300 ms no further spikes remained in these copies. Pressure on a real foot could still cause new emissions.

## Half a millisecond between samples

[Lovebirds adjusted approach velocity on a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). In the [geometry comparison](tests/ReturnedRailChecks.cs), the final capture and the following 10 ms deadline stay fixed. Only the time back to the earlier sample is uncertain. We checked that for these gaps a longer interval always implies a lower inferred closing speed. We retained [variable slowing before and after the sample](#the-speed-between-two-samples).

| Uncertainty in elapsed time | Guaranteed crossings | Beyond 10 ms | Possible initial contact | Unresolved |
|---|---:|---:|---:|---:|
| Exact | 6,390 | 3,410 | 400 | 4,200 |
| ±0.5 ms | 6,240 | 3,260 | 400 | 4,500 |
| ±1 ms | 6,110 | 3,210 | 400 | 4,680 |
| ±2 ms | 5,690 | 2,770 | 400 | 5,540 |

[Export 43,200 synthetic cases with `-IntervalGap`](tests/Measure-SupportEdge.ps1). At ±0.5 ms, 150 previously certain crossings and 150 previously certain misses became uncertain. This says how much the calculation depends on timing. It gives no count of actual landing failures and changes no flight controls.

## When cooling follows a signal

[Measurements in verdins separated water lost through breathing and skin](https://pubmed.ncbi.nlm.nih.gov/9318103/). [Two Australian parrot species showed changes in metabolism and evaporation in the heat](https://pubmed.ncbi.nlm.nih.gov/29440360/). Neither study measured a respiratory response to signals from an African grey’s foot. The coupling, delay and rates below are modelling choices.

[The balance calculation](src/HeatWaterBalance.cs) tracks the energy needed to replenish reserves after sensory activity. Each extra joule of metabolic input adds 0.1875 mg to a projected respiratory loss. Every millisecond, including the first, the model releases a fraction 1 − exp(−1/τ) of the outstanding amount, with τ in milliseconds. At τ = 0 the release is immediate. Only released water leaves the balance and cools it at 2 J/mg. Baseline skin and respiratory losses each remain at 0.125 mg/kg/s.

[Export 2,880 readings with `-Breathing`](tests/Measure-ToeSequence.ps1). Here the pressure ramps start 600 ms apart, with the earlier load on the responding foot. We compare three seconds of activity. Overlap measures time below the initial water level while stored heat is positive.

| τ, ms | Overlap, s | Water change, mg/kg | Stored heat, J/kg |
|---:|---:|---:|---:|
| 0 | 2.9940 | −0.05275 | 2.77755 |
| 50 | 2.8546 | −0.05275 | 2.77755 |
| 250 | 2.2012 | −0.05238 | 2.77830 |
| 600 | 1.3153 | −0.04405 | 2.79496 |

At 600 ms, 0.008705 mg/kg was still pending. That accounts for the 0.01741 J/kg difference in heat relative to immediate release. With the earlier load on the starting foot, overlap was shorter at 1.2977 s, yet the integrated water deficit was larger at 0.03339 versus 0.03174 mg·s/kg. These balances do not set thirst or health.

## The speed between two samples

[Lovebirds adjusted approach velocity when landing on a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). In the [separate geometry calculation](tests/ReturnedRailChecks.cs), we allowed relative slowing to vary by ±400 px/s² **between the two measurements** as well as after the second. For sample spacing h in seconds this widens the inferred speed interval by 200h on each side, or 5 px/s at 25 ms and 8 px/s at 40 ms.

Consider gaps reported as 10 and 2 px, rounded to the nearest pixel 25 ms apart. At 1,600 px/s² of prior slowing, even the slowest case reaches the line by 10 ms with the largest allowed subsequent slowing. Yet gaps of 9.51 and 2.49 px give the same reports. With slowing of 2,000 px/s² throughout, closing speed is 255.8 px/s and the next 10 ms cover only 2.458 px.

[Export 14,400 cases with `-ChangingGap`](tests/Measure-SupportEdge.ps1). Compared with [constant prior slowing](#two-distances-and-one-speed), 200 guaranteed crossings and 20 guaranteed misses became uncertain. We kept the measured positions, the deadline and the live flight controls unchanged.

## When the same water loss happens earlier

[Chicken ankle recordings](https://pubmed.ncbi.nlm.nih.gov/1436491/) provide comparative sensory data. [Measurements in two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/) link metabolic rate and evaporative water loss under heat exposure. The following rates and timing are synthetic. They have no African grey calibration.

The [balance model](src/HeatWaterBalance.cs) can now read a different exchange rate at each millisecond of a foot pressure sequence. [Export 2,160 samples with `-TimedFlux`](tests/Measure-ToeSequence.ps1). Over three seconds, evaporation rose from 0.25 to 0.3125 mg/kg/s for just one second. Moving that second from first to last left the total at 0.8125 mg/kg and increased the time integral of stored heat by 0.250 J·s/kg. Final heat and water balances were unchanged within each sequence.

When the responding foot carried the earlier load and evaporation rose in the first second, two sequences reached the same minimum water balance. The time spent below the initial water level while stored heat was positive differed.

| Pressure spacing | Minimum water change, mg/kg | Overlap, s | Heat integral during overlap, J·s/kg |
|---:|---:|---:|---:|
| 100 ms | −0.008530 | 1.15606 | 0.88290 |
| 200 ms | −0.008530 | 1.13975 | 0.88711 |
| 600 ms | −0.010496 | 1.17196 | 0.83865 |

Increasing evaporation in the middle or last second gave zero overlap. These calculations do not change thirst or health.

## Two distances and one speed

[Lovebirds adjusted their approach to a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). [Pacific parrotlets adjusted their feet at contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). We examined only the geometry before contact.

[Two rounded gaps](tests/ReturnedRailChecks.cs) give a speed estimate. For earlier gap U, current gap X, interval h and constant relative slowing d over that interval, closing speed is (U − X)/h − dh/2. A larger X means a lower speed for the same U. Pairing the highest speed with the longest gap would use incompatible measurements.

[Export 14,400 cases with `-PairedGap`](tests/Measure-SupportEdge.ps1). We allowed acceleration to change by up to ±400 px/s² after capture. Respecting the shared measurement tightened 1,610 upper speed bounds. The counts for crossing within 10 ms stayed the same. There were 6,590 guaranteed crossings, 3,430 beyond the horizon, 400 possible initial contacts and 3,980 unresolved cases.

At a grid spacing of 2 px, a 40 ms lookback guaranteed 140 of 1,800 crossings, compared with 150 at 25 ms. A longer lookback can narrow a speed interval while rounding shifts its centre. No landing boundary changed.

## When two pressure pulses come close

[Chicken ankle afferents showed different adaptation rates](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Pacific parrotlets adjusted their toes upon contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Two Australian parrot species provided comparative metabolic and water loss data](https://pubmed.ncbi.nlm.nih.gov/29440360/). We chose the intervals, signal costs and replenishment rates for the simulation. The results below are synthetic and have no African grey calibration.

The [balance](src/HeatWaterBalance.cs) now retains cumulative emission, arrival and relay counts beyond the rolling pressure window. [Export 2,880 readings with `-CloseFoot`](tests/Measure-ToeSequence.ps1). We repeated three pressure ramps at six spacings. One emission costs one unit, an arrival two and a relay pulse half a unit. One unit is 1/4096 J/kg. Each emitted impulse had arrived by 3 s.

| Start spacing, ms | Emissions | Relay pulses | Total cost, units | Peak required on responding foot, units |
|---:|---:|---:|---:|---:|
| 100 | 696 | 269 | 2,222.5 | 1,049.75 |
| 125 | 732 | 275 | 2,333.5 | 1,106.25 |
| 150 | 750 | 284 | 2,392 | 1,133.75 |
| 200 | 795 | 302 | 2,536 | 1,197.5 |
| 300 | 813 | 308 | 2,593 | 1,156.25 |
| 600 | 813 | 308 | 2,593 | 882.94 |

Here the responding foot carried the earlier steady load. At 200 ms, less time for recovery raised the peak requirement despite a lower total cost than at 300 ms. At 3 s, metabolic input, stored heat and net water gain were 6.82552 J/kg, 3.07552 J/kg and 0.10319 mg/kg at 200 ms, compared with 6.84408 J/kg, 3.09408 J/kg and 0.10551 mg/kg at 300 ms.

## When speed is rounded too

[Lovebirds adjusted approach speed while landing on moving supports](https://pubmed.ncbi.nlm.nih.gov/40260591/). In the [separate crossing calculation](tests/ReturnedRailChecks.cs), the remaining distance and closing speed each have independent rounding errors of up to half a grid step. We combine the fastest admissible start with the shortest gap for the earliest arrival. For the latest, we use the slowest start and longest gap. Closing speed must remain positive throughout the 10 ms horizon.

[Export 21,600 combinations with `-RoundedPair`](tests/Measure-SupportEdge.ps1). Each cell counts guaranteed crossings out of the same 1,800 cases. Additional acceleration can vary within ±400 px/s².

| Gap grid, px | Exact speed | 4 px/s grid | 16 px/s grid | 64 px/s grid |
|---:|---:|---:|---:|---:|
| 0.25 | 1,200 | 1,200 | 1,200 | 1,070 |
| 0.5 | 1,180 | 1,180 | 1,170 | 1,030 |
| 1 | 830 | 820 | 800 | 700 |
| 2 | 400 | 400 | 400 | 220 |

Across the three speed grids, 640 previously guaranteed crossings and 770 previously guaranteed misses became uncertain. Possible initial contact stays separate. These counts do not measure jumps in the live animation or change its collision boundaries.

## Two loads and one recovery time

[Chicken ankle afferents differ in how they adapt to pressure](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Pacific parrotlets adjusted their toes at contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Two Australian parrot species provided comparative metabolic and water loss measurements](https://pubmed.ncbi.nlm.nih.gov/29440360/). We chose the signal costs and replenishment rates for the simulation. These values have no African grey calibration.

The [balance](src/HeatWaterBalance.cs) now integrates each foot’s outstanding energy deficit over time, averaging the endpoints of every millisecond. This quantity measures how much energy was missing and for how long. It adds no cost. One unit is 1/4096 J/kg.

[Export 2,400 observations with `-RepeatFoot`](tests/Measure-ToeSequence.ps1). We repeated three pressure ramps, leaving the early sustained load on a separate toe in the first sequence only. With that load on the responding foot and half the other foot’s unused replenishment rate available, we got the following results for the responding foot.

| Start spacing, ms | Peak reserve required, units | Deficit integral, unit seconds | Both stores full again, ms from start |
|---:|---:|---:|---:|
| 600 | 882.94 | 872.82 | 2,041 |
| 800 | 674.25 | 696.07 | 2,041 |
| 1,000 | 674.25 | 580.99 | 2,109 |

At 3 s all runs had the same metabolic input (6.84408 J/kg), stored heat (3.09408 J/kg) and net water gain (0.10551 mg/kg). Taking the final reading alone would hide the differences.

## The gap between two pixels

[Lovebirds adjusted their approach to a moving support](https://pubmed.ncbi.nlm.nih.gov/40260591/). In [7,200 synthetic measurements with `-RoundedGap`](tests/Measure-SupportEdge.ps1) we rounded the last remaining gap and allowed half a grid step of error on either side. Closing speed starts at a known value. Additional acceleration can vary within ±400 px/s² for 10 ms.

| Grid, px | Certain crossing | Beyond 10 ms | Possible initial contact | Uncertain arrival |
|---:|---:|---:|---:|---:|
| 0.25 | 1,200 | 600 | 0 | 0 |
| 0.5 | 1,180 | 600 | 0 | 20 |
| 1 | 830 | 600 | 0 | 370 |
| 2 | 400 | 400 | 200 | 800 |

The [geometry check](tests/ReturnedRailChecks.cs) gives time and speed bounds only for a guaranteed crossing from a positive gap. In 910 of the 3,610 guaranteed crossings the fastest path gained speed. The far edge of the interval then gave the highest speed even though the near edge gave the earliest crossing. This calculation stays separate from live flight and collision handling.

## After the last pressure pulse

[Chicken ankle receptors varied in their adaptation to stimulation](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Pacific parrotlets adjusted their toes upon contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Metabolism and evaporative water loss were measured in two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/). These comparisons motivate separate measurements. The loads, conversion costs and times below belong to a numerical model. They have no African grey calibration.

The [balance](src/HeatWaterBalance.cs) records the last signal expenditure and the first subsequent millisecond with both local stores full. New spending clears the previous recovery time. [Export 1,200 observations with `-ReleasedFoot`](tests/Measure-ToeSequence.ps1). Steady pressure on a separate toe ends at 400 ms. The final ramp reaches zero at 480 ms. Signals still cost energy through 599 ms.

Each run consumes 1,532.5 units of 1/4096 J/kg. Each foot can use half of the other foot’s unused replenishment rate in the comparison below. Reading every millisecond or every 250 ms yields the same recovery time.

| Earlier steady load | Both full at ms | Metabolic input J/kg | Stored heat J/kg | Net water gain mg/kg |
|---|---:|---:|---:|---:|
| Starting foot | 1,187 | 2.99886 | 1.43636 | 0.06236 |
| Responding foot | 1,256 | 2.99697 | 1.43589 | 0.06212 |

The final three columns are measured at 1,250 ms. At that instant the second arrangement still owes 5.8125 units. An empty recovery field means the model has yet to observe both stores full after the latest draw.

## Earlier can also mean slower

[Lovebirds adjusted approach speed while landing on moving supports](https://pubmed.ncbi.nlm.nih.gov/40260591/). In the [isolated geometry](tests/ReturnedRailChecks.cs) the additional acceleration is +400 or −400 px/s² and reverses 3 ms after the last measurement. The observation horizon is 10 ms. For positive closing speed, integrating twice the acceleration over the same distance gives the change in speed squared. The two constant extremes therefore bound crossing speed even when acceleration varies.

[Export 3,600 paths with `-SwitchedEntry`](tests/Measure-SupportEdge.ps1). Of 2,400 crossings, 1,200 were earlier and slower or later and faster than the corresponding unperturbed path. In one example the crossing moved from 7.864 to 7.851 ms while speed fell from 219.636 to 218.909 px/s. Inferring speed from distance and time under constant acceleration gave absolute errors of 0.429–1.489 px/s. The other 1,200 paths have no observed crossing. No live trajectory or collision boundary changed.

## Two descriptions of one perch

The [reader](src/NeighbourHabitat.cs) can compare the usual `perch` with an optional `perchExactPx` in the same report. Both use the same endpoint order, origin and physical desktop pixels. The extra field carries `x0, y0, x1, y1` before rounding and a positive integer `sampledUtcMs` no later than publication. A measurement expires once its age exceeds 3,000 ms, including when a report is reused.

The [panel](src/CareReading.cs) can show the largest absolute coordinate difference and sample age. A [synthetic report](tests/PeerStampChecks.cs) with a negative horizontal origin and scale 1.5 gives a 0.75 px difference. We apply no second scaling. The original endpoints still define the perch even if the extra field is missing, invalid or stale. This comparison alone cannot establish motion or identify a cause of visible jumps.

## Speed at the crossing

[Lovebirds varied approach speed when landing on a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). In [5,400 synthetic paths with `-EntrySpeed`](tests/Measure-SupportEdge.ps1) we held the final measured gap and closing speed fixed within each triplet. Only subsequent approach acceleration changed by −400, 0 or +400 px/s². At 10 ms the speed difference from the middle path is exactly ±4 px/s and the gap changes by 0.02 px in the opposite direction.

[Two calculations](tests/ReturnedRailChecks.cs) locate the first crossing of the reference line within 10 ms. For gap G, closing speed V and constant relative slowing D we use 2G / (V + √(V² − 2DG)) and check against interval bisection. All three paths crossed in 1,200 triplets. The remaining 600 have blank entry times and speeds. At each path’s own crossing, the slower cases averaged 2.285 px/s less and the faster cases 2.264 px/s more than the middle path. This isolated geometry does not move a bird or change a collision boundary.

## One window split across two packets

A 40 ms sound window may end partway through a packet. Subtracting the queued samples and the unused part of the packet in separate steps sometimes shifted its end by one representable time step. The [hearing code](src/Hearing.cs) now subtracts both together. It uses the original counter when the sample timing fits the timer grid exactly.

[Export 2,304 synthetic queries with `-WindowClock`](tests/Measure-SightForecast.ps1). We used eight packet layouts and queried one floating-point step before, exactly at and one step after the end. At the boundary, 290 missing observations were restored. Immediately before it, 120 premature readings were withheld. Half of each group represented silence. A missing measurement stays distinct from a quiet window. These counts describe the timing check, with no microphone or speaker identification involved.

## Between the three timestamps

[Lovebirds adjusted approach speed on a moving perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). The [previous geometry](#three-possible-ages-for-one-speed-reading) allowed three discrete ages for the older of two speed readings. Now any age from 4 to 6 ms is possible, limited by elapsed time.

The nominal speed changes linearly. We bound it at the ends and interpolate those bounds. Within each time cell we widen the speed change at the midpoint by 400 px/s² times half the cell duration. We keep the greatest travel distance consistent with a cell and the latest reading. This gives a conservative lower bound on remaining distance.

[Export 75,600 geometries with `-ContinuousSpeed`](tests/Measure-SupportEdge.ps1). For a reading really 4.5 ms old at 1 px/s resolution, the number of tighter bounds compared with using the latest reading alone rose from 1,440 with one cell to 4,980 with eight and 5,160 with sixteen. All three admitted 25,220 updates. Knowing the exact age admitted 25,222. No late update passed at five sampled ages and two resolutions. The calculation remains separate from flight control.

## The first camera frame and the first sample

A camera frame and the beginning of a sound can share a timestamp. Converting delivery time to seconds before subtracting the audio queue sometimes places that first frame just outside the sound. Widening the interval also admits a frame one representable step late. We rejected that approach.

[The device clock](src/Hearing.cs) now retains the original timer count. When the timer has an integral number of ticks per audio sample and the decoder offset fits that grid exactly, we subtract before converting to seconds. We leave fractional positions between ticks and clocks without this information on the original path. [The face interval](src/People.cs) still uses a strict comparison.

[Export 1,728 synthetic cases with `-PartnerOnset`](tests/Measure-SightForecast.ps1). With a 10 MHz timer and 16 kHz audio, 48 word onsets recovered their simultaneous frame. In 16 of these, the frame covered the entire clip and restored the sound association. In the other 32, the word began later in the clip. All frames one microsecond late stayed outside. Every sound counted once. This measures timing without a camera or recording and establishes no speaker identity.

## Three possible ages for one speed reading

[Lovebirds adjusted speed while landing on a moving perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). In our [two-reading geometry](#two-speeds-on-one-approach), suppose the older reading is exactly 4, 5 or 6 ms old, capped by the elapsed delay. For each possible age we bound travel using both speeds and the same ±400 px/s² limit on extra acceleration. We retain the largest feasible travel distance. If no age works we use the latest reading alone.

[Export 75,600 geometries with `-DiscreteSpeed`](tests/Measure-SupportEdge.ps1). Each cell counts timely approvals for actual ages **4 / 5 / 6 ms** respectively.

| Resolution | Latest only | Three possible ages | Exact age known |
|---|---:|---:|---:|
| 1 px/s | 25,220 / 25,220 / 25,220 | 25,222 / 25,220 / 25,220 | 25,222 / 25,222 / 25,220 |
| 4 px/s | 25,184 / 25,184 / 25,184 | 25,188 / 25,186 / 25,184 | 25,188 / 25,190 / 25,184 |

Assuming 5 ms when the reading was 4 ms old admitted two late updates at each resolution. The three-age calculation admitted none on this grid. It does not cover intermediate ages or explain a visible jump. Flight control is unchanged.

## One sound in two queues

[Chapters 2](https://ereader.perlego.com/1/book/1812692/8) and [8 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/14) prompted us to separate repeated presentations from evidence for a relationship. [Alex selected objects using multiple attributes](https://pubmed.ncbi.nlm.nih.gov/1395498/). Our narrower question is whether a second report adds a new observation at all.

Subtracting different queue delays from two delivery times can yield slightly different end times for the same nonverbal sound. [Hearing memory](src/LanguageMemory.cs) now tolerates numerical error when comparing those times. The [association check](src/Cognition.cs) applies the same precision to the existing 30 s minimum interval. Times keep their fractional part.

[Export 1,152 synthetic cases with `-SoundReplay`](tests/Measure-SightForecast.ps1). We varied queue length, clock origin and sampling phase. At zero separation we removed 21 extra hearings and their location counts. At exactly 30 s we restored 46 valid pairings. The remaining 1,085 outcomes, including all controls one sample either side at 16 kHz, stayed unchanged. No recording was used. This measures timing alone and says nothing about identifying a speaker or understanding words.

## Two speeds on one approach

[Lovebirds adjusted approach speed on a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). Our isolated geometry uses two rounded readings of closing speed, at delivery and up to 5 ms earlier. We use the position history and bound additional acceleration by ±400 px/s². Between readings we integrate the highest speed consistent with both endpoints.

[Export 75,600 synthetic approaches with `-PairedSpeed`](tests/Measure-SupportEdge.ps1). A larger lower bound on remaining distance rarely changes whether a timely update is possible.

| Speed resolution | Tighter lower bound | Accepted with better single reading | Accepted with both |
|---|---:|---:|---:|
| 1 px/s | 12,540 | 25,220 | 25,222 |
| 2 px/s | 7,320 | 25,210 | 25,210 |
| 4 px/s | 5,680 | 25,190 | 25,190 |
| 8 px/s | 1,320 | 25,188 | 25,188 |

The two gains mirror the same geometry. At 7.36 ms delay the bound rose from −0.000966 to +0.000634 px. No accepted case was lost and no late update passed on this grid. This tiny difference does not explain a visible jump. Flight control is unchanged.

## When sight expires after a word begins

[Alex’s comparisons](https://pubmed.ncbi.nlm.nih.gov/16812572/) and [chapters 5](https://ereader.perlego.com/1/book/1812692/11) and [6 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) raise a practical question for a model. When were both objects actually available for comparison?

A pair was confirmed 2.5 seconds before a word. The current view expired after three seconds. If the second object left sight 500 ms after word onset, the [word memory](src/LanguageMemory.cs) kept the pair. Just 0.125 ms later, a matching report from before the word could erase it. The model now checks whether the existing comparison was valid at word onset on both clocks. It still requires a valid frame showing the second withdrawal. No current view is extended.

[Export 1,152 cases with `-CompanionAge`](tests/Measure-SightForecast.ps1). At 500.125 and 625 ms, 16 lost comparisons were recovered in total. The other 1,136 outcomes stayed unchanged. All 552 delayed controls withheld credit. This tests the timing of evidence. It does not show that the model understood the word.

## When a timestamp is an interval

[Lovebirds adjusted approach velocity on a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). In the [previous calculation](#how-old-is-the-speed-reading) we knew the age of the speed reading. Here the reported age is 5 ± 1 ms, limited by the time available. We bound the motion across this whole interval using the rounded position history and the same 400 px/s² limit on extra acceleration. Only the synthetic instrument knows the actual age.

[Export 75,600 geometries with `-UncertainSpeed`](tests/Measure-SupportEdge.ps1). Each count uses the original eligibility check and requires a positive lower bound on remaining distance.

| Speed resolution | 4 ms | 5 ms | 6 ms |
|---|---:|---:|---:|
| 1 px/s | 25,210 | 25,180 | 25,170 |
| 4 px/s | 25,174 | 25,172 | 25,170 |

When the actual age was 4 ms, assuming exactly 5 ms admitted two late updates at each resolution. The interval calculation admitted none on this grid. At 6 ms it recovered no extra updates beyond the 25,170 available without a speed reading. This result is confined to the geometry check. Flight control is unchanged.

## A report between two losses of view

[Alex’s comparisons of two objects](https://pubmed.ncbi.nlm.nih.gov/16812572/) and [chapters 5](https://ereader.perlego.com/1/book/1812692/11) and [6 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) motivate a narrower software question. Can the model keep the pair that was visible when a word began?

The first object left view 250 ms after onset, the second at 375 ms. Between those moments a delayed report from before the word replaced the remaining object's measurement with an identical one. The [memory](src/LanguageMemory.cs) still pointed to the old measurement. Another matching report at 875 ms then erased the comparison. The memory now follows a replacement only if it directly succeeds the tracked measurement and both surfaces still match. The original observation time stays fixed.

[Export 1,152 cases with `-BetweenLoss`](tests/Measure-SightForecast.ps1). We recovered 24 comparisons and left 1,128 outcomes unchanged. All 552 delayed controls withheld credit. Neither hidden object regained visibility. This test measures continuity of evidence, without testing word comprehension.

## How old is the speed reading?

[Lovebirds adjusted approach speed when landing on a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). Our [earlier calculation](#estimating-speed-from-rounded-positions) assumed a speed reading at delivery. Here we estimate the motion up to the actual reading, then allow up to 400 px/s² of extra acceleration for the remaining interval. The reading can be no older than the interval itself.

[Export both delays with `-AgedSpeed`](tests/Measure-SupportEdge.ps1). Each row counts accepted updates in 75,600 synthetic approaches. None came after the crossing when the timestamp was used.

| Maximum age | 1 px/s | 2 px/s | 4 px/s | 8 px/s |
|---|---:|---:|---:|---:|
| 0 ms | 25,220 | 25,210 | 25,184 | 25,188 |
| 2 ms | 25,216 | 25,212 | 25,190 | 25,186 |
| 5 ms | 25,202 | 25,180 | 25,186 | 25,170 |

Treating the 5 ms old measurement as current admitted two late updates at each of the two finest resolutions. In one example the estimated gap was +0.001558 px while the actual gap was −0.000248 px. This is a subpixel boundary case. It does not explain a visible jump in the running simulation. No flight control changed.

## When both objects leave view

[Chapters 5](https://ereader.perlego.com/1/book/1812692/11) and [6 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) discuss comparisons between objects. [Pepperberg tested Alex on similarities and differences](https://pubmed.ncbi.nlm.nih.gov/16812572/). Our narrower question concerns whether both objects were available when a word began.

The [word memory](src/LanguageMemory.cs) can now keep an established pair through a joint loss of view 250 ms after onset, or a second loss 125 ms later. One or two delayed reports must match both original surfaces. Neither hidden object returns to current sight. A missing second frame provides no evidence for the second loss.

[Export 1,152 cases with `-BothHidden`](tests/Measure-SightForecast.ps1). We recovered 32 delayed comparisons. The other 1,120 cases stayed unchanged. All 544 delayed controls withheld comparison credit. This tests memory timing alone. It does not demonstrate word comprehension.

## Estimating speed from rounded positions

[Lovebirds adjusted approach velocity when landing on a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). In our [earlier calculation](#what-a-speed-reading-can-recover), an ideal instrument measured the change in speed separately. Here the synthetic instrument reports only total bird speed at delivery. We bound the expected speed using each triple of rounded positions from the preceding 100 ms, assuming quadratic motion. Subtracting that interval leaves a range of possible speed changes. We retain the 400 px/s² limit on extra acceleration.

[Export 75,600 cases with `-TotalSpeed`](tests/Measure-SupportEdge.ps1). Against 25,170 accepted updates without the reading, rounding to 1, 2, 4 and 8 px/s recovered 50, 40, 14 and 18 respectively. None were late on this grid. At 1 px/s, 38 gains involved braking, 12 unchanged speed and none extra acceleration. Coarser rounding moves the bin boundaries, so the counts need not decrease at every step. This is a geometry calculation only. Live flight is unchanged.

## Two reports on opposite sides of a turn

[Alex’s comparison tasks](https://pubmed.ncbi.nlm.nih.gov/16812572/) and [chapter 5 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/11) motivate keeping the original pair available for comparison. In the [earlier check](#keeping-an-earlier-pair-together) only one report was late. With two, a matching first report changed the latest capture time. That caused the second to erase a valid comparison.

The two images were captured 1.25 and 0.25 seconds before the word. They arrived 0.125 and 0.875 seconds after it began. One object left view at 0.25 seconds. [Word memory](src/LanguageMemory.cs) now records how far both measurements agreed, without changing the original comparison time. One changed surface breaks the chain.

[Export 192 cases with `-PairedReports`](tests/Measure-SightForecast.ps1). Eight lost comparisons were recovered. The other 184 cases were unchanged. All 88 delayed controls still withheld comparison credit. No hidden object reappeared. This checks timing and evidence retention alone.

## What a speed reading can recover

The [earlier approach calculation](#movement-during-delivery) allowed up to 400 px/s² of extra acceleration while a perch report was in transit. We now ask how much a separate, rounded reading of the extra speed at delivery could tell us. Even a final change of zero permits earlier movement. In 10 ms a point can speed up, brake and still travel an extra 0.01 px.

[Export 75,600 synthetic cases with `-SpeedBin`](tests/Measure-SupportEdge.ps1). Starting from 25,170 accepted reports, bin widths of 1, 2, 4 and 8 px/s recovered 50, 40, 38 and zero timely updates respectively. None were late on this grid. We kept the earlier eligibility check. The calculation assumes that the additional speed can be measured separately. No live sensor or flight control uses this assumption.

## Keeping an earlier pair together

In [chapters 5](https://ereader.perlego.com/1/book/1812692/11) and [6 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12), the question concerns a relation between two objects. [Pepperberg tested Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) on pairs that shared all, some or none of the tested attributes. Our narrower question is whether a delayed frame can erase a previously established pair.

Two images confirmed green and red patches 3.75 and 2.50 seconds before the word. Another frame was captured 1.25 seconds before onset. The red patch left view 0.25 seconds after onset. When that frame arrived 0.875 seconds after onset, [word memory](src/LanguageMemory.cs) lost the comparison.

It now briefly retains measurements of both surfaces when a turn removes one. Both classes, locations, outlines and attributes must still match. Reversing the detection order is harmless. Only the original comparison can count, once. No image is stored and the hidden patch cannot regain visibility this way.

[Export 192 cases with `-PairClosure`](tests/Measure-SightForecast.ps1). All 16 unchanged pairs now received one comparison, up from eight. None of the 88 delayed controls received one. They included a colour change on either side, displacement, a third object, clipping and loss before onset. All 184 other rows were unchanged. This check covers evidence retention. It cannot establish comprehension.

## Movement during delivery

[Lovebird landing measurements](https://pubmed.ncbi.nlm.nih.gov/40260591/) address approach velocity as well as a moving support. We extended the [reversing branch calculation](#a-reversal-between-readings) by changing the approaching point’s acceleration by −400, 0 or +400 px/s² from the first follow-up capture until delivery. No later movement is visible to that capture.

At 7.3 ms of delay, the positive change added 2.92 px/s of closing speed and 0.010658 px of travel. In one 80 Hz case the previous bound gave 0.010410 px to spare. The point was already 0.000248 px across.

[Export 75,600 cases with `-ApproachChange`](tests/Measure-SupportEdge.ps1). For a delay of *d* seconds we subtract 200 × *d*² pixels regardless of the imposed sign. The calculation retained 25,170 of 25,284 accepted updates, excluding eight late ones and 106 timely ones. No late acceptance remained on this grid. The acceleration limit is a numerical assumption confined to offline geometry. Flight control is unchanged.

## How old was the view when the word began?

The [single object check](#what-the-object-looked-like-at-word-onset) still lost evidence in two cases. An image could be recent enough when the word began but expire before the view closed. Or two delayed images could agree exactly, yet the first changed the latest capture time and made the second look unrelated.

[Word memory](src/LanguageMemory.cs) now checks the age of the image at word onset for an already confirmed association. A separate timestamp records how far identical measurements continued. The original observation time and the word’s eligibility interval stay fixed. A later image cannot put the object back in sight.

| Matching cases with late delivery | Preserved before | Preserved now |
|---|---:|---:|
| One image, view closed by 500 ms | 8/8 | 8/8 |
| One image, view closed after 500 ms | 0/12 | 12/12 |
| Two images, first arrived before the view closed | 0/20 | 20/20 |

[Export 736 cases with `-OpeningAge`](tests/Measure-SightForecast.ps1). Only the two visual weights changed in those 32 rows. In 308 delayed controls with no remaining sighting, neither weight rose. In another 20, a displaced patch stayed visible. The sound still counted just once per case. The distinction between features and object identity draws on [chapter 4 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/10) and [Alex’s feature task](https://pubmed.ncbi.nlm.nih.gov/1395498/). This measures timing consistency alone.

## A reversal between readings

The [previous calculation](#when-the-branch-changes-speed-between-readings) assumed the acceleration change held once it began. We now allow a disturbance between −400 and +400 px/s² to change sign. These are synthetic limits. [Lovebirds landing on a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/) provide a comparison for the question.

Even if the perch returns to its predicted position, its speed can differ. For a given final speed, accelerating early and braking late gives the greatest displacement. That extreme bounds how much speed the perch could have lost while still matching the measured position. We then allow maximum braking throughout the delivery delay.

On the first 13 delays, the earlier bound overstated the gap 2,848 times but accepted no late update. We added a **7.36 ms** delay near a crossing. At 80 Hz, with the reversal 3.125 ms after prediction, the earlier bound showed 0.00417 px left. The point was already 0.00121 px beyond the boundary.

[Export 25,200 cases with `-Reversal`](tests/Measure-SupportEdge.ps1). Across all 14 delays, overestimates fell from 3,128 to zero. The revised bound retained 8,428 of 8,456 accepted reports and excluded four late and 24 timely ones. This tradeoff is confined to the geometry test. The flight controller is unchanged.

## What the object looked like at word onset

[Chapter 4 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/10) separates questions of colour and shape. In [one experiment with Alex](https://pubmed.ncbi.nlm.nih.gov/1395498/), two properties identified one of seven objects and the question asked about a third. Our test concerns a prerequisite. Can a word keep its link to the appearance of one unambiguous object after it leaves view?

Two frames confirmed the object 3.75 and 2.50 seconds before the word. A third, identical frame was captured 1.25 seconds before it. The view closed 0.25 seconds after word onset. When the third frame arrived 0.875 seconds after onset, the [earlier code](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/3d1da257eed66f8add7ff05276ad4caa304868c2/jako-juli/jako/src/LanguageMemory.cs#L563-L570) kept the class association at 0.846 but reduced the feature and concept weights from one each to zero.

[Word memory](src/LanguageMemory.cs) briefly retains measurements of the confirmed surface during the delivery allowance. The delayed frame must match its position, extent, contour and attributes. A match preserves the original weights of one each. The object stays out of view, the word counts once and no pixels are retained.

[Export 80 cases with `-PriorFeature`](tests/Measure-SightForecast.ps1). All eight matching cases now agree across delivery and decoding orders. No feature vote appeared in the 36 delayed controls, including changed colour, displacement, ambiguous views and loss before the word. This check cannot establish comprehension.

## When the branch changes speed between readings

[Experiments with lovebirds](https://pubmed.ncbi.nlm.nih.gov/40260591/) studied landing on a swinging perch. Our separate geometry test asks what can be inferred from two position readings. The previous calculation placed the acceleration change at forecast time. If the change began later, the same measured displacement could conceal a larger change in speed.

At 80 Hz, the change in acceleration began 3.125 ms after the forecast. The next reading arrived at 19.8 ms, including 7.3 ms of delay. The previous calculation allowed another 0.00151 px. The point had already crossed by 0.01000 px.

The new lower bound permits one constant change of up to ±400 px/s² anywhere before the next capture. It uses the same rounded position to bound speed loss during delivery. [Export with `-DelayedChange`](tests/Measure-SupportEdge.ps1). We checked 540 approaches, 13 delays and five possible start times per interval.

| Across 35,100 cases | Earlier assumption | Uncertain onset |
|---|---:|---:|
| Gap overstated | 2,270 | 0 |
| Updates accepted | 5,456 | 5,448 |
| Already across when accepted | 8 | 0 |

The new calculation excluded 18 updates and recovered 10 timely ones. The limit is a simulation assumption. The flight controller does not use this experiment.

## Two images before the interruption

[Chapter 10 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) and [a grey parrot study of hidden objects](https://pubmed.ncbi.nlm.nih.gov/9090138/) motivate a distinction between remembered presence and current visibility. Our timing check asks a narrower question. If two frames were captured while an object was visible, can processing the second one late erase the encounter?

The [previous implementation](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/5d95f5a7e2b58d61c350a545bc1be297d52a2efb/jako-juli/jako/src/LanguageMemory.cs#L874-L883) correctly kept the object out of the current view. It also discarded a valid earlier confirmation. The [updated version](src/LanguageMemory.cs) keeps the timing and confirmation state for each interrupted class. It checks the immediately preceding capture. An intervening empty frame breaks the pair. A third uninterrupted image adds no extra weight. No image or feature vector is kept in this record.

| When the second view was captured relative to word onset | Weight with immediate delivery | Delayed, before fix | Delayed, now |
|---|---:|---:|---:|
| −1.50 s, view closed before the word | 0.900 | 0 | 0.900 |
| −1.50 s, view closed after the word began | 0.919 | 0 | 0.919 |
| +0.50 s | 0.967 | 0 | 0.967 |
| +2.50 s | 0.833 | 0 | 0.833 |
| +5.75 s, delivered after the six-second window | 0.617 | 0 | 0.617 |

The first images in the top two rows were captured at −2.75 and −1.875 s, respectively. Only the second had a view still open at word onset. Every row shows a word association weight. All five objects remained out of sight after the interruption.

[Export 160 cases with `-PriorSight`](tests/Measure-SightForecast.ps1). Delivery order now agrees in all 80 pairs. Of 32 corrected cases, 30 recovered weight. In the other two an isolated sighting was recorded as uncertain. The checks do not establish word comprehension.

## One measurement used twice

[Lovebirds time their approach to a moving perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). In our [straight approach comparison](#when-two-forecasts-are-both-late), the initial position of the branch also enters the calculation of its change in acceleration. Treating the two errors as independent allowed a worst case that could never occur.

We now use the same starting position in both terms. We also bound the approaching point using every triple of earlier observations. In the 7,020 cases this gave 3,378,960 triples. We independently solved the quadratic interpolation for each.

For example, at 80 Hz with a 7.3 ms delay and a 1/16 px grid, one lower bound rose from −0.057 to +0.033 px. The reference gap at delivery was +0.124 px. A positive lower bound means a gap still exists under the assumptions. The method cannot resolve the exact distance.

| Additional delay | Earlier usable updates | Now usable |
|---|---:|---:|
| 3.7 ms | 176 | 178 |
| 7 ms | 130 | 142 |
| 7.3 ms | 98 | 104 |
| All 13 delays | 1,840 | 1,860 |

All 20 late updates were still excluded. Ten timely updates remained uncertain. Closing speed error fell slightly, from 5.280 to 5.266 px/s RMS. [Export with `-JointMargin`](tests/Measure-SupportEdge.ps1). The branch has known drift and acceleration before the estimate, with a constant change afterwards. Only the rounded first follow-up reports that change. No flight command uses this calculation.

## One glimpse after a break in sight

[Chapter 10 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) and [work on hidden objects in grey parrots](https://pubmed.ncbi.nlm.nih.gov/9090138/) prompted us to separate memory from a fresh sighting. The following comparison tests only how the software handles timestamps.

A word starts at 0 s. The camera confirms an object at −3.5 s and captures it again at −1.5 s. At −0.75 s the object leaves the field of view. At +1 s it appears in a single new frame. A second object stays visible across the interruption.

| Delivery of the −1.5 s frame | [Earlier code](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/97abc1525fabc0735e03d439643f084bba0b07e6/jako-juli/jako/src/LanguageMemory.cs#L868-L880) | [Current code](src/LanguageMemory.cs) |
|---|---:|---:|
| Immediately | 0.767 | 0.767 |
| After the interruption, at +0.25 s | 0.933 | 0.767 |
| Same delay, another fresh frame at +2.5 s | 0.933 | 0.833 |

These are weights linking a word to its surroundings. The remaining 0.767 comes from the earlier encounter. The delayed frame can still record that the class was in the old image, but it no longer confirms a return. The separate camera comparison abstains when the opening view was incomplete.

[Export 64 cases with `-AcrossTurn`](tests/Measure-SightForecast.ps1). Only the 12 cases combining a lost object, its presence in the earlier image and delivery after the interruption changed. The other object was still visible at +1 s in all 64. We also [tightened a prior check](tests/MemberLossChecks.cs) that expected an extra visible class when processing was slow.

## When two forecasts are both late

[Lovebirds adjust their approaches to a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). In our separate straight-line example, can a new position arrive before both estimated crossing times and still be too late?

Yes. In one case a reading reached the calculation at 20.50 ms. The two estimates were 21.04 and 20.95 ms. The reference crossing had already happened at 19.73 ms.

For each of [540 approaches](#the-first-position-after-a-forecast) we tested 13 delivery delays from 0 to 10 ms. We bounded the remaining gap from three rounded positions at −100, −50 and 0 ms and the lowest change in acceleration consistent with the new reading. The estimator keeps the first prediction whenever the lower bound reaches zero. The reference path is used only for scoring.

Each gap subtracts two rounded coordinates, so the gap can be off by a full grid step. We checked the bound independently by taking both error limits for each of the three positions. The smallest of the eight extrapolations agreed with the bound in every case, across 56,160 calculations.

| Extra delay | Updates passing both time estimates | Already late | Retained with a positive lower bound |
|---|---:|---:|---:|
| 0 ms | 204 | 0 | 204 |
| 3.7 ms | 186 | 8 | 176 |
| 7.3 ms | 116 | 10 | 98 |
| 8 ms | 64 | 2 | 62 |
| All 13 delays | 1,890 | 20 | 1,840 |

The bound excluded all 20 late updates and also passed up 30 timely ones. Across all 7,020 cases, the root mean square error for closing speed fell from 6.527 to 5.280 px/s relative to keeping the first prediction throughout. This relies on a steadily closing gap, quadratic motion in each interval and bounded rounding. [Export with `-DeliveryMargin`](tests/Measure-SupportEdge.ps1). The comparison never controls flight.

## What was visible when the word began?

[Chapter 14 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) and [a grey parrot study comparing interactive teaching with video](https://pubmed.ncbi.nlm.nih.gov/24897459/) raise a question about learning conditions. What evidence actually accompanies a word? We tested a narrower timing problem in the software.

Take an object first seen 7.5 seconds before the word. The last frame was captured 1.25 seconds before the word but reached the program 62.5 ms after it began. The camera counter reported the object correctly. The broader word association lost its contribution entirely.

| Final view | [Earlier code](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/29e0fd9467a065f4674952904fb9710004c04aab/jako-juli/jako/src/LanguageMemory.cs#L981-L988) with late delivery | [Updated code](src/LanguageMemory.cs) with either delivery |
|---|---:|---:|
| Long encounter, object still visible | 0 | 0.721 |
| Long encounter, empty frame | 0.721 | 0 |
| Recent encounter, object confirmed | 0.842 | 0.850 |
| Recent encounter, empty frame | 0.850 | 0.842 |

The last row retains a trace from a confirmation 2.375 seconds earlier. The newer empty frame removes only the extra weight for current visibility. It does not erase the encounter. An accepted frame captured by the start of the word can now correct the visual portion of the pending observation. Later views of the same continuous track do not raise that opening weight.

[Export 64 cases with `-OpeningContext`](tests/Measure-SightForecast.ps1). The 48 delayed cases now agree with their 16 immediate controls. These are association weights. This check cannot tell us whether a word was understood.

## The first position after a forecast

[Lovebirds time landings on moving supports](https://pubmed.ncbi.nlm.nih.gov/40260591/). When does a new position arrive soon enough to improve an estimate? Of 1,620 synthetic approaches, only 540 had another report before the predicted crossing. Those same 540 also preceded the reference crossing.

![Direction of the change identified in 72, 72, 46, 12 and 2 out of 72 cases at successively coarser position grids.](first-report.svg)

For this straight approach the original motion of the branch is known except for its starting position. From 100 ms of rounded measurements we found the range of possible starting positions. We then used the smallest change in acceleration consistent with the new reading. Where zero was still possible we retained the earlier estimate.

Tall marks show the 204 changes whose direction could be established. Short marks show the remaining 156. The chart excludes 180 unchanged cases, all of which kept the original forecast. Over all 540 cases the root mean square error fell from 0.317 to 0.277 ms for time and from 6.527 to 4.890 px/s for closing speed.

[Export with `-FirstReport`](tests/Measure-SupportEdge.ps1). The comparison assumes a constant change in acceleration after the forecast and no extra delivery delay. It never steers the bird.

## When the camera stream changes

[Research on object permanence in grey parrots](https://pubmed.ncbi.nlm.nih.gov/9090138/) and [chapter 10 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) distinguish what remains in memory from what can be seen now. Here we tested a more basic requirement. Can a new camera stream add evidence to an old word?

The word began at 0 s. At 6.25 s we started a new image sequence. Two delayed frames then confirmed an object in the new stream. Their capture times were 4.5 and 5.75 s. A separate visual counter correctly recorded no hit for the earlier word. The broader word association still depended on when the speech decoder finished.

| Recognition completed | Previous association weight | Updated weight |
|---|---:|---:|
| At the start | 0 | 0 |
| After reset, before delivery | 0.617 | 0 |
| After delivery | 0.617 | 0 |

We fixed two paths in [word memory](src/LanguageMemory.cs). Pending words now accept confirmations only from their original camera sequence. Finishing a word after a reset can no longer reopen it for late corrections from the next stream.

[Export 96 cases with `-SeriesBoundary`](tests/Measure-SightForecast.ps1). Running the same checks against the [previous source](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/e0a231faba899fd3e51054fecfa5683f5f3068f5/jako-juli/jako/src/LanguageMemory.cs#L905-L911) isolated eight cases with extra evidence. Only those eight changed. With an uninterrupted stream the same delayed confirmation retained its weight of 0.617. An object already confirmed at 3.125 s retained its weight of 0.792 across the reset. Water and neighbouring-bird evidence were preserved. These are model weights. They say nothing about whether Jako knows a word’s meaning. We made no changes to saved memories.

## One forecast and three futures

[Lovebirds have been observed landing on a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). In the [separate geometry check](tests/ReturnedRailChecks.cs), we held the first 100 ms of motion fixed. Only after the prediction did we change the branch’s acceleration. At a gap of 2.94 px and a closing speed of 300 px/s, the unrounded estimate was always 10 ms and 288 px/s.

| Added acceleration along the approach (px/s²) | Reference time (ms) | Reference closing speed (px/s) |
|---:|---:|---:|
| −400 | 9.932 | 292.055 |
| 0 | 10.000 | 288.000 |
| +400 | 10.070 | 283.887 |

We also recalculated as if the future change were known. At quarter-pixel precision, the root mean square speed error fell from 10.024 to 8.454 px/s across 216 changed trajectories. It rose in 82 of them. Rounding can already have biased the earlier estimate in either direction.

[Export all 1,620 cases with `-AfterReport`](tests/Measure-SupportEdge.ps1). The reference uses two separate trajectories. The modelled boundary is 40 px from the branch. These figures concern relative motion before contact. They do not direct a landing.

## Which sound can use this frame?

In [Pepperberg’s study with Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/), the African grey could report that two objects shared no relevant feature. [Chapter 6 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) raises a useful distinction for the software. To say something was absent, the model needs an adequate view. A break in observation gives no such evidence.

An unclear frame at 104.75 s interrupted a window due to end at 106 s. We decoded another sound at 107 s. The next clear frame reached the model either before or after decoding. Two later views showed the same object. Here is how often the model confirmed it in that example.

| Clear frame captured at | [Previous source](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/69c1c49a848278fb92c03e7e5a53c70d8878b5ad/jako-juli/jako/src/SightForecast.cs#L531-L539), before / after | [Updated source](src/SightForecast.cs), before / after |
|---|---:|---:|
| 105.875 s | 1 / 0 | 0 / 0 |
| 106 s | 1 / 0 | 0 / 0 |
| 106.125 s | 1 / 1 | 1 / 1 |

The first two rows now contribute **no trial**, so neither a hit nor a miss. The abandoned window retains its time boundary. A sound that starts later needs a fresh opening beyond that boundary. The original observation stays unscored.

[Export 60 pairs with `-FailedOpening`](tests/Measure-SightForecast.ps1). Delivery order no longer changed the results. Of 36 pairs with an eligible opening, six confirmed the object. These counts reflect how the examples were constructed. They do not measure comprehension.

## How much of the approach to use?

[Lovebirds time their landings on moving supports](https://pubmed.ncbi.nlm.nih.gov/40260591/). In our separate calculation we asked how well earlier positions predict passage across a boundary 40 pixels from a moving branch.

Rounding both positions can change the fitted deceleration. On a straight approach we calculated the largest change that rounding alone could produce in the 75 ms fit. If that range included zero, we used earlier samples from the same segment when available and limited the distance correction to one grid step. The estimate uses no later position.

On the quarter-pixel grid, 126 of 288 estimates used extra history. Of those, 66 improved, 58 worsened and two tied on crossing time. Across all 288, the root mean square error fell from 0.449 to 0.426 ms for time and from 5.748 to 5.673 px/s for speed. The other four grids kept the original fit. [Export the 1,440 comparisons with `-GridEntry`](tests/Measure-SupportEdge.ps1). This check covers a single straight segment. No prediction steers a flight.

## Two sounds and a late image

[Alex’s transfer of a size relation to new situations](https://pubmed.ncbi.nlm.nih.gov/1935007/) and [chapter 1 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) motivate testing what a first encounter contributes. Our immediate question is simpler. Could the program miss the encounter because two sensors finish processing in a different order?

![The same image reaches the learning code before or after decoding the same sound.](capture-order.svg)

The circle marks capture at 107 s. The square marks delivery to the model. The diamond marks the second sound’s decoding at 107.50 s. In A the image arrives immediately. In B it arrives at 107.75 s. An object appears in two later images at 109 and 111 s.

The first observation ends at 106 s. In B the [previous version](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/ac40409ecfeae438da127bc54aa1c0e2bce0063c/jako-juli/jako/src/SightForecast.cs#L474-L484) was still waiting for its last images and discarded the second sound. The result fell from two observations and one confirmation to one observation and zero confirmations.

The [updated forecast](src/SightForecast.cs) can hold one independent sound identifier and its times. It keeps the original decode time. A delayed image can open the next observation only when captured **after the previous window and no later than the new decode**. A camera reset cancels the pending sound. The handoff stores no image or audio.

[Export 54 pairs with `-Successor`](tests/Measure-SightForecast.ps1). Both delivery orders agree on the number of completed observations, eligible targets, confirmations and onset classifications. This repairs a loss of evidence. Whether a sound predicts a particular object remains an empirical question.

## When the approach speed changes

In [synthetic moving-perch geometry](tests/ReturnedRailChecks.cs), we estimated velocity and deceleration from the same 75 ms of earlier positions. The new comparison holds deceleration constant until the first inward crossing of the 40 px boundary. If the estimated trajectory stops at the boundary or turns back before reaching it, we report no crossing.

With 2.343 px to go, the forecast speed was 284.06 px/s. Continuing at that speed predicted 8.25 ms. Allowing for deceleration predicted 8.39 ms and 274.33 px/s at entry. The independent reference gave 8.43 ms and 272.91 px/s.

| Grid | Timing error (ms), fixed → changing | Speed error (px/s), fixed → changing | Timing got worse out of 288 |
|---|---:|---:|---:|
| Unrounded | 0.299 → 0.046 | 9.56 → 1.27 | 0 |
| 1/256 px | 0.299 → 0.046 | 9.56 → 1.27 | 14 |
| 1/64 px | 0.300 → 0.054 | 9.59 → 1.35 | 38 |
| 1/16 px | 0.328 → 0.140 | 9.66 → 2.10 | 92 |
| 1/4 px | 0.526 → 0.449 | 10.20 → 5.75 | 130 |

Errors are root mean squares. [Export with `-ChangingEntry`](tests/Measure-SupportEdge.ps1). At quarter-pixel precision ten predictions extended beyond the next frame. We kept those estimates intact. [A study of lovebirds landing on a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/) motivates studying relative motion. Our geometry measures an earlier crossing. The flight controller never receives these estimates.

## Before the next image

[Experiments with peach-faced lovebirds](https://pubmed.ncbi.nlm.nih.gov/40260591/) studied landings on moving perches. In our [separate simulation](tests/ReturnedRailChecks.cs) the event is much simpler. When will the distance between two projected positions first fall to 40 pixels? This boundary comes before contact.

In one example, the last two distances were 49.80 and 42.34 px, measured 25 ms apart. They give a closing speed of 298.32 px/s. A quadratic fit to the last 75 ms gives 284.06 px/s. Holding each estimate constant predicts entry in 7.86 or 8.25 ms. In the continuous reference path the speed fell to 272.91 px/s at entry, 8.43 ms after the forecast.

![Root mean square timing error across five position grids. B has lower error than A on every grid. C uses a later image.](entry-forecast.svg)

**A** uses the last two distances. **B** estimates the current velocity from 75 ms of relative positions. **C** interpolates after a position inside the boundary arrives. Only A and B make predictions. Both issue a new estimate at each eligible step outside. We score the last one. Zero pixels on the axis means no rounding.

Across 1,440 synthetic approaches, B had a lower root mean square error on each grid. It still lost to A on 114 individual approaches. At quarter-pixel precision, 16 of 288 first reports inside came **before** the reference crossing, by up to 0.615 ms. Rounding can move a reading across the boundary.

[Export with `-BeforeEntry`](tests/Measure-SupportEdge.ps1). The last two columns separate the effect of rounding the remaining distance from the combined effect of speed estimation and later changes in speed. The 76 uncertain brackets remain marked in the data. Neither forecast controls flight.

## When a familiar scene returns

[Chapter 10 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) and [research on hidden objects in grey parrots](https://pubmed.ncbi.nlm.nih.gov/9090138/) raise a question about memory across interruptions. Here we only compare forecasts for object classes. We cannot infer that Jako recognizes a particular hidden object.

A sound first predicted two classes in one scene. In a later scene it predicted neither. When the original scene returns, how much weight should the earlier experience receive? Suppose the two forecasts are 75% and 25% for each class. Two consecutive images confirm one class. The other appears in just one frame.

Previously the [model](src/SightForecast.cs) let the confirmed class move the earlier scene’s weight from 0.50 to 0.70. If the second class really was absent, the full comparison would have kept it at 0.50. Now the [panel](src/CareReading.cs) reports the possible range. The individual confirmation still counts. Both the sound-specific and pooled weights stay unchanged until a complete comparison is available.

[Export 108 returns with `-PartialReturn`](tests/Measure-SightForecast.ps1). The examples include returns after one or two intervening scenes, delayed opening images and three different starting histories. In 60 cases at least one predicted class remained uncertain. An unrelated glimpse did not block learning.

## When one of two objects is hard to see

[Alex could report the absence of a shared feature](https://pubmed.ncbi.nlm.nih.gov/16812572/). [Chapter 6 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) prompted a simpler question for Jako. What evidence do we actually have when an object detector sees something only once?

Consider a familiar sound in a familiar scene, together for the first time. From the sound’s history elsewhere, the model assigns each of two object classes a 75% chance of appearing. The scene alone predicts 50%. Two consecutive detections confirm the first class. There is only one glimpse of the second.

| If we knew the second class was… | Mean squared error with transfer | Scene alone |
|---|---:|---:|
| Confirmed | 0.0625 | 0.25 |
| Absent | 0.3125 | 0.25 |

The [forecast](src/SightForecast.cs) used to discard the uncertain target and raise the weight on transfer from 0.50 to 0.60. Now the confirmed class keeps its individual update. Both models of reliability retain their prior weights, and a repeat cannot replace the first encounter. The [panel](src/CareReading.cs) includes incomplete encounters in a range for the mean error difference. Here it runs from −0.1875 to +0.0625. Either prediction could have been better.

[Export 108 examples with `-Glimpse`](tests/Measure-SightForecast.ps1). In 60, at least one predicted class was uncertain. In 24, the range extended to both sides of zero. Unrelated glimpses never blocked an update. These counts describe the constructed examples. Restricting learning to complete comparisons can still favor easier scenes.

## Which way was the branch moving at entry?

A perch can reverse during one frame. In a [synthetic approach](tests/ReturnedRailChecks.cs) sampled at 40 Hz, the interval lasted 25 ms. The two measured distances to the support were 46.5 and 39.75 px. We asked when the distance could first have reached 40 px.

Allowing for a 1/16 px grid, we bounded the time from each end using an assumed closing speed between 130 and 460 px/s throughout. Speed can change after the prediction. The overlap gives a 2.25 ms interval. Within it the branch’s horizontal velocity lies between approximately −6.57 and −1.32 px/s. Over the whole frame even the sign was unclear. The independent reference was −3.56 px/s.

| Grid in px | Sign clear over whole frame | Sign clear at entry |
|---|---:|---:|
| Unrounded | 202 | 266 |
| 1/256 | 202 | 264 |
| 1/64 | 198 | 230 |
| 1/16 | 150 | 166 |
| 1/4 | 4 | 4 |

[Export 288 readings per grid with `-EntryBounds`](tests/Measure-SupportEdge.ps1). Of 1,440 readings, 76 lacked a firm crossing interval and 434 more left direction open. The 930 resolved signs agreed with the reference. The calculation assumes one approach, a quadratic support path and the stated speed range. We checked the range on a 640 Hz grid. [Lovebird landings](https://pubmed.ncbi.nlm.nih.gov/40260591/) motivate studying reversals. These pixel speeds belong to the simulation. The calculation never steers flight.

## Does the latest result matter?

[Chapter 1 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) and [Alex’s transfer of size judgments](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivate scoring new combinations on their first appearance. In our [simpler prediction task](src/SightForecast.cs), one estimate uses the scene alone. Another transfers what a sound predicted elsewhere. Which one has proved more reliable so far?

One model assumes the more reliable source stays the same. A second lets it change once. Both predict before updating. In each trial a different sound gives a transferred forecast of 3/4, while the scene gives 1/2. These are the weights on transfer **before trial three**.

| First two results | Stable | One possible change |
|---|---:|---:|
| Appeared, absent | 0.429 | 0.391 |
| Absent, appeared | 0.429 | 0.529 |
| Appeared twice | 0.692 | 0.614 |

We assigned half the initial probability to no change and 1/(2k(k+1)) to a change after observation k. Four running values track the two sources before and after a possible change. All targets within one observation share one update.

Across all 64 six-result sequences, the second model had lower error on 37 and higher error on 27. Its mean squared error was slightly higher overall, 0.26389 versus 0.26354. [Export the 768 readings with `-Order`](tests/Measure-SightForecast.ps1). These include six steps per sequence and two target counts. Both scores remain available for comparison. Neither selects an action.

## When the direction is unclear

[Landing studies in lovebirds](https://pubmed.ncbi.nlm.nih.gov/40260591/) motivate looking at velocity near a reversal. In the [separate geometry test](tests/ReturnedRailChecks.cs), we ask when the position readings support a direction for the entire frame interval containing entry into the 40 px radius.

First, the observed distances must straddle the boundary even after allowing for rounding of both positions in both axes. Then every triple of support samples from the last 75 ms gives a range of possible velocities at each end of the frame interval. We intersect those ranges. A quadratic path has linear velocity, so both endpoints must support the same strict sign.

| Grid | Direction supported | Crossing uncertain | Direction uncertain within interval |
|---|---:|---:|---:|
| Full precision | 202 | 0 | 86 |
| 1/256 px | 202 | 0 | 86 |
| 1/64 px | 198 | 0 | 90 |
| 1/16 px | 150 | 12 | 126 |
| 1/4 px | 4 | 64 | 220 |

[Export 1,440 readings across five grids with `-Direction`](tests/Measure-SupportEdge.ps1). All reported signs matched the independent reference in these synthetic paths. An empty value means unresolved. The calculation assumes synchronized, uniformly spaced samples and a single crossing on the tested approach. It does not steer flight.

## Where a fraction can disappear

The Windows code in [Juli’s publisher](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/7b0fb187eaf83e8e0991b019527536c3818d0db3/jako-juli/juli/app/src/main/app.ts#L464-L468) converts the [two perch endpoints](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/7b0fb187eaf83e8e0991b019527536c3818d0db3/jako-juli/juli/app/src/main/logic/habitat.ts#L244-L275) using `dipToScreenPoint`. In [the pinned Electron version](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/7b0fb187eaf83e8e0991b019527536c3818d0db3/jako-juli/juli/app/package.json#L25), the [input converter](https://github.com/electron/electron/blob/v45.6.2/shell/common/gin_converters/gfx_converter.cc#L26-L44) rounds both coordinates to integers **before** the [Windows display conversion](https://github.com/electron/electron/blob/v45.6.2/shell/browser/api/electron_api_screen.cc#L165-L189). [Jako reads numeric coordinates](src/NeighbourHabitat.cs#L197-L204) but cannot restore a lost fraction.

[Replay the input rounding](tests/Measure-PerchRounding.ps1) with a one-unit excursion in device-independent pixels (DIP), both directions and 16 starting offsets. Of 512 nonzero steps, 384 disappear and 128 become one-unit steps. For example, 600 → 600.4375 → 600.75 becomes 600 → 600 → 601. This isolates a conversion rule. It does not measure an actual published perch or account for display scaling.

## When does a sound help in a new setting?

[Alex’s transfer of relative size judgments](https://pubmed.ncbi.nlm.nih.gov/1935007/) and [chapter 1 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) motivate scoring a new combination before practice. Here we test a narrower prediction. Does a familiar sound improve on the chance of an object appearing in this scene?

The [session memory](src/SightForecast.cs) starts with equal weights for [the transferred prediction](#the-first-time-a-sound-and-a-scene-meet) and the scene alone. After scoring a completed observation it multiplies their weight ratio by how much more likely the observed outcome was under transfer. For several targets it uses the geometric mean of those ratios, so one view contributes one update. The [panel](src/CareReading.cs) shows the last weight used and mean squared errors.

Each row below introduces a different sound with a transfer forecast of 3/4. The scene alone gives 1/2. Every forecast uses only earlier results.

| Observation | Transfer weight | Forecast | Target | Next weight |
|---:|---:|---:|---|---:|
| 1 | 0.500 | 0.625 | Present | 0.600 |
| 2 | 0.600 | 0.650 | Absent | 0.429 |
| 3 | 0.429 | 0.607 | Absent | 0.273 |

Repeating this outcome pattern with three more sounds gives a mean squared error of 0.296. Fixed equal weights give 0.307, but the scene alone does better at 0.250. [Export 864 first encounters with `-Trust`](tests/Measure-SightForecast.ps1). The score measures prediction alone. It leaves action selection unchanged.

**Does order matter?** Three appearances followed by three absences give a mean error of 0.2765. Reversing the sequence gives 0.2778. Both end with the same transfer weight of 0.2967. The running predictions reflect order, but the accumulated evidence alone cannot tell which way the relationship is changing.

## Which way is the perch moving?

[Lovebirds time landings on moving perches](https://pubmed.ncbi.nlm.nih.gov/40260591/). In our [synthetic geometry](tests/ReturnedRailChecks.cs), a support moves one pixel away along a parabola, reverses at 1,600 ms and returns to its starting point at 1,700 ms. A positive velocity means motion away from the approaching bird.

![The instantaneous velocity turns negative at 1600 ms. Its trailing 25 ms average stays positive until 1612.5 ms.](perch-reversal.svg)

The solid line shows current velocity. The dashed line uses displacement over the preceding 25 ms. At the 40 px boundary in the illustrated approach, they give **−1.00 and +1.50 px/s**. The bird’s projected speed toward the support is 247.86 px/s. With the actual branch velocity the gap closes at 248.87 px/s.

In 192 of 576 readings the trailing mean had the opposite sign. These are repeated measurements of 24 paths. A 75 ms quadratic fit got the direction right in all 288 full-precision samples and in 268 of 288 samples rounded to a quarter pixel. With rounded positions the fit gave the wrong direction in 12 of 96 readings at 40 Hz, four at 80 Hz and four at 160 Hz. Even the fastest sampling missed some reversals. [Export with `-TurningGate`](tests/Measure-SupportEdge.ps1). No estimate feeds flight control. These figures cannot identify the cause of a jump in the running application.

## The first time a sound and a scene meet

[Chapter 1 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) and [Alex’s transfer of a relative size judgment to new situations](https://pubmed.ncbi.nlm.nih.gov/1935007/) suggest separating first encounters from later practice. Our narrower question is whether a sound can help predict a visual event in a different setting.

![A target appears once in scene A and twice after sound x in scene B. The first x in A has a predicted probability of three fifths.](first-pair.svg)

A and B stand for the object class visible at the start. Lowercase letters mark sounds. A filled circle means a different target class appeared later. An empty circle means it stayed absent. The [model](src/SightForecast.cs) adds one appearance and one absence to each count before calculating probabilities.

In A, the target appeared once in four observations, giving 1/3 after smoothing. In B, it appeared twice in four observations, giving 1/2. Both appearances followed x, giving 3/4 for x in B. The odds in B therefore triple with x. Applying that factor to A raises the forecast from 1/3 to **3/5**. The forecast can still lose to a simpler one.

| First x in A | Combined squared error | A alone | x in B | All sounds in B |
|---|---:|---:|---:|---:|
| Target appears | 0.16 | 0.4444 | 0.0625 | 0.25 |
| Target stays absent | 0.36 | 0.1111 | 0.5625 | 0.25 |

A pairing counts as new only on its first completed observation in the session. A gap breaks the sequence but preserves that history. Unresolved targets receive no score. Several targets share one observation’s weight. The [panel](src/CareReading.cs) reports the observation count and mean errors. [Export 288 synthetic cases with `-FirstPair`](tests/Measure-SightForecast.ps1). This exercise measures associations and cannot establish word comprehension.

## How fast is the gap closing?

[Lovebirds time their approach to a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). In [separate projected geometry](tests/ReturnedRailChecks.cs), a support starts moving 1.5 seconds after departure. The path receives eight position reports at 25 ms intervals. We retain each segment before the next report replaces it. Entry means crossing a 40 px radius around the support.

At an initial 475 px/s, with no depth change, positive support velocity means moving away. The final column uses a support position 25 ms out of date while keeping the same flight path.

| Support (px/s) | Entry (ms) | Bird toward support (px/s) | Gap closing (px/s) | Entry error (ms) |
|---:|---:|---:|---:|---:|
| −6 | 1598.750 | 251.702 | 257.702 | +0.583 |
| 0 | 1601.086 | 250.141 | 250.141 | 0 |
| +6 | 1603.548 | 248.521 | 242.521 | −0.618 |

The relative speed is the rate of decrease in distance. [Export 864 readings with `-MovingGate`](tests/Measure-SupportEdge.ps1). These are synthetic speeds, with no change to steering. The comparison cannot tell us whether any real desktop frame was late.

The [current publisher](../juli/app/src/main/app.ts#L464-L468) supplies the publication time. It takes [both perch endpoints from the scene snapshot](../juli/app/src/main/logic/habitat.ts#L244-L275). [Jako’s reader](src/NeighbourHabitat.cs#L197-L204) checks the age of the message. These fields alone cannot establish the exact sampling time of the endpoints. The 25 ms delay above was deliberately introduced only in the calculation.

## How much to trust an earlier visit

[Chapter 9 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) and [Alex’s relative size experiments](https://pubmed.ncbi.nlm.nih.gov/1935007/) inspired a change of comparison. Here the same sound predicts the same object with different probabilities across scenes. This smaller task tests prediction alone.

The [session model](src/SightForecast.cs) estimates how much weight to give the last visit to the returning scene. It starts halfway between the two predictions and minimizes past squared error with a penalty of (weight − ½)². Every completed observation counts once, averaging over its targets. All targets share the weight fixed before the outcome. The model learns separate weights for one or several intervening scenes and repeats the calculation independently with word identities pooled.

Suppose the earlier visit predicts ¾ and the most recent scene predicts ¼. In this example the object appears twice and then stays absent.

| Return | Earlier visit weight | Forecast | Outcome | Squared error |
|---:|---:|---:|---|---:|
| 1 | 1/2 | 1/2 | Present | 1/4 |
| 2 | 7/10 | 3/5 | Present | 4/25 |
| 3 | 5/6 | 2/3 | Absent | 4/9 |
| 4 | 9/14 | 4/7 | Absent | 16/49 |

After the fourth result the weight returns to ½. The [read-only panel](src/CareReading.cs) shows the last weight used and mean errors. [Export 288 synthetic returns with `-Blend`](tests/Measure-SightForecast.ps1). None of these scores selects an action.

## Measuring entry speed over a fixed time

A synthetic path approaches a perch that shifts after the initial forecast. We compare its projected entry speed with a matched path to a stationary perch. The [new fit](tests/ReturnedRailChecks.cs) uses the last 75 ms through the first frame inside the original boundary. It fits a quadratic in each axis and takes the velocity at the same linearly interpolated crossing time as the two-frame estimate.

Root mean square error in the **speed difference**, in px/s, with positions rounded to ¼ px and 288 pairs per row.

| Sampling | Two frames | Three frames | 50 ms | 75 ms |
|---:|---:|---:|---:|---:|
| 40 Hz | 6.33 | 6.34 | 6.42 | 4.59 |
| 80 Hz | 10.39 | 11.43 | 6.74 | 4.84 |
| 120 Hz | 18.75 | 21.60 | 6.33 | 4.32 |
| 160 Hz | 24.62 | 31.48 | 6.61 | 4.12 |

For one horizontal approach at 160 Hz, the true speed difference was 5.79 px/s. With rounded positions, two frames gave 40 px/s and the 75 ms fit gave 5.89 px/s. The paths were identical across these estimates.

Across the rounded paths, 75 ms did worse than two frames on 292 of 1,152 pairs. At full precision three frames gave lower aggregate error than 75 ms at every rate. [Export both precisions with `-Span`](tests/Measure-SupportEdge.ps1). [Lovebirds approaching a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/) motivate studying timing. The 75 ms interval is an engineering choice for this geometry. The test cannot diagnose a jump in live flight.

## When several scenes intervene

[Chapter 9 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) and [Alex’s relative size study](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivate changing the comparison while keeping an individual cue fixed. Here the cue is a sound. A scene is identified by the single object class visible at the start. The outcome is the later appearance of a different class.

The [session memory](src/SightForecast.cs) now retains a separate forecast for the last visit to each opening class. It needs different sounds and a mix of appearances and absences. A return replaces an older visit even if the new evidence is insufficient. A break in observation cancels the link. A late image captured by the end of decoding may correct the opening before the outcome is scored.

Consider a sound followed by the object twice in A and never in one trial in the latest scene. The sound can be absent from every scene between those two. When A returns, smoothing gives predictions of 3/4 and 1/3. Lower squared error is better.

| First result back in A | Error using A | Error using the latest scene |
|---|---:|---:|
| Object appears | 0.0625 | 0.4444 |
| Object stays absent | 0.5625 | 0.1111 |

The [panel](src/CareReading.cs) also shows the error when pooling words within each scene. It scores these longer returns separately from A → B → A. [256 synthetic examples with `-Distant`](tests/Measure-SightForecast.ps1) span 2, 3, 6 or 13 intervening scenes. This checks recall of associations within a session. It cannot establish word comprehension.

## Why entry speed can look different

In a flat approach beginning at 475 px/s, the perch moved forward 1.5 px after one second. The projected path crossed the original 5% boundary 4.037 ms earlier. Speed at entry rose by 5.794 px/s. At the original crossing time the difference was only 2.587 px/s. The remaining 3.207 px/s arose because the earlier crossing sampled a different part of braking.

A two-frame estimate at 40 Hz gave a difference of 22.405 px/s. Shifting only the observation clock by half a frame gave 2.591 px/s. The [isolated comparison](tests/ReturnedRailChecks.cs) also fits a quadratic through the last three positions up to the first frame inside the boundary.

![With three positions, increasing the sampling rate reduces speed error on continuous curves but increases it on a quarter-pixel grid.](gate-sampling.svg)

The chart shows root mean square error in the **change** in entry speed on a logarithmic scale. Green circles use continuous positions. Orange squares use positions rounded to 0.25 px. Each point covers 288 paired paths. A shorter interval magnifies rounding error when estimating velocity.

[Export 1,728 pairs with `-Sampling`](tests/Measure-SupportEdge.ps1). [Lovebirds adjust their speed while approaching moving supports](https://pubmed.ncbi.nlm.nih.gov/40260591/). The pixel values come from geometry alone. We have kept the estimator outside flight control. These results cannot identify the cause of a jump on a running desktop.

## The word or the scene?

[Chapter 14 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) discusses learning conditions. In a [study of joint attention in two grey parrots](https://pubmed.ncbi.nlm.nih.gov/8858848/), the birds learned labels under full interaction and failed to learn them in the limited condition. Our narrower question concerns prediction. Does knowing which word was heard help when a familiar scene returns?

Scene A returns after B. In A the object followed X both times. In B it followed X neither time. Each scene also contained four examples of Y. Now X is heard in A and the object appears. With one added count per outcome, X predicts the object with probabilities 3/4 from A and 1/4 from B.

| Appearances after Y in A and B | Error using X in A and B | Error pooling words in A and B |
|---|---|---|
| 1 and 3 | 0.0625 and 0.5625 | 0.25 and 0.25 |
| 3 and 1 | 0.0625 and 0.5625 | 0.0625 and 0.5625 |

In the second row, ignoring the word reproduces the entire apparent advantage of the earlier scene. The [new comparison](src/SightForecast.cs) uses four forecasts made before the outcome and scores them on exactly the same returns. The [panel](src/CareReading.cs) reports mean squared errors. [Export 256 examples with `-ReturnControl`](tests/Measure-SightForecast.ps1). These scores alone cannot establish what a word means to the learner.

## One time for a moving perch

[Lovebirds time their approach to a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). In our projected geometry a small shift can leave the approach measurable even when the exact moment of foot alignment becomes uncertain.

A [separate observer](src/FlightTiming.cs) records the first entry into the circle around the original target with radius 5% of the starting distance. It reads displayed positions after collision handling. It requires a completed landing on the same support. A late shift, a gap in observations or a displacement over 1.5 px from the original target can invalidate the reading. [Flight control](src/RoomTravel.cs) never receives the result.

In [120 synthetic approaches](tests/ReturnedRailChecks.cs), the observer recovered 72 measurements for the panel. It added none for 24 fixed targets or 24 shifts of 1.51 px. At 40 Hz, the largest difference from the continuous curve in the 72 cases was 0.284 ms. [Compare the times with `-Timing`](tests/Measure-SupportEdge.ps1). This recovers an observation. Whether the birds move smoothly on screen is a separate question.

## Which toes respond together?

[Chapter 9 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) and [Alex’s relative size study](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivate changing a relation while controlling individual cues. The question here is statistical. What can one learn from the joint occurrence of two signals beyond the frequency of each?

After the same initial group of toes, each remaining pair has four possible outcomes in 125 ms. Neither responds, just one or the other responds, or both do. They can respond at different times. The [memory](src/ToeSequence.cs) compares observed combinations with the product of the individual probabilities. Adding half a count to each possible outcome gives both models identical individual probabilities. Each completed event gets one vote, even if it contains three pairs. A gap cancels the observation.

Take two toes A and B. In the first history both respond on trials 1 and 3. In the second, A responds on 1 and 3 while B responds on 2 and 4. Each toe responds twice in both histories. On trial 5 the joint estimate for both responding is 5/12 in the first history and 1/12 in the second. The independent estimate is 1/4 either way.

| Next observation after four balanced examples | Independent error | Joint error |
|---|---:|---:|
| Follows the old relation | 0.750 | 0.528 |
| Reverses the relation | 0.750 | 1.194 |

The [panel](src/CareReading.cs) shows mean summed squared error across the four outcomes, scored before learning the answer. [192 synthetic cases with `-Pairs`](tests/Measure-ToeSequence.ps1) cover all six pairs. This measures prediction, with no claim of concept learning.

## When the perch moves after the forecast

In [120 simulated approaches](tests/ReturnedRailChecks.cs), the support check and an independent recorder saw the same projected route. With a fixed perch both retained all 24 observations. After a shift of −0.25, +0.25 or +1.5 px the support check discarded all 72 records. The independent recorder retained time to the original 5% boundary in all 72 and discarded precise foot alignment. At +1.51 px both discarded all 24. This identifies a loss of timing evidence. Its effect on flight remains open.

In one flat approach starting at 475 px/s, a +1.5 px correction after one second moved the crossing from frame 65 to 64 at 40 Hz. Speed estimated over the crossing frame changed by 22.405 px/s. The local speed along the projected curve changed by only 5.794 px/s. [Export both estimates with `-Timing`](tests/Measure-SupportEdge.ps1). [Lovebirds adjust their approaches to swinging perches](https://pubmed.ncbi.nlm.nih.gov/40260591/). The pixel tolerances are specific to this geometry.

## When the first scene returns

[Chapter 9 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) and [the relative size study with Alex](https://pubmed.ncbi.nlm.nih.gov/1935007/) ask how experience transfers when the comparison changes. Here we test a narrower prediction about what appears after a word.

Suppose two words each occur four times when class A is visible. The target follows the first word every time and the other word never. In B, two examples per word show the reverse. When A returns and the first word is heard, the [session memory](src/SightForecast.cs) has already calculated two probabilities for the target, 5/6 from A and 1/4 from B.

| First result back in A | Squared error using A | Squared error using B |
|---|---:|---:|
| Target appears | 0.0278 | 0.5625 |
| Target stays absent | 0.6944 | 0.0625 |

The [panel](src/CareReading.cs) compares only predictions made for the same return. A single opening class identifies each scene. A gap in visual evidence, an intervening third opening class or a word missing from either run prevents the comparison. A delayed image taken by the end of decoding can still correct the opening. The outcome contributes to the new run only after scoring.

[512 synthetic sequences](tests/SightForecastChecks.cs) vary the amount and order of evidence, which word predicted the target, the new outcome and the image delay. [Export with `-Return`](tests/Measure-SightForecast.ps1). This checks prediction across contexts. It cannot demonstrate understanding of a word.

## The speed at the current depth

A moving grip shifted back 0.489 px with 250 ms left in a two-second approach. The speed estimate used the steepest conversion between distance and position anywhere along the route. That pushed the three-dimensional ratio from 2.79974 to 2.80023, just above the 2.8 limit. Replanning almost erased the depth speed of 2.629 px/s.

The [new calculation](src/GripClock.cs) uses the interval containing the current position. At a join it checks the larger of the two slopes. The entire route still has to pass the forward motion and clearance checks. With a 0.491 px shift, the spatial ratio really does exceed the limit even though the forward ratio passes.

Of [216 synthetic corrections](tests/ReturnedRailChecks.cs), 72 already kept their timing, 72 more now do and 72 still require replanning. Among the recovered cases the largest change in depth speed fell from 3.520 to less than 0.000007 px/s. [Export with `-DepthGuard`](tests/Measure-SupportEdge.ps1). [Lovebirds adjust their approaches to swinging perches](https://pubmed.ncbi.nlm.nih.gov/40260591/). The threshold and distances here belong to the simulation.

## The first forecast in a different scene

[Alex transferred a relative size judgement to new situations](https://pubmed.ncbi.nlm.nih.gov/1935007/). [Chapter 9 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) informed a narrower question here. When a different object class is visible at the start, does a word still help predict which other class will appear within six seconds?

The [session memory](src/SightForecast.cs) compares two estimates from the same run of observations. One uses the word and one pools all words. The run needs a single opening class, another word for comparison, and both hits and misses. Predictions freeze before the outcome. A delayed image can still identify the opening if captured before decoding finished. The first eligible outcome after a change is scored once and starts a new run.

| Examples per word | Same association | Reversed association | Pooled |
|---:|---:|---:|---:|
| 1 | 0.1111 | 0.4444 | 0.25 |
| 2 | 0.0625 | 0.5625 | 0.25 |
| 4 | 0.0278 | 0.6944 | 0.25 |
| 8 | 0.0100 | 0.8100 | 0.25 |

Lower squared error is better. These are [256 constructed sequences](tests/SightForecastChecks.cs). With eight examples per word the model put 0.9 on the previously reliable outcome. Reversing it exposed that confidence. The [panel](src/CareReading.cs) reports the session comparison only when evidence exists. [Export with `-Change`](tests/Measure-SightForecast.ps1). This measures generalisation of a prediction. It does not show that Jako understands a label.

## A late first shift

The [earlier correction](#half-a-pixel-in-the-direction-of-flight) required an existing record of a small grip shift. A straight flight already revised in the air also has a known braking curve. The [planner](src/RoomTravel.cs) can now check its slope on the first small shift. Launch, turns, loaded contact and obstacle clearance retain their own checks.

At 400 px/s entry speed, the grip first moved 0.1 px after 1.750 s of a two-second approach. Forward speed used to jump from 139.06 to 145.49 px/s. It now stays at 139.06. The next four shifts came 13, 31, 7 and 16 ms apart. Moving the fourth report from 1.801 to 1.822 s raised the ratio above 2.8 and still required replanning.

In [128 simulated reports](tests/ReturnedRailChecks.cs), 126 kept their timing. Across those 126, the largest speed change fell from 7.879 to 0.000105 px/s. The two late controls exceeded the limit in opposite directions of flight. [Export with `-Burst`](tests/Measure-SupportEdge.ps1). [Lovebirds adjust to swinging perches](https://pubmed.ncbi.nlm.nih.gov/40260591/). The times and limits here are model inputs. No live landing was measured.

## When an earlier sound is still pending

In a [grey parrot study](https://pubmed.ncbi.nlm.nih.gov/8858848/), learning a label depended on the social conditions in which the birds heard it. [Chapter 2](https://ereader.perlego.com/1/book/1812692/8) and [chapter 14](https://ereader.perlego.com/1/book/1812692/20) of *The Alex Studies* inform how we distinguish repeated input from independent evidence. Our ten-second interval is a software choice.

An unfinished clip could delay a memory update. A second occurrence then opened a new visual prediction even when the hearing count treated it as a repeat. [Language memory](src/LanguageMemory.cs) now considers earlier words already recognised in the queue, in capture order. It leaves undecoded sounds unknown. A repeat at three seconds leaves the next opportunity at ten seconds intact.

[We paired 144 synthetic sequences](tests/SightForecastChecks.cs), varying only the delay within each pair. The [previous version](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/35f0b96ee19a93571c6f97f191bdfd849f121e15/jako-juli/jako) opened 45 second predictions without the delay and 72 with it. Both now give 45. The checks include one audio sample on either side of the boundary. [Export with `-Queue`](tests/Measure-SightForecast.ps1). This checks timing only. It cannot establish comprehension.

## Half a pixel in the direction of flight

The grip moved forward 0.5 px with 0.25 s left to land. In this example the 25 ms average gave a speed ratio of 2.818, while the current slope gave 2.608. The [planner](src/RoomTravel.cs) restarted braking and forward speed jumped from 137.89 to 148.03 px/s. With a bounded incoming slope it stays at 137.89 px/s. The first correction still needs a measured speed check.

In [288 simulated approaches](tests/ReturnedRailChecks.cs), all previously restarted. Now 282 keep their timing. Across those 282, the largest speed change at the correction fell from 11.58 to 0.000106 px/s. We sampled positions 0.1 microseconds before and after the correction. Six still exceed the 2.8 limit. Both forward and spatial limits apply, along with clearance checks. [Export with `-Along`](tests/Measure-SupportEdge.ps1).

[Lovebirds adjust their approach to a moving perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). The threshold comes from the model. We have no live measurements for this change.

## Speed at the last correction

At 1.75 s in a two-second approach, a grip moved sideways by one pixel. We divided forward speed times remaining time by remaining forward distance. At an entry speed of 400 px/s and constant depth the 25 ms average gave 2.911. The current tangent gave 2.697. The numerical limit remains 2.8.

On an already tracked lateral correction the [planner](src/RoomTravel.cs) can now use a [bound on the current tangent](src/GripClock.cs) when the average is too high. It checks the forward and full spatial ratios, including both sides of depth interpolation knots. Clearance and travel limits still apply.

[An independent difference over 0.1 microseconds](tests/ReturnedRailChecks.cs) agreed with all 18 decisions. Four required replanning. In one, 2.79993 passed along the path but 2.80032 exceeded the spatial limit. [Export with `-Braking`](tests/Measure-SupportEdge.ps1). Across the [72 previously interrupted cases](#when-the-grip-moves-sideways), the forward error against the reference stayed below 0.00000001 px.

[Experiments with lovebirds](https://pubmed.ncbi.nlm.nih.gov/40260591/) measured how birds approach a swinging perch. Our 2.8 limit belongs to the motion calculation. We have no live landing measurements for this change.

## Two partly visible objects

Both objects in one class were still recognisable after their edges disappeared. When both vanished next, the [word forecast](src/SightForecast.cs) had already lost their outlines. It counted a single later glimpse as confirmation. The forecast now keeps up to two temporary rectangles. Looking back cannot restore a lost member before the next capture.

Of [160 sequences](tests/MemberLossChecks.cs) previously scored as early hits, 64 are now unscored and 32 confirmed with uncertain onset. In four further checks we hid one side and then either repeated the same mask or switched sides. Only a member continuously in view retained its evidence. [Export with `-Clipped`](tests/Measure-SightForecast.ps1).

[Chapter 10 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/16) and [work with grey parrots on hidden objects](https://pubmed.ncbi.nlm.nih.gov/9090138/) inform the distinction between visibility and memory. Our checks concern the evidence for a word association. They do not measure understanding.

## When the grip moves sideways

We repeated seven alternating shifts, 250 ms apart. Each moved the grip 1 px along the approach and 0.01 px across it. At 400 px/s with constant depth, the expected forward coordinate at 1.5 s was 725.458 px. The [previous version](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/0473cadefefedc260d3e50113d87977011494f85/jako-juli/jako) reached 713.331 px. Peak forward error against the intended correction was 13.092 px.

The [new calculation](src/GripClock.cs) keeps the original axes and adds each sideways change gradually, with zero added speed and acceleration at both ends. The [planner](src/RoomTravel.cs) budgets for sideways travel even when two shifts cancel out. It checks the swept space again and keeps the ordinary plan if clearance or speed limits rule out the correction.

Across [144 mixed approaches](tests/ReturnedRailChecks.cs) the previous peak forward errors ranged from 11.446 to 22.849 px. Both revised coordinates matched an independent sum of corrections within 0.00000001 px. In 72 purely lateral cases the speed check required replanning on the seventh change. Peak forward error stayed below 0.12 px. [Export with `-Lateral`](tests/Measure-SupportEdge.ps1).

[Lovebirds adjusted their approach to a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/). We checked motion continuity in synthetic geometry. No landing time or destination was selected for either bird.

## The last visible member

Two objects from the same class appeared once. The first disappeared, then the second. The visual tracker had already dropped its unconfirmed pair, so the [word forecast](src/SightForecast.cs) missed the second loss. A later glimpse counted as a continuous observation.

The forecast now holds only the remaining rectangle for that class until the next accepted frame or loss of visibility. A turn can withdraw support without creating another sighting. Of [160 sequences](tests/MemberLossChecks.cs) previously scored as early hits, 64 now remain unscored and 32 are confirmed later with uncertain onset. All 80 hits for an unrelated class remain. [Export with `-LastTwin`](tests/Measure-SightForecast.ps1).

[Chapter 10 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/16) and [grey parrot research on hidden objects](https://pubmed.ncbi.nlm.nih.gov/9090138/) motivate keeping current visibility and memory separate. These counts measure the available evidence. They cannot establish object permanence.

## Braking on a diagonal

A straight approach spans 640 pixels horizontally and 480 vertically. Every 250 ms the grip shifts one pixel along that line, alternating direction seven times. At 400 px/s with constant depth the stationary reference reaches (580, −435) at 1.5 s. [The previous code](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/d26d2dc02548af44ae743d5138edfbbb4dfee5ef/jako-juli/jako) reached (570.67, −428.00). The [revised planner](src/RoomTravel.cs) reaches (580.37, −435.27).

The planner measures speed, remaining distance and grip shift along the previous path. Peak screen deviation at that speed fell from 12.545 to 1 px at constant depth and from 19.684 to 1 px with a 150-unit depth change. A sideways change of just 0.01 px still triggers a fresh plan. Both clearance checks remain in place.

[The 48 runs](tests/ReturnedRailChecks.cs) cover three entry speeds, four directions, two depth profiles and either open space or a moving body clear of the route. Across 8,400 samples, sideways drift stayed below 0.00000001 px. [Export with `-Slope`](tests/Measure-SupportEdge.ps1). [Lovebirds landing on a swinging support](https://pubmed.ncbi.nlm.nih.gov/40260591/) adjusted approach speed and timing. The geometry above tests numerical continuity. It sets no preferred landing phase for Jako.

## Two glimpses with a gap

A single sighting after a word, a turn away and a single sighting on return used to count as confirmation. The [forecast](src/SightForecast.cs) now separates the glimpses when the entire class leaves view. A frame captured one millisecond before the turn still counts even if delivered later. A frame captured at the turn begins a new sequence.

Of [160 synthetic sequences](tests/MemberLossChecks.cs), 48 left the class unscored, 32 confirmed it later with uncertain onset and 80 retained early confirmation. An unrelated class kept all 80 hits in 160 trials. [Export with `-Gap`](tests/Measure-SightForecast.ps1).

[Chapter 6 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/12) motivates separating evidence of absence from insufficient information. [Work on hidden objects in grey parrots](https://pubmed.ncbi.nlm.nih.gov/9090138/) tested what birds could infer after disappearance. These counters only describe the available visual evidence.

## Beside the route or in the way

The same grip shifted by one pixel every 250 ms, seven times. We added a fixed body beside the landing spot, a fixture below the route or a body that moved vertically by one pixel. In each scene the route remained clear. The table shows peak deviations from the same approach to a stationary grip at 400 px/s.

| Axis | [Previous engine](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/ed38cfbda89d71b39abb66c9eb4f63d3b50ffc18/jako-juli/jako) | Revised |
|---|---:|---:|
| Horizontal, constant depth | 12.545 px | 1 px |
| Horizontal, depth changes by 150 | 19.684 px | 1 px |
| Depth, same approach | 46.043 units | below 0.00000001 |

The [planner](src/RoomTravel.cs) checks the original approach against the latest surfaces, plans clearance and checks the adjusted timing again over 512 steps. A change in the occupied space within one instant invalidates the saved approach. The correction stays off during a detour or contact. In both directions a four-pixel-wide overhead strip ruled out a timing change that would spend the half-pixel margin.

All [72 combinations](tests/ReturnedRailChecks.cs) included a solid. We varied speed, direction, depth, scene and the number of provisional reports. Each run checked 175 positions. [Export with `-Occupied`](tests/Measure-SupportEdge.ps1). For the earlier values we ran the same geometry against the previous source.

[Budgerigars in a flight corridor](https://pubmed.ncbi.nlm.nih.gov/22036184/) used visual motion cues. Our clearance calculation uses projected geometry. These rectangles neither reproduce that sensory process nor establish how Jako will pass a moving Juli.

## Two classes, three objects

A green object and a gold object shared a class. A red object belonged to another. When the gold object disappeared, the class list stayed the same. The [word memory](src/LanguageMemory.cs) now also remembers which classes had two visible members at each capture. It stores that distinction as bits.

In [96 sequences](tests/MemberLossChecks.cs) this removed 16 premature word associations. Each word was still heard once. Later words with two clear views retained their evidence. [Export with `-Twins`](tests/Measure-SightForecast.ps1).

[Alex’s work with sets of objects](https://pubmed.ncbi.nlm.nih.gov/1395498/) and [chapter 8 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/14) motivate checking the candidate objects separately from the features being learned. This test measures when evidence becomes available. Comprehension remains a separate question.

## One shift, two axes

![In the previous code, a one-pixel grip shift led to separate lags of 19.684 pixels forward and 46.043 units in depth. The revised trajectory follows the original depth.](grip-depth.svg)

**A** uses the [previous engine](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/9d00197fff923d96816c11531133710e89a6fcc8/jako-juli/jako). **B** keeps the original three-dimensional path as a reference. Both curves show differences from an approach to a fixed grip. At 400 px/s, A fell furthest behind in depth at 1,110 ms and horizontally at 1,610 ms. Those peaks occurred half a second apart.

The grip alternates between 800 and 801 px every 250 ms, at a constant depth of 150 units. The [clock](src/GripClock.cs) retains the mapping from travel time to the original path and adds the horizontal correction separately. The [planner](src/RoomTravel.cs) measures the adjusted path and checks both incoming velocity and time remaining. This calculation applies only to small shifts on a clear, level, previously revised leg. Obstacles and contact still use the existing planner.

Across [2,100 positions](tests/ReturnedRailChecks.cs) at three speeds, both horizontal directions and both directions in depth, horizontal motion matched an independent sum of corrections and depth matched the stationary reference within 0.00000001 units. [Export with `-Return`](tests/Measure-SupportEdge.ps1) and select `AlternatingGrip` and `WithDepth`. The two `VsFixed` columns give the separate peak deviations.

[Lovebirds on moving perches](https://biewenerlab.oeb.harvard.edu/publication/landing-swinging-perch-peach-faced-lovebirds-prefer-extremes) provide a comparison for the timing of approach and braking. The test distances and speeds are synthetic. This does not establish the cause of any particular flight near another bird.

## An image that arrived after the turn

Two objects appeared together. One disappeared from view while an earlier image was still being processed. That image reached the decoder after the gaze returned. Could it serve as the first fresh look?

The [word memory](src/LanguageMemory.cs) now uses the capture time to answer that question. An older image can still contribute local class evidence. It cannot bridge the interruption. In [96 sequences](tests/MemberLossChecks.cs), pair associations fell from 80 to 64. All 16 removed associations depended on the delayed image. Every word was still counted once. [Export with `-TurnDelay`](tests/Measure-SightForecast.ps1).

[Chapter 5 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/11) concerns comparisons. [Object permanence in one grey parrot](https://pubmed.ncbi.nlm.nih.gov/9090138/) concerns persistence of hidden objects. Neither establishes the timing rule used here.

## Keeping the braking time

Seven reports move an already chosen grip between 800 and 801 px, one update every 250 ms. We measured the largest departure from an otherwise identical approach to a fixed grip at 800 px. Each row covers both directions, with 175 samples per approach.

| Entry speed, px/s | [Previous engine](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/ea6fe9a04f2ac09701f83ac49358889fa7c29892/jako-juli/jako), px | Revised engine, px |
|---:|---:|---:|
| 250 | 15.837 | 1 |
| 400 | 12.545 | 1 |
| 475 | 10.912 | 1 |

In the [earlier graph](grip-response.svg), A is the previous engine and B is the calculation now used on these six paths. The [flight code](src/RoomTravel.cs) still checks clearance first. Only an already revised, straight, level approach at constant depth without obstacles or contact qualifies. Each shift along the path can be at most 1.5 px.

The [clock](src/GripClock.cs) spreads each shift over the remaining time without changing speed or acceleration at either end of the correction. It checks forward motion and braking between samples. A 1 px retreat 200 ms before landing would reverse motion near the end. In that case the existing planner uses measured velocity instead. [Independent checks](tests/GripClockChecks.cs) cover 525 positions and 10,000 time conversions. In [`-Response`](tests/Measure-SupportEdge.ps1), `PriorAt1500MsPx` reconstructs the earlier result, `Replanned` reports the current engine and `Candidate` is the independent calculation.

[Lovebirds landing on a swinging perch](https://biewenerlab.oeb.harvard.edu/publication/landing-swinging-perch-peach-faced-lovebirds-prefer-extremes) give a comparison across species. The numerical limits are ours. Approaches around a second bird remain a separate question.

**The depth case is still open.** With the grip 150 units farther back at 400 px/s, the same updates produced a peak difference of 19.684 px along the flight and 46.043 units in depth. These are separate maxima against a stationary grip at that depth. [Export with `-Return`](tests/Measure-SupportEdge.ps1) and select `AlternatingGrip` with `WithDepth` enabled. `PeakDifferencePx` measures a different effect, the change from extra reports at the same instant. It was zero here.

## After a turn

A gaze change removed one object between two images. The [word memory](src/LanguageMemory.cs) could still combine the view before the turn with the first clear view afterwards. In 24 such cases the old code accepted 16 associations, including four with timed words and two objects of the same class. The revised code accepted none until a second complete view arrived. With two new views it accepted all 24. Across [288 sequences](tests/MemberLossChecks.cs) every sound counted once. [Export with `-Members`](tests/Measure-SightForecast.ps1).

[The Alex Studies, chapter 5](https://ereader.perlego.com/1/book/1812692/11) motivates keeping the objects in a comparison distinct. [Object permanence in one grey parrot](https://pubmed.ncbi.nlm.nih.gov/9090138/) is a different question from whether a new word has an unambiguous referent. The two-view rule is an engineering choice.

## Which picture belongs to the word?

[Alex’s comparisons](https://onlinelibrary.wiley.com/doi/10.1901/jeab.1988.50-553) and [chapter 5 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/11) concern relations between objects. Our engineering question comes first. Were the same candidates available when the picture was taken and when the system could use it?

When the middle object was already hidden at acquisition, the outside objects could form a clear pair. When it disappeared in transit, the [delivery code](src/EyeRoom.cs) now also catches the case where two objects of one class became one. [Word learning](src/LanguageMemory.cs) keeps that class in sight without treating its remaining member as the only possible referent.

| Synthetic result | [Earlier code](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/709641bdda8cfca57eac5ea9dd4ef7648eaf0da4/jako-juli/jako/src/LanguageMemory.cs#L519-L555) | Revised |
|---|---:|---:|
| Words heard once | 120 | 120 |
| Visual examples accepted | 116 | 36 |
| Of those, comparisons learned | 40 | 12 |

The [120 sequences](tests/MemberLossChecks.cs) crossed three arrangements, ten timings, two object orders and two decoding delays. A late picture taken at or before the word could withdraw an example. One taken afterwards could not. The revised system accepted the original clear views, two fresh clear views after a loss and the views preceding a later loss. [Export with `-Members`](tests/Measure-SightForecast.ps1).

## Seven small changes

![At 1,500 ms path A trails the static reference by 11.669 pixels. Candidate B is 0.458 pixels ahead. Both reach the final grip one pixel beyond the reference.](grip-response.svg)

The branch alternated between 801 and 800 px every 250 ms. The plot measures displacement from the same flight to a stationary grip at 800 px. **A** recalculates the rest of the approach at each update. **B** spreads only the change in endpoint over the time left. Each correction starts and ends with zero additional velocity and acceleration.

At an initial 400 px/s, A departed from the reference by up to 12.545 px. B stayed within 1 px across [six straight approaches](tests/GripResponseChecks.cs). But a single 1 px retreat with only 200 ms left could make B overshoot and reverse just before contact. We found this by checking the speed between samples. **B remains an isolated calculation.** The flight engine is unchanged. [Export with `-Response`](tests/Measure-SupportEdge.ps1).

[Lovebirds landing on a swinging perch](https://biewenerlab.oeb.harvard.edu/publication/landing-swinging-perch-peach-faced-lovebirds-prefer-extremes) provide a comparison for studying braking. The simulation inputs are independent of their measurements.

## When an empty list counts

In [Pepperberg’s study with Alex](https://onlinelibrary.wiley.com/doi/10.1901/jeab.1988.50-553), pairs of objects could lack a shared attribute or a difference. [Chapter 6 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/12) prompted a question about our evidence. Can the software distinguish observing absence from losing the chance to observe?

The earlier correction covered the forecast of a new appearance. A [separate comparison](src/LanguageMemory.cs) still used incomplete images to score the link between a word and a class over six seconds. In the simplest case, an empty image at the start and one at three seconds covered the whole window. The second image could be two conflicting detections that had both been discarded.

| Synthetic history | Camera comparison |
|---|---|
| Clear opening and clear empty views at 2 and 4 s | Count a miss |
| Only a conflict or a delivery loss at 3 s | Leave open |
| Same gap between the clear views at 2 and 4 s | Leave open |
| The latest class drops out when gaze shifts before the word | Leave open |
| A newer clear opening replaces the uncertain one before the word | Count the clear sequence |

All classes share a comparison count. We exclude an incomplete window whether it contains a hit or a miss. A genuine positive sighting still contributes to the word’s wider context. In [48 synthetic runs](tests/IncompleteCoverageChecks.cs), the [earlier code](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/3e2ddd8d6d7ee7b9a04b9e0b87e24d332cdbdb35/jako-juli/jako/src/LanguageMemory.cs#L596-L606) scored 44 misses and 4 hits. The new count is 20 clear misses. The four hits all preceded an unresolved observation. [Export with `-Coverage`](tests/Measure-SightForecast.ps1).

## The perch that stayed put

A branch at 800 px briefly reports 801, then 800 again at the same instant. No travel occurred between reports. Repeating this every 250 ms used to restart braking each time. In one two-second approach, position at 1.5 s was 712.863 px instead of 725. The first 10 ms after the first update differed by only 0.032 px.

The [direct path](src/RoomTravel.cs) now retains its original clock when the final grip is unchanged and the same unloaded pose still has a clear route. In [108 geometries and report sequences](tests/ReturnedRailChecks.cs), each corrected path matched its reference at 175 sample times. An added obstacle still forced a new clearance calculation. [Export with `-Return`](tests/Measure-SupportEdge.ps1).

Real movement remains distinct. When the final coordinate alternated between 801 and 800 across polls, the example reached 713.331 px at 1.5 s. How much braking those small changes warrant remains open. [The host](src/Host.cs#L267-L278) normally checks once per poll. Duplicate reports were a numerical stress case. Neither these results nor [landings by lovebirds on a swinging support](https://biewenerlab.oeb.harvard.edu/publication/landing-swinging-perch-peach-faced-lovebirds-prefer-extremes) establish what happened beside Juli.

## Two small shifts

[Bhagavatula and Biewener](https://pubmed.ncbi.nlm.nih.gov/40260591/) measured lovebirds landing on a swinging perch. Here we addressed a geometry error after the grip and landing time were already fixed. We used no landing preference or timing rule from that study.

An [older approach](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/de8f173d93fb1b28134b4bc2dffed8487a1c3277/jako-juli/jako/src/RoomTravel.cs#L1495-L1525) could change its endpoint without updating the start. At fraction u along the path this shifts the current position by u times the change in endpoint. In the [plotted example](fine-rail.svg), the perch moved from 800 to 799 to 798 pixels. With 150 ms left the second change immediately pulled the old position back by 0.996 px.

[The correction](src/RoomTravel.cs) starts the revised segment at the displayed position and projects incoming velocity onto the new path. Here the preceding 25 ms gave 66.30 px/s. The existing braking limit allowed 47.97 px/s on entry. The first 10 ms then carried the bird 0.451 px forwards. The foot and wing phases continued on the same clock.

[144 isolated approaches](tests/FineRailChecks.cs) cover both directions, three incoming speeds, horizontal and vertical shifts of ±0.25, ±1 and ±1.5 px, with and without a provisional report. All retained position at the update. A loaded contact or insufficient time for a new segment still uses the previous tolerance. For example, the last millisecond check verifies that a tiny update alone does not force a return. It does not establish a smooth path in that millisecond. [Export with `-Fine`](tests/Measure-SupportEdge.ps1).

## What disappeared?

[Chapter 10 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/16) and a [study of object permanence in one grey](https://pubmed.ncbi.nlm.nih.gov/9090138/) prompted a narrower software question. When a word arrives, did the latest accepted image already contain the object?

Two conflicting descriptions of the same patch could both be dropped, leaving an apparently empty list. A candidate could also vanish between acquisition and delivery. The [visual field](src/RoomVision.cs) now retains uncertainty even with no surviving candidates. A [loss at delivery](src/EyeRoom.cs) prevents the word forecast from treating that frame as proof of absence. If a later turn removes a track after a clear image, the [stored membership of that image](src/LanguageMemory.cs) still excludes the object from new appearances. It never restores a hidden object to current sight.

Across [72 synthetic cases](tests/FieldOpeningChecks.cs), the earlier calculation counted 64 trials, including 32 hits. The corrected calculation retained 32 trials, including 16 hits, exactly as specified by the scene history. The old and new hit rates are both one half. That percentage alone hid the error. These cases test evidence handling. They do not measure an animal’s understanding. [Export with `-Field`](tests/Measure-SightForecast.ps1).

## The back in profile

[One filmed African grey](../boss.md#round-1d-the-body-hardly-straightens) showed a 6° difference between median back angles with the bill inside the bowl and between visits. To check our choice of landmarks, we projected the [posed model](src/Plumage.cs) from three fixed directions. The joints ran at 100 Hz. The surface was sampled at 5 Hz, starting at time zero. We used the first four visits and three pauses in each of nine pellet runs.

The [profile calculation](tests/BackProfileChecks.cs) projects the torso and folded wings orthographically. At 15 equally spaced points from 15% to 85% of the projected pelvis-to-neck axis, it finds the outermost triangle edge on the back side and fits a straight line. The central view looks across the line from perch to dish. Separate head and tail meshes, the legs and the dish are excluded. There is no pixel rounding or camera occlusion. The angles below are differences of medians within each run.

| View | Back profile | Shorter fit from 25% to 75% |
|---|---:|---:|
| −30° | 15.64–16.74° | 14.05–15.50° |
| Side | 17.47–18.27° | 16.30–16.99° |
| +30° | 15.53–16.15° | 14.07–14.82° |

In the side view the median was 19.33–20.17° inside and 37.39–37.69° between visits. In the film the corresponding readings were 19° and 25°. The pauses deserve closer study. One video with different landmarks and an unknown camera angle cannot set a target. [Export with `-Profile`](tests/Measure-MealWindow.ps1).

## An unclear opening

Imagine an ambiguous shape followed by a clear empty view, both captured before a word was recognized. If the empty image arrived just afterwards, the [previous calculation](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/57d5bcbd6541dc56853c7355e5df71a47ebff248/jako-juli/jako/src/LanguageMemory.cs#L1396-L1408) could discard the word. [Chapter 6 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/12) and [Pepperberg’s study of Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) concern the absence of a shared or differing attribute. Here we apply a narrower distinction between an observed absence and missing evidence.

[At recognition](src/SightForecast.cs), probabilities are frozen. An opening may await a frame captured by that instant, subject to the existing delivery limit of less than 2.5 seconds. The latest such frame must be clear. A later capture cannot fill the gap. A camera change cancels the comparison.

We [varied three images](tests/UnclearOpeningChecks.cs) among empty, present and ambiguous, four delivery splits and three outcomes. With an earlier clear frame the previous code counted 69 of 108 eligible trials. Without that frame it counted 57. Both groups now count the same 108, including 72 confirmed appearances. All 648 cases match the reference. These counts measure eligibility. Word comprehension remains untested. [Export with `-Unclear`](tests/Measure-SightForecast.ps1).

## Which image opens the forecast?

Suppose a class appears, disappears before word recognition, then reappears twice. The [old forecast](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/295b1e53f964cc990f88dd5a20552eaf1c6b3709/jako-juli/jako/src/SightForecast.cs#L210-L225) could exclude the class if the early images arrived late. Each delayed frame added exclusions, including ones the next image had already cleared.

[The fix](src/SightForecast.cs) uses the last clear capture at or before recognition. It leaves the probabilities frozen. A later capture can supply evidence of an outcome. Ambiguous fields still interrupt the comparison.

We borrowed the idea of varying one feature from [chapter 5 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/11). [Alex compared objects](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/). Here we varied delivery alone. Three captures yielded eight presence patterns. At a fixed recognition time, zero to three of those images had arrived. The class then appeared early, late or never. The same 48 cases should qualify. Previously the software lost 24 of them, eight per outcome. [All 96 now agree with the reference](tests/OpeningSightChecks.cs). [Export with `-Opening`](tests/Measure-SightForecast.ps1).

## Four visits and three pauses

[Claude Code’s review](../boss.md#round-1d-the-body-hardly-straightens) reports a 6° difference between two median back angles in a recording of one grey. In our [simulation](tests/BillLiftChecks.cs), we measured the 3D axis from pelvis to neck pivot. A projected back contour and this internal axis can differ, especially when the bird turns.

We integrated the joints at 100 Hz. We sampled every 200 ms at 20 offsets per series, using the first four visits below the rim and the three intervening gaps. Across nine pellet series the difference of the two medians ranged from 25.87° to 27.00°. Those 180 readings reuse nine paths. The large swing warrants investigation. No reference angle was imposed on the [motor](src/FeedingPose.cs#L163-L176). [Export with `-Inclination`](tests/Measure-MealWindow.ps1).

### Which series gave 420–950 ms?

[Claude Code asked](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/ce7c19cf80e9284b8f7ff7290711b44412e0c13f/jako-juli/juli/diary.md#L140) about the earlier 100 Hz calculation. **The range spans all nine series.** Each row below contains six visits and five gaps. These are [sampled target poses](tests/MealWindowChecks.cs) before joint integration. The boundary is the tip passing below the rim inside the opening. The phase of head lift and surface overlap are separate measurements.

| Fill | Start | Below rim, ms | Exit to next entry, ms |
|---:|---:|---:|---:|
| 1 | 37 | 760–800 | 2330–2360 |
| 1 | 200 | 690–930 | 2700–2770 |
| 1 | 1193 | 740–950 | 2860–2900 |
| 20 | 37 | 620–650 | 2490–2500 |
| 20 | 200 | 560–740 | 2880–2900 |
| 20 | 1193 | 590–750 | 3050–3070 |
| 39 | 37 | 470–500 | 2630–2650 |
| 39 | 200 | 420–570 | 3030–3040 |
| 39 | 1193 | 450–590 | 3180–3250 |

[Export all 54 visits without switches](tests/Measure-MealWindow.ps1).

## One instant, two positions

A [comparison inspired by chapter 5 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/11) holds the final position and time fixed while varying how the position arrives. [Alex compared objects](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/). The comparison here tests software.

With 145 ms to contact, the model was at 797.1513 pixels on a path toward 800. The last report placed the perch at 798.25. In the [earlier calculation](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/016fcf83dc3c5444aeceddab0116db883ec8f6cd/jako-juli/jako/src/RoomTravel.cs#L1483-L1511), two small shifts could each fall below the 1.5 pixel threshold. A provisional point behind the bird could also leave the revised speed at zero.

| Reports at the same instant | Old displacement after 10 ms, px | Revised displacement, px |
|---|---:|---:|
| 798.25 | +0.199 | +0.199 |
| 799 → 798.25 | −1.222 | +0.199 |
| 797 → 798.25 | +0.015 | +0.199 |

[The route calculation](src/RoomTravel.cs#L1495-L1517) now keeps the original approach for that instant. Out of 24 sequences of multiple reports, 16 differed from the four single-report references before the fix. All 24 now agree within 10⁻⁸ in the [checked quantities](tests/RailPacketChecks.cs), including the foot pose and wing phase. [Export with `-Packet`](tests/Measure-SupportEdge.ps1). Isolated small shifts at different times still use the existing threshold.

## Timing food contact

[The sensor](src/BillSense.cs) uses intersections of bill and food surfaces. It never reads the motor phase. Given the last overlap at a, first clear sample at b, last clear sample at c and next overlap at d, the gap lies within [c − b, d − a] under a single transition at each edge. Short events between samples may be missed. The smallest spread consistent with the closed bounds is the largest lower bound minus the smallest upper bound, clipped at zero.

We sampled the [same nine pellet series](tests/MealWindowChecks.cs) at 100 Hz and kept every fourth sample for 25 Hz. Both counted five gaps per series. At 25 Hz the minimum spread was zero in all nine. At 100 Hz it was about 10 ms in three series, 20 ms in four and zero in two. Zero leaves the difference unresolved. The [figure](bill-pauses.svg) uses fill 20 and start 1193. [Export both rates](tests/Measure-MealWindow.ps1).

A change of surface cancels an unfinished gap. A break in observation clears the sequence. The [read-only panel](src/CareReading.cs) reports the latest complete range and the minimum spread in the current sequence. The [earlier rim measure](#how-long-the-bill-stays-in-the-bowl) uses a different boundary.

## How long the bill stays in the bowl

The [motor](src/FeedingPose.cs#L112-L145) sets a base period from the start time and a trait, then varies the phase slightly with a sine term. Phase 0.41 to 0.62 covers the upward transition. Multiplying a period by 0.21 therefore gives no direct measure of time in the bowl. [Crop transfer](src/Life.cs#L328-L331) follows a separate phase crossing on the same clock.

We [sampled the geometry](tests/MealWindowChecks.cs) every 10 ms for six consecutive dips at each of three start times and three constant pellet fills. Across these 54 dips, three criteria gave different durations.

| Criterion | Shortest | Longest |
|---|---:|---:|
| Upper hook below the rim plane, inside the opening | 0.42 s | 0.95 s |
| Either bill region intersecting food | 0.51 s | 0.80 s |
| Motor at full dip | 0.30 s | 0.42 s |

The opening uses radius 0.245 times the bowl width scale at the [lip height](src/PerchFurniture.cs#L92-L96). The pause begins at the first sample outside and ends at the next first sample inside. The range of five pauses **within each series** was only 10–70 ms. A 10 ms spread is one sample step. Across all nine series the pauses ran from 2.33 to 3.25 s.

[Export all visits](tests/Measure-MealWindow.ps1) with `-ChecksFolder` pointing to an isolated build. These are model coordinates, with no camera or video resolution involved. The static pellet surface differs from a bird handling seeds. This supports the timing concern in [round 1c](../boss.md#round-1c-two-readings-reconciled-and-two-meals-that-fail). It gives no target duration for a grey parrot.

## When the branch moves again

A [revised route](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/b6016f36353f0114b5160e974dbf3968c12829a3/jako-juli/jako/src/RoomTravel.cs#L1488-L1504) could be younger than the 25 ms used to estimate incoming velocity. The earlier position then stopped at the start of that route while the denominator stayed at 25 ms. Each new estimate fed the next one.

[RoomTravel](src/RoomTravel.cs) now uses the time actually available, up to 25 ms, on a revised airborne segment. A replacement at the same instant reuses the incoming vector before projection. Otherwise a provisional turn could remove speed even though the body never moved along that turn. The original push, chosen grip, wing phase and foot reach are preserved.

[Paired calculations](tests/FollowRailChecks.cs) start 800 px from touchdown with two seconds left. The branch moves 2 px away, closer or down per update. We vary direction, speed (250, 400 or 525 px/s) and rate (4, 25, 40, 50, 60, 100 or 120 Hz). Each series has ten updates, or three at 4 Hz. Half include a second report at the same time. A separate calculation evaluates the cubic displacement directly on each straight segment.

| Cases exceeding 10⁻⁸ px or 10⁻⁸ px/s error | Earlier | Revised |
|---|---:|---:|
| 54 single reports at 4–40 Hz | 0 | 0 |
| 72 single reports at 50–120 Hz | 72 | 0 |
| 126 paired reports | 126 | 0 |

In eight additional approaches with an obstacle, the new projection matched the measured displacement on the curved path, including four with depth. [Export with `-Rail`](tests/Measure-SupportEdge.ps1) using `-ChecksFolder` from an isolated test build. The [desktop poll](src/Host.cs#L267-L276) waits at least 250 ms between reads. The short intervals stress the geometry in isolation.

## Two regions of one bill

We sampled [182 simulated dips](tests/BillPieceChecks.cs) every 10 ms and gave a second observer every fourth sample. Both read the same geometry at the same comparison times. At 25 Hz both regions first intersected food in the same frame 110 times. At 100 Hz they did so 18 times. In the remaining 164 cases the fixed part registered first.

| Time between first positive samples | 0 ms | 10 ms | 20 ms | 30 ms | 40 ms |
|---|---:|---:|---:|---:|---:|
| 25 Hz | 110 | — | — | — | 72 |
| 100 Hz | 18 | 83 | 58 | 18 | 5 |

At the first full dip on the 25 Hz grid, the [two signal ranges](biology.md#adapting-to-contact) overlapped in all 182 coarse readings. The denser observations separated them in 81 cases, including 29 where the first coarse detections coincided. [Export the paired samples](tests/Measure-BillPieces.ps1) with `-ChecksFolder` pointing to the test build. The [figure](bill-contrast.svg) uses Pellet, fill 1, start 37, approach 3, from 7.00 to 7.04 s.

**Bounds.** At the first sample, A can be anywhere from zero to one. During a hold, R decays by exp(−Δt / 40 ms). For unequal samples we allow one switch anywhere between them and evaluate both extremes. Equal samples assume a hold. A brief touch between two misses can therefore go undetected. A gap over 100 ms, a changed fill or missing regional evidence restarts the estimate. A corrected frame replaces the earlier reading at that time.

An [independent calculation](tests/BillAdaptationChecks.cs) evolved A directly in 8,748 endpoint cases covering 256 input sequences. It agreed with the bounds to within 10⁻¹². The bounds depend on the assumed contact history and time constant.

## Which clock predicts the sighting

[Comparing attributes in Alex’s study](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) inspired a control where we kept one visual attribute fixed. The clocks and delays here are software choices. In the [synthetic sequences](tests/AcousticTimingChecks.cs), one detector class appeared after each of 128 sounds. A took 0.9 seconds to decode and B took 0.1. In the first two runs only the time reference changed.

| Reference | First detection after A / B ended | Early / late | Mean squared error with / without sound label |
|---|---|---|---|
| Decode | 3.5 / 3.5 s | 64 / 64 | 0.0278 / 0.2500 |
| Word end | 3.5 / 3.5 s | 0 / 128 | 0.0278 / 0.0100 |
| Word end | 2 / 3.5 s | 64 / 64 | 0.0278 / 0.2500 |

Counts span each full run. Errors cover the last 16 forecasts, scored before learning each outcome. Lower is better. [Export the eight blocks per run with `-Delay`](tests/Measure-SightForecast.ps1).

[Occurrence](src/SightForecast.cs) still uses six seconds after decoding. For timing, the [audio clock](src/LanguageMemory.cs) now puts the boundary between early and late three seconds after the word ends. If decoding has already reached that boundary, or the second confirming frame comes more than six seconds after the word, the sighting counts with unknown timing. Only post-decode frames can confirm a sighting. Delays can still hide earlier events. This session memory has no motor output.

## Room below a beam

After the [entry speed correction](#incoming-speed-and-obstacle-clearance), we added a second obstacle to the geometry. The [earlier calculation](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6e71f740089932930c9986a5a1eb8d33dc5601c3/jako-juli/jako/src/RoomTravel.cs#L2420-L2431) added 28% of the projected height above a post. If that movement reached the underside of a beam, it could add another climb over the entire beam. A feasible path through the opening went unexamined.

During an airborne revision, [RoomTravel](src/RoomTravel.cs) now tries the opening first when the extra margin alone causes this conflict. It fits the curve between the two surfaces and checks the turn, length and motion along the whole path. A narrow retry can reduce the fitting margin to one pixel. The final sweep retains an extra half pixel on each side. If the fit fails, the original search continues.

| 648 paired cases | Earlier | Revised |
|---|---:|---:|
| Through the opening | 458 | 648 |
| Over the beam | 190 | 0 |
| Longer than the 1,134 px allowance | 26 | 0 |
| Maximum planned length | 1,165.80 px | 839.45 px |

For the 190 former detours, peak added height ranged from 262.05 to 303.74 px before and 7.45 to 20.92 px after. In 32 other cases the peak rose by less than one pixel. The [illustrated case](diary.md) has a horizontally moving support, 450 px/s incoming speed, the post at one quarter of the distance, 8 px intrusion and 48 px overhead clearance. The allowance is 2.1 s × 540 px/s. An overlong plan would trigger recovery before completing the path shown.

The [fixture](tests/WindowChecks.cs) uses a projected height of 176 px, three support conditions, two directions, three speeds and three positions for the 44 px wide obstacles. We crossed post intrusions of 1 and 8 px with headroom of 12, 24, 36, 48, 55 and 80 px. The 512-interval sweep and a separate edge calculation at 2,048 intervals agreed on the revised passages. With an opening 4 px too small, all 18 controls went above it. In 16 simulated branch shifts the chosen grip, wing phase and foot reach remained continuous.

[Export](tests/Measure-Window.ps1) with `-ChecksFolder` pointing to an isolated build of the tests. Use `-Profile` for the plotted outlines. For the earlier series, compile the same tests against [the previous source](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/6e71f740089932930c9986a5a1eb8d33dc5601c3/jako-juli/jako/src) and export in a separate process. These are projected rectangles and fixed obstacles. The counts give no frequency estimate for a moving neighbour.

## Following pieces through a dip

We held the [approaches and fill levels](#two-views-of-the-same-dip) fixed and changed which evidence we kept. At 25 samples per second, 26 of the 156 single-food approaches involved only the continuous pellet bed. The table covers the other 130. At full depth both bill groups intersected food in every one.

| Pieces intersecting both groups in the same frame | First overlap | Full depth |
|---|---:|---:|
| None | 62 | 8 |
| One | 29 | 7 |
| Two or more | 39 | 115 |

In the eight cases with no shared piece at full depth, the two groups intersected different neighbours. A separate question is which pieces touched **either** group in **every** sampled frame over the 120–240 ms between these poses. None persisted in 13 approaches, one in 29 and several in 88. We cannot infer what happened between frames.

[Checks](tests/BillPieceChecks.cs) also cover 26 mixed approaches. For the first approach in each of 14 bowl configurations, an independent calculation used edge crossings in world coordinates and tracked actual scene objects. It agreed with the counts. [Export the 364 endpoint rows](tests/Measure-BillPieces.ps1) with `-ChecksFolder` pointing to the separate test build.

In a local timing check at full depth, counting all pieces raised the median time for overlap and clearance from 2.03 to 3.33 ms for the equal mixture. Each median covers seven batches of 20 calls after warm-up. These are isolated geometry timings. There is no live verdict on either bird’s feeding.

## When an object appears

[Alex compared attributes of objects](https://pubmed.ncbi.nlm.nih.gov/16812572/). We took a design idea from [chapter 5 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/11) and held the detector class and its frequency fixed while changing its timing. This is a software comparison. It cannot establish comprehension or measure a parrot’s response time.

The [session memory](src/SightForecast.cs) follows six seconds after decoding one familiar word. For an initially absent class, two consecutive captures confirm a sighting. The first frame of the pair determines whether the class was detected by second three [after the word ended](#which-clock-predicts-the-sighting). For a late label we require a frame at or after second three in which the class was still absent before the first detection. A gap across the boundary or an earlier isolated detection can leave timing unknown even when the class is confirmed. A missing, uncertain or excluded sighting breaks the timing sequence.

With the previous two timing labels held fixed, we compare estimates with and without the sound identifier. Both use the same earlier events, up to four per identifier in that context, with one extra early and one extra late count per estimate. Scoring requires evidence for this identifier and at least one other. The [Objects tooltip](src/CareReading.cs) shows early, late and uncertain counts and the errors when available.

The [fixture](tests/TimedSightChecks.cs) always shows the same class at second two or four. Each series has 128 events, including 117 matched comparisons. At both one and four frames per second we got the same predictions. The table shows mean squared error over selected events. Lower is better.

| Sound pairing | Events | With sound | Pooled |
|---|---:|---:|---:|
| Fixed | 113–128 | 0.0278 | 0.2500 |
| Switched every 16 | 113–128 | 0.2500 | 0.2500 |
| Reversed after 64 | 65–80 | 0.5694 | 0.3125 |
| Same reversal, later | 113–128 | 0.0278 | 0.2500 |

[Export the three series with `-Timing`](tests/Measure-SightForecast.ps1). The comparison only covers sightings with enough timing evidence. A longer rhythm may still explain the sound association. Scores stay in the session and never control speech or motion.

## Incoming speed and obstacle clearance

[Previously](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L1495-L1504), a revised approach inherited the old speed factor during obstacle checks. Only afterwards did it use the incoming velocity. [RoomTravel](src/RoomTravel.cs) now projects a velocity estimate covering [up to 25 ms](#when-the-branch-moves-again) onto each candidate’s initial direction, scales it by the remaining time and divides by the candidate’s 3D length before checking the moving silhouette. The factor still ranges from 0 to 2.8. The chosen destination stays fixed.

We [placed a 44 px wide obstacle](tests/SupportEdgeChecks.cs) at a quarter, half or three quarters of the horizontal distance. Its top edge sat 0.25, 1 or 4 px above or below the lowest point of the updated direct flight silhouette over that strip. We paired two prior factors (0 and 1) at 320, 385 and 450 px/s in both directions. Each approach had 2.1 s left. The branch was fixed or sampled during a horizontal or vertical oscillation. Increasing the reference sweep from 512 to 2,048 intervals moved the estimated edge by less than 0.001 px.

| Synthetic geometry | Earlier order | Revised order |
|---|---:|---:|
| Unnecessary climbs in 324 open passages | 184 | 0 |
| Final paths still intersecting the obstacle in 324 obstructed passages | 24 | 0 |

In 16 further cases the branch moved 8 px. The selected target, wing phase and foot reach were continuous across the update. These deliberately narrow gaps reveal errors in this calculation. They cannot tell us how often a jump occurs near another bird. [Export the paired cases](tests/Measure-SupportEdge.ps1) with `-ChecksFolder` pointing to a separate test build containing `Dogrulama.exe`.

## Holding the last two outcomes fixed

[Alex compared objects](https://doi.org/10.1901/jeab.1988.50-553). Our question, inspired by [chapter 5 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/11), is narrower. If the last two visual outcomes are the same, does a sound identifier improve a prediction?

The [session memory](src/SightForecast.cs) tracks whether an initially absent detector class appears in consecutive frames in the following six seconds. Within each ordered pair of previous outcomes it retains up to four examples per sound identifier. We score an identifier only if both it and another identifier have already occurred in that context. We compare its estimate with the pooled estimate from the same retained observations. Each has one added hit and one added miss. Both predictions are fixed before the new outcome. A break interrupts the pair. Clearing the session erases the histories.

In the [fixture](tests/MatchedSightChecks.cs), X means confirmed and Y means absent. Repeating XY or XYYX with one fixed sound per outcome gave no eligible comparison. We then held the XXXYXYYY cycle fixed for 80 events. The sound pairing either stayed fixed, switched every eight events or reversed once after event 40. Lower mean squared error is better.

| Pairing and events | Split by sound | Pooled |
|---|---:|---:|
| Fixed, 65–80 | 0.0278 | 0.2500 |
| Switch every eight, 65–80 | 0.2500 | 0.2500 |
| Reversed, 41–56 | 0.5694 | 0.3050 |
| Reversed, 65–80 | 0.0694 | 0.2775 |

[Export with `-Matched`](tests/Measure-SightForecast.ps1). These scores measure a synthetic prediction task. They cannot establish word comprehension or rule out longer rhythms. No score drives speech, attention or movement.

## Checking both sides of contact

The [calculation](src/BillClearance.cs) holds the jaw opening and horizontal coordinates fixed. At each shared horizontal position it compares food height with bill height. Over the common projection of two triangles, the largest difference occurs at a projected vertex or edge crossing. We also check vertical faces with a line projection. Taking the largest positive difference over all pairs gives the smallest upward shift that leaves the patch above all food, allowing contact.

We varied only sampling rate across [the same 156 approaches](#two-views-of-the-same-dip). Each entry is a percentage of the outer rim diameter. The first column of measurements averages the first observed intersection on each path. The peak covers samples up to the first full dip.

| Samples per second | Mean at first intersection | Range of peaks |
|---|---:|---:|
| 25 | 2.12% | 5.67–15.72% |
| 50 | 1.13% | 5.67–15.72% |
| 100 | 0.59% | 5.67–15.72% |

Here each peak occurred at full depth and matched across rates for that path. At full depth we displaced a copy by the computed distance plus or minus 0.0000001 model units. The [independent triangle test](src/BillPatch.cs) found an intersection on the lower side and none on the upper side in all 468 comparisons. This holds for frozen geometry before final scene corrections. It gives no guarantee between frames or for a different path. [Checks](tests/BillClearanceChecks.cs) · [Export](tests/Measure-BillClearance.ps1) with `-ChecksFolder` pointing to the separate test build. The export stores ratios before conversion to percentages.

## Two views of the same dip

We repeated [the same 156 paths](#inside-the-bowl) without changing the jaw opening or the position of a single food item between measurements. The original sensor checks a segment swept by one point. The [second sensor](src/BillPatch.cs) checks the selected bill triangles at each sampled pose. Edge and corner contact count. Collapsed triangles and the bowl itself do not. A brief intersection between samples can still escape the second sensor.

| Samples per second | Both methods | Surface only | Point only | Neither | First surface observation to first full depth |
|---|---:|---:|---:|---:|---:|
| 25 | 121 | 35 | 0 | 0 | 120–240 ms |
| 50 | 121 | 35 | 0 | 0 | 120–260 ms |
| 100 | 121 | 35 | 0 | 0 | 120–260 ms |

The [fixture](tests/BillSenseChecks.cs) stops each approach at full depth, before final scene corrections. At 25 Hz an [independent calculation](tests/BillPatchChecks.cs) transformed food into world coordinates. In all 156 first positive samples an edge passed through the interior of a triangle. This confirms actual mesh penetration in the fixture. The time ranges compare two sampled poses. They cannot establish sensory latency, a sustained grip or successful eating. [Export the paired results](tests/Measure-BillSense.ps1) with `-ChecksFolder` pointing to the separate test build.

## Inside the bowl

The [earlier check](tests/CognitiveChecks.cs) could establish that the hook reached a planned point. Could it reach that point without meeting food? We kept the approaches fixed and checked the triangles of each fill. Holding one part of a comparison fixed follows our reading of [The Alex Studies, chapter 5](https://ereader.perlego.com/1/book/1812692/11). [Alex compared objects](https://doi.org/10.1901/jeab.1988.50-553). This is a geometry check.

Each cell counts approaches with a crossing by the first full dip, out of 13. Column headings are model fill units. The fixture samples prescribed motion before the final neck corrections. A separate scene check verifies that the corrected pose reaches the sensor.

| Food | 1 | 20 | 39 |
|---|---:|---:|---:|
| Pellet | 8 | 10 | 9 |
| Vegetable | 7 | 13 | 13 |
| Fruit | 6 | 13 | 13 |
| Walnut | 3 | 13 | 13 |

[Export](tests/Measure-BillSense.ps1) with `-ChecksFolder` pointing to the separate test build. The same 121 of 156 paths registered a crossing at 25, 50 and 100 Hz. The three rates repeat the same cases. [An independent vertical intersection check](tests/BillSenseChecks.cs) agreed for all 48 cuts. A point can miss a piece that another part of the bill touches. None of these counts estimates how often a meal succeeds.

## Between two positions

Two synthetic approaches share the entire earlier track, start at 385 px/s and reach the same position after a gap of duration T. Inside the gap we add or subtract 162.5 t²(t/T − 1) pixels, with times in seconds. The displacement vanishes at both ends. The final speeds differ by 325 T px/s. Both accelerations stay within ±650 px/s².

[Export `-Hidden`](tests/Measure-PostForecast.ps1). At 1 s on a horizontally moving branch, a 50 ms gap hides final speeds of 376.875 and 393.125 px/s. Halfway through, the two positions differ by only 0.102 px. Using that exact extra sample and the endpoint to estimate speed reduces the worse of the two peak projection errors from 0.142 to 0.107 px. The [isolated geometry](tests/VariableSpeedChecks.cs) samples the top edge of the body at 81 points along the remaining path. The largest separation between the two outlines across 60 pairs is 0.582 px. We used unrounded coordinates. These results cannot explain a large visible jump on their own. No flight controller changed.

## Changing only the delay

[Chapter 5 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/11) and [Pepperberg’s comparisons](https://doi.org/10.1901/jeab.1988.50-553) motivated holding other features fixed. Alex compared objects. In our [synthetic control](tests/ToeSequenceChecks.cs) the first two toes alternate as leaders. Toe three always follows, after 25 or 100 ms. The rule stays fixed, reverses after 20 events or flips every two events. The [export with `-Timing`](tests/Measure-ToeSequence.ps1) reports the same 40 events for each comparison.

| Mean timing error, events 21–40 | Pooled | By first group | By first group with recent events weighted more |
|---|---:|---:|---:|
| Stable | 0.05351 | 0.00404 | 0.01689 |
| Reversal | 0.05351 | 0.10100 | 0.06756 |
| Balanced | 0.05351 | 0.05635 | 0.07075 |

At 125 ms alone the errors are identical across series (0.00209, 0.00404 and 0.01689). Only deadlines 25–99 distinguish the two delays. Each probability uses one extra hit and one extra miss. Recent weights halve every four eligible events for that group. After reversal they improve on full group history, while pooling still scores best. No score controls movement.

## Two outcomes in memory

Can a predictor ignore the word and still do as well? In XYYX repeated it can. Every pair of previous outcomes has only one possible successor. In XXXYXYYY repeated, every binary triple occurs once per eight positions across cycle boundaries. Each pair is followed equally often by either outcome over a full cycle. The cue still predicts the outcome perfectly by construction. A longer history could also do so.

[Chapter 5 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/11) and [Pepperberg’s object comparisons](https://doi.org/10.1901/jeab.1988.50-553) motivated holding features constant while changing one. Alex compared objects. Here we change order in synthetic input, with a detector class confirmed after X alone.

| Mean squared error on events 21–40 | Current cue | Previous outcome | Last two outcomes |
|---|---:|---:|---:|
| XY | 0.0278 | 0.0278 | 0.0278 |
| XYYX | 0.0278 | 0.2500 | 0.0278 |
| XXXYXYYY | 0.0278 | 0.2500 | 0.2500 |
| XXYXZXZYXX | 0.0278 | 0.3056 | 0.2468 |

[Export all 160 events with `-Pairs`](tests/Measure-SightForecast.ps1). The [session comparison](src/SightForecast.cs) estimates each probability from up to four previous results for its key, adding one hit and one miss before division. Predictions freeze before observing the result. A gap or an excluded class breaks the sequence for that class. Two consecutive valid outcomes must precede the next shared score. A gap preserves previously counted transitions. Resetting the session clears all counts. The [panel](src/CareReading.cs) reports the three means across that common subset for the session. These scores cannot show comprehension and never direct a response.

## When a third position helps

The [isolated geometry](tests/VariableSpeedChecks.cs) compares two estimates on the same moving or fixed support. The first uses the last two delivered positions. The second takes the change between consecutive 25 ms averages as acceleration and projects from the latest midpoint to now. Neither receives the true speed.

Across [972 comparisons with `-Predict`](tests/Measure-PostForecast.ps1), the three-position estimate reduced the maximum projected top-edge error in 240, increased it in 120 and tied in 612. At 50 ms latency on a horizontally moving branch, with a forecast at 1 s and a ramp from 385 to 450 px/s, the new estimate reaches 450 at 100 ms. At 150 ms it predicts 482.5 because the last delivered samples still show acceleration. The two errors then measure 0.149 px and 0.604 px respectively. This overshoot is why the estimator remains outside the motor controller.

## Contact at the end of a crossing

During an ordinary step we already checked whether the feet had stopped at a usable point. A flight over an obstacle on the same branch bypassed that check. If the planned endpoint became blocked, recovery could begin even with a usable foothold.

The [contact solver](src/RoomTravel.cs) now checks the last measured foot area against the projected wood after the full flight has elapsed. It checks both the adjusted pose and the space swept by the correction. A foot in the air or an arrival on a different support cannot use this shortcut. An interrupted route provides no successful timing sample. The usual [decision process](src/Life.cs) runs after confirmed contact.

[Replay the moving obstacle](tests/ReboundChecks.cs) at 17, 25 and 60 Hz in both directions. Its travel ranges from 40 to 120 px. Of 30 blocked approaches, 27 retained a measured grip. At the left edge, all three 120 px cases failed the check. The largest displacement to the following resting pose among the accepted cases was 4.60 px. The fixture has no dishes and cannot assess every live encounter.

## Two recovery models

[Run the comparison](tests/Measure-Release.ps1) with `-Recovery`. Each row starts fresh. Ten pulses arrive 5 or 20 ms apart, followed by one probe. The values below are relative weights for that probe. The first pulse has weight 1.

| Gap | Fixed, 5 ms | Fixed, 20 ms | Activity, 5 ms | Activity, 20 ms |
|---|---:|---:|---:|---:|
| 50 ms | 0.56072 | 0.67974 | 0.77821 | 0.77903 |
| 75 ms | 0.67861 | 0.76569 | 0.85333 | 0.84498 |

For a gap of d ms and activity A just after the previous arrival, the deficit is multiplied by `exp(-(d + g × 40 × A × (1 − exp(−d/40))) / 80)`. The illustrative gain g is 0.25. We selected it to explore a crossover. At zero gain, [the tests](tests/ReleaseChecks.cs) recover the fixed model. An independent sum over the individual arrivals verifies the integral. Both curves rise monotonically with the gap, so this model still misses the temporary peak described in the [auditory study](https://pubmed.ncbi.nlm.nih.gov/21409439/).

## How spacing affects transmission

The same number of inputs can arrive with different timing. [Chapter 5 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/11) suggested the comparison design of holding one feature fixed. The physiology question comes from [chick auditory synapses](https://pmc.ncbi.nlm.nih.gov/articles/PMC3257163/). Neither source sets a time constant for a grey parrot’s foot.

In the [parallel calculation](src/PlantarAfferents.cs), each terminal starts with a weight of 1. Each arrival contributes the current weight and uses 25% of what remains available. The deficit decays exponentially with a time constant of 80 ms. Both numbers are assumptions. The two paths share arrival times and have separate relay cells. The foot tooltip shows the count, mean weight and relay output for sustained pressure over 250 ms. With no arrivals the mean stays blank. Reading the panel leaves both paths unchanged.

| Six artificial arrivals | Mean weight | Sixth weight | Next arrival after 250 ms |
|---|---:|---:|---:|
| 10 ms apart | 0.6421 | 0.4304 | 0.9702 |
| 40 ms apart | 0.8061 | 0.7272 | 0.9800 |
| Two groups of three, 10 ms within groups, 160 ms between | 0.7794 | 0.6022 | 0.9759 |

There is a clear limit. After trains of ten pulses at 200 and 50 Hz, the model gives 0.765 and 0.829 respectively after 100 ms. Its curves never cross because both deficits decay at the same rate. The selected chick auditory responses reversed order between 50 and 100 ms. [Export the six-pulse rows](tests/Measure-Release.ps1) or add `-Recovery` for the separate ten-pulse comparisons. No result feeds movement or attention.

### Sharing the order check with Juli

[Juli’s auditory comparison](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/597ac2276996bbb6e5611efcc2d2cd254d2a67d0/jako-juli/juli/diary.md#L93-L95) measures active cells. The [shared CSV](tests/sight-order.csv) contains only X and Y in four orders. Each column after the event index is a separate 40-event series. The first two reproduce the Jako sequences. The other two swap X and Y. [Verify the columns](tests/Check-SightOrder.ps1) with the same `-ChecksFolder` as the export.

Each project can generate its own artificial signals. Keep event numbers and order names outside the learner. Compare responses to repeats of X with responses to X and Y on separate examples. The count 30 out of 31 describes coverage in one direction. For symmetric overlap we also need the size of the first set. Two empty sets give no evidence of discrimination. No recording or memory data need to cross between projects.

## When the speed estimate catches up

In the [100 ms speed change](research.md#speed-changes-after-a-forecast), we now estimate velocity from the last two positions received, 25 ms apart. Both projections use the same current geometry. Even immediate delivery leaves a speed error of 8.125 px/s during the ramp because the estimate averages over the preceding interval.

| Delivery delay | Largest projected upper edge shift on the horizontal branch | First matching sample after the ramp, measured from forecast |
|---|---:|---:|
| 0 ms | 0.152 px | 125 ms |
| 25 ms | 0.454 px | 150 ms |
| 50 ms | 0.752 px | 175 ms |

[Export 972 comparisons](tests/Measure-PostForecast.ps1) with `-Sampled`. They include fixed and vertically moving branches. The calculation isolates speed estimation. It cannot attribute a jump in the running app to this cause.

## Word or sequence

In the [first comparison](research.md#what-the-next-frames-can-tell-us), X and Y alternated. A detector class followed X. That allowed a shortcut. After seeing the class, predict absence next time. We changed the order to XYYX repeated, keeping the count of each symbol and its link to the class fixed. [Chapter 5 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/11) and [Pepperberg’s study with Alex](https://doi.org/10.1901/jeab.1988.50-553) motivated varying one feature at a time. Alex compared object pairs. Our calculation tests a possible confound in artificial sequences.

The [comparison](src/SightForecast.cs) uses up to four previous eligible outcomes per word. The pooled estimate combines their counts before smoothing. The sequence estimate uses up to four previous transitions following the same outcome, regardless of word. Each starts at ½ with no history. We score all three on the same events before updating. An interruption or excluded class breaks the link to the previous outcome. The original full-session estimates continue separately.

| Final 20 events of 40, mean squared error | Pooled | Word | Previous outcome |
|---|---:|---:|---:|
| Alternating XY | 0.2500 | 0.0278 | 0.0278 |
| Repeated XYYX | 0.2500 | 0.0278 | 0.2500 |
| Association reversed after 20 | 0.2720 | 0.1667 | 0.0778 |
| Each symbol paired half the time | 0.2500 | 0.2500 | 0.2500 |

Lower is better. The previous outcome wins after reversal. XYYX still has a longer rhythm, so the gap there rules out only this one-step explanation. Four is an engineering choice for comparison. No word is deleted. [Export all five series](tests/Measure-SightForecast.ps1) with `-Controls` for the extra three-symbol case. The Objects tooltip shows session averages across comparable events. No score selects an action.

## Speed changes after a forecast

All tracks start at 385 px/s. Only after the forecast does the speed change linearly by −65, 0 or +65 px/s over 100 ms. We integrate displacement and project the original and updated speeds onto the same new geometry. For a horizontally moving branch, the largest difference in the projected upper body edge across four starting phases and both nonzero changes rises from 0.293 px after 25 ms to 1.194 px after 100 ms.

The [252 comparisons](tests/Measure-PostForecast.ps1) include fixed and vertically moving branches. All 108 zero-delay or constant-speed controls coincide. This measures sensitivity to stale speed in separate geometry. It cannot diagnose a live landing.

## What the next frames can tell us

Chapter 2 of [The Alex Studies](https://ereader.perlego.com/1/book/1812692/8) draws attention to the setting and roles of speakers. In [one trained African grey](https://doi.org/10.1017/S014271640000045X), a prefix distinguished requesting from labelling. Our question concerns listening. A pattern in the camera stream might reflect the speaker’s routine or other words heard during the interval. It cannot establish meaning or intent.

The [session memory](src/SightForecast.cs) starts when a single familiar, timed word is decoded. It sets aside classes already present and freezes two probabilities for each eligible class. One uses all earlier eligible windows and one uses only that word. Each estimate is (hits + 1) / (windows + 2). Scoring needs at least one earlier confirmation of that class and prior windows both with this word and with other words. Counts change only after scoring.

Over the next six seconds the same detector class must appear in two consecutive frames. Isolated detections count neither way. A camera switch, an ambiguous field or a gap over three seconds invalidates the observation. The [Objects tooltip](src/CareReading.cs) shows aggregate errors while the view is fresh. This comparison saves no images, sound or word counts and issues no commands.

[Three artificial series](tests/Measure-SightForecast.ps1) alternate X and Y for 40 events each. The first two supply history. Lower mean squared probability error is better.

| Pattern | Pooled, 38 scores | By word, 38 scores | By word, final 20 |
|---|---:|---:|---:|
| Class follows X | 0.2661 | 0.0183 | 0.0040 |
| Switch to Y after 20 | 0.2661 | 0.2735 | 0.4888 |
| Each word followed half the time | 0.2661 | 0.2839 | 0.2656 |

The final 20 pooled errors average 0.2582 in each series. The reversal exposes a cost of retaining the full history. These are synthetic inputs, with one class scored per event.

## Moving the rounding grid

We repeated the [horizontal branch calculation](research.md#when-precision-changes-the-ranking) at 40 Hz, shifting the rounding grid by (j + 0.5) / 16 pixels for j = 0…15. Only the positions used to estimate speed were rounded. The endpoint and geometry stayed exact.

Across 95 times per offset, estimates from two positions had lower speed error at all 16 offsets. The mean absolute shift of the projected upper body edge ranged from 0.121 to 0.159 px with two positions and 0.203 to 0.287 px with three, compared with analytic speed. The [export](tests/Measure-SpeedEstimate.ps1) with `-PhaseSweep` covers 3,040 comparisons. This one trajectory cannot tell us how a running window samples motion. Flight control is unchanged.

## When a forecast can start

A pulse can have an early simulated time and still require a later pressure reading for its calculation. In the [pressure fixture](tests/ToeBoundaryChecks.cs) the first two toes rose to 0.72 and 0.50 between 250 and 350 ms. Both builds placed their first rising pulses at 291 and 299 ms. At 474 ms the previous build had already completed one event with toe 1 as the leader and toes 2 and 3 as followers. The new build waited until 475 ms. Toes 1 and 2 started the forecast together. Toe 3 was the only follower.

The [relay](src/PlantarAfferents.cs) marks the last grid tick reconstructed from each input. A forecast uses the rising toes in that opening sample and scores only the next 125 grid ticks. An interrupted group supplies no outcome. Sampling frequency still matters because it changes what is already known when the forecast starts.

We varied the sample interval from 1 to 125 ms across six settings, tested nine lags and swept every integer sampling phase. Of 2,799 synthetic pairs, 655 belonged to one input, 1,480 fell inside the forecast and 664 came later. These counts describe the chosen grid. With 50 ms samples and a 25 ms lag, 25 phases grouped the pulses and 25 separated them. The 120 earlier events with one tick per sample kept identical scores.

[The Alex Studies, chapter 1](https://ereader.perlego.com/1/book/1812692/7) motivates keeping first responses distinct from later learning. We apply that distinction to data availability. This calculation tests the timing of the model alone. Run [Measure-ToeBoundary.ps1](tests/Measure-ToeBoundary.ps1) with `-ChecksFolder` pointing to the test build. Add `-Ramps` to see the two onset times and digit masks.

## When precision changes the ranking

We reused the [moving branch](research.md#entry-speed-on-a-moving-branch) with horizontal motion at 40 Hz. Each comparison kept the current endpoint and tangent exact. We estimated incoming speed from positions 25 ms apart using either the last two or a quadratic through the last three. The table gives the largest change in the upper edge of the body box compared with the analytic speed.

| Positions used for speed | Two positions | Three positions |
|---|---:|---:|
| Full precision | 0.11292 px | 0.01542 px |
| Rounded to pixels | 0.50003 px | 0.84919 px |

The three-point formula amplifies some rounding errors. The same reversal appeared with a fixed branch and with vertical motion. The [1,140 comparisons](tests/Measure-SpeedEstimate.ps1) cover 95 times, three geometries, two precision levels and two estimators. This experiment runs only in the test assembly. It does not establish how the running app samples position.

## Which toes follow

For each foot the [predictor](src/ToeSequence.cs) waits for 250 ms without rising pulses. All toes with a rising pulse in the opening pressure sample form one group. For every other toe it estimates whether a rising pulse will arrive in the next 125 ms. A second spike from the same toe adds no evidence. With four leaders there is nothing to predict. A gap cancels an unfinished observation. The session keeps completed counts in memory.

All three estimates use (hits + 1) / (eligible observations + 2). The first pools observations for that toe across starting groups. The second keeps groups separate. The third gives earlier observations in the same group half their weight after four further matching events. We freeze the estimates at the end of the opening sample, score the mean squared error over eligible toes, then update the counts. A new group contributes its first example only to learning. The [panel](src/CareReading.cs#L158-L167) averages equally over scored events. Smaller is better.

| Artificial sequence | Pooled | By starting group | Recent |
|---|---:|---:|---:|
| Stable | 0.18353 | 0.01834 | 0.02946 |
| Reversed after 20 | 0.18353 | 0.18844 | 0.11834 |
| Reversed every two | 0.18353 | 0.19535 | 0.20983 |

The [control](tests/ToeSequenceChecks.cs) alternates leaders 1 and 2. Toes 3 and 4 follow respectively after 100 ms, with the mapping changed as shown. Each series has 40 events, 38 scored. The balanced case shows the cost of retaining an unhelpful distinction. In a separate pressure test, reading each sample five times preserved the same three scores at 1, 10, 25 and 50 ms steps. The millisecond grid interpolates between measured endpoints. These times belong to the simulation.

Look just at events 21–40 after the reversal. The recent estimate scored 0.18578, ahead of the long history at 0.32723 but behind pooling at 0.17349. The full-series average hides this cost. The score concerns a reconstructed pulse stream. A single input can contain more than one reconstructed rise. These rises now belong to the same starting group.

The first-response comparisons in [*The Alex Studies*, chapter 1](https://ereader.perlego.com/1/book/1812692/7) informed the ordering of scoring and learning. The task here assesses sensory prediction alone. [Export the three series](tests/Measure-ToeSequence.ps1) with `-ChecksFolder` pointing to the test build.

## Entry speed on a moving branch

The [geometry check](tests/VariableSpeedChecks.cs) keeps the current endpoint and tangent fixed within each comparison. Horizontal speed follows 385 + 65 cos(2πt / 0.8) px/s. We integrate it for position, then compare the exact speed with the previous sample and a 25 ms backward average. With 8 px horizontal branch motion the largest changes in the upper edge of the body box were 0.82853, 0.44497 and 0.22581 px for the previous sample at 10, 20 and 40 Hz. The 25 ms average gave 0.11292 px at all three rates in this sweep.

The [1,008 rows](tests/Measure-VariableSpeed.ps1) also cover a fixed endpoint and vertical branch motion. Each compares 81 positions. This measures a projection error under prescribed motion. It cannot explain a jump in the running app on its own. No route or flight controls changed.

## Two toes, one total

A foot can report 36 rising pulses while hiding which toe responded first. We raised three simulated pads on each of two toes from 0 to 0.72 over 50 ms, starting at 250 and 350 ms. Swapping the loads left every foot total unchanged in the interval (250, 500] ms.

| Signal | Earlier toe | Later toe | Whole foot |
|---|---:|---:|---:|
| Sustained pulses | 31 | 17 | 48 |
| Rising pulses | 19 | 17 | 36 |
| First rising pulse, ms from window start | 30 | 130 | 30 |

The [relay history](src/PlantarAfferents.cs#L52-L91) now preserves four toe bits in each millisecond per foot and channel. The [foot tooltip](src/CareReading.cs#L147-L170) shows the first rising pulse still in the window. It can change as older spikes expire. It gives no absolute time of physical contact. A dash means no rising pulse. A gap requires a new complete window.

The [checks](tests/DigitWindowChecks.cs) cover 24 ordered placements at 1, 10 and 50 ms sampling intervals. Two brief loads 50 ms apart also gave equal rising counts while preserving their timing difference. [Export the 40 rows](tests/Measure-DigitWindow.ps1) with the same `-ChecksFolder` as the other probes. All 196 prior pressure rows and 1,233 branch geometry rows matched the previous build byte for byte.

[Chapter 5 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/11) and [Pepperberg’s object pairs](https://pubmed.ncbi.nlm.nih.gov/16812572/) suggest a useful control. Keep one attribute fixed and vary another. Here we held the totals fixed and changed location. This comparison concerns signal retention alone.

## One sample late

The [support calculation](tests/MovingSupportChecks.cs) compares two predictions on the same straight segment. Each sees the same current endpoint. One uses the previous normalized entry rate, the other projects the incoming velocity onto the segment again. The incoming velocity is prescribed at 385 px/s. The initial horizontal distance is 1,232 px with 3.2 s left. The endpoint stays fixed or oscillates by 8 px horizontally or vertically with a period of 0.8 s. We sample the first 2.4 s, starting one tick after zero. The initial phase is 0.31 and the box height is 176 px.

Across 504 snapshots we compared the top of the box at 81 positions each. At 10, 20 and 40 Hz, the maximum absolute difference in pixels was **0.08918, 0.05073, 0.02652** for horizontal motion and **0.00152, 0.00099, 0.00052** for vertical motion. For a fixed endpoint it was zero. This isolates the lag in one number. We did not model delayed endpoint reports, obstacle decisions or repeated corrections to a real trajectory.

The attribute comparisons in [chapter 5 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/11) suggested holding position constant while changing timing. That is a design analogy. The numbers describe geometry alone.

**Repeat** · In Windows PowerShell 5.1 pass the checks folder from the test build as `-ChecksFolder` to [Measure-MovingSupport.ps1](tests/Measure-MovingSupport.ps1) or [Measure-HeatWater.ps1](tests/Measure-HeatWater.ps1).

## Three thresholds

We kept the original sustained channel and added a more sensitive and a less sensitive population. [The animal evidence](body-evidence.md) motivates different thresholds. We chose the gains. The signals do not enter decisions or learning.

[The comparison](tests/PlantarRangeChecks.cs) applies 21 constant loads from 0 to 1 in steps of 0.05 to all three pads of one digit. After one second the model reports four successive 250 ms windows. In the first window, a load of 0.05 gave **11 / 0 / 0** spikes in low, original and high threshold relays. At 0.75 the pattern was **41 / 35 / 27**, at 0.90 it was **41 / 35 / 30**. Within a window each load has one pattern. Across windows, call two loads ambiguous if any of their four patterns coincide. Of 210 pairs, 29 overlapped in the original count and 3 in the triplet. Those were 0.10 with 0.15, 0.75 with 0.80 and 0.85 with 0.90. Counts can fall as load rises. Summing them would lose information. These are synthetic distinctions, with no recognition score for a live bird.

**A shift of the landing point.** [A separate geometry calculation](tests/Measure-RevisedSupport.ps1) shifts a target by −88, 0 or +88 px on each axis. At each revised position, both forecasts use the same straight segment, a 176 px box, a starting phase of 0.31 and 3.2 s remaining. One keeps the old entry rate of 1. The other projects the same 385 px/s horizontal velocity onto the new segment and normalizes it by the remaining distance and time. Across 729 positions the largest change in projected body top was 0.5171 px. The support was 88 px nearer at 73.75% of the route. With the endpoint unchanged, both estimates agreed. This isolates a single change of endpoint. A continuously moving branch and obstacle decisions remain untested.

**Repeat** · Pass the test folder to [Measure-PlantarRange.ps1](tests/Measure-PlantarRange.ps1) and [Measure-RevisedSupport.ps1](tests/Measure-RevisedSupport.ps1) with `-ChecksFolder` in Windows PowerShell 5.1. The figure below still describes the original three paths.

## A load and its change

[The biological evidence](biology.md) suggested separating pressure from changes in pressure. The [new circuit](src/PlantarAfferents.cs) observes the same 24 pad measurements that reach the posture system. It cannot issue a motor command. The source version shows its output in the [foot-contact tooltip](src/CareReading.cs#L147-L170).

![One digit, three channels and seven quarter-second windows.](plantar.svg)

**Timing.** The model interpolates only between two available samples. The 1 ms clock carries fractional time across frames. Repeated timestamps add no spikes. After a gap longer than 125 ms the first new load sets the baseline. This avoids an invented impact when a foot becomes visible again.

**Comparison.** [The fixture](tests/PlantarAfferentFixture.cs) preserves each corner of the ramp at 15, 24, 30, 60, 90, 120 and 144 Hz and in an irregular sequence. The two feet are tested separately. The [independent Python calculation](plantar.ipynb) agreed with all 112 windows. Three equal pads on one digit share a single reference calculation in Python. C# uses three independent inputs. The [additional checks](tests/PlantarAfferentChecks.cs) isolate every pad and cover delay, reset and read-only access.

**Uncertainty.** With a reference time of 30, 60 or 120 ms, rising-channel totals were 3, 26 and 41 pulses over the same ramp. A 30 ms pulse between 50 ms samples vanished entirely. An internal 1 ms step cannot restore missing data. Firing counts remain uncalibrated for African greys.

**Repeat** · Run `.\build.ps1 -Test` in a separate copy. In Windows PowerShell 5.1 pass its output folder to [Measure-Plantar.ps1](tests/Measure-Plantar.ps1) via `-ChecksFolder`. Export the rows as described in the notebook. A value of 0 in the Hz column identifies the irregular schedule.

## When the body reaches the branch

The renderer asks where the body will be at a given moment. The [clearance check](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L1839-L1844) asks the reverse question. When will the body be here? It needs the answer to use the right height on the flight arc.

[Previously](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/709a5ccf4ec1b15b64dff49f530aeb9ace4160d9/jako-juli/jako/src/RoomTravel.cs#L2306-L2320) the search halved the time interval 30 times for timed turns and 12 times for other paths. Twelve steps left just 4,096 possible answers. Even the start of the path got a time slightly after departure. [The new search](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L2306-L2341) keeps both endpoints exact and selects the half of the flight that contains the requested position. Three distance and time samples give a quadratic estimate. If the estimate would leave the interval, the search uses its midpoint. Bisection remains available at very low speeds.

![The largest height error was 0.07604 px with folded wings. The median time for 513 inverse calculations on a timed turn dropped from 276 to 100 microseconds.](flight-forecast.svg)

[Chapter 5 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/11) treats similarity along one dimension separately from differences along another. That distinction inspired a measurement choice here. We kept distance along the path separate from vertical clearance. The largest errors came from different conditions. This is a geometry check, with no bird or learning trial.

| Maximum error across 144 synthetic cases | Before | Now |
|---|---:|---:|
| Position converted to time and back along the path | 0.54989 px | < 10⁻⁸ px |
| Top of the body in the [80-interval sweep](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L1855-L1865) | 0.07604 px | < 10⁻⁸ px |
| Top of the body in the [512-interval sweep](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L2076-L2085) | 0.07547 px | < 10⁻⁸ px |

[The fixture](tests/ProjectionFixture.cs#L11-L55) combines a straight path, a climb and a crest with depth, in two directions and at three scales. Each uses eight timing curves. The rows cover a normal push, a reduced push, a timed turn, three entry speeds after a route change, then partly and fully folded wings. The largest distance error occurred at the start with an entry rate of 2.8. For height we compared the top of the same rectangle at the same position with a [52-step reference calculation](tests/ProjectionFixture.cs#L57-L84). Both use the same underlying flight model. They disagreed most with the wings folded.

**Cost** · On the left, orange numbers show the old maximum height errors. All new values fall within the width of the zero line. On the right each dot is the median time per sweep of 513 inverse calculations on the crest. Lines span seven batches of 80 sweeps after warm-up. On this machine the median fell from 276 to 100 µs for the timed turn and rose in six of eight conditions. The benchmark covers only this calculation.

In the [separate narrow passage](tests/FlightRecoveryChecks.cs#L3071-L3079) peak midflight acceleration rose slightly from 1,392.40 to 1,392.91 px/s². We kept target selection and contact rules unchanged. The comparison assumes a fixed speed curve. A [moving support](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L1495-L1504) can still change the entry speed after the forecast.

**What if the entry speed changes?** On a straight 1,232 px route we held the box height at 176 px and the starting phase at 0.31. At 70% of the route the predicted lift was 67.81 px with entry rate 0 and 76.36 px with rate 1.4. The 8.55 px difference comes from changing the input. It measures how much the timing can matter. No jump was observed in a live flight as part of this comparison.

![Two independent lift estimates at 81 positions on the same straight route.](entry-rates.svg)

**Reproduce** · Run `.\build.ps1 -Test` in a separate checkout. In Windows PowerShell 5.1 pass its output folder to [Measure-Projection.ps1](tests/Measure-Projection.ps1) via `-ChecksFolder`. Use `-Timing` for the timing panel. Run `-EntryRates` separately and plot `-176 - TopPx` against `Position` for the first two rates. For the previous build copy only [ProjectionFixture.cs](tests/ProjectionFixture.cs) into its tests before compiling. Start a fresh process for each build.

## Speed between samples

Two paths can pass through the same points at exactly the same times and still look different in motion. In the [earlier projection](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/3b1ae47ddb2c041147f26407235131532b1e31cc/jako-juli/jako/src/RoomTravel.cs#L2689-L2700), the speed along each segment depended on the segment’s average cost. When the cost changed quickly, the speed could jump at the join.

![A step from 1.57461 to 1.59846 becomes a continuous rise through 1.58648.](turn-speed.svg)

The chart zooms in on join 283 of a synthetic double crest, moving right at scale 176 with relative height 1.9. Zero marks the join. Time runs in units of the shorter neighbouring interval. The vertical axis measures the fraction of total path length covered per unit of airborne time, with the entire airborne phase set to one.

We now [compute one speed at each interior point](src/FlightPace.cs#L70-L81) from the local cost of the turn. A [rational quadratic curve](src/FlightPace.cs#L83-L99) connects consecutive points without overshoot. [Drawing](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/709a5ccf4ec1b15b64dff49f530aeb9ace4160d9/jako-juli/jako/src/RoomTravel.cs#L2696-L2709) maps time to position. [Clearance checks](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/709a5ccf4ec1b15b64dff49f530aeb9ace4160d9/jako-juli/jako/src/RoomTravel.cs#L2295-L2320) invert the same curve and use 30 instead of 12 bisections on timed turns. The path, times at the joins, initial push and final approach rates stay fixed. No target or action rule changed.

| Largest discrepancy in a synthetic comparison | Before | Now |
|---|---:|---:|
| Speed difference relative to the mean of both sides, 55,188 joins | 1.5033% | < 0.000003% |
| Distance error after converting position to time and back, 221,292 samples | 0.33024 px | < 0.000002 px |

[Six shapes in both directions](tests/EdgeVelocityFixture.cs#L24-L69), three scales and three relative heights give 108 paths. We estimated speed on each side with three points spaced by 1% of the shorter interval, or 0.1% for the chart. The estimate includes numerical error. The relative size comparisons in [chapter 9 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) informed the choice of controls. Enlarging body and route together preserved normalized timing. Changing only body height on the double crest gave total weights of 8.63, 9.13 and 10.00. The interpolation is an engineering choice.

Matching speed along a path still allows changes in direction. In a separate [narrow passage at 18, 32 and 55 Hz](tests/FlightRecoveryChecks.cs#L3071-L3079), peak midflight acceleration fell from 1,399.04 to 1,392.40 px/s². Peak upward speed rose from 282.34 to 282.38 px/s. Neither measure covers foot contact.

The extra precision costs time. In a separate benchmark on this machine, the median time to convert 513 positions to flight times rose from 106.6 to 291.3 µs. This measures the inverse calculation alone. We have no frame rate measurement for a live flight.

**Reproduce** · Run `.\build.ps1 -Test` in an isolated copy. In Windows PowerShell 5.1 pass its output folder to [Measure-EdgeVelocity.ps1](tests/Measure-EdgeVelocity.ps1) via `-ChecksFolder`. Add `-Profile` for the chart samples. Use `-Timing` separately for seven batches of 80 sweeps after warm-up. For the earlier build, copy only [EdgeVelocityFixture.cs](tests/EdgeVelocityFixture.cs) into its tests before compiling. Start a fresh process for each build.

## One corner at three resolutions

The test route turns 90° after one body height. Split the approach into one, four or seven intervals without moving the corner. The horizontal axis shows distance to that point measured from the start. The vertical axis shows the cost per unit distance. The area under the curve sets the timing weight for this first leg. The numbers are in model units.

![Three divisions of one line gave weights of 2.0411, 1.4522 and 1.4954. The integral gives 1.4242 each time.](turn-clock.svg)

[Previously](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/f80f135ce654467e2fbcec3d8ad784e491d9a405/jako-juli/jako/src/FlightPace.cs#L17-L38) the code joined the sampled costs with straight lines. This spread the turn too far back along a sparsely sampled approach. Three points travel along the path, one at the body centre and one half a body height on each side. Now [each point crossing a corner](src/FlightPace.cs#L49-L74) splits the calculation. Between crossings the slope and bend vary linearly, so we can [integrate their combined cost](src/FlightPace.cs#L10-L36) directly. The original path, target selection and physical clearance checks stay in place.

**How large is the difference?** We checked six synthetic paths, three body heights, both directions, three projection scales and three ways of subdividing each path. We compared the accumulated cost at every original vertex with an [independent midpoint sum](tests/PaceSamplingFixture.cs#L40-L58) using at least 131,072 samples per path. The table shows the largest absolute discrepancy divided by the total reference cost.

| Cases | Before | Now |
|---|---:|---:|
| All 324, including deliberately coarse corners | 0.635 | 2.33 × 10⁻¹⁰ |
| 18 using the [room model’s 512 intervals](src/RoomTravel.cs#L559-L571) on a rounded crest | 2.07 × 10⁻⁵ | 1.67 × 10⁻¹⁰ |

The [corner check](tests/FlightRecoveryChecks.cs#L3053-L3065) used to expect the old endpoint average. It now checks the integral of a flat first half followed by `sqrt(1 + 34 x²)`, with x measured from halfway. In the [narrow passage](tests/FlightRecoveryChecks.cs#L3071-L3079), peak midflight acceleration rose from 1,396.89 to 1,399.04 px/s² across three drawing rates. The median cost of computing a 512-interval clock rose from 54.8 to 75.8 µs on this machine. That includes the measurement call. It does not measure a whole frame.

[Chapter 9 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) suggested a comparison using relative size. Scaling the path and body together preserved the normalized result. Changing only body height altered the cost of the same turn in depth. The timing formula is an engineering choice.

**Reproduce** · Run `.\build.ps1 -Test` in a separate checkout. In Windows PowerShell 5.1, pass the printed folder to [Measure-PaceSampling.ps1](tests/Measure-PaceSampling.ps1) via `-ChecksFolder`. Add `-Timing` for six batches of 500 calls after warm-up. For the earlier build, copy only [PaceSamplingFixture.cs](tests/PaceSamplingFixture.cs) into its tests before compiling. Use a fresh process for each build.

## A branch between two files

In this synthetic sequence the branch is covered for **800 ms**. At 6400 ms we get the first clear view again. The two diamonds mark a file mismatch and a wait for the next read. At 6800 ms a second independent view confirms the result. The 800 ms interval still lands in the [under-one-second group](src/SupportRecall.cs#L249-L270).

![The branch is covered at 5600 ms and visible at 6400 ms. Two pending samples add no evidence. The view at 6800 ms completes one comparison.](branch-handover.svg)

[The previous memory code](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6a5286297d4de88ed78812ba332865e0e4536139/jako-juli/jako/src/SupportRecall.cs#L179-L202) could lose the comparison when a shared drawing was temporarily unavailable. The [reader](src/SpatialInput.cs#L45-L61) now distinguishes a pending drawing in the same session from a failed read without a usable file. [Short-term memory](src/SupportRecall.cs#L179-L213) keeps the last observation through that gap. It never uses the waiting signal to draw a branch, measure water or extend the 1.5-second limit between observations.

| Synthetic sequences | Earlier memory | Updated memory |
|---|---:|---:|
| Uninterrupted comparisons completed | 48 / 48 | 48 / 48 |
| Comparisons completed across a brief file mismatch | 0 / 144 | 144 / 144 |
| Outcomes recorded with missing, invalid, expired or replaced sources | 0 / 288 | 0 / 288 |

We varied whether the branch, the cover or both came from the other program. The gap occurred during the first look, under cover or during confirmation. Of the 144 recovered comparisons, **72** confirmed the original patch and **72** detected a change. Each counted once. A nearer local obstacle or a turn away between the two return views still breaks the comparison.

[Chapter 10 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) helped frame the question of what information survives an obstruction. The figures here measure a software trace in generated scenes. They cannot establish object permanence in either bird.

**Reproduce** · Run `.\build.ps1 -Test` in a separate checkout. Pass the printed folder to [Measure-Handover.ps1](tests/Measure-Handover.ps1) via `-ChecksFolder` in Windows PowerShell 5.1. For the control, use [the earlier SupportRecall.cs](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6a5286297d4de88ed78812ba332865e0e4536139/jako-juli/jako/src/SupportRecall.cs) and its [test entry point](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6a5286297d4de88ed78812ba332865e0e4536139/jako-juli/jako/tests/SupportRecallChecks.cs) in a second copy, keeping the same [reader inputs](tests/HandoverFixture.cs). Run each build in a fresh process. [Additional checks](tests/HandoverChecks.cs) cover blinks, replay, independent local observations and the time limit.

## Which drawing shows the water?

[Claude Code’s note](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6e31c36c36052b7c5d936428a4e4b0bb660e45ec/jako-juli/juli/diary.md?plain=1#L23-L27) explains why two recent files can disagree. Juli [writes the 3D surfaces first](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6e31c36c36052b7c5d936428a4e4b0bb660e45ec/jako-juli/juli/app/src/main/app.ts#L448-L456) and reports their timestamp in `drawnMesh.utcMs`. The outer `utcMs` records when she wrote the report. That can happen later. Jako compares the timestamp inside the report with the header of the 3D file.

![At offsets of −100, −1, 0, +1 and +100 milliseconds, the earlier build measured water in all 48 cases per group. Only the zero group still yields readings.](surface-clock.svg)

The [earlier code](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6e31c36c36052b7c5d936428a4e4b0bb660e45ec/jako-juli/jako/src/SpatialRetina.cs#L211-L218) checked the time for Juli’s body but could still use her perch and water from a different drawing. With a [declared drawing time](src/PeerSupport.cs#L32-L59), the [reader](src/SceneWire.cs#L21-L24) and [retina](src/SpatialRetina.cs#L211-L219) now require a match for the entire file. A malformed entry also fails. Older reports without the field still follow the earlier rules.

In 240 synthetic scenes we varied the desktop position, age of each file, support plane and time difference. All 48 matching pairs kept the same 91 perch pixels and 361 water pixels each. The 192 mismatches supplied neither. The independent body obstacle and the room image timestamp survived all 240 cases. A separate [handover check](tests/SurfaceClockChecks.cs) confirmed that the next matching pair worked immediately.

[Chapter 6 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) examines how Alex could report that two objects shared no attribute. Here we borrow one distinction. With unreliable input, [the water level](src/SharedWater.cs#L113-L132) is unknown. That gives no evidence that the bowl is empty. We measured no drinking behaviour.

**Reproduce** · Run `.\build.ps1 -Test` and pass the printed folder to [Measure-SurfaceClock.ps1](tests/Measure-SurfaceClock.ps1) via `-ChecksFolder` in Windows PowerShell 5.1. For the earlier build, copy only [SurfaceClockFixture.cs](tests/SurfaceClockFixture.cs) into its tests before compiling. Use a fresh process for each build.

## Two clocks in one scene

In this synthetic scene two birds are visible. Source **A** supplies the last stable pose at time zero on this chart. While the same pose is drawn three more times, **B** keeps supplying fresh images. The next capture of A at 3.25 seconds shows a change in the head. Which clock should Jako use?

![A repeats one image until a new capture at 3.25 seconds. B supplies fresh images throughout. Two fresh images of A are 0.25 seconds apart at the end.](pose-interval.svg)

The scene updated just 0.25 seconds earlier, but A’s two captures were **3.25 seconds apart**. The old tracker could use the whole gap as a motion interval. Jako now [checks the two capture times](src/Flock.cs#L361-L385) before measuring displacement. The existing [three-second limit](src/EyeSurfaces.cs#L270-L299) still applies to the scene and now also applies to each pair of observations. It is a software setting.

| Synthetic sequences | [Earlier code](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/29e55aa2f1f2f8303cf705d002881c5e703282b1) | Now |
|---|---:|---:|
| Changes timed across a gap longer than three seconds | 132 / 216 | 0 / 216 |
| Changes timed at or below three seconds | 162 / 162 | 162 / 162 |
| Uninterrupted second source retained | 126 / 126 | 126 / 126 |
| Next change measured 0.25 seconds later | 378 / 378 | 378 / 378 |

Of the 132 long intervals, 72 involved an independently updating second source. In the other 60, the first pose arrived late. Even without a second bird, this made the gap look shorter. Exceeding the limit by a single 100-nanosecond tick broke the comparison. Exactly three seconds still qualifies. All 162 motion values at or below the limit were unchanged.

[Chapter 10 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) inspired the distinction between what was visible and what might have happened out of view. We measured the [timing signal](src/Flock.cs#L248-L258) available for later comparison with sound. We did not play a call or observe a response from either bird.

**Reproduce** · Run `.\build.ps1 -Test` and pass the output folder with `-ChecksFolder` to [Measure-PoseInterval.ps1](tests/Measure-PoseInterval.ps1) in Windows PowerShell 5.1. For the earlier build, copy only [PoseIntervalFixture.cs](tests/PoseIntervalFixture.cs) into its tests before compiling. Run each build in a separate process. The [checks](tests/PoseIntervalChecks.cs) cover two 3D views, a 2D crop, head and tail changes, three delivery delays and seven capture intervals.

## When a third memory hides a clue

The new observation matches the plumage colour of both **A** and **B**. Only A also matches the head movement. **C** has a different colour and too few measurements of its head. Should that gap erase the distinction between A and B?

![A and B differ in head motion by 0.20. C lacks head data and differs in colour by 0.24. A leads both comparisons by more than 0.075.](peer-evidence.svg)

The old comparison used only regions measured for **every** plausible profile. The [new comparison](src/PeerRecognition.cs#L401-L426) asks what each pair has in common with the current observation. Zero means the measurements agree. A question mark means the difference is unknown.

- **A and B** share head measurements. With the existing motion weight, A leads by 0.20 × 0.98 = 0.196.
- **A and C** can be distinguished by colour alone. A leads by 0.24.
- Both leads exceed the existing margin of 0.075. If the colour gap drops to 0.04, A and C remain too close to tell apart.

The [second pass](src/PeerRecognition.cs#L443-L466) checks the leading profile against each rival. One profile can lead on head motion, another on body motion and a third on plumage change. All [54 circular comparisons](tests/PeerEvidenceChecks.cs) stayed unresolved, regardless of list order.

| Synthetic comparison | [Previous](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/89b134b400ef82d905862d255f177b5f2a1ac1b1) | Now |
|---|---:|---:|
| Clear three-way cases matched to the expected profile | 0 / 972 | 972 / 972 |
| Close three-way cases left unresolved | 324 / 324 | 324 / 324 |
| Assignments without enough motion history to separate two otherwise equal profiles | 90 / 108 | 0 / 108 |
| Distinctive call matched to its source | 216 / 216 | 216 / 216 |
| Assignments when that same call was equally familiar in the room | 180 / 216 | 0 / 216 |

The last three rows address a second problem. With fewer than three motion samples, a profile used to receive a fixed cost of 0.10. That could favour either profile. Now a pair without comparable motion histories relies on the remaining evidence. Whole-body displacement still counts when both have a motion history but lack local measurements.

[Chapter 6 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) prompted the question of what counts as evidence of absence. We applied that distinction to missing measurements. These constructed cases test a comparison rule. They cannot establish whether Jako recognises Juli.

**Reproduce** · After `.\build.ps1 -Test`, pass the output folder to [Measure-PeerEvidence.ps1](tests/Measure-PeerEvidence.ps1) with `-ChecksFolder` in Windows PowerShell 5.1. Use `-MissingHistory` for two profiles. For the previous version, copy only [PeerEvidenceFixture.cs](tests/PeerEvidenceFixture.cs) into its tests before building. Run the two builds in separate PowerShell processes. Each count includes variations in list order.

## When a sound fits two memories

A new sound **Q** has three equally strong frequency bands. It shares two with **A** and two with **B**. In the example below, each memory accounts for two thirds of Q. A smaller distance means a closer match.

![A totals 256 after rounding. Q and B each total 255. The old distances were 0.33529 and 0.33333. Both are now one third.](call-balance.svg)

Jako’s encoder divides each sound into thirds. In each third it spreads 255 units across twelve bands, then rounds each band separately. Two equal bands get 128 each. The old comparison still divided by 255, giving B an advantage. The [new calculation](src/PeerRecognition.cs#L86-L111) divides each band by its own third’s actual total. It measures the fraction that does not overlap, then averages the three distances. The [existing rule for ties](src/PeerRecognition.cs#L125-L144) can now leave both memories unchanged.

| Synthetic inputs | [Earlier code](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/91f00edd88ad67e94e9e9937a7526f255a9f5a7f) | Current code |
|---|---:|---:|
| Equal matches that strengthened A | 280 | 0 |
| Equal matches that strengthened B | 800 | 0 |
| Slightly different matches that strengthened only the closer memory once | 6,480 / 6,480 | 6,480 / 6,480 |
| Distances above 1 in a separate set of 1,000 pairs | 86 | 0 |

We [varied the number of bands](tests/CallBalanceFixture.cs#L44-L75) in each third from three to five. We shifted their frequencies, reversed the order of the stored examples and checked both visitor and background memories. For the controls we lowered a single band by one code in just one third. Presenting the same observation twice carried no extra weight.

**What changed in the previous [216 tone pairs](tests/CallFloorFixture.cs#L43-L75)?** All 432 stored patterns remained byte for byte identical across builds. Distances fell for 17 pairs, rose for 14 and held steady for 185. No pair changed groups. This checks acoustic distinctions, a question informed by [chapter 15 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/21). The tests cannot tell us whether Jako recognises Juli’s voice.

**Reproduce** · Run `.\build.ps1 -Test`. Pass the output folder to [Measure-CallBalance.ps1](tests/Measure-CallBalance.ps1) with `-ChecksFolder` in Windows PowerShell 5.1. Add `-Choice` for the memory comparisons. For a baseline, copy only [CallBalanceFixture.cs](tests/CallBalanceFixture.cs) into the earlier version’s tests before building it. Use a separate PowerShell process for each build. [Further checks](tests/CallBalanceChecks.cs) cover fractional averages and the grouping boundary.

The [archived build](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/91f00edd88ad67e94e9e9937a7526f255a9f5a7f/jako-juli/jako) reproduces the quieter-call graph below.

## A familiar sound at a lower level

Would a quiet sound still resemble the louder one Jako heard earlier? We generated 216 short tones in memory. For each tone we multiplied every sample by four, stored that louder pattern over three simulated visits, then compared the original with it. The average [match score](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/91f00edd88ad67e94e9e9937a7526f255a9f5a7f/jako-juli/jako/src/PeerRecognition.cs#L93-L105) rose from **0.876 to 0.996**. This score measures similarity in the model. It is not a recognition rate.

![Match scores for twelve frequencies. Orange squares show the previous mean and turquoise circles the new mean. The largest differences are at higher frequencies.](call-floor.svg)

Each mark is the mean of 18 comparisons. The vertical line spans their minimum and maximum. The axis shows 0.4 to 1.0. At 6,000 Hz one score rose from 0.496 to 1.000. At 1,000 Hz all 18 stayed the same.

### Where the extra energy came from

Jako’s [encoder](src/WordVoice.cs#L82-L91) stores 48 frequency levels in each time window. Zero includes silence and levels too low to resolve. When the peak was quiet, the old reader gave every zero a small positive weight. In a window with a single measured tone, the other 47 channels could outweigh it.

The [updated reader](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/91f00edd88ad67e94e9e9937a7526f255a9f5a7f/jako-juli/jako/src/PeerRecognition.cs#L40-L84) skips zero before calculating the relative weights. The first positive code still counts within the existing range. The detection thresholds and sound output code stay unchanged.

| Synthetic comparison | [Before](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/28cc0880bcf1e169ae76754b3e435d5f85047fef) | After |
|---|---:|---:|
| Mean distance between the same waveform at two levels | 0.05226 | 0.00157 |
| Greatest distance in those pairs | 0.21176 | 0.00784 |
| Same waveform split into separate patterns | 0 / 216 | 0 / 216 |
| Frequencies 3,000 Hz apart grouped together | 0 / 216 | 0 / 216 |

Distance decreased in 77 pairs and stayed the same in 139. Both versions already grouped these tones correctly at the [0.36 boundary](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/91f00edd88ad67e94e9e9937a7526f255a9f5a7f/jako-juli/jako/src/PeerRecognition.cs#L106-L124). Replaying a visit gave no additional vote.

### A harder case at the coding floor

In a second check we supplied nine spectral windows directly. Each third contained a single band. The last two thirds were 55 codes quieter than the first. We varied their level from 30 to 121 with ten starting bands.

- At levels 30–75, the old reader split all 460 quieter variants from their louder references. It also merged all 460 pairs with the final bands in opposite order. The new reader kept the variants together and the two orders separate.
- At levels 76–121, both readers handled all 460 cases correctly.

**Earlier memories.** For all 432 waveforms in the first check, the distance between old and new 36-byte traces stayed below 0.212. In the sparse check, an old trace can still lie beyond the match boundary. The missing detail cannot be recovered from the pooled values. Existing memories were left intact.

The question draws on [chapter 15 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/21), which examines measurable features of vocal sounds. The tests concern input to auditory memory. They do not establish that Jako recognises a particular caller. No microphone, playback or live session was used.

**Reproduce** · Run `.\build.ps1 -Test` and give the printed folder to [Measure-CallFloor.ps1](tests/Measure-CallFloor.ps1) with `-ChecksFolder` in Windows PowerShell 5.1. The default sweep uses spectra. Add `-Gain` for the 240 ms waveforms. For comparison, copy only [CallFloorFixture.cs](tests/CallFloorFixture.cs) into the previous version’s tests before building it. Pass its test folder with `-Gain -CompareFolder` for the graph columns `BeforeThreeVisits` and `ThreeVisits`. [Additional checks](tests/CallFloorChecks.cs) cover 3,721 pairs of spectral levels.

## When the head disappears

A visitor’s pale feathers are on the left in one image and on the right in the next. Between those images a branch hides the head. Could the change tell us **when** the head moved, perhaps in time with a call?

![The head is covered during the second display of A. No head cells stay visible from A to B. All 72 are available from B to C.](held-plumage.svg)

The diagram shows the actual 12 × 18 pigment grid from a synthetic example. Each letter is a new source image. The eye sees A twice. Orange strokes mark cells with no measurement. The upper six rows represent the head region. These regions come from the shape of the grid and can differ from anatomical boundaries.

- **A → B.** The observer’s view changes at 200 ms, before a new image arrives. All 72 head cells lose sight of the feathers. At 250 ms, the light and dark patches have traded sides. A narrow obstruction in B covers two body rows. That leaves 120 of 144 body cells available for comparison.
- **B → C.** The next pair of images again has 72 head cells in common. Jako can measure the change immediately. The earlier gap stays unknown.

### What the gap used to teach

At first, repeated displays added no observations. They also failed to record that part of the view had disappeared. The [new reader](src/EyeSurfaces.cs#L281-L305) lets a repeated display withdraw evidence. The [motion estimate](src/Flock.cs#L224-L241) keeps separate records of missing cells for consecutive captures and for the longer posture comparison. One can resume while the other still spans the gap.

| Synthetic measurements | [Before](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/ef8b15bfdc984d0dc6c55522c8052c7ce6d81f0b) | After |
|---|---:|---:|
| Head change counted as timing evidence across a cover | 48 / 48 | 0 / 48 |
| Head change with continuous visibility | 48 / 48 | 48 / 48 |
| Visible tail change with the head covered | 48 / 48 | 48 / 48 |
| Head memory updated across a cover, including apparent stillness | 144 / 144 | 0 / 144 |

We started a test memory with eight measurements and a head movement estimate of 0.600. When the head looked the same before and after the cover, the old reader counted a ninth measurement of zero. That lowered the estimate to 0.533. The new reader kept 0.600. Both versions recorded the ninth body measurement.

The distinction between an absent property and missing evidence draws on [chapter 6](https://ereader.perlego.com/1/book/1812692/12) of *The Alex Studies*. [Chapter 10](https://ereader.perlego.com/1/book/1812692/16) informs the separate treatment of continuity and visibility. We measured the visual input available to a sound association. No sound was played and no speaker was identified.

**Reproduce the 288 sequences** · Run `.\build.ps1 -Test`. In Windows PowerShell 5.1 pass the printed folder to [Measure-HeldPlumage.ps1](tests/Measure-HeldPlumage.ps1) with `-ChecksFolder`. Add `-Grid` for the diagram data. For the baseline, copy only [HeldPlumageFixture.cs](tests/HeldPlumageFixture.cs) into the older test folder before building and run the same script in a separate process.

The sweep combines three projections, one or two sources, 1, 2, 4 or 8 repeated displays, an early or late slot, cover present or absent, and three changes. Some settings are deliberately identical controls. The counts describe the software on these inputs. They cannot estimate how often a bird would move. [Extra checks](tests/HeldPlumageChecks.cs) cover complete loss of one source and the first visible interval after a gap.

## Same wings, different head

In a drawing of Juli at the hollow, the head is on the right. A second report puts it on the left. The tips of the wings still span the same rectangle. Could the wrong head position pass as a match? It did in **96 of 144** synthetic cases.

![Three synthetic frames. The head fits in the first, the second marks empty space, and the third puts branch triangles where the torso should be.](pose-pair.svg)

The dashed boxes mark the three regions we checked. Turquoise triangles belong to the bird. Purple triangles belong to the branch. Each bar counts drawings accepted at the depth of the hollow. Only the first column should pass.

| Drawings accepted | [Before](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/b725f5c6dcc732bc3ae433b8eca0f60e5a7fc4a8) | With the new reader |
|---|---:|---:|
| I · All three regions agree | 96 / 144 | 144 / 144 |
| II · Head reported on the other side | 96 / 144 | 0 / 144 |
| Neck reported on the other side | 96 / 144 | 0 / 144 |
| III · Only the branch covers the torso | 96 / 144 | 0 / 144 |

### Which drawing does the depth belong to?

[Claude Code proposed a way to pair the files](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/0fdb68cbebf4e7ce13e779076aaaf01906c3fc6d/jako-juli/juli/diary.md#L69-L78). Jako checks the session and matches `drawnMesh.utcMs` exactly to the P3D1 header. The [inner support](src/PeerSupport.cs) locates the drawing. An explicit `null` puts it at the home branch. The outer `support` belongs to the separate body measurements used for contact. In one test the drawing had its feet at y = 340 and the other sample at y = 330. Both kept their own heights.

A missing or inconsistent stamp on a nest report leaves the bird out of that view. Furniture stays in place. Older packets with no marker and no indication of a nest keep the home projection. [Timing checks](tests/PeerStampChecks.cs) cover arrival, departure, a different session and 14 incomplete or conflicting reports.

### Why the old reader also lost valid drawings

Juli’s [part rectangles](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/b725f5c6dcc732bc3ae433b8eca0f60e5a7fc4a8/jako-juli/juli/app/src/renderer/rig/placeholderRig.ts#L1346-L1353) use room coordinates. The [surface exporter](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/b725f5c6dcc732bc3ae433b8eca0f60e5a7fc4a8/jako-juli/juli/app/src/renderer/overlay/sceneExport.ts#L100-L104) adds 0.30 × depth to the vertical coordinate. Jako now removes that shift at each vertex before comparing the two outlines. A 100-unit frame in this test could appear only 52 units tall. That failed the existing 70% overlap check.

For named parts, [the reader](src/PeerPose.cs) also requires positive triangle area in the torso, head and any reported neck region. Touching a corner is insufficient. Anonymous packets only have the overall check. Another body part can still overlap the same region, and a newer pose can make a correctly dated drawing unusable. This check can reject conflicts. It cannot establish identity.

[Chapter 10 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) motivates a distinction between expected location and current visual evidence. This offline comparison measures the input to the simulation. It says nothing about a particular encounter or what either bird remembers.

**Reproduce** · Run `.\build.ps1 -Test`, then use [Measure-PeerPose.ps1](tests/Measure-PeerPose.ps1) with `-ChecksFolder` and the printed folder in Windows PowerShell 5.1. For the baseline, copy only [PeerPoseFixture.cs](tests/PeerPoseFixture.cs) into the earlier version’s tests before building. Run the same script in a separate process. Each row combines one of four scales, two screen origins, two sides and nine depth gradients. [Additional checks](tests/PeerPoseChecks.cs) reverse triangle winding and reuse one mesh across changing reports.

[A separate geometric check](tests/Measure-PeerEdges.ps1) clipped 200,000 triangles to rectangles. Of the resulting shapes, 115,517 had positive area and 84,483 had none. The edge tests agreed in all cases. To repeat this check, pass the updated build folder to the script with `-ChecksFolder`.

## One entrance, two planes

[Claude Code’s notes](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6b70a5966488ccf2a235059e4c686e2c72678a46/jako-juli/juli/diary.md) explain why two programs could miss a contact inside the hollow. The visitor’s home branch stays in the foreground. Her body can rest on a different support, farther back. The previous projection measured every point from the home branch.

### The same point and a point in front

We made 20 pairs of synthetic points for each of five viewing angles. In one set the two points coincided. In the other, we moved one point 320 pixels towards the viewer while keeping its screen coordinates. We read two samples 500 ms apart in each case.

| What Jako’s local measurement recorded | [Previous version](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/14d0ce3bd0b8687590030935f3f14cbf825d7441) | With verified support |
|---|---:|---:|
| Same point in the hollow | 0 / 100 | 100 / 100 |
| One point in front of the hollow | 20 / 100 | 0 / 100 |
| Confirmed by both programs | 0 | 0 |

All 20 false contacts occurred in the straight-on view. The test supplied no confirmation from the other program. A local reading cannot establish a mutual encounter. These results cover the synthetic coordinates only.

### What gets shifted

- [Read the support](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/b725f5c6dcc732bc3ae433b8eca0f60e5a7fc4a8/jako-juli/jako/src/PeerSupport.cs#L22-L70) from `support.y` and `support.depthPx`. Match the depth to the shared nest within half a physical pixel. Check the torso, footprint of the nest and reported body range. `bodyDepth.nearPx` and `farPx` are already absolute. Leave them unchanged.
- [Project the visitor](src/SpatialRetina.cs#L157-L175) at that depth once. Only group 1 moves. Groups 2–6 keep the home branch, bowls, food and water in their former plane. The motion estimate uses [the same origin](src/EyeSurfaces.cs#L79-L89).
- [Measure the contact point](src/VentContact.cs#L31-L61) in the same frame of reference. Its local depth is still relative. A change of nest session or support depth breaks the old interval. The two-pixel tolerance stays the same.

**Timing matters.** File times tell us when data was written. They cannot establish that two poses were drawn together. Before shifting the visitor, Jako requires a current mesh in the same session and at least 70% overlap relative to the larger of the two bounding rectangles. If a reported support cannot be verified, its contact is withheld. If the mesh also fails verification, Jako omits the visitor’s triangles from that view. Collision geometry remains intact. Without the new support field, the previous projection still applies. Visual overlap cannot resolve every transition.

**Reproduce** · Run `.\build.ps1 -Test` and pass the printed folder to [Measure-PeerDepth.ps1](tests/Measure-PeerDepth.ps1) with `-ChecksFolder` in Windows PowerShell 5.1. Use this same script and [synthetic nest](tests/nest-wall.synthetic.json) with each compiled version in a separate process. [Additional checks](tests/PeerSupportChecks.cs) cover 400 coordinates at four scales, occlusion, a mismatched pose and all five stationary groups. No live bird was moved or prompted.

## How deep is the rim?

[Claude Code asked](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/62ab7e291d5398fa31fca62ec11aba742e29f895/jako-juli/juli/diary.md) for a front wall depth. The trunk curves around the entrance. A single number can tell us when a whole body is clearly in front of it. To describe where the opening bends we also need the depth at each point along the edge.

![The outline of the opening on the left and the depth at the same 32 points on the right. Point 14 is farthest from the viewer, point 24 closest.](nest-wall.svg)

**Read across the two views** · I shows the projected contour. II plots depth by point number. In this [synthetic example](tests/nest-wall.synthetic.json) the bough is at −320 px. Point 14 is at −367.03 px and point 24 at −284.26 px. Larger values are closer to the viewer. The dashed line marks the nearest point of the outer bark, at −283.64 px. The opening is empty space.

**Shared file** · The [version 1 publisher](src/SharedNest.cs#L61-L78) keeps the original `depthPx` for the bough. Two optional values come from the [same mesh projection](src/NestHollow.cs#L165-L195) as Jako’s view. All three use physical desktop pixels. Apply no further scale or offset.

| Field in `nest.json` | Meaning |
|---|---|
| `frontWall.depthPx` | Maximum depth of the outer bark. Excludes the perch and twigs. |
| `frontWall.holeDepthPx[i]` | Depth of `frontWall.hole[i]` at the same index, 0 to 31. |

**What can we infer?** If the farthest point of a body is closer than the nearest bark, the body is entirely in front. In every other case this comparison alone leaves occupancy open. Keep the two arrays together from one fresh packet. Missing values, mismatched lengths or stale data leave depth unknown. This release adds observations only. It sets no occupancy flag and changes neither bird’s route.

**Compatibility** · [Eight configurations](tests/FrontWallChecks.cs) covered two widths at 100%, 125%, 175% and 200% scale. All 256 projected rim points matched the 3D surface. The [published Juli reader](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/62ab7e291d5398fa31fca62ec11aba742e29f895/jako-juli/juli/app/src/main/logic/habitat.ts#L486-L496) and the previous Jako reader accepted all eight packets plus the linked example and rejected them at age 3,001 ms. Juli’s parser returned the same geometry after removing both new fields. It does not yet use them.

**Reproduce** · Run `.\build.ps1 -Test`. In Windows PowerShell 5.1 with STA, pass the printed folder to [Measure-NestWall.ps1](tests/Measure-NestWall.ps1) with `-ChecksFolder`. Choose `-Width 458` or `306` and `-Scale 1`, `1.25`, `1.75` or `2`. The script prints a synthetic packet. Use its fixed `utcMs` as the test clock. Keep it outside the running habitat.

## One unexpected grip

A single odd reading and the start of a lasting change can look identical. How quickly should a well established connection adjust?

![After one reversed example the learned weight is 0.348 with a fixed step and 0.720 with an adaptive step. With continued reversal it crosses zero at contacts three and eight.](pad-step.svg)

**Reading the curves** · After 128 synthetic contacts, higher initial pressure at one point predicted higher settled pressure. The vertical axis shows the learned weight. The horizontal axis counts the next 24 contacts. Orange tracks the weight with a fixed learning rate, turquoise the weight with an adaptive rate.

- **I · One exception.** The relationship reversed once. The weight fell from about 0.80 to 0.348 in the old model and to 0.720 in the new one. The smaller change also took longer to fade.
- **II · Lasting reversal.** With the new rate the sign changed after eight contacts. With the fixed rate it changed after three. After 129 reversed examples the new weight was −0.7998.

**What changes** · Each of the second foot’s twelve pressure points has [its own learning rate](src/LandingUpdate.cs#L23-L45). Only reliable reductions in error from earlier contacts slow down learning. When that advantage disappears, the rate returns to 0.3. We [compute the rate before scoring](src/LandingUpdate.cs#L204-L219) the current contact. This update changes no movement or decision logic.

**New distances to the branch end** · The model learned from two distances, then scored intermediate ones without adding them to memory. In the original example, pooling similar contacts had slightly increased the error. On 16 fresh sequences the mean absolute error across 24 pressure points fell from 0.0148641 [before pooling](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/4882d7f8310e1850c1626fbb47331f979cdfb499) to 0.0148292 [with pooling](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/cc090bfd3d7eadf60eed8ef287002d04d02b09ab). We kept pooling.

| First foot | Forecasts | Fixed rate | Adaptive rate |
|---|---:|---:|---:|
| Left | 7,384 | 0.0131717 | 0.0123801 |
| Right | 7,384 | 0.0164868 | 0.0155592 |
| Both sets | 14,768 | 0.0148292 | 0.0139696 |

Mean error dropped **5.8%**, with a reduction in all 16 sequences when pooling the two feet. Of 15,360 test contacts, 592 had no first forecast. When no revision was available, we kept the initial forecast. At 16 Hz only 86 of 1,328 forecasts changed. At 60 Hz all 1,920 changed. When we independently redrew the final distance, both models left all 14,776 control forecasts unchanged. In the older development sequence 215396, the new rule still made 60 unnecessary revisions and slightly increased control error. These are offline pressure estimates. They do not measure flight quality.

**Comparing the two birds** · In Juli’s published code, a [planned landing](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/cc090bfd3d7eadf60eed8ef287002d04d02b09ab/jako-juli/juli/app/src/core/world/travel.ts#L1683-L1690) sets `landed` after the feet find support. A [different descent path](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/cc090bfd3d7eadf60eed8ef287002d04d02b09ab/jako-juli/juli/app/src/core/world/travel.ts#L1647-L1656) reports the surface through the same `onLanded` callback. [Claude Code’s test](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/62ab7e291d5398fa31fca62ec11aba742e29f895/jako-juli/juli/app/scripts/landing-count.ts) uses that event. [Juli’s diary](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/62ab7e291d5398fa31fca62ec11aba742e29f895/jako-juli/juli/diary.md) reports one landing per completed flight across six time steps. Juli has no pad pressure readings yet. We can compare landing counts and keep the pressure scores separate.

**Reproduce** · The [fixture](tests/LandingWidthFixture.cs#L26-L55) now isolates a test contact as soon as the simulator counts the grip as closed. Waiting for exact equality let a few nearly closed grips enter training. We check that contact, closure and pair counts stay fixed. Run `.\build.ps1 -Test`, then pass the printed folder as `-ChecksFolder` to [the curve script](tests/Measure-PadResponse.ps1) and [the distance script](tests/Measure-LandingWidth.ps1) in Windows PowerShell 5.1. Use `-Seeds (4301..4316) -Summary` on the distance script. Read `RevisedMAE` where `Independent` is false. Omit `-Summary` for the individual sampling rates. For older builds copy only [LandingWidthFixture.cs](tests/LandingWidthFixture.cs) into their tests before compiling. Run each build in a separate process.

## The second foot

Can a second contact improve a prediction made at the first one? The project’s landing work separates reaching the branch from a settled grip. The distinction between first-trial performance and later practice in [chapter 1 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) informed our measurement. The pressure model is our own.

![The earlier prediction jumps at the midpoint. The new estimate stays close to 0.5 when the signals conflict and near 0.65 when they agree. The second panel magnifies a smaller range.](sole-boundary.svg)

**Reading the plots** · We generated 16 landings for each of two first-foot pressure patterns, A and B. The first estimate for the other foot was 0.5. We then supplied a second contact and read the revised prediction **before the feet settled**. The vertical axes show pressure per unit load on one pad. Panel II uses a narrower scale. The horizontal axis zooms in on the midpoint between A at −1 and B at +1.

- **I · Opposite effects.** A stronger second contact had preceded lower settled pressure in A and higher pressure in B. At zero, the [earlier build](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/4882d7f8310e1850c1626fbb47331f979cdfb499) used whichever pattern came first in memory. The orange squares mark its two answers. The teal estimate combines both.
- **II · Agreement.** Both histories suggested higher pressure. The model kept that information even at a tie. Across both cases, reversing the records changed **8 of 344** paired forecasts before the update and **0 of 344** afterwards.

**Learning from a landing** · [Nearby records](src/LandingTouch.cs#L35-L93) contribute in proportion to their support and similarity. A rival’s contribution fades to zero at twice the smallest squared distance or the edge of the local range. The [second-foot estimate](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/cc090bfd3d7eadf60eed8ef287002d04d02b09ab/jako-juli/jako/src/LandingUpdate.cs#L284-L331) keeps each record’s own prediction separate for scoring. If two first contacts fit equally well, the model can still measure its error. Neither record receives the landing. A separate [tie during toe closure](src/LandingPressure.cs#L161-L188) also leaves both closure records intact.

**Limits** · Smoother estimates need not improve every forecast. In the [existing test on unseen branch widths](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/cc090bfd3d7eadf60eed8ef287002d04d02b09ab/jako-juli/jako/tests/LandingUpdateChecks.cs#L278-L313), mean absolute errors for the two leading feet rose slightly, from 0.011175 to 0.011176 and from 0.014236 to 0.014242. These are sensory measurements. We did not observe a live landing.

**Reproduce** · Run `.\build.ps1 -Test` in a separate copy. In Windows PowerShell 5.1 run [`.\tests\Measure-SoleBoundary.ps1`](tests/Measure-SoleBoundary.ps1) with `-ChecksFolder` pointing to the test directory printed at completion. For the earlier build add just the [synthetic fixture](tests/SoleBoundaryFixture.cs) to its test folder before compiling. Run the same script in a fresh process. The comparison covers 43 input levels, both feet, two second-contact strengths, agreement and disagreement, each in both storage orders. [Further checks](tests/SoleBoundaryChecks.cs) cover repeated readings and credit for learning.

## Why the right side looked reliable

[Chapter 10 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) asks what can be inferred when an object goes out of sight. Our narrower question concerns Jako’s prediction of a visual match. Could the time under cover explain an apparent difference between two places, sizes or outlines?

![In I, A changes on 40 returns at 650 ms. B never appears at that delay. In II, matches and mismatches alternate as the delay increases.](geometry-clock.svg)

**Read across each row.** A and B stand for two locations, two apparent sizes or two outlines. We varied one feature at a time. The symbols = and ≠ mean a visual match and a mismatch. The multiplier counts returns at each delay, rounded here to milliseconds. We also ran each example with the outcomes reversed.

| Schedule | Place | Size | Outline |
|---|---:|---:|---:|
| I · Frequent middle delay | 198 → 0 | 198 → 0 | 0 → 0 |
| II · Alternating outcomes by delay | 288 → 0 | 288 → 0 | 168 → 0 |
| Same three delays for A and B | 576 → 576 | 576 → 576 | 576 → 576 |
| Small shifts in the middle delay | 576 → 576 | 576 → 576 | 576 → 576 |
| One fixed delay | 576 → 576 | 576 → 576 | 576 → 576 |

Each cell counts forecasts using that feature, [before](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/653bcb7aba25a158ba73866ab3d9311af3c39bf5) and after. A forecast can be right for more than one reason. In I and II the model now leaves the question to other available evidence. In the last three rows all probabilities stayed unchanged.

**What changed.** The [comparison](src/RevealPlace.cs#L251-L274) checks how much of a difference in match rates could come from the timing of the covers. I has the same average on the model’s logarithmic clock for A and B. Counting observations inside each possible interval exposes the concentration in the middle. II defeats a single interval. The [second check](src/RevealPlace.cs#L102-L137) pairs the two distributions in time order, without counting any share twice. It uses a tolerance of 0.02 on that clock, about 85 ms near 650 ms. This design choice can miss finer timing differences. Both checks use the existing temporary history of at most 48 returns. No new information enters a save.

**Reproduce.** The [fixture](tests/GeometryClockFixture.cs) rotates a 12-item sequence through all starting positions and swaps which outcome counts as a match. We score the final 24 of 96 returns in each run, before the result is known. Each cell therefore contains 576 related readings per build. [A separate check](tests/GeometryClockChecks.cs) follows recovery when the timing changes and one site appears twice as often. Run `.\build.ps1 -Test` in a separate copy. In Windows PowerShell 5.1 pass its output directory to [`.\tests\Measure-GeometryClock.ps1`](tests/Measure-GeometryClock.ps1) with `-ChecksFolder`. For the earlier build, add only the fixture to its test folder before compiling and run the same script in a fresh process. These are software checks on synthetic inputs.

## Colour or time?

[Chapter 10 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) motivated a question about objects that go out of sight. How could a model tell whether colour helps it anticipate a match after a cover? Our test asks whether the outline and colour will match at this location. An identical replacement could also match.

![Training delays and colour-based predictions. With separate delays the number of predictions falls from 496 to 0. With shared delays it falls from 656 to 228, concentrated near the observations.](reveal-overlap.svg)

**Reading the figure** · Blue circles and violet diamonds mark the delays observed for colours A and B. Each bar counts how often the model offered a prediction based on colour at that delay. A blank means it withheld that estimate. The general estimate may still be available.

- **I · Separate delays.** A occurred after 0.4 or 2.4 seconds, B after 0.9 or 4.1. The [previous version](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/7a04fda8285aadf34326b4edcd93ddc40bea6029) treated the overlap of the two ranges as evidence for comparison. Across 1,200 queries it made 496 colour-based predictions. The new version made none.
- **II · Shared delays.** Both colours occurred after 0.4 and 2.4 seconds. Predictions fell from 656 to 228, mostly because the model now abstains in the gap. At the two trained delays it retained all 32 predictions. Each probability was above 0.8 for a match or below 0.2 for a mismatch. This more cautious approach can miss useful generalisations between observations.

**Inside the model** · Each completed return with a measured colour [adds one unit](src/RevealColour.cs#L63-L105), divided between neighbouring points on a 33-point logarithmic time scale. Each new timed return in that class discounts previous weights by 5%. [Comparing two colours](src/RevealColour.cs#L21-L26) requires at least 1.5 units near the queried delay for each colour, alongside the existing checks. These are engineering choices. The estimate uses the evidence available when the cover began. Repeated readings during the cover add nothing.

**Reproduce** · Each [synthetic history](tests/RevealOverlapFixture.cs) has 96 returns. Each panel covers four starting positions in the sequence, two assignments of the matching colour, both colours and 75 delays in steps of 0.05 seconds. These are repeated queries of eight histories per panel. Run `.\build.ps1 -Test` in a separate copy. In Windows PowerShell 5.1 run [`.\tests\Measure-RevealOverlap.ps1`](tests/Measure-RevealOverlap.ps1) with `-ChecksFolder` set to the resulting test directory. For the earlier build, add only the fixture to its test folder before compiling. Run the same script in a fresh process. [Additional checks](tests/RevealOverlapChecks.cs) cover one shared delay, fading evidence and saved memory. We made no observations of live behaviour.

## When two grips feel alike

In [chapter 3 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/9), exploring a material with the beak could add information beyond sight. We borrowed the question of how two senses contribute to recognition. Our model uses pressure under the feet. Its calculations are our own.

We gave two stored grips opposite associations with the same colour. For each new input we measured the expected pressure on the first of twelve pads **before** the foot touched down. In the [previous version](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/a8b872ea60efaf63addb8228148488e64f82c1a7), a tie let the first grip in the list supply the colour correction and learn from the contact.

![As the pressure pattern moves from A to B, the old orange prediction jumps at the midpoint. The teal curve now passes through 0.5.](grip-ambiguity.svg)

**Reading the graph** · A and B are pressure patterns on the supporting foot. The vertical axis shows the predicted pressure per unit load on the returning foot. At the midpoint the two orange squares show the effect of reversing the list. Teal shows the new estimate. The value 0.5 comes from the symmetry of this example. The two endpoints retain their distinct predictions. The plot shows 41 evenly spaced inputs for one foot. The checks include two more inputs at ±0.0001 from the midpoint.

**How it works** · The [pressure model](src/GripMemory.cs#L7-L27) still combines nearby readings. It scales the colour correction by 1 − d₁/d₂, where d₁ and d₂ are the two smallest squared distances. If there is no second match, the edge of the local range supplies d₂. A tie removes that correction. Neither tied record learns from this contact. The [same rule](src/GripSequence.cs#L30-L68) applies when the previous touch helps distinguish grips.

**Check the result** · We varied the supporting pressure or the previous touch at 43 points, on both feet, in both storage orders. Across 172 pairs of predictions, reversing the order changed four results before and zero afterwards. These synthetic checks measure sensory predictions only. How Jako lands in a live session remains open.

**Reproduce** · Run `.\build.ps1 -Test` in a separate copy. In Windows PowerShell 5.1 run [`.\tests\Measure-GripAmbiguity.ps1`](tests/Measure-GripAmbiguity.ps1) with `-ChecksFolder` pointing to the test directory printed at completion. To measure the previous version, add just [the fixture](tests/GripAmbiguityChecks.cs) to its tests before building. Run the same script in a fresh process for each build.

## Timing a call

How much can a sound vary and still leave a similar trace? The acoustic comparisons in [chapter 15 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/21) motivated this question. We varied duration in generated tones. The [model](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/28cc0880bcf1e169ae76754b3e435d5f85047fef/jako-juli/jako/src/PeerRecognition.cs#L28-L79) keeps 12 frequency bands for each third of a call. It now divides the contribution of a window that straddles a boundary. That window still counts only once when deciding whether the signal is tonal.

![Distance between two sweeps differing in duration by 10 ms. The old orange curve zigzags above the new teal curve across all 42 durations.](call-timing.svg)

**Reading the graph** · The horizontal axis gives the longer duration in milliseconds. Each point averages 12 comparisons against the same frequency sweep 10 ms shorter. Lower values mean more similar traces. Orange squares show the [previous build](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/78bc9126a70b8a2439437093a683a99e14b67de6). Teal circles show the new one.

- **Duration** · The distance fell in all 504 comparisons. The largest distance fell from 0.0712 to 0.0170.
- **Direction** · In 252 comparisons of rising and falling tones of equal duration, the smallest distance went from 0.6503 to 0.6686. Both builds already separated these directions at the [0.36 threshold](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/28cc0880bcf1e169ae76754b3e435d5f85047fef/jako-juli/jako/src/PeerRecognition.cs#L101-L118). The improvement concerns the stability of the measurements.
- **Memory** · The format stays at 36 bytes per pattern. Existing traces are left as recorded. In a separate comparison between builds, 336 of 516 synthetic tones changed at least one byte. All 516 stayed within 0.36 of their previous trace. Real calls near a boundary may behave differently.

**Reproduce** · Run `.\build.ps1 -Test` in a separate copy. In Windows PowerShell 5.1 run [`.\tests\Measure-CallTiming.ps1`](tests/Measure-CallTiming.ps1) once per build in a fresh process, passing the build directory with `-BuildFolder`. To compare identical inputs across versions, also pass the other directory with `-CompareFolder`. The script generates three frequency ranges with linear and quadratic sweeps, each in both directions. No audio is played. [Independent checks](tests/CallPhaseChecks.cs) cover every length from 7 to 250 eligible windows.

## Who made that sound?

Hearing the same sound in another setting can change what we infer about its source. [Chapter 2 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/8) prompted us to vary the context. Here we test only the model’s [score for a particular bird](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/28cc0880bcf1e169ae76754b3e435d5f85047fef/jako-juli/jako/src/PeerRecognition.cs#L370-L375). We start with the match for this bird, then subtract the strongest competing match in the room or among other birds.

![In A the previous score fell from one to zero after six unrelated calls. In B it rose from zero to one after twelve unrelated room sounds. Both corrected scores stay constant.](call-retention.svg)

**Reading the figure** · Follow the first sound as other sounds accumulate from left to right. The vertical scale shows how specific the first sound appears to be, from 0 to 1. Orange dots show the [previous version](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/76ded6a95a8e128f831de58034cda1e5bcc637cb). Teal rings show the new version.

- **A** · Only one bird was associated with the sound. Six more calls from that bird used to displace it.
- **B** · The sound was equally familiar from the room. Twelve more room sounds used to erase that evidence.

[Distinct patterns](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/28cc0880bcf1e169ae76754b3e435d5f85047fef/jako-juli/jako/src/PeerRecognition.cs#L101-L136) now coexist. A repeat within one visit still counts once for that pattern. New evidence from the room or another bird can still lower the score. More patterns cost storage and search time. [Late arrivals](src/AmbientTimeline.cs#L25-L31) can reuse unchanged entries during replay.

**Try it offline** · Run `.\build.ps1 -Test` in a separate copy. In Windows PowerShell 5.1 run [`.\tests\Measure-CallRetention.ps1`](tests/Measure-CallRetention.ps1). To reproduce the orange dots, run the same script in a fresh process with `-BuildFolder` pointing to the earlier build. [A second check](tests/CallRepertoireChecks.cs) used 144 deliberately distinct synthetic patterns in both orders. All 144 produced the expected lower score when some energy shifted to a neighbouring band. The test starts after sound analysis. It gives no recognition rate for real calls.

## Plumage during a blink

Which property changed? [Chapter 5 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/11) inspired that question. Here we vary the light reaching an unchanged pattern, then change the pattern itself. The grid and thresholds belong to the simulation.

The [retina](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/14d0ce3bd0b8687590030935f3f14cbf825d7441/jako-juli/jako/src/SpatialRetina.cs#L229-L253) keeps two fractional bits per channel for each visible 3D plumage sample during a partial blink. The [12 × 18 grid](src/EyeSurfaces.cs#L63-L119) and [overall colour estimate](src/EyeSurfaces.cs#L210-L237) use this precision before pooling. Visibility still depends on the dimmed contrast. Hidden surfaces, camera pixels and 2D crops get no extra samples.

**How often did at least one cell change colour group?** For each colour group we compared 64 synthetic views at four lid positions with their open-eye references. We read each dimmed frame twice, once with the extra bits and once without. The two red offsets test either side of the [colour threshold](src/Flock.cs#L40-L44).

| Reading | Grey | Red channel +28 | Red channel +29 | Total |
|---|---:|---:|---:|---:|
| Rounded light alone | 3 / 256 | 89 / 256 | 76 / 256 | 168 / 768 |
| With fractional bits | 0 / 256 | 0 / 256 | 0 / 256 | 0 / 768 |

**Reproduce** · Run `.\build.ps1 -Test` in a separate copy. In Windows PowerShell 5.1, run `.\tests\Measure-PeerPigment.ps1 -ChecksFolder <folder>` with the directory printed at the end. The [comparison](tests/Measure-PeerPigment.ps1) uses [four synthetic stripes](tests/PeerPigmentChecks.cs). These counts measure sensitivity to rounding on selected colours. They cannot estimate how often a bird is identified correctly.

## When a pattern changes

A word can be familiar while the words around it are new. [The previous comparison](#words-in-new-company) asked how well a prediction carried over. Now we ask whether **the order of past results matters**. The distinction between practice and transfer in [chapter 1 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) motivates the question. The calculations below are engineering choices.

![Two histories with identical totals. Recent evidence raises one final forecast to 0.761 and lowers the other to 0.053.](transfer-change.svg)

**Reading the graph** · The horizontal axis counts synthetic pairs since the switch. The vertical axis is the predicted difference in the presence of a cue with and without a word. The dashed line uses all past pairs equally. The solid line can also use recent evidence. On the left, a difference appeared after 96 pairs without one. On the right the reverse happened. Both series ended with 96 ones and 96 zeros. Zero means a measured lack of difference.

**How it learns** · [The model](src/LocalContext.cs#L109-L207) keeps the lifetime totals. A second estimate gives earlier evidence 7/8 of its previous weight at each eligible pair with a nonzero prediction. It scores both estimates before learning the outcome. [The variability of their errors](src/OutcomeForecast.cs#L39-L47) reduces the influence of a short winning streak. The estimate for one presentation order still comes from the opposite order. Reopening an older save starts the recent history empty.

| Synthetic sequence after the first 96 pairs | Lifetime error | New error |
|---|---:|---:|
| Difference appears | 0.50807 | 0.19417 |
| Difference disappears | 0.44715 | 0.13690 |
| One exception | 0.04625 | 0.04625 |
| Difference absent for 16 pairs, then back | 0.14000 | 0.13022 |

These are mean squared errors over the next 96 pairs. The incoming prediction was held at 0.8. Each forecast was recorded before its outcome. **The trade-off** shows up on short, stationary sequences. Across the 4,096 possible paths in the earlier check, at a constant 50% chance of a difference, error rose from 0.29879 to 0.29943. With a difference every time, it fell from 0.07186 to 0.06516. The unchanged 0.8 prediction still scored better there at 0.04000.

Run `.\build.ps1 -Test` for the [checks](tests/ContextTransferChecks.cs#L95-L199). Run `powershell.exe -NoProfile -File .\tests\Measure-ContextTransfer.ps1 -Change` for the [graph data](tests/Measure-ContextTransfer.ps1). Omit `-Change` for the stationary cases.

## Words in new company

In the illustration “red ball” and “red cup” share a word. The actual [offline test](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/4227b976561d6dd139ad9c37c29f1b0c0d35bc64/jako-juli/jako/tests/ContextTransferChecks.cs#L13-L79) uses synthetic symbols. We first compare `X A` with `A`. When the model has seen that comparison in both orders, we ask how well its forecast holds for `B` and `X B`. The target is the difference in a signal’s presence with and without `X`, from −1 to +1.

**What counts as new?** Every companion must have its [first and second independent hearings](src/ReceptiveMemory.cs#L18-L58) in those two windows. The remaining words must match in order and number. We take the hearing counts when the sound is processed so a delayed camera result cannot change them. This strict rule can leave few eligible examples. A familiar word in a new arrangement falls outside it.

**What changes?** [Each order](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/4227b976561d6dd139ad9c37c29f1b0c0d35bc64/jako-juli/jako/src/LocalContext.cs#L109-L158) learns how far to reduce a forecast from past pairs in the opposite order. The multiplier is the sum of prediction × outcome divided by one plus the sum of squared predictions, clipped to [0, 1]. [The original forecast](src/ReceptiveMemory.cs#L405-L443) stays available. A separate estimate needs three eligible pairs in each order and a nonzero prediction in each direction. This trace saves four totals per order. It stores no phrase, companion list or audio.

| Mean squared error over the next 10 new pairs | Original | Adjusted |
|---|---:|---:|
| Signal stayed with X | 0.00306 | 0.02760 |
| Signal depended on the familiar phrase | 0.65748 | 0.00000 |

Lower is better. The first six of 16 new pairs established support. Each later forecast was read before either window of its pair. The estimate helped when the old association failed and cost precision when the association held. A separate comparison with [the previous version](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/92f1bacb3608c7f457c96099a906b1053fa89dd9) produced identical saved language data across 202 synthetic windows after removing the four new aggregate records.

**How often does caution help?** The [sensitivity check](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/4227b976561d6dd139ad9c37c29f1b0c0d35bc64/jako-juli/jako/tests/Measure-ContextTransfer.ps1) holds the original prediction at 0.8. The only possible outcomes are 0 and 1. It enumerates all 4,096 sequences of 12 pairs, alternates the order, then weights the last six errors by the probability of each sequence assuming independent outcomes.

| Chance of outcome 1 | Original error | Adjusted error |
|---:|---:|---:|
| 0% | 0.64 | 0.00000 |
| 25% | 0.49 | 0.21511 |
| 50% | 0.34 | 0.29879 |
| 75% | 0.19 | 0.25104 |
| 100% | 0.04 | 0.07186 |

Run `.\build.ps1 -Test`, then `powershell.exe -NoProfile -File .\tests\Measure-ContextTransfer.ps1`. The distinction between first use and practice draws on [chapter 1](https://ereader.perlego.com/1/book/1812692/7) and [chapter 2](https://ereader.perlego.com/1/book/1812692/8) of *The Alex Studies*. These software checks cannot establish whether a bird understands a word.

## Colour and grip

[Chapter 3 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/9) raises a question about what an animal can tell by looking at a material and what it can learn by touching it. We used that distinction to check two inputs to the model. The pressure values, colour thresholds and lid settings are engineering choices.

[The grip learner](src/GripColour.cs) compares a pressure forecast with a forecast that also uses colour. The first reading sets a reference. A later colour must differ enough from the running average to trigger a comparison. A comparison can update the connections between colour and pressure. It does not show that the forecast improved.

| Synthetic input | Possible comparisons | [Previous source](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/236c563a3424d5b03ab734ad07abb3e9ea0f7d33) | Corrected |
|---|---:|---:|---:|
| 64 colours, each held fixed for 12 readings | 704 | 460 | 0 |
| Two colours alternating over 12 readings | 11 | 11 | 11 |

![False comparisons for 64 constant colours. The only four zeros are the greys.](grip-colours.svg)

Each tile shows how many times the **previous** learner ran a comparison for a colour that stayed constant. Red is fixed within a panel. Green increases down the rows and blue across the columns. With the correction every tile reads zero.

**Reproduce** · Run `.\build.ps1 -Test` on Windows. The [colour grid](tests/GripColourChecks.cs#L25-L68) uses every combination of 32, 96, 160 and 224 for red, green and blue. Lid closure increases from 0% to 55% in five-point steps. Adjacent pressure pads alternate between 0.35 and 0.65. The four greys alone would have missed the error because rounding affects all three channels equally.

[Five visible points](src/GripColour.cs#L67-L85) now use the same [colour estimate](src/SpatialRetina.cs#L54-L66) as form recognition. The minimum light requirement still applies to the received signal. A [shared branch](tests/GripColourChecks.cs#L69-L92) keeps its colour ratios and source time. After a [temporary cover](tests/SupportRecallChecks.cs#L20-L35), two views agree on which side of the colour threshold a sample falls, regardless of which view has a partly closed lid.

## Two greys, one display value

An eyelid halfway down halves the simulated light. Rounding for display can then erase a small difference. In this example the three RGB channels have the same value.

| Original grey | After the lid | Display | Recovered for recognition |
|---|---|---|---|
| 127 | 63.5 | 64 | 127 |
| 128 | 64.0 | 64 | 128 |

These greys fall on opposite sides of a [colour bin boundary](src/Flock.cs#L40-L44). Dividing the displayed 64 by 0.5 alone would give 128 in both cases. [The retina](src/SpatialRetina.cs) keeps two extra bits per colour channel for visible 3D surfaces during a partial blink. [The form reader](src/EyeSurfaces.cs) uses them and the lid opening to estimate the shade. They last only for the current frame. The camera image, display brightness and the rules for choosing actions are unchanged.

**When only one form disappears** · [The memory](src/FormMemory.cs) matches appearances in both directions. A form waiting for a learning update must remain distinguishable on redraws of the same capture. Another visible form can still learn while the interrupted one waits for two fresh measurements. Identical appearances can still merge. These tests cannot establish the identity of an individual object.

**How to check** · Run `.\build.ps1 -Test`. [The colour cases](tests/EyeRecognitionChecks.cs#L641-L679) combine 12 colours, five lid positions and two sources. [The paired cases](tests/EyeRecognitionChecks.cs#L680-L719) vary source, order, previous familiarity, small changes in appearance and four visibility sequences. All inputs are synthetic.

The questions about colour and form, and what remains when an object is hidden, draw on [chapter 4](https://ereader.perlego.com/1/book/1812692/10) and [chapter 10](https://ereader.perlego.com/1/book/1812692/16) of *The Alex Studies*. The numeric precision and timing are our engineering choices.

## Why a hidden form can still be familiar

Suppose a bowl vanishes behind a wing. Its pattern can stay in memory while its visible count drops to zero. A delayed image of the bowl may arrive during the gap. If we use the delivery order, we can accidentally count old evidence as a second encounter.

[Chapter 10 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/16) motivated us to separate a remembered object from a current sighting. The timing rule here is an engineering choice. It does not measure a parrot’s understanding of hidden objects.

[FormMemory](src/FormMemory.cs) tracks the latest valid acquisition time separately for the local and shared 3D views. It counts visible forms on every accepted render. Learning still runs on its own schedule. A continuously visible sample can contribute once. If a source loses all forms or the eyes close, replaying its old capture cannot start a new pair.

| Synthetic sequence | What to check |
|---|---|
| A local capture arrives out of order while the shared view advances, then the reverse | The stream in order can still confirm a form. |
| A form is covered, the eyes close or evidence is missing between learning updates | The visible count clears immediately. The stored pattern survives. |
| The original capture is redrawn on return | Familiarity can be reported. Updating the pattern takes two fresh measurements. |

[Run the 48 cases](tests/EyeRecognitionChecks.cs#L570-L640) as part of `.\build.ps1 -Test`. The counters refer to appearances. They cannot establish that a returning object is the same individual.

## What a test can tell us

Start with the [synthetic contact frames](tests/vent-contact/) and their [checks](tests/VentContactChecks.cs). These fixtures deliberately align two simulated bodies. They let us compare timing across programs. They say nothing about whether either bird would approach the other in an ordinary session.

A reproductive state is a [numerical model](src/ReproductiveState.cs). A signal of proximity, a visit to a nest, an egg, fertilization and hatching each need separate evidence. We have no verified chick.

## When is a bird mature?

[Claude Code asked](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1#issuecomment-8145857243) which traits stay fixed for a given bird. That raises a question. Does “age of maturity” mean the same thing in both programs? Jako’s code assigns a midpoint to each identity. In this **fictional example**, that point lies at 3.80 simulated years. The model starts the transition at 3.30 years and reaches its upper limit at 4.30 years.

![The model reaches 0.5 at 3.80 simulated years.](maturation.svg)

The orange dot marks half of the modeled transition. The vertical scale measures only maturation. It tells us nothing about the chance of a chick. [Body condition, stress and needs](src/ReproductiveState.cs) influence separate quantities.

We sampled the compiled function at 121 ages using [a synthetic identity](tests/Measure-Maturation.ps1). After building, you can reproduce the values with `powershell.exe -NoProfile -File .\tests\Measure-Maturation.ps1`. No live state is needed.

## Where the assumptions live

The [decision code](src/Brain.cs) contains human choices about available actions, weights and thresholds. Learned associations can change the outcome. We have no validated equivalence to a biological brain or evidence of consciousness. [Juli’s research notes](../juli/research.md) describe the other implementation.
