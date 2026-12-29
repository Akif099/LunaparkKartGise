using Lunapark.Core.Arayuzler;
using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Servisler;

/// <summary>İlk kurulumda istenirse eklenen örnek gişe, oyuncak ve kartlar.</summary>
public static class OrnekVeri
{
    public static void Ekle(IVeriOturumu veri)
    {
        foreach (string ad in new[] { "Gişe 1", "Gişe 2" }) veri.Giseler.Ekle(new Gise(ad));

        veri.Oyuncaklar.Ekle(new Oyuncak("Çarpışan Araba", 150m, 120));
        veri.Oyuncaklar.Ekle(new Oyuncak("Dönme Dolap", 100m));
        veri.Oyuncaklar.Ekle(new Oyuncak("Gondol", 120m, 130));
        veri.Oyuncaklar.Ekle(new Oyuncak("Atlıkarınca", 80m));

        for (int no = 1001; no <= 1020; no++) veri.Kartlar.Ekle(new Kart(no.ToString()));
        veri.Kaydet();
    }
}
