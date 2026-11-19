using KampusBul.Business.Kurallar;
using KampusBul.DataAccess.Depolar;
using KampusBul.Entity;
using KampusBul.Entity.Enumlar;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace KampusBul.Business.Servisler;

public interface IEslestirmeServisi
{
    /// <summary>
    /// Kaydedilmiş yeni bir ilan için eşleşme adaylarını bulur, "Önerildi" eşleşmeleri oluşturur,
    /// ilan durumlarını "Eşleşme Bulundu" yapar ve kaybedene site içi + e-posta bildirimi gönderir.
    /// </summary>
    Task<IReadOnlyList<Eslesme>> EslestirAsync(Esya yeniEsya, CancellationToken ct = default);
}

public sealed class EslestirmeServisi : IEslestirmeServisi
{
    private readonly IUnitOfWork _uow;
    private readonly IBildirimServisi _bildirim;
    private readonly TimeProvider _saat;
    private readonly IlanAyarlari _ayar;

    public EslestirmeServisi(IUnitOfWork uow, IBildirimServisi bildirim, TimeProvider saat, IOptions<IlanAyarlari> ayar)
    {
        _uow = uow;
        _bildirim = bildirim;
        _saat = saat;
        _ayar = ayar.Value;
    }

    public async Task<IReadOnlyList<Eslesme>> EslestirAsync(Esya yeniEsya, CancellationToken ct = default)
    {
        if (yeniEsya.Id <= 0) throw new InvalidOperationException("Eşleştirmeden önce ilan kaydedilmelidir.");
        if (!EslestirmeKurali.EtkinMi(yeniEsya)) return [];

        var simdi = _saat.GetUtcNow().UtcDateTime;
        var adaylar = (await _uow.Esyalar.EslesmeAdaylariniGetirAsync(yeniEsya, _ayar.EslestirmeGunAraligi, ct))
            .Where(a => EslestirmeKurali.EslesirMi(yeniEsya, a, _ayar.EslestirmeGunAraligi))
            .ToList();
        if (adaylar.Count == 0) return [];

        var olusan = new List<Eslesme>();
        foreach (var aday in adaylar)
        {
            var (bulunan, kayip) = yeniEsya.Tur == EsyaTuru.Bulunan ? (yeniEsya, aday) : (aday, yeniEsya);

            // Aynı çift için daha önce (hangi durumda olursa olsun) eşleşme varsa yeniden önerme;
            // kaybedenin bu eşya için zaten açık bir talebi varsa da yeni öneri açma.
            var varMi = await _uow.Eslesmeler.SorguIzlemesiz().AnyAsync(e =>
                e.BulunanEsyaId == bulunan.Id &&
                (e.KayipEsyaId == kayip.Id ||
                 (e.KaybedenKullaniciId == kayip.KullaniciId && EslesmeRepository.AcikDurumlar.Contains(e.Durum))), ct);
            if (varMi) continue;

            var eslesme = new Eslesme
            {
                BulunanEsyaId = bulunan.Id,
                KayipEsyaId = kayip.Id,
                KaybedenKullaniciId = kayip.KullaniciId,
                Kaynak = EslesmeKaynagi.Otomatik,
                Durum = EslesmeDurumu.Onerildi,
                OlusturmaTarihi = simdi
            };
            await _uow.Eslesmeler.EkleAsync(eslesme, ct);
            olusan.Add(eslesme);

            DurumMakinesi.GecisYap(bulunan, EsyaDurumu.EslesmeBulundu, simdi);
            DurumMakinesi.GecisYap(kayip, EsyaDurumu.EslesmeBulundu, simdi);

            await _bildirim.EkleAsync(kayip.KullaniciId, BildirimTuru.EslesmeBulundu,
                "Kayıp ilanınızla eşleşen bir eşya bulundu",
                $"\"{kayip.Baslik}\" ilanınız, aynı kategori ve konumda bulunan bir eşyayla eşleşti. " +
                "Eşya sizinse ilan detayından \"Bu benim\" diyerek yalnızca sahibinin bilebileceği bir ayrıntıyı tarif edin.",
                esya: bulunan, eslesme: eslesme, ct: ct);
        }

        await _uow.KaydetAsync(ct);
        return olusan;
    }
}
