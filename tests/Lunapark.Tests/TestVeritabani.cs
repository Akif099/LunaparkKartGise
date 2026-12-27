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
        VardiyaId = new VardiyaServisi(o).Ac(PersonelId, 500m).Id;
        var oyuncak = new Oyuncak("Dönme Dolap", 100m);
        o.Oyuncaklar.Ekle(oyuncak);
        o.Kaydet();
        OyuncakId = oyuncak.Id;
    }

    public Veritabani Veri { get; }
    public int PersonelId { get; }
    public int VardiyaId { get; }
    public int OyuncakId { get; }

    public T Calistir<T>(Func<IVeriOturumu, T> adim)
    {
        using IVeriOturumu o = Veri.OturumAc();
        return adim(o);
    }

    public string KartAc(KartTuru tur, decimal bakiye) => Calistir(o =>
    {
        var servis = new KartServisi(o);
        string no = servis.KartAc(tur).KartNo;
        if (bakiye > 0) servis.Yukle(no, bakiye, VardiyaId);
        return no;
    });

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_yol);
    }
}
