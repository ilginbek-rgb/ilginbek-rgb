# From tissue to neural signals

**English** · [Deutsch](biology.de.md) · [Türkçe](biology.tr.md)

[← Jako](README.md) · [Field notes](diary.md) · [Numerical checks](research.md#a-load-and-its-change) · [Jupyter](plantar.ipynb) · [GitHub #1](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1)

**What can Jako’s foot tell him about a branch?** A digit can still be carrying weight after its load has stopped increasing. We now calculate both signals from the contact geometry, plus a third for unloading. They end at a read-only display. This is the first small circuit in a larger effort to connect tissue mechanics, sensory cells and physiology.

[Shared measurements](body-evidence.md) · [Threshold comparison](research.md#three-thresholds)

Each pad supplies three sustained responses alongside rising and falling signals. The original three channels remain visible in the figure and notebook. One millisecond steps cannot resolve a 500 Hz vibration reliably. At that sampling rate, a sine wave sampled on its zero crossings can disappear. The model has no vibration measurement between frames.

## What has been measured in African greys

| Evidence | What it constrains | What remains unknown |
|---|---|---|
| [Olkowicz et al. · S1, S4](https://doi.org/10.1073/pnas.1517131113) | Two *Psittacus erithacus* brains averaged 8.827 g and about 1.566 billion neurons. About 1.148 billion were in the telencephalon and 387 million in the cerebellum. | Counts give an order of magnitude. They cannot specify individual synapses, cell types or learned connections. |
| [Chakraborty et al. · 15–17](https://doi.org/10.1371/journal.pone.0118496) | The grey parrot sample shows a core and surrounding shell in vocal regions including NLC and AAC. | The anatomical boundaries do not give us synaptic weights. [Vocal recordings in budgerigars](https://doi.org/10.1038/s41586-025-08695-8) come from another species. |
| [Nap et al.](https://pubmed.ncbi.nlm.nih.gov/18670914/) | In the ECG study of 45 greys, 31 were under anaesthesia. The median heart rate varied by condition. | An undisturbed waking or sleeping rate for Jako cannot be read from this comparison. |
| [Beekmans et al.](https://doi.org/10.1016/j.applanim.2023.105986) | In ten analysed birds, mean daily foraging time changed from 121 to 234 minutes between the control and a combination of search and handling tasks. | Time spent finding and processing food is distinct from energy consumed. These means do not set a feeding schedule. |

## Comparative evidence and limits

- **Foot structure.** [A comparison across 21 species](https://pubmed.ncbi.nlm.nih.gov/33098345/) describes the joint contribution of the skin and skeleton to grasping. The 24 sampling sites in [Jako’s model](src/PerchContact.cs#L118-L139) come from the geometry of the digits. Receptor density in grey parrot feet remains open.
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

**What would change our confidence?** We need independent measurements of pad deformation and neural activity at known loads and sampling rates. First check whether the same parameters predict an unseen load profile. Next, model energy, heat and water together and check conservation before linking any new signals to [existing physiological state](src/VitalState.cs). A complete cellular map, a grey-specific connectome and individual memories cannot be recovered from these studies.
