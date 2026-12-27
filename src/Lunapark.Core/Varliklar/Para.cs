using Lunapark.Core.Istisnalar;

namespace Lunapark.Core.Varliklar;

/// <summary>Para tutarlarının ortak kuralları.</summary>
public static class Para
{
    public static decimal Yuvarla(decimal tutar)
        => Math.Round(tutar, 2, MidpointRounding.AwayFromZero);

    public static void Dogrula(decimal tutar)
    {
        if (tutar <= 0)
            throw new GecersizIslemException("Tutar sıfırdan büyük olmalıdır.");
        KurusKontrol(tutar);
    }

    public static void NegatifOlmamali(decimal tutar)
    {
        if (tutar < 0)
            throw new GecersizIslemException("Tutar negatif olamaz.");
        KurusKontrol(tutar);
    }

    private static void KurusKontrol(decimal tutar)
    {
        if (tutar != Yuvarla(tutar))
            throw new GecersizIslemException("Tutar en fazla iki ondalık basamak içerebilir.");
    }
}
