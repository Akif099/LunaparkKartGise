using DevExpress.XtraEditors;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;
using Lunapark.Data;

namespace Lunapark.UI.Formlar;

/// <summary>
/// Oyuncağın önündeki kart okuyucuyu canlandırır. Kart numarası yazılıp Enter'a
/// basılınca ücret karttan düşer; sonuç yeşil veya kırmızı olarak gösterilir.
/// </summary>
public class TurnikeFormu : TemelForm
{
    private record OyuncakSecenegi(Oyuncak Oyuncak)
    {
        public override string ToString() => $"{Oyuncak.Ad} - {Oyuncak.Fiyat:N2} TL";
    }

    private static readonly Color Yesil = Color.FromArgb(27, 128, 62);
    private static readonly Color Kirmizi = Color.FromArgb(190, 38, 38);

    private readonly ComboBoxEdit _cmbOyuncak = new() { Name = "cmbOyuncak", Width = 440 };
    private readonly TextEdit _txtKartNo = new() { Name = "txtKartNo", Width = 300 };
    private readonly LabelControl _lblBoy = Etiket("lblBoy", 11F);
    private readonly LabelControl _lblSonuc = Etiket("lblSonuc", 18F, FontStyle.Bold);
    private readonly LabelControl _lblAyrinti = Etiket("lblAyrinti", 12F);
    private readonly SimpleButton _btnGec;

    public TurnikeFormu(Veritabani veritabani) : base(veritabani, "Turnike")
    {
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ClientSize = new Size(500, 380);

        _cmbOyuncak.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbOyuncak.SelectedIndexChanged += (_, _) => OyuncakDegisti();
        _txtKartNo.Properties.NullValuePrompt = "Kart numarası";
        _txtKartNo.Margin = new Padding(3, 8, 3, 3);
        _btnGec = Dugme("btnGec", "Kartı Okut", KartOkut, 130);
        AcceptButton = _btnGec;

        LabelControl baslik = Etiket("lblOyuncak", 10F);
        baslik.Text = "Oyuncak";
        _lblBoy.Margin = new Padding(3, 6, 3, 14);
        _lblSonuc.Margin = new Padding(3, 24, 3, 8);
        foreach (LabelControl etiket in new[] { _lblSonuc, _lblAyrinti })
        {
            // Uzun mesajlar kesilmesin, alt satıra geçsin.
            etiket.AutoSizeMode = LabelAutoSizeMode.Vertical;
            etiket.Width = 440;
        }

        FlowLayoutPanel okuma = Satir();
        okuma.Controls.Add(_txtKartNo);
        okuma.Controls.Add(_btnGec);

        var dikey = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
            Padding = new Padding(24),
        };
        dikey.Controls.AddRange(new Control[] { baslik, _cmbOyuncak, _lblBoy, okuma, _lblSonuc, _lblAyrinti });
        Controls.Add(dikey);

        OyuncaklariYukle();
        Shown += (_, _) => _txtKartNo.Focus();
    }

    private Oyuncak? Secili => (_cmbOyuncak.SelectedItem as OyuncakSecenegi)?.Oyuncak;

    private void OyuncaklariYukle()
    {
        Dene(o => _cmbOyuncak.Properties.Items.AddRange(new OyuncakServisi(o).Listele()
            .Where(x => x.Durum == OyuncakDurumu.Acik)
            .Select(x => new OyuncakSecenegi(x)).ToArray()));

        bool var = _cmbOyuncak.Properties.Items.Count > 0;
        _btnGec.Enabled = _txtKartNo.Enabled = _cmbOyuncak.Enabled = var;
        if (var) _cmbOyuncak.SelectedIndex = 0;
        else SonucGoster("Açık oyuncak yok", "Yönetici, Oyuncaklar ekranından ekleyebilir.", Kirmizi);
    }

    private void OyuncakDegisti()
    {
        _lblBoy.Text = Secili is { MinBoyCm: > 0 } o ? $"Boy sınırı: en az {o.MinBoyCm} cm" : "Boy sınırı yok";
        _lblSonuc.Text = _lblAyrinti.Text = "";
        _txtKartNo.Focus();
    }

    private void KartOkut()
    {
        string kartNo = _txtKartNo.Text;
        if (string.IsNullOrWhiteSpace(kartNo))
        {
            SonucGoster("Geçilemez", "Kart numarasını girin.", Kirmizi);
            return;
        }

        SonucGoster("", "", Kirmizi); // Önceki kartın sonucu ekranda kalmasın.
        Dene(o =>
        {
            Islem islem = new KartServisi(o).TurnikedenGec(kartNo, Secili!.Id);
            SonucGoster("Geçebilirsiniz", $"Ücret: {islem.Tutar:N2} TL\nKalan bakiye: {islem.SonrakiBakiye:N2} TL", Yesil);
        }, kuralHatasi: mesaj => SonucGoster("Geçilemez", mesaj, Kirmizi));

        _txtKartNo.Text = ""; // Sıradaki kart için hazır.
        _txtKartNo.Focus();
    }

    private void SonucGoster(string sonuc, string ayrinti, Color renk)
    {
        _lblSonuc.Text = sonuc;
        _lblSonuc.Appearance.ForeColor = renk;
        _lblAyrinti.Text = ayrinti;
    }
}
