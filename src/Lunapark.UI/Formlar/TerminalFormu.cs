using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;
using Lunapark.Data;

namespace Lunapark.UI.Formlar;

/// <summary>
/// Oyuncağın başındaki görevlinin elinde taşıdığı cihazı canlandırır. Görevli oyuncağı
/// bir kez seçer; sonra okutulan her karttan o oyuncağın fiyatı düşer.
/// </summary>
public class TerminalFormu : TemelForm
{
    private record OyuncakSecenegi(int Id, string Ad)
    {
        public override string ToString() => Ad;
    }

    private static readonly TimeSpan SonucSuresi = TimeSpan.FromSeconds(8);

    private readonly Panel _secimPaneli = new() { Dock = DockStyle.Fill, BackColor = Renkler.Koyu };
    private readonly Panel _okumaPaneli = new() { Dock = DockStyle.Fill, BackColor = Renkler.Koyu, Visible = false };
    private readonly ComboBoxEdit _cmbOyuncak = new() { Name = "cmbOyuncak", Dock = DockStyle.Top };
    private readonly LabelControl _lblOyuncak = Ortali("lblOyuncak", 20F, 46);
    private readonly LabelControl _lblFiyat = Ortali("lblFiyat", 15F, 34);
    private readonly LabelControl _lblBoy = Ortali("lblBoy", 11F, 30);
    private readonly Panel _sonucPaneli = new() { Name = "pnlSonuc", Dock = DockStyle.Fill };
    private readonly LabelControl _lblSonuc = Ortali("lblSonuc", 30F, 150);
    private readonly LabelControl _lblAyrinti = Ortali("lblAyrinti", 14F, 110);
    private readonly TextEdit _txtKartNo = new() { Name = "txtKartNo", Dock = DockStyle.Bottom };
    private int? _oyuncakId;
    private DateTime? _sonucZamani;

    public TerminalFormu(Veritabani veritabani) : base(veritabani, "El Terminali")
    {
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ClientSize = new Size(380, 640);

        SecimPaneliniKur();
        OkumaPaneliniKur();
        Controls.Add(_secimPaneli);
        Controls.Add(_okumaPaneli);

        OyuncaklariYukle();
        Tekrarla(Yenile);
    }

    private void OyuncaklariYukle()
    {
        _cmbOyuncak.Properties.Items.Clear();
        Dene(o => _cmbOyuncak.Properties.Items.AddRange(
            new OyuncakServisi(o).Listele().Select(x => new OyuncakSecenegi(x.Id, x.Ad)).ToArray()));
        if (_cmbOyuncak.Properties.Items.Count > 0) _cmbOyuncak.SelectedIndex = 0;
    }

    private void Basla()
    {
        if (_cmbOyuncak.SelectedItem is not OyuncakSecenegi secim)
        {
            Uyar("Tanımlı oyuncak yok. Yönetici önce oyuncak eklemeli.");
            return;
        }
        _oyuncakId = secim.Id;
        _secimPaneli.Visible = false;
        _okumaPaneli.Visible = true;
        BeklemeyeGec();
        Yenile();
        _txtKartNo.Focus();
    }

    private void OyuncakDegistir()
    {
        _oyuncakId = null;
        _okumaPaneli.Visible = false;
        _secimPaneli.Visible = true;
        OyuncaklariYukle();
    }

    /// <summary>Fiyat ve kilit durumunu tazeler, eski sonucu ekrandan kaldırır.</summary>
    private void Yenile()
    {
        if (_oyuncakId is null) return;
        SessizDene(o =>
        {
            Oyuncak oyuncak = new OyuncakServisi(o).Getir(_oyuncakId.Value);
            _lblOyuncak.Text = oyuncak.Ad;
            _lblFiyat.Text = $"{oyuncak.Fiyat:N2} TL";
            _lblBoy.Text = oyuncak.MinBoyCm > 0 ? $"En az {oyuncak.MinBoyCm} cm" : "Boy sınırı yok";

            bool acik = !oyuncak.Kilitli && oyuncak.Durum == OyuncakDurumu.Acik;
            if (!acik)
            {
                string alt = oyuncak.Kilitli ? "Yöneticinize başvurun." : $"Oyuncak durumu: {oyuncak.Durum.Metin()}";
                SonucGoster(oyuncak.Kilitli ? "TERMİNAL KİLİTLİ" : "HİZMET DIŞI", alt, Renkler.Kirmizi);
            }
            else if (!_txtKartNo.Enabled || DateTime.Now - _sonucZamani > SonucSuresi)
            {
                BeklemeyeGec();
            }

            bool yeniAcildi = acik && !_txtKartNo.Enabled;
            _txtKartNo.Enabled = acik;
            if (yeniAcildi) _txtKartNo.Focus();
        });
    }

