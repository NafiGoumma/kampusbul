# Konum listesi (pilot alan: Teknoloji Fakültesi)

İlan verirken seçilen konumlar `backend/src/KampusBul.DataAccess/Tohum/TohumVerisi.cs` dosyasındadır ve `GercekKonumListesi` migration'ı ile veritabanına yazılır.

## Liste

| Sıra | Konum | Dayanak |
|---|---|---|
| 1 | Teknoloji Fakültesi – Giriş ve Fuaye (A ve B Blok) | Fakülte A blok (6250 m²) ve B blok (4600 m²) olmak üzere iki binadan oluşur [1] |
| 2 | Teknoloji Fakültesi – Derslikler | 19 sınıf [1] |
| 3 | Teknoloji Fakültesi – Seminer ve Toplantı Salonları | 6 seminer/toplantı salonu [1] |
| 4 | Teknoloji Fakültesi – Bilgisayar Laboratuvarları | 3 bilgisayar laboratuvarı [1] |
| 5 | Teknoloji Fakültesi – Diğer Laboratuvarlar | 13 diğer laboratuvar ve merkez laboratuvar [1] |
| 6 | Teknoloji Fakültesi – Kantinler | Fakülte sınırlarında iki kantin (toplam 400 m²) [1] |
| 7 | Teknoloji Fakültesi – Koridor ve Merdivenler | Ortak alan |
| 8 | Teknoloji Fakültesi – Bahçe ve Otopark | Ortak alan |
| 9 | Diğer Fakülte Binaları | Pilot dışındaki fakültelerde bulunan eşyalar için |
| 10 | Merkez Kütüphane | Fakülte öğrencileri Merkez Kütüphane'yi kullanır [1][2] |
| 11 | Merkezi Kafeterya (Yemekhane) | Kampüsün merkezindeki kafeterya binası; yemek hizmetleri merkezi tesislerde verilir [1][3] |
| 12 | Spor Tesisleri | Spor hizmetleri SKS'ye bağlı merkezi tesislerde verilir [1][4] |
| 13 | Kampüs İçi Tramvay Durakları | Tramvay hattı kampüsün içinden geçer ve fakülte duraklarında durur [5] |
| 14 | Kampüs İçi – Yollar ve Yeşil Alanlar | Ortak alan |
| 15 | Kampüs İçi – Diğer | Listede olmayan her yer |

## Neden bu kadar ayrıntı?

Eşleştirme kuralı **aynı kategori + aynı konum + ±3 gün** şartını arar. Konumlar çok ince bölünürse (ör. "A Blok 2. kat, 204 numaralı derslik"), eşyayı kaybeden öğrenci tam yeri bilmediğinde bulanla farklı konum seçer ve eşleşme kaçar. Bu yüzden liste bilerek alan türüne göre kurulmuştur. Ayrıntı (kat, oda numarası) ilan açıklamasına yazılır.

## Pilot öncesi yerinde doğrulama

Kaynaklar kamuya açık belgelerdir; isimler yerinde kontrol edilmelidir:

- [ ] Kantinlerin ikisi de hâlâ açık mı, öğrenciler onlara nasıl diyor?
- [ ] Merkezi Kafeterya'nın öğrenciler arasındaki adı (ör. "yemekhane") listeyle uyumlu mu?
- [ ] Teknoloji Fakültesi'nin en yakın tramvay durağının güncel adı nedir? Kaynaklarda "Fen Fakültesi" / "Fen-Edebiyat Fakültesi" olarak geçiyor; hat ve durak adları zaman içinde değişmiş [5].
- [ ] Amfi var mı? Stratejik planda "derslik ve amfi sayısında artış" hedef olarak geçiyor [1]; varsa "Derslikler" konumunun adı "Derslikler ve Amfiler" yapılabilir.
- [ ] Fakültede çalışma salonu var mı? Varsa ayrı konum olarak eklenebilir.

## Listeyi değiştirme

1. `TohumVerisi.Konumlar` dizisini düzenleyin. **Var olan Id'leri değiştirmeyin**: ilanlar bu Id'lere bağlıdır. Kullanılmayacak bir konumu diziden silmeyin, pasifleştirin (`Konumlar` tablosunda `Aktif = 0`; pasif konumlar ilan formunda görünmez). Yeni konuma yeni Id verin.
2. Yeni migration üretin: `dotnet ef migrations add KonumGuncelleme -p src/KampusBul.DataAccess -s src/KampusBul.API` (`backend` klasöründe).
3. Testleri çalıştırın: `dotnet test`.

## Kaynaklar

1. Selçuk Üniversitesi Teknoloji Fakültesi, *2024–2028 Stratejik Plan*, "3.6. Fiziki Kaynak Analizi" (Tablo 15) – [selcuk.edu.tr](https://www.selcuk.edu.tr/contents/teknoloji/icerik/55869/stratejik_plan_24-28_638461171181957877.pdf)
2. "Kampüs kütüphanesi 24 saat hizmet verecek", Mynet – [mynet.com](https://www.mynet.com/kampus-kutuphanesi-24-saat-hizmet-verecek-180100842357)
3. "Selçuk'un merkezi kafeteryası tamamlanıyor", Mynet – [mynet.com](https://www.mynet.com/selcukun-merkezi-kafeteryasi-tamamlaniyor-180101701830)
4. "Selçuk Üniversitesi nerede? Selçuk Üniversitesi kampüsleri", Türkiye Gazetesi – [turkiyegazetesi.com.tr](https://www.turkiyegazetesi.com.tr/haberler/selcuk-universitesi-nerede-selcuk-universitesi-kampusleri-1135420)
5. "Konya tramvay durakları", CNN Türk – [cnnturk.com](https://www.cnnturk.com/ajanda/konya-tramvay-duraklari-konya-tramvay-durak-isimleri-konya-tramvay-guzergahi-2329187); Konya Tram – [Wikipedia](https://en.wikipedia.org/wiki/Konya_Tram)
