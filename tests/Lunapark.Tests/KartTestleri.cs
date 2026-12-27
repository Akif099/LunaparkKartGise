using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;

namespace Lunapark.Tests;

public class KartTestleri : IDisposable
{
    private readonly TestVeritabani _t = new();
    public void Dispose() => _t.Dispose();

    [Theory]
    [InlineData(KartTuru.Standart, 100, typeof(StandartKart))]
    [InlineData(KartTuru.Ogrenci, 80, typeof(OgrenciKart))]
    [InlineData(KartTuru.Vip, 70, typeof(VipKart))]
    public void Her_kart_turu_kendi_ucretini_oder(KartTuru tur, int ucret, Type sinif)
    {
        string no = _t.KartAc(tur, 250m);
        Islem islem = _t.Calistir(o => new KartServisi(o).TurnikedenGec(no, _t.OyuncakId));
        Assert.Equal(ucret, islem.Tutar);

        // Yeni oturumda veritabanından tekrar oku.
        Kart kart = _t.Calistir(o => new KartServisi(o).KartGetir(no));
        Assert.IsType(sinif, kart);
        Assert.Equal(250m - ucret, kart.Bakiye);
        Assert.Equal(kart.Bakiye, islem.SonrakiBakiye);
    }

    [Fact]
    public void Bakiye_yetmezse_hicbir_sey_kaydedilmez()
    {
        string no = _t.KartAc(KartTuru.Standart, 99.99m);
        var hata = Assert.Throws<YetersizBakiyeException>(() =>
            _t.Calistir(o => new KartServisi(o).TurnikedenGec(no, _t.OyuncakId)));

        Assert.Equal(100m, hata.Gereken);
        Assert.Equal(99.99m, _t.Calistir(o => new KartServisi(o).KartGetir(no).Bakiye));
        Assert.Single(_t.Calistir(o => o.Islemler.Listele()));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-50")]
    [InlineData("10.005")]
    public void Gecersiz_tutar_yuklenemez(string tutar)
    {
        string no = _t.KartAc(KartTuru.Standart, 0);
        decimal deger = decimal.Parse(tutar, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Throws<GecersizIslemException>(() =>
            _t.Calistir(o => new KartServisi(o).Yukle(no, deger, _t.VardiyaId)));
    }

    [Fact]
    public void Kayip_kart_turnikeden_gecemez()
    {
        string no = _t.KartAc(KartTuru.Standart, 200m);
        _t.Calistir(o => { new KartServisi(o).KayipBildir(no); return 0; });
        Assert.Throws<KartKullanilamazException>(() =>
            _t.Calistir(o => new KartServisi(o).TurnikedenGec(no, _t.OyuncakId)));
    }

    [Fact]
    public void Bakimdaki_oyuncaga_binilemez()
    {
        string no = _t.KartAc(KartTuru.Standart, 200m);
        _t.Calistir(o =>
        {
            o.Oyuncaklar.Getir(_t.OyuncakId)!.DurumDegistir(OyuncakDurumu.Bakimda);
            o.Kaydet();
            return 0;
        });
        Assert.Throws<OyuncakKapaliException>(() =>
            _t.Calistir(o => new KartServisi(o).TurnikedenGec(no, _t.OyuncakId)));
    }

    [Fact]
    public void Ayni_bakiye_iki_yerde_birden_harcanamaz()
    {
        string no = _t.KartAc(KartTuru.Standart, 100m);
        using IVeriOturumu birinci = _t.Veri.OturumAc();
        using IVeriOturumu ikinci = _t.Veri.OturumAc();
        var s1 = new KartServisi(birinci);
        var s2 = new KartServisi(ikinci);
        s1.KartGetir(no);
        s2.KartGetir(no); // İki turnike de bakiyeyi 100 TL görüyor.

        s1.TurnikedenGec(no, _t.OyuncakId);
        Assert.Throws<GecersizIslemException>(() => s2.TurnikedenGec(no, _t.OyuncakId));

        Assert.Equal(0m, _t.Calistir(o => new KartServisi(o).KartGetir(no).Bakiye));
        Assert.Single(_t.Calistir(o => o.Islemler.Listele(i => i.Tur == IslemTuru.Harcama)));
    }
}
