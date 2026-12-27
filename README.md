# Lunapark Kart ve Gişe Yönetim Sistemi

Lunaparklarda kullanılan ön ödemeli kart sisteminin masaüstü uygulaması. Ziyaretçi gişeden kart alır,
karta para yükler ve oyuncaklara kartını okutarak biner.

> Geliştirme sürüyor. Şu an iş kuralları ve veritabanı katmanı hazır; arayüz henüz eklenmedi.

## Hazır olanlar

- Standart, öğrenci (%20) ve VIP (%30) kart; her türün ücret hesabı farklı
- Para yükleme, turnikeden geçiş, iade ve kayıp kart bildirimi
- Vardiya açma/kapama ve kasa farkı hesabı
- Şifreli personel girişi

## Yapılacaklar

- DevExpress arayüzü
- PDF raporlar
- Yapay zeka asistanı
- Kurulum dosyası (setup)

## Teknolojiler

C# / .NET 10, SQLite, Entity Framework Core 10, xUnit

## Yapı

| Proje | Görevi |
|---|---|
| `src/Lunapark.Core` | Sınıflar, iş kuralları, arayüzler (interface) |
| `src/Lunapark.Data` | Entity Framework Core ile veri erişimi |
| `tests/Lunapark.Tests` | Otomatik testler |

## Çalıştırma

.NET 10 SDK gerekir.

```
dotnet build
dotnet test
```
