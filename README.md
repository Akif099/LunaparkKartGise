# Lunapark Kart ve Gişe Yönetim Sistemi

Lunaparklarda kullanılan ön ödemeli kart sisteminin masaüstü uygulaması. Gişede karta para yüklenir,
oyuncağın başındaki el terminalinde karttan para düşer, yönetici hepsini canlı izler.

## Ekranlar

- **Gişe:** Kart okutma, 20 TL depozitoyla kart verme, nakit veya banka kartıyla para yükleme, bakiyesi biten
  kartı geri alma, vardiya ve kasa sayımı. Tanınmayan karta işlem yapılmaz. Kartta kalan para yalnızca
  yönetici onayı ve nedeniyle iade edilir.
- **El terminali:** Oyuncak bir kez seçilir, okutulan her karttan o oyuncağın fiyatı düşer.
- **Yönetici:** Bütün yükleme ve harcamalar canlı görünür. Şüpheli gişe veya oyuncak uzaktan kilitlenir.
  Oyuncak, kart ve personel yönetimi ile PDF raporlar buradadır. Geçmiş bir
  günün bütün işlemleri tek tek görülebilir.
- **Arıza bildirimi:** Yönetici bozulan oyuncağın yanındaki "Arıza Bildir"e basınca bütün gişelerin ekranı uyarıyla
  kaplanır. Görevli "Gördüm" demeden o gişede kart verilemez ve para yüklenemez. Her arıza bir kez sorulur, sonra tamir
  edilene kadar ekranın yanında yazılı kalır. Yönetici hangi gişenin gördüğünü izler.
- **Yapay zeka asistanı:** Yönetici "Dün en çok hangi oyuncak kazandırdı?" gibi sorular sorar, Google Gemini
  lunaparkın verileriyle cevap verir. Yalnızca toplamlar gönderilir; personel adı ve kart numarası gönderilmez.

## Teknolojiler

C# / .NET 10, Windows Forms, DevExpress WinForms 26.2, SQLite, Entity Framework Core 10, Google Gemini API, xUnit

## Yapı

| Proje | Görevi |
|---|---|
| `src/Lunapark.Core` | Sınıflar, iş kuralları, raporlar, arayüzler (interface) |
| `src/Lunapark.Data` | Entity Framework Core ile veri erişimi, Gemini bağlantısı |
| `src/Lunapark.UI` | Windows Forms + DevExpress ekranları |
| `tests/Lunapark.Tests` | Otomatik testler |
| `setup/Lunapark.Setup` | Kurulum programı |

## Yapay zeka anahtarı

Asistan için Google AI Studio'dan alınan ücretsiz Gemini anahtarı gerekir. Anahtar uygulama içinden girilir,
Windows kullanıcısına özel şifrelenip bilgisayarda saklanır, repoya yüklenmez. Anahtar yoksa diğer bölümler çalışır.

## Çalıştırma

.NET 10 SDK ve DevExpress lisans anahtarı (deneme sürümü olabilir) gerekir. Anahtar `%AppData%\DevExpress`
klasörüne konur, repoya yüklenmez. İlk açılışta uygulama yönetici hesabı oluşturmanızı ister.

```
dotnet build
dotnet test
dotnet run --project src/Lunapark.UI
```

`DemoBaslat.cmd` açık Lunapark pencerelerini kapatır, sonra iki giriş penceresini ve el terminalini birlikte açar.

Testler: `dotnet test tests/Lunapark.Tests`

## Kurulum dosyası

`SetupOlustur.cmd` tek dosyalık kurulum programını `cikti` klasörüne üretir. Kurulacak bilgisayarda .NET gerekmez.
DevExpress deneme sürümü yeniden dağıtıma izin vermediği için üretilen dosya bu repoya konmaz.
