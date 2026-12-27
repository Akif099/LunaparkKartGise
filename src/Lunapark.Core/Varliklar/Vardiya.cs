using Lunapark.Core.Istisnalar;

namespace Lunapark.Core.Varliklar;

/// <summary>Gişe görevlisinin kasayı açıp kapattığı çalışma süresi.</summary>
public class Vardiya : TemelVarlik
{
    private Vardiya() { Personel = null!; } // EF Core için

    public Vardiya(Personel personel, decimal acilisKasasi)
    {
        Para.NegatifOlmamali(acilisKasasi);
        Personel = personel;
        AcilisKasasi = acilisKasasi;
        AcilisZamani = DateTime.Now;
    }

    public int PersonelId { get; private set; }
    public Personel Personel { get; private set; }
    public DateTime AcilisZamani { get; private set; }
    public DateTime? KapanisZamani { get; private set; }
    public decimal AcilisKasasi { get; private set; }

    /// <summary>Kapanışta kasada olması gereken tutar.</summary>
    public decimal? BeklenenKasa { get; private set; }

    /// <summary>Kapanışta görevlinin saydığı tutar.</summary>
    public decimal? SayilanKasa { get; private set; }

    public bool AcikMi => KapanisZamani is null;

    /// <summary>Eksi değer kasa açığı, artı değer kasa fazlasıdır.</summary>
    public decimal? KasaFarki => SayilanKasa - BeklenenKasa;

    public void AcikOlmali()
    {
        if (!AcikMi)
            throw new GecersizIslemException("Vardiya kapalı. Önce yeni vardiya açın.");
    }

    public void Kapat(decimal sayilanKasa, IEnumerable<Islem> vardiyaIslemleri)
    {
        AcikOlmali();
        Para.NegatifOlmamali(sayilanKasa);

        decimal beklenen = AcilisKasasi;
        foreach (Islem islem in vardiyaIslemleri)
        {
            if (islem.Tur == IslemTuru.Yukleme) beklenen += islem.Tutar;
            else if (islem.Tur == IslemTuru.Iade) beklenen -= islem.Tutar;
        }

        BeklenenKasa = beklenen;
        SayilanKasa = sayilanKasa;
        KapanisZamani = DateTime.Now;
    }
}
