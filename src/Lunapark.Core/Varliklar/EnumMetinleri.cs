namespace Lunapark.Core.Varliklar;

/// <summary>Enum değerlerinin ekranda görünecek Türkçe karşılıkları.</summary>
public static class EnumMetinleri
{
    public static string Metin(this KartTuru tur) => tur switch
    {
        KartTuru.Ogrenci => "Öğrenci",
        KartTuru.Vip => "VIP",
        _ => "Standart",
    };

    public static string Metin(this KartDurumu durum) => durum switch
    {
        KartDurumu.Kayip => "Kayıp",
        KartDurumu.Kapali => "Kapalı",
        _ => "Aktif",
    };

    public static string Metin(this OyuncakDurumu durum) => durum switch
    {
        OyuncakDurumu.Bakimda => "Bakımda",
        OyuncakDurumu.Kapali => "Kapalı",
        _ => "Açık",
    };

    public static string Metin(this IslemTuru tur) => tur switch
    {
        IslemTuru.Yukleme => "Yükleme",
        IslemTuru.Iade => "İade",
        _ => "Harcama",
    };

    public static string Metin(this PersonelRolu rol)
        => rol == PersonelRolu.Yonetici ? "Yönetici" : "Gişe görevlisi";
}
