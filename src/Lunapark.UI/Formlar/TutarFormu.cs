using DevExpress.XtraEditors;

namespace Lunapark.UI.Formlar;

/// <summary>Vardiya açılış ve kapanışında kasadaki parayı sorar.</summary>
public class TutarFormu : DiyalogFormu
{
    private readonly SpinEdit _tutar;

    public TutarFormu(string baslik, string etiket) : base(null, baslik, "Tamam")
    {
        StartPosition = FormStartPosition.CenterParent;
        _tutar = AlanEkle(etiket, ParaKutusu("spnTutar"));
    }

    public decimal Tutar => _tutar.Value;

    protected override bool Tamamla() => true;
}
