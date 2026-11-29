# YMH219 - OpenCV ile Yüz Algılama ve Tanıma

OpenCvSharp kütüphanesi ile kameradan veya resim dosyasından alınan görüntüde yüzler **Haar Cascade** ile algılanır ve dikdörtgenle işaretlenir. Kullanıcının oluşturduğu küçük yerel örnek kümesiyle **LBPH (Local Binary Patterns Histograms)** yüz tanıyıcısı eğitilir ve algılanan yüzün etiketi benzerlik skoruyla gösterilir.

> **Kapsam:** Bu çalışma yalnızca ders kapsamında, **yerel ve gönüllü örneklerle** (veya öğrencinin kendi yüzünün farklı örnekleriyle) kullanılmak içindir. İzinsiz kimlik takibi, gizli görüntü toplama veya uzaktan izleme amacıyla kullanılmamalıdır. Örnek yüz görüntüleri depoya **yüklenmez**; kullanıcının Belgeler klasöründe tutulur.

## Kullanılan Teknolojiler

- C# / .NET 8, Windows Forms
- NuGet: **OpenCvSharp4.Windows 4.10.0.20241108** (OpenCV + contrib *face* modülü, Windows yerel kütüphaneleri)
- NuGet: **OpenCvSharp4.Extensions 4.10.0.20241108** (`Mat` → `Bitmap` dönüşümü)
- Model: `Data/haarcascade_frontalface_default.xml` (OpenCV projesinin resmi yüz algılama modeli)

## Kurulum ve Çalıştırma

1. Visual Studio 2022 (17.8 veya üstü) ve **.NET 8 SDK** kurulu olmalıdır ("Masaüstü .NET geliştirme" iş yükü).
2. Depoyu klonlayın:
   ```bash
   git clone https://github.com/MelihAhmetKocaman/YMH219-FaceRecognition.git
   ```
3. `FaceRecognition.sln` dosyasını Visual Studio ile açın.
   > İlk derlemede NuGet paketleri otomatik indirilir (~60 MB). Proje **x64** olarak derlenir.
4. `F5` ile derleyip çalıştırın. (Komut satırından: `dotnet run --project FaceRecognition`)

## Temel Özellikler

- **Kamera Başlat / Durdur** ve **Görüntü Seç** (jpg, png, bmp).
- Algılanan her yüz **dikdörtgenle** işaretlenir; birden fazla yüz aynı karede işaretlenebilir.
- Tanınan yüz **yeşil**, tanınmayan **kırmızı**, model eğitilmemişse **turuncu** gösterilir; etiket ve **benzerlik skoru / LBPH mesafesi** hem görüntü üzerinde hem sağ panelde yazılır.
- **Örnek ekleme:** etiket (kişi adı) yazılıp *Görüntüdeki Yüzü Örnek Olarak Ekle* ile mevcut karedeki en büyük yüz 100x100 gri örnek olarak kaydedilir.
- **Modeli Eğit:** en az **2 farklı etiket** ile LBPH modeli eğitilir; uygulama açılışında mevcut örneklerle model otomatik eğitilir.
- "Bilinmiyor" eşiği arayüzden ayarlanabilir.
- Kamera açılamazsa veya model dosyası bulunamazsa kullanıcıya hata mesajı verilir; uygulama kapanmaz.
- *İsteğe bağlı geliştirmeler:* algılanan yüzleri ayrı klasöre kaydetme, birden fazla yüzü işaretleme, basit veri ekleme ekranı (sağ panel).

### Kullanım (önerilen sıra)
1. Kamerayı başlatın, etiket kutusuna adınızı yazın, farklı açılardan **10-20 örnek** ekleyin.
2. İkinci gönüllü kişi (veya kendi yüzünüzün farklı bir koşulu, ör. *Melih_gozluklu*) için aynı işlemi yapın.
3. **Modeli Eğit**'e basın; kameradaki yüzün etiketi ve skoru görünür.

## Proje Yapısı (Sınıflar)

```
FaceRecognition/
├── Program.cs
├── MainForm.cs                     // Arayüz, kare işleme, örnek ekleme, eğitim
├── Data/
│   └── haarcascade_frontalface_default.xml
├── Models/
│   └── RecognitionResult.cs        // Yüz konumu, etiket, mesafe, benzerlik skoru
└── Services/
    ├── CameraService.cs            // VideoCapture ile kamera
    ├── FaceDetector.cs             // Haar Cascade ile algılama + yüz ön işleme
    ├── FaceDataset.cs              // Yerel örnek klasörü (etiket = alt klasör)
    ├── FaceRecognizerService.cs    // LBPH eğitim ve tahmin
    └── ImageFileHelper.cs          // Türkçe karakterli yollarda güvenli resim okuma/yazma
```

## Ekran Görüntüleri

| | |
|---|---|
| ![Ekran görüntüsü 1](docs/screenshots/ekran1.png) | ![Ekran görüntüsü 2](docs/screenshots/ekran2.png) |

*Ekran 1: kamerada algılanan ve tanınan yüz (etiket + skor) — Ekran 2: örnek ekleme ve eğitim paneli.*

## Bilinen Sınırlamalar / Geliştirme Notları

- LBPH basit bir yöntemdir; ışık, açı ve gözlük gibi değişkenler sonucu etkiler. Daha iyi sonuç için her kişiden farklı koşullarda çok sayıda örnek eklenmelidir.
- "Benzerlik skoru" (`100 - mesafe`) gösterim amaçlıdır, bilimsel bir olasılık değildir.
- Görüntü üzerindeki yazılarda Türkçe karakterler sadeleştirilir (OpenCV `putText` yalnızca ASCII destekler); sağ paneldeki etiketler Türkçe karakterlerle gösterilir.
- Örnekler: `Belgeler\YMH219-FaceRecognition\Dataset\<etiket>\*.png`, algılanan yüzler: `...\DetectedFaces`.

## Öğrenci

- **Ad Soyad:** Melih Ahmet Kocaman
- **Öğrenci No:** 250541088
- **Ders:** Nesne Tabanlı Programlama (YMH 219) — Fırat Üniversitesi

