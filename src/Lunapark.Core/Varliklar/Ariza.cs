using Lunapark.Core.Istisnalar;

namespace Lunapark.Core.Varliklar;

/// <summary>Bir oyuncağın arızalanıp tamir edilene kadar geçen süresi ve bunu gören gişeler.</summary>
public class Ariza : TemelVarlik
{
    private readonly List<ArizaOnayi> _onaylar = new();

    private Ariza() { Oyuncak = null!; Bildiren = null!; } // EF Core için

    public Ariza(Oyuncak oyuncak, Personel bildiren)
    {
        bildiren.YoneticiOlmali();
        if (oyuncak.Durum != OyuncakDurumu.Acik)
            throw new GecersizIslemException($"{oyuncak.Ad} zaten hizmet vermiyor (durum: {oyuncak.Durum.Metin()}).");

        oyuncak.DurumDegistir(OyuncakDurumu.Arizali);
        Oyuncak = oyuncak;
        Bildiren = bildiren;
        Baslangic = DateTime.Now;
    }

    public int OyuncakId { get; private set; }
    public Oyuncak Oyuncak { get; private set; }
    public int BildirenId { get; private set; }
    public Personel Bildiren { get; private set; }
    public DateTime Baslangic { get; private set; }

    /// <summary>Tamir edildiği an. Boşsa arıza sürüyordur.</summary>
    public DateTime? Bitis { get; private set; }
    public IReadOnlyCollection<ArizaOnayi> Onaylar => _onaylar;

    public ArizaOnayi? Onay(int vardiyaId) => _onaylar.FirstOrDefault(o => o.VardiyaId == vardiyaId);

    /// <summary>Gişe görevlisi arızayı gördüğünü bildirir. İkinci kez basılırsa ilk kayıt kalır.</summary>
    public void Goruldu(Vardiya vardiya)
    {
        if (Onay(vardiya.Id) is null) _onaylar.Add(new ArizaOnayi(vardiya));
    }

    public void TamirEdildi()
    {
        if (Bitis is not null) throw new GecersizIslemException($"{Oyuncak.Ad} zaten tamir edilmiş.");
        Bitis = DateTime.Now;
        Oyuncak.DurumDegistir(OyuncakDurumu.Acik);
    }
}

/// <summary>Bir gişenin arıza bildirimini gördüğü an.</summary>
public class ArizaOnayi : TemelVarlik
{
    private ArizaOnayi() { Vardiya = null!; } // EF Core için

    public ArizaOnayi(Vardiya vardiya)
    {
        Vardiya = vardiya;
        Zaman = DateTime.Now;
    }

    public int ArizaId { get; private set; }
    public int VardiyaId { get; private set; }
    public Vardiya Vardiya { get; private set; }
    public DateTime Zaman { get; private set; }
}
