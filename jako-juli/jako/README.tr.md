# Jako

[English](README.md) · [Deutsch](README.de.md) · **Türkçe**

[← Jako & Juli](../README.tr.md) · [Jako](README.tr.md) · [Jako nasıl öğreniyor?](research.tr.md) · [Günlük](diary.tr.md) · [Juli](../juli/README.tr.md) · [GitHub #1](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1)

**Bir ağaç kovuğunun girişinde bir dal var. Jako’nun o dalı gördüğünü nasıl anlarız?**

Jako, C# ve WPF ile geliştirilen erkek bir Afrika grisi simülasyonu. Juli ayrı bir programda çalışıyor. Küçük bir [gözlem modülü](src/NestObservation.cs), yuvanın Jako’nun görüşüne girdiği anla orayı hedef seçtiği anı ayrı tutuyor. Birlikte izlediğimiz soruda bu ayrım önemli. [Ya bir gün yavruları olursa?](../juli/what-if.tr.md)

[Günlüğü oku](diary.tr.md) · [Kaynak kodu incele](src/) · [Testlere bak](tests/) · [Katkıda bulun](../CONTRIBUTING.md)

[Dokudan sinir sinyaline](biology.tr.md) · [Jupyter](plantar.ipynb)

## Windows’ta derleme

64 bit Windows 10 veya 11, .NET Framework 4.8, WPF, Windows ML, Windows PowerShell 5.1 veya PowerShell 7, Git ve `curl.exe` gerekiyor. Arayüz ve test çıktıları Türkçe. Ayrı bir geliştirme ortamı kurmadan başlayabilirsin. PowerShell’i yeni bir klasörde aç.

```powershell
git clone --filter=blob:none --sparse https://github.com/ilginbek-rgb/ilginbek-rgb.git
Set-Location ilginbek-rgb
git sparse-checkout set jako-juli/jako
Set-Location jako-juli/jako
.\Get-Models.ps1
.\build.ps1 -Test
```

[Get-Models.ps1](Get-Models.ps1) altı paketi yayımlayan kuruluşlardan indiriyor. SHA-256 değerlerini ve kurulan [25 dosyayı](models.json) denetliyor. Paketleri saklamak için ilk çalıştırmada `.\Get-Models.ps1 -Cache C:\JakoCache` kullan. Sonraki kurulumlarda aynı komuta `-Offline` ekleyebilirsin. Dağıtımdan önce [üçüncü taraf lisanslarına](THIRD_PARTY.md) bak.

Test derlemesi `Tunek.exe` oluşturur ve ayrı bir denetim programı çalıştırır. Aynı dizinde yeniden derlemeden önce açık kopyayı kapat. Sadece derlemek için `.\build.ps1` yeterli.

## Oturumu başlatma

İlk kamera ayarı USB kimliği `1BCF:28C4` olan tek bir IW 3000 arar. Başka bir kamerada örnek adı Windows’ta görünen tam cihaz adıyla değiştir. Ad bulunamazsa veya aynı adlı iki kamera varsa açılış durur. Tercih bu PowerShell penceresi için geçerlidir.

```powershell
$env:JAKO_CAMERA_NAME = 'Integrated Camera'
.\Tunek.exe
```

- **İzinler.** Jako her açılışta kamera ve mikrofon için izin ister. İkisinin de çalışması gerekir. Açılışta kamera adını kontrol et. “Bu oturum için izin ver” seçimi o oturum için geçerlidir. “Kapat” uygulamadan çıkar.
- **Paylaşım.** İlk kutu masaüstü algısını ve yerel 3B paylaşımı açar. Başlangıçta işaretlidir. Paylaşmak istemiyorsan işaretini kaldır. Yüz, ses ve ziyaretçi belleği ayrı tercihlerdir. Yalnızca ilgili kişilerin onayıyla kullan.
- **Bakım.** Windows bildirim alanındaki papağan simgesinden yem ve suyu sen yenilersin. Sonraki açılışta geçen süre hesaba katılır. Uzun süre aç veya susuz kalırsa simülasyondaki kuş ölebilir.
- **Mahremiyet.** Kayıtlar, öğrenilen sözcükler, isteğe bağlı korumalı yüz ve ses özellikleri ile ortak ortam dosyaları `%LOCALAPPDATA%\Tunek` altında tutulur. Bu klasörü paylaşma. Aynı Windows hesabındaki kopyalar aynı belleği kullanır. Yeni bir birey için ayrı Windows hesabı kullan.
- **Kayıt uyumluluğu.** Güncellemeden önce özel kaydını yedekle. Bu sürüm eski ses izlerini okuyabilir. Bir kuş için altıdan fazla çağrı örüntüsü veya on ikiden fazla ortam sesi örüntüsü biriktiğinde önceki sürümler kaydı açamayabilir. [Ses belleğinde ne değişti?](research.tr.md#ses-kimden-geldi)
- **Renk ve süre.** Eski kayıtlardaki toplamlar korunuyor. Jako’nun [benzer sürelerde renkleri karşılaştırması](research.tr.md#renk-mi-süre-mi) için yeni gözlemler gerekiyor. Önceki sürümle tekrar kaydedersen yeni süre ayrıntıları silinir.

## İsteğe bağlı öğrenme modülü

Temel sürüm C# ile çalışır. [Python modülü](Mamba/ogrenme.py) sayısal girdilerden ipuçları arasındaki ilişkileri öğrenir. Kullanmak istersen 64 bit Python 3 ile Python başlatıcısını kurup aynı proje klasöründe şu komutları çalıştır.

```powershell
py -3 -m venv .venv
.\.venv\Scripts\python.exe -m pip install numpy
.\build.ps1 -LearningTest
```

Modülü o oturumda kapalı tutmak için uygulamayı açmadan önce `$env:JAKO_PYTHON = '0'` yaz.

## Yeniden kullanım

Bu klasördeki özgün Jako kodu [MIT lisansıyla](LICENSE) açık. Kopyalarında telif ve izin metnini koru. [Üçüncü taraf dosyaların](THIRD_PARTY.md) ayrı koşulları var. Lisans bu klasörle sınırlı. Profil, filmler ve diğer projeler ayrı tutuluyor.
