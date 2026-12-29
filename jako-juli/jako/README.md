# Jako

**English** · [Deutsch](README.de.md) · [Türkçe](README.tr.md)

[← Jako & Juli](../README.md) · [Jako](README.md) · [Inside Jako](research.md) · [Field notes](diary.md) · [Juli](../juli/README.md) · [GitHub #1](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1)

**There’s a branch at the mouth of a hollow. How would we know if Jako has actually seen it?**

Jako is a male African grey simulated in C# and WPF. Juli runs in a separate program. A small [observer](src/NestObservation.cs) lets us distinguish the nest entering Jako’s visual field from his choosing it as a destination. That distinction matters for the question we’re following together. [What if one day they have a chick?](../juli/what-if.md)

[Read the field notes](diary.md) · [Explore the code](src/) · [Inspect the checks](tests/) · [Contribute](../CONTRIBUTING.md)

[From tissue to neural signals](biology.md) · [Jupyter](plantar.ipynb)

## Build on Windows

Use 64-bit Windows 10 or 11 with .NET Framework 4.8, WPF, Windows ML, Windows PowerShell 5.1 or PowerShell 7, Git and `curl.exe`. The app and its test output are in Turkish. No separate IDE is required. Run the following in a fresh directory.

```powershell
git clone --filter=blob:none --sparse https://github.com/ilginbek-rgb/ilginbek-rgb.git
Set-Location ilginbek-rgb
git sparse-checkout set jako-juli/jako
Set-Location jako-juli/jako
.\Get-Models.ps1
.\build.ps1 -Test
```

[Get-Models.ps1](Get-Models.ps1) downloads six packages from their publishers, checks SHA-256 and verifies [25 installed files](models.json). For repeat builds, use `.\Get-Models.ps1 -Cache C:\JakoCache` once and add `-Offline` on subsequent runs. Review [third-party notices](THIRD_PARTY.md) before redistribution.

The test build creates `Tunek.exe` and runs a separate test program. Close a running copy before rebuilding in the same folder. A plain `.\build.ps1` just compiles.

## Start a session

The original camera profile checks for a single IW 3000 with USB ID `1BCF:28C4`. For another camera, replace the example name with the exact name Windows shows. A missing or ambiguous match stops startup. This choice lasts for the current shell.

```powershell
$env:JAKO_CAMERA_NAME = 'Integrated Camera'
.\Tunek.exe
```

- **Consent.** The app asks at each launch. Camera and microphone are both required. Check the displayed camera name. “Bu oturum için izin ver” grants permission for this session. “Kapat” closes the app.
- **Sharing.** The first checkbox enables desktop perception and local 3D exchange. It starts checked. Uncheck it to keep desktop sharing off. Face, voice and visitor memory are separate options. Only enable them with consent from the people involved.
- **Care.** Open the parrot icon in the Windows notification area. Food and water are replenished manually. Time away counts when the save is reopened. Prolonged deprivation can end the simulated bird’s life.
- **Privacy.** Saves, learned words, optional protected face and voice features and local habitat files live under `%LOCALAPPDATA%\Tunek`. Keep that directory private. Checkouts under the same Windows account share the save. Use a separate Windows account for a new individual.
- **Save compatibility.** Back up your private save before updating. This version reads older call memories. Once a save has more than six distinct call patterns for one bird or twelve ambient patterns, earlier builds can reject it. [How sound memory changed](research.md#who-made-that-sound)
- **Colour and time.** Older saves retain their totals. Jako needs new observations to [compare colours at similar delays](research.md#colour-or-time). Saving again with the previous build drops the new timing detail.

## Optional learning worker

The default build works in C#. The [Python worker](Mamba/ogrenme.py) learns cue associations from numeric inputs. For this optional path, install 64-bit Python 3 with the Python launcher, then run these commands in the same project folder.

```powershell
py -3 -m venv .venv
.\.venv\Scripts\python.exe -m pip install numpy
.\build.ps1 -LearningTest
```

To disable the worker for a session, set `$env:JAKO_PYTHON = '0'` before launching.

## Reuse

The original Jako code here is available under the [MIT License](LICENSE). Keep the copyright and permission notice in copies. [Third-party files](THIRD_PARTY.md) carry their own terms. This grant covers Jako in this folder only. The profile, films and other projects remain separate.
