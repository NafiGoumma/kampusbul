using KampusBul.Business.Altyapi;
using KampusBul.Business.Dtolar;
using KampusBul.Business.Kurallar;
using KampusBul.DataAccess.Depolar;
using KampusBul.Entity;
using KampusBul.Entity.Enumlar;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace KampusBul.Business.Servisler;

/// <summary>
/// Her istekte JWT doğrulandıktan sonra hesabın hâlâ etkin olduğunu (askıda / silinmiş değil) denetler.
/// 30 saniyelik önbellek kullanır; askıya alma ve silmede önbellek hemen temizlenir.
/// </summary>
public interface IHesapDurumu
{
    Task<bool> EtkinMiAsync(int kullaniciId, CancellationToken ct = default);
    void Unut(int kullaniciId);
}

public sealed class HesapDurumu : IHesapDurumu
{
    private static readonly TimeSpan Sure = TimeSpan.FromSeconds(30);
    private readonly IMemoryCache _onbellek;
    private readonly IUnitOfWork _uow;

    public HesapDurumu(IMemoryCache onbellek, IUnitOfWork uow)
    {
        _onbellek = onbellek;
        _uow = uow;
    }

    private static string Anahtar(int id) => $"hesap-etkin:{id}";

    public async Task<bool> EtkinMiAsync(int kullaniciId, CancellationToken ct = default)
    {
        if (_onbellek.TryGetValue(Anahtar(kullaniciId), out bool etkin)) return etkin;
        etkin = await _uow.Kullanicilar.SorguIzlemesiz()
            .Where(u => u.Id == kullaniciId)
            .Select(u => !u.AskiyaAlindi && u.SilinmeTarihi == null)
            .FirstOrDefaultAsync(ct);
        _onbellek.Set(Anahtar(kullaniciId), etkin, Sure);
        return etkin;
    }

    public void Unut(int kullaniciId) => _onbellek.Remove(Anahtar(kullaniciId));
}

public interface IHesapServisi
{
    /// <summary>Yönetici: öğrenci numarasıyla hesabı askıya alır (giriş ve mevcut oturum engellenir).</summary>
    Task AskiyaAlAsync(int yoneticiId, string ogrenciNo, string neden, CancellationToken ct = default);
    Task AskidanCikarAsync(int yoneticiId, string ogrenciNo, CancellationToken ct = default);
    Task<IReadOnlyList<AskidakiHesapDto>> AskidakilerAsync(CancellationToken ct = default);

    /// <summary>Öğrenci numarası, ad ya da soyadla hesap arar (askıya alma ekranında kullanıcı bulmak için; en fazla 30 sonuç).</summary>
    Task<IReadOnlyList<KullaniciAramaDto>> KullanicilariAraAsync(string? arama, CancellationToken ct = default);

    /// <summary>
    /// KVKK silme hakkı: kişisel veriler silinir / anonimleştirilir; açık ilan ve eşleşmeler kapatılır,
    /// fotoğraflar silinir. Teslim kayıtları kişiye bağlanmadan kalır (anonim istatistik).
    /// </summary>
    Task HesabimiSilAsync(int kullaniciId, string sifre, CancellationToken ct = default);
}

public sealed class HesapServisi : IHesapServisi
{
    public const string SilinmisIlanBasligi = "Silinmiş kullanıcının ilanı";
    public const string SilinmisMesaj = "[Silinmiş kullanıcının mesajı]";

    private readonly UserManager<Kullanici> _kullanicilar;
    private readonly IUnitOfWork _uow;
    private readonly IBildirimServisi _bildirim;
    private readonly IDosyaDeposu _depo;
    private readonly IHesapDurumu _durum;
    private readonly IKullaniciSorgulari _kullaniciSorgulari;
    private readonly TimeProvider _saat;
    private readonly ILogger<HesapServisi> _log;

    public HesapServisi(UserManager<Kullanici> kullanicilar, IUnitOfWork uow, IBildirimServisi bildirim, IDosyaDeposu depo,
        IHesapDurumu durum, IKullaniciSorgulari kullaniciSorgulari, TimeProvider saat, ILogger<HesapServisi> log)
    {
        _kullanicilar = kullanicilar;
        _uow = uow;
        _bildirim = bildirim;
        _depo = depo;
        _durum = durum;
        _kullaniciSorgulari = kullaniciSorgulari;
        _saat = saat;
        _log = log;
    }

    private DateTime Simdi => _saat.GetUtcNow().UtcDateTime;

    // ------------------------------------------------------------------ Askıya alma

