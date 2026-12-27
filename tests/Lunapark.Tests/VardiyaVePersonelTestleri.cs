using Lunapark.Core.Istisnalar;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;

namespace Lunapark.Tests;

public class VardiyaVePersonelTestleri : IDisposable
{
    private readonly TestVeritabani _t = new();
    public void Dispose() => _t.Dispose();

    [Fact]
    public void Kasa_farki_yukleme_ve_iadeden_hesaplanir()
    {
        string no = _t.KartAc(KartTuru.Standart, 300m);
        _t.Calistir(o => new KartServisi(o).TurnikedenGec(no, _t.OyuncakId)); // Kasayı etkilemez.
        _t.Calistir(o => new KartServisi(o).IadeEt(no, 50m, _t.VardiyaId));
        _t.Calistir(o => new VardiyaServisi(o).Kapat(_t.VardiyaId, 740m));

        Vardiya v = _t.Calistir(o => o.Vardiyalar.Getir(_t.VardiyaId))!;
        Assert.Equal(750m, v.BeklenenKasa); // 500 + 300 - 50
        Assert.Equal(-10m, v.KasaFarki);
        Assert.False(v.AcikMi);
    }

    [Fact]
    public void Kapali_vardiyada_para_yuklenemez()
    {
        string no = _t.KartAc(KartTuru.Standart, 0);
        _t.Calistir(o => new VardiyaServisi(o).Kapat(_t.VardiyaId, 500m));
        Assert.Throws<GecersizIslemException>(() =>
            _t.Calistir(o => new KartServisi(o).Yukle(no, 100m, _t.VardiyaId)));
    }

    [Fact]
    public void Ayni_personel_ikinci_vardiyayi_acamaz()
        => Assert.Throws<GecersizIslemException>(() =>
            _t.Calistir(o => new VardiyaServisi(o).Ac(_t.PersonelId, 0)));

    [Fact]
    public void Giris_yalnizca_dogru_sifreyle_yapilir()
    {
        Personel p = _t.Calistir(o => new PersonelServisi(o).GirisYap(" GISE1 ", TestVeritabani.Sifre));
        Assert.Equal(_t.PersonelId, p.Id);
        Assert.DoesNotContain(TestVeritabani.Sifre, p.SifreOzeti);
        Assert.Throws<GecersizIslemException>(() =>
            _t.Calistir(o => new PersonelServisi(o).GirisYap("gise1", "yanlis-sifre")));
    }
}
