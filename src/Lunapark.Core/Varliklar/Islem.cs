namespace Lunapark.Core.Varliklar;

/// <summary>Bir karttaki tek bir hareket. Oluştuktan sonra değiştirilemez.</summary>
public class Islem : TemelVarlik
{
    private Islem() { Kart = null!; } // EF Core için

    internal Islem(Kart kart, IslemTuru tur, decimal tutar, decimal kasaEtkisi)
    {
        Kart = kart;
        KullanimNo = kart.KullanimNo;
        SonrakiBakiye = kart.Bakiye;
        Tur = tur;
        Tutar = tutar;
        KasaEtkisi = kasaEtkisi;
        Tarih = DateTime.Now;
    }

    public IslemTuru Tur { get; private set; }
    public decimal Tutar { get; private set; }
    public decimal SonrakiBakiye { get; private set; }
    public DateTime Tarih { get; private set; }

    /// <summary>Gişe çekmecesine giren (+) veya çıkan (-) nakit.</summary>
    public decimal KasaEtkisi { get; private set; }

    public int KartId { get; private set; }
    public Kart Kart { get; private set; }
    public int KullanimNo { get; private set; }

    /// <summary>Gişe işlemlerinde doludur.</summary>
    public int? VardiyaId { get; private set; }
    public Vardiya? Vardiya { get; internal init; }
    public OdemeTuru? OdemeTuru { get; internal init; }

    /// <summary>El terminalindeki harcamalarda doludur.</summary>
    public int? OyuncakId { get; private set; }
    public Oyuncak? Oyuncak { get; internal init; }

    /// <summary>Kalan para iadesini onaylayan yönetici ve nedeni.</summary>
    public int? OnaylayanId { get; private set; }
    public Personel? Onaylayan { get; internal init; }
    public string? Aciklama { get; internal init; }

    /// <summary>İşlemin yapıldığı gişe veya oyuncak.</summary>
    public string Yer => Vardiya?.Gise.Ad ?? Oyuncak?.Ad ?? "";

    /// <summary>İşlemi yapan gişe görevlisi; oyuncakta terminal yapar.</summary>
    public string Kisi => Vardiya?.Personel.AdSoyad ?? "El terminali";

    public string IslemMetni => OdemeTuru is { } odeme ? $"{Tur.Metin()} ({odeme.Metin().ToLower()})" : Tur.Metin();

    /// <summary>Müşteriden alınan para artı, harcanan veya geri verilen eksi.</summary>
    public decimal IsaretliTutar => Tur is IslemTuru.Depozito or IslemTuru.Yukleme ? Tutar : -Tutar;
}