    public async Task AskiyaAlAsync(int yoneticiId, string ogrenciNo, string neden, CancellationToken ct = default)
    {
        var k = await NumarayaGoreBulAsync(ogrenciNo, ct);
        if (k.Id == yoneticiId) throw new IsKuraliHatasi("Kendi hesabınızı askıya alamazsınız.");
        if (await _kullanicilar.IsInRoleAsync(k, Roller.Yonetici)) throw new IsKuraliHatasi("Yönetici hesabı askıya alınamaz.");
        if (k.AskiyaAlindi) throw new IsKuraliHatasi("Hesap zaten askıda.", cakisma: true);

        k.AskiyaAlindi = true;
        k.AskiyaAlmaTarihi = Simdi;
        k.AskiyaAlmaNedeni = TelefonMaskeleyici.Maskele(neden.Trim());
        await _bildirim.EkleAsync(k.Id, BildirimTuru.Sistem, "Hesabınız askıya alındı",
            $"KampüsBul hesabınız yönetici tarafından askıya alındı. Neden: {k.AskiyaAlmaNedeni}. " +
            "İtiraz için proje ekibiyle iletişime geçebilirsiniz.", gonderenId: yoneticiId, ct: ct);
        await _uow.KaydetAsync(ct);
        await _kullanicilar.UpdateSecurityStampAsync(k);
        _durum.Unut(k.Id);
        _log.LogWarning("Hesap {Id} yönetici {Yonetici} tarafından askıya alındı.", k.Id, yoneticiId);
    }

    public async Task AskidanCikarAsync(int yoneticiId, string ogrenciNo, CancellationToken ct = default)
    {
        var k = await NumarayaGoreBulAsync(ogrenciNo, ct);
        if (!k.AskiyaAlindi) throw new IsKuraliHatasi("Hesap askıda değil.", cakisma: true);
        k.AskiyaAlindi = false;
        k.AskiyaAlmaTarihi = null;
        k.AskiyaAlmaNedeni = null;
        await _bildirim.EkleAsync(k.Id, BildirimTuru.Sistem, "Hesabınız yeniden etkin",
            "KampüsBul hesabınızın askıya alınması kaldırıldı; yeniden giriş yapabilirsiniz.", gonderenId: yoneticiId, ct: ct);
        await _uow.KaydetAsync(ct);
        _durum.Unut(k.Id);
        _log.LogInformation("Hesap {Id} yönetici {Yonetici} tarafından askıdan çıkarıldı.", k.Id, yoneticiId);
    }

    public async Task<IReadOnlyList<AskidakiHesapDto>> AskidakilerAsync(CancellationToken ct = default) =>
        await _uow.Kullanicilar.SorguIzlemesiz()
            .Where(u => u.AskiyaAlindi && u.SilinmeTarihi == null)
            .OrderByDescending(u => u.AskiyaAlmaTarihi)
            .Select(u => new AskidakiHesapDto(u.OgrenciNo, u.Ad + " " + u.Soyad, u.AskiyaAlmaTarihi, u.AskiyaAlmaNedeni))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<KullaniciAramaDto>> KullanicilariAraAsync(string? arama, CancellationToken ct = default)
    {
        var sorgu = _uow.Kullanicilar.SorguIzlemesiz().Where(u => u.SilinmeTarihi == null);
        var terim = arama?.Trim();
        if (!string.IsNullOrWhiteSpace(terim))
            sorgu = sorgu.Where(u => u.OgrenciNo.Contains(terim) || u.Ad.Contains(terim) || u.Soyad.Contains(terim));

        var kullanicilar = await sorgu.OrderBy(u => u.Ad).ThenBy(u => u.Soyad).Take(30).ToListAsync(ct);
        var yoneticiIdleri = (await _kullaniciSorgulari.YoneticiIdleriAsync(ct)).ToHashSet();
        return kullanicilar
            .Select(u => new KullaniciAramaDto(u.OgrenciNo, $"{u.Ad} {u.Soyad}", u.AskiyaAlindi, yoneticiIdleri.Contains(u.Id)))
            .ToList();
    }

    private async Task<Kullanici> NumarayaGoreBulAsync(string ogrenciNo, CancellationToken ct)
    {
        var no = ogrenciNo.Trim();
        return await _uow.Kullanicilar.Sorgu().FirstOrDefaultAsync(u => u.OgrenciNo == no && u.SilinmeTarihi == null, ct)
               ?? throw new BulunamadiHatasi("Bu öğrenci numarasıyla bir hesap bulunamadı.");
    }

    // ------------------------------------------------------------------ Hesabımı sil (anonimleştirme)

