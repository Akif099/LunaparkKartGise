using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;
using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Servisler;

public class VardiyaServisi
{
    private static readonly string[] Iliskiler = { nameof(Vardiya.Gise), nameof(Vardiya.Personel) };
    private readonly IVeriOturumu _veri;

    public VardiyaServisi(IVeriOturumu veri) => _veri = veri;

    public Vardiya Getir(int id) => _veri.Vardiyalar.Listele(v => v.Id == id, Iliskiler).SingleOrDefault()
        ?? throw new KayitBulunamadiException("Vardiya bulunamadı.");

    public Vardiya? AcikVardiya(int personelId) => _veri.Vardiyalar
        .Listele(v => v.PersonelId == personelId && v.KapanisZamani == null, Iliskiler).SingleOrDefault();

    public Vardiya Ac(int personelId, int giseId, decimal acilisKasasi)
    {
        Personel personel = _veri.Personeller.Getir(personelId)
            ?? throw new KayitBulunamadiException("Personel bulunamadı.");
        Gise gise = _veri.Giseler.Getir(giseId) ?? throw new KayitBulunamadiException("Gişe bulunamadı.");
        if (AcikVardiya(personelId) is not null)
            throw new GecersizIslemException("Zaten açık bir vardiyanız var.");
        if (_veri.Vardiyalar.VarMi(v => v.GiseId == giseId && v.KapanisZamani == null))
            throw new GecersizIslemException($"{gise.Ad} şu an başka bir görevli tarafından kullanılıyor.");

        var vardiya = new Vardiya(personel, gise, acilisKasasi);
        _veri.Vardiyalar.Ekle(vardiya);
        _veri.Kaydet();
        return vardiya;
    }

    public Vardiya Kapat(int vardiyaId, decimal sayilanKasa)
    {
        Vardiya vardiya = Getir(vardiyaId);
        vardiya.Kapat(sayilanKasa, _veri.Islemler.Listele(i => i.VardiyaId == vardiyaId));
        _veri.Kaydet();
        return vardiya;
    }
}
