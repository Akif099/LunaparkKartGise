using System.IO.Compression;
using System.Reflection;
using System.Text;
using Microsoft.Win32;

namespace Lunapark.Setup;

/// <summary>
/// Uygulamayı yalnızca bu Windows kullanıcısı için kurar; yönetici izni gerekmez.
/// Lunapark kayıtları ayrı bir klasörde durduğu için yeniden kurulumda ve kaldırmada silinmez.
/// </summary>
public class Kurucu
{
    private const string UygulamaAdi = "Lunapark Kart ve Gişe";
    private const string Exe = "LunaparkKartGise.exe";
    private const string KayitYolu = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\";

    private readonly string _masaustu, _baslatMenusu, _kayitAdi;

    /// <param name="denemeKlasoru">Verilirse her şey bu klasörün içine kurulur, bilgisayar etkilenmez.</param>
    public Kurucu(string? denemeKlasoru = null)
    {
        _kayitAdi = denemeKlasoru is null ? "LunaparkKartGise" : "LunaparkKartGise-Deneme";
        Hedef = Path.Combine(denemeKlasoru ?? Path.Combine(Klasor(Environment.SpecialFolder.LocalApplicationData), "Programs"), "LunaparkKartGise");
        _masaustu = denemeKlasoru is null ? Klasor(Environment.SpecialFolder.DesktopDirectory) : Path.Combine(denemeKlasoru, "Masaustu");
        _baslatMenusu = denemeKlasoru is null ? Klasor(Environment.SpecialFolder.Programs) : Path.Combine(denemeKlasoru, "Baslat");
    }

    public string Hedef { get; }
    public string UygulamaYolu => Path.Combine(Hedef, Exe);

    public void Kur(bool masaustuKisayolu, IProgress<int> ilerleme)
    {
        using Stream paket = Assembly.GetExecutingAssembly().GetManifestResourceStream("paket.zip")
            ?? throw new InvalidOperationException("Kurulum paketi bulunamadı.");
        using var zip = new ZipArchive(paket);

        // Eski sürüm varsa temizlenir. Uygulama açıksa burada hata çıkar ve kullanıcıdan kapatması istenir.
        if (File.Exists(UygulamaYolu))
        {
            File.Delete(UygulamaYolu);
            Directory.Delete(Hedef, recursive: true);
        }
        Directory.CreateDirectory(Hedef);

        for (int i = 0; i < zip.Entries.Count; i++)
        {
            ZipArchiveEntry dosya = zip.Entries[i];
            if (dosya.Name.Length > 0)
            {
                string yol = Path.Combine(Hedef, dosya.FullName);
                Directory.CreateDirectory(Path.GetDirectoryName(yol)!);
                dosya.ExtractToFile(yol, overwrite: true);
            }
            ilerleme.Report((i + 1) * 100 / zip.Entries.Count);
        }

        KisayolOlustur(_baslatMenusu, UygulamaAdi, "");
        KisayolOlustur(_baslatMenusu, "Lunapark El Terminali", "--terminal");
        if (masaustuKisayolu)
        {
            KisayolOlustur(_masaustu, UygulamaAdi, "");
            KisayolOlustur(_masaustu, "Lunapark El Terminali", "--terminal");
        }
        KaldiriciyiKaydet();
    }

    private static string Klasor(Environment.SpecialFolder klasor) => Environment.GetFolderPath(klasor);

    private void KisayolOlustur(string klasor, string ad, string parametre)
    {
        Directory.CreateDirectory(klasor);
        dynamic kabuk = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        dynamic kisayol = kabuk.CreateShortcut(Path.Combine(klasor, ad + ".lnk"));
        kisayol.TargetPath = UygulamaYolu;
        kisayol.Arguments = parametre;
        kisayol.WorkingDirectory = Hedef;
        kisayol.Save();
    }

    /// <summary>Windows Ayarlar > Uygulamalar listesine ekler ve kaldırma dosyasını yazar.</summary>
    private void KaldiriciyiKaydet()
    {
        string kaldir = Path.Combine(Hedef, "Kaldir.ps1");
        string Sil(string klasor, string ad) => $"Remove-Item -LiteralPath '{Tirnak(Path.Combine(klasor, ad + ".lnk"))}' -Force -ErrorAction SilentlyContinue";
        string[] satirlar =
        {
            "$ErrorActionPreference = 'Stop'",
            "Add-Type -AssemblyName System.Windows.Forms",
            $"$klasor = '{Tirnak(Hedef)}'",
            $"$acik = Get-Process LunaparkKartGise -ErrorAction SilentlyContinue | Where-Object Path -eq (Join-Path $klasor '{Exe}')",
            "if ($acik) { [void][Windows.Forms.MessageBox]::Show('Önce açık olan Lunapark pencerelerini kapatın.'); exit 1 }",
            Sil(_masaustu, UygulamaAdi), Sil(_masaustu, "Lunapark El Terminali"),
            Sil(_baslatMenusu, UygulamaAdi), Sil(_baslatMenusu, "Lunapark El Terminali"),
            "Set-Location $env:TEMP",
            "Remove-Item -LiteralPath $klasor -Recurse -Force",
            $"Remove-Item -LiteralPath 'HKCU:\\{KayitYolu}{_kayitAdi}' -ErrorAction SilentlyContinue",
        };
        // Türkçe harfler için Windows PowerShell BOM'lu UTF-8 bekler.
        File.WriteAllLines(kaldir, satirlar, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        using RegistryKey kayit = Registry.CurrentUser.CreateSubKey(KayitYolu + _kayitAdi);
        kayit.SetValue("DisplayName", UygulamaAdi);
        kayit.SetValue("DisplayVersion", "1.0");
        kayit.SetValue("DisplayIcon", UygulamaYolu);
        kayit.SetValue("InstallLocation", Hedef);
        kayit.SetValue("NoModify", 1);
        kayit.SetValue("NoRepair", 1);
        kayit.SetValue("UninstallString",
            $"powershell.exe -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{kaldir}\"");
    }

    private static string Tirnak(string metin) => metin.Replace("'", "''");
}
