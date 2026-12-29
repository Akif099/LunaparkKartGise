using System.Diagnostics;

namespace Lunapark.Setup;

/// <summary>Karşılama, kurulum ve bitiş adımlarını aynı pencerede gösteren sihirbaz.</summary>
public class KurulumFormu : Form
{
    private readonly Kurucu _kurucu;
    private readonly Label _baslik = new() { Name = "lblBaslik", AutoSize = true, Location = new Point(28, 24), Font = new Font("Segoe UI", 15F, FontStyle.Bold) };
    private readonly Label _aciklama = new() { Name = "lblAciklama", Location = new Point(30, 68), Size = new Size(500, 96) };
    private readonly CheckBox _secenek = new() { Name = "chkSecenek", AutoSize = true, Location = new Point(32, 172), Checked = true };
    private readonly ProgressBar _cubuk = new() { Name = "cubuk", Location = new Point(32, 172), Size = new Size(496, 24), Visible = false };
    private readonly Button _ileri = new() { Name = "btnIleri", Location = new Point(318, 232), Size = new Size(110, 34) };
    private readonly Button _vazgec = new() { Name = "btnVazgec", Location = new Point(438, 232), Size = new Size(90, 34), Text = "Vazgeç" };
    private bool _kuruluyor, _bitti;

    public KurulumFormu(Kurucu kurucu)
    {
        _kurucu = kurucu;
        Text = "Lunapark Kart ve Gişe Kurulumu";
        Font = new Font("Segoe UI", 10F);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(560, 290);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.White;
        Controls.AddRange(new Control[] { _baslik, _aciklama, _secenek, _cubuk, _ileri, _vazgec });
        AcceptButton = _ileri;

        _ileri.Click += async (_, _) => { if (_bitti) Bitir(); else await KurAsync(); };
        _vazgec.Click += (_, _) => Close();
        FormClosing += (_, e) => e.Cancel = _kuruluyor;
        Karsila();
    }

    private void Karsila()
    {
        _baslik.Text = "Kuruluma hoş geldiniz";
        _aciklama.Text = "Lunapark Kart ve Gişe Yönetim Sistemi bilgisayarınıza kurulacak.\n\nKurulacağı yer:\n" + _kurucu.Hedef;
        _secenek.Text = "Masaüstüne kısayol koy";
        _ileri.Text = "Kur";
        _secenek.Visible = _ileri.Enabled = _vazgec.Enabled = true;
        _cubuk.Visible = false;
    }

    private async Task KurAsync()
    {
        bool masaustu = _secenek.Checked;
        _kuruluyor = true;
        _baslik.Text = "Kuruluyor";
        _aciklama.Text = "Dosyalar kopyalanıyor, lütfen bekleyin.";
        _secenek.Visible = _ileri.Enabled = _vazgec.Enabled = false;
        _cubuk.Visible = true;
        var ilerleme = new Progress<int>(yuzde => _cubuk.Value = yuzde);

        try
        {
            await Task.Run(() => _kurucu.Kur(masaustu, ilerleme));
            _bitti = true;
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, "Dosyalar yazılamadı. Lunapark açıksa kapatıp tekrar deneyin.\n\n" + hata.Message,
                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception hata)
        {
            MessageBox.Show(this, "Kurulum tamamlanamadı.\n\n" + hata.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        _kuruluyor = false;

        if (!_bitti)
        {
            Karsila();
            return;
        }
        _cubuk.Visible = _vazgec.Visible = false;
        _baslik.Text = "Kurulum tamamlandı";
        _aciklama.Text = "Uygulamayı Başlat menüsünden açabilirsiniz.\nKaldırmak için: Ayarlar > Uygulamalar.";
        _secenek.Text = "Uygulamayı şimdi aç";
        _secenek.Visible = _secenek.Checked = true;
        _ileri.Location = new Point(_vazgec.Right - _ileri.Width, _ileri.Top);
        _ileri.Text = "Bitir";
        _ileri.Enabled = true;
    }

    private void Bitir()
    {
        if (_secenek.Checked) Process.Start(new ProcessStartInfo(_kurucu.UygulamaYolu) { UseShellExecute = true });
        Close();
    }
}

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        int i = Array.IndexOf(args, "--deneme");
        Application.Run(new KurulumFormu(new Kurucu(i >= 0 && i + 1 < args.Length ? Path.GetFullPath(args[i + 1]) : null)));
    }
}
