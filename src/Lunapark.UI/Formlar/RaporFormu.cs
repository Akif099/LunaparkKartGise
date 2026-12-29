using System.Data;
using System.Diagnostics;
using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using Lunapark.Core.Raporlar;
using Lunapark.Data;

namespace Lunapark.UI.Formlar;

/// <summary>Seçilen raporu tarih aralığına göre gösterir ve PDF olarak kaydeder.</summary>
public class RaporFormu : TemelForm
{
    // Yeni bir rapor eklemek için sınıfını yazıp bu listeye koymak yeterlidir.
    private static readonly List<Rapor> Raporlar = new()
    {
        new GunlukCiroRaporu(), new TumIslemlerRaporu(), new OyuncakGelirRaporu(), new VardiyaRaporu(), new ParaIadeRaporu(), new KilitRaporu(),
    };

    private readonly ComboBoxEdit _cmbRapor = new() { Name = "cmbRapor", Width = 230 };
    private readonly DateEdit _ilkGun = new() { Name = "datIlkGun", Width = 125 };
    private readonly DateEdit _sonGun = new() { Name = "datSonGun", Width = 125 };
    private readonly GridControl _grid = new() { Name = "grdRapor", Dock = DockStyle.Fill };
    private readonly GridView _gorunum;
    private readonly GridControl _grdDokum = new() { Name = "grdDokum", Dock = DockStyle.Fill };
    private readonly GridView _dokumGorunumu;
    private readonly CheckEdit _chkDokum = new() { Name = "chkDokum", Text = "Tüm işlemleri de tek tek ekle", Width = 280 };
    private readonly FlowLayoutPanel _dokumSatiri = Satir();
    private readonly SplitContainerControl _bolme = new() { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 170 };
    private readonly SimpleButton _btnPdf;
    private string _raporAdi = "", _dokumAdi = "", _altBaslik = "";

    public RaporFormu(Veritabani veritabani) : base(veritabani, "Raporlar")
    {
        ClientSize = new Size(1120, 560);
        MinimumSize = new Size(1110, 420);

        _cmbRapor.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbRapor.Properties.Items.AddRange(Raporlar);
        _cmbRapor.SelectedIndex = 0;
        _ilkGun.DateTime = DateTime.Today.AddDays(-6);
        _sonGun.DateTime = DateTime.Today;
        foreach (DateEdit tarih in new[] { _ilkGun, _sonGun })
            tarih.Properties.AllowNullInput = DefaultBoolean.False;

        _btnPdf = Dugme("btnPdf", "PDF Kaydet", PdfKaydet, 130);
        FlowLayoutPanel ust = Satir();
        ust.Dock = DockStyle.Top;
        ust.Padding = new Padding(12);
        foreach (Control kontrol in new Control[] { _cmbRapor, _ilkGun, _sonGun })
            kontrol.Margin = new Padding(3, 8, 8, 3);
        ust.Controls.AddRange(new Control[]
        {
            _cmbRapor, TarihEtiketi("lblIlkGun", "Başlangıç"), _ilkGun, TarihEtiketi("lblSonGun", "Bitiş"), _sonGun,
            Dugme("btnDun", "Dün", () => AralikSec(DateTime.Today.AddDays(-1), DateTime.Today.AddDays(-1)), 70),
            Dugme("btnBugun", "Bugün", () => AralikSec(DateTime.Today, DateTime.Today), 80),
            Dugme("btnBuAy", "Bu Ay", BuAyiSec, 80),
            Dugme("btnGoster", "Göster", Goster, 90), _btnPdf,
        });

        _gorunum = RaporGorunumu(_grid);
        _dokumGorunumu = RaporGorunumu(_grdDokum);

        _dokumSatiri.Dock = DockStyle.Top;
        _dokumSatiri.Padding = new Padding(12, 0, 12, 8);
        _dokumSatiri.Controls.Add(_chkDokum);
        var dokumGrubu = new GroupControl { Text = "Tüm işlemler", Dock = DockStyle.Fill };
        dokumGrubu.Controls.Add(_grdDokum);
        _bolme.Panel1.Controls.Add(_grid);
        _bolme.Panel2.Controls.Add(dokumGrubu);

        Controls.Add(_bolme);
        Controls.Add(_dokumSatiri);
        Controls.Add(ust);
        _chkDokum.CheckedChanged += (_, _) => Goster();
        _cmbRapor.SelectedIndexChanged += (_, _) => Goster();
        Goster();
    }

    private static GridView RaporGorunumu(GridControl grid)
    {
        GridView gorunum = ListeGorunumu(grid);
        gorunum.OptionsView.ShowFooter = true;
        gorunum.OptionsPrint.AutoWidth = true;
        return gorunum;
    }

