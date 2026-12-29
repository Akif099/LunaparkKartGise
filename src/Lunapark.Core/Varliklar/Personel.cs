using System.Security.Cryptography;
using Lunapark.Core.Istisnalar;

namespace Lunapark.Core.Varliklar;

public class Personel : TemelVarlik
{
    private const int TekrarSayisi = 210_000;

    private Personel() { AdSoyad = KullaniciAdi = SifreOzeti = SifreTuzu = ""; } // EF Core için

    public Personel(string adSoyad, string kullaniciAdi, string sifre, PersonelRolu rol) : this()
    {
        if (string.IsNullOrWhiteSpace(adSoyad))
            throw new GecersizIslemException("Ad soyad boş olamaz.");
        if (string.IsNullOrWhiteSpace(kullaniciAdi))
            throw new GecersizIslemException("Kullanıcı adı boş olamaz.");

        AdSoyad = adSoyad.Trim();
        KullaniciAdi = KullaniciAdiDuzenle(kullaniciAdi);
        Rol = rol;
        SifreBelirle(sifre);
    }

    public string AdSoyad { get; private set; }
    public string KullaniciAdi { get; private set; }
    public PersonelRolu Rol { get; private set; }
    public bool Aktif { get; private set; } = true;

    // Şifrenin kendisi hiçbir yerde saklanmaz, yalnızca özeti tutulur.
    public string SifreOzeti { get; private set; }
    public string SifreTuzu { get; private set; }

    public static string KullaniciAdiDuzenle(string ad) => ad.Trim().ToLowerInvariant();

    public void SifreBelirle(string sifre)
    {
        if (string.IsNullOrWhiteSpace(sifre) || sifre.Length < 6)
            throw new GecersizIslemException("Şifre en az 6 karakter olmalıdır.");

        byte[] tuz = RandomNumberGenerator.GetBytes(16);
        SifreTuzu = Convert.ToBase64String(tuz);
        SifreOzeti = Convert.ToBase64String(OzetCikar(sifre, tuz));
    }

    public bool SifreDogruMu(string sifre)
        => CryptographicOperations.FixedTimeEquals(
            OzetCikar(sifre, Convert.FromBase64String(SifreTuzu)),
            Convert.FromBase64String(SifreOzeti));

    public void YoneticiOlmali()
    {
        if (Rol != PersonelRolu.Yonetici || !Aktif)
            throw new GecersizIslemException("Bu işlem için yönetici onayı gerekir.");
    }

    public void PasifYap() => Aktif = false;
    public void AktifYap() => Aktif = true;

    private static byte[] OzetCikar(string sifre, byte[] tuz)
        => Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, TekrarSayisi, HashAlgorithmName.SHA256, 32);
}
