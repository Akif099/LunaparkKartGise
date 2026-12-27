using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;
using Lunapark.Data;

namespace Lunapark.UI.Formlar;

public class KartAcFormu : DiyalogFormu
{
    private readonly RadioGroup _tur;
    private readonly TextEdit _sahip;

    public KartAcFormu(Veritabani veritabani) : base(veritabani, "Yeni Kart", "Kartı Aç")
    {
        StartPosition = FormStartPosition.CenterParent;
        _tur = AlanEkle("Kart türü", new RadioGroup { Name = "rdoTur", Height = 100 });
        foreach (KartTuru tur in Enum.GetValues<KartTuru>())
            _tur.Properties.Items.Add(new RadioGroupItem(tur, tur.Metin()));
        _tur.EditValue = KartTuru.Standart;
        _sahip = AlanEkle("Sahibi (isteğe bağlı)", new TextEdit { Name = "txtSahip" });
        _sahip.Properties.MaxLength = 100;
    }

    public string? AcilanKartNo { get; private set; }

    protected override bool Tamamla()
        => Dene(o => AcilanKartNo = new KartServisi(o).KartAc((KartTuru)_tur.EditValue, _sahip.Text).KartNo);
}
