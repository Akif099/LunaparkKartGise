using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;
using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Servisler;

/// <summary>Oyuncak ekleme, listeleme, güncelleme ve silme işlemleri.</summary>
public class OyuncakServisi
{
    private readonly IVeriOturumu _veri;

    public OyuncakServisi(IVeriOturumu veri) => _veri = veri;

    public List<Oyuncak> Listele() => _veri.Oyuncaklar.Listele().OrderBy(o => o.Ad, Metinler.Karsilastirici).ToList();

    public Oyuncak Getir(int id)
        => _veri.Oyuncaklar.Getir(id) ?? throw new KayitBulunamadiException("Oyuncak bulunamadı.");

    public Oyuncak Ekle(string ad, decimal fiyat, int minBoyCm, OyuncakDurumu durum = OyuncakDurumu.Acik)
    {
        var oyuncak = new Oyuncak(ad, fiyat, minBoyCm);
        ArizaBuradanDegismez(oyuncak, durum);
        oyuncak.DurumDegistir(durum);
        AdBenzersizOlmali(oyuncak);

        _veri.Oyuncaklar.Ekle(oyuncak);
        _veri.Kaydet();
        return oyuncak;
    }

    public void Guncelle(int id, string ad, decimal fiyat, int minBoyCm, OyuncakDurumu durum)
    {
        Oyuncak oyuncak = Getir(id);
        ArizaBuradanDegismez(oyuncak, durum);
        oyuncak.Guncelle(ad, fiyat, minBoyCm);
        oyuncak.DurumDegistir(durum);
        AdBenzersizOlmali(oyuncak);
        _veri.Kaydet();
    }

    /// <summary>Hiç kullanılmamış oyuncağı siler. Geçmişi olan silinmez ki raporlar bozulmasın.</summary>
    public void Sil(int id)
    {
        Oyuncak oyuncak = Getir(id);
        if (_veri.Islemler.VarMi(i => i.OyuncakId == id) || _veri.Arizalar.VarMi(a => a.OyuncakId == id))
            throw new GecersizIslemException(
                $"{oyuncak.Ad} daha önce kullanıldığı için silinemez. Bunun yerine durumunu Kapalı yapın.");

        _veri.Oyuncaklar.Sil(oyuncak);
        _veri.Kaydet();
    }

    /// <summary>Arıza ancak ArizaServisi ile başlar ve biter; yoksa gişelerin haberi olmaz.</summary>
    private static void ArizaBuradanDegismez(Oyuncak oyuncak, OyuncakDurumu yeni)
    {
        if ((oyuncak.Durum == OyuncakDurumu.Arizali) != (yeni == OyuncakDurumu.Arizali))
            throw new GecersizIslemException("Arıza, canlı izleme ekranından bildirilir ve kapatılır.");
    }

    private void AdBenzersizOlmali(Oyuncak oyuncak)
    {
        if (_veri.Oyuncaklar.Listele().Any(o => o != oyuncak && Metinler.Ayni(o.Ad, oyuncak.Ad)))
            throw new GecersizIslemException($"{oyuncak.Ad} adında bir oyuncak zaten var.");
    }
}
