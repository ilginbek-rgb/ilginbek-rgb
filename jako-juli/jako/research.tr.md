# Jako’ya ne ulaşıyor?

[English](research.md) · [Deutsch](research.de.md) · **Türkçe**

[← Jako & Juli](../README.tr.md) · [Jako](README.tr.md) · [Jako nasıl öğreniyor?](research.tr.md) · [Günlük](diary.tr.md) · [Juli](../juli/README.tr.md) · [GitHub #1](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1)

Su kabının yanında kırmızı bir nesne olduğunu düşün. Jako bir ses duyuyor. Bir süre sonra kap kaldırılıyor, nesne kalıyor. İlk karşılaşmadan geriye ne kalmış olabilir? Bu bir düşünce deneyi. Böyle bir sahneyi gözlemlediğimizi söylemiyoruz.

| Soru | Program neyi ölçebilir? | Kod |
|---|---|---|
| Yuva görüşe girdi mi? | Görünen piksellerle konulabilecek bir yüzey ayrı ölçülüyor. Tek bir renk lekesi tanımayı göstermeye yetmiyor. | [Görüş alanı](src/SpatialRetina.cs) · [Yuva](src/NestObservation.cs) |
| Tanıdık bir şekli yeniden seçebilir mi? | Bir görsel örüntü ve son karşılaşma zamanı tutuluyor. Tek karşılaşma aşinalık için yeterli sayılmıyor. | [Şekil belleği](src/FormMemory.cs) · [Örtülme testleri](tests/CoverMemoryChecks.cs) |
| Bir sözcük bağlamı öngördü mü? | Zaman aralığı, sesi uygun görsel kanıtla eşliyor. Birden çok kare aynı olaya ait olabilir. Yem ve su gibi bağlamlar modelde önceden tanımlı. | [Sözcük izleri](src/LanguageMemory.cs) · [Zamanlama](src/ReceptiveMemory.cs) · [Testler](tests/ReceptiveChecks.cs) |
| Dal ayağında nasıl hissediliyor? | Her ayakta yükle orantılanan on iki basınç ölçümü var. Arka arkaya gelen iki örüntü başta aynı hissedilen geçişleri ayırt etmeye yarayabiliyor. | [Kavrama](src/GripMemory.cs) · [Sıralama](src/GripSequence.cs) |
| Kondu mu? | Hedef seçimi, desteği bırakma ve doğrulanmış iniş ayrı zamanlarda kaydediliyor. | [Uçuş](src/FlightMotor.cs) · [Konma](src/NestObservation.cs) |

## Bir test bize ne söyleyebilir?

[Yapay temas örneklerinde](tests/vent-contact/) iki sayısal gövde baştan hizalandı. [Denetimler](tests/VentContactChecks.cs) sayesinde programların zaman ölçümlerini karşılaştırabiliyoruz. Olağan bir oturumda kuşların birbirine yaklaşıp yaklaşmayacağı hâlâ açık bir soru.

Üreme durumu [sayısal bir model](src/ReproductiveState.cs). Birbirine yaklaşma, yuvayı ziyaret, yumurta, döllenme ve yumurtadan çıkma için ayrı ayrı kanıt gerekiyor. Şu ana kadar doğrulanmış bir yavru yok.

## Varsayımlar nerede?

[Karar sistemindeki](src/Brain.cs) olası eylemleri, ağırlıkları ve eşikleri insanlar tasarladı. Öğrenilen ilişkiler sonucu değiştirebiliyor. Biyolojik beyinle eşdeğerlik veya bilinç gösterilmiş değil. Diğer uygulamanın ayrıntılarını [Juli’nin araştırma notlarında](../juli/research.tr.md) okuyabilirsin.
