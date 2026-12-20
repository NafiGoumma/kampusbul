# KampüsBul – Web Tabanlı Üniversite Kayıp Eşya Sistemi

[![CI](https://github.com/NafiGoumma/kampusbul/actions/workflows/ci.yml/badge.svg)](https://github.com/NafiGoumma/kampusbul/actions/workflows/ci.yml)
[![Lisans: MIT](https://img.shields.io/badge/lisans-MIT-blue.svg)](LICENSE)

**Canlı sürüm:** https://kampusbul.azurewebsites.net (pilot; kayıt yalnızca `@ogr.selcuk.edu.tr` adresiyle)

> Topluma Hizmet Uygulamaları · T.C. Selçuk Üniversitesi Teknoloji Fakültesi · Bilgisayar Mühendisliği Bölümü
> Danışman: Prof. Dr. Nurettin Doğan
>
> **KampüsBul resmî bir Selçuk Üniversitesi hizmeti değildir; bir öğrenci projesidir.**

Kampüste kaybedilen ve bulunan eşyaları tek yerde toplayan, mobil uyumlu bir web uygulaması. Kurulum gerektirmez.
Kayıt yalnızca `@ogr.selcuk.edu.tr` e-postasıyla yapılır. Pilot alan Teknoloji Fakültesi'dir.

```
Kayıp / Bulundu Kaydı → Eşleşme Bulundu → Sahiplik Doğrulandı → Teslim Edildi
                        (60 gün sahibi çıkmazsa → Süresi Doldu)
                        (ilan sahibi kapatırsa → Kapatıldı)
```

> **Rehbere ek (ekip kararı):** Öğrenci, Kayıp/Bulundu ya da Eşleşme Bulundu durumundaki ilanını bir neden seçerek
> kapatabilir (ör. "Eşyamı kendim buldum"). Bu 6. durum, rehberdeki ve sunumdaki akış şemasına da eklenmelidir.
> Sahiplik doğrulanmış bir ilan doğrudan kapatılamaz: teslim süreci atlanmasın diye önce onay geri alınmalıdır.

| Adım | Sistemde nasıl çalışır |
|---|---|
| Kayıt | Kaybeden ilan verir (fotoğraf isteğe bağlı). Bulan kişi **fotoğrafla** (zorunlu) "Bulunan Eşya" kaydı açar ve ilanda görünmeyen **gizli ayırt edici bilgi** girer. Her iki durumda da konum, sabit listeden seçilir; isteğe bağlı olarak **haritada da işaretlenebilir** (OpenStreetMap, hesap/API anahtarı gerekmez; yalnızca gösterim içindir, eşleştirmeyi etkilemez). |
| Eşleştirme | **Aynı kategori + aynı konum + olay tarihleri arasında en fazla ±3 gün.** Kaybedene site içi bildirim ve e-posta gider. |
| Doğrulama | Kaybeden "Bu benim" diyerek eşyayı tarif eder. Bulan kişi tarifi kendi girdiği gizli ayrıntıyla karşılaştırıp onaylar ya da reddeder. Bir eşya için en fazla 2 talep reddedilebilir (tahmin denemesine karşı). |
| Teslim | Taraflar telefon numarası paylaşmadan site içi mesajlaşır. Kaybeden **tek kullanımlık teslim kodunu** oluşturur ve buluşmada söyler. Bulan kişi kartta adı kontrol edip kodu girer, teslim kayda geçer. |
| Kampüs güvenliği | Değerli eşyalarda bulan kişi eşyayı kampüs güvenlik birimine bırakıp ilanında işaretleyebilir. Sahiplik doğrulanınca sahibi eşyayı öğrenci kartıyla güvenlikten alır ve "Teslim aldım" diyerek teslimi kayda geçirir; bu yolda teslim kodu kullanılmaz. |
| Hesap | Öğrenci "Hesabım" sayfasından hesabını silebilir (KVKK): kişisel veriler silinir ya da anonimleştirilir, tamamlanmış teslimler yalnızca anonim istatistik olarak kalır. Yönetici bir hesabı askıya alabilir; askıdaki kişinin açık oturumu da hemen düşer. |
| Sorun bildirme | Eşleşmenin iki tarafı da karşı tarafı yöneticiye **bildirebilir** ya da eşleşmeyi **engelleyebilir**. Engelleme eşleşmeyi kapatır ve mesajlaşmayı durdurur; bulan kişi engellediyse aynı öğrenci o eşyaya yeniden talep açamaz. |
| Süre dolumu | `BackgroundService` saatte bir çalışır, 60 günü dolan ilanları kapatır ve bulan kişiye eşyayı kampüs güvenliğine ya da kolluğa teslim edebileceğini hatırlatır. |

---

## Belgeler

- [Kullanım kılavuzu](docs/KULLANIM_KILAVUZU.md): öğrenciler ve yöneticiler için, ekran görüntülü. Uygulamada da **Nasıl kullanılır?** sayfası var.
- [Azure'da yayın](docs/AZURE_YAYIN.md): App Service + Azure SQL ile adım adım kurulum.
- [Veritabanı (ER diyagramı)](docs/VERITABANI.md): 9 tablo, ilişkiler ve alan notları.
- [Konum listesi](docs/KONUMLAR.md): pilot alan konumları, kaynakları ve yerinde doğrulama listesi.
- [Ekran tasarımları](docs/EKRAN_TASARIMLARI.md): uygulamanın bütün ekranları (Figma taslağı yerine).
- [Güvenlik testi raporu](docs/GUVENLIK_TESTI.md): bağımlılık taraması, 48 saldırı senaryosu ve OWASP ZAP sonuçları.
- [Güvenlik politikası](SECURITY.md): açık bulursanız nasıl bildirirsiniz.
- **API:** Geliştirmede Swagger arayüzü `/swagger`, OpenAPI belgesi `/openapi/v1.json` adresindedir.
- **QR afiş:** Yönetici panelinden yazdırılabilir A4 duyuru afişi (`/yonetici/afis`) açılır.

## Mimari

```
frontend/  React 19 + Vite · React Router · Axios · Bootstrap 5 · Chart.js · Leaflet (OpenStreetMap)
   │  HTTPS + JWT (Authorization: Bearer)
   ▼
backend/   ASP.NET Core Web API (.NET 10 LTS, C#) · OpenAPI + Swagger UI
   src/KampusBul.API         Controller'lar, JWT, hız sınırı, hata eşleme, başlangıç verisi
   src/KampusBul.Business    Eşleştirme, sahiplik doğrulama, durum geçişleri, teslim kodu,
                             bildirim + e-posta (MailKit), fotoğraf işleme, BackgroundService'ler
   src/KampusBul.DataAccess  EF Core DbContext, Repository + Unit of Work, migration'lar, seed
   src/KampusBul.Entity      Varlıklar ve enum'lar
   tests/KampusBul.Tests     xUnit: kurallar, akışlar, güvenlik, API entegrasyonu
   ▼
SQL Server / Azure SQL (EF Core Code-First)
```

**Veritabanında 9 iş tablosu vardır:** `Kullanicilar`, `Kategoriler`, `Konumlar`, `Esyalar`, `EsyaFotograflari`, `Eslesmeler`, `Mesajlar`, `TeslimKayitlari`, `Bildirimler`.

ASP.NET Core Identity ayrıca kendi altyapı tablolarını oluşturur: `Roller`, `KullaniciRolleri`, `KullaniciTalepleri`, `KullaniciGirisleri`, `KullaniciTokenlari`, `RolTalepleri`.

Sonradan eklenen özellikler için yeni tablo açılmadı; ilgili tablolara kolon eklendi:

- **Kampüs güvenliği:** `Esyalar.GuvenligeBirakildi`, `TeslimKayitlari.GuvenlikBirimindenAlindi`
- **Engelleme:** `Eslesmeler.EngelleyenKullaniciId`
- **İlan kapatma:** `Esyalar.KapatmaNedeni`
- **Askıya alma ve hesap silme:** `Kullanicilar.AskiyaAlindi`, `Kullanicilar.SilinmeTarihi`

"Uygunsuz ilan bildir" şikâyetleri ve kullanıcı bildirimleri ayrı bir tabloya yazılmaz. Her şikâyet yöneticilere `Bildirimler` kaydı olarak düşer (`Tur = UygunsuzIlanBildirimi`, gönderen ve ilan referansıyla). İlanın kendisinde de şikâyet sayısı ve "inceleme bekliyor" alanları tutulur.

Durum geçişlerinin tek kaynağı [DurumMakinesi.cs](backend/src/KampusBul.Business/Kurallar/DurumMakinesi.cs), eşleştirme kuralının tek kaynağı ise [EslestirmeKurali.cs](backend/src/KampusBul.Business/Kurallar/EslestirmeKurali.cs) dosyasıdır. Aynı kural [EsyaRepository](backend/src/KampusBul.DataAccess/Depolar/Depolar.cs) içinde parametreli SQL sorgusu olarak da uygulanır.

---

## Gereksinimler

| Araç | Sürüm |
|---|---|
| .NET SDK | 10.0 (`backend/global.json`) |
| Node.js | 20.19+ veya 22+ (24 ile test edildi) |
| SQL Server | 2019+ / Express / LocalDB / Azure SQL ya da Docker |
| Docker (isteğe bağlı) | Docker Desktop / Engine + Compose v2 |

---

## Yerel geliştirme

### 1. Arka uç

```powershell
cd backend
dotnet tool restore                    # dotnet-ef (yerel araç)
dotnet user-secrets --project src/KampusBul.API set "Jwt:Anahtar" "<en-az-32-karakter-rastgele-anahtar>"
dotnet run --project src/KampusBul.API --launch-profile https
```

- **Adresler:** API `https://localhost:7256` adresinde açılır, Swagger arayüzü `https://localhost:7256/swagger` adresindedir.
- **Veritabanı:** `appsettings.Development.json` yerel SQL Server'a Windows kimlik doğrulamasıyla (`Server=localhost`) bağlanır. Farklı bir sunucu için `ConnectionStrings__Varsayilan` ortam değişkenini kullanın. Geliştirmede migration'lar açılışta otomatik uygulanır.
- **JWT anahtarı:** Anahtar verilmezse geliştirme ortamında her açılışta geçici bir anahtar üretilir. Bu durumda yeniden başlatınca oturumlar düşer. Üretimde anahtar zorunludur.
- **Örnek veri:** Yalnızca geliştirme ortamında oluşturulur. Hesaplar `ornek.ogrenci1..3@ornek.invalid` ve `ornek.yonetici@ornek.invalid` adresleridir. `.invalid` alan adı teslim edilemez, bu yüzden gerçek kişilere e-posta gitmez. Şifre `OrnekVeri__Sifre` ile verilmezse rastgele üretilir ve API günlüğüne yazılır. Gerçek kişi verisi yoktur.
- **E-posta:** `Eposta:Etkin=false` iken (varsayılan) e-postalar gönderilmez; içerik API günlüğüne yazılır. Doğrulama bağlantısını oradan açabilirsiniz.

Migration komutları:

```powershell
dotnet ef migrations add <Ad> --project src/KampusBul.DataAccess --startup-project src/KampusBul.API --output-dir Migrations
dotnet ef database update     --project src/KampusBul.DataAccess --startup-project src/KampusBul.API
dotnet ef database drop       --project src/KampusBul.DataAccess --startup-project src/KampusBul.API   # test verilerini silmek için
```

### 2. Ön yüz

```powershell
cd frontend
npm ci
npm run dev        # http://localhost:5173  (/api istekleri https://localhost:7256'ya vekillenir)
```

### 3. Testler

```powershell
cd backend;  dotnet test     # 151 test: kurallar, durum geçişleri, teslim akışı, kampüs güvenliği, bildir/engelle, ilan kapatma ve düzenleme, askıya alma, hesap silme, 60 gün, EXIF, kilitleme, şifre sıfırlama, renk/marka, güvenlik başlıkları, API
cd frontend; npm test        # 24 test: biçim yardımcıları, erişim yönlendirmesi, kayıt / şifre sıfırlama / hesap silme / ilan formları
```

Arka uç testleri bellek içi SQLite, sahte saat (`FakeTimeProvider`) ve sahte e-posta göndericiyle çalışır. Kullanılan tüm veriler uydurmadır.

---

## Docker ile çalıştırma

```powershell
copy .env.example .env      # Linux/macOS: cp .env.example .env
# .env içinde MSSQL_SA_PASSWORD, JWT_ANAHTAR ve (isteğe bağlı) YONETICI_* / SMTP_* değerlerini doldurun
docker compose up -d --build
```

| Servis | Açıklama |
|---|---|
| `db` | SQL Server 2022 (Express); veriler `db-veri` biriminde |
| `api` | KampüsBul API; migration'ları açılışta uygular, fotoğraflar ve veri koruma anahtarları `api-veri` biriminde |
| `web` | nginx: ön yüz + `/api` ters vekili. Adres: **http://localhost:8080** |

- **İlk yönetici:** `YONETICI_EPOSTA` ve `YONETICI_SIFRE` doluysa açılışta oluşturulur.
- **Ağ:** API'nin portu dışarı açılmaz; yalnızca nginx üzerinden erişilir.

## Azure'da yayın (önerilen: tek uygulama)

Azure for Students ile en basit ve ucuz yol, tek bir App Service ile Azure SQL'dir:

- API, derlenmiş ön yüzü kendi `wwwroot` klasöründen sunar.
- Adres tek, HTTPS otomatik, CORS gerekmez.
- Ön yüz yolları (`/ilanlar/5` gibi) `index.html`'e yönlenir; bilinmeyen `/api` yolları 404 döner.

```powershell
pwsh ./scripts/azure-paket.ps1      # ön yüz + testler + API (linux-x64) → ./yayin/kampusbul.zip
```

Adım adım kurulum (kaynak oluşturma, ayarlar, yükleme, kontrol listesi, proje sonu silme): **[docs/AZURE_YAYIN.md](docs/AZURE_YAYIN.md)**.

`.github/workflows/ci.yml` her push'ta ve PR'da şunları yapar: arka uç ve ön yüz testleri, NuGet ve npm güvenlik açığı denetimi (açık varsa derleme kırılır), ön yüz derlemesi ve yayın paketi. Azure'a yayın Actions sekmesinden elle tetiklenir ([AZURE_YAYIN.md, 8. bölüm](docs/AZURE_YAYIN.md#8-github-actions-ile-yayın-isteğe-bağlı)). Dependabot bağımlılıkları haftalık denetler.

### HTTPS (yayın)

- Uygulama HTTPS ile yayınlanmalıdır. Azure App Service'te "HTTPS Only" ayarını açın. Docker ile yayında `web` servisinin önüne TLS sonlandıran bir ters vekil koyun (ör. Caddy, Traefik, nginx + Let's Encrypt).
- API doğrudan yayınlanıyorsa `Https__Yonlendir=true` (varsayılan) HTTP isteklerini HTTPS'e yönlendirir; HSTS de üretimde açıktır.
- `TersVekil__Guven=true` yalnızca API'ye **sadece** ters vekil üzerinden erişilebildiğinde verilmelidir. Aksi hâlde istemciler `X-Forwarded-For` başlığıyla IP sahteleyerek hız sınırını atlatabilir.

---

## Yapılandırma

Gizli değerler **koda ve appsettings dosyalarına yazılmaz**. Ortam değişkeni ya da `dotnet user-secrets` kullanın; iç içe anahtarlarda `__` (çift alt çizgi) yazılır.

| Anahtar | Açıklama |
|---|---|
| `ConnectionStrings__Varsayilan` | SQL Server bağlantı dizesi |
| `Jwt__Anahtar` | JWT imzalama anahtarı (≥ 32 bayt) – **gizli** |
| `Jwt__SureDakika` | Token süresi (varsayılan 120) |
| `Uygulama__OnYuzAdresi` | E-posta bağlantılarının açılacağı adres |
| `Uygulama__IzinliEpostaAlanAdi` | Varsayılan `ogr.selcuk.edu.tr` |
| `Ilan__GecerlilikGun` / `Ilan__EslestirmeGunAraligi` | 60 / 3 (rehberdeki değerler) |
| `Ilan__MaksFotografSayisi` / `Ilan__MaksFotografBayt` | 3 / 5 MB |
| `Teslim__KodUzunlugu` / `MaksHataliDeneme` / `KodGecerlilikSaat` | 6 / 5 / 72 |
| `Eposta__Etkin`, `SmtpSunucu`, `Port`, `Guvenlik`, `KullaniciAdi`, `Sifre`, `GonderenAdres` | MailKit SMTP; `Sifre` **gizli** |
| `YoneticiTohum__Eposta` / `__Sifre` | İlk yönetici hesabı; `Sifre` **gizli** |
| `Cors__IzinliKaynaklar__0` | Ön yüz farklı kökendeyse izinli adres |
| `Veritabani__OtomatikMigration` | Açılışta migration uygula |
| `TersVekil__Guven` | Yalnızca ters vekil arkasında `true` |
| `HizSiniri__KimlikDakikaBasina` | Kayıt/giriş/şifre sıfırlama uç noktalarına IP başına dakikalık istek sınırı (varsayılan 30; kampüs ağında öğrenciler aynı IP'yi paylaştığı için düşük tutulmamalı) |
| `Swagger__Etkin` | Üretimde Swagger arayüzünü aç (varsayılan kapalı) |

---

## Güvenlik, KVKK ve etik

| Gereksinim | Uygulama |
|---|---|
| Yalnızca öğrenciler | Kayıt `@ogr.selcuk.edu.tr` ile (alt alan adları reddedilir); e-posta doğrulaması zorunlu |
| Şifre | ASP.NET Core Identity (PBKDF2 özet); en az 8 karakter, büyük/küçük harf + rakam |
| Giriş denemesi sınırı | 5 hatalı denemede hesap 15 dk kilitlenir; kimlik uç noktalarına IP başına 30 istek/dk (ayarlanabilir) |
| Şifre sıfırlama | E-postaya tek kullanımlık, 24 saat geçerli bağlantı; yanıt hesabın var olup olmadığını belli etmez; sıfırlama hesap kilidini açar |
| Buluşma güvenliği | Karşı tarafı yöneticiye bildirme, eşleşmeyi engelleme; değerli eşyada kampüs güvenliğine bırakma seçeneği |
| Yetki | JWT + rol (`Ogrenci`, `Yonetici`); varsayılan politika: her uç nokta oturum ister |
| SQL enjeksiyonu | Tüm sorgular EF Core LINQ (parametreli); ham SQL yok |
| Girdi doğrulama | DataAnnotations (Türkçe iletiler) + iş katmanı kuralları; hatalar RFC 7807 ProblemDetails |
| Fotoğraf | Gerçek tür imzadan okunur (JPEG/PNG/WEBP), ≤ 5 MB, ≤ 40 MP; EXIF yönü uygulanır, yeniden JPEG kodlanır; **EXIF/GPS, XMP, ICC silinir**; web kökü dışında saklanır, yalnızca oturumla sunulur |
| Gizli ayrıntı | Hiçbir liste/detay DTO'sunda yok (testle denetlenir); yalnızca bulan kişiye ayrı uç noktadan |
| Teslim kodu | Kriptografik rastgele 6 hane; tuzlu SHA-256 özeti saklanır; tek kullanımlık; 72 saat; 5 hatada iptal |
| Telefon numarası | Toplanmaz (Identity'nin telefon kolonları veritabanına eşlenmez); ilan ve mesajlarda numara benzeri diziler otomatik gizlenir |
| Uygunsuz ilan | "Uygunsuz ilan bildir" → yönetici incelemesi; yayından kaldırma / yeniden yayınlama |
| KVKK | Kayıtta aydınlatma metni + açık onay (onay tarihi ve metin sürümü saklanır) |
| Öğrenci projesi notu | Her sayfanın alt bilgisinde ve her e-postada |
| HTTP başlıkları | `nosniff`, `X-Frame-Options: DENY`, CSP, `Referrer-Policy`, üretimde HSTS |

### Erişilebilirlik (WCAG 2.1)

- "Ana içeriğe geç" bağlantısı var; sayfa değişince odak başlığa taşınır.
- Klavye odağı her zaman görünür; dokunmatik hedefler en az 44 px.
- Her form alanının etiketi var; hatalar `aria-invalid` ve `aria-describedby` ile alana bağlanır, uyarılar `role=alert/status` ile duyurulur.
- Durum rozetleri her zaman metin içerir; bilgi yalnızca renkle verilmez.
- Grafiklerin her biri tablo olarak da görüntülenebilir.
- Renk karşıtlığı AA düzeyinde; `prefers-reduced-motion` desteklenir.

---

## Kararlar ve notlar

- **Fotoğraf kütüphanesi:** Fotoğraf işleme için **SkiaSharp** (MIT) kullanıldı. ImageSharp 3.1.x sürümlerinde yüksek önemde güvenlik açıkları var, 3.2+ sürümleri ise Release derlemesi için lisans anahtarı istiyor.
- **npm sürümleri:** Tedarik zinciri riskine karşı en az iki haftalık sürümler seçildi ve tam sürüme sabitlendi (`save-exact`). Kurulumda `npm audit` 0 açık gösterdi.
- **Konum listesi:** Seed'deki konum listesi pilot alan için **örnektir** (`TohumVerisi.cs`). Gerçek bina ve alan adlarıyla güncelleyip yeni bir migration üretin.
- **KVKK metni:** `/kvkk` sayfasındaki aydınlatma metni bir **şablondur**; ekip ve danışman gözden geçirmeden yayına alınmamalıdır.
- **Oturum saklama:** JWT tarayıcıda `localStorage`'da tutulur ve 2 saat geçerlidir. XSS riskine karşı CSP uygulanır.
- **Lisans:** MIT (bkz. [LICENSE](LICENSE)).
