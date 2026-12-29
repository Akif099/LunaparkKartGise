# Lunapark Kart ve Gişe Yönetim Sistemi

Lunaparklarda kullanılan ön ödemeli kart sisteminin masaüstü uygulaması. Gişede karta para yüklenir,
oyuncağın başındaki el terminalinde karttan para düşer, yönetici hepsini canlı izler.

> Geliştirme sürüyor. Yapay zeka asistanı ve kurulum dosyası dışındaki bölümler çalışıyor.

## Ekranlar

- **Gişe:** Kart okutma, 20 TL depozitoyla kart verme, nakit veya banka kartıyla para yükleme, bakiyesi biten
  kartı geri alma, vardiya ve kasa sayımı. Tanınmayan karta işlem yapılmaz. Kartta kalan para yalnızca
  yönetici onayı ve nedeniyle iade edilir.
- **El terminali:** Oyuncak bir kez seçilir, okutulan her karttan o oyuncağın fiyatı düşer.
- **Yönetici:** Bütün yükleme ve harcamalar canlı görünür. Şüpheli gişe veya oyuncak uzaktan kilitlenir.
  Oyuncak, kart ve personel yönetimi ile PDF raporlar buradadır.

## Yapılacaklar

- Yapay zeka asistanı
- Kurulum dosyası (setup)

## Teknolojiler

C# / .NET 10, Windows Forms, DevExpress WinForms 26.2, SQLite, Entity Framework Core 10, xUnit

## Yapı

| Proje | Görevi |
|---|---|
| `src/Lunapark.Core` | Sınıflar, iş kuralları, raporlar, arayüzler (interface) |
| `src/Lunapark.Data` | Entity Framework Core ile veri erişimi |
| `src/Lunapark.UI` | Windows Forms + DevExpress ekranları |
| `tests/Lunapark.Tests` | Otomatik testler |

## Çalıştırma

.NET 10 SDK ve DevExpress lisans anahtarı (deneme sürümü olabilir) gerekir. Anahtar `%AppData%\DevExpress`
klasörüne konur, repoya yüklenmez. İlk açılışta uygulama yönetici hesabı oluşturmanızı ister.

```
dotnet build
dotnet test
dotnet run --project src/Lunapark.UI
```

`DemoBaslat.cmd` iki giriş penceresini ve el terminalini birlikte açar.
