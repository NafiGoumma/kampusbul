# KampüsBul veritabanı (ER diyagramı)

Veritabanı, rehberde belirtilen 9 tablodan oluşur. EF Core Code-First ile üretilir ve şema `backend/src/KampusBul.DataAccess/Migrations` klasöründeki migration'larla güncellenir. Kimlik ve rol tabloları (ASP.NET Core Identity) bu 9 tabloya dahil değildir.

![ER diyagramı](gorseller/er-diyagrami.png)

> Görsel, aşağıdaki Mermaid diyagramından üretilir. Şema değişince ikisini birlikte güncelleyin:
> `npx -p @mermaid-js/mermaid-cli mmdc -i er.mmd -o docs/gorseller/er-diyagrami.png -b white -s 1.4`

```mermaid
erDiagram
    Kullanicilar ||--o{ Esyalar : "ilan verir"
    Kategoriler ||--o{ Esyalar : "sınıflandırır"
    Konumlar ||--o{ Esyalar : "yer"
    Esyalar ||--o{ EsyaFotograflari : "fotoğraf"
    Esyalar ||--o{ Eslesmeler : "bulunan eşya"
    Esyalar |o--o{ Eslesmeler : "kayıp eşya (isteğe bağlı)"
    Kullanicilar ||--o{ Eslesmeler : "kaybeden / talep eden"
    Eslesmeler ||--o{ Mesajlar : "konuşma"
    Kullanicilar ||--o{ Mesajlar : "gönderen / alıcı"
    Eslesmeler ||--o| TeslimKayitlari : "teslim"
    Kullanicilar ||--o{ TeslimKayitlari : "teslim eden / alan"
    Kullanicilar ||--o{ Bildirimler : "alıcı"
    Esyalar |o--o{ Bildirimler : "ilgili ilan"
    Eslesmeler |o--o{ Bildirimler : "ilgili eşleşme"

    Kullanicilar {
        int Id PK
        string OgrenciNo UK
        string Email "yalnızca @ogr.selcuk.edu.tr"
        string Ad
        string Soyad
        datetime KvkkOnayTarihi
        string KvkkMetinSurumu
        bool AskiyaAlindi
        datetime SilinmeTarihi "hesap silinince anonimleştirilir"
    }
    Kategoriler {
        int Id PK
        string Ad
        int Sira
        bool Aktif
    }
    Konumlar {
        int Id PK
        string Ad
        int Sira
        bool Aktif
    }
    Esyalar {
        int Id PK
        int Tur "Kayıp / Bulunan"
        string Baslik
        string Aciklama
        string Renk "isteğe bağlı"
        string Marka "isteğe bağlı"
        int KategoriId FK
        int KonumId FK
        double Enlem "isteğe bağlı, harita pini"
        double Boylam "isteğe bağlı, harita pini"
        date OlayTarihi
        int Durum "Açık, Eşleşme Bulundu, Sahiplik Doğrulandı, Teslim Edildi, Süresi Doldu, Kapatıldı"
        string GizliAyrinti "hiçbir listede gösterilmez"
        int KullaniciId FK
        bool GuvenligeBirakildi
        int SikayetSayisi
        bool YayindanKaldirildi
        datetime OlusturmaTarihi
        datetime GuncellemeTarihi "ilan düzenlenince"
    }
    EsyaFotograflari {
        int Id PK
        int EsyaId FK
        string DosyaAdi "rastgele ad, EXIF silinmiş"
        long BoyutBayt
        int Sira
    }
    Eslesmeler {
        int Id PK
        int BulunanEsyaId FK
        int KayipEsyaId FK "boş olabilir"
        int KaybedenKullaniciId FK
        int Kaynak "Otomatik / SahiplikTalebi"
        int Durum
        string TalepAciklamasi
        int EngelleyenKullaniciId
        datetime OlusturmaTarihi
    }
    Mesajlar {
        int Id PK
        int EslesmeId FK
        int GonderenKullaniciId FK
        int AliciKullaniciId FK
        string Icerik "telefon numarası maskelenir"
        datetime GonderimTarihi
        datetime OkunmaTarihi
    }
    TeslimKayitlari {
        int Id PK
        int EslesmeId FK "tekil"
        int TeslimEdenKullaniciId FK
        int TeslimAlanKullaniciId FK
        string KodOzeti "tek kullanımlık kodun tuzlu özeti"
        int HataliDenemeSayisi
        bool KodKullanildi
        bool GuvenlikBirimindenAlindi
        datetime TeslimTarihi
    }
    Bildirimler {
        int Id PK
        int KullaniciId FK
        int Tur "eşleşme, talep, şikâyet, kullanıcı bildirimi..."
        string Baslik
        string Icerik
        int IlgiliEsyaId FK
        int IlgiliEslesmeId FK
        int GonderenKullaniciId FK
        bool Okundu
        int EpostaDurumu "e-posta kuyruğu"
    }
```

## Tablolar

| Tablo | Ne tutar | Notlar |
|---|---|---|
| Kullanicilar | Öğrenci ve yönetici hesapları | Telefon numarası alanı kullanılmaz. Hesap silinince ad, e-posta ve öğrenci no anonimleştirilir. |
| Kategoriler | Eşya kategorileri (16 adet) | Tohum verisi; `Aktif` ile gizlenebilir. |
| Konumlar | Kampüs konumları (15 adet) | Pilot alanın gerçek listesi (`GercekKonumListesi` migration'ı); kaynaklar ve yerinde doğrulama soruları [KONUMLAR.md](KONUMLAR.md) içinde. Kullanılmayan konum silinmez, `Aktif=false` yapılır. |
| Esyalar | Kayıp ve bulunan ilanları | Durum geçişleri yalnızca `DurumMakinesi` üzerinden yapılır. `GizliAyrinti` hiçbir liste/detay DTO'suna girmez. `Enlem`/`Boylam` isteğe bağlı harita pinidir (`KonumPini` migration'ı): yalnızca gösterim içindir, eşleştirmede kullanılmaz; ikisi birlikte gönderilmezse kaydedilmez. Hesap silinince bunlar da temizlenir. İlan sahibi başlık, açıklama, renk/marka, gizli ayrıntı ve harita pinini düzenleyebilir (`GuncellemeTarihi`); tür, kategori, konum ve olay tarihi eşleştirmeyi etkilediği için değişmez. |
| EsyaFotograflari | İlan fotoğrafları | Dosya diskte durur; yeniden kodlanır, EXIF/konum silinir. |
| Eslesmeler | Otomatik eşleşme önerileri ve sahiplik talepleri | Eşleşme kuralı: aynı kategori + aynı konum + ±3 gün. |
| Mesajlar | Eşleşme içi mesajlaşma | Yalnızca eşleşmenin iki tarafı görür. |
| TeslimKayitlari | Teslim kodu ve teslim bilgisi | Kod tek kullanımlıktır; veritabanında yalnızca özeti tutulur. |
| Bildirimler | Site içi bildirimler, e-posta kuyruğu, şikâyetler | Uygunsuz ilan ve kullanıcı bildirimleri de burada tutulur (9 tablo sınırı). |

Ana ilişkiler (kullanıcı, kategori, konum, ilan ve eşleşme bağlantıları) `Restrict` ile korunur. Yalnızca bir kayda tamamen bağlı alt kayıtlar `Cascade` ile birlikte silinir: ilan → fotoğraflar, eşleşme → mesajlar ve teslim kaydı, kullanıcı → bildirimleri. Uygulama ilanları ve eşleşmeleri fiziksel olarak silmez; durum alanlarıyla kapatır. Hesap silme de kaydı silmez, anonimleştirir.
