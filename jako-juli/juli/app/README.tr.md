# Juli'nin kaynak kodu

[English](README.md) · [Deutsch](README.de.md) · **Türkçe**

[← Juli](../README.tr.md)

Alın, değiştirin, kendi kuşunuzu yapın. Lisansı [MIT](LICENSE). Bedenin ve görsellerin nereden geldiği [THIRD_PARTY.md](THIRD_PARTY.md) dosyasında (İngilizce).

**Sizin kuşunuz Juli olmayacak.** Aynı anatomiyle, kendi tohumuyla ve hiçbir anısı olmadan yumurtadan çıkacak. Juli'nin belleği evinde kalıyor, çünkü onu odasındaki insanlardan öğrendi.

## Çalıştırmak

Windows 11 ve Node.js 22.12 ya da üstü gerekiyor. Windows'a geçtiğimizden beri macOS ve Linux'ta çalıştırmadım.

```powershell
npm ci
```

```powershell
npm start
```

İlk `npm start` Electron'u indirir. Program ondan sonra internete hiç çıkmaz. npm kurulum betikleri için uyarı verirse aldırmayın. Menüler şimdilik Türkçe.

**Kamera ve mikrofon kapalıdır,** siz tepsi menüsünden açana kadar. Algıladıkları hiçbir şey kaydedilmez. Kuşun öğrendikleri kendi bilgisayarınızda, `%APPDATA%\Papagan` klasöründe durur.

## İçine bakmak

| Klasör | İçinde ne var |
| :-- | :-- |
| `src/core/neuro` | Sinir hücreleri. `net.ts` motorun kendisi, öteki dosyaların her biri bir devre |
| `src/core/bio` | Sindirim, su, enerji, uyku, tüyler, yumurtalar |
| `src/core/world` | Dal, kap, yerçekimi, çarpışma, gözlerin görebildiği şeyler |
| `src/core/behaviour` | Beyni, bedeni ve dünyayı birleştirir. Hâlâ elle yazılmış olanın çoğu burada |
| `src/renderer` | Ekranda gördüğünüz beden |
| `src/main` | Pencereler, kayıt, Jako ile ortak dosyalar |
| `docs/VARSAYIMLAR.md` | Her sayı, kaynağıyla ya da "varsayım" notuyla |

Çekirdek kendi başına saat ya da rastgele sayı kullanmaz. Aynı tohumdan hep aynı kuş çıkar. Bir değişikliğin işe yarayıp yaramadığını ancak böyle anlayabiliyoruz.

## Denetlemek

```powershell
npm run typecheck
```

```powershell
npm test
```

Bütün testler uzun sürüyor. Tek bir devre için dosyanın adını verin: `npx vitest run tests/unit/gaze.test.ts`. Birkaç sınama Juli'nin özel kaydını istiyor ve burada kendini atlıyor. Bazı süre sınamaları meşgul bilgisayarda kalabiliyor.

Pencere açmadan bir hafta yaşatmak için:

```powershell
npm run sim -- --days 7
```

## Bir şey değiştirirseniz

Tek ricamız var: kuşun ne yapacağını yazmayın. Ona bir hücre, bir kas ya da bir duyu verin ve ne çıktığına bakın. Sonra [bize anlatın](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1), en çok da ters gittiyse.
