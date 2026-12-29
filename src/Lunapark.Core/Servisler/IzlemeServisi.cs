using Lunapark.Core.Arayuzler;
using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Servisler;

public record IzlemeOzeti(decimal NakitYukleme, decimal BankaYukleme, decimal Harcama, int MusteridekiKart);

/// <summary>Yönetici ekranındaki tek bir gişe veya oyuncak.</summary>
public record IzlemeNoktasi(bool GiseMi, int Id, string Ad, string Gorevli, decimal GunlukTutar, bool Kilitli, string Durum);

/// <summary>Canlı akıştaki bir satır.</summary>
public record AkisSatiri(int Id, DateTime Tarih, string Yer, string Kisi, string KartNo, string Islem,
    decimal Tutar, decimal Kalan, bool GirisMi);

public record IzlemeDurumu(IzlemeOzeti Ozet, List<IzlemeNoktasi> Noktalar, List<AkisSatiri> Akis);

/// <summary>Yöneticinin canlı izleme ekranı için bir günün durumunu hazırlar.</summary>
public class IzlemeServisi
{
    private readonly IVeriOturumu _veri;

    public IzlemeServisi(IVeriOturumu veri) => _veri = veri;

    public IzlemeDurumu Bugun() => Gun(DateTime.Today);

    /// <summary>Tutarlar ve işlemler seçilen günündür; kilit, vardiya ve kart sayısı şu anki durumdur.</summary>
    public IzlemeDurumu Gun(DateTime gun)
    {
        DateTime baslangic = gun.Date, bitis = baslangic.AddDays(1);
        List<Islem> islemler = _veri.Islemler.Listele(i => i.Tarih >= baslangic && i.Tarih < bitis,
            nameof(Islem.Kart), nameof(Islem.Oyuncak), "Vardiya.Gise", "Vardiya.Personel");
        List<Vardiya> aciklar = _veri.Vardiyalar.Listele(v => v.KapanisZamani == null, nameof(Vardiya.Personel));

        decimal Yukleme(OdemeTuru odeme) => islemler
            .Where(i => i.Tur == IslemTuru.Yukleme && i.OdemeTuru == odeme).Sum(i => i.Tutar);

        var ozet = new IzlemeOzeti(
            Yukleme(OdemeTuru.Nakit), Yukleme(OdemeTuru.BankaKarti),
            islemler.Where(i => i.Tur == IslemTuru.Harcama).Sum(i => i.Tutar),
            _veri.Kartlar.Listele(k => k.Durum != KartDurumu.Bosta).Count);

        var noktalar = new List<IzlemeNoktasi>();
        foreach (Gise g in _veri.Giseler.Listele().OrderBy(g => g.Id))
        {
            string? gorevli = aciklar.FirstOrDefault(v => v.GiseId == g.Id)?.Personel.AdSoyad;
            noktalar.Add(new IzlemeNoktasi(true, g.Id, g.Ad, gorevli ?? "-",
                islemler.Where(i => i.Tur == IslemTuru.Yukleme && i.Vardiya!.GiseId == g.Id).Sum(i => i.Tutar),
                g.Kilitli, g.Kilitli ? $"KİLİTLİ: {g.KilitNedeni}" : gorevli is null ? "Vardiya yok" : "Çalışıyor"));
        }
        foreach (Oyuncak o in new OyuncakServisi(_veri).Listele())
        {
            noktalar.Add(new IzlemeNoktasi(false, o.Id, o.Ad, "",
                islemler.Where(i => i.OyuncakId == o.Id).Sum(i => i.Tutar),
                o.Kilitli, o.Kilitli ? $"KİLİTLİ: {o.KilitNedeni}" : o.Durum.Metin()));
        }

        var akis = islemler.OrderByDescending(i => i.Id).Select(i => new AkisSatiri(
            i.Id, i.Tarih, i.Yer, i.Vardiya?.Personel.AdSoyad ?? "El terminali",
            i.Kart.KartNo, i.OdemeTuru is { } odeme ? $"{i.Tur.Metin()} ({odeme.Metin().ToLower()})" : i.Tur.Metin(),
            i.IsaretliTutar, i.SonrakiBakiye, i.IsaretliTutar > 0)).ToList();

        return new IzlemeDurumu(ozet, noktalar, akis);
    }
}
