using System.Globalization;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;
using Lunapark.Data;
using Lunapark.UI.Formlar;

namespace Lunapark.UI;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var turkce = CultureInfo.GetCultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = turkce;
        CultureInfo.CurrentCulture = turkce;

        ApplicationConfiguration.Initialize();
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);

        try
        {
            // Parametreler: [veritabanı yolu] [--terminal]
            string? yol = args.FirstOrDefault(a => !a.StartsWith("--"));
            var veritabani = new Veritabani(yol ?? VarsayilanYol());
            veritabani.Hazirla();
            Calistir(veritabani, args.Contains("--terminal"));
        }
        catch (Exception hata)
        {
            XtraMessageBox.Show("Uygulama başlatılamadı.\n\n" + hata.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void Calistir(Veritabani veritabani, bool terminal)
    {
        bool ilkKurulum;
        using (var oturum = veritabani.OturumAc())
            ilkKurulum = new PersonelServisi(oturum).IlkKurulumGerekliMi();

        if (ilkKurulum)
        {
            using var kurulum = new IlkKurulumFormu(veritabani);
            if (kurulum.ShowDialog() != DialogResult.OK) return;
        }

        if (terminal)
        {
            Application.Run(new TerminalFormu(veritabani));
            return;
        }

        using var giris = new GirisFormu(veritabani);
        if (giris.ShowDialog() == DialogResult.OK)
            Application.Run(AnaEkran(veritabani, giris));
    }

    /// <summary>Kim girdiyse ona ait ana ekranı seçer.</summary>
    private static TemelForm AnaEkran(Veritabani veritabani, GirisFormu giris)
    {
        if (giris.TerminalIstendi) return new TerminalFormu(veritabani);
        return giris.GirisYapan!.Rol == PersonelRolu.Yonetici
            ? new YoneticiFormu(veritabani, giris.GirisYapan)
            : new GiseFormu(veritabani, giris.GirisYapan);
    }

    private static string VarsayilanYol() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LunaparkKartGise", "lunapark-gise.db");
}
