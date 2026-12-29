namespace Lunapark.Core.Varliklar;

/// <summary>Kimin neyi, ne zaman ve neden kilitlediğinin değişmez kaydı.</summary>
public class KilitKaydi : TemelVarlik
{
    private KilitKaydi() { Yer = ""; Personel = null!; } // EF Core için

    public KilitKaydi(KilitlenebilirVarlik yer, Personel personel, string? neden)
    {
        Yer = yer.Ad;
        Kilitlendi = yer.Kilitli;
        Neden = neden;
        Personel = personel;
        Tarih = DateTime.Now;
    }

    public string Yer { get; private set; }
    public bool Kilitlendi { get; private set; }
    public string? Neden { get; private set; }
    public DateTime Tarih { get; private set; }
    public int PersonelId { get; private set; }
    public Personel Personel { get; private set; }
}
