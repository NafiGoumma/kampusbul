using KampusBul.Entity;
using KampusBul.Entity.Enumlar;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace KampusBul.DataAccess.Depolar;

/// <summary>Genel repository sözleşmesi.</summary>
public interface IRepository<T> where T : class
{
    Task<T?> GetirAsync(int id, CancellationToken ct = default);
    /// <summary>Değişiklik izlemeli sorgu (güncelleme yapılacaksa).</summary>
    IQueryable<T> Sorgu();
    /// <summary>Salt okunur sorgu.</summary>
    IQueryable<T> SorguIzlemesiz();
    Task EkleAsync(T varlik, CancellationToken ct = default);
    void Sil(T varlik);
}

public class Repository<T> : IRepository<T> where T : class
{
    protected readonly KampusBulDbContext Context;
    protected readonly DbSet<T> Set;

    public Repository(KampusBulDbContext context)
    {
        Context = context;
        Set = context.Set<T>();
    }

    public async Task<T?> GetirAsync(int id, CancellationToken ct = default) => await Set.FindAsync([id], ct);
    public IQueryable<T> Sorgu() => Set;
    public IQueryable<T> SorguIzlemesiz() => Set.AsNoTracking();
    public async Task EkleAsync(T varlik, CancellationToken ct = default) => await Set.AddAsync(varlik, ct);
    public void Sil(T varlik) => Set.Remove(varlik);
}

/// <summary>İlan araması için ölçütler.</summary>
public sealed record EsyaAramaKriteri
{
    public EsyaTuru? Tur { get; init; }
    public int? KategoriId { get; init; }
    public int? KonumId { get; init; }
    public DateOnly? Baslangic { get; init; }
    public DateOnly? Bitis { get; init; }
    public string? AnahtarKelime { get; init; }
    /// <summary>Boşsa yalnızca etkin (Açık / Eşleşme Bulundu) ilanlar listelenir.</summary>
    public IReadOnlyCollection<EsyaDurumu>? Durumlar { get; init; }
    public int Sayfa { get; init; } = 1;
    public int SayfaBoyutu { get; init; } = 20;
}

public sealed record SayfaliSonuc<T>(IReadOnlyList<T> Ogeler, int ToplamKayit, int Sayfa, int SayfaBoyutu)
{
    public int ToplamSayfa => SayfaBoyutu == 0 ? 0 : (int)Math.Ceiling(ToplamKayit / (double)SayfaBoyutu);
}

public interface IEsyaRepository : IRepository<Esya>
{
    /// <summary>
    /// Eşleştirme kuralı (rehber, Bölüm 3): karşı türde, aynı kategori + aynı konum,
    /// olay tarihi ±<paramref name="gunAraligi"/> gün içinde, etkin ve başka bir öğrenciye ait ilanlar.
    /// </summary>
    Task<List<Esya>> EslesmeAdaylariniGetirAsync(Esya esya, int gunAraligi, CancellationToken ct = default);

    Task<SayfaliSonuc<Esya>> AraAsync(EsyaAramaKriteri kriter, CancellationToken ct = default);

    /// <summary>Oluşturulma tarihi eşikten eski, hâlâ Açık / Eşleşme Bulundu durumundaki ilanlar.</summary>
    Task<List<Esya>> SuresiDolanlariGetirAsync(DateTime esik, int adet, CancellationToken ct = default);
}

public class EsyaRepository : Repository<Esya>, IEsyaRepository
{
    public static readonly EsyaDurumu[] EtkinDurumlar = [EsyaDurumu.Acik, EsyaDurumu.EslesmeBulundu];

    public EsyaRepository(KampusBulDbContext context) : base(context) { }

    public Task<List<Esya>> EslesmeAdaylariniGetirAsync(Esya esya, int gunAraligi, CancellationToken ct = default)
    {
        var karsiTur = esya.Tur == EsyaTuru.Kayip ? EsyaTuru.Bulunan : EsyaTuru.Kayip;
        var enErken = esya.OlayTarihi.AddDays(-gunAraligi);
        var enGec = esya.OlayTarihi.AddDays(gunAraligi);

        return Set
            .Where(e => e.Id != esya.Id
                        && e.Tur == karsiTur
                        && e.KategoriId == esya.KategoriId
                        && e.KonumId == esya.KonumId
                        && e.OlayTarihi >= enErken
                        && e.OlayTarihi <= enGec
                        && (e.Durum == EsyaDurumu.Acik || e.Durum == EsyaDurumu.EslesmeBulundu)
                        && !e.YayindanKaldirildi
                        && e.KullaniciId != esya.KullaniciId)
            .ToListAsync(ct);
    }

    public async Task<SayfaliSonuc<Esya>> AraAsync(EsyaAramaKriteri kriter, CancellationToken ct = default)
    {
        var sayfa = Math.Max(1, kriter.Sayfa);
        var boyut = Math.Clamp(kriter.SayfaBoyutu, 1, 50);
        var durumlar = kriter.Durumlar is { Count: > 0 } ? kriter.Durumlar.ToArray() : EtkinDurumlar;

        IQueryable<Esya> q = Set.AsNoTracking()
            .Include(e => e.Kategori)
            .Include(e => e.Konum)
            .Include(e => e.Fotograflar)
            .Where(e => !e.YayindanKaldirildi && durumlar.Contains(e.Durum));

        if (kriter.Tur is { } tur) q = q.Where(e => e.Tur == tur);
        if (kriter.KategoriId is { } kat) q = q.Where(e => e.KategoriId == kat);
        if (kriter.KonumId is { } kon) q = q.Where(e => e.KonumId == kon);
        if (kriter.Baslangic is { } bas) q = q.Where(e => e.OlayTarihi >= bas);
        if (kriter.Bitis is { } bit) q = q.Where(e => e.OlayTarihi <= bit);
        if (!string.IsNullOrWhiteSpace(kriter.AnahtarKelime))
        {
            // EF Core bunu parametreli LIKE sorgusuna çevirir (SQL enjeksiyonuna kapalı).
            var kelime = kriter.AnahtarKelime.Trim();
            q = q.Where(e => e.Baslik.Contains(kelime) || e.Aciklama.Contains(kelime)
                || (e.Renk != null && e.Renk.Contains(kelime)) || (e.Marka != null && e.Marka.Contains(kelime)));
        }

        var toplam = await q.CountAsync(ct);
        var ogeler = await q
            .OrderByDescending(e => e.OlusturmaTarihi)
            .ThenByDescending(e => e.Id)
            .Skip((sayfa - 1) * boyut)
            .Take(boyut)
            .ToListAsync(ct);

        return new SayfaliSonuc<Esya>(ogeler, toplam, sayfa, boyut);
    }

