using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;
using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Servisler;

public class VardiyaServisi
{
    private readonly IVeriOturumu _veri;

    public VardiyaServisi(IVeriOturumu veri) => _veri = veri;

    public Vardiya? AcikVardiya(int personelId)
        => _veri.Vardiyalar.Bul(v => v.PersonelId == personelId && v.KapanisZamani == null);

    public Vardiya Ac(int personelId, decimal acilisKasasi)
    {
        Personel personel = _veri.Personeller.Getir(personelId)
            ?? throw new KayitBulunamadiException("Personel bulunamadı.");
        if (AcikVardiya(personelId) is not null)
            throw new GecersizIslemException("Zaten açık bir vardiyanız var.");

        var vardiya = new Vardiya(personel, acilisKasasi);
        _veri.Vardiyalar.Ekle(vardiya);
        _veri.Kaydet();
        return vardiya;
    }

    public Vardiya Kapat(int vardiyaId, decimal sayilanKasa)
    {
        Vardiya vardiya = _veri.Vardiyalar.Getir(vardiyaId)
            ?? throw new KayitBulunamadiException("Vardiya bulunamadı.");
        vardiya.Kapat(sayilanKasa, _veri.Islemler.Listele(i => i.VardiyaId == vardiyaId));
        _veri.Kaydet();
        return vardiya;
    }
}
