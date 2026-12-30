using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;
using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Servisler;

/// <summary>Kart tanıtma, gişe ve el terminali işlemleri.</summary>
public class KartServisi
{
    private readonly IVeriOturumu _veri;

    public KartServisi(IVeriOturumu veri) => _veri = veri;

    // ---------- Yönetici ----------

    public List<Kart> Listele() => _veri.Kartlar.Listele().OrderBy(k => k.KartNo.Length).ThenBy(k => k.KartNo).ToList();

    /// <summary>Üzerinde kodu yazılı kartı sisteme tanıtır. Tanıtılmayan kart hiçbir yerde çalışmaz.</summary>
    public Kart Tanit(string kartNo)
    {
        var kart = new Kart(kartNo);
        if (_veri.Kartlar.VarMi(k => k.KartNo == kart.KartNo))
            throw new GecersizIslemException($"{kart.KartNo} numaralı kart zaten tanıtılmış.");
        _veri.Kartlar.Ekle(kart);
        _veri.Kaydet();
        return kart;
    }

    /// <summary>1001'den başlayarak kullanılmayan ilk numaralarla istenen sayıda kart ekler.</summary>
    public List<Kart> TopluTanit(int adet)
    {
        if (adet is < 1 or > 500) throw new GecersizIslemException("Bir seferde 1 ile 500 arası kart eklenebilir.");

        HashSet<string> kullanilan = _veri.Kartlar.Listele().Select(k => k.KartNo).ToHashSet();
        List<Kart> yeniler = Enumerable.Range(1001, kullanilan.Count + adet)
            .Select(no => no.ToString()).Where(no => !kullanilan.Contains(no))
            .Take(adet).Select(no => new Kart(no)).ToList();
        yeniler.ForEach(_veri.Kartlar.Ekle);
        _veri.Kaydet();
        return yeniler;
    }

    public void Sil(string kartNo)
    {
        Kart kart = Getir(kartNo);
        if (_veri.Islemler.VarMi(i => i.KartId == kart.Id))
            throw new GecersizIslemException("Kullanılmış kart silinemez, işlem kayıtları bozulur.");
        _veri.Kartlar.Sil(kart);
        _veri.Kaydet();
    }

    // ---------- Gişe ----------

    public Kart Getir(string kartNo)
    {
        string aranan = kartNo.Trim();
        return _veri.Kartlar.Bul(k => k.KartNo == aranan)
            ?? throw new KartTaninmadiException(aranan);
    }

    /// <summary>Boştaki kartı verir: alınan paranın 20 TL'si depozito olur, kalanı yüklenir.</summary>
    public void MusteriyeVer(string kartNo, decimal alinanTutar, OdemeTuru odemeTuru, int vardiyaId)
    {
        if (alinanTutar < Kart.DepozitoTutari)
            throw new GecersizIslemException($"Yeni kart için en az {Kart.DepozitoTutari:N0} TL depozito alınmalıdır.");

        Kart kart = Getir(kartNo);
        Vardiya vardiya = SatisIcinVardiya(vardiyaId);
        Odeme odeme = Odeme.Olustur(odemeTuru);

        kart.MusteriyeVer(odeme, vardiya);
        decimal kalan = alinanTutar - Kart.DepozitoTutari;
        if (kalan > 0) kart.Yukle(kalan, odeme, vardiya);
        _veri.Kaydet();
    }

    public void Yukle(string kartNo, decimal tutar, OdemeTuru odemeTuru, int vardiyaId)
    {
        Getir(kartNo).Yukle(tutar, Odeme.Olustur(odemeTuru), SatisIcinVardiya(vardiyaId));
        _veri.Kaydet();
    }

    public void GeriAl(string kartNo, int vardiyaId)
    {
        Getir(kartNo).GeriAl(VardiyaGetir(vardiyaId));
        _veri.Kaydet();
    }

    public void KalanParayiIadeEt(string kartNo, string neden, string yoneticiAdi, string yoneticiSifresi, int vardiyaId)
    {
        Personel yonetici = new PersonelServisi(_veri).GirisYap(yoneticiAdi, yoneticiSifresi);
        Getir(kartNo).KalanParayiIadeEt(VardiyaGetir(vardiyaId), yonetici, neden);
        _veri.Kaydet();
    }

    public void KayipDegistir(string kartNo, bool kayip, int vardiyaId)
    {
        VardiyaGetir(vardiyaId).IslemeHazirOlmali();
        Kart kart = Getir(kartNo);
        if (kayip) kart.KayipBildir();
        else kart.Bulundu();
        _veri.Kaydet();
    }

    /// <summary>Kartın şu anki müşterisine ait işlemler, yeniden eskiye.</summary>
    public List<Islem> Gecmis(Kart kart)
        => _veri.Islemler.Listele(i => i.KartId == kart.Id && i.KullanimNo == kart.KullanimNo,
                nameof(Islem.Kart), nameof(Islem.Oyuncak), "Vardiya.Gise")
            .OrderByDescending(i => i.Id).ToList();

    // ---------- El terminali ----------

    public Islem OyuncagaBin(string kartNo, int oyuncakId)
    {
        Oyuncak oyuncak = new OyuncakServisi(_veri).Getir(oyuncakId);
        Islem islem = Getir(kartNo).Harca(oyuncak);
        _veri.Kaydet();
        return islem;
    }

    /// <summary>Arıza bildirimini onaylamayan gişe satış yapamaz; iade ve kart geri alma etkilenmez.</summary>
    private Vardiya SatisIcinVardiya(int id)
    {
        Vardiya vardiya = VardiyaGetir(id);
        new ArizaServisi(_veri).HepsiGorulmusOlmali(id);
        return vardiya;
    }

    private Vardiya VardiyaGetir(int id) => new VardiyaServisi(_veri).Getir(id);
}
