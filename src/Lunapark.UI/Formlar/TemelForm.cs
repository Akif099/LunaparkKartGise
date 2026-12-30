using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;
using Lunapark.Data;

namespace Lunapark.UI.Formlar;

/// <summary>Bütün formların atası: ortak hata yönetimi ve veritabanı erişimi burada.</summary>
public abstract class TemelForm : XtraForm
{
    private readonly Veritabani? _veritabani;

    protected TemelForm(Veritabani? veritabani, string baslik)
    {
        _veritabani = veritabani;
        Text = baslik;
        Font = new Font("Segoe UI", 10F);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
    }

    /// <summary>
    /// İşi yeni bir oturumda çalıştırır. Hata olursa mesaj gösterir ve false döner.
    /// kuralHatasi verilirse iş kuralı hatası pencere yerine oraya gönderilir.
    /// </summary>
    protected bool Dene(Action<IVeriOturumu> adim, Action<LunaparkException>? kuralHatasi = null)
    {
        try
        {
            using IVeriOturumu oturum = _veritabani!.OturumAc();
            adim(oturum);
            return true;
        }
        catch (LunaparkException hata) // İş kuralı hatası: mesajı kullanıcıya uygundur.
        {
            if (kuralHatasi is null) Uyar(hata.Message);
            else kuralHatasi(hata);
        }
        catch (Exception hata) // Beklenmeyen hata
        {
            XtraMessageBox.Show(this, "İşlem yapılamadı.\n\n" + hata.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        return false;
    }

    /// <summary>
    /// Arka planda tekrarlanan yenilemeler için: hata olursa pencere açmaz, false döner.
    /// Bir sonraki yenilemede yeniden denenir.
    /// </summary>
    protected bool SessizDene(Action<IVeriOturumu> adim)
    {
        try
        {
            using IVeriOturumu oturum = _veritabani!.OturumAc();
            adim(oturum);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Form açık kaldığı sürece işi belirli aralıklarla tekrarlar.</summary>
    protected void Tekrarla(Action is_, int milisaniye = 2000)
    {
        var sayac = new System.Windows.Forms.Timer { Interval = milisaniye };
        sayac.Tick += (_, _) => is_();
        Shown += (_, _) => sayac.Start();
        Disposed += (_, _) => sayac.Dispose();
    }

    protected void Uyar(string mesaj)
        => XtraMessageBox.Show(this, mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    protected bool Onayla(string soru)
        => XtraMessageBox.Show(this, soru, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
           == DialogResult.Yes;

    // ---------- Ekranlarda ortak kullanılan parçalar ----------

    /// <summary>Salt okunur liste görünümü.</summary>
    protected static GridView ListeGorunumu(GridControl grid)
    {
        var gorunum = new GridView(grid);
        grid.MainView = gorunum;
        gorunum.OptionsBehavior.Editable = false;
        gorunum.OptionsView.ShowGroupPanel = false;
        gorunum.OptionsView.EnableAppearanceEvenRow = true;
        return gorunum;
    }

    protected static void SutunEkle(GridView gorunum, string alan, string baslik, int genislik,
        FormatType bicimTuru = FormatType.None, string bicim = "")
    {
        var sutun = gorunum.Columns.AddVisible(alan, baslik);
        sutun.Width = genislik;
        sutun.DisplayFormat.FormatType = bicimTuru;
        sutun.DisplayFormat.FormatString = bicim;
    }

    protected static LabelControl Etiket(string ad, float boyut, FontStyle stil = FontStyle.Regular)
    {
        var etiket = new LabelControl { Name = ad };
        etiket.Appearance.Font = new Font("Segoe UI", boyut, stil);
        return etiket;
    }

    protected static SimpleButton Dugme(string ad, string metin, Action tiklaninca, int genislik)
    {
        var dugme = new SimpleButton { Name = ad, Text = metin, Width = genislik, Height = 38 };
        dugme.Click += (_, _) => tiklaninca();
        return dugme;
    }

    protected static LabelControl RenkliEtiket(string ad, float boyut, Color renk, FontStyle stil = FontStyle.Bold)
    {
        LabelControl etiket = Etiket(ad, boyut, stil);
        etiket.Appearance.ForeColor = renk;
        return etiket;
    }

    protected static SimpleButton RenkliDugme(string ad, string metin, Action tiklaninca, Size boyut, Color renk, float yazi = 11F)
    {
        SimpleButton dugme = Dugme(ad, metin, tiklaninca, boyut.Width);
        dugme.Height = boyut.Height;
        dugme.Appearance.BackColor = renk;
        dugme.Appearance.ForeColor = Color.White;
        dugme.Appearance.Font = new Font("Segoe UI", yazi, FontStyle.Bold);
        dugme.Appearance.Options.UseBackColor = dugme.Appearance.Options.UseForeColor = dugme.Appearance.Options.UseFont = true;

        // Kapalı düğme renkli kalıp açıkmış gibi görünmesin.
        dugme.EnabledChanged += (_, _) => dugme.Appearance.BackColor = dugme.Enabled ? renk : Color.FromArgb(214, 217, 224);
        return dugme;
    }

    /// <summary>Ekranın üstünde duran renkli bildirim şeridi. Yazı uzarsa alt satıra geçer.</summary>
    protected static LabelControl Bildirim(string ad, Color renk)
    {
        LabelControl etiket = RenkliEtiket(ad, 13F, Color.White);
        etiket.Appearance.BackColor = renk;
        etiket.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        etiket.AutoSizeMode = LabelAutoSizeMode.Vertical;
        etiket.Padding = new Padding(14, 10, 14, 10);
        etiket.Dock = DockStyle.Top;
        etiket.Visible = false;
        return etiket;
    }

    protected static FlowLayoutPanel Satir() => new() { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
}
