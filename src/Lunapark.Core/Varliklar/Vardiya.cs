using Lunapark.Core.Istisnalar;

namespace Lunapark.Core.Varliklar;

/// <summary>Bir görevlinin bir gişede kasayı açıp kapattığı çalışma süresi.</summary>
public class Vardiya : TemelVarlik
{
    private Vardiya() { Personel = null!; Gise = null!; } // EF Core için

    public Vardiya(Personel personel, Gise gise, decimal acilisKasasi)
    {
        gise.KilitliOlmamali();
        Para.NegatifOlmamali(acilisKasasi);
        Personel = personel;
        Gise = gise;
        AcilisKasasi = acilisKasasi;
        AcilisZamani = DateTime.Now;
    }

    public int PersonelId { get; private set; }
    public Personel Personel { get; private set; }
    public int GiseId { get; private set; }
    public Gise Gise { get; private set; }
    public DateTime AcilisZamani { get; private set; }
    public DateTime? KapanisZamani { get; private set; }
    public decimal AcilisKasasi { get; private set; }

    /// <summary>Kapanışta çekmecede olması gereken nakit.</summary>
    public decimal? BeklenenKasa { get; private set; }

    /// <summary>Kapanışta görevlinin saydığı nakit.</summary>
    public decimal? SayilanKasa { get; private set; }

    /// <summary>Banka kartıyla alınan toplam; çekmecede aranmaz.</summary>
    public decimal? BankaToplami { get; private set; }

    public bool AcikMi => KapanisZamani is null;

    /// <summary>Eksi değer kasa açığı, artı değer kasa fazlasıdır.</summary>
    public decimal? KasaFarki => SayilanKasa - BeklenenKasa;

    /// <summary>Her gişe işleminden önce çağrılır: vardiya açık, gişe kilitsiz olmalı.</summary>
    public void IslemeHazirOlmali()
    {
        if (!AcikMi) throw new GecersizIslemException("Vardiya kapalı. Önce yeni vardiya açın.");
        Gise.KilitliOlmamali();
    }

    public void Kapat(decimal sayilanKasa, IReadOnlyCollection<Islem> vardiyaIslemleri)
    {
        IslemeHazirOlmali();
        Para.NegatifOlmamali(sayilanKasa);

        BeklenenKasa = AcilisKasasi + vardiyaIslemleri.Sum(i => i.KasaEtkisi);
        BankaToplami = vardiyaIslemleri.Where(i => i.OdemeTuru == OdemeTuru.BankaKarti).Sum(i => i.Tutar);
        SayilanKasa = sayilanKasa;
        KapanisZamani = DateTime.Now;
    }
}
