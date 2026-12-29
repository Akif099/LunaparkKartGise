using Lunapark.Core.Istisnalar;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;

namespace Lunapark.Tests;

public class GiseTestleri : IDisposable
{
    private readonly TestVeritabani _t = new();
    public void Dispose() => _t.Dispose();

    [Fact]
    public void Gise_listesinde_butun_kartlar_gorunur_baska_gise_ve_oyuncak_gorunmez()
    {
        _t.KartVer(100, no: "1001");
        _t.KartVer(200, no: "1002");
        _t.Yap(o => new KartServisi(o).OyuncagaBin("1001", _t.OyuncakId));
        int digerGise = _t.Calistir(o => new GiseServisi(o).Ekle("Gişe 2").Id);

        List<Islem> islemler = _t.Calistir(o => new GiseServisi(o).BugunkuIslemler(_t.GiseId));
        Assert.Equal(new[] { "1002", "1002", "1001", "1001" }, islemler.Select(i => i.Kart.KartNo));
        Assert.Empty(_t.Calistir(o => new GiseServisi(o).BugunkuIslemler(digerGise)));
    }

    [Fact]
    public void Kasada_yalnizca_nakit_beklenir_banka_ayri_tutulur()
    {
        string nakit = _t.KartVer(80); // Kasaya 100
        _t.KartVer(480, OdemeTuru.BankaKarti, "1002"); // Bankaya 500
        _t.Yap(o => new KartServisi(o).KalanParayiIadeEt(nakit, "Yardım", "mudur", TestVeritabani.Sifre, _t.VardiyaId)); // -80
        _t.Yap(o => new KartServisi(o).GeriAl(nakit, _t.VardiyaId)); // -20
        _t.Yap(o => new KartServisi(o).Yukle("1002", 40, OdemeTuru.Nakit, _t.VardiyaId)); // +40
        _t.Yap(o => new KartServisi(o).OyuncagaBin("1002", _t.OyuncakId)); // Kasayı etkilemez

        Vardiya v = _t.Calistir(o => new VardiyaServisi(o).Kapat(_t.VardiyaId, 530));
        Assert.Equal(540m, v.BeklenenKasa); // 500 + 100 - 80 - 20 + 40
        Assert.Equal(500m, v.BankaToplami);
        Assert.Equal(-10m, v.KasaFarki);
        Assert.Throws<GecersizIslemException>(() => _t.Yap(o => new KartServisi(o).Yukle("1002", 50, OdemeTuru.Nakit, _t.VardiyaId)));
    }

    [Fact]
    public void Kilitli_gisede_hicbir_islem_yapilamaz_acilinca_devam_eder()
    {
        string no = _t.KartVer(100);
        _t.Yap(o => new GiseServisi(o).GiseKilidiDegistir(_t.GiseId, true, "Şüpheli yükleme", _t.YoneticiId));

        void Reddedilmeli(Action<KartServisi> adim)
            => Assert.Throws<KilitliException>(() => _t.Yap(o => adim(new KartServisi(o))));
        Reddedilmeli(s => s.Yukle(no, 50, OdemeTuru.Nakit, _t.VardiyaId));
        Reddedilmeli(s => s.GeriAl(no, _t.VardiyaId));
        Reddedilmeli(s => s.KayipDegistir(no, true, _t.VardiyaId));
        Reddedilmeli(s => s.KalanParayiIadeEt(no, "x", "mudur", TestVeritabani.Sifre, _t.VardiyaId));
        Assert.Throws<KilitliException>(() => _t.Yap(o => new VardiyaServisi(o).Kapat(_t.VardiyaId, 0)));
        _t.Yap(o => new KartServisi(o).OyuncagaBin(no, _t.OyuncakId)); // Oyuncaklar etkilenmez

        _t.Yap(o => new GiseServisi(o).GiseKilidiDegistir(_t.GiseId, false, null, _t.YoneticiId));
        _t.Yap(o => new KartServisi(o).Yukle(no, 50, OdemeTuru.Nakit, _t.VardiyaId));
        Assert.Equal(50m, _t.Bakiye(no));

        List<KilitKaydi> kayitlar = _t.Calistir(o => o.KilitKayitlari.Listele());
        Assert.Equal(new[] { true, false }, kayitlar.Select(k => k.Kilitlendi));
        Assert.Equal("Şüpheli yükleme", kayitlar[0].Neden);
    }

