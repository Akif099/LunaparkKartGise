# Lunapark Kart ve Gişe Yönetim Sistemi

Lunaparklarda kullanılan ön ödemeli kart sisteminin masaüstü uygulaması. Ziyaretçi gişeden kart alır,
karta para yükler ve oyuncaklara kartını okutarak biner.

> Geliştirme sürüyor. Giriş, gişe, turnike ve oyuncak yönetimi ekranları çalışıyor; diğer ekranlar sırada.

## Hazır olanlar

- Standart, öğrenci (%20) ve VIP (%30) kart; her türün ücret hesabı farklı
- Gişe ekranı: kart açma, para yükleme, iade, kayıp bildirimi ve işlem geçmişi
- Turnike ekranı: kart okutma, türüne göre ücret düşme
- Oyuncak yönetimi (yalnızca yönetici): ekleme, listeleme, düzenleme, silme
- Vardiya açma/kapama ve kasa farkı hesabı
- İlk kurulumda yönetici hesabı oluşturma ve şifreli personel girişi

## Yapılacaklar

- Personel yönetimi ekranı
- PDF raporlar
- Yapay zeka asistanı
- Kurulum dosyası (setup)

## Teknolojiler

C# / .NET 10, Windows Forms, DevExpress WinForms 26.2, SQLite, Entity Framework Core 10, xUnit

## Yapı

| Proje | Görevi |
|---|---|
| `src/Lunapark.Core` | Sınıflar, iş kuralları, arayüzler (interface) |
| `src/Lunapark.Data` | Entity Framework Core ile veri erişimi |
| `src/Lunapark.UI` | Windows Forms + DevExpress ekranları |
| `tests/Lunapark.Tests` | Otomatik testler |

## Çalıştırma

.NET 10 SDK ve DevExpress lisans anahtarı (deneme sürümü olabilir) gerekir. Anahtar `%AppData%\DevExpress` klasörüne konur,
repoya yüklenmez. İlk açılışta uygulama yönetici hesabı oluşturmanızı ister.

```
dotnet build
dotnet test
dotnet run --project src/Lunapark.UI
```