    private static LabelControl TarihEtiketi(string ad, string metin)
    {
        LabelControl etiket = Etiket(ad, 9F);
        etiket.Text = metin;
        etiket.Margin = new Padding(6, 14, 3, 3);
        return etiket;
    }

    private void BuAyiSec()
    {
        DateTime ayBasi = DateTime.Today.AddDays(1 - DateTime.Today.Day);
        AralikSec(ayBasi, ayBasi.AddMonths(1).AddDays(-1));
    }

    private void AralikSec(DateTime ilkGun, DateTime sonGun)
    {
        _ilkGun.DateTime = ilkGun;
        _sonGun.DateTime = sonGun;
        Goster();
    }

    private void Goster()
    {
        var rapor = (Rapor)_cmbRapor.SelectedItem;
        Rapor? dokum = _chkDokum.Checked ? rapor.Dokum : null;
        DataTable? tablo = null, dokumTablosu = null;
        if (!Dene(o =>
            {
                tablo = rapor.Olustur(o, _ilkGun.DateTime, _sonGun.DateTime);
                dokumTablosu = dokum?.Olustur(o, _ilkGun.DateTime, _sonGun.DateTime);
            })) return;

        _raporAdi = rapor.Ad;
        _dokumAdi = dokum?.Ad ?? "";
        _altBaslik = $"{_ilkGun.DateTime:dd.MM.yyyy} - {_sonGun.DateTime:dd.MM.yyyy} arası. Oluşturma: {DateTime.Now:dd.MM.yyyy HH:mm}";
        _dokumSatiri.Visible = rapor.Dokum is not null;
        _bolme.PanelVisibility = dokum is null ? SplitPanelVisibility.Panel1 : SplitPanelVisibility.Both;
        TabloyuGoster(_gorunum, tablo!);
        if (dokumTablosu is not null) TabloyuGoster(_dokumGorunumu, dokumTablosu);
        _btnPdf.Enabled = tablo!.Rows.Count > 0;
    }

    private static void TabloyuGoster(GridView gorunum, DataTable tablo)
    {
        gorunum.Columns.Clear();
        gorunum.GridControl.DataSource = tablo;
        gorunum.PopulateColumns();
        foreach (GridColumn sutun in gorunum.Columns)
            SutunBicimle(sutun, toplamVar: !tablo.Columns[sutun.FieldName]!.ExtendedProperties.ContainsKey(Rapor.Toplanmaz));
        gorunum.BestFitColumns();
    }

    private static void SutunBicimle(GridColumn sutun, bool toplamVar)
    {
        sutun.Caption = sutun.FieldName; // DevExpress'in başlığı kendisi değiştirmesini önler.
        if (sutun.ColumnType == typeof(DateTime))
        {
            sutun.DisplayFormat.FormatType = FormatType.DateTime;
            sutun.DisplayFormat.FormatString = "dd.MM.yyyy";
        }
        else if (sutun.ColumnType == typeof(decimal))
        {
            sutun.DisplayFormat.FormatType = FormatType.Numeric;
            sutun.DisplayFormat.FormatString = "n2";
            if (toplamVar) sutun.Summary.Add(SummaryItemType.Sum, sutun.FieldName, "{0:n2}");
        }
        else if (sutun.ColumnType == typeof(int))
        {
            sutun.Summary.Add(SummaryItemType.Sum, sutun.FieldName, "{0}");
        }
    }

    private void PdfKaydet()
    {
        using var pencere = new SaveFileDialog
        {
            Filter = "PDF dosyası (*.pdf)|*.pdf",
            FileName = $"{_raporAdi} {DateTime.Now:yyyy-MM-dd}.pdf",
        };
        if (pencere.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            PdfeYaz(pencere.FileName);
        }
        catch (Exception hata)
        {
            Uyar("PDF kaydedilemedi. Dosya başka bir programda açık olabilir.\n\n" + hata.Message);
            return;
        }
        if (Onayla("PDF kaydedildi. Şimdi açılsın mı?"))
            Dene(_ => Process.Start(new ProcessStartInfo(pencere.FileName) { UseShellExecute = true }));
    }

    public void PdfeYaz(string dosyaYolu)
    {
        var tablolar = new List<(string, GridControl)> { (_raporAdi, _grid) };
        if (_bolme.PanelVisibility == SplitPanelVisibility.Both) tablolar.Add((_dokumAdi, _grdDokum));
        PdfYazici.Kaydet(dosyaYolu, _altBaslik, tablolar.ToArray());
    }
}
