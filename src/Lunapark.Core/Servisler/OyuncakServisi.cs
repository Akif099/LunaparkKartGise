using System.Globalization;
using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;
using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Servisler;

/// <summary>Oyuncak ekleme, listeleme, güncelleme ve silme işlemleri.</summary>
public class OyuncakServisi
{
    // Türkçe kurallarıyla karşılaştırır: "IŞIK" ile "ışık" aynı addır.
    private static readonly StringComparer AdKarsilastirici =
        StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);

    private readonly IVeriOturumu _veri;

    public OyuncakServisi(IVeriOturumu veri) => _veri = veri;

    public List<Oyuncak> Listele() => _veri.Oyuncaklar.Listele().OrderBy(o => o.Ad, AdKarsilastirici).ToList();

    public Oyuncak Getir(int id)
        => _veri.Oyuncaklar.Getir(id) ?? throw new KayitBulunamadiException("Oyuncak bulunamadı.");

    public Oyuncak Ekle(string ad, decimal fiyat, int minBoyCm, OyuncakDurumu durum = OyuncakDurumu.Acik)
    {
        var oyuncak = new Oyuncak(ad, fiyat, minBoyCm);
        oyuncak.DurumDegistir(durum);
        AdBenzersizOlmali(oyuncak);

        _veri.Oyuncaklar.Ekle(oyuncak);
        _veri.Kaydet();
        return oyuncak;
    }

    public void Guncelle(int id, string ad, decimal fiyat, int minBoyCm, OyuncakDurumu durum)
    {
        Oyuncak oyuncak = Getir(id);
        oyuncak.Guncelle(ad, fiyat, minBoyCm);
        oyuncak.DurumDegistir(durum);
        AdBenzersizOlmali(oyuncak);
        _veri.Kaydet();
    }

    /// <summary>Hiç kullanılmamış oyuncağı siler. Geçmişi olan silinmez ki raporlar bozulmasın.</summary>
    public void Sil(int id)
    {
        Oyuncak oyuncak = Getir(id);
        if (_veri.Islemler.VarMi(i => i.OyuncakId == id))
            throw new GecersizIslemException(
                $"{oyuncak.Ad} daha önce kullanıldığı için silinemez. Bunun yerine durumunu Kapalı yapın.");

        _veri.Oyuncaklar.Sil(oyuncak);
        _veri.Kaydet();
    }

    private void AdBenzersizOlmali(Oyuncak oyuncak)
    {
        if (_veri.Oyuncaklar.Listele().Any(o => o != oyuncak && AdKarsilastirici.Equals(o.Ad, oyuncak.Ad)))
            throw new GecersizIslemException($"{oyuncak.Ad} adında bir oyuncak zaten var.");
    }
}
