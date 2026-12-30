using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;
using Lunapark.Data;

namespace Lunapark.UI.Formlar;

/// <summary>
/// Yöneticinin canlı izleme ekranı. Gişelerdeki yüklemeler ve oyuncaklardaki harcamalar
/// kendiliğinden görünür; şüpheli gişe veya oyuncak buradan kilitlenir.
/// </summary>
public class YoneticiFormu : TemelForm
{
    private record NoktaSatiri(IzlemeNoktasi Nokta, string Ad, string Gorevli, decimal Bugun, string Durum, string Ariza, string Kilit);

    private const string TumYerler = "Tüm yerler";

    private readonly Veritabani _veritabani;
    private readonly Personel _yonetici;
    private IzlemeDurumu? _durum;
    private DateTime? _gecmisGun; // Boşsa bugün canlı izleniyordur; gece yarısı kendiliğinden yeni güne geçer.

    private readonly LabelControl _lblNakit = RenkliEtiket("lblNakit", 20F, Color.White);
    private readonly LabelControl _lblBanka = RenkliEtiket("lblBanka", 20F, Color.White);
    private readonly LabelControl _lblHarcama = RenkliEtiket("lblHarcama", 20F, Color.White);
    private readonly LabelControl _lblKart = RenkliEtiket("lblKart", 20F, Color.White);
    private readonly LabelControl _lblYenileme = Etiket("lblYenileme", 9F);
    private readonly LabelControl _lblArizalar = Bildirim("lblArizalar", Renkler.Turuncu);
    private readonly GridControl _grdNoktalar = new() { Name = "grdNoktalar", Dock = DockStyle.Fill };
    private readonly GridControl _grdAkis = new() { Name = "grdAkis", Dock = DockStyle.Fill };
    private readonly ComboBoxEdit _cmbYer = new() { Name = "cmbYer", Width = 140 };
    private readonly TextEdit _txtKart = new() { Name = "txtKart", Width = 80 };
    private readonly DateEdit _datGun = new() { Name = "datGun", Width = 115 };
    private readonly GroupControl _grpAkis = new() { Name = "grpAkis", Dock = DockStyle.Fill };
    private readonly LabelControl _lblNakitBaslik = KutuBasligi(), _lblBankaBaslik = KutuBasligi(), _lblHarcamaBaslik = KutuBasligi(), _lblKartBaslik = KutuBasligi();

    public YoneticiFormu(Veritabani veritabani, Personel yonetici) : base(veritabani, "Lunapark - Yönetici")
    {
        _veritabani = veritabani;
        _yonetici = yonetici;
        ClientSize = new Size(1380, 760);
        MinimumSize = new Size(1200, 640);

        var bolme = new SplitContainerControl { Dock = DockStyle.Fill, SplitterPosition = 690 };
        bolme.Panel1.Controls.Add(NoktaPaneli());
        bolme.Panel2.Controls.Add(AkisPaneli());
        Controls.Add(bolme);
        Controls.Add(OzetPaneli());
        Controls.Add(UstPanel());

        Dene(o => Goster(new IzlemeServisi(o).Gun(SeciliGun)));
        Tekrarla(Yenile);
    }

    // ---------- Canlı izleme ----------

    private DateTime SeciliGun => _gecmisGun ?? DateTime.Today;

    private void GunSec()
    {
        _gecmisGun = _datGun.DateTime.Date == DateTime.Today ? null : _datGun.DateTime.Date;
        Yenile();
    }

    private void Yenile()
    {
        IzlemeDurumu? yeni = null;
        if (SessizDene(o => yeni = new IzlemeServisi(o).Gun(SeciliGun))) Goster(yeni!);
        else _lblYenileme.Text = "Veritabanına ulaşılamadı, yeniden deneniyor...";
    }

