using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;
using Lunapark.Data;

namespace Lunapark.UI.Formlar;

/// <summary>Yöneticinin oyuncakları listelediği, eklediği, düzenlediği ve sildiği ekran.</summary>
public class OyuncakYonetimFormu : TemelForm
{
    private record OyuncakSatiri(Oyuncak Oyuncak, string Ad, decimal Fiyat, string MinBoy, string Durum);

    private readonly Veritabani _veritabani;
    private readonly GridControl _grid = new() { Name = "grdOyuncaklar", Dock = DockStyle.Fill };
    private readonly GridView _gorunum;
    private readonly SimpleButton _btnDuzenle, _btnSil;

    public OyuncakYonetimFormu(Veritabani veritabani) : base(veritabani, "Oyuncak Yönetimi")
    {
        _veritabani = veritabani;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(760, 480);
        MinimumSize = new Size(600, 360);

        _btnDuzenle = Dugme("btnDuzenle", "Düzenle", Duzenle, 110);
        _btnSil = Dugme("btnSil", "Sil", Sil, 90);
        FlowLayoutPanel dugmeler = Satir();
        dugmeler.Dock = DockStyle.Top;
        dugmeler.Padding = new Padding(12);
        dugmeler.Controls.Add(Dugme("btnEkle", "Yeni Oyuncak", Ekle, 140));
        dugmeler.Controls.Add(_btnDuzenle);
        dugmeler.Controls.Add(_btnSil);

        _gorunum = ListeGorunumu(_grid);
        SutunEkle(_gorunum, nameof(OyuncakSatiri.Ad), "Oyuncak", 240);
        SutunEkle(_gorunum, nameof(OyuncakSatiri.Fiyat), "Fiyat (TL)", 110, FormatType.Numeric, "n2");
        SutunEkle(_gorunum, nameof(OyuncakSatiri.MinBoy), "En az boy", 110);
        SutunEkle(_gorunum, nameof(OyuncakSatiri.Durum), "Durum", 110);
        _gorunum.RowCellClick += (_, e) => { if (e.Clicks == 2) Duzenle(); };

        Controls.Add(_grid);
        Controls.Add(dugmeler);
        Yenile();
    }

    private Oyuncak? Secili => (_gorunum.GetFocusedRow() as OyuncakSatiri)?.Oyuncak;

    private void Yenile()
    {
        Dene(o => _grid.DataSource = new OyuncakServisi(o).Listele().Select(x => new OyuncakSatiri(
            x, x.Ad, x.Fiyat, x.MinBoyCm == 0 ? "-" : $"{x.MinBoyCm} cm", x.Durum.Metin())).ToList());
        _btnDuzenle.Enabled = _btnSil.Enabled = _gorunum.RowCount > 0;
    }

    private void Ekle() => FormuAc(null);

    private void Duzenle()
    {
        if (Secili is { } oyuncak) FormuAc(oyuncak);
    }

    private void FormuAc(Oyuncak? oyuncak)
    {
        using var form = new OyuncakDuzenleFormu(_veritabani, oyuncak);
        if (form.ShowDialog(this) == DialogResult.OK) Yenile();
    }

    private void Sil()
    {
        if (Secili is not { } oyuncak || !Onayla($"{oyuncak.Ad} silinsin mi?")) return;
        Dene(o => new OyuncakServisi(o).Sil(oyuncak.Id));
        Yenile();
    }
}
