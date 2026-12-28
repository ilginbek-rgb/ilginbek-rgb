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