    private void Goster(IzlemeDurumu yeni)
    {
        bool canli = _gecmisGun is null;
        if (_datGun.DateTime.Date != SeciliGun) _datGun.DateTime = SeciliGun;
        string gun = canli ? "Bugün" : $"{SeciliGun:dd.MM.yyyy}";
        _lblNakitBaslik.Text = $"{gun} nakit yükleme";
        _lblBankaBaslik.Text = $"{gun} banka kartı yükleme";
        _lblHarcamaBaslik.Text = $"{gun} oyuncaklarda harcanan";
        _lblKartBaslik.Text = "Şu an müşterideki kart";
        _grpAkis.Text = canli ? "Bugünkü işlemler (canlı)" : $"{gun} gününün işlemleri";
        ((GridView)_grdNoktalar.MainView).Columns[nameof(NoktaSatiri.Bugun)].Caption = canli ? "Bugün (TL)" : $"{SeciliGun:dd.MM} (TL)";

        _lblNakit.Text = $"{yeni.Ozet.NakitYukleme:N2} TL";
        _lblBanka.Text = $"{yeni.Ozet.BankaYukleme:N2} TL";
        _lblHarcama.Text = $"{yeni.Ozet.Harcama:N2} TL";
        _lblKart.Text = $"{yeni.Ozet.MusteridekiKart}";
        _lblYenileme.Text = $"{DateTime.Now:HH:mm:ss}";

        _lblArizalar.Text = string.Join("\n", yeni.Arizalar.Select(a =>
            $"{a.Oyuncak.ToUpper()} ARIZALI ({a.Baslangic:HH:mm})  |  {a.Giseler}"));
        _lblArizalar.Visible = yeni.Arizalar.Count > 0;
        _lblArizalar.Appearance.BackColor = yeni.Arizalar.All(a => a.HepsiGordu) ? Renkler.Gri : Renkler.Turuncu;

        // Tablolar yalnızca bir şey değiştiyse yenilenir; böylece seçim ve kaydırma bozulmaz.
        bool noktalarDegisti = _durum is null || !_durum.Noktalar.SequenceEqual(yeni.Noktalar);
        bool akisDegisti = _durum is null || !_durum.Akis.SequenceEqual(yeni.Akis);
        _durum = yeni;
        if (noktalarDegisti) NoktalariGoster();
        if (akisDegisti) AkisiGoster();
    }

    private void NoktalariGoster()
    {
        var gorunum = (GridView)_grdNoktalar.MainView;
        int secili = gorunum.FocusedRowHandle;
        _grdNoktalar.DataSource = _durum!.Noktalar.Select(n => new NoktaSatiri(
            n, n.Ad, n.Gorevli, n.GunlukTutar, n.Durum, ArizaDugmesi(n), n.Kilitli ? "Kilidi Aç" : "Kilitle")).ToList();
        gorunum.FocusedRowHandle = secili;

        string yer = _cmbYer.Text;
        _cmbYer.Properties.Items.Clear();
        _cmbYer.Properties.Items.Add(TumYerler);
        _cmbYer.Properties.Items.AddRange(_durum.Noktalar.Select(n => n.Ad).ToArray());
        _cmbYer.EditValue = _cmbYer.Properties.Items.Contains(yer) ? yer : TumYerler;
    }

    private static string ArizaDugmesi(IzlemeNoktasi nokta) => nokta.Oyuncak switch
    {
        OyuncakDurumu.Acik => "Arıza Bildir",
        OyuncakDurumu.Arizali => "Tamir Edildi",
        _ => "",
    };

    private void AkisiGoster()
    {
        if (_durum is null) return;
        string kart = _txtKart.Text.Trim();
        _grdAkis.DataSource = _durum.Akis
            .Where(a => _cmbYer.Text is "" or TumYerler || a.Yer == _cmbYer.Text)
            .Where(a => kart == "" || a.KartNo.Contains(kart)).ToList();
    }

    // ---------- Arıza ve kilitleme ----------

    private void ArizaDegistir(IzlemeNoktasi nokta)
    {
        bool arizali = nokta.Oyuncak == OyuncakDurumu.Arizali;
        if (!arizali && nokta.Oyuncak != OyuncakDurumu.Acik) return;
        if (!Onayla(arizali ? $"{nokta.Ad} tamir edildi mi? Oyuncak yeniden açılacak."
            : $"{nokta.Ad} arızalı olarak bildirilsin mi?\n\nBütün gişelere bildirim gider, görevli onaylayana kadar o gişede satış durur."))
            return;

        Dene(o =>
        {
            var servis = new ArizaServisi(o);
            if (arizali) servis.TamirEdildi(nokta.Id, _yonetici.Id);
            else servis.Bildir(nokta.Id, _yonetici.Id);
        });
        Yenile();
    }

    private void KilitDegistir(IzlemeNoktasi nokta)
    {
        string? neden = null;
        if (!nokta.Kilitli)
        {
            using var form = new MetinFormu($"{nokta.Ad} Kilitlensin mi?", "Kilitleme nedeni");
            if (form.ShowDialog(this) != DialogResult.OK) return;
            neden = form.Metin;
        }
        else if (!Onayla($"{nokta.Ad} kilidi açılsın mı?")) return;

        Dene(o =>
        {
            var servis = new GiseServisi(o);
            if (nokta.GiseMi) servis.GiseKilidiDegistir(nokta.Id, !nokta.Kilitli, neden, _yonetici.Id);
            else servis.OyuncakKilidiDegistir(nokta.Id, !nokta.Kilitli, neden, _yonetici.Id);
        });
        Yenile();
    }

