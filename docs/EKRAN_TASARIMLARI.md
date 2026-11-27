# Ekran tasarımları

Uygulama planının 3–4. haftasında Figma ile ekran taslakları hazırlanması öngörülmüştü. Ayrı bir Figma taslağı hazırlanmadı; tasarım doğrudan kodda, mobil öncelikli olarak yapıldı. Bu belge, plandaki maddenin yerine uygulamanın çalışan ekranlarını gösterir.

- **Görüntülerin kaynağı:** Kasım 2026'da, yerel test ortamında, uydurma örnek verilerle alındı. "Örnek Öğrenci" hesapları ve eşya fotoğrafı yerine kullanılan çizimler gerçek değildir.
- **Boyutlar:** Telefon görüntüleri 390 piksel genişliğindeki ekranda (yaygın akıllı telefon boyutu), masaüstü görüntüleri 1440 piksel genişliğinde alındı.

## Tasarım ilkeleri

| İlke | Uygulamadaki karşılığı |
|---|---|
| Mobil öncelikli | Bütün sayfalar telefonda tek sütun; menü dar ekranda açılır düğmeye dönüşür. |
| Az adım, sade form | Kategori ve konum listeden seçilir; tarih seçici; zorunlu alanlar formda belirtilir. |
| Erişilebilirlik (WCAG 2.1 AA) | Yeterli renk karşıtlığı, klavyeyle gezinme, ekran okuyucu etiketleri; durumlar renkle değil yazıyla da gösterilir. |
| Güven veren dil | Her sayfanın altında "resmî üniversite hizmeti değildir" notu ve güvenli buluşma uyarısı. |
| Tutarlı renkler | Mavi gezinme çubuğu ve ana düğmeler; yeşil "Bulunan eşya", sarı uyarı/gizli bilgi kutuları. |

## 1. Giriş ve kayıt

| Giriş | Kayıt |
|---|---|
| <img src="gorseller/ekranlar/01-giris.png" width="260" alt="Giriş ekranı: öğrenci e-postası ve şifre alanları"> | <img src="gorseller/ekranlar/02-kayit.png" width="260" alt="Kayıt ekranı: öğrenci numarası, ad, soyad, öğrenci e-postası ve şifre alanları"> |
| Öğrenci e-postası ve şifreyle giriş. 5 hatalı denemede hesap 15 dakika kilitlenir. | Yalnızca `@ogr.selcuk.edu.tr` adresiyle kayıt; telefon numarası istenmez; KVKK onayı zorunlu. |

## 2. İlanlar

<img src="gorseller/ekranlar/03-ilan-listesi-masaustu.png" width="760" alt="Masaüstünde ilan listesi: filtreler ve fotoğraflı ilan kartları">

| İlan listesi (telefon) | İlanlarım |
|---|---|
| <img src="gorseller/ekranlar/04-ilan-listesi-mobil.png" width="260" alt="Telefonda ilan listesi ve filtreler"> | <img src="gorseller/ekranlar/15-ilanlarim.png" width="260" alt="Kullanıcının kendi ilanları"> |
| Anahtar kelime, tür, kategori, konum ve tarihle arama. | Kullanıcının kendi ilanları ve durumları. |

## 3. İlan verme

| Tür ve açıklama | Gizli bilgi ve fotoğraf | Yayındaki ilan |
|---|---|---|
| <img src="gorseller/ekranlar/05-ilan-ver.png" width="240" alt="İlan ver formu üst kısmı"> | <img src="gorseller/ekranlar/06-ilan-ver-gizli-bilgi.png" width="240" alt="Gizli ayırt edici bilgi kutusu ve fotoğraf önizlemesi"> | <img src="gorseller/ekranlar/07-ilan-detayi.png" width="240" alt="İlan detay sayfası"> |
| "Eşyamı kaybettim" ya da "Bir eşya buldum"; isteğe bağlı renk ve marka. | Bulunan eşyada gizli bilgi ve fotoğraf zorunlu; fotoğrafın konum bilgisi sunucuda silinir. | Gizli bilgi ilanda görünmez; başkaları "Bu benim" diyebilir. |

## 4. Eşleşmeden teslime

| 1. Eşleşme önerisi | 2. Sahiplik kararı | 3. Mesajlaşma |
|---|---|---|
| <img src="gorseller/ekranlar/08-eslesme-onerisi.png" width="240" alt="Eşleşme önerisi ve Bu benim tarif kutusu"> | <img src="gorseller/ekranlar/09-sahiplik-karari.png" width="240" alt="Bulan kişinin karar ekranı"> | <img src="gorseller/ekranlar/10-mesajlasma.png" width="240" alt="Site içi mesajlaşma"> |
| Kaybeden "Bu benim" der ve eşyayı tarif eder. | Bulan, tarifi gizli bilgiyle karşılaştırıp onaylar ya da reddeder. | Telefon numarası paylaşmadan buluşma ayarlanır. |

| 4. Teslim kodu | 5. Kod girişi | 6. Teslim edildi |
|---|---|---|
| <img src="gorseller/ekranlar/11-teslim-kodu.png" width="240" alt="Tek kullanımlık teslim kodu"> | <img src="gorseller/ekranlar/12-kod-girisi.png" width="240" alt="Bulan kişinin ad kontrolü ve kod girişi"> | <img src="gorseller/ekranlar/13-teslim-edildi.png" width="240" alt="Teslim edildi durumu"> |
| Kaybedene tek kullanımlık kod verilir. | Bulan, öğrenci kartındaki adı kontrol edip kodu girer. | Bütün adımlar tamamlanır, teslim kayda geçer. |

## 5. Bildirimler, hesap ve yardım

| Bildirimler | Hesabım | Nasıl kullanılır? |
|---|---|---|
| <img src="gorseller/ekranlar/14-bildirimler.png" width="240" alt="Bildirim listesi"> | <img src="gorseller/ekranlar/16-hesabim.png" width="240" alt="Hesap bilgileri ve hesabı silme"> | <img src="gorseller/ekranlar/17-nasil-kullanilir.png" width="240" alt="Adım adım kullanım rehberi"> |
| Önemli bildirimler e-postayla da gider. | Profil bilgileri ve KVKK gereği hesabı silme. | Kayıt, kaybetme, bulma, teslim ve güvenlik adımları. |

## 6. Yönetici

<img src="gorseller/ekranlar/18-yonetici-paneli.png" width="760" alt="Yönetici paneli: etki ölçütü kartları ve grafikler">

Etki ölçütleri (sahibine ulaşma oranı, ortalama teslim süresi, kayıtlı öğrenci, ilan sayısı) ve hedefleri; ilan denetimi, kullanıcı bildirimleri ve hesaplar sekmeleri.

<img src="gorseller/ekranlar/19-qr-afis.png" width="760" alt="Yazdırılabilir QR kodlu duyuru afişi">

Pilot duyurusu için yazdırılabilir QR kodlu afiş. Görüntüde QR kod test ortamının adresini (`localhost`) gösteriyor; yayında sitenin gerçek adresini kendiliğinden kullanır.
