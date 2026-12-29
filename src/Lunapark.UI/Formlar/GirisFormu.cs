using DevExpress.XtraEditors;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;
using Lunapark.Data;

namespace Lunapark.UI.Formlar;

public class GirisFormu : DiyalogFormu
{
    private readonly TextEdit _kullaniciAdi, _sifre;

    public GirisFormu(Veritabani veritabani) : base(veritabani, "Lunapark - Personel Girişi", "Giriş Yap")
    {
        _kullaniciAdi = AlanEkle("Kullanıcı adı", new TextEdit { Name = "txtKullaniciAdi" });
        _sifre = AlanEkle("Şifre", SifreKutusu("txtSifre"));
        EkDugme(Dugme("btnTerminal", "El Terminali", () => { TerminalIstendi = true; DialogResult = DialogResult.OK; }, 98));
    }

    /// <summary>Giriş yapmadan el terminali ekranı istendi.</summary>
    public bool TerminalIstendi { get; private set; }
    public Personel? GirisYapan { get; private set; }

    protected override bool Tamamla()
    {
        bool oldu = Dene(o => GirisYapan = new PersonelServisi(o).GirisYap(_kullaniciAdi.Text, _sifre.Text));
        if (!oldu)
        {
            _sifre.Text = "";
            _sifre.Focus();
        }
        return oldu;
    }
}
