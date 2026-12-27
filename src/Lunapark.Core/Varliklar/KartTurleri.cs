namespace Lunapark.Core.Varliklar;

/// <summary>İndirimsiz kart.</summary>
public class StandartKart : Kart
{
    public StandartKart(string kartNo, string? sahipAdi = null) : base(kartNo, sahipAdi) { }

    public override KartTuru Tur => KartTuru.Standart;
    public override decimal UcretHesapla(decimal listeFiyati) => listeFiyati;
}

/// <summary>Öğrenciye indirimli kart.</summary>
public class OgrenciKart : Kart
{
    public const decimal IndirimOrani = 0.20m;

    public OgrenciKart(string kartNo, string? sahipAdi = null) : base(kartNo, sahipAdi) { }

    public override KartTuru Tur => KartTuru.Ogrenci;
    public override decimal UcretHesapla(decimal listeFiyati)
        => Para.Yuvarla(listeFiyati * (1 - IndirimOrani));
}

/// <summary>En yüksek indirimi alan kart.</summary>
public class VipKart : Kart
{
    public const decimal IndirimOrani = 0.30m;

    public VipKart(string kartNo, string? sahipAdi = null) : base(kartNo, sahipAdi) { }

    public override KartTuru Tur => KartTuru.Vip;
    public override decimal UcretHesapla(decimal listeFiyati)
        => Para.Yuvarla(listeFiyati * (1 - IndirimOrani));
}
