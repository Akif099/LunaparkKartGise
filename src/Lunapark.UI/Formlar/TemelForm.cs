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
    /// kuralHatasi verilirse iş kuralı mesajı pencere yerine oraya gönderilir.
    /// </summary>
    protected bool Dene(Action<IVeriOturumu> adim, Action<string>? kuralHatasi = null)
    {
        try
        {
            using IVeriOturumu oturum = _veritabani!.OturumAc();
            adim(oturum);
            return true;
        }
        catch (LunaparkException hata) // İş kuralı hatası: mesajı kullanıcıya uygundur.
        {
            (kuralHatasi ?? Uyar)(hata.Message);
        }
        catch (Exception hata) // Beklenmeyen hata
        {
            XtraMessageBox.Show(this, "İşlem yapılamadı.\n\n" + hata.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        return false;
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

    protected static FlowLayoutPanel Satir() => new() { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
}