    private void GiseEkle()
    {
        using var form = new MetinFormu("Yeni Gişe", "Gişe adı");
        if (form.ShowDialog(this) != DialogResult.OK) return;
        Dene(o => new GiseServisi(o).Ekle(form.Metin));
        Yenile();
    }

    /// <summary>
    /// Pencereyi bağımsız açar: küçültülünce veya arkaya alınınca canlı izleme yerinde kalır.
    /// Zaten açıksa ikincisini açmaz, olanı öne getirir.
    /// </summary>
    private void PencereAc<T>(Func<T> olustur) where T : TemelForm
    {
        T? form = Application.OpenForms.OfType<T>().FirstOrDefault();
        if (form is null)
        {
            form = olustur();
            form.Show();
        }
        if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
        form.Activate();
    }

    // ---------- Ekran düzeni ----------

    private Control UstPanel()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top, Height = 64, ColumnCount = 2, BackColor = Renkler.Lacivert, Padding = new Padding(16, 0, 12, 0),
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        LabelControl baslik = RenkliEtiket("lblBaslik", 18F, Color.White);
        baslik.Text = $"CANLI İZLEME  |  {_yonetici.AdSoyad}";
        baslik.Anchor = AnchorStyles.Left;

        FlowLayoutPanel dugmeler = Satir();
        dugmeler.Anchor = AnchorStyles.Right;
        void Ekle(string ad, string metin, Action is_)
            => dugmeler.Controls.Add(RenkliDugme(ad, metin, is_, new Size(118, 40), Renkler.Turuncu, 10F));
        Ekle("btnOyuncaklar", "Oyuncaklar", () => PencereAc(() => new OyuncakYonetimFormu(_veritabani)));
        Ekle("btnKartlar", "Kartlar", () => PencereAc(() => new KartYonetimFormu(_veritabani)));
        Ekle("btnPersonel", "Personel", () => PencereAc(() => new PersonelYonetimFormu(_veritabani, _yonetici)));
        dugmeler.Controls.Add(RenkliDugme("btnAsistan", "Asistan", () => PencereAc(() => new AsistanFormu(_veritabani)), new Size(118, 40), Renkler.Mor, 10F));
        Ekle("btnRaporlar", "Raporlar", () => PencereAc(() => new RaporFormu(_veritabani)));

