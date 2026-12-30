using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;
using Lunapark.Core.Varliklar;
using Microsoft.EntityFrameworkCore;

namespace Lunapark.Data;

/// <summary>Her iş adımında yeni bir oturum açılır, iş bitince kapatılır.</summary>
public class VeriOturumu : IVeriOturumu
{
    private readonly LunaparkDbContext _db;

    public VeriOturumu(LunaparkDbContext db)
    {
        _db = db;
        Kartlar = new EfRepository<Kart>(db);
        Oyuncaklar = new EfRepository<Oyuncak>(db);
        Islemler = new EfRepository<Islem>(db);
        Personeller = new EfRepository<Personel>(db);
        Vardiyalar = new EfRepository<Vardiya>(db);
        Giseler = new EfRepository<Gise>(db);
        KilitKayitlari = new EfRepository<KilitKaydi>(db);
        Arizalar = new EfRepository<Ariza>(db);
    }

    public IRepository<Kart> Kartlar { get; }
    public IRepository<Oyuncak> Oyuncaklar { get; }
    public IRepository<Islem> Islemler { get; }
    public IRepository<Personel> Personeller { get; }
    public IRepository<Vardiya> Vardiyalar { get; }
    public IRepository<Gise> Giseler { get; }
    public IRepository<KilitKaydi> KilitKayitlari { get; }
    public IRepository<Ariza> Arizalar { get; }

    public void Kaydet()
    {
        try
        {
            _db.SaveChanges();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new GecersizIslemException("Kayıt bu sırada başka bir yerde değişti. Lütfen tekrar deneyin.");
        }
    }

    public void Dispose() => _db.Dispose();
}
