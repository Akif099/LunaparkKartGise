using DevExpress.XtraEditors;
using Lunapark.Core.Arayuzler;
using Lunapark.Core.Istisnalar;
using Lunapark.Core.Servisler;
using Lunapark.Data;

namespace Lunapark.UI.Formlar;

/// <summary>Yöneticinin lunapark verileri hakkında yapay zekaya soru sorduğu ekran.</summary>
public class AsistanFormu : TemelForm
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(45) };

    private static readonly (string Dugme, string Soru)[] HazirSorular =
    {
        ("Bugünü özetle", "Bugünün kısa bir özetini çıkar. Bugün işlem yoksa en son işlem olan günü özetle."),
        ("En çok kazandıran", "En çok kazandıran oyuncak hangisi, en az ilgi gören hangisi?"),
        ("Şüpheli durum var mı?", "Kasa farkı veya iade gibi dikkat etmem gereken bir durum var mı?"),
        ("Öneri ver", "Geliri artırmak için verilere dayanan iki kısa öneri ver."),
    };

    private readonly Asistan _asistan;
    private readonly AnahtarDeposu _anahtarlar;
    private readonly CancellationTokenSource _iptal = new();
    private readonly MemoEdit _sohbet = new() { Name = "txtSohbet", Dock = DockStyle.Fill };
    private readonly TextEdit _soru = new() { Name = "txtSoru", Dock = DockStyle.Fill };
    private readonly SimpleButton _btnSor;
    private readonly FlowLayoutPanel _hazirlar = Satir();

    /// <param name="yapayZeka">Boş bırakılırsa Gemini kullanılır.</param>
    public AsistanFormu(Veritabani veritabani, IYapayZeka? yapayZeka = null) : base(veritabani, "Yapay Zeka Asistanı")
    {
        _anahtarlar = new AnahtarDeposu(veritabani.Klasor);
        _asistan = new Asistan(yapayZeka ?? new GeminiYapayZeka(Http, _anahtarlar.Oku), veritabani.OturumAc);
        AnahtarGerekli = yapayZeka is null;
        ClientSize = new Size(820, 600);
        MinimumSize = new Size(760, 420);

        _hazirlar.Dock = DockStyle.Top;
        _hazirlar.Padding = new Padding(12, 12, 12, 4);
        for (int i = 0; i < HazirSorular.Length; i++)
        {
            string soru = HazirSorular[i].Soru;
            _hazirlar.Controls.Add(Dugme($"btnHazir{i}", HazirSorular[i].Dugme, () => Sor(soru), 160));
        }
        _hazirlar.Controls.Add(Dugme("btnAnahtar", "Anahtar", () => AnahtarIste(), 90));

        _sohbet.Properties.ReadOnly = true;
        _sohbet.Properties.Appearance.Font = new Font("Segoe UI", 11F);
        _sohbet.Text = "Lunaparkla ilgili bir soru yazın veya yukarıdaki hazır sorulardan birine basın." + Environment.NewLine;

        _btnSor = RenkliDugme("btnSor", "SOR", () => Sor(_soru.Text), new Size(110, 40), Renkler.Mor);
        _soru.Properties.Appearance.Font = new Font("Segoe UI", 12F);
        _soru.Properties.NullValuePrompt = "Örnek: Dün Atlıkarınca'ya kaç kişi bindi?";
        _soru.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            Sor(_soru.Text);
        };
        var alt = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 64, ColumnCount = 2, Padding = new Padding(12, 8, 12, 8) };
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        alt.Controls.Add(_soru);
        alt.Controls.Add(_btnSor);

        var orta = new Panel { Dock = DockStyle.Fill, Padding = new Padding(15, 4, 15, 4) };
        orta.Controls.Add(_sohbet);
        Controls.Add(orta);
        Controls.Add(_hazirlar);
        Controls.Add(alt);
        Shown += (_, _) => _soru.Focus();
        FormClosed += (_, _) => _iptal.Cancel();
    }

    private bool AnahtarGerekli { get; }

    private bool AnahtarIste()
    {
        using var form = new AnahtarFormu(_anahtarlar);
        return form.ShowDialog(this) == DialogResult.OK;
    }

    private async void Sor(string soru)
    {
        if (string.IsNullOrWhiteSpace(soru) || !_btnSor.Enabled) return;
        if (AnahtarGerekli && _anahtarlar.Oku() is null && !AnahtarIste()) return;

        Bekliyor(true);
        Yaz("Siz", soru);
        try
        {
            string cevap = await _asistan.SorAsync(soru, _iptal.Token);
            if (IsDisposed) return;
            Yaz("Asistan", cevap);
            _soru.Text = "";
        }
        catch (OperationCanceledException) { return; } // Pencere kapatıldı.
        catch (LunaparkException hata) { Yaz("Hata", hata.Message); }
        catch (Exception hata) { Yaz("Hata", "Beklenmeyen bir sorun oluştu: " + hata.Message); }
        Bekliyor(false);
        _soru.Focus();
    }

    private void Bekliyor(bool bekliyor)
    {
        _btnSor.Enabled = _hazirlar.Enabled = _soru.Enabled = !bekliyor;
        _btnSor.Text = bekliyor ? "Bekleyin" : "SOR";
    }

    private void Yaz(string kim, string metin)
    {
        if (IsDisposed) return;
        _sohbet.Text += $"{Environment.NewLine}{kim}: {metin.Replace("**", "").ReplaceLineEndings()}{Environment.NewLine}";
        _sohbet.SelectionStart = _sohbet.Text.Length;
        _sohbet.ScrollToCaret();
    }
}

/// <summary>Gemini anahtarını bir kez alır; anahtar ekranda gizli görünür.</summary>
public class AnahtarFormu : DiyalogFormu
{
    private readonly AnahtarDeposu _anahtarlar;
    private readonly TextEdit _anahtar;

    public AnahtarFormu(AnahtarDeposu anahtarlar) : base(null, "Gemini Anahtarı", "Kaydet")
    {
        StartPosition = FormStartPosition.CenterParent;
        _anahtarlar = anahtarlar;
        _anahtar = AlanEkle("Google AI Studio anahtarı", SifreKutusu("txtAnahtar"));
    }

    protected override bool Tamamla()
    {
        string anahtar = _anahtar.Text.Trim();
        if (anahtar.Length == 0)
        {
            Uyar("Anahtarı yapıştırın.");
            return false;
        }
        try
        {
            _anahtarlar.Yaz(anahtar);
            return true;
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            Uyar("Anahtar kaydedilemedi: " + hata.Message);
            return false;
        }
    }
}
