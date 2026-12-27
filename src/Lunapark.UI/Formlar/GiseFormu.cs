using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;
using Lunapark.Data;

namespace Lunapark.UI.Formlar;

/// <summary>Gişe görevlisinin kart açtığı, para yüklediği ve iade yaptığı ana ekran.</summary>
public class GiseFormu : TemelForm
{
    /// <summary>İşlem tablosundaki bir satır.</summary>
    private record IslemSatiri(DateTime Tarih, string Islem, string Oyuncak, decimal Tutar, decimal Bakiye);

    private static readonly int[] HazirTutarlar = { 100, 200, 500, 1000 };

    private readonly Veritabani _veritabani;
    private readonly Personel _personel;
    private int? _vardiyaId;
    private string? _kartNo;

    private readonly LabelControl _lblVardiya = Etiket("lblVardiya", 10F);
    private readonly SimpleButton _btnVardiya;
    private readonly TextEdit _txtKartNo = new() { Name = "txtKartNo", Width = 190 };
    private readonly LabelControl _lblKart = Etiket("lblKart", 12F);
    private readonly LabelControl _lblBakiye = Etiket("lblBakiye", 26F, FontStyle.Bold);
    private readonly SpinEdit _spnTutar = DiyalogFormu.ParaKutusu("spnTutar");
    private readonly SimpleButton _btnYukle, _btnIade, _btnKayip;
    private readonly FlowLayoutPanel _hazirTutarPaneli = Satir();
    private readonly GridControl _grid = new() { Name = "grdIslemler", Dock = DockStyle.Fill };
    private Kart? _kart;

    public GiseFormu(Veritabani veritabani, Personel personel) : base(veritabani, "Lunapark - Gişe")
    {
        _veritabani = veritabani;
        _personel = personel;
        ClientSize = new Size(1120, 640);
        MinimumSize = new Size(980, 600);

        _btnVardiya = Dugme("btnVardiya", "Vardiya Aç", VardiyaDugmesi, 150);
        _btnYukle = Dugme("btnYukle", "Para Yükle", ParaYukle, 150);
        _btnIade = Dugme("btnIade", "İade Et", IadeEt, 120);
        _btnKayip = Dugme("btnKayip", "Kayıp Bildir", KayipDugmesi, 180);

        Controls.Add(IslemPaneli());
        Controls.Add(KartPaneli());
        Controls.Add(UstPanel());

        _txtKartNo.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            KartBul(_txtKartNo.Text);
        };
        FormClosing += KapanirkenSor;

