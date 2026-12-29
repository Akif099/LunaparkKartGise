using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Istisnalar;

/// <summary>
/// İş kuralı hatalarının atası. Arayüz bunu yakalayıp mesajı kullanıcıya gösterir;
/// beklenmeyen hatalar ayrı ele alınır.
/// </summary>
public abstract class LunaparkException : Exception
{
    protected LunaparkException(string mesaj) : base(mesaj) { }
}

public class GecersizIslemException : LunaparkException
{
    public GecersizIslemException(string mesaj) : base(mesaj) { }
}

public class KayitBulunamadiException : LunaparkException
{
    public KayitBulunamadiException(string mesaj) : base(mesaj) { }
}

public class YetersizBakiyeException : LunaparkException
{
    public YetersizBakiyeException(decimal bakiye, decimal gereken)
        : base($"Yetersiz bakiye. Bakiye: {bakiye:N2} TL, gereken: {gereken:N2} TL.")
    {
        Bakiye = bakiye;
        Gereken = gereken;
    }

    public decimal Bakiye { get; }
    public decimal Gereken { get; }
}

public class KartKullanilamazException : LunaparkException
{
    public KartKullanilamazException(string kartNo, KartDurumu durum)
        : base($"{kartNo} numaralı kart kullanılamaz (durum: {durum.Metin()}).") { }
}

public class KilitliException : LunaparkException
{
    public KilitliException(string yer)
        : base($"{yer} yönetici tarafından kilitlendi. Yöneticinize başvurun.") { }
}

public class OyuncakKapaliException : LunaparkException
{
    public OyuncakKapaliException(string ad, OyuncakDurumu durum)
        : base($"{ad} şu an hizmet vermiyor (durum: {durum.Metin()}).") { }
}
