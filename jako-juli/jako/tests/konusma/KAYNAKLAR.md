# Doğrulamada kullanılan örnekler

Dört WAV dosyası Google FLEURS Türkçe geliştirme bölümündeki insan seslerinden alınmıştır. Dosya adları özgün kayıt kimlikleridir. Örnekler 16 kHz tek kanala getirilmiş, 3,4 saniyeye kırpılmış ve ses düzeyleri ayarlanmıştır. Kaynak örneklere ve bu uyarlamalara CC BY 4.0 uygulanır. [Google FLEURS veri kümesi](https://huggingface.co/datasets/google/fleurs) · [FLEURS, Conneau ve diğerleri](https://arxiv.org/abs/2205.12446) · [Özgün Türkçe kayıt dizini](https://huggingface.co/datasets/google/fleurs/tree/main/data/tr_tr) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)

| Kayıt kimliği | Kesitin başı (16 kHz örnek numarası) |
|---|---:|
| 14695532108843169021 | 31040 |
| 380873332198206097 | 9600 |
| 11680815142281915887 | 2560 |
| 12851978157302391969 | 0 |

Her WAV kaydının yanındaki `.legacy-features.bin` dosyası, aynı kaydın 0,40 ile 2,00 saniyeleri arasındaki 80 akustik özellik ölçümünü içerir. Bunlar 11 Aralık 2026 saat 17.22 çalışma kopyasındaki kodlayıcıyla üretilmiştir. Yeni işitme kodunun daha önce kaydedilmiş ses izlerini hâlâ tanıyabildiğini aynı dört örnekle denetlemek için kullanılır. Kaynak WAV dosyalarının CC BY 4.0 lisansı bu türevlere de uygulanır.

Fincan fotoğrafı ve yakın kadrajı Rachel Michetti’nin Pikolo Espresso Bar’da çektiği, scikit-image ile dağıtılan CC0 görüntünün küçültülmüş ve kırpılmış kopyalarıdır. [Fotoğraf ve kaynak bilgisi](https://scikit-image.org/docs/stable/api/skimage.data.html#skimage.data.coffee)

Bu dosyalar yalnızca ayrı doğrulama programı tarafından okunur. Kullanıcının Jako’sunun hafızası gündelik karşılaşmalarla oluşur.
