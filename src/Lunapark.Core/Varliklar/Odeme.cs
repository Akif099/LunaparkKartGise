namespace Lunapark.Core.Varliklar;

/// <summary>
/// Müşterinin ödeme şekli. Her tür, çekmecedeki nakdi nasıl etkilediğini kendisi bilir;
/// kasa hesabı ödemenin türünü sormadan yapılır.
/// </summary>
public abstract class Odeme
{
    public abstract OdemeTuru Tur { get; }

    /// <summary>Bu tutar alındığında gişe çekmecesine giren nakit.</summary>
    public abstract decimal KasayaGiren(decimal tutar);

    public static Odeme Olustur(OdemeTuru tur)
        => tur == OdemeTuru.Nakit ? new NakitOdeme() : new BankaKartiOdeme();
}

public class NakitOdeme : Odeme
{
    public override OdemeTuru Tur => OdemeTuru.Nakit;
    public override decimal KasayaGiren(decimal tutar) => tutar;
}

/// <summary>Para bankaya gider, çekmeceye girmez.</summary>
public class BankaKartiOdeme : Odeme
{
    public override OdemeTuru Tur => OdemeTuru.BankaKarti;
    public override decimal KasayaGiren(decimal tutar) => 0;
}
