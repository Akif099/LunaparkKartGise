using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;

namespace Lunapark.Tests;

public class KartTestleri : IDisposable
{
    private readonly TestVeritabani _t = new();
    public void Dispose() => _t.Dispose();

    [Fact]
    public void Taninmayan_karta_hicbir_sey_yapilmaz()
    {
        Assert.Throws<KartTaninmadiException>(() => _t.Yap(o => new KartServisi(o).MusteriyeVer("9999", 200, OdemeTuru.Nakit, _t.VardiyaId)));
        Assert.Throws<KartTaninmadiException>(() => _t.Yap(o => new KartServisi(o).Yukle("9999", 200, OdemeTuru.Nakit, _t.VardiyaId)));
        Assert.Throws<KartTaninmadiException>(() => _t.Yap(o => new KartServisi(o).OyuncagaBin("9999", _t.OyuncakId)));
        Assert.Empty(_t.Calistir(o => o.Islemler.Listele()));
    }

    [Fact]
    public void Yeni_kartta_20_TL_depozito_ayrilir_kalani_yuklenir()
    {
        _t.Yap(o => new KartServisi(o).Tanit("1001"));
        Assert.Throws<GecersizIslemException>(() => _t.Yap(o => new KartServisi(o).MusteriyeVer("1001", 19, OdemeTuru.Nakit, _t.VardiyaId)));
        _t.Yap(o => new KartServisi(o).MusteriyeVer("1001", 200, OdemeTuru.Nakit, _t.VardiyaId));
        Assert.Equal(180m, _t.Bakiye("1001"));

        // Kart zaten müşterideyse verdiği paranın hepsi yüklenir.
        _t.Yap(o => new KartServisi(o).Yukle("1001", 100, OdemeTuru.Nakit, _t.VardiyaId));
        Assert.Equal(280m, _t.Bakiye("1001"));
    }

    [Fact]
    public void Musteriye_verilmemis_karta_yukleme_yapilamaz()
    {
        _t.Yap(o => new KartServisi(o).Tanit("1001"));
        Assert.Throws<KartKullanilamazException>(() => _t.Yap(o => new KartServisi(o).Yukle("1001", 100, OdemeTuru.Nakit, _t.VardiyaId)));
        Assert.Throws<KartKullanilamazException>(() => _t.Yap(o => new KartServisi(o).OyuncagaBin("1001", _t.OyuncakId)));
    }

    [Fact]
    public void Kart_yalnizca_bakiye_bitince_geri_alinir_ve_yeni_musteriye_temiz_verilir()
    {
        string no = _t.KartVer(100);
        Assert.Throws<GecersizIslemException>(() => _t.Yap(o => new KartServisi(o).GeriAl(no, _t.VardiyaId)));

        _t.Yap(o => new KartServisi(o).OyuncagaBin(no, _t.OyuncakId));
        _t.Yap(o => new KartServisi(o).GeriAl(no, _t.VardiyaId));
        Assert.Equal(KartDurumu.Bosta, _t.Calistir(o => new KartServisi(o).Getir(no).Durum));

        _t.Yap(o => new KartServisi(o).MusteriyeVer(no, 70, OdemeTuru.Nakit, _t.VardiyaId));
        List<Islem> gecmis = _t.Calistir(o => { var s = new KartServisi(o); return s.Gecmis(s.Getir(no)); });
        Assert.Equal(2, gecmis.Count); // Yalnızca yeni müşterinin depozitosu ve yüklemesi
        Assert.Equal(6, _t.Calistir(o => o.Islemler.Listele()).Count); // Eski kayıtlar duruyor
    }

    [Fact]
    public void Gecmiste_islemin_yapildigi_gise_veya_oyuncak_gorunur()
    {
        string no = _t.KartVer(100);
        _t.Yap(o => new KartServisi(o).OyuncagaBin(no, _t.OyuncakId));

        List<Islem> gecmis = _t.Calistir(o => { var s = new KartServisi(o); return s.Gecmis(s.Getir(no)); });
        Assert.Equal(new[] { "Dönme Dolap", "Gişe 1", "Gişe 1" }, gecmis.Select(i => i.Yer));
    }