        panel.Controls.Add(baslik);
        panel.Controls.Add(dugmeler);
        return panel;
    }

    private Control OzetPaneli()
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Top, Height = 112, ColumnCount = 4, Padding = new Padding(8) };
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++) panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        panel.Controls.Add(Kutu(_lblNakitBaslik, _lblNakit, Renkler.Yesil));
        panel.Controls.Add(Kutu(_lblBankaBaslik, _lblBanka, Renkler.Mor));
        panel.Controls.Add(Kutu(_lblHarcamaBaslik, _lblHarcama, Renkler.Turuncu));
        panel.Controls.Add(Kutu(_lblKartBaslik, _lblKart, Renkler.Gri));
        return panel;
    }

    private static LabelControl KutuBasligi() => RenkliEtiket("", 10F, Color.White, FontStyle.Regular);

    private static Control Kutu(LabelControl baslik, LabelControl deger, Color renk)
    {
        var kutu = new Panel { Dock = DockStyle.Fill, BackColor = renk, Margin = new Padding(6) };
        baslik.Location = new Point(16, 10);
        deger.Location = new Point(14, 34);
        kutu.Controls.Add(baslik);
        kutu.Controls.Add(deger);
        return kutu;
    }

    private Control NoktaPaneli()
    {
        GridView gorunum = ListeGorunumu(_grdNoktalar);
        SutunEkle(gorunum, nameof(NoktaSatiri.Ad), "Gişe / Oyuncak", 130);
        SutunEkle(gorunum, nameof(NoktaSatiri.Gorevli), "Görevli", 110);
        SutunEkle(gorunum, nameof(NoktaSatiri.Bugun), "Bugün (TL)", 85, FormatType.Numeric, "n2");
        SutunEkle(gorunum, nameof(NoktaSatiri.Durum), "Durum", 150);
        SutunEkle(gorunum, nameof(NoktaSatiri.Ariza), "Arıza", 90);
        SutunEkle(gorunum, nameof(NoktaSatiri.Kilit), "Kilit", 85);
        var kilit = gorunum.Columns[nameof(NoktaSatiri.Kilit)];
        var ariza = gorunum.Columns[nameof(NoktaSatiri.Ariza)];
        kilit.AppearanceCell.Font = ariza.AppearanceCell.Font = new Font("Segoe UI", 9F, FontStyle.Bold | FontStyle.Underline);
        ariza.AppearanceCell.ForeColor = Renkler.Turuncu;
        kilit.AppearanceCell.ForeColor = Renkler.Kirmizi;

        gorunum.RowStyle += (_, e) =>
        {
            if (gorunum.GetRow(e.RowHandle) is not NoktaSatiri { Nokta: var nokta }) return;
            if (!nokta.Kilitli && nokta.Oyuncak != OyuncakDurumu.Arizali) return;
            e.Appearance.BackColor = nokta.Kilitli ? Renkler.AcikKirmizi : Renkler.AcikTuruncu;
            e.HighPriority = true;
        };
        // Basıldığı anda çalışır; böylece fare hafif kaysa veya liste o sırada yenilense de tıklama kaybolmaz.
        gorunum.MouseDown += (_, e) =>
        {
            var yer = gorunum.CalcHitInfo(e.Location);
            if (e.Button != MouseButtons.Left || !yer.InRowCell || (yer.Column != kilit && yer.Column != ariza)) return;
            if (gorunum.GetRow(yer.RowHandle) is not NoktaSatiri satir) return;
            DXMouseEventArgs.GetMouseArgs(e).Handled = true;
            BeginInvoke(() =>
            {
                if (yer.Column == kilit) KilitDegistir(satir.Nokta);
                else ArizaDegistir(satir.Nokta);
            });
        };

        FlowLayoutPanel ust = Satir();
        ust.Dock = DockStyle.Top;
        ust.Padding = new Padding(8, 4, 8, 4);
        ust.Controls.Add(Dugme("btnGiseEkle", "Yeni Gişe", GiseEkle, 120));

        var grup = new GroupControl { Text = "Gişeler ve oyuncaklar", Dock = DockStyle.Fill };
        grup.Controls.Add(_grdNoktalar);
        grup.Controls.Add(_lblArizalar);
        grup.Controls.Add(ust);
        return grup;
    }

    private Control AkisPaneli()
    {
        GridView gorunum = ListeGorunumu(_grdAkis);
        SutunEkle(gorunum, nameof(AkisSatiri.Tarih), "Saat", 75, FormatType.DateTime, "HH:mm:ss");
        SutunEkle(gorunum, nameof(AkisSatiri.Yer), "Nereden", 120);
        SutunEkle(gorunum, nameof(AkisSatiri.Kisi), "Kim", 110);
        SutunEkle(gorunum, nameof(AkisSatiri.KartNo), "Kart", 65);
        SutunEkle(gorunum, nameof(AkisSatiri.Islem), "İşlem", 150);
        SutunEkle(gorunum, nameof(AkisSatiri.Tutar), "Tutar", 80, FormatType.Numeric, "+#,##0.00;-#,##0.00");
        SutunEkle(gorunum, nameof(AkisSatiri.Kalan), "Kalan", 80, FormatType.Numeric, "n2");
        gorunum.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName != nameof(AkisSatiri.Tutar) || gorunum.GetRow(e.RowHandle) is not AkisSatiri satir) return;
            e.Appearance.ForeColor = satir.GirisMi ? Renkler.Yesil : Renkler.Kirmizi;
            e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
        };

        _cmbYer.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _txtKart.Properties.NullValuePrompt = "Kart no";
        _cmbYer.SelectedIndexChanged += (_, _) => AkisiGoster();
        _datGun.Properties.AllowNullInput = DefaultBoolean.False;
        _datGun.DateTime = DateTime.Today;
        _datGun.EditValueChanged += (_, _) => GunSec();
        _txtKart.EditValueChanged += (_, _) => AkisiGoster();
        FlowLayoutPanel ust = Satir();
        ust.Dock = DockStyle.Top;
        ust.Padding = new Padding(8, 4, 8, 4);
        _cmbYer.Margin = _txtKart.Margin = _datGun.Margin = new Padding(3, 8, 8, 8);
        _lblYenileme.Margin = new Padding(12, 14, 3, 3);
        ust.Controls.AddRange(new Control[]
        {
            _datGun, Dugme("btnDun", "Dün", () => _datGun.DateTime = DateTime.Today.AddDays(-1), 60),
            Dugme("btnBugun", "Bugün", () => _datGun.DateTime = DateTime.Today, 70),
            _cmbYer, _txtKart, _lblYenileme,
        });

        _grpAkis.Controls.Add(_grdAkis);
        _grpAkis.Controls.Add(ust);
        return _grpAkis;
    }
}
