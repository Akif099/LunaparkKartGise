using Lunapark.Core.Istisnalar;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;

namespace Lunapark.Tests;

public class OyuncakTestleri : IDisposable
{
    private readonly TestVeritabani _t = new();
    public void Dispose() => _t.Dispose();

    [Fact]
    public void Oyuncak_eklenir_guncellenir_ve_silinir()
    {
        int id = _t.Calistir(o => new OyuncakServisi(o).Ekle("Gondol", 120m, 130)).Id;
        _t.Calistir(o => { new OyuncakServisi(o).Guncelle(id, "Dev Gondol", 150m, 140, OyuncakDurumu.Bakimda); return 0; });

        Oyuncak oyuncak = _t.Calistir(o => new OyuncakServisi(o).Getir(id));
        Assert.Equal("Dev Gondol", oyuncak.Ad);
        Assert.Equal(150m, oyuncak.Fiyat);
        Assert.Equal(140, oyuncak.MinBoyCm);
        Assert.Equal(OyuncakDurumu.Bakimda, oyuncak.Durum);

        _t.Calistir(o => { new OyuncakServisi(o).Sil(id); return 0; });
        Assert.Throws<KayitBulunamadiException>(() => _t.Calistir(o => new OyuncakServisi(o).Getir(id)));
    }

    [Fact]
    public void Ayni_adla_ikinci_oyuncak_olamaz()
    {
        Assert.Throws<GecersizIslemException>(() =>
            _t.Calistir(o => new OyuncakServisi(o).Ekle("DÖNME DOLAP", 50m, 0)));

        int id = _t.Calistir(o => new OyuncakServisi(o).Ekle("Işık Treni", 50m, 0)).Id;
        Assert.Throws<GecersizIslemException>(() => _t.Calistir(o =>
        {
            new OyuncakServisi(o).Guncelle(id, "dönme dolap", 50m, 0, OyuncakDurumu.Acik);
            return 0;
        }));
        Assert.Equal("Işık Treni", _t.Calistir(o => new OyuncakServisi(o).Getir(id).Ad));
    }

    [Fact]
    public void Kullanilmis_oyuncak_silinemez()
    {
        string no = _t.KartAc(KartTuru.Standart, 100m);
        _t.Calistir(o => new KartServisi(o).TurnikedenGec(no, _t.OyuncakId));
        Assert.Throws<GecersizIslemException>(() =>
            _t.Calistir(o => { new OyuncakServisi(o).Sil(_t.OyuncakId); return 0; }));
    }

    [Fact]
    public void Fiyat_degisince_eski_islemler_degismez()
    {
        string no = _t.KartAc(KartTuru.Standart, 500m);
        _t.Calistir(o => new KartServisi(o).TurnikedenGec(no, _t.OyuncakId));
        _t.Calistir(o => { new OyuncakServisi(o).Guncelle(_t.OyuncakId, "Dönme Dolap", 150m, 0, OyuncakDurumu.Acik); return 0; });
        _t.Calistir(o => new KartServisi(o).TurnikedenGec(no, _t.OyuncakId));

        decimal[] tutarlar = _t.Calistir(o => o.Islemler.Listele(i => i.Tur == IslemTuru.Harcama))
            .OrderBy(i => i.Id).Select(i => i.Tutar).ToArray();
        Assert.Equal(new[] { 100m, 150m }, tutarlar);
    }
}
