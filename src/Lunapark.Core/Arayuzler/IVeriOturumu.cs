using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Arayuzler;

/// <summary>
/// Bir iş adımı boyunca açık kalan veritabanı oturumu. Kaydet çağrılınca
/// değişikliklerin hepsi birlikte yazılır; hata olursa hiçbiri yazılmaz.
/// </summary>
public interface IVeriOturumu : IDisposable
{
    IRepository<Kart> Kartlar { get; }
    IRepository<Oyuncak> Oyuncaklar { get; }
    IRepository<Islem> Islemler { get; }
    IRepository<Personel> Personeller { get; }
    IRepository<Vardiya> Vardiyalar { get; }
    IRepository<Gise> Giseler { get; }
    IRepository<KilitKaydi> KilitKayitlari { get; }
    IRepository<Ariza> Arizalar { get; }
    void Kaydet();
}
