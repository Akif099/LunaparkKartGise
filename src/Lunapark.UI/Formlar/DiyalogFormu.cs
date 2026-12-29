using DevExpress.XtraEditors;
using Lunapark.Data;

namespace Lunapark.UI.Formlar;

/// <summary>
/// Alt alta "etiket - giriş alanı" ve altta iki düğme olan küçük pencerelerin atası.
/// Alt sınıf alanlarını ekler ve Tamamla metodunu yazar.
/// </summary>
public abstract class DiyalogFormu : TemelForm
{
    private readonly TableLayoutPanel _alanlar;
    private readonly FlowLayoutPanel _dugmeler;

    protected DiyalogFormu(Veritabani? veritabani, string baslik, string tamamMetni)
        : base(veritabani, baslik)
    {
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(20);

        _alanlar = new TableLayoutPanel
        {
            ColumnCount = 2,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
        };

        var tamam = new SimpleButton { Name = "btnTamam", Text = tamamMetni, Width = 130, Height = 36 };
        var iptal = new SimpleButton { Name = "btnIptal", Text = "Vazgeç", Width = 100, Height = 36, DialogResult = DialogResult.Cancel };
        tamam.Click += (_, _) => { if (Tamamla()) DialogResult = DialogResult.OK; };

        _dugmeler = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
            Dock = DockStyle.Bottom,
            Padding = new Padding(0, 12, 0, 0),
        };
        _dugmeler.Controls.Add(iptal);
        _dugmeler.Controls.Add(tamam);

        Controls.Add(_alanlar);
        Controls.Add(_dugmeler);
        AcceptButton = tamam;
        CancelButton = iptal;
    }

    protected void EkDugme(SimpleButton dugme) => _dugmeler.Controls.Add(dugme);

    /// <summary>İşlem başarılıysa true döner ve pencere kapanır.</summary>
    protected abstract bool Tamamla();

    protected T AlanEkle<T>(string etiket, T alan) where T : Control
    {
        alan.Width = 260;
        alan.Margin = new Padding(3, 6, 3, 6);
        _alanlar.Controls.Add(new LabelControl
        {
            Text = etiket,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(3, 6, 16, 6),
        });
        _alanlar.Controls.Add(alan);
        return alan;
    }

    protected static TextEdit SifreKutusu(string ad)
    {
        var kutu = new TextEdit { Name = ad };
        kutu.Properties.UseSystemPasswordChar = true;
        return kutu;
    }

    public static SpinEdit ParaKutusu(string ad)
    {
        var kutu = new SpinEdit { Name = ad };
        kutu.Properties.MinValue = 0;
        kutu.Properties.MaxValue = 100_000;
        kutu.Properties.Increment = 50;
        kutu.Properties.MaskSettings.Configure<DevExpress.XtraEditors.Mask.MaskSettings.Numeric>(m => m.MaskExpression = "n2");
        kutu.Properties.UseMaskAsDisplayFormat = true;
        return kutu;
    }
}
