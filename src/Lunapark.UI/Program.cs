using System.Globalization;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using Lunapark.Core.Servisler;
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
            // İstenirse veritabanı yolu ilk parametre olarak verilebilir.
            var veritabani = new Veritabani(args.Length > 0 ? args[0] : VarsayilanYol());
            veritabani.Hazirla();
            Calistir(veritabani);
        }
        catch (Exception hata)
        {
            XtraMessageBox.Show("Uygulama başlatılamadı.\n\n" + hata.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void Calistir(Veritabani veritabani)
    {
        bool ilkKurulum;
        using (var oturum = veritabani.OturumAc())
            ilkKurulum = new PersonelServisi(oturum).IlkKurulumGerekliMi();

        if (ilkKurulum)
        {
            using var kurulum = new IlkKurulumFormu(veritabani);
            if (kurulum.ShowDialog() != DialogResult.OK) return;
        }

        using var giris = new GirisFormu(veritabani);
        if (giris.ShowDialog() == DialogResult.OK)
            Application.Run(new GiseFormu(veritabani, giris.GirisYapan!));
    }

    private static string VarsayilanYol() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LunaparkKartGise", "lunapark.db");
}
