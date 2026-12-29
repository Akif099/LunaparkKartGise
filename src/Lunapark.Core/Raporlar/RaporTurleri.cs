using System.Data;
using Lunapark.Core.Arayuzler;
using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Raporlar;

/// <summary>Her gün gişeye giren, iade edilen ve oyuncaklarda harcanan para.</summary>
public class GunlukCiroRaporu : Rapor
{
    public override string Ad => "Günlük Ciro";

    protected override DataTable Doldur(IVeriOturumu veri, DateTime baslangic, DateTime bitis)
    {
        DataTable tablo = Tablo(("Gün", typeof(DateTime)), ("Yükleme (TL)", typeof(decimal)),
            ("İade (TL)", typeof(decimal)), ("Net Kasa (TL)", typeof(decimal)), ("Harcama (TL)", typeof(decimal)));

        var gunler = veri.Islemler.Listele(i => i.Tarih >= baslangic && i.Tarih < bitis)
            .GroupBy(i => i.Tarih.Date).OrderBy(g => g.Key);
        foreach (var gun in gunler)
        {
            decimal yukleme = Topla(gun, IslemTuru.Yukleme);
            decimal iade = Topla(gun, IslemTuru.Iade);
            tablo.Rows.Add(gun.Key, yukleme, iade, yukleme - iade, Topla(gun, IslemTuru.Harcama));
        }
        return tablo;
    }
}

/// <summary>Oyuncakların biniş sayısı ve geliri, en çok kazandırandan başlayarak.</summary>
public class OyuncakGelirRaporu : Rapor
{
    public override string Ad => "Oyuncak Gelirleri";

    protected override DataTable Doldur(IVeriOturumu veri, DateTime baslangic, DateTime bitis)
    {
        DataTable tablo = Tablo(("Oyuncak", typeof(string)), ("Biniş", typeof(int)), ("Gelir (TL)", typeof(decimal)));

        List<Islem> harcamalar = veri.Islemler.Listele(
            i => i.Tur == IslemTuru.Harcama && i.Tarih >= baslangic && i.Tarih < bitis);
        var satirlar = veri.Oyuncaklar.Listele()
            .Select(o => (o.Ad, Binisler: harcamalar.Where(i => i.OyuncakId == o.Id).ToList()))
            .Select(x => (x.Ad, Adet: x.Binisler.Count, Gelir: x.Binisler.Sum(i => i.Tutar)))
            .OrderByDescending(x => x.Gelir).ThenBy(x => x.Ad);
        foreach (var s in satirlar) tablo.Rows.Add(s.Ad, s.Adet, s.Gelir);
        return tablo;
    }
}

/// <summary>Görevlilerin vardiyaları ve kasa farkları.</summary>
public class VardiyaRaporu : Rapor
{
    public override string Ad => "Vardiya ve Kasa Farkları";

    protected override DataTable Doldur(IVeriOturumu veri, DateTime baslangic, DateTime bitis)
    {
        DataTable tablo = Tablo(("Personel", typeof(string)), ("Açılış", typeof(string)), ("Kapanış", typeof(string)),
            ("Beklenen (TL)", typeof(decimal)), ("Sayılan (TL)", typeof(decimal)), ("Fark (TL)", typeof(decimal)));

        veri.Personeller.Listele(); // EF Core personeli vardiyalara kendisi bağlar.
        var vardiyalar = veri.Vardiyalar
            .Listele(v => v.AcilisZamani >= baslangic && v.AcilisZamani < bitis).OrderBy(v => v.AcilisZamani);
        foreach (Vardiya v in vardiyalar)
        {
            tablo.Rows.Add(v.Personel.AdSoyad, $"{v.AcilisZamani:dd.MM.yyyy HH:mm}",
                v.KapanisZamani is { } k ? $"{k:dd.MM.yyyy HH:mm}" : "Açık",
                Deger(v.BeklenenKasa), Deger(v.SayilanKasa), Deger(v.KasaFarki));
        }
        return tablo;
    }

    private static object Deger(decimal? tutar) => tutar.HasValue ? tutar.Value : DBNull.Value;
}
