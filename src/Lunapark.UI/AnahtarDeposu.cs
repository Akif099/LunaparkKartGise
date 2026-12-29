using System.Security.Cryptography;
using System.Text;

namespace Lunapark.UI;

/// <summary>
/// Gemini anahtarını bu Windows kullanıcısına özel şifreleyip veri klasöründe saklar.
/// Anahtar kodda ve GitHub'da bulunmaz.
/// </summary>
public class AnahtarDeposu
{
    private readonly string _dosya;

    public AnahtarDeposu(string klasor) => _dosya = Path.Combine(klasor, "gemini-anahtar.bin");

    public string? Oku()
    {
        try
        {
            return File.Exists(_dosya)
                ? Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(_dosya), null, DataProtectionScope.CurrentUser))
                : null;
        }
        catch (CryptographicException) // Dosya bozuk veya başka bir kullanıcıya ait: anahtar yeniden istenir.
        {
            return null;
        }
    }

    public void Yaz(string anahtar) => File.WriteAllBytes(_dosya,
        ProtectedData.Protect(Encoding.UTF8.GetBytes(anahtar), null, DataProtectionScope.CurrentUser));
}
