using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;
using Lunapark.Core.Varliklar;

namespace Lunapark.Core.Servisler;

public class PersonelServisi
{
    private readonly IVeriOturumu _veri;

    public PersonelServisi(IVeriOturumu veri) => _veri = veri;

    /// <summary>Hiç personel yoksa uygulama ilk yöneticiyi oluşturma ekranını açar.</summary>
    public bool IlkKurulumGerekliMi() => !_veri.Personeller.VarMi(p => true);

    public Personel Ekle(string adSoyad, string kullaniciAdi, string sifre, PersonelRolu rol)
    {
        var personel = new Personel(adSoyad, kullaniciAdi, sifre, rol);
        if (_veri.Personeller.VarMi(p => p.KullaniciAdi == personel.KullaniciAdi))
            throw new GecersizIslemException("Bu kullanıcı adı zaten kullanılıyor.");

        _veri.Personeller.Ekle(personel);
        _veri.Kaydet();
        return personel;
    }

    public Personel GirisYap(string kullaniciAdi, string sifre)
    {
        string aranan = Personel.KullaniciAdiDuzenle(kullaniciAdi);
        Personel? personel = _veri.Personeller.Bul(p => p.KullaniciAdi == aranan);

        if (personel is null || !personel.Aktif || !personel.SifreDogruMu(sifre))
            throw new GecersizIslemException("Kullanıcı adı veya şifre hatalı.");
        return personel;
    }
}