        VardiyaYenile();
        KartGoster(null, new List<Islem>());
    }

    // ---------- Vardiya ----------

    private void VardiyaYenile()
    {
        Dene(o =>
        {
            Vardiya? vardiya = new VardiyaServisi(o).AcikVardiya(_personel.Id);
            _vardiyaId = vardiya?.Id;
            _lblVardiya.Text = vardiya is null
                ? "Vardiya kapalı - para işlemi için vardiya açın"
                : $"Vardiya açık - {vardiya.AcilisZamani:dd.MM.yyyy HH:mm}";
        });
        _btnVardiya.Text = _vardiyaId is null ? "Vardiya Aç" : "Vardiyayı Kapat";
        DugmeleriAyarla();
    }

    private void VardiyaDugmesi()
    {
        bool aciliyor = _vardiyaId is null;
        using var form = aciliyor
            ? new TutarFormu("Vardiya Aç", "Kasadaki açılış parası (TL)")
            : new TutarFormu("Vardiyayı Kapat", "Sayılan kasa (TL)");
        if (form.ShowDialog(this) != DialogResult.OK) return;

        Vardiya? kapanan = null;
        bool oldu = Dene(o =>
        {
            var servis = new VardiyaServisi(o);
            if (aciliyor) servis.Ac(_personel.Id, form.Tutar);
            else kapanan = servis.Kapat(_vardiyaId!.Value, form.Tutar);
        });
        if (!oldu) return;

        VardiyaYenile();
        if (kapanan is not null) KasaSonucuGoster(kapanan);
    }

    private void KasaSonucuGoster(Vardiya v)
    {
        decimal fark = v.KasaFarki ?? 0;
        string sonuc = fark == 0 ? "Kasa tam."
            : fark < 0 ? $"Kasa açığı: {-fark:N2} TL"
            : $"Kasa fazlası: {fark:N2} TL";
        XtraMessageBox.Show(this,
            $"Beklenen: {v.BeklenenKasa:N2} TL\nSayılan: {v.SayilanKasa:N2} TL\n\n{sonuc}",
            "Vardiya Kapandı", MessageBoxButtons.OK,
            fark == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
    }

    private void KapanirkenSor(object? sender, FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && _vardiyaId is not null
            && !Onayla("Vardiyanız hâlâ açık. Yine de çıkılsın mı?"))
            e.Cancel = true;
    }

    // ---------- Kart ----------

    private void KartBul(string kartNo)
    {
        if (string.IsNullOrWhiteSpace(kartNo))
        {
            Uyar("Kart numarasını girin.");
            return;
        }
        Dene(o =>
        {
            var servis = new KartServisi(o);
            Kart kart = servis.KartGetir(kartNo);
            KartGoster(kart, servis.Gecmis(kart.Id));
        });
    }

    private void KartAc()
    {
        using var form = new KartAcFormu(_veritabani);
        if (form.ShowDialog(this) == DialogResult.OK)
            KartBul(form.AcilanKartNo!);
    }

    private void ParaYukle()
    {
        if (Dene(o => new KartServisi(o).Yukle(_kartNo!, _spnTutar.Value, _vardiyaId!.Value)))
            _spnTutar.Value = 0;
        KartBul(_kartNo!);
    }

    private void IadeEt()
    {
        decimal tutar = _spnTutar.Value;
        if (!Onayla($"{_kartNo} numaralı karttan {tutar:N2} TL iade edilsin mi?")) return;
        if (Dene(o => new KartServisi(o).IadeEt(_kartNo!, tutar, _vardiyaId!.Value)))
            _spnTutar.Value = 0;
        KartBul(_kartNo!);
    }

    private void KayipDugmesi()
    {
        bool kayip = _kart!.Durum == KartDurumu.Kayip;
        string soru = kayip ? "Kart yeniden kullanıma açılsın mı?" : "Kart kayıp olarak işaretlensin mi?";
        if (!Onayla(soru)) return;
        Dene(o =>
        {
            var servis = new KartServisi(o);
            if (kayip) servis.YenidenAktifEt(_kartNo!);
            else servis.KayipBildir(_kartNo!);
        });
        KartBul(_kartNo!);
    }

    private void KartGoster(Kart? kart, List<Islem> islemler)
    {
        _kart = kart;
        _kartNo = kart?.KartNo;
        _txtKartNo.Text = _kartNo ?? "";
        _lblBakiye.Text = kart is null ? "-" : $"{kart.Bakiye:N2} TL";
        _lblKart.Text = kart is null
            ? "Kart okutun veya yeni kart açın"
            : $"No: {kart.KartNo}\nTür: {kart.Tur.Metin()}\nSahibi: {kart.SahipAdi ?? "-"}\nDurum: {kart.Durum.Metin()}";
        _btnKayip.Text = kart?.Durum == KartDurumu.Kayip ? "Yeniden Aktif Et" : "Kayıp Bildir";

        _grid.DataSource = islemler.Select(i => new IslemSatiri(
            i.Tarih, i.Tur.Metin(), i.Oyuncak?.Ad ?? "",
            i.Tur == IslemTuru.Yukleme ? i.Tutar : -i.Tutar, i.SonrakiBakiye)).ToList();
        DugmeleriAyarla();
    }

    private void DugmeleriAyarla()
    {
        bool paraIslemi = _vardiyaId is not null && _kart?.Durum == KartDurumu.Aktif;
        _btnYukle.Enabled = _btnIade.Enabled = _spnTutar.Enabled = _hazirTutarPaneli.Enabled = paraIslemi;
        _btnKayip.Enabled = _kart is not null && _kart.Durum != KartDurumu.Kapali;
    }

    // ---------- Ekran düzeni ----------

    private Control UstPanel()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, ColumnCount = 3, Padding = new Padding(16, 10, 16, 10),
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        LabelControl personel = Etiket("lblPersonel", 12F, FontStyle.Bold);
        personel.Text = $"{_personel.AdSoyad} ({_personel.Rol.Metin()})";
        personel.Anchor = _lblVardiya.Anchor = AnchorStyles.Left;
        _lblVardiya.Margin = new Padding(3, 3, 16, 3);
        panel.Controls.Add(personel);
        panel.Controls.Add(_lblVardiya);
        panel.Controls.Add(_btnVardiya);
        return panel;
    }

    private Control KartPaneli()
    {
        var grup = new GroupControl { Text = "Kart", Dock = DockStyle.Left, Width = 440 };
        var dikey = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
            Padding = new Padding(12), AutoScroll = true,
        };

        FlowLayoutPanel arama = Satir();
        _txtKartNo.Properties.NullValuePrompt = "Kart numarası";
        _txtKartNo.Margin = new Padding(3, 8, 3, 3);
        arama.Controls.Add(_txtKartNo);
        arama.Controls.Add(Dugme("btnBul", "Bul", () => KartBul(_txtKartNo.Text), 70));
        arama.Controls.Add(Dugme("btnKartAc", "Yeni Kart", KartAc, 110));

        foreach (int tutar in HazirTutarlar)
            _hazirTutarPaneli.Controls.Add(Dugme($"btn{tutar}", $"{tutar} TL", () => _spnTutar.Value = tutar, 88));

        FlowLayoutPanel paraDugmeleri = Satir();
        paraDugmeleri.Controls.Add(_btnYukle);
        paraDugmeleri.Controls.Add(_btnIade);

        LabelControl tutarBasligi = Etiket("lblTutar", 10F);
        tutarBasligi.Text = "Tutar (TL)";
        tutarBasligi.Margin = new Padding(3, 16, 3, 3);
        _spnTutar.Width = 190;
        _lblBakiye.Margin = new Padding(3, 12, 3, 12);

        dikey.Controls.AddRange(new Control[]
        {
            arama, _lblBakiye, _lblKart, tutarBasligi, _spnTutar, _hazirTutarPaneli, paraDugmeleri, _btnKayip,
        });
        grup.Controls.Add(dikey);
        return grup;
    }

    private Control IslemPaneli()
    {
        var gorunum = new GridView(_grid);
        _grid.MainView = gorunum;
        gorunum.OptionsBehavior.Editable = false;
        gorunum.OptionsView.ShowGroupPanel = false;
        gorunum.OptionsView.EnableAppearanceEvenRow = true;

        SutunEkle(gorunum, nameof(IslemSatiri.Tarih), "Tarih", 150, FormatType.DateTime, "dd.MM.yyyy HH:mm");
        SutunEkle(gorunum, nameof(IslemSatiri.Islem), "İşlem", 100);
        SutunEkle(gorunum, nameof(IslemSatiri.Oyuncak), "Oyuncak", 150);
        SutunEkle(gorunum, nameof(IslemSatiri.Tutar), "Tutar (TL)", 110, FormatType.Numeric, "n2");
        SutunEkle(gorunum, nameof(IslemSatiri.Bakiye), "Kalan (TL)", 110, FormatType.Numeric, "n2");

        var grup = new GroupControl { Text = "Kart İşlemleri", Dock = DockStyle.Fill };
        grup.Controls.Add(_grid);
        return grup;
    }

    private static void SutunEkle(GridView gorunum, string alan, string baslik, int genislik,
        FormatType bicimTuru = FormatType.None, string bicim = "")
    {
        var sutun = gorunum.Columns.AddVisible(alan, baslik);
        sutun.Width = genislik;
        sutun.DisplayFormat.FormatType = bicimTuru;
        sutun.DisplayFormat.FormatString = bicim;
    }

    private static LabelControl Etiket(string ad, float boyut, FontStyle stil = FontStyle.Regular)
    {
        var etiket = new LabelControl { Name = ad };
        etiket.Appearance.Font = new Font("Segoe UI", boyut, stil);
        return etiket;
    }

    private static SimpleButton Dugme(string ad, string metin, Action tiklaninca, int genislik)
    {
        var dugme = new SimpleButton { Name = ad, Text = metin, Width = genislik, Height = 38 };
        dugme.Click += (_, _) => tiklaninca();
        return dugme;
    }

    private static FlowLayoutPanel Satir() => new() { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
}