    public async Task HesabimiSilAsync(int kullaniciId, string sifre, CancellationToken ct = default)
    {
        var k = await _kullanicilar.FindByIdAsync(kullaniciId.ToString());
        if (k is null || k.SilinmeTarihi is not null) throw new BulunamadiHatasi("Hesap bulunamadı.");
        if (await _kullanicilar.IsInRoleAsync(k, Roller.Yonetici))
            throw new IsKuraliHatasi("Yönetici hesabı bu yolla silinemez. Önce yönetici rolü ekipte başka birine devredilmelidir.");
        if (!await _kullanicilar.CheckPasswordAsync(k, sifre)) throw new IsKuraliHatasi("Şifre hatalı.");

        var simdi = Simdi;
        var silinecekDosyalar = new List<string>();

        await using (var islem = await _uow.IslemBaslatAsync(ct))
        {
            // 1) Taraf olduğu açık eşleşmeleri kapat; karşı tarafa haber ver.
            var eslesmeler = await _uow.Eslesmeler.Sorgu()
                .Include(e => e.BulunanEsya).Include(e => e.KayipEsya).Include(e => e.TeslimKaydi)
                .Where(e => (e.KaybedenKullaniciId == kullaniciId || e.BulunanEsya!.KullaniciId == kullaniciId)
                            && EslesmeRepository.AcikDurumlar.Contains(e.Durum))
                .ToListAsync(ct);
            var etkilenen = new List<Esya>();
            foreach (var e in eslesmeler)
            {
                var onceki = e.Durum;
                DurumMakinesi.GecisYap(e, EslesmeDurumu.Iptal, simdi);
                if (e.TeslimKaydi is not null) { e.TeslimKaydi.KodOzeti = null; e.TeslimKaydi.KodGecerlilikBitis = null; }
                etkilenen.Add(e.BulunanEsya!);
                if (e.KayipEsya is not null) etkilenen.Add(e.KayipEsya);
                if (onceki != EslesmeDurumu.Onerildi)
                {
                    var karsi = e.KaybedenKullaniciId == kullaniciId ? e.BulunanEsya!.KullaniciId : e.KaybedenKullaniciId;
                    await _bildirim.EkleAsync(karsi, BildirimTuru.EslesmeIptal, "Eşleşme kapandı",
                        $"\"{e.BulunanEsya!.Baslik}\" eşleşmesi, karşı taraf hesabını sildiği için kapatıldı.",
                        esya: e.BulunanEsya, eslesme: e, ct: ct);
                }
            }
            await _uow.KaydetAsync(ct);
            await IlanDurumGuncelleyici.GuncelleAsync(_uow, simdi, ct, etkilenen.ToArray());
            await _uow.KaydetAsync(ct);

            // 2) Kendi ilanları: açık olanları kapat, metinleri ve gizli ayrıntıyı temizle, fotoğrafları sil.
            var ilanlar = await _uow.Esyalar.Sorgu().Include(e => e.Fotograflar)
                .Where(e => e.KullaniciId == kullaniciId).ToListAsync(ct);
            foreach (var i in ilanlar)
            {
                if (i.Durum is EsyaDurumu.Acik or EsyaDurumu.EslesmeBulundu)
                {
                    DurumMakinesi.GecisYap(i, EsyaDurumu.Kapatildi, simdi);
                    i.KapatmaNedeni = "Hesap silindi";
                }
                i.Baslik = SilinmisIlanBasligi;
                i.Aciklama = string.Empty;
                i.Renk = null;
                i.Marka = null;
                i.GizliAyrinti = null;
                // Harita konumu cihazın konum servisinden alınmış olabilir (KVKK metni md. 2): o da silinir.
                i.Enlem = null;
                i.Boylam = null;
                foreach (var f in i.Fotograflar.ToList())
                {
                    silinecekDosyalar.Add(f.DosyaAdi);
                    _uow.Fotograflar.Sil(f);
                }
            }
            await _uow.KaydetAsync(ct);

            // 3) Gönderdiği mesajlar, talep tarifleri ve kendi bildirimleri.
            await _uow.Mesajlar.Sorgu().Where(m => m.GonderenKullaniciId == kullaniciId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.Icerik, SilinmisMesaj), ct);
            await _uow.Eslesmeler.Sorgu().Where(e => e.KaybedenKullaniciId == kullaniciId)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.TalepAciklamasi, (string?)null), ct);
            await _uow.Bildirimler.Sorgu().Where(b => b.KullaniciId == kullaniciId).ExecuteDeleteAsync(ct);

            // 4) Kimlik bilgileri: kişiyi tanımlayan her alan anonimleştirilir, giriş kalıcı olarak kapanır.
            k.Ad = "Silinmiş";
            k.Soyad = "Kullanıcı";
            k.OgrenciNo = $"silindi-{k.Id}";
            k.UserName = $"silindi-{k.Id}@silindi.invalid";
            k.Email = k.UserName;
            k.EmailConfirmed = false;
            k.PasswordHash = null;
            k.AskiyaAlmaNedeni = null;
            k.LockoutEnabled = true;
            k.LockoutEnd = DateTimeOffset.MaxValue;
            k.SilinmeTarihi = simdi;
            var sonuc = await _kullanicilar.UpdateAsync(k); // e-posta/kullanıcı adı normalleştirmesi + kayıt
            if (!sonuc.Succeeded) throw new InvalidOperationException(string.Join(", ", sonuc.Errors.Select(e => e.Description)));
            await _kullanicilar.UpdateSecurityStampAsync(k);

            await islem.CommitAsync(ct);
        }

        foreach (var d in silinecekDosyalar) _depo.Sil(d);
        _durum.Unut(kullaniciId);
        _log.LogInformation("Kullanıcı {Id} hesabını sildi (anonimleştirildi).", kullaniciId);
    }
}
