# Attribution · Quellen · Kaynaklar

**EN** · The [MIT license](LICENSE) covers the original source, documentation and original project assets in this Jako folder. Preserve the following terms and credits for external material. The model installer retrieves dependencies separately.

**DE** · Die [MIT-Lizenz](LICENSE) gilt hier für den eigenen Quellcode, die Dokumentation und eigene Projektdateien von Jako. Für das folgende Material gelten die jeweiligen Bedingungen und Urheberangaben. Das Installationsskript lädt die Modelle separat.

**TR** · [MIT lisansı](LICENSE) bu klasördeki özgün Jako kodunu, belgelerini ve özgün proje varlıklarını kapsar. Aşağıdaki haricî malzemelerin lisanslarını ve kaynak bilgilerini koru. Kurulum betiği modelleri ayrıca indirir.

## Included · Enthalten · Pakette

| Files | Origin and terms |
|---|---|
| `assets/aviary/jako.glb` and derived geometry | [Mint · African Grey Parrot](https://mint.gg/free-3d-models/african-grey-parrot) · [CC0](https://creativecommons.org/publicdomain/zero/1.0/) |
| Bark texture and studio reflections | [Poly Haven · Bark Brown 02](https://polyhaven.com/a/bark_brown_02) and [Studio Small 03](https://polyhaven.com/a/studio_small_03) · [CC0](https://polyhaven.com/license) |
| `tests/astronot-yuz.png` | [NASA astronaut photograph via scikit-image](https://scikit-image.org/docs/stable/api/skimage.data.html#skimage.data.astronaut) · public domain, cropped for detection |
| `tests/konusma/fincan*.jpg` | [Rachel Michetti · Pikolo Espresso Bar via scikit-image](https://scikit-image.org/docs/stable/api/skimage.data.html#skimage.data.coffee) · CC0, resized and cropped |
| Four WAVs and four derived `.legacy-features.bin` files | [Google FLEURS](https://huggingface.co/datasets/google/fleurs) · Conneau et al., Turkish development split · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) · 3.4 s excerpts, resampled, mono, levels adjusted and features extracted. [IDs and time offsets](tests/konusma/KAYNAKLAR.md) |

## Installed separately · Separat installiert · Ayrı kurulur

[Versioned URLs and archive checksums](Get-Models.ps1) · [Installed file checksums](models.json)

| Component | Origin | License |
|---|---|---|
| NanoDet | [OpenCV](https://huggingface.co/opencv/object_detection_nanodet) | [Apache 2.0](assets/LICENSE-NanoDet.txt) |
| MobileNetV2 | [ONNX Model Zoo](https://huggingface.co/onnxmodelzoo/mobilenetv2-12) | [Apache 2.0](assets/LICENSE-MobileNet.txt) |
| SFace | [OpenCV](https://huggingface.co/opencv/face_recognition_sface) | [Apache 2.0](assets/LICENSE-SFace.txt) |
| Vosk 0.3.45, Turkish speech and speaker models | [Alpha Cephei](https://alphacephei.com/vosk/models) · [Windows wheel](https://pypi.org/project/vosk/0.3.45/) | [Apache 2.0](assets/konusma/VOSK-LICENSE) · [package details](assets/konusma/KAYNAKLAR.md) |
| Windows runtime libraries in the Vosk wheel | GCC and winpthreads | [GCC](assets/konusma/GCC-LICENSE) · [Runtime exception](assets/konusma/GCC-EXCEPTION) · [winpthreads](assets/konusma/WINPTHREAD-LICENSE) |

The optional Python learner uses [NumPy](https://numpy.org/doc/stable/license.html). The optional asset preparation tools use [Pillow](https://pillow.readthedocs.io/en/stable/about.html#license) and NumPy. [FFmpeg](https://ffmpeg.org/legal.html) is an external tool for optional preview encoding.
