using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Lunapark.Core.Istisnalar;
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

    /// <summary>Geçmiş listesindeki bir okutma. Para düşmediyse Dusen boştur.</summary>
    private record OkutmaSatiri(DateTime Saat, string KartNo, string Sonuc, decimal? Dusen, decimal? Kalan, bool Gecti);

    private static readonly TimeSpan SonucSuresi = TimeSpan.FromSeconds(8);

    private readonly Panel _secimPaneli = new() { Dock = DockStyle.Fill, BackColor = Renkler.Koyu };
    private readonly Panel _okumaPaneli = new() { Dock = DockStyle.Fill, BackColor = Renkler.Koyu, Visible = false };
    private readonly ComboBoxEdit _cmbOyuncak = new() { Name = "cmbOyuncak", Dock = DockStyle.Top };
    private readonly LabelControl _lblOyuncak = Ortali("lblOyuncak", 20F, 46);
    private readonly LabelControl _lblFiyat = Ortali("lblFiyat", 15F, 34);
    private readonly LabelControl _lblBoy = Ortali("lblBoy", 11F, 30);
    private readonly Panel _sonucPaneli = new() { Name = "pnlSonuc", Dock = DockStyle.Top, Height = 132, Visible = false };
    private readonly LabelControl _lblSonuc = Ortali("lblSonuc", 24F, 52);
    private readonly LabelControl _lblAyrinti = Ortali("lblAyrinti", 13F, 64);
    private readonly GridControl _grdGecmis = new() { Name = "grdGecmis", Dock = DockStyle.Fill };
    private readonly BindingList<OkutmaSatiri> _gecmis = new();
    private readonly SimpleButton _btnOkut;
    private readonly TextEdit _txtKartNo = new() { Name = "txtKartNo", Dock = DockStyle.Bottom };
    private int? _oyuncakId;
    private DateTime? _sonucZamani;

    public TerminalFormu(Veritabani veritabani) : base(veritabani, "El Terminali")
    {
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ClientSize = new Size(380, 640);

        _btnOkut = RenkliDugme("btnOkut", "KARTI OKUT", KartOkut, new Size(348, 60), Renkler.Turuncu, 18F);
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
        _gecmis.Clear();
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
            _txtKartNo.Enabled = _btnOkut.Enabled = acik;
            if (yeniAcildi) _txtKartNo.Focus();
        });
    }

    private void KartOkut()
    {
        string kartNo = _txtKartNo.Text.Trim();
        _txtKartNo.Text = ""; // Sıradaki kart için hazır.
        _txtKartNo.Focus();
        if (kartNo.Length == 0)
        {
            SonucGoster("KART NO YOK", "Aşağıdaki kutuya kart numarasını yazın.", Renkler.Gri);
            return;
        }

        BeklemeyeGec(); // Önceki kartın sonucu ekranda kalmasın.
        Dene(o =>
        {
            Islem islem = new KartServisi(o).OyuncagaBin(kartNo, _oyuncakId!.Value);
            SonucGoster("GEÇ", $"{islem.Tutar:N2} TL düştü\nKalan: {islem.SonrakiBakiye:N2} TL", Renkler.Yesil);
            GecmiseEkle(new OkutmaSatiri(DateTime.Now, kartNo, "GEÇTİ", islem.Tutar, islem.SonrakiBakiye, true));
        }, kuralHatasi: hata =>
        {
            var yetersiz = hata as YetersizBakiyeException;
            string ayrinti = yetersiz is null ? hata.Message
                : $"Bakiye: {yetersiz.Bakiye:N2} TL\nGereken: {yetersiz.Gereken:N2} TL";
            SonucGoster(hata.Baslik, ayrinti, Renkler.Kirmizi);
            GecmiseEkle(new OkutmaSatiri(DateTime.Now, kartNo, hata.Baslik, null, yetersiz?.Bakiye, false));
        });
    }

    /// <summary>En son okutulan kart listenin en üstünde durur.</summary>
    private void GecmiseEkle(OkutmaSatiri satir)
    {
        _gecmis.Insert(0, satir);
        ((GridView)_grdGecmis.MainView).FocusedRowHandle = 0;
    }

    private void BeklemeyeGec()
    {
        _sonucPaneli.Visible = false;
        _sonucZamani = null;
    }

    private void SonucGoster(string sonuc, string ayrinti, Color renk)
    {
        _sonucPaneli.BackColor = renk;
        _lblSonuc.Text = sonuc;
        _lblAyrinti.Text = ayrinti;
        _sonucPaneli.Visible = true;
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
        _sonucPaneli.Padding = new Padding(8, 8, 8, 8);
        GecmisiKur();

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
        var bosluk3 = new Panel { Dock = DockStyle.Bottom, Height = 12 };
        _btnOkut.Dock = DockStyle.Bottom;
        _okumaPaneli.Controls.AddRange(new Control[]
        {
            _grdGecmis, _sonucPaneli, _lblBoy, _lblFiyat, _lblOyuncak,
            bosluk3, _btnOkut, bosluk2, _txtKartNo, bosluk, degistir,
        });
    }

    private void GecmisiKur()
    {
        GridView gorunum = ListeGorunumu(_grdGecmis);
        gorunum.OptionsView.ShowIndicator = false;
        gorunum.OptionsView.ShowViewCaption = true;
        gorunum.ViewCaption = "Okutma geçmişi";
        gorunum.Appearance.Empty.BackColor = Renkler.Koyu;
        SutunEkle(gorunum, nameof(OkutmaSatiri.Saat), "Saat", 62, FormatType.DateTime, "HH:mm:ss");
        SutunEkle(gorunum, nameof(OkutmaSatiri.KartNo), "Kart", 46);
        SutunEkle(gorunum, nameof(OkutmaSatiri.Sonuc), "Sonuç", 118);
        SutunEkle(gorunum, nameof(OkutmaSatiri.Dusen), "Düşen", 56, FormatType.Numeric, "n2");
        SutunEkle(gorunum, nameof(OkutmaSatiri.Kalan), "Kalan", 64, FormatType.Numeric, "n2");
        gorunum.RowStyle += (_, e) =>
        {
            if (gorunum.GetRow(e.RowHandle) is not OkutmaSatiri satir) return;
            e.Appearance.BackColor = satir.Gecti ? Renkler.Yesil : Renkler.Kirmizi;
            e.Appearance.ForeColor = Color.White;
            e.HighPriority = true;
        };
        _grdGecmis.DataSource = _gecmis;
        _grdGecmis.Click += (_, _) => _txtKartNo.Focus(); // Okuyucunun yazacağı yer hep hazır kalsın.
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
