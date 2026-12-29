using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;

namespace Lunapark.Data;

/// <summary>Google Gemini'ye HttpClient ile soru gönderir. Anahtar kodda durmaz, dışarıdan verilir.</summary>
public class GeminiYapayZeka : IYapayZeka
{
    // İlk model yoğunsa veya kotası dolduysa sıradaki denenir.
    private static readonly string[] Modeller = { "gemini-3.8-flash", "gemini-3.5-flash-lite" };

    private readonly HttpClient _http;
    private readonly Func<string?> _anahtar;

    public GeminiYapayZeka(HttpClient http, Func<string?> anahtar)
    {
        _http = http;
        _anahtar = anahtar;
    }

    public async Task<string> CevaplaAsync(string talimat, IReadOnlyList<SohbetMesaji> sohbet, CancellationToken iptal)
    {
        string anahtar = _anahtar() ?? throw new YapayZekaException("Önce Gemini anahtarını girin.");
        var govde = new
        {
            systemInstruction = new { parts = new[] { new { text = talimat } } },
            contents = sohbet.Select(m => new
            {
                role = m.KullaniciMi ? "user" : "model",
                parts = new[] { new { text = m.Metin } },
            }),
            generationConfig = new { maxOutputTokens = 4096, thinkingConfig = new { thinkingLevel = "LOW" } },
        };

        try
        {
            for (int i = 0; ; i++)
            {
                using var istek = new HttpRequestMessage(HttpMethod.Post,
                    $"https://generativelanguage.googleapis.com/v1beta/models/{Modeller[i]}:generateContent");
                istek.Headers.Add("x-goog-api-key", anahtar); // Adrese yazılmaz ki kayıtlarda görünmesin.
                istek.Content = JsonContent.Create(govde);
                using HttpResponseMessage yanit = await _http.SendAsync(istek, iptal);

                if (yanit.IsSuccessStatusCode)
                    return CevabiOku(await yanit.Content.ReadFromJsonAsync<JsonElement>(iptal));

                bool sonModel = i == Modeller.Length - 1;
                bool gecici = yanit.StatusCode == HttpStatusCode.TooManyRequests || (int)yanit.StatusCode >= 500;
                if (sonModel || !gecici) throw Hata(yanit.StatusCode, await yanit.Content.ReadAsStringAsync(iptal));
            }
        }
        catch (Exception hata) when (hata is HttpRequestException or JsonException)
        {
            throw new YapayZekaException("Yapay zekaya bağlanılamadı. İnternet bağlantınızı kontrol edin.");
        }
        catch (OperationCanceledException) when (!iptal.IsCancellationRequested)
        {
            throw new YapayZekaException("Yapay zeka zamanında cevap vermedi. Tekrar deneyin.");
        }
    }

    private static string CevabiOku(JsonElement yanit)
    {
        if (yanit.TryGetProperty("candidates", out JsonElement adaylar) && adaylar.GetArrayLength() > 0
            && adaylar[0].TryGetProperty("content", out JsonElement icerik)
            && icerik.TryGetProperty("parts", out JsonElement parcalar))
        {
            string metin = string.Concat(parcalar.EnumerateArray()
                .Where(p => !(p.TryGetProperty("thought", out JsonElement dusunce) && dusunce.ValueKind == JsonValueKind.True))
                .Select(p => p.TryGetProperty("text", out JsonElement t) ? t.GetString() : ""));
            if (!string.IsNullOrWhiteSpace(metin)) return metin.Trim();
        }
        throw new YapayZekaException("Yapay zeka bu soruya cevap vermedi. Soruyu değiştirip tekrar deneyin.");
    }

    private static YapayZekaException Hata(HttpStatusCode kod, string govde) => new((int)kod switch
    {
        401 or 403 => "Gemini anahtarı kabul edilmedi. Anahtarı kontrol edin.",
        400 when govde.Contains("API key", StringComparison.OrdinalIgnoreCase) => "Gemini anahtarı kabul edilmedi. Anahtarı kontrol edin.",
        429 => "Ücretsiz kullanım sınırı doldu. Biraz bekleyip tekrar deneyin.",
        >= 500 => "Yapay zeka şu an yoğun. Biraz sonra tekrar deneyin.",
        _ => $"Yapay zeka soruyu yanıtlayamadı (hata {(int)kod}).",
    });
}
