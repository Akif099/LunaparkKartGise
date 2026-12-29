using Lunapark.Core.Istisnalar;

namespace Lunapark.Core.Varliklar;

/// <summary>
/// Lunaparkın elindeki fiziksel kart. Boşta durur, depozito karşılığı müşteriye verilir,
/// bakiyesi bitince geri alınıp başka müşteriye yeniden verilebilir.
/// Bakiye yalnızca buradaki metotlarla değişir ve her değişiklik bir Islem üretir.
/// </summary>
public class Kart : TemelVarlik
{
    public const decimal DepozitoTutari = 20m;

    private readonly List<Islem> _islemler = new();

    private Kart() { KartNo = ""; } // EF Core için

    public Kart(string kartNo)
    {
        if (string.IsNullOrWhiteSpace(kartNo))
            throw new GecersizIslemException("Kart numarası boş olamaz.");
        KartNo = kartNo.Trim();
    }

    public string KartNo { get; private set; }
    public decimal Bakiye { get; private set; }
    public KartDurumu Durum { get; private set; } = KartDurumu.Bosta;

    /// <summary>Kart her yeni müşteriye verildiğinde artar; müşterilerin geçmişi böylece ayrılır.</summary>
    public int KullanimNo { get; private set; }
    public IReadOnlyCollection<Islem> Islemler => _islemler;

    public Islem MusteriyeVer(Odeme odeme, Vardiya vardiya)
    {
        vardiya.IslemeHazirOlmali();
        if (Durum != KartDurumu.Bosta) throw new KartKullanilamazException(KartNo, Durum);

        Durum = KartDurumu.Musteride;
        KullanimNo++;
        return Ekle(new Islem(this, IslemTuru.Depozito, DepozitoTutari, odeme.KasayaGiren(DepozitoTutari))
        {
            Vardiya = vardiya, OdemeTuru = odeme.Tur,
        });
    }

    public Islem Yukle(decimal tutar, Odeme odeme, Vardiya vardiya)
    {
        vardiya.IslemeHazirOlmali();
        MusterideOlmali();
        Para.Dogrula(tutar);

        Bakiye += tutar;
        return Ekle(new Islem(this, IslemTuru.Yukleme, tutar, odeme.KasayaGiren(tutar))
        {
            Vardiya = vardiya, OdemeTuru = odeme.Tur,
        });
    }

    public Islem Harca(Oyuncak oyuncak)
    {
        oyuncak.AcikOlmali();
        MusterideOlmali();
        if (Bakiye < oyuncak.Fiyat) throw new YetersizBakiyeException(Bakiye, oyuncak.Fiyat);

        Bakiye -= oyuncak.Fiyat;
        return Ekle(new Islem(this, IslemTuru.Harcama, oyuncak.Fiyat, 0) { Oyuncak = oyuncak });
    }

    /// <summary>Bakiyesi biten kartı geri alır, müşteriye depozitosunu nakit verir.</summary>
    public Islem GeriAl(Vardiya vardiya)
    {
        vardiya.IslemeHazirOlmali();
        MusterideOlmali();
        if (Bakiye > 0)
            throw new GecersizIslemException($"Kartta {Bakiye:N2} TL var. Kart ancak bakiye bitince geri alınır.");

        Durum = KartDurumu.Bosta;
        return Ekle(new Islem(this, IslemTuru.DepozitoIadesi, DepozitoTutari, -DepozitoTutari) { Vardiya = vardiya });
    }

    /// <summary>Kalan paranın istisnai olarak geri verilmesi. Yönetici onayı ve neden zorunludur.</summary>
    public Islem KalanParayiIadeEt(Vardiya vardiya, Personel onaylayan, string neden)
    {
        vardiya.IslemeHazirOlmali();
        MusterideOlmali();
        onaylayan.YoneticiOlmali();
        if (Bakiye <= 0) throw new GecersizIslemException("Kartta iade edilecek para yok.");
        if (string.IsNullOrWhiteSpace(neden)) throw new GecersizIslemException("İade nedenini yazın.");

        decimal tutar = Bakiye;
        Bakiye = 0;
        return Ekle(new Islem(this, IslemTuru.BakiyeIadesi, tutar, -tutar)
        {
            Vardiya = vardiya, Onaylayan = onaylayan, Aciklama = neden.Trim(),
        });
    }

    public void KayipBildir()
    {
        MusterideOlmali();
        Durum = KartDurumu.Kayip;
    }

    public void Bulundu()
    {
        if (Durum != KartDurumu.Kayip)
            throw new GecersizIslemException("Bu kart kayıp olarak işaretli değil.");
        Durum = KartDurumu.Musteride;
    }

    public override string ToString() => $"{KartNo} - {Bakiye:N2} TL";

    private void MusterideOlmali()
    {
        if (Durum != KartDurumu.Musteride) throw new KartKullanilamazException(KartNo, Durum);
    }

    private Islem Ekle(Islem islem)
    {
        _islemler.Add(islem);
        return islem;
    }
}
