using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace KampusBul.DataAccess;

/// <summary>
/// "dotnet ef migrations add" gibi tasarım zamanı komutları için bağlam üretir.
/// Bağlantı dizesi KAMPUSBUL_DB ortam değişkeninden okunur; yoksa yerel SQL Server (Windows kimlik doğrulaması) kullanılır.
/// Migration üretmek için veritabanına bağlanmak gerekmez.
/// </summary>
public class TasarimZamaniDbContextFabrikasi : IDesignTimeDbContextFactory<KampusBulDbContext>
{
    public KampusBulDbContext CreateDbContext(string[] args)
    {
        var baglanti = Environment.GetEnvironmentVariable("KAMPUSBUL_DB")
                       ?? "Server=localhost;Database=KampusBulDb;Trusted_Connection=True;TrustServerCertificate=True";
        var options = new DbContextOptionsBuilder<KampusBulDbContext>()
            .UseSqlServer(baglanti)
            .Options;
        return new KampusBulDbContext(options);
    }
}
