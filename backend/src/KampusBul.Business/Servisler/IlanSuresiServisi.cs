using KampusBul.Business.Kurallar;
using KampusBul.DataAccess.Depolar;
using KampusBul.Entity.Enumlar;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KampusBul.Business.Servisler;

public interface IIlanSuresiServisi
{
    /// <summary>
    /// 60 günü dolan ve hâlâ Açık / Eşleşme Bulundu durumundaki ilanları "Süresi Doldu" yapar,
    /// açık eşleşmeleri kapatır ve bulan kişiye eşyayı kampüs güvenliğine veya kolluğa
    /// teslim edebileceğini hatırlatır. Sahipliği doğrulanmış (teslim bekleyen) ilanlara dokunmaz.
    /// </summary>
    Task<int> SuresiDolanlariKapatAsync(CancellationToken ct = default);
}

public sealed class IlanSuresiServisi : IIlanSuresiServisi
{
    private const int PartiBoyutu = 100;

    private readonly IUnitOfWork _uow;
    private readonly IBildirimServisi _bildirim;
    private readonly TimeProvider _saat;
    private readonly IlanAyarlari _ayar;
    private readonly ILogger<IlanSuresiServisi> _log;

    public IlanSuresiServisi(IUnitOfWork uow, IBildirimServisi bildirim, TimeProvider saat,
        IOptions<IlanAyarlari> ayar, ILogger<IlanSuresiServisi> log)
    {
        _uow = uow;
        _bildirim = bildirim;
        _saat = saat;
        _ayar = ayar.Value;
        _log = log;
    }

    public async Task<int> SuresiDolanlariKapatAsync(CancellationToken ct = default)
    {
        var simdi = _saat.GetUtcNow().UtcDateTime;
        var esik = simdi.AddDays(-_ayar.GecerlilikGun);
        var toplam = 0;

        while (!ct.IsCancellationRequested)
        {
            var ilanlar = await _uow.Esyalar.SuresiDolanlariGetirAsync(esik, PartiBoyutu, ct);
            if (ilanlar.Count == 0) break;

            await using var islem = await _uow.IslemBaslatAsync(ct);
            foreach (var ilan in ilanlar)
            {
                DurumMakinesi.GecisYap(ilan, EsyaDurumu.SuresiDoldu, simdi);

                var acik = await _uow.Eslesmeler.Sorgu()
                    .Where(e => (e.BulunanEsyaId == ilan.Id || e.KayipEsyaId == ilan.Id)
                                && EslesmeRepository.AcikDurumlar.Contains(e.Durum))
                    .ToListAsync(ct);
                foreach (var e in acik)
                {
                    // Kayıp ilanın süresi dolsa da, kaybedenin bulunan eşya üzerindeki talebi geçerli kalır.
                    if (ilan.Tur == EsyaTuru.Kayip && e.Durum != EslesmeDurumu.Onerildi) continue;
                    DurumMakinesi.GecisYap(e, EslesmeDurumu.Iptal, simdi);
                    if (ilan.Tur == EsyaTuru.Bulunan && e.Durum == EslesmeDurumu.Iptal)
                    {
                        await _bildirim.EkleAsync(e.KaybedenKullaniciId, BildirimTuru.SuresiDoldu,
                            "İlanın süresi doldu", $"\"{ilan.Baslik}\" ilanının süresi doldu; açık eşleşmeniz kapatıldı.",
                            esya: ilan, eslesme: e, ct: ct);
                    }
                }

                if (ilan.Tur == EsyaTuru.Bulunan)
                {
                    await _bildirim.EkleAsync(ilan.KullaniciId, BildirimTuru.SuresiDoldu,
                        "Bulduğunuz eşyanın ilan süresi doldu",
                        $"\"{ilan.Baslik}\" için {_ayar.GecerlilikGun} gün içinde sahibi çıkmadı ve ilan kapatıldı. " +
                        (ilan.GuvenligeBirakildi
                            ? "Eşya kampüs güvenlik biriminde kalmaya devam eder; ilgilenmeniz gerekmez."
                            : "Eşyayı kampüs güvenlik birimine ya da en yakın kolluk birimine teslim edebilirsiniz."),
                        esya: ilan, ct: ct);
                }
                else
                {
                    await _bildirim.EkleAsync(ilan.KullaniciId, BildirimTuru.SuresiDoldu,
                        "Kayıp ilanınızın süresi doldu",
                        $"\"{ilan.Baslik}\" ilanınız {_ayar.GecerlilikGun} gün dolduğu için kapatıldı. Gerekirse yeni bir ilan verebilirsiniz.",
                        esya: ilan, ct: ct);
                }
            }

            await _uow.KaydetAsync(ct);
            await islem.CommitAsync(ct);
            toplam += ilanlar.Count;
            if (ilanlar.Count < PartiBoyutu) break;
        }

        if (toplam > 0) _log.LogInformation("{Adet} ilanın süresi doldu.", toplam);
        return toplam;
    }
}
