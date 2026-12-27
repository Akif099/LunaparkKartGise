using System.Security.Cryptography;
using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;
using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Servisler;

/// <summary>Gişe ve turnikedeki kart işlemleri.</summary>
public class KartServisi
{
    // Yeni bir kart türü eklemek için buraya tek satır eklemek yeterlidir.
    private static readonly Dictionary<KartTuru, Func<string, string?, Kart>> KartUreticileri = new()
    {
        [KartTuru.Standart] = (no, sahip) => new StandartKart(no, sahip),
        [KartTuru.Ogrenci] = (no, sahip) => new OgrenciKart(no, sahip),
        [KartTuru.Vip] = (no, sahip) => new VipKart(no, sahip),
    };

    private readonly IVeriOturumu _veri;

    public KartServisi(IVeriOturumu veri) => _veri = veri;

    public Kart KartAc(KartTuru tur, string? sahipAdi = null)
    {
        Kart kart = KartUreticileri[tur](YeniKartNo(), sahipAdi);
        _veri.Kartlar.Ekle(kart);
        _veri.Kaydet();
        return kart;
    }

    public Kart KartGetir(string kartNo)
    {
        string aranan = kartNo.Trim();
        return _veri.Kartlar.Bul(k => k.KartNo == aranan)
            ?? throw new KayitBulunamadiException($"{aranan} numaralı kart bulunamadı.");
    }

    public Islem Yukle(string kartNo, decimal tutar, int vardiyaId)
    {
        Islem islem = KartGetir(kartNo).Yukle(tutar, VardiyaGetir(vardiyaId));
        _veri.Kaydet();
        return islem;
    }

    public Islem IadeEt(string kartNo, decimal tutar, int vardiyaId)
    {
        Islem islem = KartGetir(kartNo).IadeEt(tutar, VardiyaGetir(vardiyaId));
        _veri.Kaydet();
        return islem;
    }

    public Islem TurnikedenGec(string kartNo, int oyuncakId)
    {
        Oyuncak oyuncak = _veri.Oyuncaklar.Getir(oyuncakId)
            ?? throw new KayitBulunamadiException("Oyuncak bulunamadı.");
        Islem islem = KartGetir(kartNo).Harca(oyuncak);
        _veri.Kaydet();
        return islem;
    }

    public void KayipBildir(string kartNo)
    {
        KartGetir(kartNo).KayipBildir();
        _veri.Kaydet();
    }

    public void YenidenAktifEt(string kartNo)
    {
        KartGetir(kartNo).YenidenAktifEt();
        _veri.Kaydet();
    }

    /// <summary>Kartın işlemlerini yeniden eskiye doğru, oyuncak bilgisiyle getirir.</summary>
    public List<Islem> Gecmis(int kartId)
    {
        // Aynı oturumda yüklenen oyuncakları EF Core işlemlere kendisi bağlar.
        _veri.Oyuncaklar.Listele();
        return _veri.Islemler.Listele(i => i.KartId == kartId)
            .OrderByDescending(i => i.Id).ToList();
    }

    private Vardiya VardiyaGetir(int id)
        => _veri.Vardiyalar.Getir(id) ?? throw new KayitBulunamadiException("Vardiya bulunamadı.");

    private string YeniKartNo()
    {
        string no;
        do
        {
            no = RandomNumberGenerator.GetInt32(10_000_000, 100_000_000).ToString();
        } while (_veri.Kartlar.VarMi(k => k.KartNo == no));
        return no;
    }
}
