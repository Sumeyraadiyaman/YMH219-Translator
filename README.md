# YMH219 - Translator

Nesne Tabanlı Programlama (YMH219) dersi kapsamında geliştirilmiş **çok dilli çeviri** uygulamasıdır. Kullanıcı kaynak ve hedef dili seçip bir metin yazar; uygulama bir çeviri web servisine (API) **asenkron** istek gönderir, servisten dönen **JSON** cevabını çözer ve çeviriyi gösterir. İstek sürerken arayüz donmaz.

## Kullanılan Teknolojiler

| Teknoloji / NuGet paketi | Kullanım amacı |
|---|---|
| C# / .NET 10, Windows Forms | Uygulama ve arayüz |
| `HttpClient` (`System.Net.Http`) | Çeviri servisine web isteği gönderme |
| `async` / `await` | İstek sürerken arayüzün donmaması |
| `System.Text.Json` | Servisten dönen JSON cevabını çözme |
| `System.Speech` (NuGet) | Çeviriyi sesli okutma |

### Çeviri servisi: MyMemory

- Adres: `https://api.mymemory.translated.net/get?q=<metin>&langpair=<kaynak>|<hedef>`
- **Ücretsiz ve API anahtarı gerektirmez.** Bu yüzden tercih edilmiştir.
- Tek istekte en fazla 500 bayt metin kabul eder; anahtarsız kullanımda günlük sınır 5.000 karakterdir.
- İsteğe bağlı olarak bir e-posta adresi gönderilirse günlük sınır 50.000 karaktere çıkar.

**Güvenlik:** E-posta gibi kişisel bilgiler kaynak koda yazılmaz. Uygulama bunları `Belgeler\YMH219-Translator\ayarlar.json` dosyasından okur; bu dosya repoda yoktur ve `.gitignore` ile ayrıca hariç tutulmuştur. Dosya yoksa uygulama anahtarsız/e-postasız çalışır.

```json
{ "Email": "ornek@mail.com" }
```

## Kurulum ve Çalıştırma

1. Depoyu klonlayın:
   ```bash
   git clone https://github.com/Sumeyraadiyaman/YMH219-Translator.git
   ```
2. `YMH219-Translator.slnx` dosyasını Visual Studio ile açın.
3. `F5` ile çalıştırın. **İnternet bağlantısı gereklidir.**

## Özellikler

**Temel işlevler**
- Kaynak ve hedef dil seçimi, metin girişi ve **Çevir** butonu (kısayol: **Ctrl+Enter**)
- İstek **asenkron** gönderilir: istek sürerken buton "Çevriliyor..." olur ve yükleme çubuğu döner, pencere donmaz.
- Servisin eşleşme (güven) oranı gösterilir.
- Çeviri işlemi ayrı bir servis sınıfında (`CeviriServisi`) kapsüllenmiştir.

**Ek özellikler**
- **Hazır dil menüsü:** 12 dil (Türkçe, İngilizce, Almanca, Fransızca, İspanyolca, İtalyanca, Portekizce, Rusça, Arapça, Japonca, Korece, Çince)
- **Çeviri geçmişi:** Yapılan çeviriler listelenir; bir kayda tıklayınca metin ve diller geri gelir.
- **Geçmişi dosyaya kaydetme:** Geçmiş `.txt` olarak kaydedilir.
- **Sesli okutma:** Çeviri, hedef dildeki Windows sesiyle okunur (ör. Türkçe: Microsoft Tolga, İngilizce: Microsoft Zira).
- **Dilleri değiştir (⇄):** Kaynak/hedef dil ve metinler yer değiştirir.
- **Karakter sayacı:** Servisin 500 bayt sınırı canlı gösterilir; aşılınca kırmızıya döner.
- Panoya kopyalama ve temizleme

**Hata yönetimi** (uygulama hiçbir durumda kapanmaz)
- İnternet yoksa veya servis 15 saniyede yanıt vermezse anlaşılır mesaj gösterilir.
- Servis hata kodu döndürürse, günlük sınır dolarsa veya beklenmeyen bir JSON gelirse kullanıcı bilgilendirilir.
- Boş metin, çok uzun metin ve aynı kaynak/hedef dil için uyarı verilir.
- Hedef dilde konuşma sesi yoksa nasıl ekleneceği açıklanır.

## Sınıf Yapısı

| Sınıf | Sorumluluğu |
|---|---|
| `CeviriServisi` | `HttpClient` ile API isteği, JSON çözümleme, hataları anlaşılır mesajlara çevirme |
| `TranslationResult` | Tek bir çeviri: kaynak/hedef metin, diller, eşleşme oranı, zaman |
| `TranslationException` | Kullanıcıya gösterilecek mesajı taşıyan çeviri hatası |
| `Language` | Dil adı ve kodu; hazır dil listesi |
| `TranslationHistory` | Çeviri geçmişi ve dosyaya kaydetme |
| `SpeechHelper` | Dile uygun Windows sesini bulup metni okutma |
| `AppSettings` | Yerel ayar dosyasından kişisel ayarları okuma |
| `PinkBackground` | Pencerenin desenli arka planını kodla çizer |
| `MainForm` | Arayüz ve kullanıcı etkileşimi |

Arayüz (`MainForm`) servisin içini bilmez; yalnızca `CeviriServisi.TranslateAsync` metodunu çağırır ve `TranslationException` mesajını kullanıcıya gösterir.

## Ekran Görüntüleri

**Çeviri ve çeviri geçmişi**

![Çeviri](screenshots/ceviri.png)

**İnternet bağlantısı kesikken hata mesajı (uygulama kapanmaz)**

![Bağlantı hatası](screenshots/baglanti-hatasi.png)

## Bilinen Sınırlamalar / Geliştirme Notları

- İnternet bağlantısı olmadan çeviri yapılamaz.
- MyMemory ücretsiz servisi tek istekte en fazla 500 bayt metin ve günlük sınırlı karakter kabul eder.
- Çeviri kalitesi servise bağlıdır; günlük konuşma dilinde ve yazım hatalı metinlerde sonuç değişebilir.
- Sesli okuma yalnızca bilgisayarda o dilde Windows sesi yüklüyse çalışır.
- Bağlantı kesildiğinde Windows'un davranışına göre "bağlantı yok" ya da "zaman aşımı" mesajı görülebilir.
- Geliştirme fikirleri: geçmişi uygulama kapanınca da saklama, otomatik dil algılama, uzun metinleri parçalara bölerek çevirme.

## Öğrenci

- **Ad Soyad:** Sümeyra Adıyaman
- **Öğrenci No:** 250541012
