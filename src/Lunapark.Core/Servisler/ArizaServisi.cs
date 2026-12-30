using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;
using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Servisler;

/// <summary>
/// Arızalı oyuncağı bütün gişelere duyurur. Her gişe arıza başına bir kez onay verir;
/// onaylayana kadar o gişede satış yapılamaz.
/// </summary>
public class ArizaServisi
{
    private static readonly string[] Iliskiler = { nameof(Ariza.Oyuncak), nameof(Ariza.Onaylar) };
    private readonly IVeriOturumu _veri;

    public ArizaServisi(IVeriOturumu veri) => _veri = veri;

    /// <summary>Süren arızalar, eskiden yeniye.</summary>
    public List<Ariza> Surenler()
        => _veri.Arizalar.Listele(a => a.Bitis == null, Iliskiler).OrderBy(a => a.Id).ToList();

    /// <summary>Verilen andan sonra tamir edilip şu an açık olan oyuncakların adları.</summary>
    public List<string> TamirEdilenler(DateTime andanBeri)
        => _veri.Arizalar.Listele(a => a.Bitis >= andanBeri, Iliskiler)
            .Where(a => a.Oyuncak.Durum == OyuncakDurumu.Acik).Select(a => a.Oyuncak.Ad).Distinct().ToList();

    public void Bildir(int oyuncakId, int yoneticiId)
    {
        _veri.Arizalar.Ekle(new Ariza(new OyuncakServisi(_veri).Getir(oyuncakId), YoneticiGetir(yoneticiId)));
        _veri.Kaydet();
    }

    public void TamirEdildi(int oyuncakId, int yoneticiId)
    {
        YoneticiGetir(yoneticiId).YoneticiOlmali();
        Ariza ariza = Surenler().FirstOrDefault(a => a.OyuncakId == oyuncakId)
            ?? throw new GecersizIslemException("Bu oyuncak arızalı değil.");
        ariza.TamirEdildi();
        _veri.Kaydet();
    }

    /// <summary>Yalnızca görevlinin ekranda gördüğü arızaları onaylar; o sırada gelen yenisi ayrıca sorulur.</summary>
    public void Goruldu(IReadOnlyCollection<int> arizaIdleri, int vardiyaId)
    {
        Vardiya vardiya = new VardiyaServisi(_veri).Getir(vardiyaId);
        foreach (Ariza ariza in Surenler().Where(a => arizaIdleri.Contains(a.Id))) ariza.Goruldu(vardiya);
        _veri.Kaydet();
    }

    /// <summary>Kart verme ve para yüklemeden önce çağrılır.</summary>
    public void HepsiGorulmusOlmali(int vardiyaId)
    {
        List<string> bekleyen = Surenler().Where(a => a.Onay(vardiyaId) is null).Select(a => a.Oyuncak.Ad).ToList();
        if (bekleyen.Count > 0) throw new ArizaGorulmediException(bekleyen);
    }

    private Personel YoneticiGetir(int id)
        => _veri.Personeller.Getir(id) ?? throw new KayitBulunamadiException("Personel bulunamadı.");
}
