# Juli's source code

**English** · [Deutsch](README.de.md) · [Türkçe](README.tr.md)

[← Juli](../README.md)

Take it, change it, build your own bird. The licence is [MIT](LICENSE); where the body and the pictures come from is in [THIRD_PARTY.md](THIRD_PARTY.md).

**Your bird won't be Juli.** It hatches with the same anatomy, its own seed and no memories. Juli's memory stays at home, because she learned it from the people in her room.

## Start it

You need Windows 11 and Node.js 22.12 or newer. I have not run it on macOS or Linux since the move to Windows.

```powershell
npm ci
```

```powershell
npm start
```

The first `npm start` downloads Electron. After that the program never goes online. If npm warns about install scripts, you can ignore it. The menus are in Turkish for now.

**Camera and microphone are off** until you switch them on in the tray menu. Nothing they pick up is recorded. What the bird learns is kept in `%APPDATA%\Papagan` on your own computer.

## Look inside

| Folder | What's in it |
| :-- | :-- |
| `src/core/neuro` | The nerve cells. `net.ts` is the engine, every other file is one circuit |
| `src/core/bio` | Digestion, water, energy, sleep, feathers, eggs |
| `src/core/world` | Branch, bowl, gravity, collisions, what the eyes can see |
| `src/core/behaviour` | Joins brain, body and world. Most of what is still hand-written is here |
| `src/renderer` | The body you see |
| `src/main` | Windows, saving, the shared files with Jako |
| `docs/VARSAYIMLAR.md` | Every number, with its source or the word "assumption" (Turkish) |

The core uses no clock and no random number of its own. The same seed gives the same bird, which is how we can tell whether a change did anything.

## Check it

```powershell
npm run typecheck
```

```powershell
npm test
```

The full suite takes a long while. For one circuit, name the file: `npx vitest run tests/unit/gaze.test.ts`. A few checks need Juli's private save and skip themselves here. Some timing checks fail on a busy computer.

Live a week without opening a window:

```powershell
npm run sim -- --days 7
```

## If you change something

One request: don't write what the bird should do. Give it a cell, a muscle or a sense and see what comes of it. Then tell us [in the thread](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1), above all if it went wrong.
