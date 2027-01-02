# From tissue to neural signals

**English** · [Deutsch](biology.de.md) · [Türkçe](biology.tr.md)

[← Jako](README.md) · [Field notes](diary.md) · [Numerical checks](research.md#a-load-and-its-change) · [Jupyter](plantar.ipynb) · [GitHub #1](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1)

**What can Jako’s foot tell him about a branch?** A digit can still be carrying weight after its load has stopped increasing. We now calculate both signals from the contact geometry, plus a third for unloading. They end at a read-only display. This is the first small circuit in a larger effort to connect tissue mechanics, sensory cells and physiology.

[Shared measurements](body-evidence.md) · [Threshold comparison](research.md#three-thresholds)

Each pad supplies three sustained responses alongside rising and falling signals. The original three channels remain visible in the figure and notebook. One millisecond steps cannot resolve a 500 Hz vibration reliably. At that sampling rate, a sine wave sampled on its zero crossings can disappear. The model has no vibration measurement between frames.

## When both feet are full

In simulated pair 202, delaying one foot by 17 ms left the model with **42.85 ng/kg more water** at 250 ms. By 340 ms the same model had **32.22 ng/kg less**. The first negative reading came at 307 ms, well before either replay had finished refilling.

![Water balance difference crosses zero at 307 ms and meets the pending evaporation difference at 340 ms.](quiet-exchange.svg)

**ΔW** is the water balance with a later second contact minus the balance with simultaneous contact. **ΔP** is the same comparison for water that will evaporate later. Both curves come from a [sensory replay](tests/TwoFootSupplyStudy.cs). The impulses on the second side moved in time, retaining their number and strength. After 250 ms we assumed no new demand.

The [recovery calculation](src/QuietExchange.cs) now follows the remaining energy debt on each side and the delayed loss of water together. As activity subsides, available power falls toward a minimum. The first foot to refill can share half its unused capacity even within the last partial step. In pair 202 both stores were full at 337 ms in the delayed replay and 340 ms in the simultaneous one. At the common endpoint both had paid the same energy cost. Only pending evaporation separated them, leaving **−11.85 ng/kg** 40 ms later.

**How often did the order change?** Each row reuses the same 256 pairs. At 250 ms every nonzero delay gave a positive difference. The last column also counts temporary changes that disappeared by the time both replays had refilled.

| Delay of second contact | Mean ΔW at 250 ms, ng/kg | Mean ΔW when all stores were full, ng/kg | Opposite sign at refill | More than one sign change |
|---|---:|---:|---:|---:|
| 1 ms | 4.78 | 7.41 | 0 | 0 |
| 3 ms | 12.17 | 17.42 | 0 | 3 |
| 6 ms | 21.98 | 29.44 | 4 | 7 |
| 17 ms | 54.33 | 62.03 | 36 | 19 |
| 41 ms | 130.30 | 140.89 | 27 | 9 |

At 17 ms, changing from 64 to 256 samples per patch preserved the **same 36 reversals**. The count with multiple changes fell from 19 to 17. [An independent calculation](tests/QuietExchangeStudy.cs) summed the contributions from each earlier tick for all 512 records in the 17 ms comparison at the first resolution. [A further 32,203 readings](tests/QuietExchangeChecks.cs) covered three ways of placing the respiratory input within each millisecond.

[Alex’s comparisons](https://pubmed.ncbi.nlm.nih.gov/16812572/) inspired the paired design. [Pacific parrotlets](https://elifesciences.org/articles/46415) typically made contact with both feet within a few milliseconds. [Local ATP production at synapses](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporative cooling in galahs and mulga parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) were studied at different scales. We chose the delays, power sharing, 32 ms power response and 40 ms respiratory response. With these coefficients the heat difference in J/kg equals twice ΔW in mg/kg, so the two signs are linked by construction. This offline calculation cannot measure an African grey’s thirst or change Jako’s grip.

## A second crossing during a hold

An external force pulls the branch sideways. In **A** the pull stops as soon as the toe stops slipping. In **B** it lasts until the end of static traction. Both toes slide **74.6 µm** in total. Yet in B the contact patch reverses at 10 ms and crosses the same texture boundary a second time.

![A and B trace the position over the bark. The dashed horizontal line marks a boundary at 90 µm. S is the shared slip. The two pulls differ only during the shaded interval.](driven-pad.svg)

[In this example](tests/DrivenPadChecks.cs) both surfaces can rotate. The 4 m/s² drive continues for 16.32 ms longer in B. During that interval the footprint accelerates by −0.8 m/s² relative to A, then carries the speed difference to release. The paths end **115 µm apart**. The [calculation](src/DrivenFootprint.cs) finds reversals of the footprint independently of reversals in sliding. The [pressure model](src/SurfaceBands.cs) follows every crossing.

**[How much of this reaches the sensory relay?](tests/DrivenPadStudy.cs)**

We used [128 pairs of approaches](tests/ToeApproachChecks.cs) with steady or changing toe velocity before contact. Both received the same tangential drive after contact. Within each approach we varied only when the pull ended. The normal force, sliding history and frictional loss stayed matched. In each series 123 approaches had a static interval. We kept the five unchanged cases in the averages.

| Toe before touch | Mean absolute shift | Different arrivals | Different relay outcome | Signalling input | Stored heat | Net water |
|---|---:|---:|---:|---:|---:|---:|
| Steady | 24.68 µm | 472 | 65 | 0.2084 | 0.1302 | 13.02 |
| Changing | 24.64 µm | 477 | 77 | 0.1971 | 0.1232 | 12.32 |

Each row covers 1,024 comparisons at 256 samples per patch, eight clock offsets per approach. The final three columns are mean absolute differences in mJ/kg, mJ/kg and ng/kg after replenishment and evaporation. Only **three** steady and **five** changing approaches gave different relay outcomes across all offsets at both 64 and 256 samples. None gave consistently opposite signs. Changing the approach reversed the effect on signalling input in 11 of the 1,024 comparisons. We required both differences to reach 0.1 mJ/kg in magnitude.

In 512 independent numerical checks, 207 footprints reversed and three reversed more than once. The largest discrepancy in total path length was below 7 × 10⁻¹² m. External work balanced the two translations, both rotations and sliding loss to within 4 × 10⁻¹⁶ J/kg. That mechanical balance is separate from the cost of signalling.

[Alex’s comparisons](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated the matched conditions. [Pacific parrotlet landings](https://elifesciences.org/articles/46415), [ATP use at synapses](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporative cooling in Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide context. The drive, inertia and feedback costs are assumptions of a separate tangent-plane model. These are synthetic inputs without measurements of a live landing or changes to behaviour.

## When the toe rolls without sliding

Two pads stop sliding at the same instant, **7.553 ms** after touch. The centre of footprint A stays on the same part of the bark. Footprint B crosses a texture boundary at **9.267 ms**. Its pad is still rolling. Both contacts lose the same energy to friction.

![Distance over the bark. A levels off at 614 µm. B continues to 929 µm. The shaded interval starts when sliding ends.](pad-roll.svg)

[Reproduce the example](tests/RollingPadChecks.cs) with a 10 ms compression, restitution 0.5, friction coefficient 0.4, closing speed 0.25 m/s and tangential speed 0.125 m/s. The bodies start with equal masses and no spin. For each axis the rotation factor is mass × radius² / moment of inertia. In A the factors for wood and toe are 2 and 0, with the toe locked. In B both are 1. This keeps the [sliding speed and shear force](src/ObliqueContact.cs) identical throughout contact.

The [position on the bark](src/RollingPad.cs) equals signed sliding distance minus the signed arc swept by the toe surface. It can reverse while sliding continues in one direction. The [pressure calculation](src/SurfaceBands.cs) counts crossings on both parts of the path. An independent integration of 512 impacts found 121 reversals. The largest position discrepancy at sampled times was below 1.4 × 10⁻¹¹ m.

**[What changes downstream](tests/PadTurnStudy.cs)**

We reused [128 approaches to a moving branch](tests/ToeApproachChecks.cs). With the same sliding history, the two footprints were on average **339 µm apart** along the bark at release. In 118 approaches B continued over the bark after sliding stopped.

| Comparison | Different relay outcome | Opposite signs | Signalling input | Stored heat | Net water |
|---|---:|---:|---:|---:|---:|
| A versus B, same sliding history | 34 | 12 | 1.898 | 1.186 | 118.6 |
| Free the toe while keeping the wood factor at 2 | 26 | 12 | 1.361 | 0.850 | 85.0 |
| Both axes free, steady versus changing toe velocity before touch | 14 | 3 | 0.808 | 0.505 | 50.5 |

The counts require agreement at eight clock offsets and both 64 and 256 samples per patch. Opposite signs exclude ties and must keep the same direction of reversal. The last three columns give mean absolute differences over 1,024 pairs at 256 samples, in mJ/kg, mJ/kg and ng/kg. They cover nerve signalling, replenishment and evaporation. Frictional loss is separate. In row two it fell by 0.559 mJ/kg on average.

[Pacific parrotlet experiments](https://elifesciences.org/articles/46415) support a friction model for toe pads. [Avian plantar anatomy](https://pubmed.ncbi.nlm.nih.gov/33098345/), [synaptic energy](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) and [cooling in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide context at different scales. No African grey measurements set these rotation factors or costs. The calculation uses a fixed tangent plane and pressure zones under the centre. This initial comparison followed no individual skin receptors and used a freely moving axle after contact. This offline model has no effect on flight or behaviour.

## Which part of the toe arrives first

A toe starts **0.5 mm** from a branch of radius 14 mm. The point initially nearest the wood misses by 33.4 µm. A different part of a circular pad of radius 2.5 mm makes contact after **9.785 ms**. Both follow the same translation, 78 mm/s inward along the initial normal and 300 mm/s sideways.

![Clearance over 24 ms. The blue point stays clear. The brown pad hits zero at 9.785 ms. Its dashed continuation shows the free path if there were no collision.](pad-entry.svg)

The [approach calculation](src/RoundEntry.cs) uses the **sum of the radii** to find first contact. The **wood radius alone** converts the contact angle to distance along the bark. The pad translates without rotating. After contact the existing model uses a fixed tangent plane. [Independent geometry checks](tests/PadEntryChecks.cs) covered 1,964 contacts and 84 misses on straight relative paths, plus [2,048 contacts reconstructed with changing velocities](tests/ToeApproachChecks.cs).

**Does a small shift matter to the sensory model?** In 128 approaches to a moving branch we kept the initial clearance fixed. With toe speed varying during approach, the round pad touched on average **11.1 µs earlier** than the point. The mean absolute shift along the bark was **105.4 µm**. Initial slip direction never reversed.

| Paired comparison | Different relay outcome | Strict reversal | Mean absolute difference in metabolic input |
|---|---:|---:|---:|
| Point and pad, same varying velocity | 52 | 15 | 2.610 mJ/kg |
| Same comparison, texture aligned at touch | 7 | 1 | 0.474 mJ/kg |
| Round pad, constant and varying velocity | 23 | 8 | 1.371 mJ/kg |

The first two columns count approaches out of 128. A [relay outcome](src/RelayOrder.cs) is positive, negative or tied. A difference had to persist across eight sampling offsets at both 64 and 256 samples per patch. A strict reversal required the same opposite signs throughout. In the second row we shifted only the starting texture to restore the point’s patch at the pad’s contact time.

The last column averages 1,024 paired readings at 256 samples. In the first row the corresponding mean absolute differences after reserve refill and evaporation were **1.631 mJ/kg of stored heat** and **163.1 ng/kg of net water**. These costs cover signalling. Changing the approach velocity had opposite effects on that energy input for the point and the pad in 272 readings, counting only differences of at least 0.1 mJ/kg on both sides.

[Alex’s comparisons](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated the paired controls. [Pacific parrotlet landings](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/), [synaptic energy use](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) and [evaporative cooling in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) concern different scales. The pad radius, motion and costs are model assumptions. This offline study measures no live landing and changes no flight decision.

## When evaporation starts

Which contact leaves more water in the model? In [pair 341](tests/BreathInputChecks.cs), the answer at 250 ms depends on a fraction of a millisecond. We compared the [same two contacts](#when-the-branch-stops-turning) with no rotation at touch. The bark had moved 180 µm in B. Each replay kept its own nerve impulses and metabolic input fixed.

| Input to the respiratory response in each millisecond | Water balance B minus A at 250 ms |
|---|---:|
| All at the start | −2.155 ng/kg |
| Steady throughout | +1.152 ng/kg |
| All at the end | +4.486 ng/kg |

Once the remaining reserve deficit was repaid and the extra water had evaporated, all three estimates agreed at **−264.486 ng/kg**. The table shows very small differences between two simulations. A positive entry means B retained more water than A at that instant.

The [respiratory calculation](src/HeatWaterBalance.cs) previously assigned the entire new input to the start of the step. That gives it a full millisecond to act. For a steady input the new code integrates the exponential response over all possible ages inside the step. The share still pending is `(1 − exp(−x)) / x` where `x` is the step divided by the time constant. Earlier input continues to age for the full step. Only water that has actually evaporated removes heat.

**How often did the sign change?** We reused [96 paths at eight clock offsets](tests/RimMotionStudy.cs) with 256 samples per contact patch. Across these 768 paired readings, switching both contacts from an opening pulse to steady input reversed the water comparison **4 times**. Moving both pulses to the end instead reversed it **7 times**. Neither common change reversed the heat comparison. If the two contacts can have independent timing, the bounds allow either sign in **63 water** and **20 heat** comparisons. These are possible reversals under uncertainty. The 768 readings include repeats of each path.

[Alex’s comparisons](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated the matched conditions. [Synaptic ATP experiments](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) and [evaporative cooling in galahs and mulga parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) concern different scales. The 40 ms response, 0.1875 mg/J extra loss and 2 J/mg of cooling are assumptions. This offline calculation covers sensory signalling and supplies no African grey constants or estimate of Jako’s thirst.

## When the branch stops turning

A toe meets a round branch at 6 ms. In **A** the branch never turned. In **B** the branch turned briefly and stopped just as the toe arrived. Both give the same contact time, normal speed and initial sliding speed. In B a different patch of bark lies under the toe.

![The left graph shows the arc travelled by the bark and the right graph its speed. B ends at 180 µm and zero speed. C returns to the original patch at 60 mm/s. D ends at 180 µm and 60 mm/s.](rim-motion.svg)

The [contact model](src/RoundEntry.cs) now integrates rotation up to the first inward crossing. The arc locates the bark. The instantaneous surface speed enters the friction calculation. The prescribed rotation ends at contact, when friction takes over. [Independent calculations](tests/RimMotionChecks.cs) checked position, speed, work and impulse in 2,048 approaches.

**[What the two sensory sites registered](tests/RimMotionStudy.cs)**

We held the toe and branch centre paths fixed within each of 96 sets. The figure shows one direction of rotation. Half the sets used the opposite direction. We compared each case with A at eight offsets of a 1 ms clock and at 64 and 256 samples across each contact patch.

| State at contact | Initial slip reversed | Different relay outcome | Consistent strict reversal |
|---|---:|---:|---:|
| B · 180 µm, stopped | 0 | 46 | 11 |
| C · Original patch, 60 mm/s | 48 | 49 | 4 |
| D · 180 µm, 60 mm/s | 48 | 41 | 3 |

Each count is out of 96. The [relay score](src/RelayOrder.cs) weighs pairs of impulses by polarity and timing. We counted a change between positive, negative and tied only if it appeared in all 16 readings. A strict reversal required opposite nonzero signs in the same direction throughout. In B all 11 strict reversals occurred **without any reversal of sliding**. In C only three of four coincided with reversed slip.

At 256 samples, switching from A to B changed the cost of sensory transmission by an average absolute **3.979 mJ/kg**, stored heat by **2.487 mJ/kg** and net water by **249 ng/kg** after replenishment and evaporation. In 428 of 768 comparisons the energy change from C to D had the opposite sign to that from A to B, with both differences at least 0.1 mJ/kg. Mechanical work and impact losses are accounted for separately.

[Alex’s comparisons](https://pubmed.ncbi.nlm.nih.gov/16812572/) inspired the paired controls. [Pacific parrotlets](https://elifesciences.org/articles/46415) adjusted foot contact to the surface. [Synaptic energy demand](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporative cooling in Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide context. These paths, neural responses and costs are model assumptions. The comparison runs separately from flight and makes no measurement of the live birds.

## A changing signal at a fixed angle

Even if the angle of a leg stays fixed, the response to its last movement can fade. Until now the [joint observer](src/HockAfferents.cs) estimated that response at the end of a millisecond and used it for the whole interval. In the [updated model](src/Cognition.cs), the reference adapts over 60 ms while the sensory membrane charges over 10 ms. If a direction becomes active partway through, only the remaining time contributes. Spikes are still resolved once per millisecond. Independent numerical integration across 202 zero crossings and two 500 ms traces gave a maximum absolute difference below 1.3 × 10⁻⁹ in the normalized input.

**What changed on landing?** We replayed the same leg angles and sole measurements through both calculations during [20 simulated flights](tests/HockIntegrationChecks.cs). At 40 frames per second, the relay sequence changed in all 20 and the total count changed in 14. The left–right contrast used to predict the first load changed in four. **No prediction changed.** In all 20 flights only the left foot carried the first measured load. These trials cannot show whether either calculation predicts a right-foot landing better.

| Both legs over 20 flights | Previous calculation | Continuous adaptation |
|---|---:|---:|
| Sensory spikes | 20,504 | 20,537 |
| Relay spikes | 2,515 | 2,532 |

We kept the same skin input and [balanced each run separately](tests/SkinBalanceChecks.cs). The energy needed to replenish the signals rose in 16 flights and fell in four. Mean changes were +5.53 mJ/kg for eventual replenishment, +3.66 mJ/kg for heat stored at two seconds and −0.242 µg/kg for net water at two seconds. These are assumed signal costs. The calculation cannot change the flight, grip or water supply.

[Alex’s comparisons](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated the distinction between a changed signal and an unchanged outcome. [Muscle recordings in ducks](https://pubmed.ncbi.nlm.nih.gov/5500993/) and [evaporative cooling in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) concern other species. Angle is a proxy for stretch. Neither the time constants nor the costs have been measured here in African greys. The older comparisons below retain their original calculation.

## A touch between two frames

A point on the toe starts **150 µm above a fixed branch**. At constant zero velocity it stays there. With a brief change of speed it hits the surface after **6.46 ms**. Without the collision the point would return to the same position and velocity at 20 ms. Looking only at the two ends of the free path would miss the impact.

![Distance to the surface over 20 ms. Blue is the stationary reference. Green stops at first touch. The dashed curve shows what would happen without a branch.](toe-entry.svg)

In this example the acceleration towards the surface is +8, −8 and +8 m/s² for 5, 10 and 5 ms. From 200 µm the same point would just graze the surface at rest. The [contact calculation](src/RoundEntry.cs) now allows the toe and the branch to change speed independently. It passes both velocities at first touch to the impact model. We worked backwards from [2,048 known contacts](tests/ToeApproachChecks.cs) to check timing, direction, momentum and energy.

**What reaches the sensory relay?** In a separate comparison we shortened the free paths to 10 ms and let the branch acceleration of 4 m/s² reverse at 3 ms. In each of 128 pairs the branch followed the same path. One toe kept its initial velocity and the other varied it as above for 2.5, 5 and 2.5 ms. The mean absolute shift in first touch was 122 µs. Initial sliding never reversed between partners.

We varied the start of the 1 ms sampling clock across eight offsets. The [order score](src/RelayOrder.cs) compares relay spikes from two sites on the toe, weighting their polarity and delay over a 3 ms time scale. Each contact patch had either 64 or 256 spatial samples. In **22 of 128 pairs** the score switched between positive, negative or tied at every offset on both grids. Only **two** showed the same strict reversal everywhere. A reversal in this signal alone cannot establish that the toe slipped the other way.

At 256 samples the mean absolute differences across 1,024 paired readings were **1.106 mJ/kg** of metabolic input, **0.691 mJ/kg** of stored heat and **69.1 ng/kg** of net water. The [balance](tests/RoundEntryStudy.cs) includes later replenishment and evaporation. The assumed conversion factors link all three results. They cover signalling alone and exclude muscle work and impact losses.

[Pacific parrotlets](https://elifesciences.org/articles/46415#fig3) began closing their toes before touchdown. [Alex’s comparisons](https://pubmed.ncbi.nlm.nih.gov/16812572/) inspired the matched conditions. The paths, neural responses and costs here are synthetic. This isolated calculation neither drives Jako’s feet nor measures a landing in the running session.

## Three pads on one toe

The sum of pressures on a toe can hide a difference. Across 144 simulated pairs, **120** changed the energy needed to replenish the sensory reserve by at least 0.01 mJ/kg. In **52 of those 120**, the numbers of emissions, arrivals and relay impulses matched. What differed was how much the terminals released. We chose the cutoff to show the scale.

![The outside pads exchange a steady and a delayed decline over 64 ms. The middle pad and the sum remain identical.](pad-release.svg)

**What stayed the same?** Each curve starts at the same height. A and B have identical sums at every millisecond. Each pad also gets the same area under its curve. Before release, pressure had shifted between pads 1 and 3 over one complete cycle. When we omitted that shift, all 48 symmetric controls agreed.

[Four moving branch paths](tests/PadRollStudy.cs) · Three previous cycle lengths (12, 24 and 48 ms), three amplitudes and four declines (8, 16, 32 and 64 ms). We chose the largest absolute difference among pairs with matching spike counts for the table. Both produced 646 new sensory impulses and 195 relay impulses. Total release rose from 363.768 to 363.863 model units.

| Time after release begins | Additional input B − A (mJ/kg) | Retained heat B − A (mJ/kg) | Water B − A (µg/kg) |
|---|---:|---:|---:|
| 64 ms | 0 | +0.0529 | 0 |
| 223 ms | 0 | +0.0942 | 0 |
| Reserves full at 44.094 s | +0.1257 | +0.1245 | +0.0151 |
| 1.2 s later | +0.1257 | +0.0785 | −0.0079 |

Both feet could initially draw on stored energy. At refill, extra evaporation was still pending. [The balance](src/HeatWaterBalance.cs) uses a 40 ms respiratory time constant, an input limit of 1 W/kg per foot and 75% efficiency. These assumptions set the times and magnitudes.

**One millisecond can reverse the result.** After a further hold of 1,024 ms at fixed pressure, the outer pads’ tissue strains differed by less than 10⁻¹⁰. Conductance in a sustained channel still differed by more than 10⁻⁶ in 32 of 36 histories. Starting release one tick later reversed the energy ranking in 30 of 144 pairs, with both differences at least 0.01 mJ/kg. This sensitivity limits interpretation of the deterministic model.

[48 direct replays](tests/PadRollChecks.cs) reproduced 336 intermediate balances and all final totals. The [24 pressure curves](src/PlantarAfferents.cs) run on a copy. Nothing commands the feet. [Alex’s comparison tasks](https://pubmed.ncbi.nlm.nih.gov/16812572/) inspired the controls. [Parrotlet foot contact](https://elifesciences.org/articles/46415), [synaptic energy use](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporation in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide context across species. No study here measures these costs in an African grey.

## One more reading before the load shifts

The [earlier estimate](#four-pulses-under-a-toe) put 59.22% of the load on the first foot in all four cases. Then the branch moved. With 25 ms left, tissue deformation already differed. A second estimate came closer in three cases. On the fast positive path, the first estimate was closer by 0.28 percentage points.

![First foot share in four simulated contacts. Diamonds mark the first prediction, rings the later one and dark dots the measured result.](grip-revision.svg)

[Four paths sampled every millisecond](tests/GripHistoryBranch.cs) · The sign gives the direction of load transfer. The faster branch entered contact at five times the speed. The diamond is fixed before the motion changes. The ring has 225 ms more evidence. Reading the signals left the inputs to the energy, heat and water accounts unchanged.

**What did a single extra measurement contribute?** We replayed [128 branch paths](tests/GripRevisionStudy.cs) with readings every 25 ms, then omitted only the one at 3,225 ms. Both runs ended at 3,250 ms with the same measured load. Each row covers 32 pairs. Error is half the sum of absolute differences in the eight toe shares, in percentage points.

| Contact begins before endpoint | Error with 50 ms left | Error with 25 ms left | Pairs improved |
|---|---:|---:|---:|
| 18 ms | 2.39 | 2.39 | 16 |
| 34 ms | 4.78 | 3.10 | 32 |
| 58 ms | 6.82 | 2.10 | 32 |
| 77 ms | 4.73 | 1.35 | 28 |

In the first row both estimates preceded contact. Each gain in one direction cost the same in the other. When contact preceded the extra reading at 3,225 ms, **92 of 96** estimates improved and four worsened.

**What the [observer](src/GripRevision.cs) learns** · It fits the next load from the difference between fast and slow tissue responses and the last millisecond of change in the fast response. This step can come from interpolation between delivered samples. The second estimate requires a delivery 25–50 ms before the deadline. We score both estimates against the first actual load delivered at or beyond the deadline and learn once. A late packet cannot create an earlier forecast. A break in support clears the fit.

[At equal lead time](tests/GripHistoryStudy.cs), adding the last change reduced mean error from 15.67 to 2.14 points across 45 simulated oscillating grips. With independent loads the error rose from 13.46 to 13.61. In an [extreme reversal](tests/GripRevisionChecks.cs), the estimate reached the physical limit and missed by 98 points. The panel flags clipping. These estimates have no control over either foot.

[Alex’s comparisons](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated changing one input at a time. [Parrotlet foot contact](https://elifesciences.org/articles/46415), [lovebirds landing on a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/) and [human skin strain sensitivity](https://pubmed.ncbi.nlm.nih.gov/15548636/) provide cross-species context. The timing and equations are simulation choices. All checks used isolated geometry.

## Four pulses under a toe

Both toes sent four impulses. Their mean time, spread and counts in each half of a quarter second were identical. Could the timing still tell us which toe would carry more of the next load?

![A has pulses at ticks 20, 110, 170 and 200. B has pulses at 50, 80, 140 and 230. Dashed lines mark five reference times.](grip-pulse-profile.svg)

In a [constructed example](tests/GripPulseProfileChecks.cs), we paired these two patterns with different later loads for 32 windows. We then moved the distinction from between feet to between toes on each foot. Error fell from 10.00 points with counts alone to **0.98** with timing. When the relationship reversed on the next trial, the same history raised error to **19.02**. Breaking contact cleared the association.

**Where did it transfer?** The [foot geometry study](tests/GripHistoryStudy.cs) uses impulses generated by pressure. The table shows mean error across all predictions, including the first. Error is half the sum of absolute differences in the eight load shares, in percentage points. The first row covers 45 grips and 1,305 predictions. Each subsequent row covers 32 grips and 1,888 predictions. We added the last two conditions with a new seed after choosing the filter.

| Load | Earlier forecast | Plus tonic count | Plus tonic timing |
|---|---:|---:|---:|
| Original oscillations | 6.63 | 6.11 | 4.70 |
| Other periods | 2.99 | 2.48 | 2.12 |
| Period changes halfway | 6.77 | 5.89 | 4.00 |
| Two waves | 7.74 | 7.62 | 7.10 |
| Independent samples | 12.28 | 12.39 | 12.40 |
| Random drift | 6.68 | 6.80 | 6.78 |
| Oscillation stops | 3.45 | 3.02 | 2.71 |
| Wave plus noise | 7.13 | 6.97 | 6.91 |
| Abrupt phase changes | 11.64 | 10.80 | 10.27 |

Timing beat the earlier forecast in 30 of 32 grips with abrupt phase changes. It lost in 29 of 32 with random drift. In the [four moving branch paths](tests/GripHistoryBranch.cs) it put **59.22%** on the first foot before the paths diverged, up from 58.28%. That overshot all four outcomes and made every forecast worse. Reading the same impulses left the inputs to the energy, heat and water accounts identical at every millisecond. We have no measured metabolic cost for computing a forecast.

**What changes during a grip?** The [filter](src/GripPulseProfile.cs) divides each impulse from the sustained pressure channel between the two closest dashed lines. A pulse at a boundary moves smoothly between them. Five weights shared across toes learn from later errors. Tying the weights gives the count comparison. The fit retains 50% of earlier evidence per informative update. A second fit retains 95% while learning how much correction to use. The [panel](src/CareReading.cs) shows errors after confirmation. Neither estimate controls movement.

[Alex’s comparisons](https://pubmed.ncbi.nlm.nih.gov/16812572/) motivated the matched examples. Studies of [human fingertip timing](https://pubmed.ncbi.nlm.nih.gov/14730306/), [duck bill touch receptors](https://pmc.ncbi.nlm.nih.gov/articles/PMC9833821/) and [lovebirds landing on a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/) provide comparisons across species. The five times and learning rates are model choices. We tested the public source in isolation.

## Which foot unloads first

The [moving branch comparison](#two-changes-in-load) stopped with 12 impulses in transit after the faster entry in one direction. Including arrivals and relay activity already underway raised the extra input for that path from 15.64 to **42.23 mJ/kg**, assuming no new emissions. Unloading the feet lets the receptors fire again. Then even the **sign** of the difference can change.

**[Two declines with equal area](tests/PressureBranchStudy.cs)** · A begins immediately. B starts later but reaches zero sooner. The open circle is the last observation. Both curves integrate to 8 ms at the original pressure. Their 16 subsequent samples also have identical sums, equivalent to 7.5 at full pressure.

![A falls over 16 ms. B holds for 4 ms and falls over 8 ms. Both reach half pressure at 8 ms.](pressure-fall.svg)

We used the opposite branch direction for this example, with equal pressure across the pads of each foot. At 3,250 ms we gave the more loaded foot A and the other B, then swapped them. Each number is the faster entry minus the slower one after replenishment and evaporation. Positive water means less water lost.

| More loaded foot | Energy input (mJ/kg) | Retained heat (mJ/kg) | Water balance (µg/kg) |
|---|---:|---:|---:|
| A | +44.96 | +28.10 | −2.81 |
| B | −3.62 | −2.26 | +0.23 |

**How often did the sign change?** We tried durations of 4, 16, 32 and 64 ms. Holding for *h* whole milliseconds shortened the decline by *2h*, leaving at least one step. With both branch directions and two distributions under each toe, **41 of 216** swaps reversed the energy ranking. In 31, both differences reached at least 1 mJ/kg in magnitude. In the example direction, spreading the same toe load unevenly across its three pads reduced reversals from 22/54 to 2/54. These are counts on a selected grid.

The [copy of the foot circuit](src/PlantarAfferents.cs) needs a measured endpoint on a complete tick. It carries tissue deformation, queued impulses and local synaptic recovery forward. The [energy calculation](src/HeatWaterBalance.cs) counts activity after both pressures reach zero once, inside the total. [72 direct replays](tests/PressureFallChecks.cs) checked signal timing, energy, heat and water. No projection enters the grip history or changes a movement.

[Alex’s comparisons](https://pubmed.ncbi.nlm.nih.gov/16812572/) in the research behind *The Alex Studies* motivated holding one property constant. [African grey intake data](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) cover days. [Parrotlet landings](https://elifesciences.org/articles/46415), [duck bill recordings](https://pmc.ncbi.nlm.nih.gov/articles/PMC9833821/), [synaptic energy demand](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporative cooling in Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide comparisons. Pressure profiles and metabolic prices are assumptions. The table covers sensory costs alone.

## Two changes in load

The last [timing comparison](#when-the-second-pulse-arrives) found no overall gain in 45 simulated grips. We kept the same foot geometry and loads. This time the observer also knew how each toe’s share had changed over the two preceding intervals. **Error fell in 40 grips, with five ties.** Across all 1,305 forecasts the mean fell from 20.00 to 6.63 percentage points.

[One short memory](src/GripHistory.cs) estimates the next change from the previous two. All eight toes share two fitted coefficients. A second fit combines this estimate with the recent mean and the existing relay forecast. The observer learns from errors only after issuing a forecast. A break in support discards this history. Predicted loads never become sensory samples or motor commands.

**[How far did it transfer?](tests/GripHistoryStudy.cs)** Each new row covers 32 fresh grips and 1,888 forecasts including the start. Lower is better. Error is half the sum of absolute differences in toe shares, in percentage points.

| Simulated load | Relay | Recent mean | Changes alone | Combined |
|---|---:|---:|---:|---:|
| Original 45 grips | 20.00 | 18.47 | 4.07 | 6.63 |
| New periods and phases | 23.20 | 15.44 | 1.84 | 2.99 |
| Period changes halfway | 23.65 | 15.47 | 5.93 | 6.77 |
| Two waves together | 15.23 | 9.76 | 8.77 | 7.74 |
| Independent samples | 15.51 | 11.97 | 14.09 | 12.28 |
| Random drift toward centre | 6.78 | 7.93 | 7.29 | 6.68 |
| Oscillation stops halfway | 11.59 | 7.94 | 2.44 | 3.45 |

The recent mean did better than the combination on independent samples. With drift, the combination lost to the relay forecast in 12 of 32 grips. [Independent checks](tests/GripHistoryChecks.cs) reconstructed 120 estimates. Fits retain 95% of previous informative evidence with a ridge penalty of 0.0001. No period is supplied.

**[Four futures for the same grip](tests/GripHistoryBranch.cs)** · At 3,000 ms the forecast for the first foot was 58.28% at 3,250 ms. A simulated branch engaged at 3,200 ms. Only the final 50 ms are shown. Reversing the faster load shift raised error from 0.35 to 16.20 points.

![One prediction of 58.28% and four outcomes between 42.07% and 57.93%.](grip-history.svg)

For the two upward curves, the faster entry cost an extra 15.64 mJ/kg of input, 9.78 mJ/kg of retained heat and 0.98 µg/kg of water loss in the sensory model. These figures settle work recorded through 3,250 ms. Twelve signals still travelling in the faster case could add later costs. Reading the same slower trace three times left the bill unchanged.

[Alex’s comparison tasks](https://pubmed.ncbi.nlm.nih.gov/16812572/) in the research behind *The Alex Studies* motivated testing new arrangements. [Lovebirds](https://pubmed.ncbi.nlm.nih.gov/40260591/) landed on swinging perches. [Human volunteers](https://pubmed.ncbi.nlm.nih.gov/17989964/) experienced periodic grip loads. The equations and costs are assumptions. We ran the public source separately from the live session.

## When the second pulse arrives

Each toe sent two pulses on each of two channels. All started in the same millisecond. Subtracting falling from rising activity erased both trains. **The second pulses were 28 ms apart between groups.**

![A and B start together. The second pulse shifts the mean from 108.5 to 122.5 ms.](grip-centre.svg)

The [foot circuit](src/PlantarAfferents.cs) averages the times on each channel separately, then gives the two means equal weight. The [observer](src/GripOpposition.cs) compares these times across toes with both signals. A common delay cancels. Other toes keep their original shares. Two histories learn from errors remaining after the count comparison. Only a later valid observation confirms the update.

**[Transfer to a moving branch](tests/GripCentreStudy.cs)** · After 32 synthetic grips, we moved the cue from between feet to within each foot. Two pressure excursions replaced one. The observer predicted a shift of 2.30 percentage points toward the later group at 250 ms. A new section of branch reached the pads at 450 ms. The table shows error at 500 ms, half the sum of absolute differences in toe shares, in percentage points.

| Entry speed | Without mean time | Same association | Reversed association |
|---|---:|---:|---:|
| 1× | 4.77 | 2.46 | 7.07 |
| 5× | 7.93 | 5.63 | 10.23 |

**No overall gain in [45 oscillating load sequences](tests/GripCentreChecks.cs).** Using the application's foot geometry, the cue differed across toes in 258 of 1,305 windows. Four sequences improved and six got worse. Mean error went from 20.0039 to 20.0046 points. The [panel](src/CareReading.cs) reports the comparison. It cannot change a grip.

**Energy, heat and water.** With the association intact, both speeds gave the same counts and the same water reading at 500 ms. Pricing the amount released at recovering synapses gave the slower case an extra 0.595 mJ/kg of input, 0.372 mJ/kg of retained heat and 0.037 µg/kg more water loss after settling existing costs. The calculation excludes future arrivals of 12 impulses in transit. With fixed prices per event, the energy difference vanished.

[Alex’s comparisons](https://pubmed.ncbi.nlm.nih.gov/16812572/) in the research behind *The Alex Studies* motivated changing the arrangement. [Pacific parrotlets](https://pubmed.ncbi.nlm.nih.gov/31385573/) showed surface-dependent toe motion at contact. [Human fingertip recordings](https://pubmed.ncbi.nlm.nih.gov/14730306/) tested first spikes. The mean time rule and metabolic prices are model assumptions. We tested the public source in isolation.

## When the last impulse arrives

A toe leaves the branch. All the signals it sent have arrived. **Can another cell still fire?** In 122 of 512 simulated contacts, a relay fired later. In 11 the minimum starting reserve rose. The electrical drive at a relay can persist after the last arrival.

We [replayed 128 approaches](tests/ContactLimitStudy.cs), 64 at each branch acceleration of 4 and 16 m/s². Each had four versions. We kept touchdown time and the patch of wood fixed, changing the forecast speed across the surface, into it, or both. The common zero in each set is the end of contact and arrivals for all four, located retrospectively.

**Water can give the opposite answer.** For both speeds revised, 32 ms later the difference in water balance had the opposite sign from the final difference in **82 of 128** comparisons. With the same energy input and immediate evaporation it happened in **15**. In 79 pairs the delayed reading pointed the wrong way and the immediate one agreed with the final result. The delay changes when water and heat leave the system.

![Water balance ranking compared with full recovery. Opposite signs in 67, 82, 8 and 0 pairs. Immediate evaporation gives 15 at 32 ms.](contact-limit.svg)

The chart counts a tie if either difference is within 10⁻¹⁰ mg/kg of zero. The first four rows assume a 40 ms respiratory time constant. At 32 ms with only the inward speed revised, the count fell from 57 to 8 with immediate evaporation. For the tangential speed alone it fell from 74 to 9. Reducing the surface samples from 256 to 64 changed three classifications at 32 ms when both speeds changed.

The [new calculation](src/ContactLimit.cs) leaves the result open until every impulse has arrived, all relay drives are safely below threshold for the next step and the foot can cover the remaining work. Each release site then needs less energy each step. The first remaining draw and the minimum power available bound the future reserve requirement. Only 26 traces passed the checks at the cut. All 512 passed 32 ms later. This gives a limiting cost above baseline without assuming when recovery finishes.

[Direct replays](tests/ContactLimitChecks.cs) checked 36 limits over three seconds. Here each extra joule of input yields 0.125 mg of water and eventually costs 0.1875 mg in evaporation, which carries off 2 J per mg. These numbers and delays are assumptions. [African grey data](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=2) measure daily intake. [Parrotlet landings](https://elifesciences.org/articles/46415), [presynaptic ATP use](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporation in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) concern different species and scales. This isolated comparison changes no flight or thirst decisions.

## Two signals under one toe

Pressure moves from one pad to another on the same toe. In the [synthetic grip](tests/GripOppositionStudy.cs) the rising channel fired twice and the falling channel twice. Even their timing matched. Subtracting them erased the entire signal. A quiet toe gave the same reading.

The [pressure circuit](src/PlantarAfferents.cs) now also keeps the smaller of the two pulse counts over 250 ms. This measures activity in both directions. It does not require simultaneous firing. The [observer](src/GripOpposition.cs) compares each toe with the average over eight toes and learns whether the difference explains errors in its [signed forecast](src/GripRelay.cs). A common change supplies no extra evidence.

**Transfer and reversal.** After 32 synthetic grips in which load shifted between feet, we moved the pattern to two toes on each foot. A separate branch section entered contact at 450 ms, after the forecast at 250 ms. At both entry speeds the initial forecast shifted 7.87 percentage points of load toward the more active toes. When the association reversed, this made the first error worse.

![After a reversal, at both entry speeds the model using two histories begins above the signed error and drops below it sooner than the long history alone.](grip-opposition.svg)

The chart shows error at 500 ms in percentage points, half the sum of absolute differences across toe shares. **n** counts earlier confirmed grips since reversal. **S** uses the signed signals, **L** adds the longer history of activity in both directions and **M** learns a mixture of S, L and a shorter history.

| Entry speed | S | First M after reversal | M below S after | L below S after |
|---|---:|---:|---:|---:|
| 1× | 4.77 | 12.63 | 4 updates | 17 updates |
| 5× | 7.93 | 15.79 | 3 updates | 12 updates |

**The cost of a false clue.** In [48 new sequences](tests/GripOppositionChecks.cs) with unrelated pressure changes, M beat S in only 6. Mean error rose from 2.485 to 2.505 points. With a stable link it fell from 6.171 to 2.546. Each sequence used 48 initial observations and 96 scored forecasts.

The fits retain 95% or 75% per informative update, with ridge penalty 1. Negative estimates are clipped and shares normalized before the mixture learns from previously issued forecasts (95% retention, penalty 0.0001 on the two corrections). Only a later valid reading confirms an update. The [panel](src/CareReading.cs) compares the errors for the current grip. These session estimates cannot direct movement.

[Alex’s comparisons](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) from the work behind *The Alex Studies* motivated testing a familiar relationship in a new arrangement. [Pacific parrotlets](https://elifesciences.org/articles/46415) adjusted foot motion to the surface at touchdown. The signal counts, times and learning rates here are simulation results or assumptions. We did not observe a live landing.

## After the last impulse leaves the toe

How much work remains once the toe stops sending new impulses? In 233 of 256 synthetic contacts, impulses were still travelling to the terminals. In **111 contacts**, finishing the calculation raised the minimum energy reserve needed at the start. In 167, a relay cell fired after the cut.

The [continuation](src/ContactTail.cs) copies all 24 endings. Each keeps its own queue, transmitter deficit and recent activity. With no further receptor current or mechanical heat, earlier impulses can still arrive and drive the relays. The [body calculation](src/ContactTrace.cs) carries forward the same power supply and delayed evaporation. It prices a new release as its terminal recovers. The cost of restoring earlier releases excludes signals still in transit.

**Can a late reading change the comparison?** We paired the [original and revised approaches](tests/OnsetStudy.cs) to a moving branch. Each of two accelerations, 4 and 16 m/s², supplied 64 pairs. The revision changes the two entry speeds, contact time and patch of wood. For each pair we found the first millisecond by which both contacts and all receptor firing had ended. We could locate that point only in retrospect.

![Out of 128 pairs the revised minus original difference in net water change reversed sign in 29, 95 and 81 pairs at 32, 128 and 512 ms after the cut.](contact-tail.svg)

Each bar counts pairs where the correction pointed the other way compared with the cut. **R** is minimum starting reserve, **M** metabolic energy, **H** stored heat and **W** net water change. We required opposite signs with both magnitudes above 10⁻¹⁰ J/kg or mg/kg. A reversal in W says which approach left more water. It does not show dehydration.

In pair 134 at 4 m/s² the reserve correction went from +152 to −399 µJ/kg within 32 ms. That result depends on the clock. [Repeating the comparison](tests/ContactTailStudy.cs) with eight shared offsets, 18 pairs showed a reserve reversal at 512 ms at least once and none at every offset. For water those counts were 123 and 24.

**Checks and limits.** Moving each recording to the edge of the 250 ms window and continuing it reproduced the uninterrupted history after removing the extra resting interval. [Separate checks](tests/ContactTailChecks.cs) cover delays up to 30 ms, both feet, three schedules for release costs and a reserve that runs out during the projection.

[African grey data](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=2) cover daily water intake. [Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) were studied for evaporation under heat stress, [Pacific parrotlets](https://elifesciences.org/articles/46415) for gripping at touchdown and [hippocampal synapses](https://pmc.ncbi.nlm.nih.gov/articles/PMC4566209/) for the energy cost of vesicle recycling. The 2–4 ms delays, 40 ms respiratory lag and prices here are assumptions. This isolated calculation sends no signal to flight or grip control.

## One landing on different clocks

A toe touches wood between two readings. In example **119** at 4 m/s², bringing contact forward by 115 µs made the estimated minimum reserve rise at some clock offsets and fall at others. Its mean change was −2 µJ/kg. At individual offsets the change ranged from −1,214 to +1,177 µJ/kg.

**[How we separate the effects](tests/OnsetStudy.cs)**

- **A** predicts first touch assuming the branch centre keeps its initial velocity.
- **B** updates both entry speeds and the patch of wood using the [accelerating branch](src/RoundEntry.cs), but keeps the predicted time.
- **C** also updates first touch time. **C − B** isolates timing. **C − A** includes all three corrections.

![Change in the minimum starting reserve for the same approach at two accelerations across 128 sampling offsets. The dot marks the mean and the line connects sampled extremes.](contact-clock.svg)

Each row spans 128 offsets within one millisecond. The dot marks the mean. Example 119 had the widest timing range in both series. The [clock comparison](src/ContactClock.cs) gives A, B and C the same offset before it subtracts their results. It reruns all 24 endings, synaptic recovery and body accounting separately each time. Averaging the pulses first would lose their order. A failed replay invalidates the comparison. A missing heat reading leaves the other channels available.

**[What held across offsets](tests/DrivenSlipStudy.cs)**

For each acceleration we took every eighth approach from each of eight histories, rotating the starting index to balance the two directions of rotation. Each pressure site used 64 spatial samples. There was no further drive after first touch. We charged the full release cost during recovery and measured energy, stored heat and net water at 250 ms.

| Acceleration | C − A consistent reserve | C − B reserve ± | Arrivals ± | Stored heat ± | Water ± |
|---|---:|---:|---:|---:|---:|
| 4 m/s² | 30 | 64 | 44 | 64 | 64 |
| 16 m/s² | 41 | 64 | 43 | 64 | 63 |

Counts are out of 64 approaches per row. The first count requires the **same strict sign** of the reserve change for C − A at every sampled offset. The remaining columns count approaches with both positive and negative changes for C − B, one channel at a time. We ignored magnitudes up to 10⁻¹⁰ in J/kg or mg/kg. With 32 offsets the first column gave 31 and 43. The denser grid uses `FineCount=128`. Neither grid guarantees a direction between samples. In 14 of 128 approaches the single nominal reading and the 128-offset mean gave opposite signs for the full reserve correction.

[Pacific parrotlets](https://pubmed.ncbi.nlm.nih.gov/31385573/) adjusted toe and claw motion to the surface at contact. [Experiments on synapses](https://pubmed.ncbi.nlm.nih.gov/26126824/) studied ATP use during vesicle recycling. [African grey measurements](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) cover drinking over a day. The millisecond clock and energy costs are modelling choices. This detached calculation cannot diagnose a live landing or change a grip.

## After the last release

Changing **when** a synapse uses energy changed the estimated reserve needed for the same landing. In pair 10, correcting both entry speeds reduced the required reserve by 111 µJ/kg if all the release cost fell at arrival. When the cost followed terminal recovery, the correction increased it by 90 µJ/kg. Shifting both approaches by a quarter of a millisecond removed that reversal.

![Change in minimum starting reserve after correcting the two speeds. The share charged during recovery rises from 0% to 100%. The differences go from negative to positive in examples 10 and 42.](terminal-cost.svg)

**[What the timing changes](src/ContactTrace.cs)**

Two pressure sites and two traction pathways supply 24 endings. Each [terminal](src/ShearTrace.cs) recovers according to its own earlier arrivals. In each millisecond, the amount restored equals the opening shortfall plus new release minus the closing shortfall. The model can now assign a fraction of the release cost to that restoration. A new arrival can accelerate subsequent recovery. It cannot change recovery earlier in the same interval.

At 250 ms, work still due at the terminals and energy already drawn from the foot reserve are separate quantities. Only the latter has already contributed heat. The [body calculation](src/HeatWaterBalance.cs) tracks oxygen use, stored heat and delayed evaporation together. In the 4 m/s² series, assigning all release cost to recovery left an average of 0.713 mJ/kg of work still to come. Once that work, reserve replenishment and evaporation were included, all three totals agreed across the three schedules within 10⁻¹⁰ in J/kg and mg/kg.

**[How often the comparison reversed](tests/ContactRefillStudy.cs)**

We repeated [the moving branch comparison](#two-speeds-at-first-touch) with 512 forecast and revised pairs per acceleration. We kept the impulses, release weights and mechanical heat for each approach fixed. Counts show how often the revision changed sign compared with charging at arrival. Both magnitudes had to exceed 10⁻¹⁰ in J/kg or mg/kg. The figure selects the strongest reserve reversal in each series by the smaller absolute change on either side.

| Acceleration | Cost during recovery | Minimum reserve | Metabolic input | Stored heat | Net water |
|---|---:|---:|---:|---:|---:|
| 4 m/s² | 50% | 12 | 29 | 12 | 47 |
| 4 m/s² | 100% | 17 | 62 | 15 | 101 |
| 16 m/s² | 50% | 5 | 32 | 1 | 81 |
| 16 m/s² | 100% | 12 | 63 | 4 | 165 |

At full deferral, 27 of 29 reserve reversals also appeared at 64 instead of 256 spatial samples per site. **None** appeared in the same direction at all four time offsets (0, 0.25, 0.50 and 0.75 ms). The comparison is sensitive to the sampling clock. [An independent reconstruction](tests/ContactRefillChecks.cs) from arrival times checked 16,000 steps per schedule.

[African grey data](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) describe daily drinking. [Pacific parrotlets](https://elifesciences.org/articles/46415) provide the comparison for contact with a perch. [Hippocampal neurons](https://pmc.ncbi.nlm.nih.gov/articles/PMC4566209/) show an energy requirement for vesicle recycling. [Cerebellar recordings](https://www.jneurosci.org/content/jneuro/18/16/6147.full.pdf) address recovery of synaptic transmission. We link the two processes by assumption. Their timing and energy shares in the foot of an African grey remain unknown. This isolated comparison leaves flight, grip and behaviour unchanged.

## Two speeds at first touch

At 250 ms, adding the effects of two speed changes predicted **791 µJ/kg more** stored heat. Updating the two speeds together gave **838 µJ/kg less**. This was the largest reversal at 4 m/s² when ranked by the smaller absolute change on either side. It survived all four shifts of the contact clock.

![Example 313. The separate changes are −59.14 and +850.20 µJ/kg. Together the change is −837.91.](entry-heat.svg)

**[Four versions of the same approach](tests/DrivenSlipStudy.cs)**

We first predicted contact with a round branch moving at constant speed. We then let the branch accelerate, reversing its acceleration after 3 ms. From the new entry we took the relative speed into the surface (N), along it (T), or both (N, T). Each change is measured against the original forecast. N + T adds the two separate changes. Contact time, wood patch and prior sensory gain stay fixed. The branch moves freely after contact.

**[Where the difference came from](tests/ImpactHeatStudy.cs)**

In example 313, even after replenishment and delayed evaporation, the separate changes summed to +686 µJ/kg and the joint update gave −738 µJ/kg. The pressure pathways used 2.279 mJ/kg less metabolic energy than the sum predicted. That accounts for the discrepancy in stored heat and the additional 142.4 ng/kg in net water balance under the assumed costs. The traction pathways and sliding contributed no discrepancy here. Normal impact heat cancels in this comparison because it depends on N alone.

| Acceleration | Opposite signs at 250 ms | Same reversal at both resolutions | Same reversal at all four times | Opposite signs after replenishment and evaporation |
|---|---:|---:|---:|---:|
| 4 m/s² | 25 / 512 | 21 | 3 | 21 / 512 |
| 16 m/s² | 43 / 512 | 39 | 16 | 41 / 512 |

The main comparison uses 256 samples per pressure site. We also used 64 samples, and separately shifted the four versions together by 0, 0.25, 0.5 and 0.75 ms at 256 samples. Most reversals depended on timing. The last column counts all 512 cases independently.

**[Energy at the foot](src/ContactTrace.cs)**

The optional heat input tracks irreversible compression work up to the current millisecond. Recoil returns elastic energy. We assigned a quarter of normal loss and a quarter of sliding loss to the foot. Including normal heat changed the sign of the joint update relative to accounting for signals and sliding alone in 85 and 50 cases respectively. It caused no extra firing or evaporation. A [separate calculation](tests/ImpactHeatChecks.cs) from relative kinetic energy agreed within 3 × 10⁻¹⁷ J/kg at 32,000 boundaries, including 43 contacts cut short during compression.

[African grey data](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) describe daily water intake. [Pacific parrotlet landings](https://elifesciences.org/articles/46415) inform the friction question. [Two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide a comparison for evaporation. The heat fractions and neural costs are model assumptions. These isolated calculations cannot diagnose a live landing. No flight or grip decisions changed.

## Heat from a sliding toe

Two landings can produce the same counts of nerve impulses every millisecond and give different changes in stored heat for the whole body. In **181 of 512 pairs** at 4 m/s², the summed emissions, arrivals, relay pulses and release weights agreed at every step. The predicted heat still differed when we assigned a quarter of sliding loss to the foot.

![Pair 14. The horizontal axis gives the fraction of sliding energy entering the foot. The vertical axis gives the change in stored heat. It crosses zero near 13.30%.](sliding-heat.svg)

**Pair 14.** At 250 ms the updated approach stored 28.95 µJ/kg less heat in the calculation with signalling alone. Its net water balance was 14.48 ng/kg lower. Total metabolic input was equal. A quarter of the extra frictional loss added 54.44 µJ/kg, bringing the difference to **+25.49 µJ/kg**. The water difference stayed the same. We ranked the reversals by the smaller of the two absolute differences. Pair 14 ranked first in this series. The crossover belongs to this pair.

**[What changes at contact](src/DrivenSlip.cs)**

We integrate friction times relative sliding speed separately over each direction of travel. Static traction can stimulate the endings while adding zero sliding heat. [The contact calculation](src/ContactTrace.cs) subtracts the chosen inward heat from outward dry exchange on the same millisecond clock as the sensory reserve. It counts only the elapsed part of a contact. No extra oxygen, water loss or change in firing follows from this heat input. Normal impact loss is held separate.

**[A change in entry speed](tests/SlidingHeatStudy.cs)**

We replaced only the predicted tangential speed with the value from an [accelerating round branch](tests/DrivenSlipStudy.cs). Normal motion, contact time, wood patch and prior sensory gain stayed fixed. The branch moved freely after touch. Each row gives the number of times the change in stored heat at 250 ms switched sign relative to the calculation with zero transfer. We used 256 samples per pressure site. The last column requires the same reversal at 64 samples.

| Approach acceleration | 10% transfer | 25% | 50% | 100% | 25% at both resolutions |
|---|---:|---:|---:|---:|---:|
| 4 m/s² | 12 / 512 | 20 | 29 | 37 | 18 |
| 16 m/s² | 20 / 512 | 25 | 31 | 42 | 25 |

The transfer fraction is unknown. The 25% comparison replays both budgets. The other shares use the linear contribution of sliding heat. At 4 m/s², just 7 of the 20 reversals had changes of at least 10 µJ/kg on both sides. Only 4 retained the same opposing signs after the remaining reserve and respiratory costs were included. [Mechanical work and accumulated heat](tests/SlidingHeatChecks.cs) agreed with independent sums across 24,000 time steps, including 30 incomplete slides.

[Pacific parrotlet landings](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) inform the friction question. [African grey measurements](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) describe daily water intake. [Two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/) were studied for evaporative cooling in heat. None gives a toe heat fraction or sensory cost for Jako. This isolated comparison estimates energy per body mass. It supplies no temperature or flight command.

## Two senses sharing one reserve

When a toe holds still, keeping the pull on the branch can either raise or lower the initial energy reserve the model needs. In **58 of 459 holds**, adding the same pressure signals to both sides of the comparison reversed the direction of that change. 44 reversals remained when we required **both** changes to reach 0.01 mJ/kg. That threshold is a check on scale.

![Traction alone predicts a decrease. Counting pressure as well predicts an increase.](contact-reserve.svg)

In pair 384 at 4 m/s², the traction pathways alone (T) gave a drop from 2.617 to 2.403 mJ/kg. Including pressure (P + T) gave a rise from 8.683 to 9.192 mJ/kg. For illustration we ranked the reversals by the smaller of the two absolute changes and show the highest-ranked pair.

**[What the model adds](src/ContactTrace.cs)**

Two sites respond to changes in pressure contrast. Two other pathways respond to tangential strain and its rate of change. Their 24 simulated nerve endings keep separate membranes, conduction delays and release histories. Every millisecond, the account adds the costs of emissions, arrivals, transmitter release and relay pulses before testing the available stock. Earlier activity can raise the power available for replenishment. The current tick can only repay earlier debt. The calculation runs outside Jako’s flight and grip control.

**[Two comparisons](tests/ContactSupplyStudy.cs)**

The first comparison updates only the normal and tangential components of the toe’s velocity relative to a moving branch at first touch. Contact time, patch of wood and subsequent free motion law stay fixed. We compare pressure alone with all four pathways. The second keeps the pressure history and sliding distance identical. The pull stops at the beginning or end of the hold. Here we compare traction alone with all four pathways. Each row counts opposite signs for the change in minimum starting reserve.

| Comparison | Approach acceleration | Opposite signs at 256 points per site | Same reversal at 64 and 256 | Both changes ≥ 0.01 mJ/kg at 256 |
|---|---:|---:|---:|---:|
| Entry speed | 4 m/s² | 21 / 512 | 19 | 13 |
| Hold | 4 m/s² | 58 / 459 | 58 | 44 |
| Entry speed | 16 m/s² | 31 / 512 | 29 | 25 |
| Hold | 16 m/s² | 26 / 393 | 26 | 21 |

**Timing matters.** With full replenishment power throughout, we found 2 reversals in the 459 holds at 4 m/s² and 16 in the 393 holds at 16 m/s². At 64 points per site, one of the two and all 16 recurred. The activity-dependent version starts at 25% of maximum and responds over 32 ms. In the 4 m/s² series at 250 ms, the traction-only and combined estimates of the effect of the pull differed on average by 0.0914 mJ/kg of input, 0.0208 mJ/kg of stored heat and 10.41 ng/kg of water in absolute terms. After full replenishment and evaporation, both methods gave the same **difference** between holds. The four pathways still cost more whenever the pressure sites fired.

[Independent sums](tests/ContactSupplyChecks.cs) checked 16,000 milliseconds, including 65 with costs from both groups and 16 runs with impulses still in transit at the cutoff. [Pacific parrotlet landings](https://elifesciences.org/articles/46415) informed the contact geometry. [Mouse nerve terminals](https://pmc.ncbi.nlm.nih.gov/articles/PMC12415541/) showed activity-related changes in ATP. [African grey measurements](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) describe daily drinking and [two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide whole-body cooling data. The common reserve, gains, costs and timescales are model assumptions.

## Traction without sliding

The toe stopped on the same patch of wood in two simulations. The signal from pressure across the surface was identical. Yet the endings sensitive to tissue strain sent **three additional impulses** in one case. The last arrived 8 ms after separation.

![Both toes slide 0.315 mm. Only B still carries 3 N/kg of shear during the hold. Its strain impulses arrive at 16, 20 and 28 ms.](hold-shear.svg)

**[One matched pair](tests/HoldWaveStudy.cs).** In A the external pull stops when the toe stops sliding at 7.88 ms. In B it continues until 17.50 ms, the last moment friction can keep the toe and surface together. Both contacts end at 20 ms. The two impulses from the separate strain rate pathway arrive at 10 ms in both cases. White lines show identical forces. The arrows show arrivals from the strain pathway alone.

**[How the force reaches the endings](src/ShearWave.cs).** While sliding, the tangential force follows the normal load with the sign of slip. During a hold it balances the imposed acceleration after accounting for translation and rotation. [Removing the pull at either boundary](src/DrivenSlip.cs) leaves the same slip and frictional loss. We integrate both directions of tissue response within each millisecond. Neither the speed nor the boundary times are inputs to the nerve endings.

**[Replaying the previous approaches](tests/DrivenSlipStudy.cs).** The table counts contacts with a difference in which impulses arrived or when. We shifted the sampling clock by 0, 0.25, 0.5 and 0.75 ms. Each column counts the same simulated contacts. In the last column the pull continues past the hold, isolating the [late slip](#when-the-branch-keeps-accelerating) from the load during the hold.

| Approach acceleration | Holds | A vs B at original timing | A vs B at all four timings | Late slip at all four timings |
|---|---:|---:|---:|---:|
| 4 m/s² | 459 | 163 | 145 | 1 |
| 16 m/s² | 393 | 297 | 287 | 90 |

At 4 m/s² the two hold conditions differed in 680 of 1,836 replays. Only 96 had different relay pulses. After refill and evaporation, mean absolute differences across all replays were 0.146 mJ/kg in energy input, 0.091 mJ/kg in stored heat and 9.12 ng/kg in water. These estimates count the two shear pathways separately from the pressure experiment.

[An independent momentum calculation](tests/HoldWaveChecks.cs) reproduced 768 membrane comparisons within 6 × 10⁻⁸ in normalized drive. [Pacific parrotlet landings](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) informed the friction question. [Human fingertip recordings](https://pmc.ncbi.nlm.nih.gov/articles/PMC6763843/) provide comparative evidence for directional sensitivity. [African grey data](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) measure daily water intake. The sensory gains, delays and costs are assumptions. This calculation runs separately from flight and grip control.

## When the branch keeps accelerating

The toe stopped sliding, held briefly and slipped again as the normal force fell. **In 459 simulated contacts that last movement changed no nerve impulse arrivals.** Continuing the same drive from first touch, however, changed arrivals in 435 of 512 comparisons. When the branch accelerates matters.

**[After first touch](src/DrivenSlip.cs).** In the [round branch geometry](src/RoundEntry.cs) the centre reverses its acceleration after 3 ms. At contact we compare a freely moving branch with one still pulled along the local tangent. Both start with the same velocity, surface position, spin and normal load history. The largest opposing force is friction coefficient times normal force. Once relative speed reaches zero, contact holds for as long as that force can sustain the imposed acceleration. The [pressure calculation](src/SurfaceBands.cs) follows every stretch of travel, including returns across the same strip of wood. We keep the tangent plane fixed and omit active toe flexion.

**[Two comparisons](tests/DrivenSlipStudy.cs).** Each row uses 512 approaches, 256 points per pressure site and the same previously learned relay gain within a pair. The first column gives the magnitude of the approach acceleration before projection onto the tangent. The next three compare continued drive with free motion. The last column isolates late slip by switching off the drive only once a hold begins.

| Acceleration | Different impulse arrivals | Reversed relay timing signal | Mean absolute change in signalling input | Late slip changed arrivals |
|---|---:|---:|---:|---:|
| 4 m/s² | 435 | 79 | 1.436 mJ/kg | 0 of 459 |
| 16 m/s² | 483 | 90 | 2.361 mJ/kg | 3 of 393 |

At 4 m/s² the late slip averaged 0.127 µm. At 16 m/s² it averaged 6.35 µm. Only two of the three changed arrival records also changed at 64 points per site. Late slip alone never changed the sign of the relay signal at either resolution. The larger comparison at 4 m/s² changed stored heat by 0.898 mJ/kg and water by 89.8 ng/kg on average in absolute terms after replenishment and evaporation. These figures follow from the assumed signalling costs. Frictional loss is accounted for separately.

[An independent integration](tests/DrivenSlipChecks.cs) used 32,768 time steps per contact. Across 256 contacts the largest sampled position discrepancy was below 8 × 10⁻¹² m. This checks the calculation. [Pacific parrotlets](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) adjusted their toes and claws to the landing surface. [African grey measurements](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) cover daily water intake. Neither study sets the acceleration, sensory thresholds or costs here. This model runs separately from flight and grip control.

## When the second foot touches down

We moved the second foot’s entire signal history three milliseconds later. Each ending sent the same impulses, with the same releases and relay pulses. Yet the larger of the two minimum starting reserves **fell in 130 pairs, rose in 54 and stayed the same in 72**. With separate supplies, the required reserves stayed the same in all 256 pairs.

**[How power is shared](src/RefillPower.cs).** In this model each foot has its own energy store. Both start with equal shares of the power available for replenishment. Every millisecond, each foot reserves enough capacity for its existing deficit at its current activity level, up to its own allocation. Half the unused capacity becomes available to the other foot, which applies its own activity level. Both calculations use the same opening state. A new pulse can only recruit more power for a later tick.

**[Sliding contacts](tests/TwoFootSupplyStudy.cs).** We placed two independent local loads on moving round supports. We kept the gain learned on earlier contacts fixed. The table compares each delay with simultaneous contact at 64 spatial samples per site. The three counts refer to the larger reserve. The last three columns are mean differences at the end of 250 ms.

| Delay | Lower | Unchanged | Higher | Input (mJ/kg) | Stored heat (mJ/kg) | Water (ng/kg) |
|---|---:|---:|---:|---:|---:|---:|
| 1 ms | 119 | 83 | 54 | −0.0346 | +0.0096 | +4.78 |
| 3 ms | 130 | 72 | 54 | −0.0811 | +0.0243 | +12.17 |
| 6 ms | 131 | 71 | 54 | −0.1371 | +0.0440 | +21.98 |
| 17 ms | 133 | 69 | 54 | −0.2818 | +0.1087 | +54.33 |
| 41 ms | 185 | 48 | 23 | −0.6701 | +0.2606 | +130.30 |

At 3 ms, 205 pairs still owed energy. Later replenishment also delayed evaporation. The model retained more heat and water at the cutoff. With these coefficients the difference in J/kg equals twice the difference in mg/kg. Both differences vanish once replenishment and evaporation finish. At 256 spatial samples the three counts for 3 ms were identical, although two individual pairs changed category.

**A second comparison.** Starting from the 3 ms forecast, we changed the second support’s velocity during approach. The first foot’s signal history stayed fixed. Its required stock changed in 41 of 256 pairs with sharing and in none without. Updating only entry velocities produced 13 changes, only contact time 26 and only the patch of wood 23. These effects overlap. [Independent calculations](tests/TwoFootSupplyChecks.cs) checked 12,000 steps and 816 forecasts of time until both feet refill if no new signals arrive.

[Pacific parrotlets](https://elifesciences.org/articles/46415) touched down with the two feet a few milliseconds apart. [Mouse recordings](https://pmc.ncbi.nlm.nih.gov/articles/PMC12415541/) measured ATP at nerve terminals during activity. [African grey data](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) describe daily drinking and [two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide whole-body evaporation data. The delays, sharing rule and costs here are assumptions. This [separate calculation](src/ShearTrace.cs) leaves Jako’s landing and grip unchanged.

## Which patch of the branch meets the toe

The foot slid the same distance in the same direction. Only the starting patch of wood under the toe changed. In **43 of 512** simulated contacts the [timing signal comparing relay pulses at two sites](src/RelayOrder.cs) reversed. This is a reason to keep the surface coordinate when updating a landing forecast. A reversal alone cannot establish that the foot changed direction.

**[Finding first touch](src/RoundEntry.cs).** In a cross section of a round branch, the toe moves at constant velocity. The centre of the branch accelerates and reverses its acceleration after 3 ms. The rim moves at +0.06 or −0.06 m/s relative to the centre. We split the 10 ms approach at every radial turning point and find the first inward crossing. This catches contact even when both endpoint samples are clear. At entry we resolve the relative velocity along the normal and tangent. The material coordinate advances by the radius times the change in angle, less rim travel. The [impact model](src/ObliqueContact.cs) then uses the tangent plane at first touch. It omits subsequent curvature and active grasping.

**[What the forecast missed](tests/RoundEntryStudy.cs).** The forecast used a constant centre velocity. We replayed the updated impact twice, once retaining the forecast material coordinate and once updating it. The two replays share the same impact time, velocities and forces. The pattern repeats 64 times around the branch, every 1.35 mm. Two pressure sites 0.25 mm apart feed twelve simulated nerve endings. Their [relay gain](tests/SiteGainStudy.cs) came from earlier contacts and stayed fixed during each comparison.

| Acceleration magnitude | Mean absolute timing shift | Mean absolute surface shift | Arrival pattern changed | Order signal changed | Reversed sign |
|---|---:|---:|---:|---:|---:|
| 0.4 m/s² | 9.16 μs | 2.49 μm | 170 | 17 | 9 |
| 4 m/s² | 91.63 μs | 24.90 μm | 420 | 113 | 43 |

Each row covers 512 pairs at 256 spatial samples per site. At 4 m/s² the mean absolute changes in normal and tangential speed were 2.14 and 2.29 mm/s. The timing shift compares the two trajectories. The last three columns isolate the surface shift. Changes include a signal appearing or disappearing. With 4 m/s², keeping the old patch masked 76 differences from the forecast, introduced 23 and gave a third result in 14 cases.

At 64 samples per site and 4 m/s² we also changed one quantity at a time from the original forecast. Updating velocities alone changed 89 order signals, time alone 30 and material coordinate alone 115. Updating all three changed 151. These effects overlap.

**[Resolution matters](src/SurfaceBands.cs).** In the second row, 8, 64 and 256 samples per site yielded 123, 118 and 113 changes respectively. All **43 reversals** at 256 points also appeared with the same signs at 64 points. In the first row just 7 of 9 persisted. [Independent checks](tests/RoundEntryChecks.cs) reconstructed 4,096 entries from known points of contact and verified that surface speed relative to the toe joins continuously to the sliding calculation.

**[Cost of signalling](src/RefillPower.cs).** In the second row the minimum initial reserve differed by at least 0.1 mJ/kg in 318 pairs. After refill and evaporation, mean absolute differences were 0.809 mJ/kg in input, 0.506 mJ/kg in retained heat and 50.55 ng/kg in water. These follow from the same assumed conversion factors. Mechanical losses were identical within each pair.

[Lovebirds on a swinging perch](https://pubmed.ncbi.nlm.nih.gov/40260591/) and [Pacific parrotlets on different surfaces](https://elifesciences.org/articles/46415) motivate separate measurements of approach and contact. [Alex’s transfer experiments](https://pubmed.ncbi.nlm.nih.gov/1935007/) inspired the use of earlier experience on new examples. No African grey measurements calibrate these bands, accelerations or nerve responses. All trajectories are synthetic and separate from flight control.

## When the foot refills its reserve

A foot that receives the same average power can still need a larger energy reserve. In [1,534 of 1,536 comparisons](tests/RefillPowerStudy.cs), power that followed earlier nerve activity with a 32 ms time constant required less initial stock than a constant supply with the same mean offer. In **all 1,536**, the next-tick response needed less stock than the 32 ms response.

We repeated [512 pairs of sliding contacts](tests/RecontactChecks.cs) at each approach spacing on a simulated moving branch. Both sites on one foot shared a reserve. Every supply calculation received the same impulses and releases for a given pair. The table shows the mean minimum initial reserve in mJ/kg. The last column counts records still short at 250 ms.

| Spacing | Always full power | Next tick | 32 ms response | Constant at the mean of the 32 ms offer | Short at next tick / 32 ms setting |
|---|---:|---:|---:|---:|---:|
| 32 ms | 4.510 | 7.342 | 10.011 | 11.580 | 58 / 58 |
| 64 ms | 3.633 | 5.011 | 6.861 | 8.056 | 41 / 45 |
| 128 ms | 3.597 | 4.156 | 5.789 | 6.096 | 187 / 214 |

**[One millisecond at a time](src/RefillPower.cs).** Each draw needs stock already present. Only an earlier deficit can be refilled. Power starts at 25%. A draw of 0.275 mJ/kg or more sets a target of 100%, with proportionally smaller increases below that. The response moves towards the target for the following tick, either in one step or with a 32 ms time constant. Only used power enters the energy balance. The constant comparison needs the full 250 ms record. [Independent sums](tests/RefillPowerChecks.cs) checked 10,500 steps and 672 estimates of time to full stock if no further draws occur.

**A change after the forecast.** At 32 ms approach spacing, a change in the second approach shifted the required reserve by at least 0.1 mJ/kg in 31 of 512 pairs under the 32 ms response. Replaying speed and arrival time separately, speed alone crossed that threshold in 12 of the 31, timing alone in another 12, either in three and only the combination in four. Seven further changes cancelled enough to fall below threshold. At 128 ms spacing, replenishment after the cutoff would take another 6.74 ms on average, including cases already full, assuming no new draws.

At 128 ms spacing, the slower response used 0.165 mJ/kg less by the cutoff, yet retained 0.252 mJ/kg more heat and 126 ng/kg more water on average. Removing only extra evaporation reversed both differences (−0.041 mJ/kg and −21 ng/kg). With our coefficients the heat difference in J/kg equals twice the water difference in mg/kg. They give a single consistency check. Once the reserve and delayed evaporation settle, both schedules have the same total cost.

[Mouse synapses](https://pubmed.ncbi.nlm.nih.gov/40916622/) show that presynaptic ATP can fall during activity. [Mulga parrots and galahs](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide whole-body data on metabolism and evaporation under heat. The power limits, event costs and time constants here are simulation assumptions. We have no corresponding African grey toe measurements. The comparison runs separately from flight and grip control.

## What the first touch leaves behind

In **508 of 512** simulated slides, all twelve nerve endings received the same impulses at the same times during a second readout as during an isolated contact. In **222** of those matches the relay order signal changed. It disappeared 150 times, appeared 30 times and reversed 42 times. A previous touch alone produced no relay spikes in those 222 readouts.

**[How we separated the two touches](tests/RecontactChecks.cs).** Two pressure profiles began at the same material phase on a moving support. We kept [gain learned earlier](tests/SiteGainStudy.cs) fixed. The second approach could change speed and contact time after the forecast. At the second approach boundary only the [order comparison](src/RelayOrder.cs) started afresh. We compared each ending at every millisecond through the end of the 250 ms record. The first paragraph describes the 128 ms row. These are imposed loads in separate geometry, with no flight or grip commands.

| Approach spacing | Matching arrivals | Order changed | Change reproduced by release alone | Matches on rolling without slip | Order changed on rolling |
|---|---:|---:|---:|---:|---:|
| 32 ms | 0 | — | — | 0 | — |
| 64 ms | 143 | 77 | 75 | 177 | 20 |
| 128 ms | 508 | 222 | 222 | 509 | 74 |

**[Where the history persisted](src/ShearTrace.cs).** Each terminal releases a quarter of its available pool. In the new comparison its earlier arrivals accelerate recovery. A local activity trace decays over 40 ms and each unit increases the baseline recovery rate (1/80 ms⁻¹) by 25%. We replayed the second interval’s release amounts into fresh relay cells. At 128 ms this reproduced every changed sign, including transitions through zero. On rolling, all 74 changes removed a signal despite identical arrivals. At 32 ms the first slide alone still gave an order signal in 60 cases. No matched comparison was possible.

**Two distinct comparisons.** The 222 changes compare two contacts with the second contact alone, using activity-dependent recovery in both. Keeping both contacts and switching from fixed to activity-dependent recovery reversed just 14 of the 512 sliding signals at 128 ms. Neither sign identifies slip reliably. The comparison runs separately from Jako’s normal sensing.

**Speed and cost.** With the first load held fixed at 128 ms spacing, speed alone explained three changes from forecast, timing alone one and the two together one more. Across all 512 pairs of slides the new recovery law raised mean refill input from 20.983 to 21.036 mJ/kg. Once delayed evaporation settled, the model retained an extra 0.033 mJ/kg of heat and lost an extra 3.31 ng/kg of water. Each calculation pays for one pathway once. [Independent sums](tests/SiteDiversityChecks.cs) verified 36,000 activity-dependent channel steps.

[Alex’s transfer of size judgments](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivated testing a learned quantity under changed conditions. [Pacific parrotlets](https://elifesciences.org/articles/46415) adjusted foot contact to the surface. [Rat cerebellar synapses](https://pmc.ncbi.nlm.nih.gov/articles/PMC6793194/) showed a calcium-sensitive component of recovery. [Presynaptic energy use](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporative cooling in Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide separate comparisons. The activity trace, timings and costs are simulation assumptions. We have no calibration for African grey toes.

## Three fibres with the same mean delay

The foot slid the same way twice. The timing signal changed direction. In **41 of 71 reversals** with delays of 4, 2 and 3 ms, even the total energy bill stayed the same. Counting spikes or measuring the total cost would miss these changes.

**[What changed](src/ShearTrace.cs).** Three endings with sensitivities 12, 24 and 36 can now have different [conduction times](src/PlantarAfferents.cs). Each keeps its own queue and release history. Both sites and both polarities use the same assignment. The normal observation path retains 3 ms throughout. Only the detached comparison varies these times.

**[Moving branch](tests/FibreDelayStudy.cs).** We froze the [previously learned gain](tests/SiteGainStudy.cs) in each of 16 runs. Each row repeats the same 1,024 slides and 1,024 rolling contacts without slip on a 1.35 mm pattern. We read the order of relay spikes at 250 ms. Aligned and opposite refer to sliding. The remaining cases have zero score. Reversals count changes from one nonzero sign to the other relative to 3 / 3 / 3. Either sign counts in the rolling control. Peak is the mean minimum local energy reserve needed for a slide.

| Delay by sensitivity (ms) | Aligned | Opposite | Reversals | Unchanged cost among reversals | Signal without slip | Peak (mJ/kg) |
|---|---:|---:|---:|---:|---:|---:|
| 3 / 3 / 3 | 476 | 231 | 0 | 0 | 249 | 3.552 |
| 4 / 4 / 4 | 476 | 231 | 0 | 0 | 249 | 3.371 |
| 2 / 3 / 4 | 519 | 261 | 47 | 38 | 252 | 3.610 |
| 2 / 4 / 3 | 509 | 201 | 32 | 28 | 222 | 3.470 |
| 3 / 2 / 4 | 478 | 227 | 27 | 16 | 277 | 3.563 |
| 3 / 4 / 2 | 461 | 213 | 52 | 22 | 193 | 3.489 |
| 4 / 2 / 3 | 453 | 331 | 71 | 41 | 252 | 3.635 |
| 4 / 3 / 2 | 443 | 268 | 62 | 33 | 222 | 3.550 |

**When the energy is needed.** Delaying all three fibres by 1 ms preserved every final sign. Aligned signals before separation fell from 249 to 184. Emission costs stayed at their original times while arrival costs moved. In 888 slides the required reserve fell, in 35 it rose. We independently summed every interval between draws, allowing replenishment only on intervening ticks. After refill and evaporation, both uniform layouts averaged 10.740 mJ/kg of extra input, 6.713 mJ/kg of stored heat and 671 ng/kg of net water loss. The model charges by event and released amount. It assigns no cost to axon length.

**Changes after the forecast.** For 2 / 3 / 4 the final sign changed in 22 approaches including transitions through zero. In four, changing only entry speed sufficed and changing only contact time did not. The reverse held in eleven. Either change alone shifted the sign in five. Two required both together. In three further approaches combining the changes hid a difference seen separately. These comparisons leave the flight path and grip untouched.

[Independent histories](tests/FibreDelayChecks.cs) reproduced 72,000 channel steps. [Alex’s transfer of size judgments](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivated changing conditions. [Pacific parrotlet landings](https://elifesciences.org/articles/46415), [chicken ankle afferents](https://pubmed.ncbi.nlm.nih.gov/1436491/), [synaptic energy use](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporative cooling in Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide separate comparisons. The delays, their assignment to sensitivity and the costs are simulation assumptions. We have no calibration for African grey toes.

## When a quieter relay hides an error

An apparently better result on the [rolling branch](#which-part-of-the-toe-fired-first) had a cost. With three equally sensitive endings, 5,712 contacts showed an order signal despite zero slip. Spreading their sensitivities cut that to 432. In all **6,912** remaining rolling contacts, at least one of the two sites sent no relay pulse at all.

**[Where the signal changed](tests/SiteDiversityStudy.cs).** Three endings per site and polarity share the same total input gain. Each has its own voltage, delay and release history. They [converge on one relay](src/ShearTrace.cs). At 1 mm surface pitch we used 7,344 sliding contacts and 7,344 rolling controls per row. The first four counts cover sliding. We compared the [order](src/RelayOrder.cs) of released amounts with the order of relay spikes over 250 ms. A tie can also occur with two active sites.

| Gains | Release aligned | Relay aligned | Relay opposite | A site silent | Nonzero on rolling |
|---|---:|---:|---:|---:|---:|
| 24 / 24 / 24 | 7216 | 7216 | 124 | 4 | 5712 |
| 18 / 24 / 30 | 7344 | 5780 | 108 | 1408 | 3024 |
| 12 / 24 / 36 | 7344 | 2492 | 176 | 4624 | 432 |

**[Learning from activity alone](src/RelayGain.cs).** Across 16 runs we estimated relay spikes per unit of release over 64 contacts with identical sensitivities. We repeated the loads four times with the widest spread. Every 16 completed contacts, expected and actual relay counts E and A multiplied the next gain by exp(0.25 × (E − A)/(E + A)), bounded to 0.5–2. No direction labels entered. Mean gain reached 1.202. Repeating the original sensitivities kept the final gain within 0.002 of one.

**[New surface and approach speeds](tests/SiteGainStudy.cs).** We froze each learned gain and compared it with a fixed gain of one on exactly the same new contacts. Both used the widest spread, a 1.35 mm pitch and new starting positions. Of 1,024 slides, aligned readings rose from 458 to 476 but opposite readings jumped from **34 to 231**. In 1,024 rolling controls false signals rose from 137 to 249. This rules out using restored activity alone as evidence of a more reliable grip. The comparison runs separately from flight and actions.

After refill and evaporation, mean extra input per slide rose from 10.524 to 10.740 mJ/kg, stored heat from 6.577 to 6.713 mJ/kg and water loss from 658 to 671 ng/kg. The model charges for events and release, with no separate price for amplification. An [independent calculation](tests/SiteDiversityChecks.cs) reproduced 24,000 channel steps. [Alex’s transfer of size judgments](https://pubmed.ncbi.nlm.nih.gov/1935007/) inspired the new conditions. [Duck bill afferents](https://pubmed.ncbi.nlm.nih.gov/29109250/), [synaptic scaling in cortical cultures](https://pubmed.ncbi.nlm.nih.gov/9495341/), [synaptic energy](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [parrot cooling](https://pubmed.ncbi.nlm.nih.gov/29440360/) motivate separate questions. Gains, costs and training intervals are numerical assumptions without African grey calibration.

## Which part of the toe fired first

**A delay can appear without sliding.** With a 1 mm surface pattern, different parts of a simulated toe signalled in sequence in 5,712 of 7,344 rolling contacts without slip. The pressure differences at the two sites followed the same time course at different amplitudes. The order score was zero before the spike thresholds. The two sites could cross threshold at different times.

The [new observer](src/RelayOrder.cs) compares two [pressure contrasts](#what-changes-under-the-toe) 0.25 mm apart. At each site it subtracts negative from positive relay pulses. For each pair of ticks it weights the product by exp(−delay / 3 ms), adding when the site farther along the positive axis leads and subtracting for the opposite order. Simultaneous events contribute zero. A [direct sum](tests/RelayOrderChecks.cs) agreed within 10⁻¹⁰ in 960 comparisons. The observer never receives the direction of travel.

**[Separate moving branch geometry](tests/RelayOrderStudy.cs).** Each row covers 918 sliding contacts at eight starting positions and equally many rolling controls. Counts refer to positive slip, with reversed motion checked separately. The first count uses only whole ticks before separation. The next two use 250 ms, including delayed signals. The last counts either sign with zero slip. Scores below 10⁻¹⁰ in magnitude count as zero.

| Period (mm) | Aligned before separation | Aligned at 250 ms | Opposite at 250 ms | Nonzero without slip |
|---:|---:|---:|---:|---:|
| 0.50 | 0 | 0 | 0 | 0 |
| 0.75 | 2508 | 6946 | 62 | 3264 |
| 1.00 | 3108 | 7216 | 124 | 5712 |
| 2.00 | 3088 | 6406 | 542 | 0 |

With a 1 mm period only **1,080** scores aligned while sliding was still in progress. Ignoring polarity gave 3,526 of each sign at 250 ms. At half a millimetre the sites saw exactly complementary pressure changes and the score vanished. In 4,896 comparisons at 1 mm, changing the approach after the forecast changed the final sign including zero 24 times. We then varied speed and contact time separately. Only speed changed the sign in 12 of these cases, only timing in four and either variable independently in four. Four required both changes together.

**Cost and limits.** At 1 mm, sliding and rolling respectively used 10.852 and 9.984 mJ/kg above baseline, retained 6.783 and 6.240 mJ/kg as heat and lost 678 and 624 ng/kg of water after recovery. The [shared reserve](src/ShearTrace.cs) pays once per event. We assign no cost to calculating order. [Alex’s transfer of size judgments](https://pubmed.ncbi.nlm.nih.gov/1935007/) inspired the scale change. [Pacific parrotlet landings](https://elifesciences.org/articles/46415), [macaque tactile motion](https://pmc.ncbi.nlm.nih.gov/articles/PMC2814823/), [synaptic energy](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [cooling in Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) address separate questions. Spacing, delays and costs are assumptions without African grey calibration. The score does not control flight or grip.

## Two pulses close together or far apart

On one toe, impulses at 61 and 190 ms have the same count, the same split between halves and the same time sum as impulses at 100 and 151 ms. The [previous estimate](#a-millisecond-at-the-middle-of-a-grip) treats these pairs alike. Jako’s [pressure observer](src/GripRelay.cs) now also learns whether distance in time from the middle of the window helps predict how much load each toe will carry 250 ms later.

**Changing an association.** We first gave the observer 32 synthetic examples with the more widely spaced pairs on the more heavily loaded toes, then reversed the load distribution while keeping the impulses unchanged. Error rose to 15.89 percentage points on the first reversal. After **12 confirmed updates** it fell below the 8 points of the simpler estimate. After 32 it was 2.66 points. The crossover follows from the model’s retention of 95% of prior evidence per informative update. It gives no biological learning time.

**[Transfer to a moving support](tests/GripQuadraticStudy.cs).** In a separate calculation the [toe circuit](src/PlantarAfferents.cs) received two 30 ms pressure changes. We trained on 32 shifts between feet with gaps of 86 or 146 ms between starts. On the first new grip the split moved inside each foot, with gaps of 80 or 140 ms. Signed counts, half differences and linear time sums matched between the two histories. After prediction a moving section reached the foot at 450 ms at one of two speeds in a 1:5 ratio. Errors at 500 ms are half the absolute differences summed over eight toe shares, averaged across both gaps, in percentage points.

| Association | Entry | Count and linear time | With squared time |
|---|---|---:|---:|
| Preserved | Slow | 4.77 | 2.78 |
| Preserved | Fast | 7.93 | 1.64 |
| Reversed | Slow | 4.77 | 12.31 |
| Reversed | Fast | 7.93 | 15.48 |

**[Controls](tests/GripQuadraticChecks.cs).** For tick *t* from 1 to 250, the new weight is proportional to `3(2t − 251)² − 62499`. Its mean square is one after normalization. Rising and falling signals enter with opposite signs. The two estimates share the same history and ridge penalty. Independent QR solutions agreed within 10⁻¹⁰ across 101 fits. The [panel](src/CareReading.cs) compares these errors when the new signal differs across toes. The memory lasts for the session. Repeated readings add no observations and no estimate controls movement.

**Energy and evidence.** With the association preserved, the original three channels per foot required 6.221 and 6.229 J/kg of modelled input for slow and fast entry over the 500 ms records, including refill. After delayed evaporation that corresponds to 3.888 and 3.893 J/kg of retained heat and 0.3888 and 0.3893 mg/kg of water loss above baseline. Separate fixed and activity-dependent recovery models gave 4.843/4.851 and 5.247/5.255 J/kg. We never add these alternatives or charge a second time for reading the same spikes. Processing costs are unspecified.

[Alex’s transfer of size judgments](https://pubmed.ncbi.nlm.nih.gov/1935007/) inspired the unfamiliar test. [Pacific parrotlet landings](https://pubmed.ncbi.nlm.nih.gov/31385573/) and [timing in human fingertip afferents](https://pubmed.ncbi.nlm.nih.gov/14730306/) concern different species. The clock, fit and budgets are numerical assumptions. We have no African grey measurements for these coefficients.

## What changes under the toe

The [rolling perch comparison](#when-the-surface-turns) left 918 pairs with identical shear despite a twofold difference in sliding distance. Could pressure at different parts of a toe reveal what total force missed?

**[A separate pressure signal](src/SurfaceBands.cs).** In a synthetic contact, two patches share the normal load. Alternating bands shift that split between 80/20 and 20/80 without changing the total. We average eight points over 0.25 mm of a pattern that repeats every millimetre. The model locates each crossing from the travel over the material and integrates tissue strain and membrane charge on both sides of the crossing. The nerve model receives the pressure difference. Its thresholds are checked every millisecond. The two channels respond to opposite rates of change of the modelled strain difference (gain 24, force scale 40 N/kg). A change of sign can occur without a change of sliding direction.

**[What the timing adds](tests/SurfaceBandStudy.cs).** We tried eight starting positions per pair. Of 7,344 comparisons at matched positions, 7,212 had different relay sequences, including **3,666 with the same pulse counts in each channel**. The first difference came before sliding ended in 1,346 comparisons and before separation in 3,906 including those 1,346. These counts compare two completed records. They do not measure advance warning in a single landing.

When both slides started at the same place in the pattern, 862 of 918 pairs differed at every tested position. Allowing different starting positions left just **520 pairs** with no shared sequence across all 64 combinations. In a separate control we doubled both band spacing and footprint length along with travel. At one offset per pair all 918 neural records matched again. The circuit has no absolute distance scale.

**Cost of the extra signal.** For the shorter and longer slides respectively, the [recovery model](#a-pulse-after-the-foot-leaves) gave mean inputs of 5.426 and 5.876 mJ/kg, stored heat of 3.391 and 3.672 mJ/kg and water losses of 339.1 and 367.2 ng/kg. These cover this channel pair alone. Across [192 numerical checks](tests/SurfaceBandChecks.cs) the largest absolute difference from direct spatial sampling was below 0.00001 in normalized membrane drive.

**Evidence and limits.** [Pacific parrotlet landings](https://pubmed.ncbi.nlm.nih.gov/31385573/) motivate separating pad and claw contact. [Rhesus fingertip recordings](https://pubmed.ncbi.nlm.nih.gov/24082087/) link texture and scanning speed to spike timing. [Alex’s transfer of size comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/) inspired the scale control. The bands, timings and costs are model assumptions. We have no African grey toe calibration. The calculation runs separately from flight and actions.

## When the surface turns

**How far did the foot slide?** In [918 pairs of simulated contacts](tests/RollingContactStudy.cs), the same force and the same final speeds of foot and axle were consistent with **twice the sliding distance**. Every simulated sensory spike, synaptic release and relay pulse matched over 250 ms. A more sensitive force sensor alone could not distinguish these pairs.

**[How the comparison works](src/ObliqueContact.cs).** In a fixed tangent plane the support can translate. Its surface can also turn about the axle. Sliding speed equals foot speed minus axle speed minus rim speed. In the first condition rotation was locked. In the second, a solid cylinder of equal mass to the body initially turned against the foot at 0.13 m/s. This doubled the initial sliding speed from 0.13 to 0.26 m/s and doubled the speed reduction per unit impulse. Shear ended at the same instant. Friction dissipated twice as much energy.

**Starting without rotation.** We then let friction alone spin up the cylinder. Sliding reached zero by separation in 832 of 918 cases, up from 526 with rotation locked. Of 306 additional stops, two occurred exactly at separation. In 250 of the remaining 304, the force impulse changed but even the sensory endings emitted the same spikes. In 612 comparisons changing the approach after a shared forecast, nine relay sequences changed. Both changes in stop classification involved the separation boundary.

| Mean per contact | Locked | Free from rest | Initially turning against foot |
|---|---:|---:|---:|
| Sliding distance (mm) | 1.098 | 0.747 | 2.196 |
| Friction loss (mJ/kg) | 3.954 | 2.105 | 7.909 |
| Neural energy input (mJ/kg) | 2.816 | 2.072 | 2.816 |
| Heat retained from signalling (mJ/kg) | 1.760 | 1.295 | 1.760 |
| Water lost from signalling (ng/kg) | 176.0 | 129.5 | 176.0 |

The last three rows use the [previous recovery assumptions](#a-pulse-after-the-foot-leaves) after refill and delayed evaporation. Friction loss stays separate. [Independent integration](tests/RollingContactChecks.cs) checked 729 combinations of mass, inertia, friction, rebound and initial speeds. This calculation omits active grip and curvature and has no path to flight decisions.

**Evidence.** [Alex’s transfer of size judgments](https://pubmed.ncbi.nlm.nih.gov/1935007/) inspired the change of conditions. [Pacific parrotlet landings](https://pubmed.ncbi.nlm.nih.gov/31385573/) distinguish pad friction from claw action. [Human fingertips](https://pubmed.ncbi.nlm.nih.gov/33884951/) provide a comparison for local strain rates. Neither study measures this circuit in African greys. The rotating support and all costs are model assumptions.

## A pulse after the foot leaves

In **162 of 918 synthetic contacts**, a relay fired in the direction opposite to the applied force. Every one of those pulses came at or after separation. The foot never reversed. The tissue relaxed as the tangential load fell. Reading the pulse as a command to correct a backward slide would misinterpret the signal.

**[What changes inside a millisecond](src/ShearWave.cs).** In the [earlier calculation](#can-a-toe-signal-slip-before-it-ends), holding the mean force for each millisecond produced 72 such pulses. We now also follow the rise and fall of the [contact force](src/ObliqueContact.cs) until friction cuts off. We integrate strain and membrane charge on each part of the wave, separating opposite currents where their sign changes. The same [relay](src/ShearTrace.cs) still checks threshold once per millisecond. Across 1,280 [independent numerical comparisons](tests/ShearWaveChecks.cs) the largest absolute difference in normalized drive was below 10⁻⁸.

**[Moving support](tests/ShearWaveStudy.cs).** With gain 24, following the wave changed the timing or count of relay pulses in 157 contacts for the strain rate channel. In 147 of those, only the opposing channel changed. The same 20 contacts still gave an early pulse at the original clock offset. Across eight offsets 16 gave one every time. For strain alone, nine traces changed and none gave early signals.

We then varied acceleration after a common forecast. Of 612 matched comparisons, 15 changed the rate relay sequence. We tested entry speed and contact time separately. Only speed had an effect in five comparisons, only timing in three and both separately in seven. In the two cases where the change affected whether sliding stopped, both relay models missed the distinction.

**Repeated loading.** We applied the same force profile twice, retaining tissue and terminal state. Each row covers 306 paired comparisons. Costs are means per kg after reserve refill and delayed evaporation. Extra stored heat and water lost compare the wave with the held mean. The last column counts differences in metabolic input that disappear when every arrival costs the same regardless of release.

| Gap between starts (ms) | Relay traces changed | Cost with mean force (mJ) | Cost with force curve (mJ) | Extra heat (mJ) | Extra water lost (ng) | Hidden differences |
|---:|---:|---:|---:|---:|---:|---:|
| 32 | 131 | 6.0042 | 6.3024 | 0.1864 | 18.64 | 19 |
| 64 | 70 | 5.1355 | 5.6108 | 0.2971 | 29.71 | 19 |
| 128 | 48 | 5.0127 | 5.5541 | 0.3384 | 33.84 | 0 |

One emission, one arrival and one full release each cost 1/4096 J/kg. A relay pulse costs half that. Refill efficiency is 75%. These are simulation assumptions. [Alex’s transfer of size relations](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivates changing conditions. [Parrotlet foot mechanics](https://elifesciences.org/articles/46415), [human fingertip signals](https://elifesciences.org/articles/64679), [synaptic energy use](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporative cooling in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) address different scales. None calibrates this circuit in African grey toes. The calculation runs separately from flight and decisions.

## Can a toe signal slip before it ends

In the [previous calculation](#when-the-foot-slides-along-the-branch), every relay pulse arrived too late. We gave two [directional circuits](src/ShearTrace.cs) the same signed tangential load from 918 simulated contacts. One responds to deformation, the other to how quickly it changes. At the highest gain the second circuit sent a relay pulse during sliding in **20 contacts**. The longest lead was **1.51 ms**. Only 12 leads lasted a full millisecond. In two of the 20 cases sliding stopped by separation. In the other 18 the foot was still sliding when it left the surface. An early pulse alone cannot establish a secure grip.

**[Matched comparison](tests/ShearStudy.cs).** The two middle columns count contacts with a pulse in the loading direction, then the subset with a pulse before sliding ended. Costs cover both directions and include replenishment. Each row uses all 918 contacts. Here both circuits integrate the current within each tick. The earlier five-channel comparison sampled the current at the end of each tick and charged for additional channels. Its costs are separate.

| Gain | Strain, total / early | Rate, total / early | Mean mJ/kg, strain / rate |
| ---: | ---: | ---: | ---: |
| 6 | 0 / 0 | 0 / 0 | 0 / 0 |
| 12 | 0 / 0 | 186 / 0 | 0 / 0.627 |
| 24 | 622 / 0 | 673 / 20 | 2.095 / 2.510 |

**Timing matters.** We shifted the sampling clock in eighths of a millisecond. Across eight offsets 26 contacts gave an early pulse at least once, only 15 every time. At the original offset the rate circuit at gain 24 also fired in the opposite direction in 72 cases as the tissue relaxed. The foot never reversed. Among 612 comparisons with changed acceleration after prediction, the number of forward pulses changed five times. None coincided with the two changes in whether sliding stopped.

**[Repeated loads](tests/ShearChecks.cs).** We replayed two force pulses, keeping emissions and arrivals identical between two synaptic calculations. With 25% use and 80 ms recovery, the second relay response shifted later in 112 of 306 pairs at 32 ms spacing, 123 at 64 ms and none at 128 ms. The longest shift was 2 ms. At 128 ms release was still reduced in 123 pairs. Total pulse counts, energy, stored heat and water balance after refill and delayed evaporation were unchanged between calculations at each spacing. This cost model charges for events and assigns no separate cost to release quantity.

**Assumptions.** Signed force per kg divided by 40 N/kg gives the input *u*. Strain *s* follows 12 ms × *ds/dt* = *u* − *s*. The two calculations separate opposite signs of *s* or *u* − *s* before integrating a 10 ms membrane. Three identical endings per direction feed one relay after a 3 ms transmission delay. This is a separate calculation with no motor output. [Parrotlet landing mechanics](https://elifesciences.org/articles/46415), [rapidly adapting duck bill receptors](https://pmc.ncbi.nlm.nih.gov/articles/PMC1350217/), [strain rates in human fingertips](https://elifesciences.org/articles/64679) and [synaptic recovery in rat auditory tissue](https://pmc.ncbi.nlm.nih.gov/articles/PMC2278747/) motivate separate questions. None measures these parameters in an African grey toe.

## When the foot slides along the branch

**Can pressure alone tell us when sliding stops?** In [306 synthetic approaches](tests/SlipSignals.cs) we kept the entire normal force trace fixed within each comparison. Changing the friction coefficient from 0.2 to 0.6 changed whether the foot stopped sliding by separation in **294 pairs**. Even when sliding stops, the foot can still bounce away.

| Friction | Stops by separation out of 306 | Mean slip (mm) | Trials with an extra relay pulse | Mean extra signal cost (mJ/kg) |
| ---: | ---: | ---: | ---: | ---: |
| 0.2 | 6 | 1.482 | 40 | 0.404 |
| 0.4 | 220 | 1.014 | 276 | 2.789 |
| 0.6 | 300 | 0.798 | 306 | 3.092 |

**What the circuit missed.** A second bank of five [pad channels](src/PlantarAfferents.cs) received the magnitude of the tangential force, averaged over 1 ms and divided by 40 N/kg. In 34 of the 294 pairs the pulse counts matched in every channel. The first pulse time distinguished all 34 pairs in retrospect. Across all 918 contacts, 296 produced no extra relay pulse. All 622 first pulses came at or after the end of sliding contact, 514 at or after separation. A late signal cannot warn of slip during that same interval.

**A change after the forecast.** The [approach calculation](tests/ReturnedRailChecks.cs) combined 17 normal speeds (0.17–0.33 m/s), two nominal contact times (4 and 7 ms) and three restitution values (0.25, 0.5 and 1). For each of the 102 constant-speed approaches, two variants started with opposite accelerations of magnitude 0.4 m/s² and reversed at 3 ms. Across the three surfaces, two of 612 comparisons changed the stop outcome. Two changed the extra pulse counts. These were different cases. The grid includes a boundary where sliding stops exactly at separation.

**[Mechanics](src/ObliqueContact.cs).** Two equal masses move freely. The initial tangential speed difference is 0.13 m/s. Friction opposes sliding until the relative speed reaches zero or the normal force ends. An [independent integration](tests/SlipChecks.cs) across 252 cases also varied mass ratio and direction. Maximum errors were below 7 × 10⁻⁹ m/s and 3 × 10⁻¹¹ m. We account for frictional loss separately. Emission, arrival and relay firing cost 1, 2 and 0.5 units of 1/4096 J/kg respectively, with 75% refill efficiency. After reserve refill and delayed evaporation, each extra joule of metabolic input adds 0.625 J of stored heat and costs 0.0625 mg of water in this example.

**Scope.** [Pacific parrotlets](https://elifesciences.org/articles/46415) use both pads and claws. [Lovebirds](https://pubmed.ncbi.nlm.nih.gov/40260591/) have landed on swinging perches in experiments. [Human fingertip measurements](https://elifesciences.org/articles/64679) motivate testing deformation timing. [Heat and evaporation in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) concern whole animals. The sensor mapping and numbers here are assumptions. This offline model omits claws, rotation and active grip. It supplies no flight or grip command and gives no measured response time for an African grey.

## The first signal before measured load

**When did the relay fire?** Across [20 simulated landings](tests/PadDoseStudy.cs), we followed each foot from the first observed overlap with the branch through the first measured load. Of 40 feet, 15 produced no relay impulse in that interval under either calculation. Both calculations registered an impulse for the other 25. The first impulse stayed on the same tick for ten feet and came **one millisecond later for 15** with the revised calculation. The landing poses and pressure readings were identical. Contact could have started between observations.

**Inside a tick.** The [skin observer](src/PadOnset.cs) used to apply the final current to the entire millisecond. Now the [installed circuit](src/Cognition.cs) integrates positive current as the pad deforms. A late change has less time to charge a membrane. A short positive current can contribute even if it is gone at the next tick. Threshold checks still occur once per millisecond.

For a held indentation *h*, let *s* be the initial strain, *r* its adapting reference and *a* = 1.25(*s* − *h*). After *t* milliseconds the difference equals *a* exp(−*t*/12) + (*s* − *r* − *a*) exp(−*t*/60). The [integrator](src/PlantarAfferents.cs) splits at a sign change and weights earlier current by how much of its contribution remains after decay with a 10 ms time constant. An independent [Runge–Kutta calculation](tests/PadDoseChecks.cs) agreed within 4 × 10⁻¹² in normalized charge across 4,096 partial intervals.

**A separate moving branch.** After a common forecast, two approaches reached the tangent at 100 ms with a fivefold difference in speed. We paired ten durations with twenty depths. Readings arrived every millisecond during motion, with the indicated delay. Both conditions withdrew the branch at 200.25 ms. Each row covers 400 traces of 250 ms. Counts show the endpoint calculation first and the integrated calculation second.

| Delay | Sensory impulses | Relay impulses | Traces with different relay timing or count | Traces with different relay count |
|---|---:|---:|---:|---:|
| 0 ms | 10,252 → 10,248 | 2,165 → 2,167 | 275 | 38 |
| 0.75 ms | 10,196 → 10,194 | 2,161 → 2,167 | 280 | 26 |

**Energy, heat and water.** In the first row the estimated input to replenish reserves rose in 155 traces and fell in 138. In the 20 full flights it fell each time, on average by 0.00830 J/kg. At two seconds, mean stored heat was 0.00622 J/kg lower and mean water balance 0.00000207 mg/kg higher. Each [account](tests/SkinSeriesChecks.cs) includes one skin model and the same two joint signals. Replenishment includes outstanding costs. Heat and water refer to the end of observation. The comparison leaves reserves and movement untouched.

[Alex’s transfer of size relations](https://pubmed.ncbi.nlm.nih.gov/1935007/) inspired the check on a second geometry. The tissue comparison draws on [duck bill recordings](https://pubmed.ncbi.nlm.nih.gov/36607222/). [Lovebirds on moving perches](https://pubmed.ncbi.nlm.nih.gov/40260591/), [synaptic energy measurements](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporative cooling in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) inform separate questions. The time constants, thresholds and costs are model assumptions. We have no African grey measurements for these foot signals.

## A millisecond at the middle of a grip

Four pulses move one millisecond later. One crosses the boundary between the two 125 ms halves used by the earlier [grip observer](src/GripRelay.cs). In a controlled replay the predicted share carried by one group of toes moved by **3.998 percentage points**. With the new timing estimate the same shift moved it by **0.091 points**. These changes concern the predicted distribution.

**[How it learns](src/GripForecast.cs).** Each estimate learns two coefficients shared across eight toes. The first input counts rising pulses minus falling pulses. For the second input, the original fit gives a pulse a time weight of −1 or +1. The alternative weights tick *t* from 1 to 250 by (2 × *t* − 251) × √(3 / 62499). Both clocks have mean zero and mean square one for a single impulse uniformly distributed over the window. We subtract the average across toes. The [plantar circuit](src/PlantarAfferents.cs) supplies simulated impulse times, even when pressures are interpolated between frames.

Each fit predicts the change in pressure share 250 ms ahead, keeps 95% of prior evidence per informative update and uses a ridge penalty of one. A later observation must confirm the outcome before learning. The [panel](src/CareReading.cs) flags a window with no contrast across toes. In a separate check using the model’s toe geometry and a sinusoidal load split with a 500 ms period, an amplitude of 0.22 around equal loading produced no timing examples. An amplitude of 0.45 produced five. On the last prediction, keeping the previous distribution gave 35.03 percentage points of error. The two halves gave 17.29 and the linear clock 17.42.

**[Moving support](tests/GripMomentChecks.cs).** After 32 synthetic grips with pressure shifting between feet, we moved the signal to two toes on each foot. Two possible trains began at 35 or 95 ms. Each had four impulses entirely within the first half. After the forecast at 250 ms, a separate radial section moved into contact at 450 ms. We mapped one tenth of the normalized penetration to a change in share. The two entry speeds differed fivefold. The table gives mean error over the two timings at 500 ms, measured as half the sum of absolute differences in the eight shares, in percentage points.

| Relation on the new grip | Entry | Keep last | Two halves | Linear clock |
|---|---|---:|---:|---:|
| Preserved | Slow | 4.766 | 4.766 | 3.202 |
| Preserved | Fast | 7.930 | 7.930 | 0.038 |
| Reversed | Slow | 4.766 | 4.766 | 12.733 |
| Reversed | Fast | 7.930 | 7.930 | 15.897 |

The improved timing **increased error when the association reversed**. The first comparison above used separate training with starts at 35 and 210 ms, then tested starts at 125 and 126 ms. Smoother sensitivity across the midpoint does not guarantee a better forecast.

**Energy and limits.** We [charged the same sensory traffic once](tests/PadConductionChecks.cs) for the three original channels. All four table rows averaged 6 J/kg of replenishment input. After refill and delayed evaporation the modeled contributions above background were +3.75 J/kg of stored heat and −0.375 mg/kg of water. The competing calculations have no assigned metabolic cost.

[Pacific parrotlets](https://pubmed.ncbi.nlm.nih.gov/31385573/) adjust toe and claw motion to the surface. [Lovebirds](https://pubmed.ncbi.nlm.nih.gov/40260591/) have landed on swinging supports. [Human fingertip recordings](https://pubmed.ncbi.nlm.nih.gov/14730306/) show information in first impulse timing. [Cooling measurements](https://pubmed.ncbi.nlm.nih.gov/29440360/) concern two Australian parrots. [Alex’s size comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivated testing transfer. The timing rule and costs are numerical assumptions without calibration for African grey feet. The observer never moves a toe or changes a flight.

## When the neck relaxes between readings

The bill touches an edge and the neck yields. As the edge moves away, the neck returns toward rest. Its position can still be on one side of neutral while the sensory signal has already reversed. The reference against which the displacement is measured moves too.

The [neck observer](src/NeckAfferents.cs) used to apply the final reading to an entire millisecond. Now it integrates each measured interval. When the offset is held, the difference from the reference decays over 60 ms. During free relaxation, for starting offset *x*, reference *r* and time *t* in ms, the difference is 6 × *x* exp(−*t*/50) − (5 × *x* + *r*) exp(−*t*/60). It can cross zero once. We split there and integrate the two signs separately through a 10 ms membrane. Spikes and synapses still run on whole milliseconds.

**[Independent check](tests/NeckDoseChecks.cs).** In 62 crossings, a numerical solver using 1,024 steps per millisecond confirmed the contribution of each direction. A second calculation followed both axes for half a second. Repeated readings and corrections at the same timestamp preserved every impulse and release. The [panel](src/CareReading.cs) now switches from totals since observation began to the latest 250 complete milliseconds once available.

**A moving support.** In an isolated geometry the support moved a bill against a fixed edge. The [contact solver](src/HeadContact.cs) supplied the passive neck displacement. After a common forecast, the two approaches reached the same tangent with a speed ratio of 1 to 5. We combined ten durations with twenty depths, then withdrew the support. Each row compares the previous and current calculations on the same 400 traces over 250 ms.

| Interval | Offset | Changed relay sequences | Changed relay counts | Total relay impulses |
|---|---:|---:|---:|---:|
| 1 ms | 0 ms | 81 | 25 | 508 → 529 |
| 1 ms | 0.75 ms | 161 | 26 | 512 → 526 |
| 5 ms | 0.75 ms | 153 | 27 | 499 → 512 |
| 25 ms | 0.75 ms | 178 | 22 | 400 → 420 |

Even with aligned measurements, integrating the changing signal differs from sampling its endpoint. At 1 ms intervals with a 0.75 ms offset, the mean energy needed to replenish reserves rose by 0.283 mJ/kg. At 250 ms, mean stored heat rose by 0.193 mJ/kg and the water balance fell by 9.55 ng/kg. With a 40 ms respiratory lag, the water difference reversed sign in 60 traces after outstanding costs and evaporation settled. In 20 of the 200 pairs the two calculations disagreed on which speed cost more energy. Only one reversal survived a margin of 0.1 mJ/kg in both calculations.

**Limits.** [African grey anatomy](https://pubmed.ncbi.nlm.nih.gov/37253450/) documents bill nerves and papillae. [Pigeon experiments](https://pmc.ncbi.nlm.nih.gov/articles/PMC5633612/) distinguish head translation and rotation. [Alex’s size comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/) motivate testing a relation across examples. [Synaptic energy](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [parrot evaporative cooling](https://pubmed.ncbi.nlm.nih.gov/29440360/) inform the questions about cost. None supplies the neck parameters or conversion factors used here. The observer reads projected displacement. It cannot measure pressure, infer intent or change a pose.

## Two directions in one millisecond

At 10.99 ms the model leg opened from 90° to 180°. The old calculation applied the new angle from 10 ms and produced two extra sensory impulses at 11 ms. With the actual timestamp the first new impulses came at 12 ms. This large step is a numerical check.

**Two clocks.** The [joint observer](src/HockAfferents.cs) holds each measured angle until the next sample. For each portion of a millisecond it evaluates the [existing opening and closing responses](#a-leg-signal-in-flight) against the reference at the start of that millisecond. Each direction keeps its positive part before summation. A change at fraction *p* leaves the preceding angle a share (exp(*p*/10) − 1) / (exp(1/10) − 1) of the membrane input. The slower reference follows the angles with a separate 60 ms time constant. Firing and signal transmission still advance once per millisecond. A correction at the same timestamp adds no duration.

**[Moving branch](tests/AngularExposureChecks.cs).** In a separate geometry we split the radial displacement after contact equally between pad compression and shortening of the hip-to-foot distance. The two leg links stayed equal in length. After a common forecast, the two approaches reached the same tangent at speeds in a ratio of 1 to 5. We compared 200 pairs, keeping skin timing fixed and changing only whether the joint reading was moved back to the preceding tick.

| Sample interval | Offset | Changed joint relay sequences / 400 | Changed counts / 400 | Energy ranking reversals / 200 at three margins |
|---|---|---:|---:|---:|
| 1 ms | 0.25 ms | 34 | 2 | 23 / 11 / 2 |
| 1 ms | 0.75 ms | 117 | 8 | 51 / 21 / 13 |
| 5 ms | 0.75 ms | 116 | 8 | 35 / 9 / 5 |
| 25 ms | 0.75 ms | 102 | 0 | 16 / 3 / 1 |

The last column counts reversals first with a numerical tolerance of 10⁻¹⁰ J/kg, then requiring **both** energy gaps to reach 0.1 and 1 mJ/kg. At 1 ms sampling and 0.75 ms offset, total relay counts stayed at 498. The mean absolute difference in replenishment cost was 0.515 mJ/kg. By 250 ms, keeping the offset lowered stored heat by 0.0236 mJ/kg and the water balance by 2.32 ng/kg on average. In 130 approaches the water difference reversed sign once the outstanding refill and evaporation settled. This [offline balance](src/SkinSeries.cs) uses a 40 ms respiratory lag.

**[Twenty simulated flights](tests/HockReturnChecks.cs).** Both observers received the same pressure samples and issued forecasts at the same times. With a 0.75 ms offset and readings every 25 ms, eight joint contrasts changed. No forecast changed. The [local flight model](src/BirdMotion.cs) already gives the left foot a [44 ms lead](src/FlightMotor.cs) on a two-second path. The first detected load was entirely on the left in all twenty cases, leaving no variation to learn. At 100 ms, nine contrasts and eighteen forecasts changed. Mean squared error rose slightly from 0.011329244 to 0.011329319. The observer changes neither the flight path nor the grip. These results cannot diagnose a visible jump.

**Evidence.** [Chicken joint recordings](https://pubmed.ncbi.nlm.nih.gov/1436491/) and [lovebird landings on moving perches](https://pubmed.ncbi.nlm.nih.gov/40260591/) address different parts of the problem. [Synaptic energy](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporative cooling in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) motivate separate accounts. [Alex’s transfer of size comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/) inspired checking a relationship in a second setting. The split, gains, delays and costs are model assumptions. We have no corresponding calibration in African grey legs.

## When a toe first touches wood

Suppose a toe first touches a branch at **10.99 ms**. At the 11 ms mark the tissue has had 0.01 ms to deform. The [foot observer](src/PadOnset.cs) used to give it a full millisecond. A brief contact that ended before the next tick could also disappear. In a unit step test the first sensory impulse now falls at 15 ms. Starting at 10.00 ms still gives 14 ms.

The [tissue model](src/PlantarAfferents.cs) holds each observed depth until the next reading. It advances strain and its slower reference for the time each depth actually lasted, including the comparison that omits new contact. Only full milliseconds advance nerve impulses, transmission and costs. The clock retains its 0.5 µs tolerance. A correction at the same time adds no exposure. A gap longer than 125 ms breaks the record.

**Independent check.** For every depth change Δ at age *a* in ms, add 15 Δ (exp(−*a*/60) − exp(−*a*/12)) to the drive. The [sum of these contributions](tests/PadExposureChecks.cs) reproduced the traffic on each foot at every tick. The check includes 60 pulses lasting 0.8 ms each, with zero contact at every whole millisecond. It also covers extra samples, corrections and residual activity from earlier contact.

**Moving branch.** After a common forecast, the branch reached the pad at 100 ms at two different speeds in a ratio of 1 to 5. We paired 10 durations with 20 depths. For the same readings at 1 ms intervals, we compared assigning every change to the preceding tick with keeping its 0.75 ms offset.

| Over 400 approaches at 250 ms | Earlier tick | Actual offset | Traces with different timing or count | Traces with different count |
|---|---:|---:|---:|---:|
| Sensory impulses | 12,691 | 12,674 | 379 | 75 |
| Relay impulses | 2,289 | 2,289 | 340 | 28 |

**Energy, heat and water.** We budgeted 1 mJ/kg per emission, arrival and unit released, plus 0.5 mJ/kg per relay impulse, with 75% refill efficiency. The higher energy cost switched from one speed to the other in 34 of 200 pairs. With the actual offset, the mean cost of replenishing all recorded impulses fell by 0.167 mJ/kg. At 250 ms, mean stored heat fell by 0.036 mJ/kg and the water balance rose by 44.7 ng/kg. With a 40 ms respiratory lag, the water difference reversed sign in 144 traces as the remaining costs and evaporation settled. These are model calculations for recorded impulses only.

For [20 simulated landings](tests/ConductionLandingChecks.cs), we kept the initial pose fixed and applied the same offset to subsequent readings. By 450 ms all 20 relay sequences differed at 1 ms sampling. Only three totals changed. This observer cannot affect grip, flight, choices or care. It cannot explain a jump on screen.

**Evidence.** [Pacific parrotlets](https://pubmed.ncbi.nlm.nih.gov/31385573/) adjust foot contact rapidly. [Lovebirds](https://pubmed.ncbi.nlm.nih.gov/40260591/) have landed on swinging perches. [Synaptic energy measurements](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [cooling in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) motivate separate accounting. [Alex’s size comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/) inspired checking a relationship in a second setting. The constants above are engineering assumptions. None of these studies measured them in an African grey foot.

## What the third pulse reveals

A smaller response to a second impulse has at least two possible explanations. The nerve ending may release less transmitter. The receiving cell may still be less sensitive. In the [isolated foot model](src/PadSensitivity.cs) we can now track both separately at each of three endings. Only release enters the transmitter budget. The [relay](src/PadConduction.cs) receives the attenuated signal.

**Matching the first two responses.** Start with full supply and sensitivity. An arrival releases the available fraction *r* and contributes *r × s* to the relay, where *s* is the remaining sensitivity. Supply falls by 0.25 × *r*, sensitivity by 0.25 × *r × s*. Both deficits recover exponentially. We gave supply an 80 ms recovery time and sensitivity 20 ms, then swapped the times. For any gap *d* in milliseconds the second response in both cases equals (1 − 0.25 exp(−*d*/80)) × (1 − 0.25 exp(−*d*/20)). The amount released already differs.

**[A third arrival](tests/PadSensitivityChecks.cs)** separates the models on our test grid. With gaps of 10 then 50 ms, the slower supply gave a response of 0.7574 against 0.7697. Reversing the gaps gave 0.5933 against 0.5829. Across all 9,216 pairs of integer gaps from 5 to 100 ms, slower supply gave the larger third response 4,445 times and the smaller one 4,771 times. Equal loss fractions matter. Using 0.125 or 0.375 for sensitivity distinguished the models at the second arrival in every tested gap.

**[Moving branch](tests/SkinBalanceChecks.cs).** In 200 pairs of approaches we varied speed fivefold at contact, keeping contact time and final depth fixed. Each ending took 3 ms to reach the relay. We stopped new emissions at 50 ms and followed the remaining activity to 100 ms. The first two result columns count relay pulses. The last counts approaches out of 400.

| Sensitivity loss per unit response | Slow supply | Fast supply | Same count with different timing |
|---|---:|---:|---:|
| 0.125 | 999 | 1117 | 202 |
| 0.250 | 910 | 924 | 55 |
| 0.375 | 805 | 723 | 218 |

**Energy, heat and water.** In the middle row, speed changed the energy difference in 157 of 200 pairs. In 361 approaches the relay counts matched but release costs differed. At 0.001 J/kg per unit released and 75% refill efficiency, faster supply required an extra 1.995 mJ/kg on average. Charging the same price for every arrival regardless of release reduced the gap to 0.023 mJ/kg. We assigned no cost to receptor recovery itself.

At 100 ms, faster supply left 1.642 mJ/kg more stored heat and 72.9 ng/kg more water on average. Once delayed evaporation ended, those differences were +1.247 mJ/kg and **−124.7 ng/kg**. The water difference reversed sign in 273 approaches. The calculation uses a 40 ms respiratory lag. These tiny simulated differences cannot establish a need to drink.

**[Twenty landing paths](tests/ConductionLandingChecks.cs).** We followed both feet for 400 ms. The final pose arrives at the boundary. We either stopped new emissions there or added 50 ms with the preceding or final pose held fixed. All three versions allowed another 50 ms for pending activity. Cells give slow / fast supply totals at 0.25 loss.

| Pose sampling | Stop at the boundary | Hold preceding pose | Hold final pose |
|---|---:|---:|---:|
| 1 ms | 101 / 105 | 101 / 105 | 101 / 105 |
| 25 ms | 97 / 100 | 100 / 103 | 100 / 107 |
| 100 ms | 0 / 0 | 0 / 0 | 203 / 203 |

The two continuations lasted equally long. At the coarsest sampling, the sudden jump to the last pose produced a burst. The two recovery models agreed on totals there, yet the timing differed on 12 of 20 paths. Neither continuation tells us how the foot actually moved between observations.

**Evidence and limits.** [Chick auditory recordings](https://pmc.ncbi.nlm.nih.gov/articles/PMC6579098/) show postsynaptic desensitization. [Presynaptic ATP measurements](https://pubmed.ncbi.nlm.nih.gov/24529383/) link energy use to vesicle cycling. [Lovebirds landed on swinging perches](https://pubmed.ncbi.nlm.nih.gov/40260591/), and [two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide whole-body cooling data. [Alex’s transfer to new examples](https://pubmed.ncbi.nlm.nih.gov/1935007/) inspired the comparison across geometries. None measures these parameters in an African grey foot. The observer has no output to movement, decisions or care.

## Three signals at one foot

A foot touches a moving branch. Does it matter which impulses reach a relay together? We kept the number of arrivals and the amount released at the synapses identical **at each millisecond across two sets of replays**. Only the grouping within each set changed.

**[How the comparison works](src/PadConduction.cs).** Three endings with different sensitivities send their [original impulses](src/NeckAfferents.cs) to separate copies of the relay. In one set, all three paths take the same time, either 3, 4 or 5 ms. We count each case twice. In the other, we give the three paths different delays and use all six permutations. Each ending therefore gets each delay twice. We compare the sum of relay pulses over six replays on either side. The observer sits outside the flight controller.

**[One moving branch](tests/PadConductionChecks.cs).** In 200 pairs of simulated approaches, the branch reached the pad at the same instant and ended at the same depth. Contact speeds differed fivefold after a common starting pose. We sampled depth every millisecond and stopped new emissions at 50 ms. We let the remaining activity run another 50 ms. The main comparison uses a voltage-dependent threshold with gain 0.25 and fixed recovery.

| Result of distributing the delays | Approaches out of 400 |
|---|---:|
| Fewer relay pulses | 37 |
| More relay pulses | 32 |
| Same total, different timing | 259 |
| Same total and timing | 72 |

The pooled totals were 6,696 and 6,694. At 50 ms, counts differed in 62 approaches. After pending activity finished, they differed in 69. Only 14 approaches belonged to both groups. With activity-dependent recovery, the totals were 6,936 and 6,986. Even the direction of the difference depends on the recovery model.

**What did the clock miss?** We confined the speed change to a short interval around contact. The slower path follows the faster path at time *t × [1 − 0.8 × (1 − (t/w)²)³]* within ±*w*, and rejoins it exactly at the boundaries. We cap *w* at half the approach duration. At the tangent the speed ratio stays 1 to 5. We asked how often speed changed the difference in pulse counts between the two delay sets.

| Half-width *w* | Sampling interval | Pairs with a changed difference, out of 200 |
|---|---:|---:|
| 1 ms | 1 ms | 0 |
| 5 ms | 1 ms | 21 |
| 10 ms | 1 ms | 38 |
| 20 ms | 1 ms | 45 |
| 5 ms | 5 ms | 0 |

For that last row, the first reading after contact came exactly as the paths rejoined. Shifting the sampling grid by 1, 2, 3 or 4 ms gave **32, 31, 26 or 7** pairs respectively. A zero can come from missing the entire change.

**[Twenty landing geometries](tests/ConductionLandingChecks.cs).** We measured the interval from first pad overlap to the first reading of load on each foot. At 1 ms sampling, both sets yielded 184 relay pulses across 40 foot intervals. One interval gained pulses and one lost pulses. Eleven more had equal counts with different timing. At 25 ms that last number fell to seven. At 100 ms only seven intervals contained a complete tick.

**[Energy, heat and water](src/HeatWaterBalance.cs).** Of the 331 approaches with equal counts in the main comparison, 281 differed in peak reserve requirement and 188 in water balance at 100 ms. These are differences between sums over six replays, with a tolerance of 10⁻¹⁰ in J/kg or mg/kg. At 0.0005 J/kg per relay pulse and 75% refill efficiency, the two pulses saved across 2,400 replays reduced mean input by 0.56 µJ/kg. At 100 ms the model still held 9.64 µJ/kg more heat on average. After refill and evaporation, it held 0.35 µJ/kg less heat and retained 0.035 ng/kg more water. We assign no extra cost to transit time itself.

**Evidence and limits.** [Chicken ankle recordings](https://www.sciencedirect.com/science/article/pii/030645229290374B) distinguish conduction speeds in joint afferents. [Lovebirds landed on swinging supports](https://pubmed.ncbi.nlm.nih.gov/40260591/). [Cooling measurements in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) concern the whole animal. [Alex’s transfer to new examples](https://pubmed.ncbi.nlm.nih.gov/1935007/) inspired the separate comparison on landing geometries. None of these studies measures transmission delays or energy costs in an African grey foot. The numerical settings are simulation assumptions.

**Reproduction.** In a separate build, run `./build.ps1 -Test` and look for `Window`, `Transit` and `Transit feet`. The [branch geometry](tests/SkinBalanceChecks.cs) spans ten durations from 10 to 100 ms and twenty depths from 5% to 100% of one pad radius. `Window 0` denotes changes over the full approach. In the additional grid (`new True`) durations run from 9 to 99 ms and depths from 2.5% to 97.5%. There, the two sets gave 6,498 and 6,493 pulses. The shorter changes use the same fast path with the time adjustment above. Delay values, identical recovery laws within each comparison and the sensor clock stay fixed when we change speed.

## A threshold with a short memory

Can two relays receive identical inputs and fire equally often but at different times? In a [separate model](src/RelayThreshold.cs) the threshold rises with recent membrane voltage. A pulse resets the voltage. The trace fades through the four silent steps that follow. The original circuit keeps its fixed threshold. Neither comparison controls the feet.

**The moving branch.** We varied speed after a common starting pose. The slow and fast approaches in each of 200 pairs reached the wood at the same instant and ended at the same depth. Their speeds at contact were in a ratio of one to five. We recorded the first pulse over the next 50 ms, then let outstanding impulses arrive in copies with new emissions stopped. Only the skin relay differed. All three models received the same synaptic input.

| Threshold | Approaches with a pulse by 50 ms, out of 400 | Pairs where both responded | Faster approach fired first among those pairs |
|---|---:|---:|---:|
| Original, 1 | 352 | 174 | 171 |
| Voltage dependent, 1 + 0.25 A | 346 | 170 | 168 |
| Fixed at the steady input boundary, 4/3 | 327 | 160 | 157 |

Here *A* follows the voltage with the same assumed 10 ms time constant as the membrane. At steady input *I* before a reset, both approach *I*, so the boundary solves *I* = 1 + 0.25 *I*. Sampling the geometry every 5 ms instead of every millisecond reduced the middle row’s last two counts to 167 and 149.

**Can a constant threshold imitate this?** We [selected one of 501 constants](tests/AccommodationChecks.cs) by total pulses on 200 approaches. The closest gave 571 against 570. We kept it fixed at about 1.133 for 360 new approaches with other durations and depths. Totals were 984 and 981. In 289 cases both produced a pulse in the window and finished with equal counts. The first pulse fell in a different millisecond in 78 of them, including 36 slow and 42 fast approaches.

**Resolution matters.** All 78 differences were one clock step. Solving for the first crossing inside each step put the voltage-dependent response between 0.35 ms earlier and 1.08 ms later. In 156 of the 211 remaining matches the calculated separation exceeded 0.1 ms within the same step. This calculation holds the recorded input constant during each step. It cannot recover missing measurements.

**[Twenty simulated flights](tests/SkinRoute.cs).** We reused each pose and the same leg signals. Compared with the fitted constant, the variable threshold produced 3–11 fewer relay pulses per route after pending activity ended. With the assumed cost of 0.0005 J/kg per pulse and 75% replenishment efficiency, the model needed 0.0020–0.0073 J/kg less input. After refill and evaporation it stored 0.00125–0.00458 J/kg less heat and retained 0.000125–0.000458 mg/kg more water. We assigned no extra cost to threshold adaptation itself.

**[Before the feet took weight](tests/PadOnsetChecks.cs).** In the same 20 simulated landings, both the fitted and the variable model produced pulses on both feet before the load reading in six landings at 1 ms sampling and four at 25 ms. The route totals hide local differences. With 1 ms sampling both models responded in 20 individual foot intervals. The variable threshold delayed the first pulse in four. One other foot showed a pulse only with the fitted value. At 100 ms none of the 20 landings resolved the interval on both sides. Those missing intervals cannot count as silence.

**Evidence.** Depolarization raised spike thresholds in [chick auditory neurons](https://pmc.ncbi.nlm.nih.gov/articles/PMC3390778/). [Duck bill recordings](https://pubmed.ncbi.nlm.nih.gov/36607222/) describe rapid responses to mechanical change. [Two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide whole-body cooling data. None supplies the constants for an African grey foot. Testing on unfamiliar examples borrows a design idea from [Alex’s size comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/). The comparison evaluates the models, without testing a bird’s decisions.

## One pulse either way

A pad meets the branch a second time. One relay neuron fires. Would it have fired anyway? The [skin circuit](src/PadOnset.cs) now follows a copy of each foot from its first overlap until the first reading of load. The copy keeps the tissue strain, impulses in transit, synaptic state and membrane voltages. It receives no new overlap. The [panel](src/CareReading.cs) can show activity in this comparison and the time difference between the first pulses. A match requires the same pad and millisecond. It cannot tell us what caused an individual pulse.

**[Two approaches to a moving branch](tests/PadResidualChecks.cs).** An earlier indentation of 65% of one pad radius lasted 16 ms and ended 8 ms before the next tangent. We paired two speeds at each of ten durations and twenty final depths. We compared the first 16 model steps after visible overlap. In the last two rows we varied the earlier indentation, its duration, the gap and the approach paths in 200 new pairs.

| Earlier touch and recovery | Both silent | Identical pulses | Same count, different timing | More with contact |
|---|---:|---:|---:|---:|
| Fixed touch, fixed recovery | 213 | 0 | 0 | 187 |
| Fixed touch, activity aids recovery | 0 | 292 | 108 | 0 |
| Varied touch, fixed recovery | 182 | 163 | 9 | 46 |
| Varied touch, activity aids recovery | 179 | 162 | 9 | 50 |

In the second row, both versions fired once in every trial. Contact brought that pulse forward by **1–4 ms** in 31 slow and 77 fast approaches. In 46 pairs only one speed changed the timing. The window and the earlier touch were chosen after exploring several intervals. The last two rows show how sensitive this result is to the setup.

**Heat and water.** In those 108 cases the model held 0.00328–0.01560 J/kg more heat and 0.000380–0.000401 mg/kg more water at the load reading. We then stopped new emissions in detached copies, delivered queued pulses and settled the reserves and delayed evaporation. The extra energy input was 0.00336–0.02450 J/kg. The water difference reversed in every case. Only the original stream contributes to the running balance.

**Limits.** On [20 simulated flights](tests/HockReturnChecks.cs) the comparison without new contact showed no arrivals or relay pulses with 1 or 25 ms sampling. At 100 ms no route resolved both intervals. A missing interval is unknown. The default circuit uses fixed recovery. Movement and decisions are unchanged. [Duck bill recordings](https://pubmed.ncbi.nlm.nih.gov/36607222/), [auditory synapse experiments](https://pubmed.ncbi.nlm.nih.gov/21409439/) and [cooling measurements in two parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/) address different processes. The time constants and costs here are model assumptions without calibration for African grey feet.

## When recovery costs energy

In a [moving branch example](tests/RefillChecks.cs), a faster approach needed **less** reserve when the foot paid for release immediately. The same approach needed **more** when the charge followed recovery. The nerve impulses were identical across the two calculations for each speed.

| Minimum opening reserve for one foot (J/kg) | Slower approach | Faster approach |
|---|---:|---:|
| Charge at release | 0.012301 | 0.012021 |
| Split equally | 0.008906 | 0.009408 |
| Charge as supply returns | 0.006285 | 0.006818 |

The branch moved for 100 ms. Both paths reached the same tangent halfway through and ended with an overlap of 45% of a pad radius. The table uses fixed recovery. Among 200 speed pairs the ranking reversed in 9 with the equal split and 20 with the full shift. With activity-dependent recovery the counts were 11 and 21. Many differences were tiny. Requiring both margins to reach 0.0001 J/kg left only 3 and 4 reversals respectively for the full shift.

**[Twenty simulated flights](tests/SkinRoute.cs).** At two seconds, shifting the whole release-dependent charge reduced the larger of the two feet’s minimum reserves by 0.0629–0.0667 J/kg on matched paths. The model held 0.0965–0.1015 J/kg less heat and 0.00126–0.00140 mg/kg more water. It still owed 0.0992–0.1042 J/kg of local work. After 48 ms without new emissions, with pending signals allowed to arrive, 0.0556–0.0579 J/kg remained. Once all work, reserve replacement and evaporation finish, both accounts have the same total by construction.

**[Calculation](src/RefillTrial.cs).** Each arrival depletes a quarter of its release weight. At each millisecond the amount restored in release units is the new weight plus four times the drop in total deficit. Only the 0.001 J/kg per unit of release moves in time. Emission, arrival and relay charges keep their original clocks. The two feet have separate stores. The replay starts with rested endings and rejects gaps. It cannot change movement or learning.

**Evidence.** [Measurements in rodent hippocampal neurons](https://pmc.ncbi.nlm.nih.gov/articles/PMC4566209/) identify a substantial ATP requirement for endocytosis. [Avian auditory recordings](https://pmc.ncbi.nlm.nih.gov/articles/PMC3257163/) concern synaptic recovery. [Galah and mulga parrot measurements](https://pubmed.ncbi.nlm.nih.gov/29440360/) concern whole-body cooling. None measures these prices or time courses in African grey feet. The split and the link to terminal supply are assumptions.

## Faster synapses and a slower refill

On the first simulated flight, all 84 nerve endings reached the recovery mark **56 ms earlier** when recent activity helped them recover. Yet the two energy reserves finished refilling **108 ms later**. The second model had released more in total and produced 186 extra pulses at the next neurons. We charged each model separately for what it transmitted.

**[Twenty pairs of flights](tests/ActivityTerminalChecks.cs).** Both calculations used exactly the same skin depths, joint angles and incoming impulses over two seconds at 40 frames per second. We then stopped new emissions in detached copies and allowed the signals already on their way to arrive. Times below start at the last frame. A terminal reaches the mark when at least 95% of its supply is available. We start checking at 48 ms.

| Measure | Fixed recovery | Recovery aided by recent activity |
|---|---:|---:|
| All endings reach the mark | 221–224 ms | 163–171 ms |
| Both foot reserves full | 907–1,084 ms | 983–1,191 ms |

On matched routes, the last ending recovered 53–61 ms earlier and the last reserve filled 66–108 ms later. The extra 159–187 relay pulses and greater release required 0.346–0.405 J/kg more input. After refill and delayed evaporation the difference was 0.216–0.253 J/kg more stored heat and 0.0216–0.0253 mg/kg less water. These estimates cover the modelled signals only. An increase in release has a cost here. We assigned no separate price to faster recovery itself.

**Which endings matter?** Changing only the 12 joint endings accounted for 74–81% of the extra energy on each route, yet left the time for all endings to recover unchanged on every route. Changing only the 72 skin endings brought that time forward by just 1–7 ms. The two energy costs add up. The time depends on which ending is last.

**[Moving branch](tests/SkinBalanceChecks.cs).** We matched first contact and final overlap in 200 pairs of single-pad approaches at two speeds. The recovery models disagreed on which speed reached the 95% mark first in 64 pairs. Only one pair reversed the order of total energy cost. With a 10 ms movement and half a pad radius of final overlap, slow and fast approaches took 218 and 224 ms with fixed recovery, then 167 and 166 ms with activity. A one-millisecond difference is one model step.

**How the calculation works.** The [alternative observer](src/NeckAfferents.cs) keeps a separate activity value for every ending. An arrival adds one after the preceding interval has been integrated. With no new arrivals the activity decays with a 40 ms time constant. Over *t* milliseconds the starting deficit is multiplied by `exp(−[t + 0.25 × 40 × A × (1 − exp(−t/40))]/80)`, where *A* is the initial activity. Each arrival still uses a quarter of the available supply. We checked the [per-tick calculation](src/PlantarAfferents.cs) against a sum over individual arrival times and the [later estimates](src/SkinSeries.cs) against 400 successive milliseconds. On seven routes the larger deficit switched between skin and joint endings between the last possible arrival and the tick before recovery.

**Evidence and limits.** [Recordings in the chick auditory brainstem](https://pmc.ncbi.nlm.nih.gov/articles/PMC3257163/) show recovery curves crossing after different stimulation histories. The real responses could also rise and fall during recovery. Our deficit always decreases without new arrivals. [Presynaptic ATP measurements](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) concern vesicle cycling, and [galah and mulga parrot measurements](https://pubmed.ncbi.nlm.nih.gov/29440360/) concern whole-body cooling. These studies do not establish rates for African grey feet. All constants are modelling assumptions. The comparison leaves movement, care and decisions untouched.

## A full reserve and a depleted terminal

In one [moving branch comparison](tests/SkinRecoveryChecks.cs), the same patch of skin met the wood at two different speeds. Both approaches cost the same energy to replenish (0.0113133 J/kg). Yet the last nerve terminal reached the same recovery mark after 168 ms in the slower approach and 158 ms in the faster one. These times start when new receptor impulses stop in a copy of the simulation.

**What the mark means.** Each [terminal](src/PlantarAfferents.cs) releases a weight equal to its available fraction when an impulse arrives. The model then consumes one quarter of that fraction. We now read the deficit of each of the [three endings per channel](src/NeckAfferents.cs). A deficit of 5% leaves 95% available at that instant. We do not send a test impulse.

The [offline calculation](src/SkinSeries.cs) waits for the 3 ms transmission queue to clear. It tracks the mean and largest deficit separately for each foot’s 36 skin terminals and, when observed, six joint terminals. Without further arrivals each deficit decays with the same assumed 80 ms time constant. We report the first whole millisecond at or after 48 ms when every observed terminal is within a chosen tolerance. By 48 ms the relay can no longer fire in this continuation.

**One pad.** We compared 200 pairs of approaches matched for first contact time and final overlap. Only one pad was exposed. At 49 ms both energy reserves were full in all 400 traces. In the 380 traces with release, the largest deficit reached 46.7% while the mean over the affected foot stayed below 3.65%. In every one of those 380 traces at least one terminal was still above 5%. The other 20 had no release.

At the higher contact speed the last terminal reached the 5% mark earlier in 94 pairs, later in 75 and on the same tick in 31. In 32 pairs the times differed even though the eventual energy inputs matched within 10⁻¹⁰ J/kg. The opening example used a 100 ms movement and final overlap of 10% of the pad radius.

**[Twenty simulated flights](tests/TerminalRecoveryChecks.cs).** Here the order reversed. All 84 terminals reached the 5% mark while both energy reserves still needed replenishment. The last terminal was in the skin on every route.

| Recovery measure | Time since the last frame |
|---|---:|
| Each terminal at or below 10% deficit | 165–169 ms |
| Each terminal at or below 5% deficit | 221–224 ms |
| Each terminal at or below 1% deficit | 350–353 ms |
| Both energy reserves full | 907–1,084 ms |

From the 5% mark to the end of recovery, the model still needed 1.066–1.469 J/kg of input. After metabolic water production and delayed evaporation, net water fell by another 0.0815–0.1067 mg/kg and stored heat by 0.163–0.213 J/kg after subtracting the shared background. We checked these changes against [individual millisecond steps](tests/SkinRecoveryChecks.cs).

[Chick auditory synapses](https://pubmed.ncbi.nlm.nih.gov/21409439/) showed multiple recovery rates and dependence on prior activity. [Presynaptic energy measurements](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) linked ATP use to vesicle cycling. [Galah and mulga parrot measurements](https://pubmed.ncbi.nlm.nih.gov/29440360/) concerned whole-body cooling. None calibrates African grey feet. The thresholds are for comparing calculations. No signal goes to movement or care.

## Two feet recovering at different times

In [the first 48 ms](#signals-still-on-their-way) after a simulated flight, finishing the last nerve signals cost energy but made no difference to the water balance. Both feet still used all their available replenishment power. What happens when one fills first?

We followed [two copies of each of 20 routes](tests/SkinRecoveryChecks.cs). At flight end both stopped receiving new receptor impulses. One finished the pending transmissions. The control discarded them. We tracked the difference in net water change between copies, excluding the common background. A positive value means the first copy retained slightly more water than the control.

| Time after flight on the first route | Water difference |
|---|---|
| 0–829 ms | Undetectable at 10⁻¹⁰ mg/kg |
| 830–874 ms | Positive |
| 875–1,060 ms | Negative |
| 1,061–1,092 ms | Positive again |
| 1,093 ms through the end of the comparison at 2,448 ms | Negative |

**Why twice?** Once the control has filled one foot, the other copy can still spend energy replenishing that foot. Metabolic water appears immediately and the associated evaporation follows. The second foot can repeat the sequence. Across the 20 routes the first difference appeared after 604–1,077 ms. Ten routes showed two positive intervals. In a separate calculation we divided each copy’s remaining energy deficit equally between the feet at 48 ms. All 20 then showed a single positive interval. The final water difference was unchanged within 10⁻¹⁰ mg/kg.

**Timing matters.** We held the state at 48 ms fixed and varied the response over the next six seconds. Immediate evaporation removed every positive interval. With time constants of 10, 40 and 160 ms, ten routes showed a second rise in each comparison. With 320 ms only three did.

**A separate [moving branch](#a-moving-branch-between-readings).** We varied speed after the common initial observation. Among 200 pairs, 34 ranked the two speeds in opposite order by water balance at 298 ms and after recovery. By 299 ms both feet had refilled in all cases. At 314 ms the ranking still differed in 15 pairs. We excluded ties from the reversal count. The comparison used a final reading at 2,298 ms and checked it against the limiting energy, heat and water totals.

The [offline calculation](src/SkinSeries.cs) groups [milliseconds with equal input](src/HeatWaterBalance.cs). We verified the two copies against individual steps at 2,401 times per route. Each foot receives up to 1 W/kg at 75% efficiency. Per joule of input the model produces 0.125 mg of water and eventually loses 0.1875 mg with a 40 ms time constant. Only evaporated water removes heat at 2 J/mg. These are illustrative values. [Presynaptic ATP use](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporative cooling in galahs and mulga parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) were measured at different scales. Neither study establishes these timings for African greys. The calculation does not change thirst, feeding or movement.

## Signals still on their way

Suppose the skin and leg receptors stop sending new pulses. An impulse already on the way can still reach a terminal. Even when the queue is empty, the remaining synaptic current can push a relay cell over threshold. We [copied the channels](src/SkinSeries.cs) at 71 points on each of 20 simulated flights, leaving the original motion and sensory history intact.

**The first 3 ms.** With the model’s fixed delay, a new pulse can first arrive on tick four. For 1,400 snapshots we could [compare the copy with subsequent observations](tests/SkinContinuationChecks.cs). Arrivals, release weights and relay spikes agreed in all 8,400 comparisons across two feet and three ticks, including 1,217 windows with new receptor pulses. In a separate pair of traces, changing the leg angle at the boundary produced two extra arrivals on tick four. The first three ticks still agreed.

**Beyond 3 ms.** We continued the copies without new receptor pulses. In 213 of 1,420 snapshots a relay fired after the delay, as late as 13 ms. Five of those had no arrivals at all during the continuation. These windows overlap. They describe the circuit under one assumption and cannot predict later movements.

**Energy, heat and water.** We compared each copy with a second copy that discarded pending signals but retained both energy deficits and the same delayed evaporation. The table shows differences averaged over 20 routes. Input includes eventual replenishment. Heat and water stop at 48 ms, when the model’s remaining current is too weak to produce further spikes.

| Time in flight | Routes with a relay after 3 ms | Extra input (J/kg) | Extra stored heat (J/kg) | Water difference (mg/kg) |
|---|---:|---:|---:|---:|
| 0.25 s | 3 | 0.004000 | 0.003492 | +0.000246 |
| 1.00 s | 0 | 0.003452 | 0.002566 | −0.000012 |
| 1.75 s | 18 | 0.007905 | 0.006119 | +0.000095 |
| 2.00 s | 1 | 0.010221 | 0.007666 | 0 |

At two seconds both feet already needed the entire 48 ms replenishment capacity on every route. The extra pulses drew on reserves while water production and evaporation stayed identical in both copies. With the assumed 75% efficiency, 0.125 mg/J of metabolic water and 0.1875 mg/J of delayed loss, the mean water difference after full repayment and evaporation would be −0.000639 mg/kg.

In this [calculation](tests/SkinContinuationChecks.cs) each foot starts with 4 J/kg and can draw 1 W/kg for replenishment. The assumed charge in J/kg is 0.001 per emission, 0.001 × (1 + release weight) per arrival and 0.0005 per relay spike. The respiratory response has a 40 ms time constant. We use 2 J/mg of evaporated water.

[Chick auditory neurons](https://pubmed.ncbi.nlm.nih.gov/20826669/) show dynamic thresholds and nonlinear integration. This simpler model uses a fixed threshold. [Synaptic ATP use](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporative cooling in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) concern different systems. The delays and costs here are numerical assumptions. The calculation runs offline and has no African grey calibration.

## What each pulse releases

Two identical counts of nerve impulses can hide different amounts of synaptic release. In [200 pairs of moving branch approaches](tests/SkinReleaseChecks.cs), the pad first touched the wood at the same instant at two different speeds. In 38 pairs the counts of emissions, arrivals and relay pulses matched at 250 ms. **Release differed in 10 of those pairs.** We held the final overlap for another half second. The three counts still matched within all 38 pairs, yet release differed in 17.

In one pair the direction changed. With a 10 ms movement and final overlap of 40% of the pad radius, each path produced 16 emissions, 15 arrivals and four relay pulses by 250 ms. The faster contact cost 0.000478 J/kg less in eventual replenishment for the signals counted by then. At 750 ms, both paths had reached 28 emissions, 28 arrivals and five relay pulses. The faster one now cost 0.000026 J/kg more.

The [sensory channel](src/NeckAfferents.cs) delivers each impulse after 3 ms. An arrival releases a weight *w* equal to the available fraction, then consumes a quarter of that fraction. The deficit decays with an 80 ms time constant. We count the new weight once. The signal that persists after release still drives the relay. The [offline calculation](src/SkinSeries.cs) reads these weights separately for each foot, including the joint signals when available.

| [20 simulated flights](tests/HockReturnChecks.cs) of two seconds each | Fixed cost per arrival | Part of cost varies with release |
|---|---:|---:|
| Cost per arrival (J/kg) | 0.002 | 0.001 + 0.001 × *w* |
| Largest opening reserve needed by either foot (J/kg) | 1.19825 | 0.81176 |
| Routes exceeding an assumed 1 J/kg per foot | 10 | 0 |

**How much of that difference comes from timing?** The second formula reduces the total cost whenever *w* falls below one. In a [separate control](tests/SkinRoute.cs) we kept its total cost for each foot and each source, replacing each weight by the mean for that source over the route. Compared with this uniform cost, the individual weights raised the required reserve on three routes and lowered it on 17. Stored heat and net water balance at two seconds were lower on all 20. The mean uses future observations and exists only in this comparison.

[Experiments in cultured rat neurons](https://pubmed.ncbi.nlm.nih.gov/24529383/) linked much of the activity-dependent ATP demand to the synaptic vesicle cycle. [Measurements in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) concern evaporative cooling. The release rule, costs and respiratory delay are model assumptions. Neither budget estimates total flight work or limits a bird’s movement. There is no African grey calibration.

## When the toes are visible but the load is unknown

After a [sideways shift](research.md#a-shorter-slide-on-the-home-branch), the model can locate each toe on the branch even when it cannot assign a force. Previously that gap erased the skin signals. The [skin circuit](src/PadOnset.cs) now keeps the tissue response and pulses already travelling to the synapses while the final pose remains verifiable. A missing pressure sample still breaks the sequence used to learn when load returns. The [visual record](src/FeatherRenderer.cs) uses the fitted palms at exposure time.

We [replayed the same approaching wing](tests/ShiftedSoleChecks.cs) with two ways of placing the body. Both fitted the feet to the wood. Only one checked leg reach before choosing the displacement. We reconstructed all 24 pad centres from the visible link endpoints over 14 frames, 25 ms apart. The counts cover the final 250 ms, starting at the first correction. Each row represents one simulation.

| Placement and scale | Skin emissions / arrivals / relay pulses | Skin and joints combined | Eventual input (J/kg) | Stored heat at the end (J/kg) | Water change at the end (mg/kg) |
|---|---:|---:|---:|---:|---:|
| Long shift, 1× | 125 / 125 / 21 | 248 / 248 / 32 | 1.01333 | 0.91486 | −0.01632 |
| Long shift, 2× | 124 / 124 / 20 | 256 / 254 / 33 | 1.04067 | 0.93536 | −0.01632 |
| Short shifts, 1× | 4 / 4 / 0 | 156 / 156 / 20 | 0.63733 | 0.63372 | −0.01589 |
| Short shifts, 2× | 4 / 4 / 0 | 156 / 156 / 20 | 0.63733 | 0.63372 | −0.01589 |

With shorter shifts all four skin pulses reached their synapses without firing a skin relay. The leg joints still drove 20 relay pulses. Motion between frames is unknown. A correction in a single frame can itself change the signal.

The [offline calculation](tests/SkinBalanceChecks.cs) starts this window with full reserves. Input includes eventual replenishment for the counted skin and joint events. Heat and water include the background once through the last tick. Later arrivals and muscle work are excluded. [Pacific parrotlet landings](https://pubmed.ncbi.nlm.nih.gov/31385573/), [synaptic energy supply](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporative cooling in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) concern different measurements. The [assumed costs and delays](#one-reserve-across-a-flight) have no African grey calibration.

## One reserve across a flight

An isolated 250 ms sample can tell us what that interval would cost with full reserves. Adding eight such samples quietly gives the feet eight fresh starts. The [continuous calculation](src/SkinSeries.cs) now carries each foot’s energy deficit and the body’s pending evaporation forward. Overlapping reads add only unseen milliseconds. A missing interval, restarted sensor or exhausted reserve prevents further accounting on that series. This calculation runs offline and cannot stop a flight.

**[Twenty simulated flights](tests/HockReturnChecks.cs).** We counted signals from the skin and leg joints during each two-second route. At an illustrative 1 J/kg per foot, every individual interval fit the budget. **Ten of the twenty routes exceeded it** when recovery continued across boundaries. We repeated the accounting with 4 J/kg per foot to evaluate all routes. All quantities use the same reference body mass.

| Measure | Eight fresh starts | One continuous account |
|---|---:|---:|
| Largest opening reserve needed by either foot across all routes | 0.982 J/kg | 1.19825 J/kg |
| Net water loss by the two-second mark | Lower on all 20 routes | 0.1041 to 0.1161 mg/kg more |
| Eventual energy input for the counted signals | Same | Same |

An [independent calculation](tests/SkinRoute.cs) checked every contiguous interval in integer units of 1/4000 J/kg. Each foot could replenish three units per millisecond. A draw needs inventory before that tick’s refill. Separately we summed the remaining evaporation from each earlier input. Reading every 25 ms after the first interval or only every 250 ms gave identical results.

**[Moving branch](tests/SkinSeriesChecks.cs).** After each of the 400 approaches below we held the final geometry for another 250 ms. Skin endings still emitted new pulses in 355 cases. In 229 cases the continuous minimum reserve exceeded both separate estimates. For one pad the separate minima were 0.03975 and 0.02875 J/kg. The continuous minimum was 0.067 J/kg. In 380 cases both stored heat and the net water balance at 500 ms were lower with continuous accounting.

We assumed 75% recovery efficiency, a 40 ms respiratory time constant and costs of 0.001, 0.002 and 0.0005 J/kg per emission, arrival and relay pulse. [Synaptic ATP measurements](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) and [heat and water measurements in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) address different scales. These values have no calibration for African greys. The budget covers selected sensory signals, excluding flight muscle work.

## A moving branch between readings

The pad and the branch can meet at the same time and position at two different speeds. In [200 simulated pairs](tests/SkinBalanceChecks.cs), the branch started at rest, reached the pad halfway through its movement and stopped at the same final depth. Speed at first contact differed by a factor of five. We changed the motion after the common starting observation in a separate radial section. No bird chose or flew these paths.

We held each depth reading until the next sample. The reference sampled every millisecond. Three readings during the movement gave the same input for both paths. In **186 of 200 pairs** they underestimated the energy cost of both. An extra reading near the start of the final quarter reduced mean absolute error from 0.01945 to 0.00749 J/kg. Across 400 paths it helped in 355, tied in 44 and hurt in one.

| Comparing the two 1 ms traces | Pairs |
|---|---:|
| Faster contact cost more energy | 159 |
| Same cost | 38 |
| Faster contact cost less | 3 |

**Water can change the ranking.** We accounted for emissions, arrivals and relay pulses in a single 250 ms window. Each side started with a full reserve. In seven pairs the difference in water balance between the two paths changed sign after allowing for the remaining energy deficit and delayed evaporation. This calculation settles only the events already counted. It excludes later signals. Each additional J/kg of metabolic input ultimately added 0.625 J/kg of stored heat and reduced the water balance by 0.0625 mg/kg under the chosen assumptions.

As a control we let the extra water evaporate immediately and kept the same replenishment schedule. One of those seven reversals remained. At the end of the observation the energy reserves could still be partly depleted.

[The offline calculation](src/HeatWaterBalance.cs) uses a 75% replenishment efficiency and a 40 ms respiratory response. [Measurements of local energy supply at synapses](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporative cooling in galahs and mulga parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) concern different preparations and scales. None of the numerical costs or delays here are measurements from an African grey.

**Contact check.** Rounding placed 1,641 of 5,043 exact tangencies just inside the wood. The [skin sensor](src/PadOnset.cs) now ignores overlaps up to 10⁻¹⁴ of a pad radius. It still detected all displacements of 10⁻¹² radii in that grid. In [20 separate flight simulations](tests/HockReturnChecks.cs) the skin channels sent 34–77 pulses from 1.55 to 1.80 s. We combined them with the leg signals on the same clock, charging the background once. The pressure and motion models are unchanged.

## Before the foot bears weight

In the [flight model](research.md#which-foot-takes-the-first-load), a two-second path schedules the two feet to start taking weight 44 ms apart. When do the soft parts of the toes first meet the wood in the model? Across [20 synthetic local routes](tests/PadOnsetChecks.cs), the first sampled overlaps of the two feet were **17 to 41 ms apart** at 1 ms resolution. On both feet an overlap appeared before the first positive load reading.

The [new sensory circuit](src/PadOnset.cs) reads the centres of three soft links on each of eight toes from the [final pose](src/Plumage.cs). Each has a nominal pad radius. We measure how much of that radius crosses the radial outline of the branch. At a cut end, distance beyond the end face also counts. This geometric approximation cannot measure force, resolve the entire skin surface or establish the precise instant of contact. The claws supply no input here.

The circuit holds each sample forward in time. A 12 ms tissue response and a 60 ms adapting reference drive three sensory endings per pad. The input is 12 times the positive difference between those two responses. Each pad has its own delayed synapses and relay. These are engineering choices. [High-speed recordings of Pacific parrotlets](https://pubmed.ncbi.nlm.nih.gov/31385573/) distinguish foot and claw motion around contact. They provide no calibration for these simulated African grey receptors.

| Sample interval | Routes with a distinguishable order | Routes with an earlier overlap on both feet | Of those, routes with a relay pulse on each side before or at the first positive load reading |
|---|---:|---:|---:|
| 1 ms | 20 / 20 | 20 / 20 | 12 / 20 |
| 25 ms | 19 / 20 | 20 / 20 | 9 / 20 |
| 100 ms | 7 / 20 | 0 / 20 | No eligible pair |

We kept every 25th or 100th sample of the same approach. At 25 ms we also checked the installed leg geometry against the independently sampled toe positions. For each foot the count covers the interval after its first sampled overlap through its first measured load. A pulse arriving during that interval can come from an earlier input.

The [panel](src/CareReading.cs) brackets each onset between the last clear sample and the first overlap. A shared interval leaves order unknown. If overlap and load first appear together, the intervening signal is unknown too. The circuit observes the home branch only. It leaves the pressure input, the fixed landing sequence and all movement decisions unchanged.

## A leg signal in flight

Can a leg still supply a signal when no toe is bearing weight? In [two simulated flights](tests/HockAfferentChecks.cs) in opposite directions, we sampled the model every 25 ms. In each flight we found 52 overlapping windows of 250 ms with no toe carrying a detectable load at any of the eleven readings. Both legs delivered sensory pulses in all 52 windows. At least one relay fired in each leg in 38 windows per flight. Contact between samples remains unknown.

The [new observer](src/HockAfferents.cs) reads the angle between the two leg segments after the [final pose](src/FeatherRenderer.cs). In [72 corrections on the branch](tests/ShiftedSoleChecks.cs) that angle agreed with an independent calculation from the distance between hip and foot. A disconnected or stretched link invalidates that leg’s observation. A gap longer than 125 ms clears its history.

[Recordings in domestic ducks](https://pubmed.ncbi.nlm.nih.gov/5500993/) distinguished responses of muscle spindles and tendon organs. Our two directions use joint angle as a proxy for stretch. The model measures neither muscle length nor tendon force. We have no African grey calibration for these settings.

* Let x be the opening angle divided by 180°. Each millisecond, a reference r follows x with a 60 ms time constant. The opening and closing channels receive the positive parts of 2x + 32(x − r) and 2(1 − x) − 32(x − r).
* Each channel has [three endings and a relay](src/NeckAfferents.cs) with a 3 ms transmission delay. A 90° to 110° step and its mirror produced identical pulse times with the directions exchanged at four sampling schedules that preserved the step. The [panel](src/CareReading.cs) reports the last 250 ms. Its relative costs are 1 per emission, 2 per arrival and 0.5 per relay pulse.

**Timing and heat.** In a separate [offline calculation](src/HeatWaterBalance.cs) both joints started at 90°. After 250 ms the first opened to 110°. We delayed the other by 0 to 249 ms in 1 ms steps. During the next 250 ms, 39 groups of two or more trials matched in event counts and pulses crossing the window boundaries. Peak stored heat differed within 33 groups. Two examples from the same group follow.

| Delay | Final stored heat (J/kg) | Peak stored heat (J/kg) | Final water change (mg/kg) |
|---|---:|---:|---:|
| 95 ms | 0.06450 | 0.06975 | −0.015375 |
| 170 ms | 0.06450 | 0.06450 | −0.015375 |

The example uses 0.001 J/kg per cost unit, zero baseline oxygen use, 4 J and 0.5 mg metabolic water per ml oxygen, 0.25 W/kg mechanical output, 0.5 W/kg dry heat loss and 0.25 mg/kg/s evaporation at 2 J/mg. Other water flows are zero. These illustrative inputs do not change the bird’s reserves, decisions or movements.

## A signal from the neck

A wing can appear next to a bird on its perch. How much does the neck actually move under the simulated contact? The [renderer](src/FeatherRenderer.cs) now passes the passive offset applied to the posed head to [four directional channels](src/NeckAfferents.cs). They read that displacement in model units. Neither a voluntary turn nor a hypothetical path supplies an input.

Each direction has three simulated sensory endings with gains of 32, 64 and 128 per model unit. They compare displacement with a reference that adapts over 60 ms. During release the model uses its existing 50 ms relaxation time. Pulses travel through separate [delayed synapses](src/PlantarAfferents.cs) to a relay cell. A new measurement only affects subsequent steps. A break longer than 125 ms clears the trace, as does a change of viewing direction or peer session.

In a [numerical check](tests/NeckAfferentChecks.cs), a displacement of 0.05 model units lasted 350 ms. The channel in that direction sent 17 pulses and its relay fired four times. During 300 ms of relaxation the opposite channel sent 15 pulses and its relay fired twice. All four directions gave the same counts with 1, 20 and 100 ms observations and an irregular schedule. The schedules shared the onset and release times. Changes between observations can still be missed.

[Experiments with pigeons on a moving perch](https://pmc.ncbi.nlm.nih.gov/articles/PMC5633612/) tracked the head, body and perch separately. The birds stabilized their heads more effectively against rotation than translation. This model measures only projected translation caused by the contact calculation. Its times, gains and cell counts are engineering choices. The display has no connection to motor commands.

## Four pulses early or late

At the forecast boundary all eight toes carried equal shares of the load. Each had sent four relay pulses. Could *when* they fired help predict which toes would carry more weight 250 ms later?

The [plantar circuit](src/PlantarAfferents.cs) now snapshots the rising and falling channels before the next tick can overwrite them. For each toe, the [new connections](src/GripRelay.cs) use the difference in pulse counts. A second fit also uses the change in that difference between the first and last 125 ms. Both start at zero. They learn from subsequent changes in each toe’s share of pressure. A signal common to all toes cancels out.

In [64 synthetic grips](tests/GripRelayChecks.cs), pressure shifted between feet. In the first new grip it shifted **within each foot**. We changed how much the initial pressure varied and how long it lasted. We trained opposite associations in separate runs. Each cell below averages four first forecasts across those associations and the two timings. Error is half the sum of absolute differences in the eight shares, expressed as a percentage.

| Pulses per toe on the new grip | Count difference alone | With timing, association preserved | With timing, association reversed |
|---|---:|---:|---:|
| 0 | 10% | 10% | 10% |
| 2 | 10% | 5.002% | 14.998% |
| 4 | 10% | 0.004% | 19.996% |

Repeating the last distribution gave 10% error. With four pulses, the [earlier tissue model](src/GripForecast.cs) gave 8.924% and 11.076% respectively. Timing helped when the association held and nearly doubled the error of simply repeating the last distribution when it reversed. The signals in these examples were deliberately matched. The numbers describe this calculation alone.

The [panel](src/CareReading.cs) compares all four forecasts at the same eight-toe resolution. A corrected frame can cancel a pending update. The learning stays in session memory and has no path to movement. The 125 ms split, 0.95 retention per informative grip window and unit ridge penalty are model choices. [Pepperberg tested Alex with object pairs outside training.](https://pubmed.ncbi.nlm.nih.gov/16812572/) We borrowed the question of transfer. The study supplies no timing parameters for the feet.

## Signals after separation

A pulse in the channel sensitive to increasing pressure can arrive after the toe has left the branch. In **14 of 72 simulated contacts**, that channel even *emitted* a new pulse after the last interval containing pressure. The [sensor](src/PlantarAfferents.cs) compares tissue strain with a slower reference. A positive difference can persist as both decay. A pulse alone cannot establish that the foot is still touching the branch.

We [replayed each approach](tests/UnloadedTransmissionChecks.cs) with an earlier 20 ms load on the same toe. This time the falling channel fired after all 72 contacts. When we removed the branch contact and kept just the earlier load, the same channel still fired in all 72 matched windows. Contact added pulses on that channel in 51 cases and left the count unchanged in 21. Changing the approach speed after the forecast changed the total number of subsequent sensory emissions in 2 of 48 comparisons with the earlier load.

The [balance calculation](src/HeatWaterBalance.cs) now compares zero pressure from the next millisecond with stopping new emissions at that same boundary. Both copies retain pulses in transit and the relay state. Below 1/32 in both tissue traces on every pad, the strongest drive is at most 24/32 and cannot reach threshold under zero pressure. The calculation then drains the queue and checks the relay inputs. It withholds a result if a foot cannot cover its costs.

| Synaptic recovery | Largest extra input (J/kg) | Extra heat retained (J/kg) | Net water difference (mg/kg) |
|---|---:|---:|---:|
| Fixed | 0.05128 | 0.03205 | −0.003205 |
| Activity dependent | 0.05703 | 0.03564 | −0.003564 |

Each row uses the case with the largest extra input after both loads. We kept the [previous cost assumptions](#what-a-previous-touch-leaves-behind). In both models the extra input exceeded the sum of the two isolated effects in 29 cases and fell below it in 43. We verified each projection against 400 ms of zero input, including outstanding replenishment and evaporation.

[Recordings in duck bill skin](https://pubmed.ncbi.nlm.nih.gov/36607222/) show rapidly adapting firing during changes in mechanical stimulation. This comparison supplies no timing or cost measurements for an African grey foot. The calculation runs offline and leaves flight and grip unchanged.

## Which pressure trace deserves more weight?

[The new connection](src/GripForecast.cs) learns a mixture of three distributions over 24 pads. Its inputs are the last pressure pattern, the faster tissue response and the slower adaptation trace. Their weights start equal, stay nonnegative and sum to one. The model scores each forecast with the weights it issued. Only then can that outcome influence another forecast.

The [plantar circuit](src/PlantarAfferents.cs) supplies one sample every 250 ms on its internal clock. A point between readings becomes available only when the second reading arrives. The panel marks interpolation. An interrupted grip cancels pending evidence. Repeated frames add none. The fit discounts older squared errors by a factor of 0.95 per informative example, with a penalty of 0.0001 on squared distance from equal weights. These are engineering choices. The weights live in working memory and never enter a movement decision.

### First forecast on a different grip

In the [isolated check](tests/GripForecastChecks.cs), pressure shifted between feet for 96 forecasts. We then cleared the tissue history and kept the weights. This time pressure shifted between opposing digits **within each foot**. Both feet had identical totals throughout. We also changed the size of the pressure swing. The table shows the first error on each new pattern, as a percentage of the normalized distribution.

| Direction within the interval | Learned weights | Equal weights | Repeat the last pattern |
|---|---:|---:|---:|
| Preserved | 1.65% | 5.22% | 9.00% |
| Reversed | 15.25% | 12.31% | 9.00% |

The same experience helped in one case and hurt in the other. In a separate reversal series the error reached 16.36% on prediction 49. By prediction 96 the model had put all its weight on the last pressure pattern. The error was still 12%.

## When the feet disagree with memory

One foot carried 75% of the combined pad signal on both sides of a gap. The forecast based on recent history still put its share at 50%. The [observation panel](src/CareReading.cs) now separates a change in the measured distribution from an error in predicting it.

[Grip memory](src/GripContinuity.cs) keeps copies of the tissue deformation and the slower reference that feed the [sensory cells](src/PlantarAfferents.cs). Each trace predicts the next distribution over 24 pads. We divide each pattern by its own sum and take half the sum of absolute differences. Thus halving every signal leaves the distribution unchanged. The measure cannot tell us whether the grip is strong.

In this [isolated calculation](tests/GripComparisonChecks.cs), one foot’s share rose from 50% to 75% in 100 ms. We sampled the two ends of the rise, then measured again after a 100 ms gap. All entries are percentages. The final three columns show prediction errors.

| Next share | Measured change | Recent history | Tissue | Slow reference |
|---:|---:|---:|---:|---:|
| 75 | 0 | 25 | 2.88 | 14.27 |
| 50 | 25 | 0 | 22.12 | 10.73 |
| 60 | 15 | 10 | 12.12 | 0.73 |
| 87.5 | 12.5 | 37.5 | 15.38 | 26.77 |

Which forecast came closest depended on what followed. Across 64 cases, the two tissue estimates matched an independent calculation for the same linear rise at four sampling schedules, including irregular times. Recent history holds the last sample between readings and can vary with the schedule. A missing interval adds no impulses or steps. The comparison runs in working memory and has no path to movement choices.

[Pacific parrotlets adjusted their toes and claws at contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Chicken ankle recordings found rapidly adapting sensory fibres](https://pubmed.ncbi.nlm.nih.gov/1436491/). These studies concern different species and tissues. The 12, 60 and 250 ms time constants are model assumptions. We have no calibration for African grey toe pads.

## After the last arrival

In one simulation, a toe had been loaded for 5 ms. We stopped new emissions in a copy. Nothing was in transit. Two relay pulses still occurred more than 3 ms later, the last at 5 ms after the cut. At 12/4096 J/kg per pulse and 75% efficiency, those two pulses alone required another 0.0078125 J/kg of replenishment input.

[The new calculation](src/HeatWaterBalance.cs) starts at the last complete millisecond. It follows delayed arrivals, synaptic release and relay activity in both feet. After the 3 ms delay, each input to a relay can only decay. Once all drives fall below threshold, the [membrane update](src/PlantarAfferents.cs) cannot cross threshold again. The calculation checks local supply each millisecond and withholds an estimate if it cannot cover the charges. Releasing pressure could generate more emissions, so it is a separate scenario.

We [replayed 216 approaches to a moving branch](tests/QuietTransmissionChecks.cs) with and without an earlier 20 ms load on the same toe. We stopped emissions 9, 15 or 22 ms after the approach began. Each row counts cases with at least one relay pulse **later than 3 ms after the cut**.

| Prior load | Fixed recovery | Activity-dependent recovery | Different late pulse counts |
|---|---:|---:|---:|
| Absent | 104 | 104 | 0 |
| Present | 32 | 123 | 122 |

The activity-dependent count was higher in all 122 differences. The earlier load alone gave equal late counts in both models at all three cuts. Changing approach speed after the forecast changed the late count in just one of 144 comparisons per row for the activity-dependent model. We also reconstructed relay voltages directly from the emission times across all 864 runs.

Four of 24 separate two-foot runs still had an energy deficit after two seconds. At six seconds, the stepwise totals agreed with the calculated remaining energy, heat and water exchanges in all 24. With constant latent heat, the remaining stored heat change equals replenishment input minus the opening debt and evaporative cooling. Only the opening debt has already contributed heat.

Work on [chick auditory synapses](https://pmc.ncbi.nlm.nih.gov/articles/PMC3257163/), [ATP use at nerve terminals](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporative cooling in galahs and mulga parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) informs separate parts of the model. The times and costs are simulation assumptions. We have no equivalent African grey foot measurements. The calculation runs offline and has no path to movement or choice.

## What a previous touch leaves behind

A short load ended before the foot met a moving branch. Could that earlier contact still change how much the next one cost? We compared two models in [each foot’s reserve calculation](src/HeatWaterBalance.cs). In one, a terminal recovers at a fixed rate. In the other, recent arrivals temporarily speed up its recovery. The [same five pressure channels](src/PlantarAfferents.cs) drive both alternatives. We never add their costs together.

[The comparison](tests/FootTransmissionChecks.cs) uses 126 synthetic approaches. Each ran alone and after 20 ms of pressure on the same toe. We also ran the early pressure alone. Across all 252 traces with a landing, faster recovery increased total release weight. In 126 traces the relay count stayed the same. A larger signal can still fall short of the next firing threshold.

For each trace we subtracted the fixed model from the activity-dependent model. Then we subtracted both isolated effects from the paired effect. **In 84 of 126 pairs the difference still included extra relay pulses.** The other 42 showed a change in release without extra pulses. Changing the approach speed altered the cost difference in 14 of 168 comparisons with a constant-speed approach.

| Interaction after subtracting both controls | Smallest extra cost | Largest extra cost |
|---|---:|---:|
| Replenishment input (J/kg) | 0.00179 | 0.01150 |
| Heat retained (J/kg) | 0.00112 | 0.00719 |
| Net water change (mg/kg) | −0.000112 | −0.000719 |

These numbers include the remaining recharge and delayed evaporation after the 144 ms trace. We assigned 1, 2, 4 and 12 units to emission, arrival, release weight and relay firing, respectively. One unit is 1/4096 J/kg with 75% recharge efficiency. The assumptions exclude collision heat.

In 64 separate load changes the copies predicted the same local reserves and body exchanges as the matching input, including 32 after the 250 ms history had rolled over. An interval average cannot start a pressure ramp. Pulses already in transit can still arrive.

[Chick auditory synapses](https://pubmed.ncbi.nlm.nih.gov/21409439/), [presynaptic ATP use](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporative cooling in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) motivate different parts of the model. The numerical estimates are simulation results. We have no corresponding African grey foot measurements. This comparison runs offline and leaves flight and grip decisions alone.

## Two more signals in the foot

At one simulated contact the three original pressure channels cost 9.5 units both before and after a small change in approach speed. Counting two more populations changed the comparison from 28.5 to 38.5 units. Both sense sustained pressure, but they reach threshold at different loads.

The [optional calculation for each foot](src/HeatWaterBalance.cs) follows each [pulse](src/PlantarAfferents.cs) from emission through arrival and relay. In 16 continuations, releasing the load or shifting it to the other foot gave the same result as advancing the original stream. Separate checks kept pulses already in transit when new emissions stopped.

The [moving support calculation](tests/FullPadChecks.cs) paired 102 reference contacts with 204 changes after the initial forecast. The two populations added cost in all 306 runs. They changed the **difference from the reference** in only two pairs. In both, the initial speed was 190 px/s and restitution was 0.5. No difference reversed sign.

The largest addition was 48 units. With weights of 1, 2 and 0.5 for emission, arrival and relay, 1/4096 J/kg per unit and 75% recovery efficiency, that requires 0.015625 J/kg extra input. After recovery and delayed evaporation the model retains about 0.00977 J/kg more heat and loses 0.000977 mg/kg more water. This comparison excludes collision heat.

Experiments on [energy use at synapses](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [cooling in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) motivate separate parts of the calculation. The thresholds, costs and respiratory delay are model assumptions. We have no African grey measurements for these values. The calculation does not steer flight or grip.

## After the pressure disappears

In [moving branch case 569](tests/ReturnedRailChecks.cs), offset 0.375 ms, order 0, cycle 0, the load was gone at 19 ms. [Continuing the tissue and membrane states](src/PlantarAfferents.cs) with zero input still produced three emissions, three arrivals and two relay pulses. That adds up to ten signal units. The earlier forecast was 0.33. The learned combination predicted 9.61.

The [balance](src/HeatWaterBalance.cs) uses the ten units actually observed. Under the model assumptions, recovery requires 0.003255 J/kg, adds 0.002035 J/kg of heat and costs a net 0.000203 mg/kg of water. A forecast never spends energy.

A second load can invalidate the estimate. The top strip shows two simulated pressure pulses at the highest return speed. Only the first pulse is available at 24 ms. Below, dashed lines show the cost observed by 56 ms. Dots show estimates made before the second pulse could arrive. Shading starts when the second load stops returning.

![The predictions start together, separate over 16 repeated contacts and stay above zero for eight more contacts after the second load disappears.](return-pressure.svg)

[Duck bill nerve endings responded at the onset and end of mechanical stimulation](https://elifesciences.org/articles/84179). [Pacific parrotlets adjusted their grip on contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). Other experiments measured [ATP use at synapses](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [evaporative water loss in Australian parrots under heat stress](https://pubmed.ncbi.nlm.nih.gov/29440360/). These studies motivate separate questions about touch, energy and water. They do not measure an African grey's response to these loads.

## One millisecond later

![At 16 ms the rising channel crosses threshold in the first two conditions. It fires at 17 ms in the other two. The strips show which sampling offsets change the cost.](entry-phase.svg)

In [case 89](tests/ReturnedRailChecks.cs) a point approaches a moving support. After the last observation a change in relative acceleration reverses sign at 3 ms. Entry shifts from 4 to 4.011706 ms and speed from 240 to 239.205 mm/s. Here 1000 pixels represent one metre. The four rows show the original contact, time alone, speed alone and both changes.

At the top, V is the rising sensor's voltage before reset, divided by its threshold V*. At 16 ms the speed change alone brings it from 1.00298 to 0.99965. The first emission t1 slips one tick. The later emission at 26 ms disappears. Three fewer outgoing signals, their three arrivals and two fewer relay pulses reduce the 96 ms cost Σ from 29 to 19. The strips show changes from the original cost at each offset φ, with grey for zero. Shifting both contacts by half a millisecond gives 28.5 for each.

Under the [model assumptions](src/HeatWaterBalance.cs), ten fewer units reduce the replenishment requirement by 0.003255 J/kg, heat by 0.002035 J/kg and net water loss by 0.000203 mg/kg after recovery. Only actual events enter the balance.

[Parrotlet feet adjust on contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Chicken ankle receptors can respond briefly at onset](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Synaptic activity requires local ATP production](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [two Australian parrot species increased evaporation under heat stress](https://pubmed.ncbi.nlm.nih.gov/29440360/). These comparisons do not establish thresholds, clock rates or conversion factors for an African grey foot.

## Three signals and two later pulses

![Cumulative cost from 21 to 32 ms. Three signals cost three units at 22 ms. Their arrivals add six at 25 ms. Two later pulses bring the total to ten.](bounded-cost.svg)

In [contact 801](tests/Measure-SupportEdge.ps1) at offset 0.875 ms, order 2, cycle 2, three cells reach threshold at 22 ms even with the smallest possible next input. The turquoise steps show what was already certain at 21 ms. The queue was empty, yet those three signals would arrive at 25 ms. Two relay pulses followed at 26 and 29 ms in this replay, in orange.

[The foot model](src/PlantarAfferents.cs) checks zero and full pressure at each pad. Sustained and rising responses increase with pressure, while the falling response decreases. Their separate limits give a conservative range for the next emissions. By the time these reach the relay, earlier arrivals have already determined its starting state. Beyond that tick, different resets can change the outcome.

Only observed events affect the [energy, heat and water balance](src/HeatWaterBalance.cs). In this example ten units require 0.003255 J/kg to replenish. After recovery the heat change is +0.002035 J/kg and water changes by −0.000203 mg/kg. The time constants and conversions are simulation assumptions.

[Pacific parrotlets adjusted their toes and claws on contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). Other experiments measured [touch currents in duck bills](https://pubmed.ncbi.nlm.nih.gov/36607222/), [summation in chick auditory neurons](https://pubmed.ncbi.nlm.nih.gov/7983529/) and [evaporation and metabolism in two Australian parrots under heat stress](https://pubmed.ncbi.nlm.nih.gov/29440360/). None establishes the timing or cost of a sensory pulse in an African grey foot.

## One pulse after contact

![Pressure is zero at 18 ms. Three signals arrive at 19 ms. At 24 ms the relay crosses threshold as the synaptic input declines.](relay-window.svg)

This is contact 827 in [the moving branch replay](tests/Measure-SupportEdge.ps1), offset 0.875 ms, order 2, cycle 2. P shows mean pressure per millisecond. In the sustained pressure channel, three signals arrive at 19 ms. Their combined conductance g falls while the relay voltage V keeps rising. V is in threshold units, just before any reset.

When the data arrive at 21 ms the queue is empty and V is 0.713. A new pulse emitted at 22 ms can first arrive at 25 ms. The [synapse and membrane calculation](src/PlantarAfferents.cs) therefore has enough information for three ticks. V reaches 1.084 at 24 ms, the cell fires and V resets to zero. The same pulse occurred in 600 synthetic continuations with different subsequent loads.

That relay was the only event charged in the remaining window. Its half unit requires 0.000163 J/kg to replenish under the example assumptions. After recovery the heat change is +0.000102 J/kg and the water change is −0.000010 mg/kg. Forecasts never enter that balance.

[Slow responses summed in chick auditory neurons](https://pubmed.ncbi.nlm.nih.gov/7983529/). [Pacific parrotlets adjusted their toes and claws on contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Synaptic activity has an ATP cost](https://pubmed.ncbi.nlm.nih.gov/24529383/), and [researchers measured evaporation and metabolism in two Australian parrot species under heat stress](https://pubmed.ncbi.nlm.nih.gov/29440360/). These studies concern different tissues or species. The delay, voltage threshold and cost conversions here are numerical assumptions for the simulation.

## When pressure outlasts the pulses

Take contact 380 in the [point sample series](tests/Measure-PressurePoints.ps1) at 4 ms intervals. The first rising relay pulse came at 71 ms. At 72 ms, the foot model estimated a value of 0.926 for continued pressure at the next reading. There was still pressure at 76 ms. From just after 72 ms through 103 ms the three channels we track sent no further signals. The earlier pulse and the continuing pressure describe different things.

[The new connection](src/HeatWaterBalance.cs) uses the **forecast** of the loaded fraction as it stood at delivery. Later pressure readings can teach the pressure model. They cannot change this forecast retrospectively. Each foot learns the relation to signal cost only after the whole 32 ms window following the first pulse has elapsed.

In [moving branch case](tests/Measure-SupportEdge.ps1) 156, offset 0.375 ms, order 2, cycle 0, three incoming signals already accounted for six units. Even a low pressure forecast could only bring the estimate down to six. Seven units occurred. In this example, replenishment requires 0.002279 J/kg, eventually adding 0.001424 J/kg of heat and reducing water by 0.000142 mg/kg. Only observed events enter that calculation.

[Experiments at nerve terminals linked activity to local ATP demand](https://pubmed.ncbi.nlm.nih.gov/24529383/). [Pacific parrotlets adjusted their toes and claws on contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Metabolism and evaporation were measured in two Australian parrot species under heat stress](https://pubmed.ncbi.nlm.nih.gov/29440360/). The 32 ms window, the signal weights and the conversions above are simulation choices. We lack corresponding measurements in African grey feet.

## How long did the pressure drop take?

[Each foot](src/PlantarAfferents.cs) keeps track of two times when pressure data arrive. How long ago did the first rising pulse occur? How far apart were the last two measurements? The sum gives a rough time scale for the prediction. The model has no access to the next reading or its timestamp.

The model predicts the fraction of [the same toes](#what-the-next-sample-can-tell-us) that will still have positive input. Only a new measurement can complete an example. The foot learns the weights from completed examples during the session. A missing reading cannot teach that pressure fell to zero.

![Cumulative mean squared error falls below the earlier estimate in both runs with changing sampling intervals.](pressure-clock.svg)

[Point samples](tests/Measure-PressurePoints.ps1) with `-Cadence` use 384 triangular loads. On the left, each load appears at four rates in a shared history. On the right, intervals alternate within each load. Orange uses the pressure drop alone. Green adds time. The horizontal axis counts scored forecasts. Each curve starts at ten and includes the errors from the first nine.

[Pacific parrotlets adjust toes and claws on landing](https://pubmed.ncbi.nlm.nih.gov/31385573/). [A study of two Australian parrots measured evaporation and metabolism in the heat](https://pubmed.ncbi.nlm.nih.gov/29440360/). Neither study measures these timing weights or the cost of a sensory pulse in an African grey. Those quantities are model assumptions.

## What the next sample can tell us

[The foot model](src/PlantarAfferents.cs) follows a burst after more than 32 ms without a rising relay on that foot. It selects the toes that fired together at the start and still have a positive input when the packet arrives. If three qualify and two still have pressure at the next measurement, the result is 2/3. The foot learns from one example.

A missing measurement gives no result. A measured zero counts. Interpolated ticks, other toes and repeated readings at the same time cannot supply extra outcomes. Each foot keeps separate estimates for point samples and for each duration of an interval mean. An interruption discards unfinished predictions. Completed evidence stays in session memory.

![Error at four sampling intervals. Including the pressure drop helps at 1, 4 and 8 ms. At 16 ms error rises slightly.](pressure-persistence.svg)

[The point comparison](tests/Measure-PressurePoints.ps1) samples the same 384 triangular loads at each interval. Orange A uses the historical mean. Green B also uses the pressure drop. The bars show mean squared error over n forecasts with earlier evidence. At 4 ms error fell from **0.2078 to 0.0609**. At 16 ms it rose from **0.0262 to 0.0275**. Only three of the 122 eligible observations at 16 ms retained pressure. A longer interval changes both the time being predicted and which contacts qualify.

[Pacific parrotlets adapt their toe movements to the surface](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Rapidly adapting sensory fibres have been measured in duck bills](https://pubmed.ncbi.nlm.nih.gov/29109250/). These studies concern different species and tissues. The forecast, its time window and its weights are engineering choices. A positive sample alone cannot establish a secure grip.

## Where the energy goes during contact

[The contact model](src/HeatWaterBalance.cs) now separates energy in relative motion, energy stored elastically and energy lost during deformation. The three add up to the initial relative kinetic energy at each instant. During unloading, energy returned by the contact is already in motion. Adding it again would count it twice.

![Two force curves. At 21 ms the upper curve has reached zero and the lower curve is still above zero.](contact-energy.svg)

The branch and body have equal mass in this example. They approach at 0.245833 m/s relative to each other. In this elastic control the load lasts 20.5 ms. Orange marks its end. The shaded part gives the impulse over the last millisecond before the yellow signal. The numbers at right show mean and final force per kg of bird.

- **Top.** Touch began at 0.375 ms. At the signal the gap was 30.73 µm. The mean force over that last millisecond was still 1.103 N/kg.
- **Bottom.** Touch began at 0.875 ms. At the signal the load was 1.082 N/kg and 49.84 µJ/kg remained stored.

Both had spent 12.5 signal units by then. Above baseline, the model had stored 0.003645 J/kg of signal heat and evaporated 0.000054 mg/kg of water. Another 0.000472 mg/kg was pending. We keep that amount out of current losses.

[Pacific parrotlets adjust their feet to the surface at touchdown](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Turkey landings show temporary tendon storage before muscle absorbs energy](https://pubmed.ncbi.nlm.nih.gov/21957134/). [Two Australian parrot species increased metabolic rate and evaporative water loss in heat](https://pubmed.ncbi.nlm.nih.gov/29440360/). These comparisons do not supply timing, stiffness or metabolic costs for an African grey foot.

## How much weight should the delay get?

An early pulse can follow a short, sharp load or a longer one. [The signal forecast](src/HeatWaterBalance.cs) now compares four estimates of the remaining cost up to the same deadline. A uses the pressure status at the first rising pulse. B adds the delay since pressure began. C averages A and B. D learns a weight from earlier completed bursts, separately for each foot and pressure status.

![Mean squared error for four estimates. B has the lowest error in rows one and three. C has the lowest error in row two.](signal-calibration.svg)

From top to bottom the inputs were a 20 ms half sine, triangles of 9–42 ms and triangles that switched from 13 to 33 ms. The horizontal axis shows mean squared error over the scored contacts. For the middle row, D reduced B’s **77.782 to 75.349**. C scored **74.499**. D also lost a little accuracy against B in the other two rows.

Run [the pressure replay](tests/Measure-PressureTransfer.ps1) with `-Calibrated -Details` for seeds 732 through 747. Pool scored predictions by shape. Each sequence starts fresh with 384 inputs. The earlier seed 731 stays outside this comparison. In [the moving branch replay](tests/Measure-SupportEdge.ps1) with `-LagCalibration`, error rose from 2.667 to 2.678 at 0.375 ms and from 0.992 to 1.002 at 0.875 ms. All 55,242 rows retained the earlier pulse, energy, heat and water values. Only actual signals incur a cost.

[Pacific parrotlets adjust their toes and claws on contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). [A study of two Australian parrots measured metabolic rate and evaporative water loss in heat](https://pubmed.ncbi.nlm.nih.gov/29440360/). Neither study gives a cost per foot signal for an African grey. The simulated loads, costs and learning rule are model assumptions.

## The first tick of pressure

For a rising pulse, [the foot sensor](src/PlantarAfferents.cs) looks back over 32 ticks, including the pulse itself. It looks for a single change from zero to positive pressure on the toe that fired. If several toes fire together, each must have the same unambiguous start. Without one, the forecast falls back to the earlier pressure grouping. An onset in the pulse interval gives a delay of zero. An unknown delay stays unknown.

![Three replay positions with delays of 18, 17 and 18 ms. The estimate using delay improves in positions 819 and 831 and underestimates position 804.](pressure-lag.svg)

The horizontal scale shows remaining signal cost. Orange circles use the previous estimate. Green squares add the delay. The yellow mark shows the cost that followed. All three examples come from the permuted order with first touch at 0.375 ms and a packet offset of 20 ms.

Positions 804 and 831 both had an 18 ms delay and three incoming pulses. The costs were **16.5 and 7 units**. In position 804 the new estimate fell from 11.13 to 7.92 and missed by more. Replenishing the actual cost took 0.005371 J/kg in [the model](src/HeatWaterBalance.cs). Its final contribution was +0.003357 J/kg of heat and −0.000336 mg/kg of water. Forecast errors draw no energy.

[Pacific parrotlets vary their toe and claw movements after contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). Our timing comes from simulated pressure samples, including interpolated inputs when the sensor uses them. We have no measured delay or cost per nerve impulse for an African grey foot. The intervals, energy conversion and averaging rule are assumptions.

## Two bursts on one clock

The first relay pulse for rising pressure occurs at tick 18 in both examples. At tick 20, three incoming impulses are already in transit in case 5. In case 9 all three will be emitted at tick 21. The model knows about the first group when it forecasts. It can only estimate the second.

![In cases 5 and 9 the costs still to come at tick 20 are 7 and 10. After tick 24 both have 0.5 left. After tick 28 both have zero.](pulse-deadline.svg)

The orange diamond marks emissions, green squares mark arrivals and purple circles mark relay pulses. Numbers above the lines are costs incurred on that tick. Yellow boxes total costs **after** the marked tick through tick 50. The clock starts 0.375 ms before contact. These are positions 5 and 9 in the descending sequence.

The seven remaining units in case 5 at tick 20 imply 0.002279 J/kg of replenishment. Under the [same assumptions as before](#three-pulses-already-on-the-way), the final contributions are +0.001424 J/kg of heat and −0.000142 mg/kg of water. At tick 24 only half a unit remains. Both forecasts are readouts. Neither spends energy.

[Recordings in duck bills](https://pmc.ncbi.nlm.nih.gov/articles/PMC9833821/) show rapidly adapting responses to changes in pressure. [Pacific parrotlets adjust their toes and claws on contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). These observations motivate checking the timing. The 3 ms transmission delay, 32 ms interval and cost factors in [the model](src/HeatWaterBalance.cs) are numerical assumptions. We have no corresponding calibration for an African grey foot.

## Three pulses already on the way

In position 150 of the ascending speed sequence with zero delay, the foot leaves the surface at 20.5 ms. The relay for rising pressure fires for the first time at 21 ms. [The last pressure interval](#the-last-millisecond-of-pressure) still contains half a millisecond of contact.

Three pulses already travelling to the terminals will cost six units on arrival. The foot model learns the remaining cost from completed observations. Its estimate for the next 32 ms was 6.012 units using all earlier bursts and 6.375 using the four earlier bursts with positive input. The measured total was 6.5. One further relay pulse accounts for the half unit.

In the [energy calculation](src/HeatWaterBalance.cs), replenishing 6.5 units at the assumed efficiency takes 0.002116 J/kg. Once recovery and breathing have settled, the model attributes **+0.001322 J/kg of heat and −0.000132 mg/kg of water** to that cost. These values describe the same events. Predictions never draw energy from the body.

[Pacific parrotlets adjust toe and claw movements after touchdown](https://pubmed.ncbi.nlm.nih.gov/31385573/). [A study of galahs and mulga parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) measured metabolism and evaporative water loss in heat. Neither study supplies a 32 ms learning interval or a cost per impulse for African greys. Those are model assumptions.

## The last millisecond of pressure

In simulated approach 1 the force reaches zero at 20.5 ms. The outline shows the millisecond of pressure input used for each reading. The orange dot marks the first relay pulse for rising pressure. The green band ends at release. The left labels give the closing speed and the delay from the start of the sensor clock to first touch.

![The 19.750 ms pulse occurs under load. At 20.625 ms the input interval still contains pressure. At 22.000 ms the entire interval is unloaded.](support-window.svg)

The middle case matters. A positive average can coexist with zero force at the instant of the pulse. We repeated the [coupled tissue calculation](#what-changes-within-one-millisecond) at two speed limits for 4,770 approaches and eight offsets. Each row accounts for all 76,320 cases.

| Restitution | First pulse under load | Load ended within its interval, including the endpoint | Entire interval unloaded | No rising pulse |
|---|---:|---:|---:|---:|
| 0.25 | 0 | 0 | 71,940 | 4,380 |
| 0.50 | 0 | 0 | 76,320 | 0 |
| 1.00 | 58,560 | 9,030 | 8,730 | 0 |

In the elastic case, 83,780 of all 151,370 rising pulses coincided with zero pressure input on their own toe. Later pulses count here too. [The exporter](tests/Measure-SupportEdge.ps1) with `-RelaySupport` totals the three channels’ signal costs, heat and water changes across eight separate 128 ms calculations per speed. Pulses remain in the energy balance even after pressure disappears.

In [the panel source](src/CareReading.cs), the foot tooltip uses the last 250 ms. It pairs each rising pulse with the three pads of its own toe and separates point samples, interpolated values and interval means. Missing history produces no count. The panel cannot recover the instant of physical release from an average. [Pacific parrotlets use their toe pads and claws together](https://pubmed.ncbi.nlm.nih.gov/31385573/). These numerical cases give no estimate of grip success in African greys.

## What changes within one millisecond?

A pressure sensor compares the current deformation of a pad with a slower reference. The earlier calculation fed the final strain of each millisecond to that reference for the entire interval. A [second calculation](src/PlantarAfferents.cs) now follows strain as it changes within the interval. Both hold the same mean pressure constant during each tick. The tissue and reference time constants are 12 and 60 ms.

![At 17 ms the orange trace reaches 0.99792 of threshold and the green trace reaches 1.00617. The green trace stops when the sensor fires.](threshold.svg)

At the lower speed limit in approach 51, the load ended at 12.8125 ms. The chart shows voltage divided by threshold just before the sensor checks for a pulse. At 17 ms the orange calculation reached 0.99792 and the green one reached 1.00617. In the green case, the pulse arrived at 20 ms and the relay fired at 25 ms. With this sampling schedule, signal cost over 128 ms rose from zero to 9.5 units. Replenishment and evaporation added 0.00193 J/kg of heat and used 0.000193 mg/kg of water.

| Restitution | New relay pulse where none occurred | First pulse earlier | Higher signal cost | Lower signal cost |
|---|---:|---:|---:|---:|
| 0.25 | 340 | 4,210 | 1,020 | 0 |
| 0.50 | 0 | 3,900 | 2,740 | 0 |
| 1.00 | 0 | 3,570 | 2,300 | 1,250 |

Each row compares 4,770 simulated approaches at both speed limits and [eight sampling offsets](#one-landing-on-eight-sampling-schedules). The first two columns count rising pressure relay pulses. A timing comparison requires a pulse in both calculations. Costs include all three pressure channels. Run [the measurement](tests/Measure-SupportEdge.ps1) with `-TissueLag`.

[Recordings in duck bills](https://pmc.ncbi.nlm.nih.gov/articles/PMC9833821/) show that the changing part of a mechanical stimulus matters to touch receptors. We have no corresponding measurements for African grey feet. The two time constants, threshold and metabolic factors are model choices. This test shows sensitivity to integration and leaves the landing solver unchanged.

## One landing on eight sampling schedules

When does the foot first touch the branch relative to a sensor tick? In the [earlier calculation](#where-is-the-foot-when-the-signal-arrives) the two clocks started together. We now shift contact by 0 to 0.875 ms in steps of 0.125 ms. Each pressure reading includes the unloaded part of its millisecond. The total impulse stays fixed.

![Eight offsets from 0 to 0.875 ms. Six relay pulses precede release, one coincides with release and one follows it.](contact-phase.svg)

The horizontal axis shows the delay to first touch. The vertical axis measures time **from touch** to the first rising pressure relay pulse. At 0.251 m/s in approach 1, the load ends at 20.5 ms. Shifting touch from 0.250 to 0.375 ms moves the pulse from 19.750 to 20.625 ms. At the latter reading, a gap of 0.0314 mm has opened.

| Restitution | Timing category changed | Pulse both before and after release across offsets | Signal cost changed |
|---|---:|---:|---:|
| 0.25 | 0 | 0 | 840 |
| 0.50 | 0 | 0 | 1,920 |
| 1.00 | 2,590 | 2,010 | 2,980 |

Each row covers both speed limits of 4,770 synthetic approaches. We distinguished load, exact release, separation and no pulse. Eight offsets sample the possibilities. The counts give no frequency for living birds.

The upper speed in approach 1,514 kept the first pulse under load at all eight offsets. Yet the three pressure channels cost 38 to 48.5 units over 128 ms in the elastic case. After replenishment and evaporation, extra heat ranged from 0.00773 to 0.00987 J/kg and water loss from 0.000773 to 0.000987 mg/kg. The spread measures sensitivity to the sampling clock.

Run [the exporter](tests/Measure-SupportEdge.ps1) with `-ContactPhase`. [Roderick and colleagues](https://pubmed.ncbi.nlm.nih.gov/31385573/) observed claw movements lasting 1–2 ms in Pacific parrotlets. That finding motivates checking time resolution. Our pressure clock, signal costs and cooling factors remain model assumptions without African grey calibration.

## Where is the foot when the signal arrives?

The [contact model](src/HeatWaterBalance.cs) now follows both the foot and the moving branch from first touch. On the chart, green marks the loaded interval shown from 10 ms onward. **E** marks the first pulse emitted by the rising pressure channel, **A** its arrival at the relay, and **R** the first pulse emitted by the relay. Times start at first touch.

![At 0.190 m/s the relay fires at 22 ms with a gap of 0.285 mm. At 0.251 m/s it fires at 20 ms under 1.473 N/kg of load. Unloading ends at 20.5 ms.](signal-time.svg)

In 1,810 of 4,770 simulated approaches with elastic rebound, the two speed limits placed R on opposite sides of release. The limits allow for a change in speed after the first forecast. They bound the possibilities without establishing that both speeds can occur on a particular flight.

| Restitution | Load ends | R under load | R after release | No R | Signal cost after release |
|---|---:|---:|---:|---:|---:|
| 0.25 | 12.8125 ms | 0 | 8,950 | 590 | 78.70% |
| 0.50 | 15.375 ms | 0 | 9,540 | 0 | 48.32% |
| 1.00 | 20.5 ms | 7,650 | 1,890 | 0 | 31.16% |

Each row covers 9,540 speed limits. The last column divides the pooled cost after release by the total over 128 ms across all three pressure channels. The sensors integrate pressure over each millisecond. Load and clearance are sampled at the end of the tick. A pulse can arrive after pressure has vanished. Silence alone cannot rule out contact either.

Run [the exporter](tests/Measure-SupportEdge.ps1) with `-SignalTime`. It also reports heat and water changes from replenishing signal energy. The one-dimensional model retains residual deformation as the surfaces separate. It makes no prediction about grip. [Pacific parrotlet landings](https://pubmed.ncbi.nlm.nih.gov/31385573/) and [leg nerve pathways in pigeons](https://pubmed.ncbi.nlm.nih.gov/7496821/) provide comparisons. The masses, pulse delays and energy costs are assumptions for this calculation. Their values remain unmeasured here for African greys.

## When the load peaks later

In simulated approach 77, a moving branch and an approaching foot could meet at different speeds after the first prediction. At the upper limit of 0.31910 m/s we compared two normal loads lasting 15.375 ms. Both reached 24.45 N/kg and delivered 0.23932 N·s/kg.

![The teal load peaks at 7.688 ms and the orange load at 10.250 ms. Their first rising pressure relay pulses occur at 18 and 19 ms.](contact-load.svg)

The teal curve is a symmetric half sine. The orange curve follows [a contact model](src/HeatWaterBalance.cs) with a 10.25 ms compression and a shorter unloading phase. The lower traces mark only the first rising pressure pulse. Over 128 ms the two profiles cost **28.5 and 19 units** across the three pressure channels. After replenishment and evaporation, the corresponding extra heat was 0.00580 and 0.00387 J/kg, and the water changes were −0.000580 and −0.000387 mg/kg. Impact heat was 0.00477 J/kg in both cases and is tracked separately.

| Restitution e | First pulse later | Higher signal cost | Lower signal cost |
|---|---:|---:|---:|
| 0.25 | 8,950 | 20 | 0 |
| 0.50 | 8,240 | 0 | 1,160 |
| 1.00 | 0 | 0 | 0 |

Each row compares both speed limits of 4,770 synthetic approaches, giving 9,540 comparisons. We saw no change in whether a first rising pulse occurred. In the elastic control the two curves coincided. Run [the exporter](tests/Measure-SupportEdge.ps1) with `-Yielding` on an isolated build.

At *e* = 0.50, the higher speed brought the first pulse forward in all 4,770 pairs under both profiles. The size of that advance depended on the profile in 1,220 pairs. For example, in approach 75 the lower speed produced a pulse at 20 ms in both models. At the higher speed the pulse arrived at 18 ms on the symmetric curve and 19 ms on the orange curve.

For compression time *C*, unloading lasts *eC*. Each phase is a quarter wave. Force reaches zero after recovering a fraction *e²* of the maximum compression. The area between the loading and unloading lines in force versus displacement equals the mechanical energy loss. The displacement is a model of relative closure during contact. It does not establish tissue damage, lasting deformation or grip.

[Pacific parrotlets adjusted their feet to the landing surface](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Cooling in Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) was studied separately. Equal effective masses, the load curves, the 25% heat fraction and the [sensory energy and water factors](#after-the-reserves-refill) are model assumptions. We have no African grey measurements for these values.

## When does the water balance turn negative?

The [previous calculation](#after-the-reserves-refill) used a 40 ms time constant for evaporation associated with replenishing sensory energy. We kept the pressure samples fixed for each approach speed and changed only this constant. Here is the first millisecond when the extra water balance fell below −10⁻¹² mg/kg in approach 75 with a 16 ms contact load.

| Time constant | Lower speed limit | Upper speed limit |
|---|---:|---:|
| Immediate | 18 | 14 |
| 10 ms | 33 | 29 |
| 40 ms | 65 | 61 |
| 160 ms | After the observation | After the observation |

With the 160 ms time constant, the balance was still positive at the 128 ms cutoff. With no further signal charges, it eventually reached **−0.00019328 mg/kg** at either speed. The final extra heat was about **0.001933 J/kg** in both cases. The time constant changed when the loss appeared. It left the totals unchanged.

[Replay both speed limits](tests/Measure-RecoveryLag.ps1) with `-ChecksFolder` pointing to an isolated build. The 48 cases cover approaches 75 and 79, three load durations and four time constants. A blank time means no crossing through 128 ms. Some contacts incurred no modeled signal cost at all.

[Pacific parrotlet landings](https://pubmed.ncbi.nlm.nih.gov/31385573/) and [evaporative cooling in Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) were studied separately. These times are assumptions for a sensitivity check. They establish no respiratory timing for African greys.

## After the reserves refill

At 20 ms, 7,850 simulated contacts still had energy to replenish. At 128 ms, both stores had refilled in every case. Yet **20,520** of the 28,620 speed limits still had some extra respiratory evaporation pending. Those amounts have not yet left the model.

| Load | Energy outstanding at 20 ms | More signals charged after 20 ms | Evaporation pending at 128 ms |
|---|---:|---:|---:|
| 8 ms | 370 | 160 | 8,130 |
| 16 ms | 7,440 | 5,760 | 7,500 |
| 32 ms | 40 | 4,890 | 4,890 |

Each row covers both speed limits of 4,770 simulated approaches to a moving perch. Compare the [previous partial count](#two-approach-speeds-for-the-same-branch) with [the full interval](tests/Measure-SupportEdge.ps1) using `-Fourth` and `-RecoveryCost`. Match the approach number, duration and speed limit. For example, in pair 75 at 16 ms the two partial costs were 9 and 0. Both reached 9.5 units by 128 ms. The two pending losses then differed by about 0.00000381 mg/kg.

The [new calculation](src/HeatWaterBalance.cs) asks what remains above baseline if all additional signal charges stop at the observation boundary. This deliberately excludes even arrivals still in transit. A separate continuation supplied the later pressure samples. We keep impact heat and its cooling equivalent separate.

With outstanding energy *D* and pending evaporation *P*, replenishment requires *I = D / 0.75*. Future evaporative loss is *E = P + 0.1875 I*. Extra water balance changes by *0.125 I − E* mg/kg and stored heat by *I − D − 2 E* J/kg. The draw *D* already contributed to heat. We checked both balances against 2,000 individual steps with immediate and delayed evaporation.

The rates, 40 ms delay constant and signal prices of 1, 2 and 0.5 units at 1/4096 J/kg per unit are illustrative. [Foot contact in Pacific parrotlets](https://pubmed.ncbi.nlm.nih.gov/31385573/) and [cooling in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide separate comparisons. Neither measured these quantities in an African grey.

## Two approach speeds for the same branch

For each simulated landing we paired the slower and faster limits allowed by a change in relative speed after prediction. We asked whether the first rising pressure relay pulse had occurred by 20 ms. Some limits may be unreachable.

| Load duration | Both limits | Faster only | Slower only | Neither | More heat but lower partial signal cost at the faster limit |
|---|---:|---:|---:|---:|---:|
| 8 ms | 3,220 | 1,550 | 0 | 0 | 190 |
| 16 ms | 0 | 1,740 | 0 | 3,030 | 350 |
| 32 ms | 0 | 0 | 0 | 4,770 | 0 |

[Reproduce the pairs](tests/Measure-PerchEndpoints.ps1) with `-ChecksFolder` pointing to an isolated test build. Each row covers 4,770 pairs. The last column is a separate comparison. A faster impact can move a pulse outside the times sampled for the partial cost. It tells us nothing about savings over a whole landing.

For relative speed *v* in m/s the model assigns *v²/16* J/kg of heat and *v²/32* mg/kg as a cooling water equivalent. These are assumptions. Water use is unmeasured. [Roderick and colleagues](https://pubmed.ncbi.nlm.nih.gov/31385573/) documented surface-dependent foot and claw movements in Pacific parrotlets. The pulse times and energy factors here have no such calibration for African greys.

## When does the next pressure reading matter?

A signal emitted in the next millisecond can reach a relay three milliseconds later. Before taking that measurement, the [sensor model](src/PlantarAfferents.cs) tries the lowest and highest allowed loads on a copy of each pressure sensor. It follows the signals through the existing synapses. Both copies share the same relay state until the fourth step.

The [panel](src/CareReading.cs) distinguishes a pulse that must occur, one that cannot occur and one that depends on the next load. If the fourth step must be quiet, [memory](src/ToeSequence.cs) can narrow the comparison by another millisecond. If both outcomes remain possible, only the first three steps count as known. No prediction becomes a training observation. After the fourth step the two copies can have different reset times, so the same argument no longer applies.

![Pressure on two pads at 18 ms. The first rising pulse came at 22 ms for 464 inputs and 21 ms for 537 inputs.](pressure-step.svg)

[Replay the curve](tests/Measure-FourthPressure.ps1) with `-ChecksFolder` pointing to an isolated test build. Two pads start unloaded, carry 0.4 at steps 1–17, take one of 1,001 equally spaced loads at step 18 and then return to zero. The horizontal axis is normalized load. The vertical axis gives the time of the first pulse at the relay. Both groups eventually responded.

In [Pepperberg’s experiment](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/), Alex could report when two objects shared none of the attributes being compared. We use a related distinction from *The Alex Studies* when scoring observations. A response that has yet to arrive differs from a completed observation with no response. [Duck bill recordings](https://pubmed.ncbi.nlm.nih.gov/36607222/) document firing during mechanical changes in another species and tissue. The three millisecond delay and the load scale here are numerical assumptions.

## How long can the relay run ahead?

In this model a new pulse takes three steps to reach the next cell. From the end of step 14, the earliest new emission is at step 15 and the earliest it can arrive is step 18. For steps 15–17 a [copy of the relay](src/PlantarAfferents.cs) can use just the pulses in transit, residual conductance, membrane voltage and recovery time. The calculation assumes the stream continues.

![Before reset, both voltages rise from 0.361 at 14 ms to 0.823 at 17 ms. At 18 ms, the blue trace stays below 1 and the orange trace crosses it.](relay-delay.svg)

The plot shows voltage relative to threshold, just before any reset. In [one test](tests/ReturnedRailChecks.cs), three pads start at 0.420, 0.245 and 0.235. At 15 ms the first stays at 0.420 in blue and rises to 1 in orange. Only the orange case fires at 18 ms in the channel for sustained pressure.

The [panel](src/CareReading.cs) separates what earlier contacts suggest from what the present state can resolve. If the copied relay stays quiet, the [memory](src/ToeSequence.cs) compares the remaining interval with earlier contacts still quiet at that later time. A missing comparison stays blank. This follows the distinction between absent evidence and a measured absence in *The Alex Studies*. [Alex’s experiment](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) concerned shared attributes of objects. It supplies no nerve timing.

[Recordings in duck bills](https://pubmed.ncbi.nlm.nih.gov/36607222/) showed currents and firing during changes in mechanical stimulation. Species, tissue and measurement differ here. The delay and voltage threshold are simulation parameters.

## What can be predicted before the next sample?

[The readout](src/CareReading.cs) now asks two questions while the second foot’s rising pressure relay is quiet. How likely is a first pulse in the next 3 ms? How likely is one before the original 125 ms window ends? If only 1 ms remains, both questions cover that last millisecond.

[The memory](src/ToeSequence.cs) matches the opening foot, active toes and whether a rising signal was already travelling from the other foot. At 6 ms it sets aside past cases that had already responded by then. Complete trials without a response stay in the comparison. With no matching history the display withholds the percentage. A pulse, a recording gap or the deadline closes the readout. Reading it never adds an observation.

In [Pepperberg’s study](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/), Alex could report when two objects shared no attribute under consideration. We borrowed a distinction from *The Alex Studies* for this measurement. A missing observation cannot establish absence. The foot calculation tests timing alone.

| Elapsed | Scored | Short, all | Short, still quiet | To 125 ms, all | To 125 ms, still quiet |
|---:|---:|---:|---:|---:|---:|
| 0 ms | 126 | 0.00601 | 0.00601 | 0.10930 | 0.10930 |
| 4 ms | 94 | 0.12168 | 0.12363 | 0.15123 | 0.12363 |
| 6 ms | 62 | 0.11061 | 0.01149 | 0.33076 | 0.18684 |
| 8 ms | 47 | 0.00407 | 0.00797 | 0.29448 | 0.23929 |
| 19 ms | 47 | 0.29448 | 0.23929 | 0.29448 | 0.23929 |
| 20 ms | 15 | 0.00180 | 0.02252 | 0.00180 | 0.02252 |
| 124 ms | 15 | 0.00180 | 0.02252 | 0.00180 | 0.02252 |

[Reproduce the scores](tests/Compare-Upcoming.ps1) with `-ChecksFolder` pointing to the separate test build. We read the same 128 synthetic events seven times, then exchanged the feet. Both directions gave identical mean squared errors. Lower is better. Both estimates count first responses inside exactly the same future interval. One divides by all previous matches, the other only by those still quiet. Both add one to the numerator and two to the denominator.

At **20 ms** the smaller history made the estimate worse. Only silent trials remained, so the added count carried more weight. The test sequence repeats and the seven readings per event overlap. These scores cannot estimate performance on a real landing.

## What is still in the future?

[Schloegl and colleagues](https://pmc.ncbi.nlm.nih.gov/articles/PMC3441070/) found that grey parrots could use the lack of a rattle from a shaken container. Performance depended on how the container moved. That qualification matters alongside the distinction in *The Alex Studies* between a [demonstrated absence](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) and an incomplete observation. Here we test a timing calculation. It cannot establish that Jako reasons by exclusion.

![Out of 128 trials per row, orange counts second responses already delivered, teal counts future forecasts scored and grey counts first examples.](packet-window.svg)

Each row contains the same 128 artificial contacts. Orange marks responses already present when the opening packet ends. Teal marks forecasts we can still score. Grey marks two first examples without a history. One millisecond measurements stay in the same order throughout.

[The new comparison](src/ToeSequence.cs) asks how long the second relay has stayed quiet. If 7 ms have passed, a previous response at 6 ms cannot represent what happens next. We compare the original forecast with one learned from previous windows still quiet at 7 ms, including complete windows with no response. A recording gap cancels the observation. The original 125 ms deadline stays fixed.

At 16 ms, mean squared error over **66** eligible trials fell from **0.02579 to 0.02032**. In the first half of the 32 ms series it rose slightly, from 0.06574 to 0.06596. Compare estimates within each row. The eligible trials and time left vary across rows. The [display](src/CareReading.cs) separates responses already delivered from later ones. This measures buffering inside a packet. The desktop still supplies individual poses.

## When two feet send one packet

Suppose a reading arrives every 16 ms. It may contain one pressure value, a mean over the interval or sixteen separate 1 ms means. Only the last preserves the order of the recorded changes within that interval.

[The new input](src/PlantarAfferents.cs) checks the whole packet before processing the first row. A duplicate, a gap in the sequence or a bad final row rejects the entire packet. The sender can supply the missing data or start a fresh stream. The timing memory sees each valid row once in capture order. The [panel](src/CareReading.cs) reports the widest source interval and distinguishes interpolated steps from interval means.

| 128 synthetic pairs delivered every 16 ms | No opening | Joint opening | One foot first | Then a second relay response |
|---|---:|---:|---:|---:|
| One point | 56 | 20 | 52 | 0 |
| One interval mean | 16 | 32 | 80 | 0 |
| Sixteen individual means | 0 | 0 | 128 | 128 |

The last column is a subset of the preceding one. It counts a response within 125 ms after the opening sample. It cannot establish the order of physical contact. In a separate replay of 256 windows, delivering the same 1 ms records individually, in groups of 16 or in varying batches gave identical relay histories and timing scores. The calculation does not remove delivery latency.

[Duck bill recordings](https://pmc.ncbi.nlm.nih.gov/articles/PMC9833821/) show transient responses to changing stimulation. They do not calibrate a grey parrot’s foot. The caution from [Alex’s work on absence](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) applies here as a measurement principle. A missed observation cannot establish that the event was absent.

## What is already on the way?

When the first foot’s relay fires, a signal from the second foot may already be travelling. [The sensory model](src/PlantarAfferents.cs) checks the last three milliseconds of emissions at the end of the opening pressure sample. A spike due exactly then has already arrived. If both feet’s relays fire in that same sample, neither leads.

[The new memory](src/ToeSequence.cs) learns when the other foot’s rising relay will first fire. For each of the next 125 milliseconds it asks whether that has happened yet. A complete silent window counts. A gap cancels the observation. We start comparing errors only after the same leading foot and toe group have experienced both conditions. This follows a distinction from *The Alex Studies* and [the work on absence](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/). Missing evidence cannot establish absence. The foot model makes no claim about concept learning.

![Mean squared timing error for pairs of trials. Using the signal in transit helps before trial 33 and hurts just after the change.](relay-timing.svg)

**A** pools both conditions. **B** separates them by whether a signal is in transit. **C** also separates them and halves the weight of older evidence every four matching episodes. Each point averages two trials. Lower is better.

| Trials | A | B | C |
|---|---:|---:|---:|
| 3–32 | 0.03761 | 0.02252 | 0.03312 |
| 33–64 after the change | 0.02307 | 0.03706 | 0.02822 |
| 33–64 without a change, separate control | 0.02899 | 0.00170 | 0.01510 |

[Replay with `-Transit`](tests/Measure-SupportEdge.ps1). Both loads originally began together. From trial 33 the 16 ms load began 2 ms earlier and the 32 ms load 12 ms earlier, relative to the 8 ms load. Swapping feet reproduced the scores. The [read-only panel](src/CareReading.cs) reports A and B. The 3 ms transmission time is a model setting. [Duck bill recordings](https://pmc.ncbi.nlm.nih.gov/articles/PMC1350217/) show rapidly adapting units in another species and tissue. They provide no timing calibration for grey parrot toes.

## Can one surprise confirm itself?

A sound has usually accompanied a pair of shapes. This time one is missing. How much should that single surprise count against the missing shape next time? In [Pepperberg’s study with Alex](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/), the bird could report that two visible objects shared no attribute under consideration. That distinction in *The Alex Studies* matters here. An incomplete view leaves the outcome unknown. We skip the whole update. The software measures prediction error and cannot establish comprehension.

[The new comparison](src/SightForecast.cs) keeps evidence separately for each sound and target. For each completed contrast, multiply the sound’s change to the forecast by the error of the scene alone. Let `S` be the sum of those contributions after decay and `Q` the sum of their individual squares after decay. For a negative weight, keep the fraction `max(0, 1 − Q/S²)`. This removes each observation’s product with itself. One observation gives zero support. Two consistent ones can give some. Different windows can still be correlated.

| Mean squared error over 200 runs | Nonnegative | Signed | With corroboration |
|---|---:|---:|---:|
| Stable associations | 0.194828 | 0.172726 | 0.175174 |
| Random targets | 0.255153 | 0.255203 | 0.255182 |

Against the signed forecast, corroboration helped in **129 of 200** random runs and hurt in all 200 stable runs. The [panel](src/CareReading.cs) shows a separate score. Reproduce with [the noise script](tests/Measure-TargetNoise.ps1) using `-CoherentTarget -FirstSeed 477000` and [the paired replay](tests/Measure-SightForecast.ps1) using `-CoherentTarget`. All 8,192 replay rows agreed with a separate reconstruction to within 10⁻¹².

## When a clue points the other way

Suppose a scene predicts a target with probability 0.50. Adding the sound initially suggests 0.75. [The earlier model](#how-much-should-each-sound-rely-on-the-target) could reduce that estimate to 0.50. The new comparison can go below it. A learned weight of −0.4 would give `0.50 − 0.4 × (0.75 − 0.50) = 0.40`.

The [two estimates](src/SightForecast.cs) use the same observations and the same nonnegative starting weight. We changed the allowed lower bound from 0 to −1 for the second estimate. Only evidence from this word and target can reverse the sign. We keep probabilities between zero and one. An unresolved sighting withholds the whole update. The [panel](src/CareReading.cs) reports prediction errors and counts returns where the forecasts actually differed.

In the [single reversal](tests/Measure-SightForecast.ps1) with `-SignedTarget`, the first difference appeared on return 9. At the switch on return 65, squared error **rose from 0.3663 to 0.4133**. Across all 128 returns the mean fell from 0.1909 to 0.1659. Switching every eight returns erased that advantage.

![For random targets, the new forecast reduced error in 54 runs and increased it in 146. Bars sorted by difference.](opposing-cues.svg)

Each bar represents one of 200 runs with **random targets**, ordered by the change in mean squared error. Below zero, allowing the sign to reverse helped. The average cost in this control was small, about +0.000083.

| Second set of seeds, 256 windows per run | Earlier weight | Signed weight | Runs with lower error |
|---|---:|---:|---:|
| Stable associations | 0.19493 | 0.17296 | 200/200 |
| Random targets | 0.25521 | 0.25529 | 54/200 |
| Both associations may switch | 0.24288 | 0.24083 | 194/200 |
| Only B has a random target | 0.22508 | 0.21415 | 200/200 |

[Replay](tests/Measure-TargetNoise.ps1) with `-SignedTarget -FirstSeed 877000`. The two estimates share each random sequence. These synthetic runs test forecasts of visual classes. [Pepperberg’s study with Alex](https://pubmed.ncbi.nlm.nih.gov/16812572/) and [chapter 6](https://ereader.perlego.com/1/book/1812692/12) motivated distinguishing evidence of absence from missing evidence. The test establishes neither conceptual understanding nor a biological inhibitory mechanism.

## How much should each sound rely on the target?

[The last comparison](#when-two-targets-part-company) left us with two forecasts for each visible class. One uses a common weight across classes. The other gives each class a separate weight. The [new estimator](src/SightForecast.cs) learns how to combine their probabilities for each word. It scores the combination before learning from the outcome.

![The next target weight stays at one for stable sound A and falls unevenly for sound B, ending at 0.116.](target-share.svg)

The horizontal axis counts returns. The vertical axis gives the share of the class-specific forecast **for the next occurrence**. The shaded blocks mark the times when B predicted the same target as A. At return 128, B used a share of zero. That observation raised its next share to 0.116. This number is a mixing weight. It says nothing about the probability of recognizing B.

| Mean squared error over 128 synthetic returns | Shared | Per target | Learned combination |
|---|---:|---:|---:|
| Only B changes targets | 0.25634 | 0.21779 | 0.21750 |
| Only B changes and it occurs once every four returns | 0.25703 | 0.19592 | 0.19424 |
| Both change every eight returns | 0.25634 | 0.25970 | 0.25869 |
| Both switch once, after 64 | 0.25634 | 0.19089 | 0.19132 |

Each sound starts halfway between the forecasts. We fit the share by squared error, constrained to [0, 1], with a prior weight of 1/16. Earlier evidence halves in weight after 16 complete, informative returns of that sound. A window counts once regardless of how many targets it contains. Incomplete windows and equal predictions leave that clock still. These numbers are modelling choices. [Reproduce with `-AdaptiveTarget`](tests/Measure-SightForecast.ps1).

[Alex’s relative-size comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/) and [chapter 9](https://ereader.perlego.com/1/book/1812692/15) prompted us to change one relationship while keeping another fixed. Our task measures forecasts of visual classes. It does not test understanding of size, words or relationships.

**A check with noise.** In [a second replay](tests/Measure-TargetNoise.ps1) we varied the order of sounds and used the same 200 seeds in four conditions, with 256 windows per seed. The two starting probabilities were fixed at 0.75 with the sound and 0.50 without. We flipped the selected target with probability 0.08 and withheld the second outcome with probability 0.15. The combination had **higher mean error than the per-target forecast in all four conditions**. When only B’s target was random, it beat that forecast in just 32 of 200 runs. We kept both forecasts visible so this cost stays measurable.

## When two targets part company

[Each word](#one-word-at-a-time) already has a history. Now the [forecast](src/SightForecast.cs) also learns how much to rely on that word for each visual class. A new combination starts with the shared prediction. If the word repeatedly predicts one class better than the scene alone, that class can give it more weight. A second class can give it less.

![The solid curve rises above the dashed curve at the switch on return 65. It falls back below at 73.](target-reversal.svg)

Each dot shows the average squared error across the two targets on **one return**. The dashed line uses the shared weight. Red dots mark the eight returns when separate weights did worse. The two sounds alternate, so each occurred four times in that stretch.

| 128 synthetic returns | Shared weight | Weight per target |
|---|---:|---:|
| Each sound predicts its own target | 0.2563 | 0.1759 |
| Both targets return together | 0.0654 | 0.0644 |
| Targets switch after return 64 | 0.2563 | 0.1909 |
| Targets switch every eight returns | 0.2563 | 0.2597 |

For each target, let `x` be the word forecast minus the scene forecast and `r` the observed outcome minus the scene forecast. We use `(shared weight + Σxr) / (1 + Σx²)`, clipped to [0, 1]. Evidence loses half its weight over four later informative observations of that same pair. This is a modelling choice. Identical predictions leave the local history alone. A single unresolved target withholds the entire update for that comparison. The [panel](src/CareReading.cs) compares the two errors on the same completed returns.

[The Alex Studies, chapter 8](https://ereader.perlego.com/1/book/1812692/14) and [Pepperberg’s experiment](https://pubmed.ncbi.nlm.nih.gov/1395498/) distinguish finding the relevant object from describing it. Our [`-TargetGain` replay](tests/Measure-SightForecast.ps1) tests prediction of detector classes. It cannot establish that the model understands a word or identifies an individual.

## One word at a time

In [Pepperberg’s study with Alex](https://pubmed.ncbi.nlm.nih.gov/1395498/), a question identified an object by two features and asked about a third. [Chapter 8 of The Alex Studies](https://ereader.perlego.com/1/book/1812692/14) helped frame a narrower question here. When a familiar scene returns, does including a particular word improve the forecast of a visual target?

![In a synthetic example the error difference stays negative for A. For B it changes from positive to uncertain, then becomes negative at return 146.](cue-evidence.svg)

The horizontal axis counts returns across both sounds. The vertical axis shows the mean squared error **with the word minus the error for the scene alone**, separately for A and B. Below zero, including the word worked better. The orange band covers both outcomes for targets seen just once. The width reflects missing evidence. It has no statistical confidence level.

In the one-target example, the target starts returning for B after window 64. Every fourth window from 65 through 128 has only one sighting. At 128, B’s range is −0.05678 to +0.02607. At 146 even the upper end is below zero. A’s score cannot settle the comparison for B.

[The model](src/SightForecast.cs) fixes both forecasts before the outcome. It scores them against the same possible result, averages across targets first and counts each eligible window once per comparison. Incomplete windows leave the fitted weights unchanged. [The panel](src/CareReading.cs) reports counts for one or several intervening scenes separately. The comparison measures predictive error. It cannot establish comprehension or cause a response.

[Export with `-CueBounds`](tests/Measure-SightForecast.ps1). The 12,800 rows include repeats with different opening times, scene histories and target counts.

## How far can the cost estimate miss?

[The forecast](#what-was-already-on-the-way) gives a separate cost for each foot. At the end of 125 ms we keep the larger amount by which it fell short, or zero if neither cost was underestimated. The [model](src/HeatWaterBalance.cs) rounds that amount up to half a unit. Each completed pair counts once.

![At the reversal on event 17 the shortfall was 111.3 against an allowance of 25. Four points exceeded the line.](demand-errors.svg)

The green line shows the allowance available **before** each event. Dots show the subsequent shortfall in relative units. Red marks an overrun. At event 17, the relationship between the two loads reversed. The allowance rose only after the outcome arrived.

| Events 17–32, 1 ms sampling | Mean allowance | Overruns |
|---|---:|---:|
| Stable relation | 20.09 | 1 of 16 |
| One reversal | 50.44 | 4 of 16 |
| Reversal every four events | 79.63 | 0 of 16 |
| Only the changing foot carries the clue | 3.50 | 0 of 16 |

The two rows with zero overruns needed very different margins. [The panel](src/CareReading.cs) waits for four earlier scored events with the same pressure pattern. With *n* scores sorted from smallest to largest it takes rank `ceil(0.8 × (n + 1))`, counting from one. Changing conditions can invalidate any expectation of 80% coverage. [Reproduce with `-MarginDemand`](tests/Measure-ToeSequence.ps1). Mirrored and repeated traces check consistency.

[Alex’s transfer of size comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/) and [chapter 9](https://ereader.perlego.com/1/book/1812692/15) informed the comparison of a familiar relation with a changed one. [Rat axon recordings](https://pubmed.ncbi.nlm.nih.gov/19745156/) examined ionic currents. Neither source supplies these costs. The allowance changes no reserve, [heat or water balance](research.md#after-both-stores-refill).

## What was already on the way?

At the end of a pressure sample, [the sensory model](src/PlantarAfferents.cs) counts outgoing impulses from the last three milliseconds. Each will arrive during the next 125 ms if the stream continues. A gap cancels the comparison. The [panel](src/CareReading.cs) shows the original estimate alongside the measured cost only after the interval closes.

The [cost model](src/HeatWaterBalance.cs) charges 1 unit per emission, 2 per arrival and 0.5 per relay impulse. It starts with three times the [predicted emissions](#when-should-recent-experience-count-more). It adds twice the incoming count and learns the average remaining correction from earlier events with the same pressure pattern. This correction includes relay work and subtracts the arrival cost of impulses still travelling at the end. A prediction never spends energy.

| Mean absolute error in relative units | Past mean cost | Emissions alone | With incoming impulses | With learned correction |
|---|---:|---:|---:|---:|
| Stable relation between feet | 58.66 | 16.01 | 14.24 | 14.29 |
| One reversal | 58.66 | 51.12 | 51.12 | 49.82 |
| Reversal every four events | 58.66 | 60.98 | 60.98 | 61.00 |
| Only the changing foot carries the clue | 65.90 | 12.50 | 9.50 | 0.17 |

[Reproduce with `-ExpectedDemand`](tests/Measure-ToeSequence.ps1), changing foot, events 17–32, 25 ms sampling. In the last row, event 17 cost 132.5 units. There were 39 new emissions, 42 arrivals and 19 relay impulses. The estimate was 132.69. At 1 ms sampling no impulses were in transit at the opening on that foot. The alignment of the measurement window matters.

[Experiments on rat hippocampal axons](https://pubmed.ncbi.nlm.nih.gov/19745156/) examined ionic currents during spikes. Our prices are assumptions. We retain separate [heat and water calculations](research.md#after-both-stores-refill) based on actual model events. [Alex’s comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/) and [chapter 9](https://ereader.perlego.com/1/book/1812692/15) informed how we vary relationships between cues, without supplying physiological constants.

## When should recent experience count more?

In a [comparison of two pressure histories](#how-long-should-an-earlier-pressure-pattern-count), recent experience helped after a single change and hurt when the relation kept reversing. The [new estimate](src/ToeSequence.cs) learns how to combine the two histories. Both forecasts cover the next 125 ms.

![At event 17 the relation changes. The weight on recent experience stays at zero until event 19, when the combined estimate overshoots.](combined-demand.svg)

**I** shows the weight on recent experience before each outcome. **II** shows predicted minus observed impulses on the changing foot. At event 17 the load relation reversed. The weight reached 0.71 at event 19 and 1 at event 21. A weight of 1 still includes older examples at reduced strength.

Each pressure pattern starts with equal weights. We fit one weight between 0 and 1 to both feet by minimizing the sum of previous squared errors plus the squared distance of the weight from 0.5. We score each prediction before updating the weight. Identical predictions supply no evidence for a preference.

| Mean absolute error per foot, events 17–32 | Equal weight across events | More weight on recent events | Learned blend |
|---|---:|---:|---:|
| Stable relation | 2.00 | 2.34 | 2.00 |
| One reversal | 11.69 | 6.78 | 6.86 |
| Reversal every four events | 8.37 | 9.67 | 8.37 |

[Reproduce with `-CombinedDemand`](tests/Measure-ToeSequence.ps1) at 1 ms sampling. The [panel](src/CareReading.cs) reports running error. The blend can trail the better forecast. [Alex’s transfer of size comparisons](https://pubmed.ncbi.nlm.nih.gov/1935007/) and [chapter 9](https://ereader.perlego.com/1/book/1812692/15) informed the distinction between first and later outcomes. [Recordings from chicken ankle joints](https://pubmed.ncbi.nlm.nih.gov/1436491/) describe sensory responses to mechanical stimulation. Neither study establishes a learning rule for African grey feet.

## How long should an earlier pressure pattern count?

[Alex transferred a relative size comparison to new examples](https://pubmed.ncbi.nlm.nih.gov/1935007/). Following [chapter 9 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15), we separate the first encounter with a changed relation from later performance. The pressure task and its time constants are our own choices.

[Two forecasts](src/ToeSequence.cs) use both feet. **B** gives equal weight to all completed examples with the same pattern of increases and decreases. **C** halves an example’s weight after four more matching examples. Interrupted observations, repeated frames and other patterns leave the weights alone. The [panel](src/CareReading.cs) reports each forecast’s mean absolute error against new sensory impulses in the next 125 ms.

![Error per foot over eight blocks. C improves after one reversal in I and often trails B with repeated reversals in II.](recent-demand.svg)

Each block contains four events, sampled at 1 ms. The first event supplies the baseline. Shading marks the reversed relation. At event 17 in **I** the errors were 17.61 and 17.84 impulses per foot. The improvement came later.

| Mean error over events 17–32 | B | C |
|---|---:|---:|
| Stable relation | 2.00 | 2.34 |
| I · One reversal | 11.69 | 6.78 |
| II · Reversal every four events | 8.37 | 9.67 |

Use [`-RecentDemand`](tests/Measure-ToeSequence.ps1) to reproduce all 1,024 events. The export includes mirrored feet, repeated observations and 25 ms sampling. The table uses individual predictions. The error columns in the export are running averages.

Both fits use a fixed penalty of one squared impulse. Older examples carry less total weight in C, so this penalty has more influence. As a check we rescaled the weights before each fit to sum to the number of earlier examples. The mean errors for I and II were then 6.77 and 9.67. The trade-off persisted.

## What can one foot tell us about the other?

[Chapter 9 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) and [the relative size study with Alex](https://pubmed.ncbi.nlm.nih.gov/1935007/) suggested a way to vary context. Hold the first signal constant while changing its partner. Here we test whether another signal improves a numerical forecast. The experiment with Alex concerned comparisons between objects. It supplies no measurements of foot reflexes.

In our [synthetic pressure sequences](tests/Measure-ToeSequence.ps1), one foot stays at 0.50 or 0.75. The other starts at 0.25 or 0.40 and always gains 0.25. We make a forecast before that second foot changes again. **A** uses its own earlier sustained activity. **B** also uses the part of the other foot’s activity that a straight line fitted to the first cannot explain. A constant or duplicated input leaves A unchanged. Both estimates use only earlier completed events with the same pattern of increases and decreases.

![Mean absolute error in impulses per foot. In II the relation reverses at block 5 and B temporarily loses its advantage.](paired-demand.svg)

**I** pairs the higher load on the stationary foot with a later increase on the other. **II** reverses this association after event 16. The horizontal axis shows eight blocks of four events sampled at 1 ms. The first event establishes a baseline. Each block shows mean absolute error in new sensory impulses per foot over the next 125 ms.

| Events 17–32 | A | B |
|---|---:|---:|
| Stable relationship | 8.22 | 2.00 |
| Reversed relationship | 8.22 | 11.69 |
| Reversal every four events | 8.22 | 8.37 |
| Only the changing foot predicts its next load | 0.02 | 0.02 |

Use `-PairedDemand` to reproduce 1,024 events, including mirrored feet, duplicate observations and a second sampling interval. [The learner](src/ToeSequence.cs) keeps running averages and covariances for one session. We chose the linear model and the regularization. The loss of accuracy after a reversal limits what we can infer from repeated examples.

## Before a change in pressure

In [Pepperberg’s study of relative size](https://pubmed.ncbi.nlm.nih.gov/1935007/), Alex could use the comparison with a second object. [Chapter 9 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/15) inspired a control here. Keep one signal the same and change its context. This is a prediction problem about the feet. It cannot demonstrate that the model understands relative size.

[Chicken ankle recordings](https://pubmed.ncbi.nlm.nih.gov/1436491/) distinguished rapid and slow sensory responses. The [simulated foot](src/PlantarAfferents.cs) separates sustained pressure from increases and decreases. Its timing and firing rates are engineering assumptions. We have no equivalent measurements for an African grey.

After 250 ms without change signals, [the learner](src/ToeSequence.cs) groups all increases and decreases within the first active sample. **A** predicts the number of new sensory impulses per foot over the next 125 ms from past encounters with that pattern. **B** also learns how the previous 125 ms of sustained signals on each foot relate to its next count. That history ends before the opening sample. Neither forecast learns from a broken interval.

![Error in impulses per foot. B improves on A in the repeating sequence but makes larger errors just after the load shifts.](signed-demand.svg)

**I** repeats the same four pressure patterns on both sides. **II** changes the load again at 375 ms in blocks 3 and 4, after both forecasts were made. The bars show mean absolute error per foot with 1 ms sampling. Only repeated patterns count, giving 3 comparisons in block 1 and 8 in each later block. In block 3, B reduced the error from 1.65 to 0.01 in I, yet increased it from 4.65 to 4.95 in II.

Each foot has its own slope for each pattern, with a penalty of one squared impulse and a lower limit of zero for the prediction. The [read-only panel](src/CareReading.cs) also compares grouping by active feet or by rising signals alone. The memory lasts one session. [Export the 384 synthetic events with `-SignedDemand`](tests/Measure-ToeSequence.ps1).

## When could missing views change the result?

[Alex could report that two objects shared no attribute](https://pubmed.ncbi.nlm.nih.gov/16812572/). [Chapter 6 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) raised a narrower question for Jako. How much does an uncertain sighting affect our comparison of two ways to remember a sound? This calculation cannot establish that Jako understands absence.

In the [earlier sequence](#which-returns-should-age-the-evidence), both sounds began predicting the same outcome on return 65. On every fourth return from 65 through 128 we now supply only one glimpse of the target. The [estimator](src/SightForecast.cs) skips learning on the whole incomplete return. The [panel](src/CareReading.cs) also reports how far its error comparison could move.

![The range straddles zero at return 128. It stays below zero from 142 to 320.](clock-bounds.svg)

**A** covers the possible mean differences across all returns. **B** uses complete returns only. The horizontal axis counts returns from 64 to 320. Negative values favour recent evidence. At 128, B is −0.00285. A runs from −0.00402 to +0.00140, so the ranking is still open. With two targets and only one uncertain, A narrows to −0.00402 through −0.00131.

For recent prediction *p*, cumulative prediction *q* and outcome *y*, the difference in squared errors is `(p−q)(p+q−2y)`. Both forecasts face the same outcome. For an unresolved target use the smaller and larger results at 0 and 1. Average within each return, then across returns. Identical predictions add no uncertainty. This bounds the errors of forecasts already issued. A model trained on every missing outcome might have issued different forecasts.

[Reproduce 12,800 synthetic returns with `-ClockBounds`](tests/Measure-SightForecast.ps1). The comparison includes immediate and distant returns, two opening times, one or two targets and five visibility patterns.

## Which returns should age the evidence?

[Alex reported whether two objects shared a property or differed](https://pubmed.ncbi.nlm.nih.gov/16812572/). [Chapter 6 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) prompted a distinction in our model. A clear view with no target can count as an outcome. A missing view cannot. Even with a clear outcome, two identical forecasts give no evidence about which forecast to trust. Our comparison measures prediction errors, without testing a concept of absence.

[The two forecasts](src/SightForecast.cs) use either a word’s own history or additional evidence from other words. We track the share assigned to the second forecast. **A** keeps [the cumulative estimate](#can-one-word-confirm-itself). **B** halves the influence of prior evidence after 16 complete returns on which the forecasts differ. We chose the half-life and a numerical tolerance of 10⁻¹². Each return counts once, regardless of target count. Complete ties still count toward mean error. The [panel](src/CareReading.cs) shows how many returns distinguished the forecasts.

![After the two sounds start agreeing at return 65, B exceeds half at 92, A at 244.](transfer-clock.svg)

The chart shows returns 60–320. A target appeared after one sound throughout. The second sound initially predicted absence, then presence from return 65 onward. The estimates were fixed before each outcome. Crossing 50% means giving the forecast that uses other words more weight. It says nothing about a recognition threshold.

[Export 17,920 synthetic returns with `-TransferClock`](tests/Measure-SightForecast.ps1). The table shows mean squared probability error on returns 65–128. Lower is better.

| Relation from return 65 | A · Cumulative | B · Recent |
|---|---:|---:|
| Agreement ends | 0.19368 | 0.18191 |
| Agreement begins | 0.09063 | 0.08338 |
| Alternates every 16 returns | 0.16262 | 0.16329 |

When agreement began at 65 and ended at 129, B did worse on returns 129–192, scoring 0.18130 against 0.17811. Both estimates remain available for comparison. Neither selects speech or movement.

## Can one word confirm itself?

[Alex used two properties to select an object and report another property](https://pubmed.ncbi.nlm.nih.gov/1395498/). Following the emphasis on new combinations in [*The Alex Studies*, chapter 4](https://ereader.perlego.com/1/book/1812692/10), we separated what a sound predicts on its own from the information supplied by other sounds. The model forecasts whether a target will appear. It cannot demonstrate the category skills tested in Alex.

The [previous comparison](#how-much-should-one-word-teach-another) included the current word in both the shared and individual histories. [The new comparison](src/SightForecast.cs) removes its contribution from the shared estimate before using that estimate as a starting point. Each word keeps its own history. Evidence from other words ages on the shared clock, including intervals filled by the current word. An incomplete observation advances neither clock.

The model mixes two predictions, one using the word alone and one incorporating other words. It learns the share of the second from previous errors. For each target, *x* is the second prediction minus the first and *e* is the outcome minus the first prediction. We accumulate the per-return averages of *xe* and *x²*. The next share is (0.03125 + Σxe) / (0.0625 + Σx²), limited to [0, 1]. The constants set a neutral starting share of ½ and are model choices. The [panel](src/CareReading.cs) reports the share and both the resulting and unassisted errors.

![Share before each return. It rises when cues agree, falls when they disagree and stays at half with only one cue.](separate-cues.svg)

**+** marks a visible target and **−** a confirmed absence. Before the third return the share was 62.7% after A+ B+ and 27.7% after A+ B−. With only A, the two predictions agree by construction. A share of 50% there tells us nothing about transfer.

[Export 7,168 synthetic returns with `-SplitCue`](tests/Measure-SightForecast.ps1). Mean squared error on returns 65–128 is shown below. Lower is better.

| Target pattern | Word alone | Always include others | Learned share | Previous overlapping history |
|---|---:|---:|---:|---:|
| A+ B+ | 0.07252 | 0.06250 | 0.06250 | 0.06250 |
| A+ B− | 0.16126 | 0.18563 | 0.16126 | 0.17101 |
| A+ B− then A− B+ | 0.19630 | 0.22381 | 0.19630 | 0.20293 |
| A+ B+ then A− B− | 0.28387 | 0.27461 | 0.27461 | 0.27299 |
| A+ three times per B− | 0.11687 | 0.14000 | 0.11687 | 0.11036 |
| A+ alone | 0.07249 | 0.07249 | 0.07249 | 0.06250 |
| Four A+ then four B−, repeated | 0.16126 | 0.18504 | 0.16126 | 0.17004 |

The learned share matched the better of its two inputs in the second half of these sequences. The older estimate still had lower error in three rows. Both reversals preserved whether the cues agreed.

**What if agreement itself changes?** In a separate calculation we alternated A and B for 320 returns. A always predicted presence. After return 64, B switched from presence to absence or vice versa. We kept the two base predictions at 0.75 and 0.50. When agreement ended, the learned share first fell below half on return 90. When agreement began, it took until return 244 to exceed half. The cumulative fit can be slow to reuse information from other words. No estimate directs speech.

## How much should one word teach another?

[A trained African grey distinguished naming an object from asking for it](https://doi.org/10.1017/S014271640000045X). [Chapter 3 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/9) motivated us to keep evidence tied to the particular sound. Here we ask a narrower question. Does hearing a particular word improve the forecast of what will come into view? The answer cannot establish intent or word comprehension.

The [visual forecast](src/SightForecast.cs) now gives a new word the weight learned across recent returns to a scene. As evidence for that word accumulates, it can depart from the shared estimate. We use [the earlier calculation](#what-does-the-word-add) with the current shared weight in place of ½ and separate sums for each word. Other words can change the shared starting point. The same return can inform both estimates, so their agreement is not independent confirmation. Only complete returns with the same word advance its own four-observation half-life. The weights are fixed before the outcome and reset when the session history is cleared.

[Export 5,120 synthetic observations with `-CueReturn`](tests/Measure-SightForecast.ps1). We alternated two cues, holding the word and scene forecasts at 0.75 and 0.50. In the last condition A occurred three times for each B. The table gives mean squared probability errors on returns 65–128. Lower is better.

| When the target appeared | Shared history | Shared and individual history |
|---|---:|---:|
| After both sounds | 0.07249 | 0.06250 |
| Only after A | 0.27039 | 0.17101 |
| Only after A, then only after B | 0.26978 | 0.20293 |
| After both, then after neither | 0.26697 | 0.27299 |
| Only after the more frequent A | 0.20431 | 0.11036 |

![Weights for A and B before each observation. The relation reverses at 65. B overtakes A in the sixth pair after the change.](cue-return.svg)

The chart follows the third row. A still had 78.5% weight at return 65. At returns 75 and 76 the weights were 19.0% for A and 30.3% for B. Zero weight gives the scene forecast alone. It does not erase the word. The [panel](src/CareReading.cs) shows the last weight and the mean error. These comparisons never choose what to say.

## What does the word add?

[In a study with two grey parrots, joint attention mattered for learning labels](https://pubmed.ncbi.nlm.nih.gov/8858848/). [Chapter 2 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/8) prompted us to ask what the surrounding scene already predicts. Our model measures the extra predictive value of a sound label. Understanding its meaning or sharing attention with a speaker would require other evidence.

[On returning to a scene](src/SightForecast.cs), one forecast uses earlier examples of the same word. Another pools examples across words. Both account for the original scene and the intervening one. We now learn how much weight to give the first forecast, separately for direct returns and those with an extra scene in between. **A** keeps all completed returns in this session. **B** halves the influence of evidence every four complete returns. We chose this interval.

Each weight starts at ½. We freeze it before observing any target. For each target, let *d* be the difference between the two predictions and *e* the outcome minus the pooled prediction. We add the window averages of *de* and *d²* to separate sums, discounting the previous sums first for B. The next weight is (½ + Σde) / (1 + Σd²), clipped to [0, 1]. Two targets in one window carry the same total weight as one. Incomplete windows neither teach nor age the estimates.

[Export 2,048 synthetic returns with `-ReturnSound`](tests/Measure-SightForecast.ps1). We held the two forecasts at 0.75 and 0.50. The chart shows the weight given to the first forecast **before** each return. The target disappears on return 33. At return 43, A still gives that forecast 89.7% and B gives it zero.

![A retains all evidence. B uses recent evidence and falls below half at return 36.](return-sound.svg)

| Target after the word | A · Mean squared error on returns 33–64 | B · Same measure |
|---|---:|---:|
| Always present | 0.06250 | 0.07252 |
| Disappears at 33 | 0.44045 | 0.28387 |
| Appears at 33 | 0.24882 | 0.10873 |
| Alternates | 0.25508 | 0.27040 |

Lower is better. Shorter memory helped when the relationship changed once and hurt when outcomes alternated. The [observation panel](src/CareReading.cs) reports both weights and errors. Neither estimate selects a word to say.

## Which clue predicts the next signal?

[Alex identified a feature of an object specified by two other features](https://pubmed.ncbi.nlm.nih.gov/1395498/). Taking a cue from [the chapter on categories in *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/10), we varied which feature carried information. This is a pressure prediction task. It cannot establish that the model understands categories.

[Four estimates](src/ToeSequence.cs) predict a rise on the other foot within 125 ms. **A** uses the starting toe pattern. **B** matches that pattern and the previous load. **C** uses all previous observations with the same load. **D** uses that load with a four-observation half-life. The two starting feet have separate histories.

Each estimate starts with one quarter of the weight. We combine the probabilities before observing the outcome. After a valid window, we multiply each weight by the probability it assigned to the observed result, normalize and redistribute 1/64 of the total equally. This adaptation of [Herbster and Warmuth’s fixed-share method](https://doi.org/10.1023/A:1007424614876) keeps each estimate available. The rate is a model choice. Missing observations leave the weights unchanged.

[Export 7,200 windows with `-CueHistory`](tests/Measure-ToeSequence.ps1). The plot shows weights before each of the first 61 observations after the load relationship reverses. C leads for two observations, A for observations 3–33 and D from 34 onward. A temporary lead can simply mean the other predictions were worse.

![The cumulative load estimate starts near 93%. The short history overtakes the toe pattern at observation 34.](cue-history.svg)

| Mean squared probability error, rounds 7–12 | Previous load blend | Four estimates | Best single estimate in hindsight |
|---|---:|---:|---:|
| Always responds | 0.00348 | 0.00032 | C · 0.00006 |
| Same two load states | 0.00348 | 0.00036 | C · 0.00006 |
| Load relationship reverses | 0.05558 | 0.04809 | D · 0.04919 |
| Only toe 0 matters | 0.26318 | 0.00153 | A · 0.00079 |
| Load gives way to toe 0 | 0.31005 | 0.14266 | A · 0.13386 |

Lower is better. The four estimates together improved on the previous blend in these five sequences. In four of them one component alone did better. In the last sequence, the response depended on whether both or neither foot carried the earlier load through round 6, then on whether the opening group included toe 0. The [panel](src/CareReading.cs) reports prediction errors. No prediction selects a grip.

**Order matters.** In a separate check we shuffled all 60 pattern–load pairs within each round. After reversal the four-way error ranged from 0.04781 to 0.04992. It beat D alone in 36 of 40 runs. To repeat the check, use one .NET Framework `Random(73112)` stream, process the table rows in order and reset the learner for each run. Each round sort pair indices 0–59 by successive `Next()` values. Index i encodes pattern 1 + floor(i/4) and load i modulo 4.

## What carries over to a different grip?

[Alex transferred a relative size judgment to unfamiliar objects](https://pubmed.ncbi.nlm.nih.gov/1935007/). The distinction in [*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) between an initial response and subsequent learning suggests a question for the model. What can one initial pattern tell us about another? Here we measure whether a pressure signal arrives within a time window. A low error on this task cannot establish concept learning.

[The new comparison](src/ToeSequence.cs) shares the probability of **any rise on the other foot within 125 ms** across starting toe patterns. The starting side and previous load must match. Predictions of individual toes still use their own pattern. Gaps and incomplete observations supply no new evidence.

- **A** keeps a separate history for each pattern and load.
- **B** shares all earlier observations of the load across patterns.
- **C** combines B with a shorter history. In that history each observation loses half its weight after four matching windows. Recent squared errors determine how much to trust each estimate. We normalize exp(−2 × discounted error sum) across the two estimates before adding the current result. The error sums use the same half-life.

[Export 5,760 windows with `-SharedLoad`](tests/Measure-ToeSequence.ps1). Each point averages 20 consecutive predictions for one starting foot after the reversal in round 7. The horizontal axis counts windows. The vertical axis shows mean squared probability error. Lower is better.

![After the switch, C drops from 0.566 in the first block to 0.048 in the third. A and B remain above 0.75 in that block.](shared-load.svg)

| Rounds 7–12 | A | B | Short history alone | C |
|---|---:|---:|---:|---:|
| Always responds | 0.00985 | 0.00006 | 0.01457 | 0.00348 |
| Same two load states | 0.00985 | 0.00006 | 0.01457 | 0.00348 |
| Load relation reverses | 0.48262 | 0.49863 | 0.04919 | 0.05558 |
| Presence of toe 0 determines response | 0.00985 | 0.25078 | 0.28206 | 0.26318 |

In the last series a response occurs exactly when the opening group includes toe 0 (the lowest bit in the mask). Sharing across those groups discards the useful distinction. Even after reversal the short history alone beats C. The [panel](src/CareReading.cs) reports the errors for B, the short history and C without choosing a movement.

## When the second foot stays quiet

[Alex reported when two objects shared no tested feature](https://pubmed.ncbi.nlm.nih.gov/16812572/). [Chapter 6 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/12) motivated a narrower measurement question. When can the model treat an absent signal as evidence? A quiet sensor interval measures only activity in that channel. It gives no evidence that Jako understands absence.

After a rise on one foot, [the sensory model](src/ToeSequence.cs) now compares two predictions over 125 ms. **A** pools previous loads for the same starting foot and pattern of active toes. **B** also matches which feet carried a sustained load before the rise. Both see the same completed examples with known load.

For each estimate, the probability of any response is (responses + 1) / (windows + 2). Given a response, the probability of a particular toe in the first group is (participations + 1) / (responses + 2). Multiplying them gives the chance of that toe appearing in the first group. Several toes can participate together. A complete quiet interval increases only the window count. Gaps, an unknown load and an unfinished first group are excluded from this comparison. The [panel](src/CareReading.cs) shows errors for occurrence and toe participation separately.

[Export 4,320 synthetic windows with `-Response`](tests/Measure-ToeSequence.ps1). Each round covers 15 opening patterns and four load states in rotating order. The chart shows mean squared error for **any response**. In I a response follows when both or neither foot carried the earlier load. In II the response occurs only after one foot carried it. Lower is better.

![B falls to 0.020 by round 6 and rises to 0.766 on reversal. A stays near 0.26.](quiet-response.svg)

| Rounds 7–12 | Any A | Any B | Per toe A | Per toe B |
|---|---:|---:|---:|---:|
| Always responds | 0.0008 | 0.0098 | 0.1926 | 0.0148 |
| Same two load states throughout | 0.2569 | 0.0098 | 0.0966 | 0.0086 |
| Load relation reverses at round 7 | 0.2569 | 0.4826 | 0.1262 | 0.1238 |

In all three series, we numbered toes 0–3 and chose the responding toe as (opening mask + load code) modulo 4. We score each window before adding it, including the first encounter. After reversal, a similar average error per toe masked a much worse estimate of whether any response would come. Neither prediction directs the feet.

## Which errors should count more?

[Alex transferred a relative size judgment to unfamiliar objects](https://pubmed.ncbi.nlm.nih.gov/1935007/). Following the distinction between first attempts and repeated trials in [*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7), we score a new pressure pattern before updating its record. The toe comparison is an engineering analogy.

The [two estimates](src/ToeSequence.cs) use the same three predictions from the starting side, the opposite foot and the learned correspondence between toes. **A** gives every past error equal weight. In **B** each error loses half its influence after four more scored first attempts in that direction. We multiply each previous error total by 2⁻¹ᐟ⁴ before adding the next error. Both schemes normalize exp(−2 × total error) over the three predictors. Repetitions and missing observations do not advance this clock. The [panel](src/CareReading.cs) reports the two mean errors side by side.

[Export 480 comparisons with `-RecentTransfer`](tests/Measure-ToeSequence.ps1). The plot shows the **weight assigned to the mirror prediction** before each first attempt. In I the toes match. In II the response shifts by one toe. The mirror last has the highest weight on attempt 52 with A and 37 with B. B already gave it less weight before the change.

![At attempt 33 the mirror has 92.7% of the weight with A and 44.6% with B.](recent-errors.svg)

| Mean squared error on attempts 33–60 | A | B |
|---|---:|---:|
| Same toe throughout | 0.0241 | 0.0175 |
| Shift by one throughout | 0.0064 | 0.0129 |
| Shift varies with opening pattern | 0.1925 | 0.2042 |
| Shift begins at 33 | 0.3067 | 0.2261 |

Lower is better. The shorter history helps in two of four cases. Neither estimate selects a grip.

**What does releasing pressure cost?** [Chicken ankle recordings distinguished rapidly and slowly adapting receptors](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Pacific parrotlets adjusted their grip on contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Two Australian parrot species were studied for metabolism and evaporative water loss](https://pubmed.ncbi.nlm.nih.gov/29440360/). We chose the pressure channels, time constants and costs for the model. The comparisons supply no African grey calibration.

The [energy calculation](src/HeatWaterBalance.cs) now also counts signals from falling pressure alongside steady and rising pressure. Each foot draws on one local reserve. In [1,000 observations with `-Unloading`](tests/Measure-ToeSequence.ps1), the extra channel added 117 emissions, 117 arrivals and 45 relay pulses per 1.25 s run. At 1, 2 and 0.5 units each this adds 373.5 units to 1,889.5. One unit is 1/4096 J/kg.

With half the unused replenishment rate available to the other foot, a total reserve of 1,626.125 units split equally covers both load placements. We used 2,048. The same signal cost leaves different deficits because the feet recover at different times.

| Foot under steady load | Units still owed | Metabolic input J/kg | Stored heat J/kg | Net water gain mg/kg |
|---|---:|---:|---:|---:|
| Starting | 569 | 3.05143 | 1.62785 | 0.06893 |
| Responding | 736.3125 | 2.99697 | 1.61423 | 0.06212 |

## How long does an old pattern last?

[Alex applied relative size judgments to unfamiliar objects](https://pubmed.ncbi.nlm.nih.gov/1935007/). The relevant idea from [chapter 1 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) is to evaluate the first attempt separately. Our [pressure model](src/ToeSequence.cs) now also asks how much to rely on each of [three estimates](#the-first-time-the-sides-switch) before seeing that attempt.

**A** uses prior first responses for the starting side. **B** mirrors the other side. **C** learns which toes correspond. Each begins with equal weight. After a new comparison, we multiply each weight by exp(−2 × its mean squared probability error across the four toes) and normalize. No repeat, elapsed frame or missing response affects these weights. The two directions have separate histories. The [panel](src/CareReading.cs) now shows the combined prediction error too.

[Export 480 first attempts with `-TransferWeights`](tests/Measure-ToeSequence.ps1). The chart shows weights **before** each attempt in one direction. During **I** the same toe responds. In **II** the responding toe shifts one position, wrapping after toe four.

![Mirror weight is still 92.7% at the switch on attempt 33. The learned correspondence overtakes it at 53.](transfer-weight.svg)

| Attempts | A | B | C | Combined |
|---|---:|---:|---:|---:|
| 1–32 | 0.210 | 0.028 | 0.067 | 0.041 |
| 33–60 | 0.192 | 0.361 | 0.261 | 0.307 |

Lower error is better. The combined estimate was slow to recover from a confident mistake. When the shift held from the very beginning, its error over the last 28 attempts was 0.006. The difference comes from the history.

**What if the toe stays loaded?** The [previous calculation](#the-first-time-the-sides-switch) assumed no more signal costs after 500 ms. [The new calculation](src/HeatWaterBalance.cs) starts at the first millisecond, carries both local deficits across reads and continues processing a steady load through 1,250 ms. A duplicate read costs nothing. Lost pressure history invalidates the running estimate until a new continuous record begins.

[Export 1,000 observations with `-SteadyFoot`](tests/Measure-ToeSequence.ps1). With half the unused replenishment rate available to the other foot, neither arrangement fully recovered between 500 and 1,250 ms. Both consumed 1,889.5 signal units at 1/4096 J/kg each. At the end, different amounts had been replenished.

| Already loaded foot | Units still owed | Metabolic input J/kg | Stored heat J/kg | Net water gain mg/kg |
|---|---:|---:|---:|---:|
| Starting | 310.375 | 3.01404 | 1.52731 | 0.06425 |
| Responding | 425.0625 | 2.97670 | 1.51798 | 0.05959 |

[Chicken joint receptors show sustained responses](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Pacific parrotlets adjusted their toes on contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Two Australian parrot species were studied for metabolism and evaporative water loss](https://pubmed.ncbi.nlm.nih.gov/29440360/). We chose the artificial load, learning rate and energy costs. These experiments do not establish African grey physiology or direct a movement.

## The first time the sides switch

[Alex transferred a relative size judgment to unfamiliar examples](https://pubmed.ncbi.nlm.nih.gov/1935007/). Following the question raised in [chapter 1 of *The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7), we scored a new situation before learning from it. Our task concerns pressure sequences. It tests a different ability from Alex’s.

After [a rise on one foot](#what-the-feet-felt-before-the-rise), the [observer](src/ToeSequence.cs) asks which toes on the other foot respond first. Suppose a combination of starting toes and earlier load has occurred only on the opposite side. We swap the sides of the load and look for a single most frequent toe that participated in more than half of those first responses. Ties, missing history and incomplete responses give no comparison. Only the first complete response on the new side enters this score.

[Export 360 first attempts with `-AcrossTransfer`](tests/Measure-ToeSequence.ps1). Each direction has 15 starting groups × four load patterns. We show each source combination four times. **A** uses earlier first responses for the new starting side. **B** copies the probabilities from the matching situation on the opposite side. **C** learns which toes followed that side’s leading toe in earlier comparisons. Each direction learns separately. The [panel](src/CareReading.cs) reports mean squared probability error per toe. Lower is better.

![Errors in blocks of 20 new situations. The learned mapping reaches 0.005 under both stable rules. Under the changing rule it finishes at 0.204 versus 0.191 for the side alone.](side-transfer.svg)

**I** preserves toe identity. **II** shifts it by one position, wrapping after toe four. **III** changes the shift with each starting group. The result in III limits the claim. An association that helps across consistent examples can still hurt on a new one.

**What did the earlier load cost?** We now charge the [same two reserves](src/HeatWaterBalance.cs) for sustained signals and increases together. In 250 ms the sustained channel added 183 emissions, 183 arrivals and 70 relay pulses. Their 584 units bring the total to 927.5 units at 1/4096 J/kg each. [Export 20 comparisons with `-LoadedReserve`](tests/Measure-ToeSequence.ps1).

| Foot already carrying load | Minimum total capacity in equal halves | Further recovery in ms | Stored heat integral in J·s/kg |
|---|---:|---:|---:|
| Starting foot | 695.5 | 413.89 | 0.62075 |
| Responding foot | 1,008 | 486.06 | 0.61959 |

Here each foot can use half of the other’s spare replenishment rate. The trial reserves hold 600 units each. We project 750 ms without new signal costs. At one second both cases used 2.30192 J/kg including baseline, stored 1.05192 J/kg of heat and gained 0.03774 mg/kg of water. Continued pressure would incur further costs.

[Chicken joint receptors show different adaptation rates](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Pacific parrotlets adjusted their toes upon contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Metabolism and water loss were measured in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/). The synthetic loads, correspondence rule and energy assumptions are uncalibrated for African greys. These calculations send no motor command.

## What the feet felt before the rise

After 250 ms without a pressure rise, one foot registers an increase. Which toes on the opposite foot respond first within 125 ms? The [pressure sensors](src/PlantarAfferents.cs) now also report which feet had sustained activity during a 50 ms window ending 75 ms before the last completed observation preceding the rise. The sample that triggers the rise cannot supply its own history. Missing history stays unknown.

The [estimate](src/ToeSequence.cs) learns from completed observations. Each prediction uses only earlier examples. The [panel](src/CareReading.cs) compares the same repeated situations with a complete first response. Silence provides no evidence about order.

[Export 480 synthetic episodes with `-SupportContext`](tests/Measure-ToeSequence.ps1). The same two toes respond 20 and 80 ms later. The order depends on the initial rise and the earlier steady load. The chart shows mean squared probability error per toe for events 81–160. Lower is better.

![With prior load, error falls from 0.130 to 0.004 in a stable sequence but rises to 0.246 after a reversal.](prior-pressure.svg)

**I** keeps the order rule, **II** reverses it after event 80 and **III** flips it every eight events. **A** uses the starting foot and toes. **B** adds the earlier sustained activity. **C** also halves the influence of old examples every four matching episodes. In II this reduced the error from 0.246 to 0.144. In III it increased the error from 0.135 to 0.152.

The [energy model](src/HeatWaterBalance.cs) lets each foot use a fraction of the other foot’s unused replenishment rate. Stored energy stays local. The three rises cost 343.5 units at 1/4096 J/kg each. This calculation excludes sustained activity and learning. Two equal reserves hold 512 units in total. Together they can restore 1.5 units/ms at 75% efficiency.

| Unused rate available | Minimum capacity on responding foot | Units still owed at 250 ms | Further recovery in ms |
|---|---:|---:|---:|
| 0% | 127.50 | 103.75 | 138.33 |
| 25% | 126.31 | 96.38 | 102.80 |
| 50% | 123.44 | 87.31 | 77.61 |
| 75% | 120.02 | 76.70 | 58.44 |
| 100% | 117.50 | 65.50 | 43.67 |

Full sharing of replenishment matches the [pooled recovery time](#which-toes-responded-first). Two equal local stores still require at least 235 units in total, versus 119 in one pool. We allowed 150 ms without further signal costs. At 400 ms every case had used 0.91182 J/kg including baseline, stored 0.41182 J/kg as heat and gained 0.01398 mg/kg of water. The integral of stored heat rose from 0.08786 to 0.08854 J·s/kg across the five settings.

[Pacific parrotlets adjusted their toes at contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Chicken ankle receptors showed brief and sustained responses](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Australian parrot studies measured metabolism and evaporative water loss](https://pubmed.ncbi.nlm.nih.gov/29440360/). Our timing, learning rules and reserves are simulation assumptions. We have no equivalent measurements for African greys here. These estimates do not drive movement.

## Which toes responded first?

[The previous model](#which-toes-responded) learned which toes on the other foot responded within 125 ms. The [new estimate](src/ToeSequence.cs) asks which were active in the first pressure sample containing a response. Two toes in one sample share first place, even if interpolation puts their spikes a few milliseconds apart. Silence still counts in the response model. It supplies no order evidence. Neither does an unfinished first sample at the deadline. The [panel](src/CareReading.cs) shows a separate error and count for this estimate.

[Export 480 events with `-AcrossOrder`](tests/Measure-ToeSequence.ps1). Toes three and four always responded at 20 and 80 ms in one order or the other. The earlier totals and timing scores were identical across all sequences. The table shows the mean squared probability error for first participation, averaged over four toes. Each entry uses only prior completed observations. Lower is better.

| Events 81–160 | First foot alone | First foot and starting toes | More weight on recent matches |
|---|---:|---:|---:|
| Fixed order for each starting group | 0.127 | 0.001 | 0.015 |
| Order reversed after event 80 | 0.127 | 0.248 | 0.090 |
| Order reversed every four events | 0.127 | 0.130 | 0.149 |

The [energy calculation](src/HeatWaterBalance.cs) now follows repayment beyond the 250 ms observation. The three pulses cost 343.5 units. Each unit represents 1/4096 J/kg. Capacity is 512 units, maximum replenishment is 1.5 units/ms and efficiency is 75%. After the last observation we assume 150 ms with no further signal costs. Baseline metabolism and evaporation continue.

![The shared reserve recovers in another 43.67 ms and the split reserve in 138.33 ms.](foot-recovery.svg)

The vertical axis shows units still to replenish. The shaded region is a projection. At 250 ms the shared reserve A lacked 65.5 units. The evenly split reserves B lacked 103.75 units, all on the second foot. A recovered after another **43.67 ms**, B after **138.33 ms**. At 400 ms both had used 0.91182 J/kg including baseline, stored 0.41182 J/kg of heat and gained 0.01398 mg/kg of water. The integral of stored heat differed, 0.08854 versus 0.08786 J·s/kg. The calculation changes rate at the exact moment each reserve fills.

[Pacific parrotlets adjusted toe motion at contact](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Chicken ankle recordings distinguished brief and sustained responses](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Researchers measured metabolism and evaporative water loss in Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/). These studies concern different species and tissues. The learning rule, timing and energy budgets are simulation assumptions. None determines a movement.

## Which toes responded?

The [two-foot predictor](src/ToeSequence.cs) now estimates a separate probability for each toe on the other foot. Any number of toes may respond during the 125 ms window. Each counts once. A complete window with no response supplies four negative observations. A gap cancels the entire window. The [panel](src/CareReading.cs) reports the average squared probability error across the four toes. The prediction is scored before learning and does not direct movement.

In [480 synthetic trials with `-AcrossDigits`](tests/Measure-ToeSequence.ps1), the other foot always responded after 60 ms. Its third or fourth toe took the load. The old scores for response and timing were identical across all three sequences. Lower values in the table mean better predictions of **which** toes responded. The first four events in each sequence establish a history.

| Events 81–160 | First foot alone | First foot and starting toes | More weight on recent matches |
|---|---:|---:|---:|
| Same pattern throughout | 0.127 | 0.001 | 0.015 |
| Reversed after event 80 | 0.127 | 0.248 | 0.090 |
| Reversed every four events | 0.127 | 0.130 | 0.149 |

The [energy calculation](src/HeatWaterBalance.cs) uses the same pressure signals. The two feet produced 13 relay spikes each. We fixed the combined capacity at 512 units and the maximum restoration rate at 1.5 units per millisecond, with 75% efficiency. One unit is 1/4096 J/kg in this example.

![After 250 ms the shared reserve is full. Two separate reserves still lack 19.25 units in total.](foot-reserves.svg)

The chart shows the amount still to restore after each millisecond. The vertical marks locate the first relay spikes. A lets both feet draw on the same reserve. B splits both capacity and recharge equally. In B, unused capacity on one side cannot help the other.

| At 250 ms | A · Shared | B · Split |
|---|---:|---:|
| Signal cost, units | 229 | 229 |
| Energy supplied above baseline, units | 305.33 | 279.67 |
| Still to restore, units | 0 | 19.25 |
| Stored heat, J/kg | 0.26204 | 0.26048 |
| Net water gain, mg/kg | 0.00932 | 0.00853 |

The second foot still owed 19.25 units. At 75% efficiency, it would take another 25.67 input units to replace them. The apparent saving comes from stopping the calculation before recovery ends. Both calculations apply baseline metabolism and evaporation once. They omit the cost of learning.

[Pacific parrotlets adjusted their grip on different surfaces](https://elifesciences.org/articles/46415). [Two Australian parrot species were studied for metabolic rate and evaporative water loss](https://pubmed.ncbi.nlm.nih.gov/29440360/). Neither study establishes how African grey feet share an energy supply. The two arrangements and their parameters are hypotheses for comparison.

## When the other foot responds

The [earlier estimate](#learning-across-the-two-feet) asked whether the other foot would respond within 125 ms. The [new estimate](src/ToeSequence.cs) asks that question at each millisecond from 1 through 125. It records only the first rising relay signal after the opening pressure sample. A gap cancels the observation. Each prediction uses only previous completed events. The [panel](src/CareReading.cs) reports the session averages. No motor decision reads these scores.

![Timing error jumps after event 80. The recent history curve falls below the pooled curve sooner.](response-time.svg)

Each point ends a block of four events. Lower means less squared probability error, averaged over 125 deadlines. A uses the first foot alone. B includes its initial group of toes. C halves the weight of older evidence every four matching encounters. Each group’s first encounter is unscored. Only 60 deadlines distinguish the two delays.

| Synthetic sequence | Events | A | B | C |
|---|---:|---:|---:|---:|
| Before reversal | 5–80 | 0.131 | 0.018 | 0.029 |
| After reversal | 81–100 | 0.123 | 0.372 | 0.231 |
| After reversal | 141–160 | 0.122 | 0.140 | 0.020 |
| Unchanged throughout | 81–160 | 0.122 | 0.001 | 0.015 |
| Reversed every four events | 81–160 | 0.122 | 0.125 | 0.144 |

[Export 480 episodes with `-AcrossTiming`](tests/Measure-ToeSequence.ps1). Recent experience helped after a single reversal and hurt when the pattern kept alternating. The binary scores were identical across all three sequences.

The [separate energy calculation](src/HeatWaterBalance.cs) starts each 250 ms window full. Each foot produces 13 relay spikes. Both feet together cost 229 units, each worth 1/4096 J/kg. Each millisecond can restore 1.5 units of earlier expenditure at 75% efficiency. With 20 ms between responses, the minimum starting reserve rose to **92 units**, compared with **10.5** at 80 ms. Both reserves recovered fully. With evaporation fixed, both windows ended with the same stored heat (0.26204 J/kg) and net water gain (0.00932 mg/kg). Learning costs are excluded.

[Pacific parrotlets were studied on different landing surfaces](https://elifesciences.org/articles/46415). [Researchers measured metabolic rate and evaporative water loss in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/). These studies motivate the measurements. The delays, energy units, recharge and learning rules are simulation assumptions. Their values in African greys remain unknown here.

## Learning across the two feet

After 250 ms without rising pressure signals from either foot, the [new predictor](src/ToeSequence.cs) waits for the first group of active toes. If only one foot responds in that pressure sample, it estimates whether the other will respond within the next 125 ms. It uses the original rising relay signals, separate from the [two recovery models](#one-millisecond-apart).

The first encounter with each group supplies evidence. From the second encounter onward the prediction is scored **before** learning the result. Repeated spikes count once. Missing data cancel an unfinished observation, even after an early response. If both feet respond within the first sample, neither takes the lead. Slower sampling can therefore exclude more events. The [panel](src/CareReading.cs) shows errors and counts for this session. The estimates never enter movement selection.

![After event 80 the pattern reverses. Recent history adapts sooner than full group history.](opposite-foot.svg)

The horizontal axis gives the last event in each block of four. The vertical axis shows mean squared probability error, lower is better. A uses the first foot alone. B also uses the initial group of toes. C halves the weight of past evidence every four completed encounters with that group on that side.

| Synthetic sequence | Events | A | B | C |
|---|---:|---:|---:|---:|
| Before reversal | 5–80 | 0.266 | 0.018 | 0.029 |
| After reversal | 81–100 | 0.255 | 0.774 | 0.465 |
| After reversal | 141–160 | 0.253 | 0.291 | 0.026 |
| Same pattern throughout | 81–160 | 0.254 | 0.001 | 0.015 |
| Pattern alternates every four events | 81–160 | 0.254 | 0.258 | 0.284 |

[Export 480 episodes with `-AcrossFeet`](tests/Measure-ToeSequence.ps1). In each sequence the first four scores are blank. A pressure pulse on three pads of one toe produced 36 outgoing signals, 36 arrivals and 13 relay spikes. A second pulse on the other foot 60 ms later doubled the [estimated signal cost](src/HeatWaterBalance.cs) from 114.5 to 229 units. Over the same 250 ms, stored heat rose from 0.21545 to 0.24341 J/kg and net water gain from 0.00349 to 0.00699 mg/kg under fixed evaporation. The comparison excludes the cost of learning.

[Pacific parrotlets adjusted their toes and claws after contact](https://elifesciences.org/articles/46415). [Two Australian parrot species were studied for thermal and water balance](https://pubmed.ncbi.nlm.nih.gov/29440360/). Neither study establishes these timing windows, costs or a cross-foot learning rule in African greys. The numbers are model assumptions and synthetic outcomes.

## One millisecond apart

[Exact coincidence](#the-same-count-on-each-foot) gives zero both for spikes one millisecond apart and for spikes far apart. The [foot panel](src/CareReading.cs) now also compares their timing over the last 250 ms.

![Four spikes per side, none simultaneous. Trace similarity is 0.387 at a 99 ms shift and 0.925 at a 127 ms shift.](foot-traces.svg)

Dots mark spikes. Green shows the left foot and dashed orange the right. With a 128 ms pressure cycle, a 127 ms shift puts the right spikes one millisecond ahead in this example. **S** compares the decaying traces. It includes the full decay of each spike inside the window. A silent side leaves S blank.

We drew on [van Rossum’s spike distance](https://pubmed.ncbi.nlm.nih.gov/11255567/) and [Schreiber and colleagues’ timing measure](https://pubmed.ncbi.nlm.nih.gov/20740049/). For each cross-foot pair we sum exp(−|Δt|/12 ms), then divide by the geometric mean of the two within-foot sums, including self pairs. The 12 ms scale is assumed. Firing rate affects S. It cannot prove a connection between the two sides.

| Right shift, fixed recovery | S | Minimum reserve, model units | Stored heat, J/kg | Net water, mg/kg |
|---|---:|---:|---:|---:|
| 0 ms | 1.000 | 23.34 | 0.890310 | +0.040470 |
| 99 ms | 0.387 | 17.99 | 0.893730 | +0.041182 |
| 127 ms | 0.925 | 21.84 | 0.890677 | +0.040531 |

[Export 480 rows with `-FootTrace`](tests/Measure-Release.ps1). Across two recovery models 432 rows had activity on both sides. Of 325 with no exact matches, nine scored at least 0.9. We independently checked every score by summing spike pairs.

The [energy balance](src/HeatWaterBalance.cs) follows all 750 ms, including replenishment of earlier expenditure at up to 1.5 units per millisecond and 75% efficiency. We kept evaporation fixed. [Heat and water measurements in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide context only. These numbers are simulations without calibration to African grey feet.

## The same count on each foot

In the [previous pressure comparison](#two-pads-under-the-same-total-load) both feet received identical signals. This time the two pads on each foot rise together. We shift only the right foot. The [foot panel](src/CareReading.cs) counts a shared millisecond when at least one relay fires on each side. Several spikes on the same foot cannot create a coincidence.

![Each foot fires four times in A and fourteen in B. At zero offset every spike coincides. At 99 ms none coincide.](foot-overlap.svg)

Green upper dots show the left foot and orange lower dots the right. Vertical lines join exact matches. The right column counts shared milliseconds. A uses fixed recovery and B uses activity-dependent recovery. These are separate hypotheses. Each trace covers the final 250 ms of 750 ms at a period of 128 ms.

| Right delay, model B | Active ms | Shared ms | Peak cost in one ms | Stored heat, J/kg | Net water, mg/kg |
|---|---:|---:|---:|---:|---:|
| 0 ms | 14 | 14 | 9.564 | 0.275494 | +0.010999 |
| 99 ms | 28 | 0 | 8.996 | 0.275501 | +0.011000 |

Both runs sent 108 impulses and received 112. The first and last relay spikes occurred at 13 and 250 ms in both. The peak fell while total expenditure rose slightly. Release weights also changed. [The same assumed costs](src/HeatWaterBalance.cs) in model units apply to each millisecond and to the whole window.

[Export 240 sequences with `-FootPhase`](tests/Measure-Release.ps1). Of 49 pairs matched on period, pressure sum and input counts, 29 also matched both relay totals. Of those, 16 differed in shared milliseconds in at least one model. [Grip forces in lovebirds](https://pubmed.ncbi.nlm.nih.gov/36106504/) and [heat and water exchange in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) were measured in other species. They do not calibrate these simulated African grey neurons.

## Two pads under the same total load

We shifted the pressure on one of two pads on each foot. Both followed a triangular wave between 0.1 and 0.9. Over the final 250 ms of a 750 ms run, the two examples below each had a pressure sum of 499.4, 112 impulses sent and 116 arrivals. Arrivals can include impulses sent before the window.

![At offsets of 5 and 30 ms, model A produced 8 and 0 spikes, model B produced 30 and 32.](pad-timing.svg)

Solid and dashed lines show the two loads with a period of 64 ms. Paired dots show simultaneous spikes from the left and right relays. Σ counts both. A uses fixed recovery and B uses activity-dependent recovery. They are alternative calculations.

| Offset and model | Spikes | Active ms | First to last, ms | Energy above baseline, model units | Stored heat, J/kg | Net water, mg/kg |
|---|---:|---:|---:|---:|---:|---:|
| 5 ms A | 8 | 4 | 3–197 | 357.212 | 0.274710 | +0.010901 |
| 30 ms A | 0 | 0 | — | 353.212 | 0.273733 | +0.010779 |
| 5 ms B | 30 | 15 | 9–245 | 373.888 | 0.278781 | +0.011410 |
| 30 ms B | 32 | 16 | 4–244 | 374.888 | 0.279025 | +0.011441 |

[Export 240 pressure sequences with `-PressurePhase`](tests/Measure-Release.ps1). We sampled every millisecond at periods of 16, 32, 64 and 128 ms. Among 49 pairs with equal period, pressure sum and input counts, 39 differed in at least one relay count. [Energy accounting](src/HeatWaterBalance.cs) holds evaporation fixed. It assumes costs of 1 per emission, 2 per arrival, 0.25 per unit of release and 0.5 per relay spike.

The [read-only foot panel](src/CareReading.cs) counts distinct active milliseconds and spikes for both feet together. Times run from 1 to 250 in the latest window. “Atım yok” means a measured interval was silent. Stale data give no timing.

[Duck bill recordings](https://pubmed.ncbi.nlm.nih.gov/36607222/) and [heat and water measurements in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide comparisons. Neither gives these parameters for African grey feet.

## One millisecond between two outcomes

Four simulated pads sent a total of 100 impulses. Each foot had two active pads feeding a single relay. The inputs repeated every 16 ms. We shifted the second train on each foot while keeping the number of impulses and the total release weight fixed.

![At offsets of 5 and 6 ms the relay counts were 12 and 4. The last responses were at 396 and 55 ms.](relay-phase.svg)

**Δt** is the offset. The bars count spikes from both relays. Open and filled circles show the first and last spike times. The lines span those times and include quiet intervals. The figure uses activity-dependent recovery.

| Offset | Spikes | Last spike | Energy above baseline, model units | Stored heat, J/kg | Net water, mg/kg |
|---|---:|---:|---:|---:|---:|
| 0 ms | 18 | 360 ms | 324.84 | 0.64181 | +0.009913 |
| 5 ms | 12 | 396 ms | 321.84 | 0.64107 | +0.009822 |
| 6 ms | 4 | 55 ms | 317.84 | 0.64010 | +0.009700 |
| 15 ms | 18 | 375 ms | 324.84 | 0.64181 | +0.009913 |

Across [1,620 cases with `-DigitPhase`](tests/Measure-Release.ps1), shifting one train could increase or decrease the response. The count varied at 10 of 36 periods with fixed recovery and 17 with activity-dependent recovery. Every shifted train kept its last impulse. The [new summary](src/HeatWaterBalance.cs) measures timing and energy in the same pass. Silent relays have no first or last time. If the reserve fails, the summary returns no total.

[Experiments in rat somatosensory cortex](https://pubmed.ncbi.nlm.nih.gov/16778049/) examined the combined effect of synchronous inputs. [Measurements in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) link metabolic heat and evaporation under heat stress. We kept evaporation fixed and used the [same assumed costs](#where-the-impulses-meet) as before. The abrupt difference between 5 and 6 ms is a property of the simulated thresholds and time steps. We have no corresponding measurement in African grey feet.

## Where the impulses meet

Can identical sensory inputs cost different amounts of energy? We sent the same impulses to four simulated pads, two per foot. On each foot they either shared a relay or fed separate digits. In the [detached calculation](src/PlantarAfferents.cs), the relay keeps its membrane voltage, refractory time and residual input. That last quantity matters even after the final arrival.

![At a period of 6 ms the 268 input spikes produced 20 or 4 relay spikes with fixed recovery, and 68 or 4 with activity-dependent recovery. The final pair fired at 407 ms.](digit-relay.svg)

Each dot is one impulse. The top row shows the input. **A** uses fixed recovery and **B** uses activity-dependent recovery. **1** groups the pads on each foot and **2** separates them. In B1 the last impulses arrived at 400 ms and the relays fired again at 407 ms.

| At a 6 ms period | Relay spikes | Energy above baseline, model units | Stored heat, J/kg | Net water, mg/kg |
|---|---:|---:|---:|---:|
| A1 | 20 | 832.42 | 0.76573 | +0.025403 |
| A2 | 4 | 824.42 | 0.76377 | +0.025159 |
| B1 | 68 | 869.90 | 0.77488 | +0.026547 |
| B2 | 4 | 837.90 | 0.76706 | +0.025571 |

[Across 144 cases](tests/Measure-Release.ps1) with `-DigitCost`, grouping increased the spike count at 20 of 36 periods in A and 21 in B. All other comparisons tied. We also compared copies of active relays with 980 individual milliseconds of uninterrupted simulated pressure. Energy, heat and water matched at every step.

[Recordings in cats](https://pubmed.ncbi.nlm.nih.gov/23409195/) show that several tactile inputs can dominate one relay neuron. [Research on mulga parrots and galahs](https://pubmed.ncbi.nlm.nih.gov/29440360/) measured metabolism and evaporative cooling under heat stress. Neither study supplies these digit connections or costs for African greys. For this [energy calculation](src/HeatWaterBalance.cs) we assumed 0.5 units per relay spike and immediate energy supply. The balance spans 250 ms of quiet and 500 ms of comparison. Evaporation stays fixed, so the water difference comes from modelled metabolic production.

## The cost of a stronger response

The [previous comparison](#two-bursts-and-one-reserve) assigned a cost to each impulse and its arrival. What changes if the amount released at a terminal also carries a cost?

The new [calculation](src/HeatWaterBalance.cs) uses a [copy of each terminal](src/PlantarAfferents.cs), including impulses still travelling and the time before its sensor can fire again. It adds 0.25 relative units per unit of release weight at arrival. A count alone cannot identify which terminal fired. We verified that the copies reproduced the next 70 ms of a continuous synthetic pressure record without changing the original signals.

We repeated two 500 ms bursts with gaps of 2 to 100 ms. The table shows the shortest tested gap that kept the peak within 150 units and the shortest that fully restored the reserve by the start of the second record.

| Recovery model | Offset between feet | Peak at most 150 | Reserve full at restart |
|---|---:|---:|---:|
| Fixed | 0 ms | 80 ms | 94 ms |
| Fixed | 1 ms | 74 ms | 90 ms |
| Activity-dependent | 0 ms | 99 ms | None through 100 ms |
| Activity-dependent | 1 ms | 93 ms | 99 ms |

With simultaneous inputs and activity-dependent recovery, increasing the gap from 2 to 100 ms reduced the peak from 294.57 to 148.59 units. After the longer gap the second burst produced a stronger response. Total energy input above baseline therefore **rose** from 2,398.10 to 2,398.67 units. At 1.5 s, stored heat rose from 1.71047 to 1.71061 J/kg and net water from +0.073184 to +0.073202 mg/kg.

[Export 396 cases with `-WeightedBurst`](tests/Measure-Release.ps1). We used a 300-unit reserve for the calculation. The 150-unit line is a comparison. The offset changes the number of impulses captured in each record.

[Experiments in rats](https://pubmed.ncbi.nlm.nih.gov/9698309/) link recent activity with recovery at a specific synapse. [Presynaptic ATP measurements](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) implicate vesicle cycling in energy demand. [Heat and evaporative cooling have been studied in two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/). Our timing and conversion factors are engineering assumptions. They do not measure fatigue in African greys.

## Two bursts and one reserve

How much time must separate two bursts of sensory impulses for the second to fit the same energy reserve? We repeated a 500 ms emission record from two active pads on each foot. The [calculation](src/HeatWaterBalance.cs) carried forward undelivered impulses, costs still spreading over time and the remaining energy deficit.

![With synchronous inputs the required capacity reaches 113 units at a 76 ms gap. Both release weights keep rising.](burst-gap.svg)

For simultaneous inputs, **A** is the peak reserve required in relative units. **B** and **C** are the first release weights at one right-foot terminal during the second burst, with fixed and activity-dependent recovery respectively. The horizontal axis gives the gap between records. The two weights are independent comparisons and do not determine energy use.

At a gap of 75 ms, the peak reached 114.5 units. At 76 ms, 113 units sufficed even though five units were still missing when the second record began. The first new impulse came three ticks into that record. Even at an 80 ms gap, when the energy reserve had fully recovered, the two weights were only 0.717 and 0.886 on a scale where a fresh response is 1.

| Offset between feet | Shortest tested gap that fit 113 units | Heat stored at 1.18 s (J/kg) | Net water at 1.18 s (mg/kg) |
|---|---:|---:|---:|
| 0 ms | 76 ms | 1.44750 | +0.07031 |
| 1 ms | 71 ms | 1.44359 | +0.06982 |

[Export 198 cases with `-BurstGap`](tests/Measure-Release.ps1). Gaps ran from 2 to 100 ms to respect the model’s four refractory ticks. A separate 300-unit reserve allowed the calculation to finish even when 113 units ran out. The offset moved some impulses past the cutoff, so the two rows contain different impulse counts.

[Experiments at rat synapses](https://pubmed.ncbi.nlm.nih.gov/9698309/) show that recent activity can accelerate recovery. [Measurements in two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/) relate metabolic heat to evaporative cooling. The capacities, times and energy conversions here are numerical assumptions. The comparison cannot set a rest period for a grey parrot.

## After the last impulse

Imagine that the simulated foot sensors send their last impulses at 500 ms. In the example below, each foot has one active pad. At 502 ms the reserve is full, but two impulses are still in transit. They arrive together at 503 ms. At 506 ms both the remaining expense and the amount to replenish reach zero.

![At 502 ms four cost units are pending and the reserve is full. At 503 ms two units have been spent.](in-transit.svg)

**A** shows future costs of signals already sent. **B** shows energy already spent and still to replace. Both use the same relative unit. Hover over [foot contact](src/CareWindow.cs#L200-L201) in a build from this source to see how many impulses are in transit and their contribution to the [pending cost](src/CareReading.cs). The [separate projection](src/HeatWaterBalance.cs) assumes no further emissions. A lost reading cannot establish that condition.

For each of four patterns we stopped the calculation of new emissions at seven different times, 494 through 500 ms. The table uses the last of those cutoffs. All balances start at 0 ms. One relative unit stands for 1/4096 J/kg. Each millisecond the model may use up to two units above baseline to replace earlier spending at 75% efficiency.

| Active pads per foot | Offset | Final refill | Heat stored at 580 ms (J/kg) | Net water at 580 ms (mg/kg) |
|---|---:|---:|---:|---:|
| 1 | 0 ms | 506 ms | 0.57563 | +0.01758 |
| 1 | 1 ms | 506 ms | 0.57465 | +0.01746 |
| 2 | 0 ms | 580 ms | 0.71625 | +0.03516 |
| 2 | 1 ms | 576 ms | 0.71430 | +0.03491 |

With two synchronous pads on each foot the peak reserve requirement rose from 112.5 to 113 units **after** the last emission. Shifting one foot by 1 ms moved one impulse per active pad past the cutoff, so the two schedules did different amounts of work. [Export 2,548 readings for 28 cases with `-InFlight`](tests/Measure-Release.ps1).

[Presynaptic ATP measurements](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) link activity with local energy supply. [Measurements in mulga parrots and galahs](https://pubmed.ncbi.nlm.nih.gov/29440360/) link metabolic heat and evaporative cooling. Our 3 ms transit, cost weights, refill rate and conversion to heat and water are numerical assumptions. The figures cannot establish how quickly an African grey recovers.

## How long does replenishment take?

In the [foot pressure model](src/PlantarAfferents.cs), moving the signals from one foot by 1 ms lowered the peak reserve requirement from 3 to 2.5 relative units. Yet the longest run of ticks ending with energy still to replenish doubled from 3 to 6. The [read-only panel](src/CareReading.cs) now shows this run within the last 250 ms.

Each tick lasts 1 ms. The assumed supply is two units above baseline, of which 75% can restore past expenditure. New costs draw on the reserve before that restoration. The balance entering the window matters. Consider two active pads per foot and the 250 ms ending at 500 ms.

| Signals | Opening deficit | Peak needed | Peak if we incorrectly started full | Heat stored (J/kg) | Net water (mg/kg) |
|---|---:|---:|---:|---:|---:|
| Together | 54 | 112.5 | 60 | 0.32349 | +0.01526 |
| Offset by 1 ms | 54 | 110.5 | 58 | 0.32300 | +0.01526 |

The [continuous calculation](src/HeatWaterBalance.cs) uses a store of 300 units and a conversion of 1/4096 J/kg per unit. Both examples received the same metabolic input. Their change in reserve differed by two units, accounting for the difference in stored heat.

[Export 1,004 overlapping windows with `-Supply`](tests/Measure-Release.ps1). With one active pad per foot, resetting the balance changed the amount replenished in 394 of 502 windows. With two per foot it understated the peak in all 502. The rate in this comparison stays fixed even as the number of active pads doubles.

[Resting nerve terminals consume energy](https://pubmed.ncbi.nlm.nih.gov/34860552/), and [metabolism and evaporation have been measured in two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/). Our cost and recovery rates are numerical assumptions. A positive balance awaiting replacement cannot diagnose fatigue or change Jako’s behavior.

## Where a quarter second begins

The [pressure readout](src/CareReading.cs) now reports modeled energy demand over the most recent 250 ms. A signal arriving just before the window can still cost energy inside it. Each emission counts as one unit. Each arrival costs two units spread over three ticks. The [sensory circuit](src/PlantarAfferents.cs) keeps the remaining cost from the previous two ticks, even when nobody opens the panel.

| Window ends at | Cost of new events | Carried in | Still due | Spent in window |
|---|---:|---:|---:|---:|
| 500 ms | 216 | 0 | 0 | 216 |
| 501 ms | 212 | 2 | 0 | 214 |
| 502 ms | 212 | 1 | 0 | 213 |
| 503 ms | 216 | 0 | 2 | 214 |

These are synchronized inputs from two simulated pads. Across both timing patterns, expenditure differed from the cost of new events in 324 of [502 overlapping windows](tests/Measure-Release.ps1). Use `-RollingDemand` to reproduce them.

**Heat and water.** The [offline calculation](src/HeatWaterBalance.cs) subtracts two readings of one continuous balance. The reserve may already be partly depleted when a window begins. At 500 ms the two patterns produced the same net water gain of 0.008708 mg/kg in the window. Stored heat increased by 0.257650 J/kg for simultaneous signals and 0.257406 J/kg for signals 1 ms apart. The first train drew one extra unit from the reserve.

The panel uses relative units. The offline example assumes 1/4096 J/kg per unit. [Presynaptic ATP measurements](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [whole-body heat and water measurements in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) address different scales. We have no measured conversion for an African grey’s foot.

## When does an arrival cost energy?

A signal arrives at a simulated nerve terminal. What changes if the associated energy use takes several milliseconds? In the [separate balance calculation](src/HeatWaterBalance.cs) we can now charge half at arrival and a quarter on each of the next two ticks. The alternative still charges everything at once. Both use the same emissions, arrivals and total cost.

[Presynaptic ATP measurements](https://www.sciencedirect.com/science/article/pii/S0092867414000130) link energy demand to neural activity. [Measurements in mulga parrots and galahs](https://pubmed.ncbi.nlm.nih.gov/29440360/) link whole-body metabolism and evaporative cooling. Neither study supplies this timing pattern or a cost per signal for an African grey. We chose the fractions to isolate the effect of timing.

| Minimum reserve for two active pads | Together | One foot 1 ms later |
|---|---:|---:|
| Immediate cost | 4 | 4 |
| Cost across three ticks | 3 | 2.5 |

A unit is 1/4096 J/kg. At 250 ms all four runs have spent 212 units above baseline on signals. With 75% replenishment efficiency they each required 282⅔ units of metabolic input above baseline. Stored heat reached 0.25651 J/kg and net water gain reached 0.00863 mg/kg in each run.

At 251 ms two simultaneous arrivals cost four units. With the spread charge, two units are already spent and two are still due. The latter produce no heat or metabolic water yet. Gaps in the history leave the balance unknown. [Export 1,004 readings with `-ArrivalCost`](tests/Measure-Release.ps1).

## When two feet send signals together

The [read-only foot panel](src/CareReading.cs) now counts arrivals at simulated synapses in the sustained pressure channel. It aligns the feet millisecond by millisecond before taking the peak. The ratio compares that peak with the mean count per millisecond over the last 250 ms. A quiet window has no ratio. Missing measurements produce no reading.

![Circles and squares represent arrivals from opposite feet. The same 70 arrivals give peaks of two or one per millisecond depending on timing.](arrival-peaks.svg)

The chart shows the first 35 ms. The bars add the two feet. The ratios on the right use the full quarter second. With one active pad on each foot, both start at a load of 0.8 in the top example. Below, one pad starts at 0.6 and reaches 0.8 at 5 ms. Its first arrival moves from millisecond six to seven. The [sensory model](src/PlantarAfferents.cs) produces 35 arrivals per foot either way.

**Does twice the peak require twice the energy?** In this example both traces need a four-unit reserve. Each emission costs one unit of 1/4096 J/kg and each arrival two. Refilling draws at most two units per millisecond above baseline. With 75% refill efficiency, both traces end with 0.25651 J/kg stored as heat and a net water gain of 0.00863 mg/kg. Heat accumulates slightly earlier when signals coincide. These values come from the [separate energy calculation](src/HeatWaterBalance.cs). The panel shows counts and timing alongside the [relative cost spread over three ticks](#where-a-quarter-second-begins). The four-unit reserve above assumes immediate payment.

[Export 372 windows with `-TonicTiming`](tests/Measure-Release.ps1). Event counts cover a moving window. The energy columns accumulate from the start. [Chicken ankle recordings](https://pubmed.ncbi.nlm.nih.gov/1436491/) distinguish fast and slow adaptation, [presynaptic measurements](https://pubmed.ncbi.nlm.nih.gov/24529383/) relate activity to ATP supply, and [two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide whole-body heat and water comparisons. The timing and costs here are model assumptions. We have no corresponding calibration for an African grey’s foot.

## The same energy at different times

In [the pressure model](src/PlantarAfferents.cs), two pads start at 0.8 on a unit scale. In the second run, one starts at 0.4 and reaches 0.8 at 2 ms. The corresponding sensory cell emits its first spike one millisecond later. We matched event counts in the sensitive channel only. Pressure histories differ.

Each train contains 100 emissions at one energy unit each and 100 arrivals at two units each in 250 ms. A unit is 1/4096 J/kg. The five successive costs repeat 50 times.

| Signal timing | Costs per millisecond | Minimum capacity at 75% efficiency | First peak |
|---|---|---:|---:|
| Together | 2, 0, 0, 4, 0 | 4.5 | 6 ms |
| Offset by 1 ms | 1, 1, 0, 2, 2 | 4 | 5 ms |

The [balance](src/HeatWaterBalance.cs) now tracks the largest sum of outstanding energy and new demand **before** replenishment. The gross supply limit is two units per millisecond above baseline. With sufficient capacity both examples end at 0.284953 J/kg of stored heat and a net water gain of 0.012105 mg/kg. The heat builds up at different times.

Of 448 paired capacity and efficiency settings, six supported the offset train alone, 311 supported both, and 131 supported neither. [Export with `-PadPhase`](tests/Measure-Release.ps1). The full-trace columns always use a separate 300-unit store. [Synaptic ATP measurements](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [metabolic and evaporative measurements in two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/) concern different scales. The costs, efficiencies and timing here are model assumptions.

## The cost of refilling the reserve

[Activity at nerve terminals](https://pubmed.ncbi.nlm.nih.gov/24529383/) can increase local ATP production. [Resting terminals also consume energy](https://pubmed.ncbi.nlm.nih.gov/34860552/). In two Australian parrot species, researchers measured [whole-body metabolism and evaporative cooling](https://pubmed.ncbi.nlm.nih.gov/29440360/). These studies motivate separating costs at different scales. The values below are engineering assumptions.

The [optional model](src/HeatWaterBalance.cs) keeps the metabolic input for replenishment capped at two units per millisecond **above baseline**. At 75% efficiency, at most 1.5 units reach the reserve. The remainder becomes heat. Oxygen use and metabolic water reflect the full input. We subtract the energy stored during refill from the heat balance, so the loss enters once.

Two sensory pads use 300 units over 250 ms. Each unit is 1/4096 J/kg. The minimum starting capacity is for this signal train alone. The three columns to its right use a full 54-unit store.

| Efficiency | Minimum capacity | Still missing at 250 ms | Heat stored (J/kg) | Net water (mg/kg) |
|---:|---:|---:|---:|---:|
| 50% | 54 | 52 | 0.321289 | 0.015137 |
| 60% | 5.2 | 2.8 | 0.309115 | 0.015116 |
| 75% | 4.5 | 2.5 | 0.284953 | 0.012105 |
| 100% | 4 | 2 | 0.260742 | 0.009094 |

At 75%, average capacity to replenish exceeds average demand. Yet a four-unit store falls short at millisecond six. It holds 1.5 units when a two-unit pulse arrives. [Export the 448 cases with `-Efficiency`](tests/Measure-Release.ps1). [The checks](tests/ReleaseChecks.cs) use integer tenths of a unit as an independent calculation. This comparison has no effect on hunger, thirst or nerve activity.

## When sensory activity draws on a reserve

A pulse of activity can use stored energy before the store fills again. [Presynaptic measurements](https://pubmed.ncbi.nlm.nih.gov/24529383/) link synaptic activity to local ATP production. [Measurements in two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/) address whole-body metabolism and evaporative cooling. Neither study supplies these parameters for African greys.

The [optional calculation](src/HeatWaterBalance.cs) starts with a full ideal reserve. Each millisecond, sensory signals can spend only what was available at its start. Oxygen use replenishes only earlier withdrawals. Heat from the pulse enters the balance once, at use. Metabolic water follows oxygen consumption. A missing interval leaves the result unknown.

In [one replay](tests/ReleaseChecks.cs), signals from two pads cost 2, 0, 0, 4 and 0 units in successive milliseconds, repeated 50 times. Each unit is 1/4096 J/kg. Capacity is four units.

| Refill limit per ms | First shortfall | Units restored by 250 ms | Units still missing |
|---:|---|---:|---:|
| 1 | 6 ms | — | — |
| 2 | None | 298 | 2 |
| 4 | None | 300 | 0 |

Both complete runs store 0.1875 + 300/4096 J/kg of heat. With 4 J and 0.5 mg metabolic water per mL of oxygen, each restored unit adds 1/32768 mg/kg of water. The calculation assumes lossless replenishment. [Export all 1,505 combinations with `-Reserve`](tests/Measure-Release.ps1). A shortfall rules out that assumed supply for this replay. It says nothing about a living bird’s health.

## One body, several sensory channels

Two simulated sensory populations can respond to the same pressure. Adding their two complete energy balances charges the body twice for the same interval. The [new calculation](src/HeatWaterBalance.cs) combines the signals first, then integrates oxygen use, stored heat and water once per millisecond. Each of the five channels on each foot can be selected once. A repeated selection has no effect.

In the first 250 ms, two pads under constant load produce these [model counts](src/PlantarAfferents.cs).

| Population | Spikes sent | Arrivals | Extra energy (J/kg) |
|---|---:|---:|---:|
| Tonic | 72 | 70 | 0.0517578125 |
| More sensitive | 100 | 100 | 0.0732421875 |
| Together | 172 | 170 | 0.125 |

For this example each emission costs 1/4096 J/kg and each arrival twice that. Release and relay costs are zero. With 0.1875 J/kg of baseline heat storage, adding the two separate balances gives 0.5 J/kg. Counting the baseline once gives **0.3125 J/kg**. The baseline water deficit is 0.25 mg/kg. At 4 J and 0.5 mg metabolic water per mL of oxygen, the additional 0.125 J/kg reduces that deficit to 0.234375 mg/kg.

[Export 168 readings with `-Populations`](tests/Measure-Release.ps1). The [checks](tests/ReleaseChecks.cs) also cover all ten channels together, with release and relay costs under each of two alternative recovery models. [Presynaptic ATP measurements](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [metabolic and evaporative measurements in two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/) concern different scales. These rates are illustrative. No individual African grey’s energy or hydration can be inferred from them.

## The same signal in two windows

At 250 ms the model reports 72 outgoing spikes and 70 arrivals. At 375 ms it reports exactly the same numbers. **In between, 36 new spikes left and 36 arrived.** Subtracting the readings hides them. Adding the readings counts the gold interval twice.

![Each pair shows emissions and arrivals. The two windows share 36 emissions and 34 arrivals. Together they contain 108 emissions and 106 arrivals.](signal-overlap.svg)

Each pair gives emissions first and arrivals second. Two loaded pads each send a spike at 3 ms and every 7 ms thereafter. It reaches the terminal 3 ms later. The [sensory history](src/PlantarAfferents.cs) holds the latest 250 completed milliseconds. The [offline balance](src/HeatWaterBalance.cs) uses each new millisecond once, in order. A lost millisecond or a reset starts a separate balance from the available window. A duplicate reading adds nothing.

For a simple check, let one emission cost 1/4096 J/kg and one arrival 2/4096 J/kg. Set release and relay costs to zero. At 375 ms the total extra cost is (108 + 2 × 106) / 4096 = 0.078125 J/kg. Adding the windows would give 0.103515625 J/kg. With the [same illustrative rates](tests/ReleaseChecks.cs), the corrected balance gives 0.828125 J/kg of metabolic energy, 0.359375 J/kg of stored heat and 0.009765625 mg/kg of net water gain.

[Export 168 readings with `-Overlap`](tests/Measure-Release.ps1). At shared endpoints, polling every 25, 125 or 250 ms gave identical results, including the time integral of stored heat. [Synaptic ATP measurements](https://pubmed.ncbi.nlm.nih.gov/24529383/) and [metabolism and water loss in Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) motivate separate accounting. The example costs and delays are assumptions. They do not measure a grey parrot’s metabolism.

## The cost of a delayed signal

A signal sent at the end of one interval can arrive in the next. With a 3 ms model delay, two loaded pads produce 72 outgoing spikes and 70 arrivals in the first 250 ms. In the third window the counts reverse. The [sensory model](src/PlantarAfferents.cs) now records both.

The [offline calculation](src/HeatWaterBalance.cs) takes one foot, one channel and one completed window. Let E count emissions, A arrivals, S the sum of release weights and R relay spikes. The example adds Q = (E + 2A + 4S + 12R) / 4096 J/kg to a baseline that excludes those costs. It uses either fixed or activity-dependent recovery. Never add the two alternatives or overlapping windows.

| Last 250 ms of one second | Arrivals | Relay spikes | Heat stored (J/kg) | Net water gain (mg/kg) |
|---|---:|---:|---:|---:|
| Fixed recovery, either layout | 72 | 0 | 0.259065 | 0.008946 |
| Activity-dependent, pads on one toe | 72 | 18 | 0.327169 | 0.017459 |
| Activity-dependent, pads on two toes | 72 | 0 | 0.274435 | 0.010867 |

Both layouts start with the same baseline of 0.1875 J/kg stored and zero net water change per window. Assuming immediate aerobic supply at 4 J and 0.5 mg metabolic water per mL of oxygen, fixed work and unchanged losses, the increments are Q J/kg and Q/8 mg/kg. [Export the 16 cases with `-Budget`](tests/Measure-Release.ps1). Missing data cannot stand in for silence.

[Presynaptic ATP measurements](https://pubmed.ncbi.nlm.nih.gov/24529383/), [recovery in the chick auditory brainstem](https://pubmed.ncbi.nlm.nih.gov/21409439/) and [evaporative cooling in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) concern different systems. The coefficients are numerical examples. They cannot establish the energy cost of a grey parrot’s grip or change Jako’s thirst.

## The deficit before the final reading

How much water could the model have lost before the balance returned to zero? The [two-step calculation](src/FlightWork.cs) tracks evaporation minus metabolic water production. With losses W₁ and W₂ in successive steps, the largest deficit at the three boundaries is max(0, W₁, W₁ + W₂). With a constant rate within each step, the maximum over the full interval also occurs at a boundary. Without that assumption, an unmeasured peak could be larger.

In this example mechanical energy goes from 0 to 2 J/kg. Each step releases 4 J per mL of oxygen, with 1.5 mL/kg consumed in total. Evaporation costs 2 J/mg. The steps evaporate 0.5 and 0.75 mg/kg, produce 0.5 and 1 mg of water per mL of oxygen and account for 1 and 0.5 J/kg in combined dry heat transfer and heat storage.

| Intermediate energy (J/kg) | First loss (mg/kg) | Final net loss (mg/kg) | Peak (mg/kg) |
|---:|---:|---:|---:|
| 0 | 0.25 | 0 | 0.25 |
| 1 | 0.125 | 0.125 | 0.125 |
| 2 | 0 | 0.25 | 0.25 |

Checking just the two extreme energies misses the smallest possible peak. It occurs where the second step changes from a net gain to a net loss. Across [51,840 constructed cases](tests/CoolingPairChecks.cs), 1,381 allowed a positive first deficit and a nonpositive final loss on the same path. In 65 cases the possible peaks fell into two separate ranges. [Export the example with `-Peak`](tests/Measure-Oxygen.ps1).

[Wind tunnel measurements in budgerigars](https://doi.org/10.1242/jeb.48.1.67) and [cooling measurements in two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/) motivate tracking both flows. The coefficients are illustrative. This partial balance cannot establish hydration or thirst in an African grey.

## Two possible speed ranges

A missing speed sample leaves a question. Can a bird be moving at 1.1 m/s between the two steps? The answer depends on how accurately we know its height.

Take the [two-step flight](#one-flight-must-fit-both-totals) with the same heat, oxygen and water limits. Also constrain first-step evaporation minus metabolic production to −0.375 through −0.125 mg/kg. The remaining mechanical energy ranges are 1.5–1.75 and 2.25–2.5 J/kg. The [calculation](src/FlightWork.cs) subtracts the possible gravitational energy from each range and retains nonnegative kinetic energy. It converts each surviving interval using v = √(2K), with K in J/kg.

| Potential energy in J/kg | Possible intermediate speeds in m/s | Is 1.1 possible? |
|---|---|---|
| 1.25–1.50 | 0–1 or √1.5–√2.5 | No |
| 1.25–1.75 | 0–√2.5 | Yes |
| 2.50 | 0 only | No |
| 2.75 | No solution | No |

Across [28 height intervals](tests/CoolingPairChecks.cs), six retained a gap, two allowed only zero and one had no solution. Changing the height reference left all results unchanged. [Export with `-Speed`](tests/Measure-Oxygen.ps1).

[Pigeon landing studies](https://pubmed.ncbi.nlm.nih.gov/9817828/) measured kinetic energy and perch forces. [Experiments with mulga parrots and galahs](https://pubmed.ncbi.nlm.nih.gov/29440360/) measured metabolism and evaporative cooling under heat stress. The numerical example uses synthetic inputs and a point mass. It omits aerodynamic cost and supplies no speed command.

## One flight must fit both totals

Oxygen use can fit one flight path while water loss fits another. The [calculation](src/FlightWork.cs) now finds which energy levels between two steps explain both observations together. It keeps gaps between possible levels.

In this example, energy starts at 1 and ends at 2 J/kg. Each step accounts for 1 J/kg of dry heat transfer plus heat storage and 0.5 mg/kg of evaporation at 2 J/mg. The steps yield 4 and 2 J per mL of oxygen and produce 1 and 0.25 mg of water per mL, respectively. Net water here means evaporation minus metabolic production.

| Observations over both steps | Possible intermediate energy in J/kg |
|---|---|
| Oxygen 1.8125–2.5 mL/kg | 0–1.75 or 2.25–3 |
| Net water −0.25 to 0.0625 mg/kg | 0–0.5 or 1.5–3 |
| Both together | 0–0.5, 1.5–1.75 or 2.25–3 |

[Independent enumeration](tests/CoolingPairChecks.cs) agreed in 51,840 synthetic cases. The separate checks accepted 8,808 combinations, of which 7,784 shared a possible path. That rules out 1,024 combinations. In 230 cases more than one energy range survived. Another 6,000 checks recovered known energies from rounded totals. [Export with `-Middle`](tests/Measure-Oxygen.ps1).

[Budgerigar flight measurements](https://doi.org/10.1242/jeb.48.1.67) and [heat exposure studies in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide comparisons. The coefficients above are illustrative. This partial water balance cannot tell us how thirsty an African grey feels.

## Two possible water ranges

Suppose we know the oxygen used across two intervals of flight. How much water evaporated beyond what metabolism produced? The [calculation](src/FlightWork.cs) can now return two separate ranges. A value between them may be impossible.

Using the [previous example](#one-total-for-two-steps), set evaporation to 0.5 mg/kg per step and metabolic water production to 0.5 and 1 mg per mL of oxygen. At exactly 2 mL/kg total oxygen, the two possible paths give the following results.

| Middle energy in J/kg | Oxygen by step in mL/kg | Evaporation minus production in mg/kg |
|---:|:---:|---:|
| 1 | 0.5 + 1.5 | −0.5 |
| 3 | 1 + 1 | −0.75 |

A negative value means production exceeded evaporation. Other gains and losses lie outside this balance. If oxygen can range from 1.875 to 2 mL/kg, the possible results run from −0.75 to −0.5625 and from −0.5 to −0.4375 mg/kg. The [heat and water model](src/HeatWaterBalance.cs) keeps that gap.

[Independent enumeration](tests/CoolingPairChecks.cs) agreed on 17,280 synthetic cases. Of 7,020 feasible cases, 168 had two disjoint ranges. [Export with `-WaterGap`](tests/Measure-Oxygen.ps1). [Tucker measured respiration and evaporation in flying budgerigars](https://doi.org/10.1242/jeb.48.1.67). We used deliberately simple coefficients for this calculation. They cannot estimate hydration in an African grey.

## One total for two steps

The previous example kept energy per unit of oxygen constant. Now the two intervals may differ. Even with a fixed start and end, **where the climb happens** changes the total.

| Middle energy in J/kg | First step in mL/kg | Second step in mL/kg | Total in mL/kg |
|---:|---:|---:|---:|
| 0 | 0.50 | 2 | 2.50 |
| 1 | 0.50 | 1.5 | 2 |
| 2 | 0.75 | 1 | 1.75 |
| 3 | 1 | 1 | 2 |

Mechanical energy starts at 1 and ends at 2 J/kg. Each step uses 2 J/kg for heat transfer and storage including evaporation. We chose 4 and 2 J/mL for easy arithmetic. Adding the two independent oxygen ranges gives 1.5 to 3 mL/kg. Sharing the middle energy narrows this to **1.75 to 2.5**. The minimum occurs inside the interval.

The [solver](src/FlightWork.cs) checks the reachable ends and both points where a rise becomes a fall. The [heat and water constraints](src/HeatWaterBalance.cs) assume fixed evaporation and fixed dry heat exchange plus storage per step. [Enumeration](tests/CoolingPairChecks.cs) agreed on 144,000 synthetic cases, including 29,650 feasible pairs. [Export with `-TotalAir`](tests/Measure-Oxygen.ps1).

[Wind tunnel measurements in budgerigars](https://pubmed.ncbi.nlm.nih.gov/17740104/) found oxygen use could extend into recovery. [Two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/) also changed evaporative loss under heat. Our calculation omits delayed oxygen use and assumes known losses. It provides no species-specific estimate for Jako.

## Oxygen across two steps

At one end of the example, the first step uses 1.875 mL of oxygen per kg and the next uses 2. At the other end the values switch. Both steps allow either value on its own. Using 2 twice would require two different mechanical energies at the same instant.

| Shared energy in J/kg | First step in mL/kg | Second step in mL/kg |
|---:|---:|---:|
| 1.50 | 1.875 | 2 |
| 1.75 | 1.9375 | 1.9375 |
| 2.00 | 2 | 1.875 |

The [path calculation](src/FlightWork.cs) finds the work that each step can contribute to a complete path. The [heat and water balance](src/HeatWaterBalance.cs) then finds its possible oxygen range, assuming independent bounds on work and the sum of dry heat transfer and storage. In this example only, the two oxygen values must add up to 3.875 mL/kg. [Export nine sample pairs with `-LinkedAir`](tests/Measure-Oxygen.ps1).

[Enumeration](tests/CoolingPairChecks.cs) narrowed at least one work interval in 31,577 of 40,096 feasible cases and both in 11,283. A separate integer calculation checked oxygen bounds across 99,476 cases. All numbers here are synthetic. [A study of two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/) measured resting metabolism and evaporative water loss in heat. It supplies no calibration for a flying African grey.

## One path through several budgets

The [heat and water balance](src/HeatWaterBalance.cs) can require both a minimum and a maximum amount of work. The [path calculation](src/FlightWork.cs) now carries these limits across successive measurements. Here work is the positive part of the change in mechanical energy. A zero lower limit allows a drop with no recovered work. A positive lower limit requires a rise.

Consider energies of 0, somewhere between 0 and 1, then somewhere between 0 and 1 J/kg. Each step requires exactly 1 J/kg of work. Each pair looks possible on its own. But the first step needs the middle reading to be 1 and the second needs it to be 0. No single path works.

The solver first carries the reachable energy interval forward, then checks which values can still reach the end. [An independent enumeration](tests/CoolingPairChecks.cs) checked 100,000 synthetic cases with three readings and two work intervals. Of 40,096 feasible cases, 17,839 narrowed the middle reading and 12,456 required at least one drop. The reconstructed paths matched the minimum total work. [Export with `-HeatWork`](tests/Measure-Oxygen.ps1) to see a compatible middle value for each feasible heat pair in the preceding example.

[Measurements in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) relate water loss to metabolism under heat exposure. The work ranges here are synthetic. The model omits aerodynamic and muscular losses and does not choose flights.

## When work has a lower bound

Suppose oxygen use is fixed at 2 mL/kg in each of two intervals. If we know how much water evaporates and how much heat can leave or remain in the body, even **too little work** can leave energy unaccounted for. The [calculation](src/HeatWaterBalance.cs) now returns both ends of the compatible work interval.

| Synthetic quantities per kg | First interval | Second interval |
|---|---:|---:|
| Energy supplied, J | 8 | 8 |
| Evaporation, mg | 0.25 | 2 |
| Evaporative cooling, J | 0.5 | 4 |
| Dry heat loss + storage, J | 6–6.25 | 1–1.25 |
| Work, J | 1.25–1.5 | 2.75–3 |

Here we assign all work to a rise in mechanical energy from 0.5 to 4.5 J/kg. The two minimum amounts already add to 4. Only **1.75 J/kg** fits in the middle. Other costs of flight could change this result.

An [independent scan](tests/CoolingPairChecks.cs) found a positive lower bound in 41,041 of 99,476 feasible synthetic cases. Varying the two upper heat limits in this example gave 45 compatible pairs out of 81, nine with a unique middle energy. [Export with `-HeatWork`](tests/Measure-Oxygen.ps1).

[Evaporative cooling measurements in mulga parrots and galahs](https://pubmed.ncbi.nlm.nih.gov/29440360/) motivate tracking water and energy together. These example coefficients are model assumptions. They impose no flight requirement on a bird.

## Where the surplus can go

One path in the [previous calculation](#one-flight-several-oxygen-values) required 1 J/kg of work and 0.25 mg/kg of evaporation in the first interval. How could two oxygen volumes fit? Dry heat loss plus heat storage was free to increase. Now we can test a specified upper limit on their sum while holding work fixed.

| First interval | Lower limit only | Both limits |
|---|---:|---:|
| Dry loss + storage allowed, J/kg | ≥6 | 6–6.25 |
| Compatible oxygen, mL/kg | 1.875–2 | 1.875–1.9375 |
| Dry loss + storage at 2 mL/kg, J/kg | 6.5 | exceeds limit |

The [solver](src/HeatWaterBalance.cs) checks whether the extra evaporation needed to stay below the limit fits both the measured loss and the available water. A fixed oxygen intake can even make **zero** work impossible if there is nowhere for the remaining energy to go.

An [independent integer scan](tests/CoolingPairChecks.cs) held work at half the original ceiling in 99,476 synthetic cases. With the upper limit set 1 J/kg above the lower one, 76,584 still fit, including 27,183 with exactly one oxygen volume. [Export the two-interval example with `-Pair`](tests/Measure-Oxygen.ps1).

[Mulga parrots and galahs](https://pubmed.ncbi.nlm.nih.gov/29440360/) provide comparative measurements of heat exposure and evaporative cooling. The limits here are numerical assumptions. They provide no temperature estimate or flight restriction for Jako.

## One flight, several oxygen values

For [the same two intervals](#where-the-other-half-joule-goes), the first oxygen volume can range from **1.875 to 2 mL/kg**. The second must be 2. Here is what changes between the two extremes of the first interval.

| First interval, per kg | Low oxygen | High oxygen |
|---|---:|---:|
| Oxygen, mL | 1.875 | 2 |
| Evaporation, mg | 0.25 | 0.25 |
| Signed water term, mg | −1.625 | −1.75 |
| Positive work, J | 1 | 1 |
| Dry heat loss plus heat storage, J | 6 | 6.5 |

Read each column together. Swapping the water terms would break the balance. The [calculation](src/HeatWaterBalance.cs) first finds oxygen volumes that can satisfy both water limits. At each volume, the smallest possible evaporative loss must also fit the remaining energy budget. If extra metabolic water requires more cooling energy than the added oxygen supplies, that last condition can impose an upper limit. We included this case to check the arithmetic.

In the 11 × 11 grid, 55 of the 66 feasible pairs allowed several first-interval volumes and 11 allowed one. A [separate integer scan](tests/CoolingPairChecks.cs) checked both endpoints for 99,476 feasible cases at half their work ceiling. [Export with `-Pair`](tests/Measure-Oxygen.ps1).

[Measurements in two Australian parrots](https://pubmed.ncbi.nlm.nih.gov/29440360/) connect evaporation and metabolism under heat exposure. The table uses synthetic coefficients for a specified path. It provides no measured oxygen requirement for Jako.

## Where the other half joule goes

A feasible flight now comes with [one set of matching oxygen, water and heat values](src/HeatWaterBalance.cs). In this example the first interval permits 1.5 J/kg of positive work. The path uses 1. Where does the remaining 0.5 go?

| Quantity per kg | First interval | Second interval |
|---|---:|---:|
| Oxygen volume, mL | 2 | 2 |
| Evaporation, mg | 0.25 | 2 |
| Net water term before metabolic production, mg | −1.75 | 0 |
| Positive mechanical work, J | 1 | 3 |
| Evaporative cooling, J | 0.5 | 4 |
| Dry heat loss plus heat storage, J | 6.5 | 1 |

The illustrative coefficients give 4 J and 1 mg of metabolic water per mL of oxygen, with 2 J of cooling per mg evaporated. Each interval therefore has 8 J/kg to account for. In the first, the combined heat term can rise from its lower bound of 6 to 6.5. We cannot split it between heat lost and heat stored. The signed water term equals evaporation minus metabolic production. It is not a reading of hydration.

Of [66 feasible pairs](tests/CoolingPairChecks.cs) on the grid, 55 left room above the first heat floor. The allocation is one possibility. In the first interval above, 1.875 mL/kg of oxygen with a different water balance would also fit. [Export with `-Pair`](tests/Measure-Oxygen.ps1).

[Cooling in mulga parrots and galahs](https://pubmed.ncbi.nlm.nih.gov/29440360/) and [flight mechanics in Pacific parrotlets](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/) were measured in different experiments. We chose the coefficients for arithmetic checks. They do not estimate the physiology of an African grey.

## One flight through all the intervals

In the [two cooling intervals](#can-two-cooling-estimates-coexist), the first interval can require as little as 1 J/kg and the second as little as 2 J/kg. Each minimum assumes a different speed at the same instant. What sequence can actually connect the endpoints?

The [new calculation](src/FlightWork.cs) traces one path after restricting the energy at each instant from both directions. It starts at the highest allowed energy when bounded and keeps that level until an upper or lower limit forces a change. The backward pass reserves any rise needed to finish. With no recovery, extra work now could save at most its own cost later.

| Evaporative losses in the two intervals, mg/kg | One compatible energy sequence, J/kg | Positive work, J/kg |
|---|---|---|
| 0–0.5 and 1.5–2 | 0.5 → 1.5 → 4.5 | 1 + 3 |
| 0.25–0.5 and 1.5–1.75 | 0.5 → 2 → 4.5 | 1.5 + 2.5 |

The total stays at 4 J/kg. Narrowing the water loss range brings 0.5 J/kg of work forward. An [independent enumeration](tests/FlightEnvelopeChecks.cs) checked feasibility and minimum cumulative work at each point among paths that can finish, across 34,992 cases. [Export the cooling pairs with `-Pair`](tests/Measure-Oxygen.ps1).

[Evaporative cooling in two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/) and [mechanical measurements in Pacific parrotlets](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/) motivate separate constraints. These example values come from an offline point mass model. The calculation uses no screen distances or live measurements.

## When two errors cancel

In one synthetic meal, the bill rose almost exactly as far as on the previous two returns. Yet the rotation of the trunk contributed more and movement relative to the trunk contributed less. The [body trace](src/BillLift.cs) now compares each component with its own mean before updating all three together. One return adds one observation. The [panel](src/CareReading.cs) shows how much the opposite differences cancel.

| Difference from the previous mean | Percentage points of bowl diameter |
|---|---:|
| Pelvis | +0.0001 |
| Trunk rotation | +2.4654 |
| Neck including head corrections | −2.4882 |
| Total | −0.0227 |

This was the largest cancellation among 72 comparisons, at 100 Hz, fill 1, start 1193, third return. The smaller of the positive and negative sums, taken in magnitude, was 2.4655 points. [Export with `-Lift`](tests/Measure-MealWindow.ps1). [Separate measurements of head and body in pigeons](https://www.frontiersin.org/journals/neuroscience/articles/10.3389/fnins.2017.00551/full) motivated the distinction. The averaging rule is a model assumption. It estimates no muscle force and sends no motor command.

### Can two cooling estimates coexist?

The [earlier example](#when-cooling-depends-on-the-next-step) gave separate evaporation ranges for two flight intervals. Now [each interval](src/HeatWaterBalance.cs) can also take a bound on evaporation. Oxygen must allow both the measured loss and the water balance. The energy budget must cover evaporative cooling, dry heat exchange, heat storage and mechanical work.

With losses X and Y in mg/kg, the two work ceilings in this example are 2 − 2X and 2Y − 1 J/kg. The shared intermediate energy must lie between 5.5 − 2Y and 2.5 − 2X J/kg. Therefore Y − X must reach 1.5 mg/kg. Of 121 pairs spaced by 0.05 mg/kg, 66 qualify. Restrict X to 0.25–0.50 and Y to 1.50–1.75 and only (0.25, 1.75) remains. It fixes the middle energy at 2 J/kg.

An [independent grid search](tests/CoolingPairChecks.cs) agreed for all 226,800 sets of interval bounds and coefficients. [Export the pairs with `-Pair`](tests/Measure-Oxygen.ps1). Studies measured [cooling in two Australian parrots at rest](https://pubmed.ncbi.nlm.nih.gov/29440360/) and [flight mechanics in four Pacific parrotlets](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/). All numbers in this offline example are illustrative. No flight in an African grey was measured here.

## Three parts of a lift

**Evidence.** [Lessner and colleagues](https://pubmed.ncbi.nlm.nih.gov/37253450/) examined bill papillae and nerves in two African greys. A [study of pigeons on a moving platform](https://www.frontiersin.org/journals/neuroscience/articles/10.3389/fnins.2017.00551/full) measured head and body movement separately. Neither study supplies a feeding angle or a fraction of lift to assign to the neck.

**Model.** The [new trace](src/BillLift.cs) reads the [final posture](src/Plumage.cs), including any correction to the skull. It compares the lowest sampled upper tip during food overlap with the highest tip during the following clear interval. The next overlap closes one observation. The [panel](src/CareReading.cs) reports the rise and its difference from the mean of previous completed rises. Only then does the mean update. The first rise has no prediction error. This session memory cannot move a joint.

Write tip height as pelvis height plus u · r, where u expresses vertical in trunk coordinates and r points from the pelvis to the tip. The height change splits exactly into pelvis displacement, Δu · mean(r) and mean(u) · Δr. This averages the two orders of changing the trunk and neck. The last term includes corrections to the head relative to the trunk. These signed displacements measure no muscle force.

Across [90 synthetic returns](tests/BillLiftChecks.cs) at 25 and 100 Hz, pelvis and rotation together contributed 51.0–58.9% of tip rise. The model’s forward axis changed by about 30° between the two extreme heights. The [median comparison](research.md#four-visits-and-three-pauses) samples other instants. [Export with `-Lift`](tests/Measure-MealWindow.ps1).

### When cooling depends on the next step

In the [second synthetic flight example](#can-work-be-paid-for-too-late), the first interval can reach at most 2.5 J/kg at the middle point. To reach the final speed the second needs at least 1.5 J/kg there. A [backward calculation](src/FlightWork.cs) now retains only energies compatible with the complete path. This is an offline calculation with independent budgets and no energy recovery. The [Pacific parrotlet study](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/) motivates the mechanical comparison. The conversion factors are illustrative.

| Interval | Minimum work in this interval, J/kg | Compatible evaporation, mg/kg |
|---|---:|---:|
| First | 1 | 0–0.5 |
| Second | 2 | 1.5–2 |

Adding 1 and 2 would understate the actual 4 J/kg. Each minimum needs a different middle speed. Likewise, 0.5 followed by 1.5 mg/kg cannot occur together. [Independent enumeration of 34,992 sequences](tests/FlightEnvelopeChecks.cs) · [Export with `-Envelope`](tests/Measure-Oxygen.ps1).

## What survives a change of surface

[Lessner and colleagues](https://pubmed.ncbi.nlm.nih.gov/37253450/) examined papillae and nerves in the beaks of two African greys. That anatomical study supplies no adaptation time. The 40 ms constant in [our sensory model](src/BillAdaptation.cs) remains an assumption.

Previously, redrawing the food reset the whole response. Now we discard the identity of the old piece but retain part of the sensory reference. Over an interval Δt, let q = exp(−Δt / 40 ms). For any hidden contact history between zero and one, the new reference lies between qA and qA + 1 − q for a previous value A. This also covers a release followed by recontact between two positive samples.

After 160 ms of observed overlap, a 10 ms interval containing a change of surface leaves an upper response of about 0.235 in [one example](tests/BillChangeChecks.cs). A full reset allowed 1. Neither value measures pressure. Missing observations and scene changes still interrupt the trace.

### Can work be paid for too late?

[Chin and Lentink](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/) studied force and movement in Pacific parrotlets. The following **synthetic aerobic calculation** has no species calibration. It ignores fuel reserves, anaerobic contributions and recovery of mechanical energy.

Consider level flight at 1 → [1, 3] → 3 m/s. All quantities refer to one kilogram. Each interval has V = 1–2 mL of oxygen, yielding 4V J and V mg of metabolic water. Evaporation E = V + N must be nonnegative and costs 2E J. N is other net water input after accounting for the change in body water. Minimum dry heat loss plus heat storage is 6 J, then 1 J.

| N in the two intervals, mg | Work ceilings, J | Highest reachable middle energy, J | Lowest required middle energy, J |
|---|---|---:|---:|
| [−3, 0] then 1 | 2 then 1 | 2.5 | 3.5 |
| [−2, 1] then 0 | 2 then 3 | 2.5 | 1.5 |

Pooling both intervals allows 5 J in either case. The acceleration requires 4 J. Only the second row has a possible middle speed. [The calculation](src/HeatWaterBalance.cs) maximizes available work within each interval using the same oxygen for heat and water. [The next step](src/FlightWork.cs) carries forward only reachable mechanical energy. [Export with `-Budget`](tests/Measure-Oxygen.ps1) · [Independent grid checks](tests/FlightBudgetChecks.cs).

## One speed at the middle sample

[Chin and Lentink](https://pubmed.ncbi.nlm.nih.gov/28560342/) combined force and motion measurements in four Pacific parrotlets. Their [takeoff model](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/pdf/#page=7) accounts for changes in kinetic and gravitational energy. This comparison supplies no calibration for African grey parrots.

Our [offline model](src/FlightWork.cs) takes speed and height ranges in SI units. A point mass has energy per kilogram E = v²/2 + 9.81h. We sum only positive changes in E, assuming no outside assistance and no reuse of energy lost between samples. We omit aerodynamic costs, moving wings and muscle efficiency. Missing peaks can raise the true requirement. We never convert desktop pixels to watts.

At minimum cost, keep the highest initial energy allowed. At each step keep that level if possible, otherwise move to the nearest end of the new interval. Paying for an earlier rise could save at most the same rise later. For a level path at 1 → [1, 3] → 3 m/s, separate pairs could each claim zero work by using different middle speeds. A shared speed requires at least 4 J/kg. [An exhaustive check](tests/FlightWorkChecks.cs) agreed for 1,296 sequences of four speed ranges.

**Synthetic heat and water budget.** Per kilogram, V = 9–11 mL of oxygen yields 4V J and V mg of metabolic water. Set other net water terms including storage to zero, so evaporation is V mg and removes 2V J. Allocate at least 15 J to dry exchange plus stored heat. The [shared budget](src/HeatWaterBalance.cs) leaves at most 2V − 15 J for work.

| From 1 to 3 m/s | Work floor in J/kg | Compatible evaporation in mg/kg |
|---|---:|---:|
| Descend 0.5 m | 0 | 9–11 |
| Level | 4 | 9.5–11 |
| Climb 0.5 m | 8.905 | No solution |

A zero floor leaves actual expenditure unknown. [Export the six examples with `-Work`](tests/Measure-Oxygen.ps1).

## Adapting to contact

**African grey.** [Lessner and colleagues](https://pubmed.ncbi.nlm.nih.gov/37253450/) described papillae and associated nerves in the beaks of two grey parrots. [These anatomical observations](body-evidence.md) leave the response time open.

**Comparative evidence.** In an isolated preparation from duck embryos, all ten neurons that responded to a step indentation of the bill showed rapid adaptation. [Schneider and colleagues, Fig. 1F–G](https://bpb-us-w2.wpmucdn.com/campuspress.yale.edu/dist/1/443/files/2017/12/Schneider-Anderson-et-al-PNAS-2017-1bnyk78.pdf#page=2). This suggests studying changes in contact separately from sustained contact. The two species and preparations differ.

**Model.** The [two channels](src/BillAdaptation.cs) follow the fixed and flexible parts of the graphics mesh. They do not map directly to the upper and lower mandibles. Each input c equals one while that region intersects any food surface and zero otherwise. A reference A relaxes toward c with a 40 ms time constant chosen for this comparison. The signal R = c − A rises at contact and turns negative on release. Its magnitude fades during a hold. A change of food piece within a region can leave the input unchanged.

The [action tooltip](src/CareReading.cs) shows estimated ranges after an observed change. A dash means no change has yet been seen in that channel. These values have no units of pressure or neural firing rate. The [observation](src/BillSense.cs) stays in the session.

## Sixty seconds in balance

For a reference mass of one kilogram, the [synthetic input](tests/BalancedExposureChecks.cs) supplies 4 W from an oxygen flow of 1 mL/s. Work, dry heat loss and evaporation account for 0.5, 1.5 and 2 W. Drinking and metabolic water supply 0.25 and 1 mg/s. Other losses and evaporation remove 0.25 and 1 mg/s. Both net rates are exactly zero. We chose these binary fractions for arithmetic checks. They carry no species calibration.

The [previous calculation](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/616b5ce1e1571370178ebff1e0c6256c694847a3/jako-juli/jako/src/HeatWaterBalance.cs) subtracted cumulative totals. At 10 Hz each balance drifted by less than 10⁻¹² in its own units, yet the signs indicated simultaneous heat storage and water deficit for 43.7 of 60 seconds. The longest stretch lasted 40.9 seconds. Eight of ten rates produced some false overlap.

The [new calculation](src/HeatWaterBalance.cs) sums signed rates within each interval, multiplies by its duration and carries rounding residuals across intervals. [Run with `-Balanced`](tests/Measure-Oxygen.ps1) to check 1, 4, 10, 20, 25, 30, 50, 60, 100 and 120 Hz. All ten return zero overlap. At 10 Hz, changing the two net rates to +2⁻³⁵ W and −2⁻³⁵ mg/s preserves the full 60 seconds. There is no cutoff for small changes. Input rounding remains possible. This calculation runs offline.

## One piece or several

[Lessner and colleagues](https://pubmed.ncbi.nlm.nih.gov/37253450/) examined papillae and associated nerves in the upper and lower bills of two grey parrots. This anatomical evidence does not tell us how a bird recognises a particular piece of food.

The [model](src/Plumage.cs) divides bill triangles into a fixed group and one affected by [jaw movement](src/GreyMesh.cs). The groups meet along a seam. A piece can intersect both near that seam without being between opposing jaws. The [sensor](src/BillPatch.cs) therefore counts intersections per visible piece. The textured pellet bed has a separate signal. Instances of the same mesh at different positions count separately.

The [short memory](src/BillSense.cs) retains the set of pieces intersecting either group at every sample of the current run. A second reading at the same time replaces the first. Separation, a new fill, missing detail or a gap over 100 ms interrupts the comparison. The [panel](src/CareReading.cs) reports the sample span and remaining count. The model still cannot follow a particular piece from the bowl to the crop.

## Six seconds in two patterns

In the [balance calculation](src/HeatWaterBalance.cs) we follow two changes from the start of a trace. How long do positive stored heat and a drop in body water persist together? We now keep the current continuous duration and the longest so far. The earlier total can hide a break.

| Seven one-second steps | Total overlap | Longest stretch | Heat integral during overlap | Water deficit integral during overlap |
|---|---:|---:|---:|---:|
| `+00-0+-` | 6 s | 4 s | 4 J·s/kg | 4 mg·s/kg |
| `+0-0+0-` | 6 s | 3 s | 4 J·s/kg | 4 mg·s/kg |

In [this arithmetic example](tests/JointRunChecks.cs), +, 0 and − set r to 1, 0 and −1. Per kg each second, 1 mL of oxygen yields 4 J and 1 mg of water. Evaporating 1 mg removes 2 J. Dry heat loss is 2 − r J, drinking supplies 1 − r mg, other water loss is 1 mg. External work and food moisture are zero. Stored heat changes by r J and body water by −r mg.

These round numbers serve only to check the arithmetic. [Williams’s Dune Lark study](https://the-eis.com/elibrary/sites/default/files/downloads/literature/Heat%20production%20and%20evaporative%20water%20loss%20of%20dune%20larks%20from%20the%20Namib%20desert.pdf#page=3) uses different conversion factors. We have no measured threshold for an African grey here.

We interpolate both balances within each constant-rate step. Even an instant at either starting level ends a stretch. Missing inputs can leave the durations unknown. For all 2,187 seven-step patterns the one-second and quarter-second calculations agreed with an independent sign check. [The export option `-Runs`](tests/Measure-Oxygen.ps1) shows the two examples above. This offline calculation cannot trigger a drink or a rest.

## One oxygen volume for both balances

Over one synthetic interval, take oxygen consumption V between 10 and 12 mL/kg. Assume no external work, heat storage, drinking, food moisture, other water loss or change in body water. Only dry heat loss Q varies. We use [Williams’s conversion assumptions for Dune Larks](https://the-eis.com/elibrary/sites/default/files/downloads/literature/Heat%20production%20and%20evaporative%20water%20loss%20of%20dune%20larks%20from%20the%20Namib%20desert.pdf#page=3), including a water yield based on fat oxidation. These coefficients do not describe a measured African grey.

For evaporation E in mg/kg, the two equations are 20.08 V = 2.427 E + Q and E = 0.528 V. If we let each equation choose its own V, the ranges can overlap even when the [joint calculation](src/HeatWaterBalance.cs) has no solution.

| Q in J/kg | Separate ranges overlap at mg/kg | Evaporation at a common V in mg/kg |
|---|---:|---:|
| 186.238 | 6.000–6.336 | No solution |
| 200.8 | 5.280–6.336 | 5.640 |
| 198–202 | 5.280–6.336 | 5.561–5.674 |

In the first row the equations agree only at about 9.91 mL/kg, outside the assumed interval. The [checks](tests/SharedOxygenChecks.cs) use an independent integer grid for 4,000 constructed cases. [Export with `-Shared`](tests/Measure-Oxygen.ps1). Missing bounds stay open. The calculation runs outside the bird and supplies no trigger for thirst.

## One peak per encounter

[Grey parrot anatomy](https://doi.org/10.2460/ajvr.23.03.0059) places sensory papillae beneath the cutting edges of both mandibles. The [reported lengths](body-evidence.md) describe anatomy. They give no conversion from overlapping graphics to pressure or a nerve response.

For each sampled intersection in the home bowl, the [sensor](src/BillSense.cs) retains the largest [vertical distance](src/BillClearance.cs) observed so far in that run. Repeating a frame adds nothing. A correction at the same timestamp replaces the reading. Separation, a different fill or an interruption starts a new comparison on the next overlap. The [care panel](src/CareReading.cs) expresses the peak relative to the outside diameter of the rim.

This reading depends on the pose and the visible food geometry. The crop counter still works independently. A piece held between the jaws can contribute to the distance even if lifting the whole head would be the wrong response. The signal never drives the head.

## Where the bill meets food

[Lessner and colleagues](https://doi.org/10.2460/ajvr.23.03.0059) found papillae along the cutting edges of grey parrot bills. A single landmark covers very little of that region. In the [model](src/BillPatch.cs) we follow 144 rigid and 437 flexible triangles. All three vertices must lie inside the existing [bill boundary](src/HeadContact.cs) at rest. The same triangles then follow the moving jaw, corrected neck and trunk. These counts describe the graphics mesh. They tell us nothing about the number or sensitivity of receptors.

[Two clocks](src/BillSense.cs) now tell us when the point crossed a surface between samples and when the sampled bill itself overlapped food. An observation without overlap followed by one with overlap bounds the start of a run. Repeated positives preserve that interval. A changed fill, a missing observation or a gap over 100 ms prevents us from dating the start across that break.

The [care panel](src/CareReading.cs) shows both observations separately from the transfer into the crop. Only evidence already available at the transfer can accompany it. The sensor has no control over transfer or movement. Neither pressure nor swallowing can be inferred from these surfaces.

## One point on the upper bill

[Lessner and colleagues](https://doi.org/10.2460/ajvr.23.03.0059) described innervated papillae along the cutting edges of both mandibles in grey parrots. Their [anatomical measurements](body-evidence.md) motivate looking at the bill itself. They cannot tell us how a bird would respond.

The [sensor](src/BillSense.cs) follows a single [landmark](src/Plumage.cs) after the neck, trunk and final position corrections. Between successive poses it checks a straight segment against the triangles of the food actually in the home bowl. A surface edge counts once, a slide along the surface contributes no new crossing. The probe ignores steel and any grain drawn in the bill. A change of fill starts a fresh segment. A gap over 100 ms interrupts the record. These are engineering choices.

In this build, hover over the current action in the care panel to see the [latest crossing and sampling interval](src/CareReading.cs). When the cumulative amount delivered to the crop rises, the sensor checks for a crossing already observed in the one second ending at that tick. A later observation cannot fill the gap. This comparison does not imply grasp, swallowing, nutrient absorption or a force measurement. [The motor cycle](src/FeedingPose.cs) and [intake calculation](src/Life.cs) still run independently of this signal.

## The first rise on each toe

[Johansson and Birznieks](https://doi.org/10.1038/nn1177) found that the relative timing of the first impulses in human fingertip afferents carried information about force direction and contact shape. Our example uses simulated relay spikes in a foot. We have no corresponding timing measurements for African greys. The 1 ms clock and 125 ms horizon are model choices.

After 250 ms without rising pulses, toes that fire in the opening pressure sample form a group. For every other toe the [memory](src/ToeSequence.cs) now estimates the probability of a first rising pulse by each millisecond from 1 through 125. We average squared errors over toes and deadlines before updating the histories once. A repeat adds no second event. A complete window with no spike counts. A gap cancels the unfinished event. The [panel](src/CareReading.cs) shows timing and endpoint errors separately. Reconstructed times depend on the input cadence. See the [timing controls](research.md#changing-only-the-delay).

## Two limits on one loss

[Run with `-Coupled`](tests/Measure-HeatWater.ps1). The [calculation](src/HeatWaterBalance.cs) intersects the evaporation ranges allowed by energy and water over the same day. The [490 g mass reference](body-evidence.md) only converts units. The [2.4 J/mg conversion](https://doi.org/10.1242/jeb.229930) comes from work on other parrots. All fluxes below are synthetic.

Assume 2 W on average, zero external work and zero net heat storage. Water gained is 50–55 g, other losses 20–25 g and the body water change −2 to +1 g. The water balance allows 24–37 g of evaporation. With dry heat loss of 1–1.5 W, heat allows 18–36 g. Their overlap is **24–36 g**. Changing only dry loss to 1.5–1.75 W gives 9–18 g from heat. The ranges no longer overlap. This flags a conflict among assumptions. It cannot locate a missing water loss. Blank limits remain unknown. Overlap alone cannot establish that all inputs can occur together.

## Where the water went

In [eight greys](body-evidence.md), the P15 mean was 52 mL drunk per day. The 74.3% moisture of collected droppings is a fraction. Neither number measures evaporation from skin or breath. Water that leaves a tray cannot cool the bird through evaporation from its body.

The [heat calculation](src/HeatWaterBalance.cs) takes an upper limit on metabolic energy and subtracts lower limits on external work, dry heat loss and stored heat change. Dividing by a positive lower limit on heat per mass evaporated gives a ceiling on evaporated mass. A missing limit stays unknown. Contradictory inputs raise an error.

[Run with `-Bounds`](tests/Measure-HeatWater.ps1). We use 490 g as a mass reference and 2.4 J/mg as a conversion used by [Cooper et al. for two other parrots](https://doi.org/10.1242/jeb.229930). Assume a whole bird averaging 2 W over a day, no external work and zero net heat storage. The power is hypothetical. At least 1 W lost through dry heat exchange would cap evaporation at 36 g/day. With only a zero lower limit on dry loss, the ceiling rises to 72. At 20 and 40 g/day the required dry losses are 1.444 and 0.889 W respectively. The same calculation works for both. An independent constraint on dry exchange and metabolic power over that day would help distinguish them. A short resting measurement cannot stand in for the whole day.

[Run with `-Overlap`](tests/Measure-Oxygen.ps1) to isolate timing. In two synthetic eight-second traces, stored heat rises above baseline by 2 J/kg each second for three seconds then falls at the same rate. The water deficit rises by 2 mg/kg each second for two seconds then falls at the same rate. Delaying the deficit by one second preserves both full areas (18 J·s/kg and 8 mg·s/kg) and four seconds of overlap. The heat area during those four seconds rises from 14 to 16 J·s/kg. We integrate only the part between both crossings. These accounting examples have no link to thirst or feeding decisions.

## Two inputs to one toe

[Alex compared attributes of object pairs](https://doi.org/10.1901/jeab.1988.50-553). We borrowed one design principle from [chapter 5](https://ereader.perlego.com/1/book/1812692/11) and held some features fixed while varying another. Here the question is how simulated touch signals combine.

The [fixture](tests/ReleaseChecks.cs) holds two contact points at 0.8 simulation units for one second. In the last 250 ms, the two points deliver 72 pulses with the same timing and weights in both layouts. With activity-dependent recovery, routing both inputs to one toe crosses the relay threshold 18 times. Routing them to different toes leaves both below threshold. With fixed recovery neither layout produces a spike. The same-toe result holds at 10 and 40 samples per second. The panel now reports the two counts separately. No relay in this comparison drives an action. The numbers depend on [chosen thresholds and time constants](src/PlantarAfferents.cs). They cannot establish a parrot’s sensitivity.

## Time above and below baseline

The [offline calculation](src/HeatWaterBalance.cs) measures the area of stored heat above its starting value, the area of water below its starting value and the seconds when both conditions hold. It splits a linear interval at each crossing of zero. Unknown heat leaves water measurable and makes the joint time unknown.

[Run with `-Area`](tests/Measure-Oxygen.ps1). Positive durations below use +3 W/kg of stored heat and −2 mg/(s kg) of water. Negative durations reverse those rates. Both synthetic histories end at zero, peak at +12 J/kg and reach −8 mg/kg. The two conditions overlap for 12 seconds in each.

| Signed durations in seconds | Heat area (J·s/kg) | Water deficit area (mg·s/kg) |
|---|---:|---:|
| +4 −2 +2 −4 | 84 | 56 |
| +4 −1 +1 −1 +1 −4 | 90 | 60 |

The second history stays close to the peak longer. These areas describe the course of the calculation. They have no clinical thresholds. [Budgerigar measurements](body-evidence.md#oxygen-and-evaporation) are kept separate from these chosen rates.

## Recovery after a burst

Can recent arrivals change how quickly a connection recovers? [MacLeod and Horiuchi](https://pubmed.ncbi.nlm.nih.gov/21409439/) measured a reversal in the order of recovery curves in chick auditory tissue. We use that observation to ask a question about a simulated pressure sensor. There is no calibration here for a grey parrot's foot.

In the [alternative calculation](src/PlantarAfferents.cs), every arrival adds one unit of activity to its own terminal **after** transmission. That activity decays over 40 ms and speeds recovery while it lasts. The comparison shares the same events with the fixed model. A quiet terminal gains nothing from a neighbour's activity. The panel shows each model’s mean weight and relay count over the last 250 ms.

## What the final balance hides

The [balance](src/HeatWaterBalance.cs) now retains the highest cumulative heat storage and the lowest cumulative water change relative to the starting point. It records the first time each is reached. The calculation includes the start at zero and assumes constant rates within each interval. Missing heat data leave the heat peak unknown while the water minimum can remain measurable.

We used the [Dune Lark conversion assumptions](body-evidence.md) from [Williams 1999](https://doi.org/10.2307/1370011). The two artificial intervals last 12.5 s each. A uses 10 mL O₂/kg with no drinking. B uses 5 mL O₂/kg and adds 10 mg/kg of drinking water. Each loses 10 mg/kg to evaporation and 150 J/kg through dry heat transfer.

| Order | Highest stored heat | Lowest water change |
|---|---:|---:|
| A then B | +26.53 J/kg at 12.5 s | −4.72 mg/kg at 12.5 s |
| B then A | 0 J/kg at the start | −2.08 mg/kg at 25 s |

Both end at 301.2 J/kg of metabolic energy, −47.34 J/kg of stored heat and −2.08 mg/kg of water change. [Export the boundaries](tests/Measure-Oxygen.ps1) with `-Order`. The timing and rates are synthetic. No thirst or feeding setting changes.

## Energy and water from oxygen

The [accounting code](src/HeatWaterBalance.cs) can now derive energy and metabolic water from the same amount of oxygen. It rejects a second source for either estimate. If the water conversion is missing, the heat calculation still works. If evaporation is missing, both net balances stay open.

[Williams’s study of Dune Larks](https://doi.org/10.2307/1370011) used conversion factors for resting birds, including a water yield based on fat oxidation. In our [synthetic example](body-evidence.md), 10 mL O₂/kg gives 200.8 J/kg and 5.28 mg/kg of water. Dry and evaporative cooling remove 150 and 24.27 J/kg. The model stores **26.53 J/kg** while losing **4.72 mg/kg** of water. With half the oxygen and unchanged losses the balances become −73.87 J/kg and −7.36 mg/kg. These figures do not estimate an African grey’s needs. The [seven cases](tests/Measure-Oxygen.ps1) run outside the bird’s decision system.

## Where the water came from

In one synthetic interval, drinking contributes 3.75 mg/kg, moisture in food 1.25 mg/kg and oxidation 6.675 mg/kg. Against a loss of 70 mg/kg, the balance is −58.325 mg/kg. Setting drinking to zero gives −62.075 mg/kg. Leaving it unmeasured leaves the balance unknown. All three cases store 262.5 J/kg because the energy flows and evaporation are held fixed.

The [night parrot model](https://doi.org/10.1186/s40665-016-0027-y) supplies assumptions about water yield per gram oxidised. The [five examples](body-evidence.md) supply their own rates. There is no African grey calibration here. The calculation accepts either total gain or separate sources and rejects double counting. It leaves drinking, food choice and thirst unchanged.

## Equal warming, different water loss

In two artificial 12.5 s intervals the model stores 262.5 J/kg. In the second, dry heat loss falls by 12 W/kg while evaporation increases by 5 mg/(kg s). At 2.4 J/mg the changes cancel in the heat budget. The body still loses an extra 62.5 mg/kg of water. Remove the dry heat measurement and the water result survives while heat storage becomes unknown. The [calculation and evidence](body-evidence.md) distinguish a constant heat capacity assumed in a crested lark study from the synthetic flows. No African grey temperature is inferred.

**Timing.** [Zeigler and Miller](https://doi.org/10.1037/h0077169) reported a mean minimum latency of 0.6 ms in eight electrically stimulated tactile units in the pigeon trigeminal system. The unit count, stimulation method and sensory site matter. This observation supplies no parameter for a parrot toe. Our [prediction boundary](src/ToeSequence.cs#L53-L82) concerns when a measurement becomes available to the program. The 1 ms grid cannot resolve a 0.6 ms interval.

## How much water carries the heat

[McWhorter and colleagues](https://doi.org/10.1242/jeb.168930) measured resting metabolism and evaporation around the onset of panting in mulga parrots and galahs. The [calculation](body-evidence.md#whole-birds--ganze-vögel--kuş-başına-değerler) uses their conversion of 2.406 J per mg of water and our example interval of 60 seconds. A galah group mean of 2.51 W of evaporative cooling corresponds to about 62.59 mg in that interval. The study-wide mean body mass covers seven birds. The power comparison covers four. We kept whole-bird units and left stored heat and net water change unknown. The [model](src/RestingExchange.cs) can convert powers to mass-specific rates when a matching mass is supplied.

**Sensory timing.** In [Bengalese finch recordings](https://pmc.ncbi.nlm.nih.gov/articles/PMC5003256/), peak auditory responses depended on the interval between syllables. Figure 3 covers six transitions at 27 sites in three birds. The use of ordered events in our [toe predictor](src/ToeSequence.cs) is an analogy across senses. The study gives no tactile timing parameter for African greys. The quiet interval, forecast horizon and memory weights are engineering choices.

## Where the water went

Two birds could lose the same amount of water by evaporation while losing different proportions through the skin. In our [calculation](src/HeatWaterBalance.cs), a measured total can stand alone. A positive total leaves both components unknown. If we have only the skin measurement, that term survives and the total stays unknown. Supplying the total and either component together raises an error. This prevents a second subtraction from the heat and water budgets.

The [comparison table](body-evidence.md) distinguishes a modelled split in budgerigars from corrected compartment measurements in white-winged doves. At the highest air temperature the doves acclimated to heat had higher mean skin loss and lower mean respiratory loss. The [authors](https://doi.org/10.1242/jeb.00757) found no significant group difference in the total at that temperature. The examples supply no African grey constants, feather-specific loss or estimate of Jako’s thirst.

**Touch.** In [pigeon thalamus recordings](https://pubmed.ncbi.nlm.nih.gov/8817267/), 429 of 459 units responded to bodily stimuli. The smallest receptive fields were on the toes. The abstract gives no toe-specific count, and the spatial organisation was weak. We kept [local timing](research.md#two-toes-one-total) as an engineering choice. The number of relay cells and their delays remain assumptions.

## One water flux, two balances

The [offline calculation](src/HeatWaterBalance.cs) tracks energy and water per kilogram of body mass. A rate applies for an explicit interval. Multiplying evaporated water by the latent heat for that interval gives evaporative cooling. We subtract exported work, outward dry heat and evaporation from metabolic energy to obtain stored heat. Dry heat can flow inward. Water change equals all gains, including metabolic water, minus evaporation and other losses. If any input is missing, only totals that depend on it become unknown. A measured zero remains usable.

The two [artificial intervals](body-evidence.md) give +241.5 J/kg stored heat and −15.75 mg/kg water change. Dividing them into 2,000 steps preserved both totals. Changing only the second interval’s coefficient from 2.4 to 2.0 J/mg changed stored heat to +270 J/kg and left the water change intact.

**Comparative evidence.** [Eto and colleagues](https://pmc.ncbi.nlm.nih.gov/articles/PMC5719167/) measured mean resting evaporation of 1.28 ± 0.067 and 2.25 ± 0.086 mg/g/h at 20 and 30 °C in seven budgerigars. The uncertainty is the standard error. [Tucker](https://doi.org/10.1242/jeb.48.1.67) measured evaporation during flight in two other budgerigars. His reported net loss includes other water flows. We do not pool these birds or infer African grey rates. The model cannot infer body temperature from stored heat alone.

## What has been measured in African greys

| Evidence | What it constrains | What remains unknown |
|---|---|---|
| [Olkowicz et al. · S1, S4](https://doi.org/10.1073/pnas.1517131113) | Two *Psittacus erithacus* brains averaged 8.827 g and about 1.566 billion neurons. About 1.148 billion were in the telencephalon and 387 million in the cerebellum. | Counts give an order of magnitude. They cannot specify individual synapses, cell types or learned connections. |
| [Chakraborty et al. · 15–17](https://doi.org/10.1371/journal.pone.0118496) | The grey parrot sample shows a core and surrounding shell in vocal regions including NLC and AAC. | The anatomical boundaries do not give us synaptic weights. [Vocal recordings in budgerigars](https://doi.org/10.1038/s41586-025-08695-8) come from another species. |
| [Nap et al.](https://pubmed.ncbi.nlm.nih.gov/18670914/) | In the ECG study of 45 greys, 31 were under anaesthesia. The median heart rate varied by condition. | An undisturbed waking or sleeping rate for Jako cannot be read from this comparison. |
| [Beekmans et al.](https://doi.org/10.1016/j.applanim.2023.105986) | In ten analysed birds, mean daily foraging time changed from 121 to 234 minutes between the control and a combination of search and handling tasks. | Time spent finding and processing food is distinct from energy consumed. These means do not set a feeding schedule. |

## Comparative evidence and limits

- **Foot structure.** [A comparison across 21 species](https://pubmed.ncbi.nlm.nih.gov/33098345/) describes the joint contribution of the skin and skeleton to grasping. The 24 sampling sites in [Jako’s model](src/PerchContact.cs#L128-L153) come from the geometry of the digits. Receptor density in grey parrot feet remains open.
- **Touch.** [Chicken ankle afferents](https://pubmed.ncbi.nlm.nih.gov/1436491/) include rapidly and slowly adapting responses. [Duck bill terminals](https://doi.org/10.7554/eLife.84179) respond to the changing phases of contact. [Cellular current measurements](https://doi.org/10.1073/pnas.1708793114) distinguish multiple kinetics. Tissue, species and electrical quantity all matter. We used the qualitative distinction and chose our own time constants.
- **Balance.** [Pigeons on a moving support](https://doi.org/10.3389/fnins.2017.00551) compensated differently for rotations and translations. Compare these separately in the future, including the delay between a support update and a change of pose.
- **Flight and heat.** [Cockatiel flight power](https://pubmed.ncbi.nlm.nih.gov/20675549/) varied nonlinearly with speed. [Two Australian parrot species](https://pubmed.ncbi.nlm.nih.gov/29440360/) illustrate the coupling between evaporative cooling, water loss and heat. Pixels per second cannot be converted into watts without a physical scale and an appropriate model.
- **Sleep.** [Budgerigar sleep recordings](https://doi.org/10.1371/journal.pbio.3000929) distinguish several brain states. A closed eyelid or a long pause alone cannot establish one of these states.

## What runs in the source

![The load stays constant as the rising channel falls silent. The falling channel responds during release.](plantar.svg)

The top line is a synthetic normalized load on three pads of one digit. The numbers are pulses emitted by three relay cells in each 250 ms column. These values come from the [C# fixture](tests/PlantarAfferentFixture.cs). There is no live recording in this figure.

1. For each of 24 sites, [digit geometry](src/BirdMotion.cs#L160-L185) gives a load between zero and one. Where the toe hangs over an edge, only the part above wood counts. A missing measurement breaks the signal. A measured zero explicitly unloads the pad.
2. A simulated tissue deformation follows that input. A slower reference follows the deformation. The signed difference separates loading from unloading. The sustained channel sees the deformation itself.
3. [120 sensory cells](src/PlantarAfferents.cs) integrate their inputs and fire at a threshold. A pulse travels through a delay and a decaying synapse. Three pads feed each of the 40 relay cells, separately for each digit and channel.
4. The tooltip for foot contact shows relay counts for the last complete 250 ms of measurements, separately for both feet. A repeated display read adds no time. A gap longer than 125 ms requires a fresh window.

**Assumptions.** The time step is 1 ms. Tissue and reference relaxation times are 12 and 60 ms. Membrane relaxation is 10 ms, followed after a spike by four refractory ticks. Transmission takes 3 ms and synaptic conductance decays with a 12 ms time constant. Gains are 24, 6 and 2.25 for sustained load and 12 for either polarity of change. Each number is a simulation choice. The cells have no direct output to action selection, learning, feeding, sleep or reproduction.

**What would change our confidence?** We need independent measurements of pad deformation and neural activity at known loads and sampling rates. First check whether the same parameters predict an unseen load profile. We still need measurements on the same animal over the same interval. The offline calculation remains separate from [existing physiological state](src/VitalState.cs). A complete cellular map, a grey-specific connectome and individual memories cannot be recovered from these studies.
