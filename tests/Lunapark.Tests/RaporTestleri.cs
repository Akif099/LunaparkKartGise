using System.Data;
using Lunapark.Core.Istisnalar;
using Lunapark.Core.Raporlar;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;

namespace Lunapark.Tests;

public class RaporTestleri : IDisposable
{
    private readonly TestVeritabani _t = new();
    public void Dispose() => _t.Dispose();

    private DataTable Al(Rapor rapor, int gunFarki = 0) => _t.Calistir(o =>
        rapor.Olustur(o, DateTime.Today.AddDays(gunFarki), DateTime.Today.AddDays(gunFarki)));

    [Fact]
    public void Raporlar_gercek_islemlerden_hesaplanir()
    {
        string no = _t.KartAc(KartTuru.Vip, 300m);
        _t.Calistir(o => new OyuncakServisi(o).Ekle("Gondol", 50m, 0));
        _t.Calistir(o => new KartServisi(o).TurnikedenGec(no, _t.OyuncakId));
        _t.Calistir(o => new KartServisi(o).TurnikedenGec(no, _t.OyuncakId));
        _t.Calistir(o => new KartServisi(o).IadeEt(no, 60m, _t.VardiyaId));

        DataRow ciro = Assert.Single(Al(new GunlukCiroRaporu()).Rows.Cast<DataRow>());
        Assert.Equal(new object[] { DateTime.Today, 300m, 60m, 240m, 140m }, ciro.ItemArray);

        DataTable gelir = Al(new OyuncakGelirRaporu());
        Assert.Equal(new object[] { "Dönme Dolap", 2, 140m }, gelir.Rows[0].ItemArray);
        Assert.Equal(new object[] { "Gondol", 0, 0m }, gelir.Rows[1].ItemArray);

        Assert.Equal("Açık", Al(new VardiyaRaporu()).Rows[0]["Kapanış"]);
        _t.Calistir(o => new VardiyaServisi(o).Kapat(_t.VardiyaId, 745m));
        Assert.Equal(5m, Al(new VardiyaRaporu()).Rows[0]["Fark (TL)"]); // 745 - (500 + 300 - 60)
    }

    [Fact]
    public void Baska_gunun_islemleri_rapora_girmez()
    {
        _t.KartAc(KartTuru.Standart, 100m);
        Assert.Empty(Al(new GunlukCiroRaporu(), -1).Rows);
        Assert.Empty(Al(new VardiyaRaporu(), 1).Rows);
    }

    [Fact]
    public void Ters_tarih_araligi_reddedilir()
        => Assert.Throws<GecersizIslemException>(() => _t.Calistir(o =>
            new GunlukCiroRaporu().Olustur(o, DateTime.Today, DateTime.Today.AddDays(-1))));

    [Fact]
    public void Personel_pasif_yapilir_ve_sifresi_sifirlanir()
    {
        int yonetici = _t.Calistir(o => new PersonelServisi(o).Ekle("Yönetici", "yonetici", "123456", PersonelRolu.Yonetici)).Id;
        void Yap(Action<PersonelServisi> adim) => _t.Calistir(o => { adim(new PersonelServisi(o)); return 0; });

        Assert.Throws<GecersizIslemException>(() => Yap(s => s.PasifYap(yonetici, yonetici)));
        Assert.Throws<GecersizIslemException>(() => Yap(s => s.PasifYap(_t.PersonelId, yonetici))); // Açık vardiya

        _t.Calistir(o => new VardiyaServisi(o).Kapat(_t.VardiyaId, 500m));
        Yap(s => s.PasifYap(_t.PersonelId, yonetici));
        Assert.Throws<GecersizIslemException>(() => Yap(s => s.GirisYap("gise1", TestVeritabani.Sifre)));

        Yap(s => { s.AktifYap(_t.PersonelId); s.SifreSifirla(_t.PersonelId, "yeni-sifre"); });
        Yap(s => s.GirisYap("gise1", "yeni-sifre"));
        Assert.Throws<GecersizIslemException>(() => Yap(s => s.GirisYap("gise1", TestVeritabani.Sifre)));
    }
}
