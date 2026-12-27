using DevExpress.XtraEditors;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;
using Lunapark.Data;

namespace Lunapark.UI.Formlar;

/// <summary>Uygulama ilk açıldığında yönetici hesabını oluşturur; hazır şifre kullanılmaz.</summary>
public class IlkKurulumFormu : DiyalogFormu
{
    private readonly TextEdit _adSoyad, _kullaniciAdi, _sifre, _sifreTekrar;

    public IlkKurulumFormu(Veritabani veritabani)
        : base(veritabani, "İlk Kurulum - Yönetici Hesabı", "Hesabı Oluştur")
    {
        _adSoyad = AlanEkle("Ad soyad", new TextEdit { Name = "txtAdSoyad" });
        _kullaniciAdi = AlanEkle("Kullanıcı adı", new TextEdit { Name = "txtKullaniciAdi" });
        _sifre = AlanEkle("Şifre (en az 6 karakter)", SifreKutusu("txtSifre"));
        _sifreTekrar = AlanEkle("Şifre tekrar", SifreKutusu("txtSifreTekrar"));
    }

    protected override bool Tamamla()
    {
        if (_sifre.Text != _sifreTekrar.Text)
        {
            Uyar("Şifreler birbirinden farklı.");
            return false;
        }
        return Dene(o => new PersonelServisi(o)
            .Ekle(_adSoyad.Text, _kullaniciAdi.Text, _sifre.Text, PersonelRolu.Yonetici));
    }
}
