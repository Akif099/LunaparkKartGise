namespace Lunapark.Core.Arayuzler;

public record SohbetMesaji(bool KullaniciMi, string Metin);

/// <summary>Soru yanıtlayan yapay zeka servisi. Hangi firmanın olduğu iş kurallarını ilgilendirmez.</summary>
public interface IYapayZeka
{
    /// <param name="talimat">Asistanın uyacağı kurallar ve bakacağı veriler.</param>
    /// <param name="sohbet">Eskiden yeniye mesajlar; sonuncusu kullanıcının sorusudur.</param>
    Task<string> CevaplaAsync(string talimat, IReadOnlyList<SohbetMesaji> sohbet, CancellationToken iptal);
}