    private void KartOkut()
    {
        string kartNo = _txtKartNo.Text;
        _txtKartNo.Text = ""; // Sıradaki kart için hazır.
        if (string.IsNullOrWhiteSpace(kartNo)) return;

        BeklemeyeGec(); // Önceki kartın sonucu ekranda kalmasın.
        Dene(o =>
        {
            Islem islem = new KartServisi(o).OyuncagaBin(kartNo, _oyuncakId!.Value);
            SonucGoster("GEÇ", $"{islem.Tutar:N2} TL düştü\nKalan: {islem.SonrakiBakiye:N2} TL", Renkler.Yesil);
        }, kuralHatasi: mesaj => SonucGoster("GEÇEMEZ", mesaj, Renkler.Kirmizi));
        _txtKartNo.Focus();
    }

    private void BeklemeyeGec()
    {
        SonucGoster("KARTI OKUTUN", "", Renkler.Lacivert);
        _sonucZamani = null;
    }

    private void SonucGoster(string sonuc, string ayrinti, Color renk)
    {
        _sonucPaneli.BackColor = renk;
        _lblSonuc.Text = sonuc;
        _lblAyrinti.Text = ayrinti;
        _sonucZamani = DateTime.Now;
    }

    // ---------- Ekran düzeni ----------

    private void SecimPaneliniKur()
    {
        _secimPaneli.Padding = new Padding(24, 90, 24, 24);
        _cmbOyuncak.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbOyuncak.Properties.Appearance.Font = new Font("Segoe UI", 14F);
        _cmbOyuncak.Properties.AppearanceDropDown.Font = new Font("Segoe UI", 13F);

        LabelControl baslik = Ortali("lblBaslik", 22F, 60);
        baslik.Text = "EL TERMİNALİ";
        LabelControl soru = Ortali("lblSoru", 12F, 50);
        soru.Text = "Hangi oyuncaktasın?";
        SimpleButton basla = RenkliDugme("btnBasla", "BAŞLA", Basla, new Size(332, 60), Renkler.Yesil, 16F);
        basla.Dock = DockStyle.Bottom;

        // Üstten yaslanan kontroller ters sırayla eklenir.
        _secimPaneli.Controls.AddRange(new Control[] { _cmbOyuncak, soru, baslik, basla });
    }

    private void OkumaPaneliniKur()
    {
        _okumaPaneli.Padding = new Padding(16);
        _sonucPaneli.Controls.AddRange(new Control[] { _lblAyrinti, _lblSonuc });
        _sonucPaneli.Padding = new Padding(8, 40, 8, 8);

        _txtKartNo.Properties.Appearance.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        _txtKartNo.Properties.NullValuePrompt = "Kart no + Enter";
        _txtKartNo.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return; // Gerçek okuyucu da kodun sonunda Enter gönderir.
            e.SuppressKeyPress = true;
            KartOkut();
        };

        SimpleButton degistir = Dugme("btnDegistir", "Oyuncağı Değiştir", OyuncakDegistir, 150);
        degistir.Dock = DockStyle.Bottom;
        var bosluk = new Panel { Dock = DockStyle.Bottom, Height = 12 };
        var bosluk2 = new Panel { Dock = DockStyle.Bottom, Height = 12 };
        _okumaPaneli.Controls.AddRange(new Control[]
        {
            _sonucPaneli, _lblBoy, _lblFiyat, _lblOyuncak, bosluk2, _txtKartNo, bosluk, degistir,
        });
    }

    private static LabelControl Ortali(string ad, float boyut, int yukseklik)
    {
        LabelControl etiket = RenkliEtiket(ad, boyut, Color.White);
        etiket.AutoSizeMode = LabelAutoSizeMode.None;
        etiket.Height = yukseklik;
        etiket.Dock = DockStyle.Top;
        etiket.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        etiket.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        etiket.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        return etiket;
    }
}
