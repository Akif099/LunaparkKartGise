using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Lunapark.Core.Arayuzler;
using Lunapark.Core.Servisler;
using Lunapark.Core.Varliklar;
using Lunapark.Data;

namespace Lunapark.UI.Formlar;

/// <summary>Gişe görevlisinin ekranı: kart okutma, kart verme, para yükleme ve kartı geri alma.</summary>
public class GiseFormu : TemelForm
{
    private record IslemSatiri(DateTime Tarih, string KartNo, string Islem, string Yer, decimal Tutar, decimal Kalan);

    private const int SolGenislik = 500;
    private static readonly int[] HazirTutarlar = { 50, 100, 200, 500, 1000 };

    private readonly Veritabani _veritabani;
    private readonly Personel _personel;
    private int? _vardiyaId;
    private Kart? _kart;
    private List<IslemSatiri> _kartIslemleri = new();
    private List<IslemSatiri> _giseIslemleri = new();
    private string _giseAdi = "";

    private readonly LabelControl _lblGise = RenkliEtiket("lblGise", 18F, Color.White);
    private readonly TextEdit _txtKartNo = new() { Name = "txtKartNo", Width = SolGenislik };
    private readonly Panel _kartPaneli = new() { Name = "pnlKart", Size = new Size(SolGenislik, 130) };
    private readonly LabelControl _lblKart = RenkliEtiket("lblKart", 13F, Color.White);
    private readonly LabelControl _lblBakiye = RenkliEtiket("lblBakiye", 32F, Color.White);
    private readonly LabelControl _lblTutar = Etiket("lblTutar", 11F);
    private readonly SpinEdit _spnTutar = DiyalogFormu.ParaKutusu("spnTutar");
    private readonly CheckButton _chkNakit = OdemeDugmesi("chkNakit", "NAKİT");
    private readonly CheckButton _chkBanka = OdemeDugmesi("chkBanka", "BANKA KARTI");
    private readonly FlowLayoutPanel _paraPaneli = new()
    {
        AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0),
    };
    private readonly SimpleButton _btnYukle, _btnGeriAl, _btnIade, _btnKayip;
    private readonly GroupControl _grpIslemler = new() { Name = "grpIslemler", Dock = DockStyle.Fill };
    private readonly SimpleButton _btnTumKartlar;
    private readonly GridControl _grid = new() { Name = "grdIslemler", Dock = DockStyle.Fill };

    // Onaylanan arıza, tamir edilene kadar listenin üstünde yazılı kalır.
    private static readonly TimeSpan TamirHaberSuresi = TimeSpan.FromMinutes(10);
    private readonly LabelControl _lblAriza = Bildirim("lblAriza", Renkler.Turuncu);
    private readonly LabelControl _lblTamir = Bildirim("lblTamir", Renkler.Yesil);
    private List<int> _gorulecekArizalar = new();

    // Vardiya yokken, gişe kilitliyken veya yeni arıza varken bütün ekranı kaplayan perde
    private readonly Control _icerik;
    private bool _perdeAcik = true;
    private readonly TableLayoutPanel _perde = new() { Name = "pnlPerde", Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6 };
    private readonly LabelControl _lblPerde = RenkliEtiket("lblPerde", 36F, Color.White);
    private readonly LabelControl _lblPerdeAlt = RenkliEtiket("lblPerdeAlt", 15F, Color.White, FontStyle.Regular);
    private readonly SimpleButton _btnVardiyaAc, _btnGordum;

    public GiseFormu(Veritabani veritabani, Personel personel) : base(veritabani, "Lunapark - Gişe")
    {
        _veritabani = veritabani;
        _personel = personel;
        ClientSize = new Size(1240, 720);
        MinimumSize = new Size(1100, 700);

        _btnYukle = RenkliDugme("btnYukle", "PARA YÜKLE", Yukle, new Size(SolGenislik, 58), Renkler.Yesil, 16F);
        _btnGeriAl = RenkliDugme("btnGeriAl", $"Kartı Geri Al ({Kart.DepozitoTutari:N0} TL)", GeriAl, new Size(190, 44), Renkler.Turuncu, 10F);
        _btnIade = Dugme("btnIade", "Kalan Parayı İade Et", ParaIade, 170);
        _btnKayip = Dugme("btnKayip", "Kayıp Bildir", KayipDegistir, 128);
        _btnIade.Height = _btnKayip.Height = 44;
        _btnTumKartlar = Dugme("btnTumKartlar", "Kartı Bırak, Tüm Kartları Göster", KartiBirak, 240);
        _btnVardiyaAc = RenkliDugme("btnVardiyaAc", "VARDİYA AÇ", VardiyaAc, new Size(280, 64), Renkler.Turuncu, 16F);
        _btnGordum = RenkliDugme("btnGordum", "GÖRDÜM", ArizayiGordum, new Size(280, 64), Renkler.Lacivert, 16F);
        _btnGordum.AllowFocus = false; // Kart okuyucunun gönderdiği Enter, bildirimi görülmeden onaylamasın.

        _icerik = Icerik();
        PerdeyiKur();
        Controls.Add(_perde);
        Controls.Add(_icerik);

        _txtKartNo.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return; // Kart okuyucu da kodun sonunda Enter gönderir.
            e.SuppressKeyPress = true;
            if (string.IsNullOrWhiteSpace(_txtKartNo.Text)) KartiBirak();
            else KartOkut(_txtKartNo.Text);
        };
        FormClosing += KapanirkenSor;

        KartiTemizle("KARTI OKUTUN", Renkler.Gri);
        Dene(DurumuOku);
        Tekrarla(() => SessizDene(DurumuOku)); // Yönetici kilitlerse birkaç saniyede görünür.
    }

    // ---------- Vardiya ve kilit ----------

    private void DurumuOku(IVeriOturumu veri)
    {
        Vardiya? vardiya = new VardiyaServisi(veri).AcikVardiya(_personel.Id);
        _vardiyaId = vardiya?.Id;

        if (vardiya is null)
            PerdeGoster(Renkler.Lacivert, $"Hoş geldin {_personel.AdSoyad}", "Çalışmaya başlamak için vardiya aç.", _btnVardiyaAc);
        else if (vardiya.Gise.Kilitli)
            PerdeGoster(Renkler.Kirmizi, $"{vardiya.Gise.Ad.ToUpper()} KİLİTLENDİ", "Yöneticinize başvurun.");
        else if (!ArizaSor(veri, vardiya))
            PerdeyiKaldir(vardiya);

        if (vardiya is not null) GiseIslemleriniOku(veri, vardiya.Gise);
    }

    // ---------- Arıza bildirimi ----------

    /// <summary>Bu gişenin görmediği arıza varsa ekranı kaplar. Her arıza yalnızca bir kez sorulur.</summary>
    private bool ArizaSor(IVeriOturumu veri, Vardiya vardiya)
    {
        var servis = new ArizaServisi(veri);
        List<Ariza> surenler = servis.Surenler();
        BildirimYaz(_lblAriza, "ARIZALI", surenler.Select(a => $"{a.Oyuncak.Ad} ({a.Baslangic:HH:mm})"));
        BildirimYaz(_lblTamir, "TEKRAR AÇILDI", servis.TamirEdilenler(DateTime.Now - TamirHaberSuresi));

        List<Ariza> yeniler = surenler.Where(a => a.Onay(vardiya.Id) is null).ToList();
        _gorulecekArizalar = yeniler.Select(a => a.Id).ToList();
        if (yeniler.Count == 0) return false;

        PerdeGoster(Renkler.Turuncu, $"{string.Join(", ", yeniler.Select(a => a.Oyuncak.Ad.ToUpper()))} ARIZALI",
            "Bu oyuncağa binmek isteyen müşterileri bilgilendirin.", _btnGordum);
        return true;
    }

    private void ArizayiGordum()
    {
        Dene(o => new ArizaServisi(o).Goruldu(_gorulecekArizalar, _vardiyaId!.Value));
        Dene(DurumuOku);
    }

    private static void BildirimYaz(LabelControl etiket, string baslik, IEnumerable<string> oyuncaklar)
    {
        string liste = string.Join(", ", oyuncaklar);
        etiket.Text = $"{baslik}: {liste}";
        etiket.Visible = liste != "";
    }

    private void GiseIslemleriniOku(IVeriOturumu veri, Gise gise)
    {
        List<IslemSatiri> yeni = SatirYap(new GiseServisi(veri).BugunkuIslemler(gise.Id));
        if (_giseAdi == gise.Ad && _giseIslemleri.SequenceEqual(yeni)) return; // Kaydırma ve seçim bozulmasın.
        _giseAdi = gise.Ad;
        _giseIslemleri = yeni;
        if (!KartElde) ListeyiGoster();
    }

    private void PerdeGoster(Color renk, string baslik, string alt, SimpleButton? dugme = null)
    {
        _perde.BackColor = renk;
        _lblPerde.Text = baslik;
        _lblPerdeAlt.Text = alt;
        _btnVardiyaAc.Visible = dugme == _btnVardiyaAc;
        _btnGordum.Visible = dugme == _btnGordum;
        _icerik.Enabled = _icerik.Visible = false;
        _perde.Visible = _perdeAcik = true;
    }

    private void PerdeyiKaldir(Vardiya vardiya)
    {
        _lblGise.Text = $"{vardiya.Gise.Ad}  |  {vardiya.Personel.AdSoyad}";
        if (!_perdeAcik) return;
        _perde.Visible = _perdeAcik = false;
        _icerik.Enabled = _icerik.Visible = true;
        _txtKartNo.Focus();
    }

    private void VardiyaAc()
    {
        using var form = new VardiyaAcFormu(_veritabani, _personel);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        KartiTemizle("KARTI OKUTUN", Renkler.Gri);
        Dene(DurumuOku);
    }

    private void VardiyaKapat()
    {
        using var form = new TutarFormu("Vardiyayı Kapat", "Çekmecede sayılan nakit (TL)");
        if (form.ShowDialog(this) != DialogResult.OK) return;

        Vardiya? v = null;
        bool oldu = Dene(o => v = new VardiyaServisi(o).Kapat(_vardiyaId!.Value, form.Tutar));
        Dene(DurumuOku);
        if (!oldu) return;

        decimal fark = v!.KasaFarki ?? 0;
        string sonuc = fark == 0 ? "Kasa tam."
            : fark < 0 ? $"Kasa açığı: {-fark:N2} TL" : $"Kasa fazlası: {fark:N2} TL";
        XtraMessageBox.Show(this,
            $"Beklenen nakit: {v.BeklenenKasa:N2} TL\nSayılan nakit: {v.SayilanKasa:N2} TL\nBanka kartı: {v.BankaToplami:N2} TL\n\n{sonuc}",
            "Vardiya Kapandı", MessageBoxButtons.OK, fark == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
    }

    private void KapanirkenSor(object? sender, FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && _vardiyaId is not null
            && !Onayla("Vardiyanız hâlâ açık. Yine de çıkılsın mı?"))
            e.Cancel = true;
    }

    // ---------- Kart işlemleri ----------

    private OdemeTuru SeciliOdeme => _chkBanka.Checked ? OdemeTuru.BankaKarti : OdemeTuru.Nakit;

    private void KartOkut(string kartNo)
    {
        if (string.IsNullOrWhiteSpace(kartNo)) return;
        Dene(o =>
        {
            var servis = new KartServisi(o);
            Kart kart = servis.Getir(kartNo);
            KartGoster(kart, servis.Gecmis(kart));
        }, kuralHatasi: _ => KartiTemizle("KART TANINMADI", Renkler.Kirmizi));
        _txtKartNo.Focus();
        _txtKartNo.SelectAll(); // Sıradaki kart okutulunca eski numaranın yerine yazılır.
    }

    /// <summary>İşlemi yapar, sonra kartı ve gişe durumunu yeniden okur.</summary>
    private void IslemYap(Action<KartServisi> adim)
    {
        if (Dene(o => adim(new KartServisi(o)))) _spnTutar.Value = 0;
        Dene(DurumuOku);
        KartOkut(_kart!.KartNo);
    }

    private void Yukle()
    {
        string no = _kart!.KartNo;
        decimal tutar = _spnTutar.Value;
        if (_kart.Durum == KartDurumu.Bosta) IslemYap(s => s.MusteriyeVer(no, tutar, SeciliOdeme, _vardiyaId!.Value));
        else IslemYap(s => s.Yukle(no, tutar, SeciliOdeme, _vardiyaId!.Value));
    }

    private void GeriAl()
    {
        if (Onayla($"Kartı alıp müşteriye {Kart.DepozitoTutari:N0} TL nakit verin. Onaylıyor musunuz?"))
            IslemYap(s => s.GeriAl(_kart!.KartNo, _vardiyaId!.Value));
    }

    private void ParaIade()
    {
        using var form = new ParaIadeFormu(_veritabani, _kart!, _vardiyaId!.Value);
        form.ShowDialog(this);
        Dene(DurumuOku);
        KartOkut(_kart!.KartNo);
    }

    private void KayipDegistir()
    {
        bool kayip = _kart!.Durum != KartDurumu.Kayip;
        if (Onayla(kayip ? "Kart kayıp olarak işaretlensin mi?" : "Kart bulundu, yeniden açılsın mı?"))
            IslemYap(s => s.KayipDegistir(_kart!.KartNo, kayip, _vardiyaId!.Value));
    }

    /// <summary>Müşteri gidince ekranı sıradaki müşteriye hazırlar.</summary>
    private void KartiBirak()
    {
        _txtKartNo.Text = "";
        KartiTemizle("KARTI OKUTUN", Renkler.Gri);
        _txtKartNo.Focus();
    }

    /// <summary>Boştaki kart henüz kimsenin değildir, bu yüzden geçmişi gösterilmez.</summary>
    private bool KartElde => _kart is not null && _kart.Durum != KartDurumu.Bosta;

    /// <summary>Kart okutulduysa o kartın, yoksa gişedeki bütün kartların işlemlerini gösterir.</summary>
    private void ListeyiGoster()
    {
        _grpIslemler.Text = KartElde ? $"Kart {_kart!.KartNo} - bütün geçmişi" : $"{_giseAdi} - bugünkü işlemler (bütün kartlar)";
        _btnTumKartlar.Visible = KartElde;
        _grid.DataSource = KartElde ? _kartIslemleri : _giseIslemleri;
    }

    private static List<IslemSatiri> SatirYap(IEnumerable<Islem> islemler) => islemler.Select(i => new IslemSatiri(
        i.Tarih, i.Kart.KartNo, i.Tur.Metin(), i.Yer, i.IsaretliTutar, i.SonrakiBakiye)).ToList();

    private void KartiTemizle(string mesaj, Color renk)
    {
        _kart = null;
        _kartPaneli.BackColor = renk;
        _lblKart.Text = mesaj == "KARTI OKUTUN" ? "Hazır" : "Bu kart sistemde yok, işlem yapılmaz.";
        _lblBakiye.Text = mesaj;
        DugmeleriAyarla();
    }

    private void KartGoster(Kart kart, List<Islem> gecmis)
    {
        _kart = kart;
        _kartPaneli.BackColor = kart.Durum switch
        {
            KartDurumu.Musteride => Renkler.Yesil,
            KartDurumu.Kayip => Renkler.Kirmizi,
            _ => Renkler.Lacivert,
        };
        _lblKart.Text = $"Kart {kart.KartNo}  |  {kart.Durum.Metin()}";
        _lblBakiye.Text = kart.Durum == KartDurumu.Bosta ? "YENİ KART" : $"{kart.Bakiye:N2} TL";

        _kartIslemleri = SatirYap(gecmis);
        DugmeleriAyarla();
    }

    private void DugmeleriAyarla()
    {
        bool bosta = _kart?.Durum == KartDurumu.Bosta;
        bool musteride = _kart?.Durum == KartDurumu.Musteride;
        _paraPaneli.Enabled = _btnYukle.Enabled = bosta || musteride;
        _btnYukle.Text = bosta ? "KARTI VER" : "PARA YÜKLE";
        _lblTutar.Text = bosta ? $"Müşteriden alınan tutar ({Kart.DepozitoTutari:N0} TL depozito içinde)" : "Yüklenecek tutar";
        _btnGeriAl.Enabled = musteride && _kart!.Bakiye == 0;
        _btnIade.Enabled = musteride && _kart!.Bakiye > 0;
        _btnKayip.Enabled = musteride || _kart?.Durum == KartDurumu.Kayip;
        ListeyiGoster();
        _btnKayip.Text = _kart?.Durum == KartDurumu.Kayip ? "Kart Bulundu" : "Kayıp Bildir";
    }

    // ---------- Ekran düzeni ----------

    private Control Icerik()
    {
        var ust = new TableLayoutPanel
        {
            Dock = DockStyle.Top, Height = 64, ColumnCount = 2, BackColor = Renkler.Lacivert, Padding = new Padding(16, 0, 12, 0),
        };
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ust.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        SimpleButton kapat = RenkliDugme("btnVardiyaKapat", "Vardiyayı Kapat", VardiyaKapat, new Size(170, 40), Renkler.Turuncu);
        _lblGise.Anchor = AnchorStyles.Left;
        kapat.Anchor = AnchorStyles.Right;
        ust.Controls.Add(_lblGise);
        ust.Controls.Add(kapat);

        FlowLayoutPanel liste = Satir();
        liste.Dock = DockStyle.Top;
        liste.Padding = new Padding(8, 4, 8, 4);
        liste.Controls.Add(_btnTumKartlar);
        _grpIslemler.Controls.Add(_grid);
        _grpIslemler.Controls.Add(liste);
        GridView gorunum = ListeGorunumu(_grid);
        SutunEkle(gorunum, nameof(IslemSatiri.Tarih), "Saat", 80, FormatType.DateTime, "HH:mm");
        SutunEkle(gorunum, nameof(IslemSatiri.KartNo), "Kart", 70);
        SutunEkle(gorunum, nameof(IslemSatiri.Islem), "İşlem", 130);
        SutunEkle(gorunum, nameof(IslemSatiri.Yer), "Nereden", 120);
        SutunEkle(gorunum, nameof(IslemSatiri.Tutar), "Tutar (TL)", 100, FormatType.Numeric, "n2");
        SutunEkle(gorunum, nameof(IslemSatiri.Kalan), "Kalan (TL)", 100, FormatType.Numeric, "n2");

        var panel = new Panel { Dock = DockStyle.Fill };
        panel.Controls.Add(_grpIslemler);
        panel.Controls.Add(_lblTamir);
        panel.Controls.Add(_lblAriza);
        panel.Controls.Add(SolPanel());
        panel.Controls.Add(ust);
        return panel;
    }

    private Control SolPanel()
    {
        var sol = new FlowLayoutPanel
        {
            Dock = DockStyle.Left, Width = SolGenislik + 40, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, AutoScroll = true, Padding = new Padding(16, 12, 0, 0),
        };
        LabelControl baslik = Etiket("lblOkut", 11F);
        baslik.Text = "Kartı okuyucuya koyun veya numarasını yazıp Enter'a basın";
        BuyukYazi(_txtKartNo, 18F);
        BuyukYazi(_spnTutar, 18F);
        _spnTutar.Width = SolGenislik;

        _lblKart.Location = new Point(18, 14);
        _lblBakiye.Location = new Point(16, 48);
        _kartPaneli.Controls.Add(_lblKart);
        _kartPaneli.Controls.Add(_lblBakiye);
        _kartPaneli.Margin = new Padding(3, 8, 3, 10);

        FlowLayoutPanel tutarlar = Satir();
        foreach (int tutar in HazirTutarlar)
            tutarlar.Controls.Add(RenkliDugme($"btn{tutar}", $"{tutar}", () => _spnTutar.Value = tutar, new Size(94, 46), Renkler.Mor, 13F));

        FlowLayoutPanel odeme = Satir();
        _chkNakit.Checked = true;
        odeme.Controls.Add(_chkNakit);
        odeme.Controls.Add(_chkBanka);
        _paraPaneli.Controls.AddRange(new Control[] { _lblTutar, _spnTutar, tutarlar, odeme });

        FlowLayoutPanel alt = Satir();
        alt.Margin = new Padding(0, 8, 0, 0);
        alt.Controls.AddRange(new Control[] { _btnGeriAl, _btnIade, _btnKayip });

        sol.Controls.AddRange(new Control[] { baslik, _txtKartNo, _kartPaneli, _paraPaneli, _btnYukle, alt });
        return sol;
    }

    private void PerdeyiKur()
    {
        _perde.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        for (int i = 0; i < 4; i++) _perde.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _perde.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        _perde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        int satir = 1;
        foreach (Control kontrol in new Control[] { _lblPerde, _lblPerdeAlt, _btnVardiyaAc, _btnGordum })
        {
            kontrol.Anchor = AnchorStyles.None;
            kontrol.Margin = new Padding(12);
            _perde.Controls.Add(kontrol, 0, satir++);
        }
    }

    private static CheckButton OdemeDugmesi(string ad, string metin)
    {
        var dugme = new CheckButton { Name = ad, Text = metin, GroupIndex = 1, Size = new Size(244, 44) };
        dugme.Appearance.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        dugme.AppearancePressed.BackColor = Renkler.Lacivert;
        dugme.AppearancePressed.ForeColor = Color.White;
        return dugme;
    }

    private static void BuyukYazi(TextEdit kutu, float boyut)
        => kutu.Properties.Appearance.Font = new Font("Segoe UI", boyut, FontStyle.Bold);
}
