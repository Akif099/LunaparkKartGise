using Lunapark.Core.Arayuzler;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;
using Lunapark.Data;
using Microsoft.Data.Sqlite;

namespace Lunapark.Tests;

/// <summary>Her test için geçici ve gerçek bir SQLite dosyası açar.</summary>
public sealed class TestVeritabani : IDisposable
{
    public const string Sifre = "test-sifresi";
    private readonly string _yol = Path.Combine(Path.GetTempPath(), $"lunapark-{Guid.NewGuid():N}.db");

    public TestVeritabani()
    {
        Veri = new Veritabani(_yol);
        Veri.Hazirla();

        using IVeriOturumu o = Veri.OturumAc();
        PersonelId = new PersonelServisi(o).Ekle("Test Görevlisi", "gise1", Sifre, PersonelRolu.Gise).Id;
        YoneticiId = new PersonelServisi(o).Ekle("Test Yönetici", "mudur", Sifre, PersonelRolu.Yonetici).Id;
        GiseId = new GiseServisi(o).Ekle("Gişe 1").Id;
        VardiyaId = new VardiyaServisi(o).Ac(PersonelId, GiseId, 500m).Id;
        var oyuncak = new Oyuncak("Dönme Dolap", 100m);
        o.Oyuncaklar.Ekle(oyuncak);
        o.Kaydet();
        OyuncakId = oyuncak.Id;
    }

    public Veritabani Veri { get; }
    public int PersonelId { get; }
    public int YoneticiId { get; }
    public int GiseId { get; }
    public int VardiyaId { get; }
    public int OyuncakId { get; }

    public T Calistir<T>(Func<IVeriOturumu, T> adim)
    {
        using IVeriOturumu o = Veri.OturumAc();
        return adim(o);
    }

    public void Yap(Action<IVeriOturumu> adim) => Calistir(o => { adim(o); return 0; });

    /// <summary>Yeni kart tanıtıp depozitosuyla birlikte müşteriye verir.</summary>
    public string KartVer(decimal bakiye, OdemeTuru odeme = OdemeTuru.Nakit, string no = "1001")
    {
        Yap(o => new KartServisi(o).Tanit(no));
        Yap(o => new KartServisi(o).MusteriyeVer(no, bakiye + 20, odeme, VardiyaId));
        return no;
    }

    public decimal Bakiye(string no) => Calistir(o => new KartServisi(o).Getir(no).Bakiye);

    /// <summary>Bugün yapılan işlemleri dün yapılmış gibi gösterir.</summary>
    public void IslemleriDuneAl()
    {
        using var baglanti = new SqliteConnection($"Data Source={_yol}");
        baglanti.Open();
        using SqliteCommand komut = baglanti.CreateCommand();
        komut.CommandText = "UPDATE Islemler SET Tarih = replace(Tarih, $bugun, $dun)";
        komut.Parameters.AddWithValue("$bugun", DateTime.Today.ToString("yyyy-MM-dd"));
        komut.Parameters.AddWithValue("$dun", DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd"));
        komut.ExecuteNonQuery();
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_yol);
    }
}
