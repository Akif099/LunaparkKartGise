using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;
using Lunapark.Data;

namespace Lunapark.UI.Formlar;

/// <summary>Yeni oyuncak ekler; oyuncak verilirse onu düzenler.</summary>
public class OyuncakDuzenleFormu : DiyalogFormu
{
    private readonly int? _id;
    private readonly TextEdit _ad;
    private readonly SpinEdit _fiyat, _minBoy;
    private readonly RadioGroup _durum;

    public OyuncakDuzenleFormu(Veritabani veritabani, Oyuncak? oyuncak = null)
        : base(veritabani, oyuncak is null ? "Yeni Oyuncak" : "Oyuncağı Düzenle", "Kaydet")
    {
        StartPosition = FormStartPosition.CenterParent;
        _id = oyuncak?.Id;

        _ad = AlanEkle("Oyuncak adı", new TextEdit { Name = "txtAd" });
        _fiyat = AlanEkle("Fiyat (TL)", ParaKutusu("spnFiyat"));
        _minBoy = AlanEkle("En az boy (cm, 0 = sınır yok)", new SpinEdit { Name = "spnMinBoy" });
        _minBoy.Properties.IsFloatValue = false;
        _minBoy.Properties.MaxValue = 250;
        _minBoy.Properties.Increment = 5;
        _durum = AlanEkle("Durum", new RadioGroup { Name = "rdoDurum", Height = 100 });
        // Arıza canlı izleme ekranından bildirilir ki bütün gişelere haber gitsin.
        bool arizali = oyuncak?.Durum == OyuncakDurumu.Arizali;
        _durum.Enabled = !arizali;
        foreach (OyuncakDurumu durum in Enum.GetValues<OyuncakDurumu>().Where(d => arizali == (d == OyuncakDurumu.Arizali)))
            _durum.Properties.Items.Add(new RadioGroupItem(durum, durum.Metin()));

        _ad.Text = oyuncak?.Ad ?? "";
        _fiyat.Value = oyuncak?.Fiyat ?? 0;
        _minBoy.Value = oyuncak?.MinBoyCm ?? 0;
        _durum.EditValue = oyuncak?.Durum ?? OyuncakDurumu.Acik;
    }

    protected override bool Tamamla() => Dene(o =>
    {
        var servis = new OyuncakServisi(o);
        var durum = (OyuncakDurumu)_durum.EditValue;
        if (_id is null) servis.Ekle(_ad.Text, _fiyat.Value, (int)_minBoy.Value, durum);
        else servis.Guncelle(_id.Value, _ad.Text, _fiyat.Value, (int)_minBoy.Value, durum);
    });
}
