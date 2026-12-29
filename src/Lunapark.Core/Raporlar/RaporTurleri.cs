using System.Data;
using Lunapark.Core.Arayuzler;
using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Raporlar;

/// <summary>Her gün yüklenen, harcanan ve depozito olarak tutulan para.</summary>
public class GunlukCiroRaporu : Rapor
{
    public override string Ad => "Günlük Özet";
    public override Rapor? Dokum => new TumIslemlerRaporu();

    protected override DataTable Doldur(IVeriOturumu veri, DateTime baslangic, DateTime bitis)
    {
        DataTable tablo = Tablo(("Gün", typeof(DateTime)), ("Nakit Yükleme (TL)", typeof(decimal)),
            ("Banka Yükleme (TL)", typeof(decimal)), ("Toplam Yükleme (TL)", typeof(decimal)),
            ("Para İadesi (TL)", typeof(decimal)),
            ("Net Depozito (TL)", typeof(decimal)), ("Harcama (TL)", typeof(decimal)));

        var gunler = veri.Islemler.Listele(i => i.Tarih >= baslangic && i.Tarih < bitis)
            .GroupBy(i => i.Tarih.Date).OrderBy(g => g.Key);
        foreach (var gun in gunler)
        {
            tablo.Rows.Add(gun.Key,
                Topla(gun.Where(i => i.OdemeTuru == OdemeTuru.Nakit), IslemTuru.Yukleme),
                Topla(gun.Where(i => i.OdemeTuru == OdemeTuru.BankaKarti), IslemTuru.Yukleme),
                Topla(gun, IslemTuru.Yukleme),
                Topla(gun, IslemTuru.BakiyeIadesi),
                Topla(gun, IslemTuru.Depozito) - Topla(gun, IslemTuru.DepozitoIadesi), // Ciro değildir, geri verilir.
                Topla(gun, IslemTuru.Harcama));
        }
        return tablo;
    }
}

/// <summary>Seçilen günlerdeki her işlem tek tek, eskiden yeniye.</summary>
public class TumIslemlerRaporu : Rapor
{
    public override string Ad => "Tüm İşlemler";

    protected override DataTable Doldur(IVeriOturumu veri, DateTime baslangic, DateTime bitis)
    {
        DataTable tablo = Tablo(("Zaman", typeof(string)), ("Nereden", typeof(string)), ("Kim", typeof(string)),
            ("Kart", typeof(string)), ("İşlem", typeof(string)), ("Alınan (TL)", typeof(decimal)),
            ("Düşen (TL)", typeof(decimal)), ("Kalan (TL)", typeof(decimal)));
        tablo.Columns["Kalan (TL)"]!.ExtendedProperties[Toplanmaz] = true;

        var islemler = veri.Islemler.Listele(i => i.Tarih >= baslangic && i.Tarih < bitis,
            nameof(Islem.Kart), nameof(Islem.Oyuncak), "Vardiya.Gise", "Vardiya.Personel").OrderBy(i => i.Id);
        foreach (Islem i in islemler)
        {
            bool alinan = i.IsaretliTutar > 0;
            tablo.Rows.Add(Zaman(i.Tarih), i.Yer, i.Kisi, i.Kart.KartNo, i.IslemMetni,
                alinan ? i.Tutar : DBNull.Value, alinan ? DBNull.Value : i.Tutar, i.SonrakiBakiye);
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
            .OrderByDescending(x => x.Gelir).ThenBy(x => x.Ad, Metinler.Karsilastirici);
        foreach (var s in satirlar) tablo.Rows.Add(s.Ad, s.Adet, s.Gelir);
        return tablo;
    }
}

/// <summary>Gişelerdeki vardiyalar ve kasa farkları.</summary>
public class VardiyaRaporu : Rapor
{
    public override string Ad => "Vardiya ve Kasa Farkları";

    protected override DataTable Doldur(IVeriOturumu veri, DateTime baslangic, DateTime bitis)
    {
        DataTable tablo = Tablo(("Gişe", typeof(string)), ("Personel", typeof(string)), ("Açılış", typeof(string)),
            ("Kapanış", typeof(string)), ("Banka (TL)", typeof(decimal)), ("Beklenen Nakit (TL)", typeof(decimal)),
            ("Sayılan (TL)", typeof(decimal)), ("Fark (TL)", typeof(decimal)));

        var vardiyalar = veri.Vardiyalar.Listele(v => v.AcilisZamani >= baslangic && v.AcilisZamani < bitis,
            nameof(Vardiya.Gise), nameof(Vardiya.Personel)).OrderBy(v => v.AcilisZamani);
        foreach (Vardiya v in vardiyalar)
        {
            tablo.Rows.Add(v.Gise.Ad, v.Personel.AdSoyad, Zaman(v.AcilisZamani),
                v.KapanisZamani is { } kapanis ? Zaman(kapanis) : "Açık",
                Deger(v.BankaToplami), Deger(v.BeklenenKasa), Deger(v.SayilanKasa), Deger(v.KasaFarki));
        }
        return tablo;
    }

    private static object Deger(decimal? tutar) => tutar.HasValue ? tutar.Value : DBNull.Value;
}

/// <summary>Kural dışı geri verilen paralar: kim onayladı, neden?</summary>
public class ParaIadeRaporu : Rapor
{
    public override string Ad => "Kalan Para İadeleri";

    protected override DataTable Doldur(IVeriOturumu veri, DateTime baslangic, DateTime bitis)
    {
        DataTable tablo = Tablo(("Zaman", typeof(string)), ("Gişe", typeof(string)), ("Görevli", typeof(string)),
            ("Kart", typeof(string)), ("Tutar (TL)", typeof(decimal)), ("Onaylayan", typeof(string)), ("Neden", typeof(string)));

        var iadeler = veri.Islemler.Listele(
            i => i.Tur == IslemTuru.BakiyeIadesi && i.Tarih >= baslangic && i.Tarih < bitis,
            nameof(Islem.Kart), nameof(Islem.Onaylayan), "Vardiya.Gise", "Vardiya.Personel").OrderBy(i => i.Id);
        foreach (Islem i in iadeler)
        {
            tablo.Rows.Add(Zaman(i.Tarih), i.Vardiya!.Gise.Ad, i.Vardiya.Personel.AdSoyad,
                i.Kart.KartNo, i.Tutar, i.Onaylayan!.AdSoyad, i.Aciklama);
        }
        return tablo;
    }
}

/// <summary>Gişe ve oyuncak kilitleme geçmişi.</summary>
public class KilitRaporu : Rapor
{
    public override string Ad => "Kilit Geçmişi";

    protected override DataTable Doldur(IVeriOturumu veri, DateTime baslangic, DateTime bitis)
    {
        DataTable tablo = Tablo(("Zaman", typeof(string)), ("Yer", typeof(string)), ("İşlem", typeof(string)),
            ("Yönetici", typeof(string)), ("Neden", typeof(string)));

        var kayitlar = veri.KilitKayitlari.Listele(k => k.Tarih >= baslangic && k.Tarih < bitis,
            nameof(KilitKaydi.Personel)).OrderBy(k => k.Id);
        foreach (KilitKaydi k in kayitlar)
            tablo.Rows.Add(Zaman(k.Tarih), k.Yer, k.Kilitlendi ? "Kilitlendi" : "Kilit açıldı", k.Personel.AdSoyad, k.Neden ?? "");
        return tablo;
    }
}
