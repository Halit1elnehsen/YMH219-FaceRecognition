# YMH219 — Yerel Yüz Atölyesi

OpenCV ile kamera veya seçilen görüntü üzerinde yüz bulur; gönüllü örnekleri yerel sınıflar altında toplar ve LBPH modeliyle etiket tahmini yapar.

## Teknoloji

- C# / .NET 10, Windows Forms
- `OpenCvSharp4.Windows` ve `OpenCvSharp4.Extensions` 4.13.0.20261107
- Haar cascade yüz algılama ve LBPH temel etiket tanıma
- OpenCV modeli: [`haarcascade_frontalface_default.xml`](Assets/haarcascade_frontalface_default.xml), OpenCV'nin resmî kaynak deposundan alınmıştır; lisans atfı [`Assets/NOTICE.md`](Assets/NOTICE.md) dosyasındadır

## Özellikler

- Kamera başlatma/durdurma ve JPG/PNG/BMP görüntü seçme
- Algılanan yüz dikdörtgenle işaretlenir
- Bir etikete aynı gönüllünün birden fazla yüz örneğini ekleme
- Her etikette en az 2 örnek ve toplam en az 2 etiket gereksinimini gösterme
- Modeli eğittikten sonra fotoğrafı tahmin etme; LBPH uzaklığı gösterilir (olasılık yüzdesi değildir)
- Seçilen test fotoğrafı **otomatik olarak** eğitim verisine eklenmez

## Kurulum ve çalıştırma

```powershell
git clone https://github.com/Halit1elnehsen/YMH219-FaceRecognition.git
cd YMH219-FaceRecognition
dotnet restore
dotnet run
```

Windows 10/11, .NET 10 SDK ve NuGet erişimi gerekir. `OpenCvSharp4.Windows` yerel Windows çalışma zamanı kitaplıklarını da yükler. Yüz algılayıcı dosyası uygulama ile birlikte `Assets` klasöründen kopyalanır. Kamera açılamazsa görüntü seçme özelliği kullanılabilir.

## Örnek ekleme ve eğitim

1. Aynı kişinin onayı alınmış, farklı ve önden çekilmiş en az iki görüntüsünü seçin.
2. Her görüntüde kişi için aynı etiketi kullanıp **Bu yüzü etikete ekle** düğmesine basın. Görüntüde birden çok yüz varsa en büyük yüz kırpılır.
3. En az iki ayrı etiket oluşturup her etikete iki örnek ekleyin. Eksik etiket ve örnek sayısı ekranda gösterilir.
4. **Modeli eğit** düğmesine basın.
5. Eğitimde hiç kullanmadığınız ayrı bir görüntüyü **Görüntü seç · test et** ile açın. Test görüntüsü ancak siz ayrıca **Bu yüzü etikete ekle** düğmesine basarsanız örnek olur.

Yüz kırpımları yalnızca `%LOCALAPPDATA%\YMH219\FaceRecognition\samples` altında tutulur; Git deposuna eklenmez. Kişisel fotoğrafları ve kişisel eğitim verilerini paylaşmayın. Kamera/görüntü işleme bu cihazda yapılır.

## Ekran görüntüleri

![Başlangıç ekranı](Screenshots/01-baslangic.png)

![Örnek gereksinimi ve eğitim durumu](Screenshots/02-ozellik.png)

## Test ve sınırlamalar

OpenCV yüz algılayıcısının yüklenmesi ve boş görüntüde yanlış yüz üretmemesi doğrulandı. İki sentetik gönüllü sınıfına ikişer örnek eklendi; eğitim dışında tutulan iki ayrı sentetik görüntü doğru etiketle tanındı. Sentetik kaynak portreleri testten sonra silindi ve depoya alınmadı; README'deki ekran görüntüleri uygulamanın gerçek form yakalamalarıdır. Föyde paylaşım izni olan örnek fotoğraf verilmediğinden test için sentetik kişiler üretildi. Kişisel fotoğraf kullanılmadı. Fiziksel kamera ile canlı test, masaüstü uygulama erişimi engeli nedeniyle doğrulanamadı; kamera sürücüsü/aygıtı bulunamaması durumunda dosya seçme yolu kullanılabilir.

OpenCV cascade modeli yüklendi; boş test görüntüsünde yanlış yüz üretmedi. Kişisel olmayan, sentetik iki portre sınıfıyla (her sınıfta 2 eğitim örneği) LBPH eğitimi ve eğitimde kullanılmayan ayrı örneklerle iki sınıfın tanınması doğrulandı. Kaynak sentetik eğitim görselleri geçici çalışma alanındaydı; depoya eklenmedi. Yalnızca uygulama ekran görüntüsü depodadır. Öğretim elemanının paylaştığı belgelerde lisanslı yüz örneği verilmediği için kişisel olmayan sentetik test verisi kullanıldı. Gerçek gönüllü fotoğrafları ve kamera bu oturumda test edilmedi; masaüstü UI otomasyonu engellendi. LBPH, küçük ve kontrollü ders demonstrasyonu içindir; güvenlik, kimlik doğrulama veya uzaktan izleme sistemi değildir.

## Öğrenci

**Halid Elnehsen — 250541617**
