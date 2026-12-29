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
        string no = _t.KartVer(250m);
        _t.Yap(o => new KartServisi(o).Yukle(no, 50, OdemeTuru.BankaKarti, _t.VardiyaId));
        _t.Yap(o => new OyuncakServisi(o).Ekle("Gondol", 50m, 0));
        _t.Yap(o => new KartServisi(o).OyuncagaBin(no, _t.OyuncakId));
        _t.Yap(o => new KartServisi(o).OyuncagaBin(no, _t.OyuncakId));
        _t.Yap(o => new KartServisi(o).KalanParayiIadeEt(no, "Şehir dışından", "mudur", TestVeritabani.Sifre, _t.VardiyaId));

        DataRow gun = Assert.Single(Al(new GunlukCiroRaporu()).Rows.Cast<DataRow>());
        Assert.Equal(new object[] { DateTime.Today, 250m, 50m, 300m, 100m, 20m, 200m }, gun.ItemArray);

        DataTable gelir = Al(new OyuncakGelirRaporu());
        Assert.Equal(new object[] { "Dönme Dolap", 2, 200m }, gelir.Rows[0].ItemArray);
        Assert.Equal(new object[] { "Gondol", 0, 0m }, gelir.Rows[1].ItemArray);

        DataRow iade = Assert.Single(Al(new ParaIadeRaporu()).Rows.Cast<DataRow>());
        Assert.Equal((100m, "Test Yönetici", "Şehir dışından"), (iade["Tutar (TL)"], iade["Onaylayan"], iade["Neden"]));

        Assert.Equal("Açık", Al(new VardiyaRaporu()).Rows[0]["Kapanış"]);
        _t.Yap(o => new VardiyaServisi(o).Kapat(_t.VardiyaId, 675m));
        Assert.Equal(5m, Al(new VardiyaRaporu()).Rows[0]["Fark (TL)"]); // 675 - (500 + 270 - 100)

        _t.Yap(o => new GiseServisi(o).GiseKilidiDegistir(_t.GiseId, true, "Kontrol", _t.YoneticiId));
        Assert.Equal("Kilitlendi", Al(new KilitRaporu()).Rows[0]["İşlem"]);
    }

    [Fact]
    public void Tum_islemler_raporu_secilen_gunu_tek_tek_listeler()
    {
        string no = _t.KartVer(150m);
        _t.Yap(o => new KartServisi(o).OyuncagaBin(no, _t.OyuncakId));
        _t.IslemleriDuneAl();

        DataTable dun = Al(new TumIslemlerRaporu(), -1);
        Assert.Equal(3, dun.Rows.Count);
        Assert.Equal(new object[] { "Gişe 1", "Test Görevlisi", no, "Yükleme (nakit)", 150m, DBNull.Value, 150m },
            dun.Rows[1].ItemArray.Skip(1));
        Assert.Equal(new object[] { "Dönme Dolap", "El terminali", no, "Harcama", DBNull.Value, 100m, 50m },
            dun.Rows[2].ItemArray.Skip(1));
        Assert.Empty(Al(new TumIslemlerRaporu()).Rows);
    }

    [Fact]
    public void Baska_gunun_islemleri_rapora_girmez()
    {
        _t.KartVer(100m);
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
        int yonetici = _t.YoneticiId;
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