    [Fact]
    public void Kilitli_gisede_baska_personel_de_vardiya_acamaz()
    {
        int gise2 = _t.Calistir(o => new GiseServisi(o).Ekle("Gişe 2")).Id;
        _t.Yap(o => new GiseServisi(o).GiseKilidiDegistir(gise2, true, "Kontrol", _t.YoneticiId));
        Assert.Throws<KilitliException>(() => _t.Yap(o => new VardiyaServisi(o).Ac(_t.YoneticiId, gise2, 0)));
    }

    [Fact]
    public void Kilitli_oyuncakta_para_dusmez()
    {
        string no = _t.KartVer(100);
        _t.Yap(o => new GiseServisi(o).OyuncakKilidiDegistir(_t.OyuncakId, true, "Arıza", _t.YoneticiId));
        Assert.Throws<KilitliException>(() => _t.Yap(o => new KartServisi(o).OyuncagaBin(no, _t.OyuncakId)));
        Assert.Equal(100m, _t.Bakiye(no));
    }

    [Fact]
    public void Gise_gorevlisi_kilitleyemez_ve_neden_zorunludur()
    {
        Assert.Throws<GecersizIslemException>(() => _t.Yap(o => new GiseServisi(o).GiseKilidiDegistir(_t.GiseId, true, "x", _t.PersonelId)));
        Assert.Throws<GecersizIslemException>(() => _t.Yap(o => new GiseServisi(o).GiseKilidiDegistir(_t.GiseId, true, " ", _t.YoneticiId)));
    }

    [Fact]
    public void Dolu_gisede_ve_acik_vardiyayla_ikinci_vardiya_acilamaz()
    {
        Assert.Throws<GecersizIslemException>(() => _t.Yap(o => new VardiyaServisi(o).Ac(_t.YoneticiId, _t.GiseId, 0)));
        int gise2 = _t.Calistir(o => new GiseServisi(o).Ekle("Gişe 2")).Id;
        Assert.Throws<GecersizIslemException>(() => _t.Yap(o => new VardiyaServisi(o).Ac(_t.PersonelId, gise2, 0)));
    }

    [Fact]
    public void Izleme_ekrani_yukleme_ve_harcamayi_yeriyle_gosterir()
    {
        string no = _t.KartVer(180);
        _t.Yap(o => new KartServisi(o).Yukle(no, 50, OdemeTuru.BankaKarti, _t.VardiyaId));
        _t.Yap(o => new KartServisi(o).OyuncagaBin(no, _t.OyuncakId));

        IzlemeDurumu d = _t.Calistir(o => new IzlemeServisi(o).Bugun());
        Assert.Equal(new IzlemeOzeti(180, 50, 100, 1), d.Ozet);
        AkisSatiri son = d.Akis[0];
        Assert.Equal(("Dönme Dolap", no, -100m, 130m), (son.Yer, son.KartNo, son.Tutar, son.Kalan));
        Assert.Equal(("Gişe 1", "Test Görevlisi", 50m), (d.Akis[1].Yer, d.Akis[1].Kisi, d.Akis[1].Tutar));
        Assert.Equal(new[] { ("Gişe 1", 230m), ("Dönme Dolap", 100m) }, d.Noktalar.Select(n => (n.Ad, n.GunlukTutar)));
    }

    [Fact]
    public void Izleme_ekrani_secilen_gunun_islemlerini_tek_tek_gosterir()
    {
        _t.KartVer(100, no: "1001");
        _t.IslemleriDuneAl();
        _t.KartVer(300, no: "1002");

        IzlemeDurumu dun = _t.Calistir(o => new IzlemeServisi(o).Gun(DateTime.Today.AddDays(-1)));
        IzlemeDurumu bugun = _t.Calistir(o => new IzlemeServisi(o).Bugun());
        Assert.Equal(new[] { "1001", "1001" }, dun.Akis.Select(a => a.KartNo));
        Assert.Equal(new[] { "1002", "1002" }, bugun.Akis.Select(a => a.KartNo));
        Assert.Equal((100m, 300m), (dun.Ozet.NakitYukleme, bugun.Ozet.NakitYukleme));
    }

    [Fact]
    public void Giris_yalnizca_dogru_sifreyle_yapilir()
    {
        Personel p = _t.Calistir(o => new PersonelServisi(o).GirisYap(" GISE1 ", TestVeritabani.Sifre));
        Assert.Equal(_t.PersonelId, p.Id);
        Assert.DoesNotContain(TestVeritabani.Sifre, p.SifreOzeti);
        Assert.Throws<GecersizIslemException>(() => _t.Yap(o => new PersonelServisi(o).GirisYap("gise1", "yanlis-sifre")));
    }
}
