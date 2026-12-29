using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraPrinting;

namespace Lunapark.UI;

/// <summary>Ekrandaki tabloyu başlık ve sayfa numarasıyla A4 PDF dosyasına yazar.</summary>
public static class PdfYazici
{
    public static void Kaydet(GridControl grid, string raporAdi, string altBaslik, string dosyaYolu)
    {
        using var sistem = new PrintingSystem();
        using var baglanti = new PrintableComponentLink(sistem)
        {
            Component = grid,
            PaperKind = DXPaperKind.A4,
            Landscape = ((GridView)grid.MainView).VisibleColumns.Count > 6, // Geniş tablo yatay sayfaya sığar.
            Margins = new DXMargins(50, 50, 125, 60), // Üstte DevExpress deneme bildirimine yer kalır.
        };

        baglanti.CreateReportHeaderArea += (_, e) =>
        {
            float genislik = e.Graph.ClientPageSize.Width;
            Yaz(e.Graph, "Lunapark Kart ve Gişe Yönetim Sistemi", 10F, FontStyle.Regular, 0, 22, genislik);
            Yaz(e.Graph, raporAdi, 18F, FontStyle.Bold, 22, 36, genislik);
            Yaz(e.Graph, altBaslik, 10F, FontStyle.Regular, 58, 34, genislik);
        };
        baglanti.PageHeaderFooter = new PageHeaderFooter(null,
            new PageFooterArea(new[] { "", "Sayfa [Page #]", "" }, new Font("Segoe UI", 9F), BrickAlignment.Center));

        baglanti.CreateDocument();
        sistem.ExportToPdf(dosyaYolu);
    }

    private static void Yaz(BrickGraphics cizim, string metin, float boyut, FontStyle stil, float y, float yukseklik, float genislik)
    {
        cizim.Font = new Font("Segoe UI", boyut, stil);
        cizim.DrawString(metin, Color.Black, new RectangleF(0, y, genislik, yukseklik), BorderSide.None);
    }
}
