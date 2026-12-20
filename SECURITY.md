# Güvenlik politikası

KampüsBul öğrencilerin kişisel verilerini (ad, öğrenci numarası, e-posta, mesajlar) işler. Bir güvenlik açığı bulduysanız lütfen **herkese açık bir issue açmayın**.

## Açık bildirme

1. GitHub'da deponun **Security** sekmesine gidin.
2. **Report a vulnerability** düğmesine basın ve açığı özel olarak bildirin.

Bildiriminize şunları ekleyin:
- Açığın bulunduğu sayfa ya da API adresi
- Adım adım yeniden üretme yolu
- Olası etki: hangi veriye erişilebiliyor, kim etkileniyor

Proje ekibi bildirimi en geç 7 gün içinde yanıtlar. Düzeltme yayınlanana kadar ayrıntıları paylaşmamanızı rica ederiz.

## Test yaparken

- Yalnızca kendi oluşturduğunuz hesaplar ve uydurma verilerle test edin.
- Başka kullanıcıların verilerine erişmeye, onları değiştirmeye ya da silmeye çalışmayın.
- Hizmeti yavaşlatacak yük testleri ve otomatik taramalar yapmayın. Güvenlik testleri için uygulamayı yerelde ya da Docker ile çalıştırın ([README](README.md#docker-ile-çalıştırma)).

## Kapsam

| Kapsamda | Kapsam dışı |
|---|---|
| Bu depodaki kod (API, ön yüz, Docker ve yayın yapılandırması) | Azure, GitHub, OpenStreetMap gibi üçüncü taraf hizmetlerin kendisi |
| Yayındaki KampüsBul sitesi | Sosyal mühendislik ve fiziksel saldırılar |

Yapılan güvenlik testleri ve sonuçları: [docs/GUVENLIK_TESTI.md](docs/GUVENLIK_TESTI.md).

## Desteklenen sürüm

Yalnızca `main` dalındaki güncel sürüm desteklenir. Bağımlılıklar Dependabot ile haftalık denetlenir. CI, bilinen açığı olan bir paket bulursa derlemeyi kırar.
