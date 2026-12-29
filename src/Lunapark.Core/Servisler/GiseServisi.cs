using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;
using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Servisler;

/// <summary>Gişe tanımlama ile gişe ve oyuncak kilitleme işlemleri.</summary>
public class GiseServisi
{
    private readonly IVeriOturumu _veri;

    public GiseServisi(IVeriOturumu veri) => _veri = veri;

    public List<Gise> Listele() => _veri.Giseler.Listele().OrderBy(g => g.Id).ToList();

    public Gise Ekle(string ad)
    {
        var gise = new Gise(ad);
        if (Listele().Any(g => Metinler.Ayni(g.Ad, gise.Ad)))
            throw new GecersizIslemException($"{gise.Ad} adında bir gişe zaten var.");
        _veri.Giseler.Ekle(gise);
        _veri.Kaydet();
        return gise;
    }

    public void GiseKilidiDegistir(int giseId, bool kilitle, string? neden, int yoneticiId)
        => KilitDegistir(_veri.Giseler.Getir(giseId), kilitle, neden, yoneticiId);

    public void OyuncakKilidiDegistir(int oyuncakId, bool kilitle, string? neden, int yoneticiId)
        => KilitDegistir(_veri.Oyuncaklar.Getir(oyuncakId), kilitle, neden, yoneticiId);

    // Gişe mi oyuncak mı olduğu önemli değil; ikisi de KilitlenebilirVarlik.
    private void KilitDegistir(KilitlenebilirVarlik? yer, bool kilitle, string? neden, int yoneticiId)
    {
        if (yer is null) throw new KayitBulunamadiException("Kilitlenecek yer bulunamadı.");
        Personel yonetici = _veri.Personeller.Getir(yoneticiId)
            ?? throw new KayitBulunamadiException("Personel bulunamadı.");
        yonetici.YoneticiOlmali();

        if (kilitle) yer.Kilitle(neden ?? "");
        else yer.KilidiAc();
        _veri.KilitKayitlari.Ekle(new KilitKaydi(yer, yonetici, yer.KilitNedeni));
        _veri.Kaydet();
    }

    /// <summary>Bu gişede bugün yapılan işlemler, bütün kartlar için. En yeni en üsttedir.</summary>
    public List<Islem> BugunkuIslemler(int giseId)
    {
        DateTime bugun = DateTime.Today;
        return _veri.Islemler.Listele(i => i.Tarih >= bugun && i.Vardiya!.GiseId == giseId,
                nameof(Islem.Kart), "Vardiya.Gise")
            .OrderByDescending(i => i.Id).ToList();
    }
}
