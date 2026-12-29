using System.Data;
using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;
using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Raporlar;

/// <summary>
/// Bütün raporların atası. Tarih kontrolü burada bir kez yapılır; her rapor
/// yalnızca kendi tablosunu doldurur. Ekran ve PDF, raporun türünü bilmeden çalışır.
/// </summary>
public abstract class Rapor
{
    public abstract string Ad { get; }

    /// <summary>İstenirse raporun altına eklenebilen ayrıntılı liste.</summary>
    public virtual Rapor? Dokum => null;

    public DataTable Olustur(IVeriOturumu veri, DateTime ilkGun, DateTime sonGun)
    {
        if (ilkGun.Date > sonGun.Date)
            throw new GecersizIslemException("Başlangıç tarihi bitiş tarihinden sonra olamaz.");
        return Doldur(veri, ilkGun.Date, sonGun.Date.AddDays(1));
    }

    /// <param name="baslangic">Dahil</param>
    /// <param name="bitis">Hariç (son günün ertesi günü 00:00)</param>
    protected abstract DataTable Doldur(IVeriOturumu veri, DateTime baslangic, DateTime bitis);

    protected static DataTable Tablo(params (string Baslik, Type Tur)[] sutunlar)
    {
        var tablo = new DataTable();
        foreach ((string baslik, Type tur) in sutunlar) tablo.Columns.Add(baslik, tur);
        return tablo;
    }

    /// <summary>Bu işaret olan sütunun alt toplamı alınmaz (örneğin kalan bakiye).</summary>
    public const string Toplanmaz = "Toplanmaz";

    protected static decimal Topla(IEnumerable<Islem> islemler, IslemTuru tur)
        => islemler.Where(i => i.Tur == tur).Sum(i => i.Tutar);

    protected static string Zaman(DateTime tarih) => $"{tarih:dd.MM.yyyy HH:mm}";

    public override string ToString() => Ad;
}
