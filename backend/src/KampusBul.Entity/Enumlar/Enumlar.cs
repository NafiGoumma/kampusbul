namespace KampusBul.Entity.Enumlar;

/// <summary>İlanın türü: kaybedilen ya da bulunan eşya.</summary>
public enum EsyaTuru
{
    Kayip = 1,
    Bulunan = 2
}

/// <summary>
/// İlan durum akışı (rehber, Bölüm 3):
/// Kayıp / Bulundu Kaydı (Acik) → Eşleşme Bulundu → Sahiplik Doğrulandı → Teslim Edildi.
/// 60 gün içinde sahibi çıkmazsa → Süresi Doldu.
/// Ek (ekip kararı): ilan sahibi Açık / Eşleşme Bulundu durumundaki ilanını kapatabilir → Kapatıldı.
/// </summary>
public enum EsyaDurumu
{
    /// <summary>"Kayıp" ya da "Bulundu" kaydı; henüz eşleşme yok.</summary>
    Acik = 1,
    EslesmeBulundu = 2,
    SahiplikDogrulandi = 3,
    TeslimEdildi = 4,
    SuresiDoldu = 5,
    /// <summary>İlan sahibi kapattı (ör. eşyasını kendisi buldu). Son durumdur.</summary>
    Kapatildi = 6
}

/// <summary>Bir kayıp ilan / bulunan eşya eşleşmesinin (veya "Bu benim" talebinin) durumu.</summary>
public enum EslesmeDurumu
{
    /// <summary>Sistem kuralla eşleştirdi (aynı kategori + konum + ±3 gün); kaybeden henüz talep etmedi.</summary>
    Onerildi = 1,
    /// <summary>Kaybeden "Bu benim" dedi ve gizli ayrıntıyı tarif etti; bulanın kararı bekleniyor.</summary>
    TalepEdildi = 2,
    /// <summary>Bulan kişi tarifi onayladı (sahiplik doğrulandı); teslim bekleniyor.</summary>
    Onaylandi = 3,
    Reddedildi = 4,
    TeslimEdildi = 5,
    Iptal = 6
}

public enum EslesmeKaynagi
{
    /// <summary>Eşleştirme kuralıyla otomatik oluşturuldu.</summary>
    Otomatik = 1,
    /// <summary>Kaybeden kişi ilan detayından doğrudan "Bu benim" talebi açtı.</summary>
    SahiplikTalebi = 2
}

public enum BildirimTuru
{
    EslesmeBulundu = 1,
    SahiplikTalebi = 2,
    TalepOnaylandi = 3,
    TalepReddedildi = 4,
    EslesmeIptal = 5,
    YeniMesaj = 6,
    TeslimEdildi = 7,
    SuresiDoldu = 8,
    UygunsuzIlanBildirimi = 9,
    IlanKaldirildi = 10,
    Sistem = 11,
    /// <summary>Eşleşmedeki karşı tarafın yöneticiye bildirilmesi (buluşmada güvenlik / anlaşmazlık).</summary>
    KullaniciBildirimi = 12,
    /// <summary>Bulunan eşya kampüs güvenlik birimine bırakıldı.</summary>
    GuvenligeBirakildi = 13
}

/// <summary>Bildirime bağlı e-postanın gönderim durumu (giden kutusu / outbox).</summary>
public enum EpostaDurumu
{
    Gerekmiyor = 0,
    Bekliyor = 1,
    Gonderildi = 2,
    Basarisiz = 3
}
