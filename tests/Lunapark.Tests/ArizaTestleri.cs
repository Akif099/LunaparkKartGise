using Lunapark.Core.Istisnalar;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;

namespace Lunapark.Tests;

public class ArizaTestleri : IDisposable
{
    private readonly TestVeritabani _t = new();
    public void Dispose() => _t.Dispose();

    private void Bildir() => _t.Yap(o => new ArizaServisi(o).Bildir(_t.OyuncakId, _t.YoneticiId));
    private void TamirEt() => _t.Yap(o => new ArizaServisi(o).TamirEdildi(_t.OyuncakId, _t.YoneticiId));
    private void Gor(int vardiyaId) => _t.Yap(o => new ArizaServisi(o).Goruldu(new ArizaServisi(o).Surenler().Select(a => a.Id).ToList(), vardiyaId));
    private void Yukle(string no, int vardiyaId) => _t.Yap(o => new KartServisi(o).Yukle(no, 50, OdemeTuru.Nakit, vardiyaId));

    private int IkinciGise()
    {
        int gise = _t.Calistir(o => new GiseServisi(o).Ekle("Gişe 2").Id);
        int kisi = _t.Calistir(o => new PersonelServisi(o).Ekle("İkinci Görevli", "gise2", TestVeritabani.Sifre, PersonelRolu.Gise).Id);
        return _t.Calistir(o => new VardiyaServisi(o).Ac(kisi, gise, 0).Id);
    }

    [Fact]
    public void Ariza_onaylanana_kadar_satis_durur_sonra_bir_daha_sorulmaz()
    {
        string no = _t.KartVer(100);
        _t.Yap(o => new KartServisi(o).Tanit("1002"));
        Bildir();

        Assert.Throws<ArizaGorulmediException>(() => Yukle(no, _t.VardiyaId));
        Assert.Throws<ArizaGorulmediException>(() => _t.Yap(o => new KartServisi(o).MusteriyeVer("1002", 100, OdemeTuru.Nakit, _t.VardiyaId)));
        Assert.Equal(100m, _t.Bakiye(no));

        Gor(_t.VardiyaId);
        Yukle(no, _t.VardiyaId);
        Yukle(no, _t.VardiyaId);
        Assert.Equal(200m, _t.Bakiye(no));
    }

    [Fact]
    public void Her_gise_kendi_onayini_verir_ve_yonetici_kimin_gordugunu_izler()
    {
        string no = _t.KartVer(100);
        int ikinci = IkinciGise();
        Bildir();
        Gor(_t.VardiyaId);

        Yukle(no, _t.VardiyaId);
        Assert.Throws<ArizaGorulmediException>(() => Yukle(no, ikinci));
        ArizaDurumu d = Assert.Single(_t.Calistir(o => new IzlemeServisi(o).Bugun()).Arizalar);
        Assert.StartsWith("Gişe 1 gördü", d.Giseler);
        Assert.EndsWith("Gişe 2 BEKLİYOR", d.Giseler);
        Assert.False(d.HepsiGordu);

        Gor(ikinci);
        Assert.True(_t.Calistir(o => new IzlemeServisi(o).Bugun()).Arizalar[0].HepsiGordu);
    }

    [Fact]
    public void Sonradan_acilan_vardiya_da_onay_verir()
    {
        string no = _t.KartVer(100);
        Bildir();
        int ikinci = IkinciGise();
        Assert.Throws<ArizaGorulmediException>(() => Yukle(no, ikinci));
    }

    [Fact]
    public void Arizali_oyuncakta_para_dusmez_tamirden_sonra_calisir()
    {
        string no = _t.KartVer(100);
        Bildir();
        Assert.Throws<OyuncakKapaliException>(() => _t.Yap(o => new KartServisi(o).OyuncagaBin(no, _t.OyuncakId)));

        TamirEt(); // Hiç onaylanmasa da satış açılır.
        Yukle(no, _t.VardiyaId);
        _t.Yap(o => new KartServisi(o).OyuncagaBin(no, _t.OyuncakId));
        Assert.Equal(50m, _t.Bakiye(no));
        Assert.Equal(new[] { "Dönme Dolap" }, _t.Calistir(o => new ArizaServisi(o).TamirEdilenler(DateTime.Now.AddMinutes(-1))));
    }

    [Fact]
    public void Yeniden_arizalanirsa_yeniden_onay_istenir()
    {
        string no = _t.KartVer(100);
        Bildir();
        Gor(_t.VardiyaId);
        TamirEt();
        Bildir();
        Assert.Throws<ArizaGorulmediException>(() => Yukle(no, _t.VardiyaId));
        Assert.Empty(_t.Calistir(o => new ArizaServisi(o).TamirEdilenler(DateTime.Now.AddMinutes(-1))));
    }

    [Fact]
    public void Ekranda_gorunmeyen_yeni_ariza_onaylanmis_sayilmaz()
    {
        string no = _t.KartVer(100);
        int ikinci = _t.Calistir(o => new OyuncakServisi(o).Ekle("Gondol", 120, 0).Id);
        Bildir();
        List<int> gorunen = _t.Calistir(o => new ArizaServisi(o).Surenler().Select(a => a.Id).ToList());
        _t.Yap(o => new ArizaServisi(o).Bildir(ikinci, _t.YoneticiId));
        _t.Yap(o => new ArizaServisi(o).Goruldu(gorunen, _t.VardiyaId));

        var hata = Assert.Throws<ArizaGorulmediException>(() => Yukle(no, _t.VardiyaId));
        Assert.Contains("Gondol", hata.Message);
        Assert.DoesNotContain("Dönme Dolap", hata.Message);
    }

    [Fact]
    public void Ariza_iadeyi_ve_kart_geri_almayi_engellemez()
    {
        string no = _t.KartVer(100);
        Bildir();
        _t.Yap(o => new KartServisi(o).KalanParayiIadeEt(no, "Gondol arızalı", "mudur", TestVeritabani.Sifre, _t.VardiyaId));
        _t.Yap(o => new KartServisi(o).GeriAl(no, _t.VardiyaId));
        Assert.Equal(0m, _t.Bakiye(no));
    }

    [Fact]
    public void Arizayi_yalnizca_yonetici_bildirir_ve_kapatir()
    {
        Assert.Throws<GecersizIslemException>(() => _t.Yap(o => new ArizaServisi(o).Bildir(_t.OyuncakId, _t.PersonelId)));
        Bildir();
        Assert.Throws<GecersizIslemException>(Bildir);
        Assert.Throws<GecersizIslemException>(() => _t.Yap(o => new ArizaServisi(o).TamirEdildi(_t.OyuncakId, _t.PersonelId)));
    }

    [Fact]
    public void Oyuncak_duzenleme_ekrani_arizayi_gizlice_kapatamaz()
    {
        Assert.Throws<GecersizIslemException>(() => _t.Yap(o => new OyuncakServisi(o).Guncelle(_t.OyuncakId, "Dönme Dolap", 100, 0, OyuncakDurumu.Arizali)));
        Bildir();
        Assert.Throws<GecersizIslemException>(() => _t.Yap(o => new OyuncakServisi(o).Guncelle(_t.OyuncakId, "Dönme Dolap", 100, 0, OyuncakDurumu.Acik)));
        _t.Yap(o => new OyuncakServisi(o).Guncelle(_t.OyuncakId, "Dönme Dolap", 110, 0, OyuncakDurumu.Arizali)); // Fiyat değişebilir
        Assert.Throws<GecersizIslemException>(() => _t.Yap(o => new OyuncakServisi(o).Sil(_t.OyuncakId)));
    }
}
