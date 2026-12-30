namespace Lunapark.Core.Varliklar;

/// <summary>Enum değerlerinin ekranda görünecek Türkçe karşılıkları.</summary>
public static class EnumMetinleri
{
    public static string Metin(this KartDurumu durum) => durum switch
    {
        KartDurumu.Musteride => "Müşteride",
        KartDurumu.Kayip => "Kayıp",
        _ => "Boşta",
    };

    public static string Metin(this OyuncakDurumu durum) => durum switch
    {
        OyuncakDurumu.Bakimda => "Bakımda",
        OyuncakDurumu.Kapali => "Kapalı",
        OyuncakDurumu.Arizali => "Arızalı",
        _ => "Açık",
    };

    public static string Metin(this IslemTuru tur) => tur switch
    {
        IslemTuru.Depozito => "Kart depozitosu",
        IslemTuru.Yukleme => "Yükleme",
        IslemTuru.DepozitoIadesi => "Depozito iadesi",
        IslemTuru.BakiyeIadesi => "Kalan para iadesi",
        _ => "Harcama",
    };

    public static string Metin(this OdemeTuru tur) => tur == OdemeTuru.Nakit ? "Nakit" : "Banka kartı";

    public static string Metin(this PersonelRolu rol)
        => rol == PersonelRolu.Yonetici ? "Yönetici" : "Gişe görevlisi";
}
