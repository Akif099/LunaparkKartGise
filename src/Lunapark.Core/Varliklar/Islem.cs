namespace Lunapark.Core.Varliklar;

/// <summary>Karttaki tek bir para hareketi. Oluştuktan sonra değiştirilemez.</summary>
public class Islem : TemelVarlik
{
    private Islem() { } // EF Core için

    internal Islem(IslemTuru tur, decimal tutar, decimal sonrakiBakiye, Vardiya? vardiya, Oyuncak? oyuncak)
    {
        Tur = tur;
        Tutar = tutar;
        SonrakiBakiye = sonrakiBakiye;
        Vardiya = vardiya;
        Oyuncak = oyuncak;
        Tarih = DateTime.Now;
    }

    public IslemTuru Tur { get; private set; }
    public decimal Tutar { get; private set; }
    public decimal SonrakiBakiye { get; private set; }
    public DateTime Tarih { get; private set; }

    public int KartId { get; private set; }

    /// <summary>Yükleme ve iadede dolu; turnikedeki harcamada boştur.</summary>
    public int? VardiyaId { get; private set; }
    public Vardiya? Vardiya { get; private set; }

    /// <summary>Yalnızca harcamada doludur.</summary>
    public int? OyuncakId { get; private set; }
    public Oyuncak? Oyuncak { get; private set; }
}
