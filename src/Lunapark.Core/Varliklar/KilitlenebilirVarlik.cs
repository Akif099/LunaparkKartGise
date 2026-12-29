using Lunapark.Core.Istisnalar;

namespace Lunapark.Core.Varliklar;

/// <summary>Yöneticinin uzaktan kilitleyebildiği noktaların (gişe ve oyuncak) ortak atası.</summary>
public abstract class KilitlenebilirVarlik : TemelVarlik
{
    public string Ad { get; protected set; } = "";
    public bool Kilitli { get; private set; }
    public string? KilitNedeni { get; private set; }

    /// <summary>Ekranda ve kayıtlarda görünen tür adı.</summary>
    public abstract string TurAdi { get; }

    public void Kilitle(string neden)
    {
        if (Kilitli)
            throw new GecersizIslemException($"{Ad} zaten kilitli.");
        if (string.IsNullOrWhiteSpace(neden))
            throw new GecersizIslemException("Kilitleme nedenini yazın.");
        Kilitli = true;
        KilitNedeni = neden.Trim();
    }

    public void KilidiAc()
    {
        if (!Kilitli)
            throw new GecersizIslemException($"{Ad} zaten açık.");
        Kilitli = false;
        KilitNedeni = null;
    }

    public void KilitliOlmamali()
    {
        if (Kilitli) throw new KilitliException(Ad);
    }

    protected static string AdDogrula(string ad)
        => string.IsNullOrWhiteSpace(ad) ? throw new GecersizIslemException("Ad boş olamaz.") : ad.Trim();
}
