# Where the pictures, the body and the libraries come from

| File | Origin | Licence |
| :-- | :-- | :-- |
| `assets/models/african-grey.glb`, `assets/textures/plumage-normal.jpg` | [Mint, "African Grey Parrot"](https://mint.gg/free-3d-models/african-grey-parrot). Checked on 28 December 2026: the page states CC0 1.0 and the same file size, 2,236,612 bytes | CC0 1.0 |
| `assets/models/african-grey-baked.bin` | Computed from the same mesh by the Jako project | MIT, with the project |
| `assets/textures/bark.jpg` | [Poly Haven, "Bark Brown 02"](https://polyhaven.com/a/bark_brown_02) by Rob Tuytel | CC0 |
| `assets/textures/bowl-steel.jpg`, `steel.jpg` | Made by the Jako project's script; the reflected light is [Poly Haven, "Studio Small 03"](https://polyhaven.com/a/studio_small_03) | CC0 source |
| `assets/textures/plumage.jpg` | Mint's own texture with feather detail worked in by the Jako project. The feather samples were generated with an AI image tool | MIT, with the project |
| `assets/textures/flight-feathers.jpg`, `foot-skin.jpg` | Made by the Jako project's scripts | MIT, with the project |
| `assets/textures/pellets.jpg`, `water.jpg`, `droppings.png` | Generated with an AI image tool. They look like photographs and are not | MIT, with the project |

No photograph, video or sound of a real bird is in this repository.

The program is built with [Electron](https://www.electronjs.org) (MIT), [Three.js](https://threejs.org) (MIT), [esbuild](https://esbuild.github.io) (MIT), [TypeScript](https://www.typescriptlang.org) (Apache 2.0) and [Vitest](https://vitest.dev) (MIT). They are not copied here; `npm ci` fetches them.
