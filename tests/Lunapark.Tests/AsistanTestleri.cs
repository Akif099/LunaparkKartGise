using System.Net;
using System.Text.Json;
using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;
using Lunapark.Data;

namespace Lunapark.Tests;

public class AsistanTestleri : IDisposable
{
    private readonly TestVeritabani _t = new();
    public void Dispose() => _t.Dispose();

    /// <summary>İnternete çıkmadan, kendisine geleni kaydeden sahte yapay zeka.</summary>
    private class SahteYapayZeka : IYapayZeka
    {
        public string Talimat = "";
        public List<SohbetMesaji> Sohbet = new();
        public bool HataVer;

        public Task<string> CevaplaAsync(string talimat, IReadOnlyList<SohbetMesaji> sohbet, CancellationToken iptal)
        {
            if (HataVer) throw new YapayZekaException("yoğun");
            Talimat = talimat;
            Sohbet = sohbet.ToList();
            return Task.FromResult("cevap");
        }
    }

    /// <summary>Google yerine sırayla hazır yanıtlar döndürür.</summary>
    private class SahteGoogle(params (HttpStatusCode Kod, string Govde)[] yanitlar) : HttpMessageHandler
    {
        public List<(HttpRequestMessage Istek, string Govde)> Istekler { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
        {
            Istekler.Add((istek, await istek.Content!.ReadAsStringAsync(iptal)));
            (HttpStatusCode kod, string govde) = yanitlar[Istekler.Count - 1];
            return new HttpResponseMessage(kod) { Content = new StringContent(govde) };
        }
    }

    private const string Basarili = """
        {"candidates":[{"content":{"parts":[{"text":"düşünce","thought":true},{"text":"Merhaba"}]},"finishReason":"STOP"}]}
        """;

    private static Task<string> Sor(HttpMessageHandler google) => new GeminiYapayZeka(new HttpClient(google), () => "test-anahtari")
        .CevaplaAsync("kural", new[] { new SohbetMesaji(true, "soru") }, default);

    [Fact]
    public void Ozette_toplamlar_vardir_kisisel_bilgi_yoktur()
    {
        string no = _t.KartVer(300m, no: "987654");
        _t.Yap(o => new KartServisi(o).OyuncagaBin(no, _t.OyuncakId));
        _t.Yap(o => new KartServisi(o).KalanParayiIadeEt(no, "Gizli neden", "mudur", TestVeritabani.Sifre, _t.VardiyaId));

        _t.Yap(o => new OyuncakServisi(o).Ekle("Boş Oyuncak", 50m, 0));

        string ozet = _t.Calistir(Asistan.VeriOzeti);
        Assert.Contains("Boş Oyuncak: 0 biniş", ozet);
        Assert.Contains("Dönme Dolap: 1 biniş", ozet);
        Assert.Contains("Gişe 1: 1 yükleme", ozet);
        foreach (string gizli in new[] { "Test Görevlisi", "Test Yönetici", "987654", "Gizli neden" })
            Assert.DoesNotContain(gizli, ozet);
    }

    [Fact]
    public async Task Asistan_onceki_sorulari_hatirlar_cevaplanmayani_hatirlamaz()
    {
        var sahte = new SahteYapayZeka();
        var asistan = new Asistan(sahte, _t.Veri.OturumAc);
        await asistan.SorAsync("birinci");

        sahte.HataVer = true;
        await Assert.ThrowsAsync<YapayZekaException>(() => asistan.SorAsync("kaybolan"));
        sahte.HataVer = false;
        await asistan.SorAsync("ikinci");

        Assert.Equal(new[] { "birinci", "cevap", "ikinci" }, sahte.Sohbet.Select(m => m.Metin));
        Assert.Contains("GÜNLÜK TOPLAMLAR", sahte.Talimat);
        await Assert.ThrowsAsync<GecersizIslemException>(() => asistan.SorAsync(" "));
    }

    [Fact]
    public async Task Gemini_istegi_dogru_kurulur_ve_anahtar_adreste_gorunmez()
    {
        var google = new SahteGoogle((HttpStatusCode.OK, Basarili));
        Assert.Equal("Merhaba", await Sor(google));

        (HttpRequestMessage istek, string govde) = google.Istekler.Single();
        Assert.DoesNotContain("test-anahtari", istek.RequestUri!.ToString());
        Assert.Equal("test-anahtari", istek.Headers.GetValues("x-goog-api-key").Single());
        JsonElement json = JsonDocument.Parse(govde).RootElement;
        Assert.Equal("kural", json.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString());
        Assert.Equal("user", json.GetProperty("contents")[0].GetProperty("role").GetString());
    }

    [Fact]
    public async Task Yogunlukta_diger_model_denenir()
    {
        var google = new SahteGoogle((HttpStatusCode.ServiceUnavailable, "{}"), (HttpStatusCode.OK, Basarili));
        Assert.Equal("Merhaba", await Sor(google));
        Assert.NotEqual(google.Istekler[0].Istek.RequestUri, google.Istekler[1].Istek.RequestUri);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "{}", "anahtarı kabul edilmedi")]
    [InlineData(HttpStatusCode.BadRequest, "API key not valid", "anahtarı kabul edilmedi")]
    [InlineData(HttpStatusCode.OK, """{"promptFeedback":{"blockReason":"SAFETY"}}""", "cevap vermedi")]
    public async Task Hatalar_anlasilir_mesaja_cevrilir(HttpStatusCode kod, string govde, string beklenen)
    {
        var hata = await Assert.ThrowsAsync<YapayZekaException>(() => Sor(new SahteGoogle((kod, govde))));
        Assert.Contains(beklenen, hata.Message);
    }
}
