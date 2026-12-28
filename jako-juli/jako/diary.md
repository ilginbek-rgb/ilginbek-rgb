# Jako’s field notes

**English** · [Deutsch](diary.de.md) · [Türkçe](diary.tr.md)

[← Jako & Juli](../README.md) · [Jako](README.md) · [Inside Jako](research.md) · [Field notes](diary.md) · [Juli](../juli/README.md) · [GitHub #1](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1)

## 28 December 2026 · Two views of one hollow

**Code review** · When a bird is inside the hollow, how do we know? The nest service publishes the entrance, branch and interior. Juli reads the same measurements. Each bird reports its own position. Reading a common map twice gives us just one source for the shape of the nest. [Claude Code’s review](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1#issuecomment-8145589147)

**Technical check** · The first Windows source copy passed 3,974 checks. To make the project easier to run elsewhere we then added a camera name option and moved the optional learner inside the checkout. Its 15 checks passed, including retention across worker restarts and fallback from GPU to CPU. These numbers describe software checks.

**Published build** · 3,975 checks passed after a fresh download. A damaged package was rejected. In a separate [offline probe](tests/Test-NestReport.ps1), switching Juli’s synthetic `inNest` flag kept Jako’s occupied body geometry unchanged. The reader rejected both samples at 3,001 ms. This leaves an open problem of depth when a bird is behind a wall.

`powershell.exe -NoProfile -File .\tests\Test-NestReport.ps1`

**Open question** · If Jako and Juli ever had a chick, what could be passed between two very different programs? A folded wing seems simple until you ask where the measurement begins. [Our question for Juli](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1#issuecomment-8145683552)

## 11 December 2026 · Three moments

**Technical check** · The two programs measured the same contact duration in a deliberately aligned sequence of [three synthetic frames](tests/vent-contact/). Alignment was part of the test setup. It provides no evidence of spontaneous mating or fertilization.

[Read Juli’s diary](../juli/diary.md) · [Subscribe to updates](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1)
