using Lunapark.Core.Istisnalar;

namespace Lunapark.Core.Varliklar;

/// <summary>
/// Bütün kart türlerinin ortak davranışı. Bakiye dışarıdan değiştirilemez;
/// yalnızca Yukle, Harca ve IadeEt metotlarıyla değişir ve her değişiklik bir Islem üretir.
/// </summary>
public abstract class Kart : TemelVarlik
{
    private readonly List<Islem> _islemler = new();

    protected Kart(string kartNo, string? sahipAdi)
    {
        if (string.IsNullOrWhiteSpace(kartNo))
            throw new GecersizIslemException("Kart numarası boş olamaz.");

        KartNo = kartNo.Trim();
        SahipAdi = string.IsNullOrWhiteSpace(sahipAdi) ? null : sahipAdi.Trim();
    }

    public string KartNo { get; private set; }
    public string? SahipAdi { get; private set; }
    public decimal Bakiye { get; private set; }
    public KartDurumu Durum { get; private set; } = KartDurumu.Aktif;
    public DateTime AcilisTarihi { get; private set; } = DateTime.Now;
    public IReadOnlyCollection<Islem> Islemler => _islemler;

    public abstract KartTuru Tur { get; }

    /// <summary>Oyuncağın liste fiyatından bu kartın ödeyeceği ücreti hesaplar.</summary>
    public abstract decimal UcretHesapla(decimal listeFiyati);

    public Islem Yukle(decimal tutar, Vardiya vardiya)
    {
        AktifOlmali();
        Para.Dogrula(tutar);
        vardiya.AcikOlmali();

        Bakiye += tutar;
        return IslemEkle(new Islem(IslemTuru.Yukleme, tutar, Bakiye, vardiya, null));
    }

    public Islem Harca(Oyuncak oyuncak)
    {
        AktifOlmali();
        oyuncak.AcikOlmali();

        decimal ucret = UcretHesapla(oyuncak.Fiyat);
        BakiyeYetmeli(ucret);

        Bakiye -= ucret;
        return IslemEkle(new Islem(IslemTuru.Harcama, ucret, Bakiye, null, oyuncak));
    }

    public Islem IadeEt(decimal tutar, Vardiya vardiya)
    {
        AktifOlmali();
        Para.Dogrula(tutar);
        vardiya.AcikOlmali();
        BakiyeYetmeli(tutar);

        Bakiye -= tutar;
        return IslemEkle(new Islem(IslemTuru.Iade, tutar, Bakiye, vardiya, null));
    }

    public void KayipBildir()
    {
        AktifOlmali();
        Durum = KartDurumu.Kayip;
    }

    public void YenidenAktifEt()
    {
        if (Durum != KartDurumu.Kayip)
            throw new GecersizIslemException("Yalnızca kayıp bildirilen kart yeniden açılabilir.");
        Durum = KartDurumu.Aktif;
    }

    public void Kapat()
    {
        AktifOlmali();
        if (Bakiye > 0)
            throw new GecersizIslemException($"Kartta {Bakiye:N2} TL var. Önce iade yapın.");
        Durum = KartDurumu.Kapali;
    }

    public override string ToString() => $"{KartNo} ({Tur.Metin()}) - {Bakiye:N2} TL";

    private void AktifOlmali()
    {
        if (Durum != KartDurumu.Aktif)
            throw new KartKullanilamazException(KartNo, Durum);
    }

    private void BakiyeYetmeli(decimal gereken)
    {
        if (Bakiye < gereken)
            throw new YetersizBakiyeException(Bakiye, gereken);
    }

    private Islem IslemEkle(Islem islem)
    {
        _islemler.Add(islem);
        return islem;
    }
}
