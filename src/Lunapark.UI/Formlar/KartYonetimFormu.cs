using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;
using Lunapark.Data;

namespace Lunapark.UI.Formlar;

/// <summary>Yöneticinin kartları sisteme tanıttığı ekran.</summary>
public class KartYonetimFormu : TemelForm
{
    private record KartSatiri(string KartNo, string Durum, decimal Bakiye);

    private const int TopluAdet = 20;

    private readonly GridControl _grid = new() { Name = "grdKartlar", Dock = DockStyle.Fill };
    private readonly GridView _gorunum;

    public KartYonetimFormu(Veritabani veritabani) : base(veritabani, "Kartlar")
    {
        ClientSize = new Size(620, 520);

        FlowLayoutPanel dugmeler = Satir();
        dugmeler.Dock = DockStyle.Top;
        dugmeler.Padding = new Padding(12);
        dugmeler.Controls.Add(Dugme("btnTanit", "Yeni Kart Tanıt", Tanit, 150));
        dugmeler.Controls.Add(Dugme("btnTopluEkle", $"{TopluAdet} Kart Ekle", TopluEkle, 130));
        dugmeler.Controls.Add(Dugme("btnSil", "Sil", Sil, 90));

        _gorunum = ListeGorunumu(_grid);
        SutunEkle(_gorunum, nameof(KartSatiri.KartNo), "Kart no", 180);
        SutunEkle(_gorunum, nameof(KartSatiri.Durum), "Durum", 160);
        SutunEkle(_gorunum, nameof(KartSatiri.Bakiye), "Bakiye (TL)", 140, FormatType.Numeric, "n2");

        Controls.Add(_grid);
        Controls.Add(dugmeler);
        Yenile();
    }

    private void Yenile() => Dene(o => _grid.DataSource = new KartServisi(o).Listele()
        .Select(k => new KartSatiri(k.KartNo, k.Durum.Metin(), k.Bakiye)).ToList());

    private void Tanit()
    {
        using var form = new MetinFormu("Yeni Kart Tanıt", "Kartı okutun veya kodunu yazın");
        if (form.ShowDialog(this) != DialogResult.OK) return;
        Dene(o => new KartServisi(o).Tanit(form.Metin));
        Yenile();
    }

    /// <summary>Numaraları uygulama verir, sırayla devam eder.</summary>
    private void TopluEkle()
    {
        List<Kart> yeniler = new();
        if (!Dene(o => yeniler = new KartServisi(o).TopluTanit(TopluAdet))) return;
        Yenile();
        _gorunum.FocusedRowHandle = _gorunum.LocateByValue(nameof(KartSatiri.KartNo), yeniler[^1].KartNo);
        XtraMessageBox.Show(this, $"{yeniler.Count} kart eklendi: {yeniler[0].KartNo} - {yeniler[^1].KartNo}",
            "Kartlar", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void Sil()
    {
        if (_gorunum.GetFocusedRow() is not KartSatiri kart || !Onayla($"{kart.KartNo} numaralı kart silinsin mi?")) return;
        Dene(o => new KartServisi(o).Sil(kart.KartNo));
        Yenile();
    }
}
