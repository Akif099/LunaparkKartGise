using System.Globalization;

namespace Lunapark.Core;

/// <summary>Türkçe kurallarıyla metin karşılaştırma: "IŞIK" ile "ışık" aynıdır.</summary>
public static class Metinler
{
    public static readonly StringComparer Karsilastirici =
        StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);

    public static bool Ayni(string a, string b) => Karsilastirici.Equals(a, b);
}
