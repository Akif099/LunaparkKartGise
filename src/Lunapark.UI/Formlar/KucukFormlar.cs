using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;
using Lunapark.Data;

namespace Lunapark.UI.Formlar;

/// <summary>Tek satırlık bilgi sorar: kilit nedeni, gişe adı veya kart numarası.</summary>
public class MetinFormu : DiyalogFormu
{
    private readonly TextEdit _metin;

    public MetinFormu(string baslik, string etiket) : base(null, baslik, "Tamam")
    {
        StartPosition = FormStartPosition.CenterParent;
        _metin = AlanEkle(etiket, new TextEdit { Name = "txtMetin" });
    }

    public string Metin => _metin.Text.Trim();

    protected override bool Tamamla()
    {
        if (Metin.Length > 0) return true;
        Uyar("Bu alan boş bırakılamaz.");
        return false;
    }
}

/// <summary>Görevli hangi gişede olduğunu ve açılış kasasını girer.</summary>
public class VardiyaAcFormu : DiyalogFormu
{
    private record GiseSecenegi(int Id, string Ad)
    {
        public override string ToString() => Ad;
    }

    private readonly Personel _personel;
    private readonly ComboBoxEdit _gise;
    private readonly SpinEdit _kasa;

    public VardiyaAcFormu(Veritabani veritabani, Personel personel) : base(veritabani, "Vardiya Aç", "Vardiyayı Aç")
    {
        StartPosition = FormStartPosition.CenterParent;
        _personel = personel;
        _gise = AlanEkle("Gişe", new ComboBoxEdit { Name = "cmbGise" });
        _gise.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _kasa = AlanEkle("Çekmecedeki nakit (TL)", ParaKutusu("spnKasa"));
        Dene(o => _gise.Properties.Items.AddRange(
            new GiseServisi(o).Listele().Select(g => new GiseSecenegi(g.Id, g.Ad)).ToArray()));
        if (_gise.Properties.Items.Count > 0) _gise.SelectedIndex = 0;
    }

    protected override bool Tamamla()
    {
        if (_gise.SelectedItem is not GiseSecenegi gise)
        {
            Uyar("Tanımlı gişe yok. Yönetici önce gişe eklemeli.");
            return false;
        }
        return Dene(o => new VardiyaServisi(o).Ac(_personel.Id, gise.Id, _kasa.Value));
    }
}

/// <summary>Kartta kalan paranın iadesi için yönetici onayı alır.</summary>
public class ParaIadeFormu : DiyalogFormu
{
    private readonly string _kartNo;
    private readonly int _vardiyaId;
    private readonly TextEdit _neden, _yonetici, _sifre;

    public ParaIadeFormu(Veritabani veritabani, Kart kart, int vardiyaId)
        : base(veritabani, $"Yönetici Onayı - {kart.Bakiye:N2} TL iade", "Onayla")
    {
        StartPosition = FormStartPosition.CenterParent;
        _kartNo = kart.KartNo;
        _vardiyaId = vardiyaId;
        _neden = AlanEkle("İade nedeni", new TextEdit { Name = "txtNeden" });
        _yonetici = AlanEkle("Yönetici kullanıcı adı", new TextEdit { Name = "txtYonetici" });
        _sifre = AlanEkle("Yönetici şifresi", SifreKutusu("txtSifre"));
    }

    protected override bool Tamamla() => Dene(o => new KartServisi(o)
        .KalanParayiIadeEt(_kartNo, _neden.Text, _yonetici.Text, _sifre.Text, _vardiyaId));
}