    public Task<List<Esya>> SuresiDolanlariGetirAsync(DateTime esik, int adet, CancellationToken ct = default) =>
        Set.Where(e => e.OlusturmaTarihi <= esik
                       && (e.Durum == EsyaDurumu.Acik || e.Durum == EsyaDurumu.EslesmeBulundu))
           .OrderBy(e => e.OlusturmaTarihi)
           .Take(adet)
           .ToListAsync(ct);
}

public interface IEslesmeRepository : IRepository<Eslesme>
{
    /// <summary>Bir ilana (bulunan ya da kayıp tarafı) bağlı, kapanmamış eşleşmeler.</summary>
    Task<List<Eslesme>> AcikEslesmeleriGetirAsync(int esyaId, CancellationToken ct = default);
    Task<Eslesme?> AyrintiliGetirAsync(int id, CancellationToken ct = default);
}

public class EslesmeRepository : Repository<Eslesme>, IEslesmeRepository
{
    public static readonly EslesmeDurumu[] AcikDurumlar =
        [EslesmeDurumu.Onerildi, EslesmeDurumu.TalepEdildi, EslesmeDurumu.Onaylandi];

    public EslesmeRepository(KampusBulDbContext context) : base(context) { }

    public Task<List<Eslesme>> AcikEslesmeleriGetirAsync(int esyaId, CancellationToken ct = default) =>
        Set.Where(e => (e.BulunanEsyaId == esyaId || e.KayipEsyaId == esyaId) && AcikDurumlar.Contains(e.Durum))
           .ToListAsync(ct);

    public Task<Eslesme?> AyrintiliGetirAsync(int id, CancellationToken ct = default) =>
        Set.Include(e => e.BulunanEsya!).ThenInclude(b => b.Kategori)
           .Include(e => e.BulunanEsya!).ThenInclude(b => b.Konum)
           .Include(e => e.BulunanEsya!).ThenInclude(b => b.Fotograflar)
           .Include(e => e.BulunanEsya!).ThenInclude(b => b.Kullanici)
           .Include(e => e.KayipEsya)
           .Include(e => e.KaybedenKullanici)
           .Include(e => e.TeslimKaydi)
           .AsSplitQuery()
           .FirstOrDefaultAsync(e => e.Id == id, ct);
}

/// <summary>Unit of Work: tüm repository'ler tek DbContext ve tek işlem (transaction) üzerinde çalışır.</summary>
public interface IUnitOfWork
{
    IEsyaRepository Esyalar { get; }
    IEslesmeRepository Eslesmeler { get; }
    IRepository<EsyaFotografi> Fotograflar { get; }
    IRepository<Mesaj> Mesajlar { get; }
    IRepository<TeslimKaydi> TeslimKayitlari { get; }
    IRepository<Bildirim> Bildirimler { get; }
    IRepository<Kategori> Kategoriler { get; }
    IRepository<Konum> Konumlar { get; }
    IRepository<Kullanici> Kullanicilar { get; }

    Task<int> KaydetAsync(CancellationToken ct = default);
    Task<IDbContextTransaction> IslemBaslatAsync(CancellationToken ct = default);
}

public class UnitOfWork : IUnitOfWork
{
    private readonly KampusBulDbContext _context;

    public UnitOfWork(KampusBulDbContext context)
    {
        _context = context;
        Esyalar = new EsyaRepository(context);
        Eslesmeler = new EslesmeRepository(context);
        Fotograflar = new Repository<EsyaFotografi>(context);
        Mesajlar = new Repository<Mesaj>(context);
        TeslimKayitlari = new Repository<TeslimKaydi>(context);
        Bildirimler = new Repository<Bildirim>(context);
        Kategoriler = new Repository<Kategori>(context);
        Konumlar = new Repository<Konum>(context);
        Kullanicilar = new Repository<Kullanici>(context);
    }

    public IEsyaRepository Esyalar { get; }
    public IEslesmeRepository Eslesmeler { get; }
    public IRepository<EsyaFotografi> Fotograflar { get; }
    public IRepository<Mesaj> Mesajlar { get; }
    public IRepository<TeslimKaydi> TeslimKayitlari { get; }
    public IRepository<Bildirim> Bildirimler { get; }
    public IRepository<Kategori> Kategoriler { get; }
    public IRepository<Konum> Konumlar { get; }
    public IRepository<Kullanici> Kullanicilar { get; }

    public Task<int> KaydetAsync(CancellationToken ct = default) => _context.SaveChangesAsync(ct);

    public Task<IDbContextTransaction> IslemBaslatAsync(CancellationToken ct = default) =>
        _context.Database.BeginTransactionAsync(ct);
}
