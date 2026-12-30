using System.Text;
using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;
using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Servisler;

/// <summary>
/// Yöneticinin sorularını lunaparkın kendi verileriyle yanıtlar. Yapay zekaya yalnızca toplamlar
/// gönderilir; personel adı, kart numarası ve yazılan nedenler gönderilmez.
/// </summary>
public class Asistan
{
    private const int GunSayisi = 30;
    private const int HatirlananMesaj = 10;

    private const string Kurallar = """
        Sen bir lunaparkın yöneticisine yardım eden asistansın. Yalnızca aşağıdaki verilere dayanarak Türkçe,
        kısa ve sade cevap ver. Düz metin yaz, yıldız ve tablo kullanma. Tutarları TL olarak yaz.
        Veride olmayan bir şey sorulursa bilmediğini söyle, sayı uydurma. Listede olmayan günde işlem yoktur.
        Yükleme müşterinin karta yüklediği, harcama oyuncakta karttan düşen paradır. Depozito gelir değildir.
        """;

    private readonly IYapayZeka _yapayZeka;
    private readonly Func<IVeriOturumu> _oturumAc;
    private readonly List<SohbetMesaji> _sohbet = new();

    public Asistan(IYapayZeka yapayZeka, Func<IVeriOturumu> oturumAc)
    {
        _yapayZeka = yapayZeka;
        _oturumAc = oturumAc;
    }

    public async Task<string> SorAsync(string soru, CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(soru)) throw new GecersizIslemException("Bir soru yazın.");

        string veriler;
        using (IVeriOturumu veri = _oturumAc()) veriler = VeriOzeti(veri);

        var mesaj = new SohbetMesaji(true, soru.Trim());
        List<SohbetMesaji> gonderilecek = _sohbet.TakeLast(HatirlananMesaj).Append(mesaj).ToList();
        string cevap = await _yapayZeka.CevaplaAsync($"{Kurallar}\n{veriler}", gonderilecek, iptal);

        // Yalnızca cevaplanan sorular hatırlanır.
        _sohbet.Add(mesaj);
        _sohbet.Add(new SohbetMesaji(false, cevap));
        return cevap;
    }

    public static string VeriOzeti(IVeriOturumu veri)
    {
        DateTime baslangic = DateTime.Today.AddDays(1 - GunSayisi);
        List<Islem> islemler = veri.Islemler.Listele(i => i.Tarih >= baslangic, nameof(Islem.Oyuncak), "Vardiya.Gise");
        var metin = new StringBuilder();
        metin.AppendLine($"Şu an: {DateTime.Now:dd.MM.yyyy dddd HH:mm}. Veriler son {GunSayisi} gündür.");

        metin.AppendLine("\nGÜNLÜK TOPLAMLAR");
        foreach (var gun in islemler.GroupBy(i => i.Tarih.Date).OrderBy(g => g.Key))
        {
            decimal Topla(IslemTuru tur, OdemeTuru? odeme = null)
                => gun.Where(i => i.Tur == tur && (odeme is null || i.OdemeTuru == odeme)).Sum(i => i.Tutar);
            metin.AppendLine($"{gun.Key:dd.MM.yyyy dddd}: nakit yükleme {Topla(IslemTuru.Yukleme, OdemeTuru.Nakit):N2}, " +
                $"banka kartı yükleme {Topla(IslemTuru.Yukleme, OdemeTuru.BankaKarti):N2}, harcama {Topla(IslemTuru.Harcama):N2}, " +
                $"kalan para iadesi {Topla(IslemTuru.BakiyeIadesi):N2}, verilen kart {gun.Count(i => i.Tur == IslemTuru.Depozito)}");
        }

        metin.AppendLine("\nOYUNCAKLARIN GÜNLÜK BİNİŞ VE GELİRİ");
        foreach (var g in islemler.Where(i => i.Tur == IslemTuru.Harcama)
                     .GroupBy(i => (Gun: i.Tarih.Date, i.Yer)).OrderBy(g => g.Key.Gun))
            metin.AppendLine($"{g.Key.Gun:dd.MM.yyyy} {g.Key.Yer}: {g.Count()} biniş, {g.Sum(i => i.Tutar):N2} TL");

        // Hiç binilmeyenler de yazılır, yoksa asistan onlar hakkında bilgi olmadığını sanır.
        metin.AppendLine($"\nOYUNCAKLARIN {GunSayisi} GÜNLÜK TOPLAMI (0 biniş, hiç binilmedi demektir)");
        foreach (Oyuncak o in veri.Oyuncaklar.Listele())
        {
            List<Islem> binisler = islemler.Where(i => i.Tur == IslemTuru.Harcama && i.OyuncakId == o.Id).ToList();
            metin.AppendLine($"{o.Ad}: {binisler.Count} biniş, {binisler.Sum(i => i.Tutar):N2} TL");
        }

        metin.AppendLine("\nGİŞELERİN GÜNLÜK YÜKLEMESİ");
        foreach (var g in islemler.Where(i => i.Tur == IslemTuru.Yukleme)
                     .GroupBy(i => (Gun: i.Tarih.Date, i.Yer)).OrderBy(g => g.Key.Gun))
            metin.AppendLine($"{g.Key.Gun:dd.MM.yyyy} {g.Key.Yer}: {g.Count()} yükleme, {g.Sum(i => i.Tutar):N2} TL");

        metin.AppendLine("\nSAATE GÖRE TOPLAM BİNİŞ");
        foreach (var g in islemler.Where(i => i.Tur == IslemTuru.Harcama).GroupBy(i => i.Tarih.Hour).OrderBy(g => g.Key))
            metin.AppendLine($"{g.Key:00}:00-{g.Key:00}:59: {g.Count()} biniş");

        metin.AppendLine("\nKASA FARKLARI (eksi değer kasa açığıdır)");
        foreach (Vardiya v in veri.Vardiyalar.Listele(v => v.KapanisZamani >= baslangic, nameof(Vardiya.Gise)))
            metin.AppendLine($"{v.KapanisZamani:dd.MM.yyyy HH:mm} {v.Gise.Ad}: {v.KasaFarki:N2} TL");

        metin.AppendLine("\nŞU ANKİ DURUM");
        foreach (Oyuncak o in veri.Oyuncaklar.Listele())
            metin.AppendLine($"{o.Ad}: fiyat {o.Fiyat:N2} TL, {(o.Kilitli ? "kilitli" : o.Durum.Metin())}");
        foreach (Gise g in veri.Giseler.Listele()) metin.AppendLine($"{g.Ad}: {(g.Kilitli ? "kilitli" : "kilitli değil")}");
        List<Kart> musteride = veri.Kartlar.Listele(k => k.Durum == KartDurumu.Musteride);
        metin.AppendLine($"Müşterideki kart: {musteride.Count}, içlerinde kalan toplam para: {musteride.Sum(k => k.Bakiye):N2} TL");
        return metin.ToString();
    }
}
