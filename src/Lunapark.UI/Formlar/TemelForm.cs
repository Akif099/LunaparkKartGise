using DevExpress.XtraEditors;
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

    /// <summary>İşi yeni bir oturumda çalıştırır. Hata olursa mesaj gösterir ve false döner.</summary>
    protected bool Dene(Action<IVeriOturumu> adim)
    {
        try
        {
            using IVeriOturumu oturum = _veritabani!.OturumAc();
            adim(oturum);
            return true;
        }
        catch (LunaparkException hata) // İş kuralı hatası: mesajı kullanıcıya uygundur.
        {
            Uyar(hata.Message);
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
}
