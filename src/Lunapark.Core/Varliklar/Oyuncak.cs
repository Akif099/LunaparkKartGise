using Lunapark.Core.Istisnalar;

namespace Lunapark.Core.Varliklar;

public class Oyuncak : TemelVarlik
{
    private Oyuncak() { Ad = ""; } // EF Core için

    public Oyuncak(string ad, decimal fiyat, int minBoyCm = 0)
    {
        Ad = "";
        Guncelle(ad, fiyat, minBoyCm);
    }

    public string Ad { get; private set; }
    public decimal Fiyat { get; private set; }

    /// <summary>Boy sınırı (cm). 0 ise sınır yoktur.</summary>
    public int MinBoyCm { get; private set; }
    public OyuncakDurumu Durum { get; private set; } = OyuncakDurumu.Acik;

    public void Guncelle(string ad, decimal fiyat, int minBoyCm)
    {
        if (string.IsNullOrWhiteSpace(ad))
            throw new GecersizIslemException("Oyuncak adı boş olamaz.");
        Para.Dogrula(fiyat);
        if (minBoyCm is < 0 or > 250)
            throw new GecersizIslemException("Boy sınırı 0 ile 250 cm arasında olmalıdır.");

        Ad = ad.Trim();
        Fiyat = fiyat;
        MinBoyCm = minBoyCm;
    }

    public void DurumDegistir(OyuncakDurumu durum) => Durum = durum;

    public void AcikOlmali()
    {
        if (Durum != OyuncakDurumu.Acik)
            throw new OyuncakKapaliException(Ad, Durum);
    }
}
