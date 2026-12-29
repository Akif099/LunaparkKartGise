using Lunapark.Core.Istisnalar;

namespace Lunapark.Core.Varliklar;

public class Oyuncak : KilitlenebilirVarlik
{
    private Oyuncak() { } // EF Core için

    public Oyuncak(string ad, decimal fiyat, int minBoyCm = 0) => Guncelle(ad, fiyat, minBoyCm);

    public override string TurAdi => "Oyuncak";
    public decimal Fiyat { get; private set; }

    /// <summary>Boy sınırı (cm). 0 ise sınır yoktur.</summary>
    public int MinBoyCm { get; private set; }
    public OyuncakDurumu Durum { get; private set; } = OyuncakDurumu.Acik;

    public void Guncelle(string ad, decimal fiyat, int minBoyCm)
    {
        ad = AdDogrula(ad);
        Para.Dogrula(fiyat);
        if (minBoyCm is < 0 or > 250)
            throw new GecersizIslemException("Boy sınırı 0 ile 250 cm arasında olmalıdır.");

        Ad = ad;
        Fiyat = fiyat;
        MinBoyCm = minBoyCm;
    }

    public void DurumDegistir(OyuncakDurumu durum) => Durum = durum;

    public void AcikOlmali()
    {
        KilitliOlmamali();
        if (Durum != OyuncakDurumu.Acik)
            throw new OyuncakKapaliException(Ad, Durum);
    }
}
