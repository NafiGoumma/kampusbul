# Güvenlik testi raporu

Uygulama planında 9–11. haftaya konan "güvenlik testleri" maddesinin sonuçlarıdır. Testler, yayın öncesinde yayın paketinin kendisi üzerinde yapıldı.

| | |
|---|---|
| Tarih | 27 Kasım 2026 |
| Test edilen sürüm | `scripts/azure-paket.ps1` ile üretilen yayın paketi (Azure App Service'e yüklenecek paketin aynısı) |
| Ortam | Docker'da geçici ortam: `mcr.microsoft.com/dotnet/aspnet:10.0` üzerinde `ASPNETCORE_ENVIRONMENT=Production`, SQL Server 2022 konteyneri. Yalnızca bu test için kuruldu ve test sonunda silindi. |
| Veri | Uydurma test hesapları ve ilanlar. Gerçek kişi verisi kullanılmadı; e-posta gönderimi kapalıydı. |
| Araçlar | Elle yazılmış test betiği (Node.js), Edge tarayıcısı (puppeteer), OWASP ZAP 2.16.1, `dotnet list package --vulnerable`, `npm audit` |

## Özet

| Test grubu | Sonuç |
|---|---|
| Bağımlılık taraması (NuGet + npm) | Bilinen güvenlik açığı olan paket yok |
| Elle saldırı senaryoları | 48 / 48 geçti |
| Tarayıcıda saklı XSS denemesi | Betik çalışmadı; metin olarak gösterildi |
| OWASP ZAP pasif tarama (ön yüz) | 0 başarısız; düzeltmelerden sonra 63 kural geçti, 4 bilgi amaçlı uyarı |
| OWASP ZAP etkin tarama (API, oturum açmış öğrenci olarak) | 0 başarısız; 113 kural geçti, 136 adres tarandı |
| Bulunan ve düzeltilen | 3 bulgu (1 orta, 2 düşük), üçü de düzeltildi ve yeniden taramayla doğrulandı |

## 1. Bağımlılık taraması

- `dotnet list KampusBul.slnx package --vulnerable --include-transitive`: 5 projenin hiçbirinde açıklı paket yok.
- `npm audit` (geliştirme paketleri dahil): 0 açık.

## 2. Elle saldırı senaryoları

Her senaryo yayın paketine gerçek HTTP istekleriyle uygulandı. "Beklenen", sistemin güvenli davranışıdır.

| No | Senaryo | Beklenen | Gerçekleşen | Sonuç |
|---|---|---|---|---|
| T1 | Güvenlik başlıkları – ön yüz (`/`) | CSP, nosniff, Referrer/Permissions-Policy, çerçeve engeli | hepsi var | Geçti |
| T1 | Güvenlik başlıkları – API | aynı | hepsi var | Geçti |
| T2 | Swagger arayüzü üretimde (`/swagger`) | sunulmaz | sunulmuyor (ön yüz sayfası döner) | Geçti |
| T2 | OpenAPI belgesi üretimde (`/openapi/v1.json`) | sunulmaz | sunulmuyor (HTTP 401) | Geçti |
| T3 | Oturum açmadan `/api/esyalar`, `/api/eslesmeler`, `/api/mesajlar`, `/api/bildirimler`, `/api/yonetici/istatistikler` | 401 | 5'i de 401 | Geçti |
| T4 | Sahte JWT: `alg=none` | 401 | 401 | Geçti |
| T4 | Sahte JWT: rolü "Yonetici" yapılmış, imzası bozuk | 401 | 401 | Geçti |
| T4 | Rastgele JWT | 401 | 401 | Geçti |
| T5 | Öğrenci hesabıyla yönetici uçları (istatistik, ilan denetimi, hesap askıya alma) | 403 | 3'ü de 403 | Geçti |
| T6 | Başkasının ilanındaki gizli ayrıntıyı okuma | 403/404 | 404 | Geçti |
| T6 | İlan sahibinin kendi gizli ayrıntısını okuması (kontrol) | 200 | 200 | Geçti |
| T6 | Üçüncü kişinin başkalarına ait eşleşmeyi, mesajları ve ilanın eşleşmelerini görmesi | 403/404 ya da boş liste | 404, 404, boş liste | Geçti |
| T6 | Kaybedenin kendi talebini kendisinin onaylaması | 403 | 403 | Geçti |
| T7 | Gizli ayrıntının liste ve detay yanıtlarında geçmesi (sahibi dahil) | hiç geçmez | geçmiyor | Geçti |
| T7 | Gizli ayrıntının aramayla tahmin edilmesi | 0 sonuç | 0 sonuç | Geçti |
| T8 | SQL enjeksiyonu: `' OR 1=1 --` | hata yok, 0 sonuç | 200, 0 sonuç | Geçti |
| T8 | SQL enjeksiyonu: `%'; DROP TABLE Esyalar;--` | hata yok, 0 sonuç | 200, 0 sonuç | Geçti |
| T8 | SQL enjeksiyonu: `x' UNION SELECT GizliAyrinti FROM Esyalar--` | hata yok, 0 sonuç | 200, 0 sonuç | Geçti |
| T8 | Denemelerden sonra tablonun durması | ilanlar listelenir | listeleniyor | Geçti |
| T9 | Betik içeren ilan metni (API) | düz metin olarak saklanır | JSON içinde metin | Geçti |
| T9 | Aynı ilanın tarayıcıda gösterilmesi (liste ve detay) | betik çalışmaz | uyarı penceresi açılmadı, `<img onerror>` oluşmadı, metin olarak görünüyor | Geçti |
| T10 | GPS içeren EXIF'li fotoğraf | EXIF silinir | gönderilen dosyada EXIF var, saklanan dosyada yok | Geçti |
| T10 | JPEG uzantılı metin dosyası | reddedilir | 400 | Geçti |
| T10 | Betik içeren SVG | reddedilir | 400 | Geçti |
| T10 | 6 MB dosya (sınır 5 MB) | reddedilir | 400 | Geçti |
| T11 | 5 hatalı şifreden sonra doğru şifreyle giriş | hesap 15 dk kilitli | 401 | Geçti |
| T12 | Aynı IP'den dakikada 40 giriş isteği | sınırdan sonra 429 | 429 (önceki isteklerle birlikte sınır doldu) | Geçti |
| T13 | Teslim kodu: 5 yanlış denemeden sonra doğru kod | kod iptal, teslim olmaz | 400 | Geçti |
| T14 | İlan oluştururken fazladan alan (`Durum=TeslimEdildi`, `KullaniciId`, `Id`) | yok sayılır | yok sayıldı | Geçti |
| T15 | Öğrenci dışı e-postayla kayıt (`@gmail.com`) | 400 | 400 | Geçti |
| T16 | Başka bir siteden (CORS) istek | izin başlığı yok | yok | Geçti |
| T17 | Bozuk JSON, olmayan kayıt, geçersiz sayfalama | hata ayrıntısı sızmaz | 400/404/400, yığın izi yok | Geçti |
| T18 | Yol geçişi: `..%2F..%2Fappsettings.json`, `/appsettings.json`, `/KampusBul.API.dll` | dosya sunulmaz | 404 | Geçti |
| T19 | Mesaja telefon numarası yazılması | maskelenir | "[telefon numarası gizlendi]" | Geçti |
| T20 | Zayıf şifreyle ve KVKK onayı olmadan kayıt | 400 | 400 | Geçti |
| T21 | E-postası doğrulanmamış hesapla giriş | reddedilir | 401 | Geçti |
| T22 | Askıya alınan hesabın açık oturumu | hemen geçersiz | sonraki istek 401 | Geçti |

## 3. OWASP ZAP taramaları

İki tarama yapıldı:

- **Pasif tarama (`zap-baseline.py`):** Ön yüz gezildi ve yanıtlar saldırı yapılmadan incelendi.
- **Etkin tarama (`zap-api-scan.py`):** API'nin OpenAPI belgesi içe aktarıldı ve 136 adrese saldırı istekleri gönderildi. İstekler oturum açmış bir öğrenci hesabının jetonuyla yapıldı; denenenler arasında SQL ve komut enjeksiyonu, XSS, yol geçişi, SSRF ve bulut sunucusu iç adreslerinin yoklanması var. Tarama tek iş parçacığıyla ve istekler arasında 220 ms beklemeyle yürütüldü, böylece uygulamanın hız sınırına takılmadı. Bu tarama için OpenAPI belgesi geçici olarak açıldı ve kimlik hız sınırı yükseltildi; üretim ayarlarında ikisi de kapalı/varsayılan kalır.

| Uyarı | ZAP önemi | Değerlendirme |
|---|---|---|
| CSP: `style-src 'unsafe-inline'` [10055] | Orta | **Düzeltildi.** Ön yüz CSP'sinden `'unsafe-inline'` kaldırıldı (API ve nginx). React ve Chart.js stilleri betikle verdiği için etkilenmedi: 16 sayfa tarayıcıda gezildi, CSP ihlali çıkmadı; grafikler, QR afiş ve fotoğraflar çalışıyor. |
| Spectre'ye karşı yetersiz site yalıtımı [90004] | Düşük | **Düzeltildi.** `Cross-Origin-Opener-Policy`, `Cross-Origin-Resource-Policy` ve `Cross-Origin-Embedder-Policy` başlıkları eklendi. |
| Sunucu yanıt başlığı [10036] | Düşük | **Düzeltildi.** `Server: Kestrel` başlığı kaldırıldı (bkz. bölüm 4). |
| Beklenmeyen içerik türü [100001] | Düşük | Yanlış alarm. API dışındaki bilinmeyen adresler (ZAP'ın `/computeMetadata`, `/latest/meta-data` gibi bulut sunucusu iç adresi yoklamaları dahil) tek sayfa uygulamanın HTML sayfasını döndürür. Bu tasarım gereği böyledir; hiçbir iç bilgi dönmez. |
| Şüpheli yorum [10027] | Bilgi | Yanlış alarm. Küçültülmüş React kodundaki bir SVG adresi "SELECT" kelimesi sanıldı. |
| Önbelleğe alınamayan içerik [10049], modern web uygulaması [10109] | Bilgi | Yalnızca bilgi notu; güvenlik açığı değil. |
| ZAP güncel değil [10116] | Bilgi | Aracın kendi sürüm bildirimi; sonuçlar sabitlenmiş 2.16.1 sürümüyle alındı. |

Düzeltmelerden sonra pasif tarama yeniden çalıştırıldı: CSP [10055] ve Spectre [90004] kuralları "geçti" oldu.

## 4. Bulgular ve yapılanlar

| Bulgu | Önem | Durum |
|---|---|---|
| Ön yüz CSP'si satır içi stillere izin veriyor (`style-src 'unsafe-inline'`) | Orta | Düzeltildi: `GuvenlikBasliklariMiddleware.OnYuzCsp` ve `frontend/nginx.conf`; birim testi eklendi |
| Spectre türü saldırılara karşı `Cross-Origin-*` yalıtım başlıkları yok | Düşük | Düzeltildi: üç başlık API, ön yüz ve nginx yanıtlarına eklendi; birim testi genişletildi |
| Yanıtlarda `Server: Kestrel` başlığı sunucu yazılımını açık ediyor | Düşük | Düzeltildi: `Program.cs` içinde `AddServerHeader = false`; yeni pakette başlığın gelmediği doğrulandı |

Düzeltmelerden sonra arka uç testleri 140 / 140 geçiyor.

### Yayında dikkat edilecekler

- **Veri koruma anahtarları:** Kalıcı ve yazılabilir bir klasörde tutulmalı (`VeriKoruma__Klasor`). Testte bu ayar verilmeyince kayıt sırasında sunucu hatası alındı; [AZURE_YAYIN.md](AZURE_YAYIN.md) bu ayarı `/home/kampusbul/anahtarlar` olarak zaten veriyor.
- **Fotoğraf klasörü:** `Depolama__Klasor` da kalıcı bir klasör olmalı. Testte geçici klasör kullanıldığı için konteyner yeniden oluşturulunca yüklenen fotoğraf kayboldu ve ilan sayfasında 404 alındı. Azure belgesindeki `/home/kampusbul/yuklemeler` ayarı bu sorunu önler.
- **HTTPS:** Testler HTTP üzerinden yapıldı. Azure'da HTTPS zorunlu olmalı ("HTTPS Only"); HSTS ve yönlendirme o zaman devreye girer.
- **Swagger:** Üretimde kapalı kalmalı (`Swagger__Etkin` verilmemeli).

## 5. Ek inceleme (20 Aralık 2026)

Harita (konum pini), ilan düzenleme ve yönetici hesap araması eklendikten sonra kod ve yapılandırma yeniden incelendi.

| Bulgu | Önem | Durum |
|---|---|---|
| NuGet taramasında yeni açıklar: `Microsoft.Bcl.Cryptography` 10.0.2 (GHSA-jhxf-6qff-p2jg, yüksek), `Microsoft.Extensions.Identity.Core` ve `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15 (GHSA-fq9x-gv3c-8fxr, GHSA-47j5-f64q-w7xc) | Yüksek | Düzeltildi: bütün 10.0.15 paketleri ve `dotnet-ef` 10.0.16'ya yükseltildi. Dolaylı gelen `Microsoft.Bcl.Cryptography` merkezi sürüm yönetiminde (`CentralPackageTransitivePinningEnabled`) 10.0.16'ya sabitlendi. Tarama yeniden temiz. |
| Yayındaki CSP (`img-src`) OpenStreetMap karolarına izin vermiyor, `Cross-Origin-Embedder-Policy: require-corp` başka kökenden gelen karoları engelliyor: harita Docker/Azure'da boş görünüyor | Orta (işlev) | Düzeltildi: `img-src`'ye yalnızca `https://tile.openstreetmap.org` eklendi; karolar CORS isteğiyle (`crossOrigin`) yükleniyor. CSP gevşetilmedi, COEP korunuyor. |
| `Permissions-Policy: geolocation=()` "Bulunduğum konumu kullan" düğmesini tamamen kapatıyor | Orta (işlev) | Düzeltildi: `geolocation=(self)`; tarayıcı yine kullanıcıdan izin ister. Kamera ve mikrofon kapalı. |
| Site geneli `Referrer-Policy: no-referrer`, OSM kullanım koşullarının istediği `Referer` başlığını da kaldırıyor | Düşük | Düzeltildi: yalnızca harita karolarına `strict-origin-when-cross-origin` uygulanıyor (yalnızca site kökeni gider); site geneli politika değişmedi. |
| Hesap silinince ilanın harita koordinatları (`Enlem`/`Boylam`) silinmiyor | Orta (KVKK) | Düzeltildi: `HesapServisi` koordinatları da temizliyor; hesap silme testi bunu doğruluyor. |
| KVKK aydınlatma metninde harita konumu, cihaz konumu ve OpenStreetMap'e giden IP adresi anlatılmıyor | Orta (KVKK) | Düzeltildi: metin sürüm 1.1; yeni kayıtlarda `KvkkMetinSurumu` = 1.1 olarak saklanıyor. |

nginx ile API başlıklarının ayrışmaması için birim testi eklendi (`NginxBasliklari_ApiIleAyni`): iki yerdeki CSP ve `Permissions-Policy` birebir aynı olmalı. Düzeltmelerden sonra arka uç testleri 151 / 151, ön yüz testleri 24 / 24 geçiyor; `npm audit` 0 açık. Bu inceleme kod ve yapılandırma üzerinde yapıldı; ZAP taraması yeniden çalıştırılmadı.

## Testi yeniden çalıştırma

Testler geçici bir Docker ortamında yapıldı ve ortam test sonunda silindi; test betikleri depoya eklenmedi. Yayından sonra temel kontrolleri yayındaki sitede tekrarlamak için [AZURE_YAYIN.md](AZURE_YAYIN.md) içindeki kontrol listesini kullanın.