    [Fact]
    public void Toplu_eklenen_kartlar_bos_numaralardan_sirayla_devam_eder()
    {
        _t.Yap(o => new KartServisi(o).Tanit("1002"));
        string[] Ekle(int adet) => _t.Calistir(o => new KartServisi(o).TopluTanit(adet).Select(k => k.KartNo).ToArray());

        Assert.Equal(new[] { "1001", "1003", "1004" }, Ekle(3));
        string[] yirmi = Ekle(20);
        Assert.Equal((20, "1005", "1024"), (yirmi.Length, yirmi[0], yirmi[^1]));
        Assert.Throws<GecersizIslemException>(() => Ekle(0));
    }

    [Fact]
    public void Kalan_para_ancak_yonetici_onayi_ve_nedenle_verilir()
    {
        string no = _t.KartVer(35);
        void Iade(string kullanici, string sifre, string neden) => _t.Yap(o =>
            new KartServisi(o).KalanParayiIadeEt(no, neden, kullanici, sifre, _t.VardiyaId));

        Assert.Throws<GecersizIslemException>(() => Iade("mudur", "yanlis", "Şehir dışından"));
        Assert.Throws<GecersizIslemException>(() => Iade("gise1", TestVeritabani.Sifre, "Şehir dışından"));
        Assert.Throws<GecersizIslemException>(() => Iade("mudur", TestVeritabani.Sifre, " "));
        Assert.Equal(35m, _t.Bakiye(no));

        Iade("mudur", TestVeritabani.Sifre, "Şehir dışından");
        Assert.Equal(0m, _t.Bakiye(no));
        _t.Yap(o => new KartServisi(o).GeriAl(no, _t.VardiyaId));
    }

    [Fact]
    public void Terminal_sabit_fiyati_duser_yetmezse_dokunmaz()
    {
        string no = _t.KartVer(150);
        Islem islem = _t.Calistir(o => new KartServisi(o).OyuncagaBin(no, _t.OyuncakId));
        Assert.Equal((100m, 50m), (islem.Tutar, islem.SonrakiBakiye));

        var hata = Assert.Throws<YetersizBakiyeException>(() => _t.Yap(o => new KartServisi(o).OyuncagaBin(no, _t.OyuncakId)));
        Assert.Equal((50m, 100m), (hata.Bakiye, hata.Gereken));
        Assert.Equal(50m, _t.Bakiye(no));
    }

    [Fact]
    public void Kayip_kart_bulunana_kadar_calismaz()
    {
        string no = _t.KartVer(200);
        _t.Yap(o => new KartServisi(o).KayipDegistir(no, true, _t.VardiyaId));
        Assert.Throws<KartKullanilamazException>(() => _t.Yap(o => new KartServisi(o).OyuncagaBin(no, _t.OyuncakId)));
        _t.Yap(o => new KartServisi(o).KayipDegistir(no, false, _t.VardiyaId));
        _t.Yap(o => new KartServisi(o).OyuncagaBin(no, _t.OyuncakId));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-50")]
    [InlineData("10.005")]
    public void Gecersiz_tutar_yuklenemez(string tutar)
    {
        string no = _t.KartVer(0);
        decimal deger = decimal.Parse(tutar, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Throws<GecersizIslemException>(() => _t.Yap(o => new KartServisi(o).Yukle(no, deger, OdemeTuru.Nakit, _t.VardiyaId)));
    }

    [Fact]
    public void Ayni_bakiye_iki_terminalde_birden_harcanamaz()
    {
        string no = _t.KartVer(100);
        using IVeriOturumu birinci = _t.Veri.OturumAc();
        using IVeriOturumu ikinci = _t.Veri.OturumAc();
        var s1 = new KartServisi(birinci);
        var s2 = new KartServisi(ikinci);
        s1.Getir(no);
        s2.Getir(no); // İki terminal de bakiyeyi 100 TL görüyor.

        s1.OyuncagaBin(no, _t.OyuncakId);
        Assert.Throws<GecersizIslemException>(() => s2.OyuncagaBin(no, _t.OyuncakId));
        Assert.Equal(0m, _t.Bakiye(no));
        Assert.Single(_t.Calistir(o => o.Islemler.Listele(i => i.Tur == IslemTuru.Harcama)));
    }
}
