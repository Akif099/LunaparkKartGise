using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;
using Lunapark.Data;

namespace Lunapark.UI.Formlar;

/// <summary>Yöneticinin personel eklediği, şifre sıfırladığı ve hesap kapattığı ekran.</summary>
public class PersonelYonetimFormu : TemelForm
{
    private record PersonelSatiri(Personel Personel, string AdSoyad, string KullaniciAdi, string Rol, string Durum);

    private readonly Veritabani _veritabani;
    private readonly Personel _girisYapan;
    private readonly GridControl _grid = new() { Name = "grdPersonel", Dock = DockStyle.Fill };
    private readonly GridView _gorunum;
    private readonly SimpleButton _btnAktiflik;

    public PersonelYonetimFormu(Veritabani veritabani, Personel girisYapan) : base(veritabani, "Personel Yönetimi")
    {
        _veritabani = veritabani;
        _girisYapan = girisYapan;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(760, 460);
        MinimumSize = new Size(600, 360);

        _btnAktiflik = Dugme("btnAktiflik", "Pasif Yap", AktiflikDegistir, 120);
        FlowLayoutPanel dugmeler = Satir();
        dugmeler.Dock = DockStyle.Top;
        dugmeler.Padding = new Padding(12);
        dugmeler.Controls.Add(Dugme("btnEkle", "Yeni Personel", Ekle, 140));
        dugmeler.Controls.Add(Dugme("btnSifre", "Şifre Sıfırla", SifreSifirla, 130));
        dugmeler.Controls.Add(_btnAktiflik);

        _gorunum = ListeGorunumu(_grid);
        SutunEkle(_gorunum, nameof(PersonelSatiri.AdSoyad), "Ad soyad", 220);
        SutunEkle(_gorunum, nameof(PersonelSatiri.KullaniciAdi), "Kullanıcı adı", 150);
        SutunEkle(_gorunum, nameof(PersonelSatiri.Rol), "Rol", 130);
        SutunEkle(_gorunum, nameof(PersonelSatiri.Durum), "Durum", 100);
        _gorunum.FocusedRowChanged += (_, _) => DugmeyiAyarla();

        Controls.Add(_grid);
        Controls.Add(dugmeler);
        Yenile();
    }

    private Personel? Secili => (_gorunum.GetFocusedRow() as PersonelSatiri)?.Personel;

    private void Yenile()
    {
        Dene(o => _grid.DataSource = new PersonelServisi(o).Listele().Select(p => new PersonelSatiri(
            p, p.AdSoyad, p.KullaniciAdi, p.Rol.Metin(), p.Aktif ? "Aktif" : "Pasif")).ToList());
        DugmeyiAyarla();
    }

    private void DugmeyiAyarla() => _btnAktiflik.Text = Secili?.Aktif == false ? "Aktif Yap" : "Pasif Yap";

    private void Ekle()
    {
        using var form = new PersonelEkleFormu(_veritabani);
        if (form.ShowDialog(this) == DialogResult.OK) Yenile();
    }

    private void SifreSifirla()
    {
        if (Secili is not { } personel) return;
        using var form = new SifreSifirlaFormu(_veritabani, personel);
        if (form.ShowDialog(this) == DialogResult.OK) Yenile();
    }

    private void AktiflikDegistir()
    {
        if (Secili is not { } p || !Onayla($"{p.AdSoyad} {(p.Aktif ? "pasif" : "aktif")} yapılsın mı?")) return;
        Dene(o =>
        {
            var servis = new PersonelServisi(o);
            if (p.Aktif) servis.PasifYap(p.Id, _girisYapan.Id);
            else servis.AktifYap(p.Id);
        });
        Yenile();
    }
}

public class PersonelEkleFormu : DiyalogFormu
{
    private readonly TextEdit _adSoyad, _kullaniciAdi, _sifre;
    private readonly RadioGroup _rol;

    public PersonelEkleFormu(Veritabani veritabani) : base(veritabani, "Yeni Personel", "Kaydet")
    {
        StartPosition = FormStartPosition.CenterParent;
        _adSoyad = AlanEkle("Ad soyad", new TextEdit { Name = "txtAdSoyad" });
        _kullaniciAdi = AlanEkle("Kullanıcı adı", new TextEdit { Name = "txtKullaniciAdi" });
        _sifre = AlanEkle("Şifre (en az 6 karakter)", SifreKutusu("txtSifre"));
        _rol = AlanEkle("Rol", new RadioGroup { Name = "rdoRol", Height = 70 });
        foreach (PersonelRolu rol in Enum.GetValues<PersonelRolu>())
            _rol.Properties.Items.Add(new RadioGroupItem(rol, rol.Metin()));
        _rol.EditValue = PersonelRolu.Gise;
    }

    protected override bool Tamamla() => Dene(o => new PersonelServisi(o)
        .Ekle(_adSoyad.Text, _kullaniciAdi.Text, _sifre.Text, (PersonelRolu)_rol.EditValue));
}

public class SifreSifirlaFormu : DiyalogFormu
{
    private readonly int _personelId;
    private readonly TextEdit _sifre;

    public SifreSifirlaFormu(Veritabani veritabani, Personel personel)
        : base(veritabani, $"Şifre Sıfırla - {personel.AdSoyad}", "Kaydet")
    {
        StartPosition = FormStartPosition.CenterParent;
        _personelId = personel.Id;
        _sifre = AlanEkle("Yeni şifre (en az 6 karakter)", SifreKutusu("txtSifre"));
    }

    protected override bool Tamamla() => Dene(o => new PersonelServisi(o).SifreSifirla(_personelId, _sifre.Text));
}
