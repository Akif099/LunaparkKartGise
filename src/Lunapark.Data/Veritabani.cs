using Lunapark.Core.Arayuzler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Lunapark.Data;

/// <summary>Veritabanı dosyasını hazırlar ve oturum açar.</summary>
public class Veritabani
{
    private readonly DbContextOptions<LunaparkDbContext> _secenekler;

    public Veritabani(string dosyaYolu)
    {
        Klasor = Path.GetDirectoryName(Path.GetFullPath(dosyaYolu))!;
        Directory.CreateDirectory(Klasor);

        _secenekler = new DbContextOptionsBuilder<LunaparkDbContext>()
            .UseSqlite($"Data Source={dosyaYolu}").Options;
    }

    /// <summary>Uygulamanın bu bilgisayardaki veri klasörü.</summary>
    public string Klasor { get; }

    /// <summary>Tabloları oluşturur veya son sürüme günceller.</summary>
    public void Hazirla()
    {
        using var db = new LunaparkDbContext(_secenekler);
        db.Database.Migrate();
    }

    public IVeriOturumu OturumAc() => new VeriOturumu(new LunaparkDbContext(_secenekler));
}

/// <summary>Yalnızca "dotnet ef" komutları tarafından kullanılır.</summary>
public class TasarimZamaniFabrikasi : IDesignTimeDbContextFactory<LunaparkDbContext>
{
    public LunaparkDbContext CreateDbContext(string[] args)
        => new(new DbContextOptionsBuilder<LunaparkDbContext>().UseSqlite("Data Source=tasarim.db").Options);
}
