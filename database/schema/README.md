# database/schema

Başlangıç şema scriptlerinin yeri.

| Dosya | İçerik |
|---|---|
| [001_initial_schema.sql](001_initial_schema.sql) | Tüm başlangıç tabloları, kısıtlar ve indeksler |

Veritabanı adı: `RfidEntryTracking`. Script, veritabanının **zaten var olduğunu** varsayar ve yanlış veritabanında (ör. `master`) çalıştırılırsa durur.

## Tablolar

| Tablo | Amaç |
|---|---|
| `Offices` | Ofisler |
| `Staff` | Takip edilen kişiler (yalnızca kart okutur). Her kişi tek bir ofise bağlıdır |
| `Cards` | Kartlar. Bir kişinin birden çok kartı olabilir; `Uid` benzersizdir |
| `Devices` | Okuyucular. `ChipId` ESP8266'nın kendi kimliğidir; her okuyucu bir ofise bağlıdır |
| `Attendance` | Giriş/çıkış kayıtları. `LeftAtUtc IS NULL` = kişi şu an içeride |
| `Admins` | Uygulamaya şifreyle giren yöneticiler. `Staff` ile bağlantılı değildir |
| `SchemaVersions` | Veritabanına hangi scriptlerin uygulandığı |

## Veritabanında zorunlu tutulan kurallar

- `Status` yalnızca `active` veya `inactive`.
- Kart `Uid` değeri benzersiz; büyük harf hex, 8 / 14 / 20 karakter.
- Bir kişinin aynı anda en fazla **bir** açık oturumu olabilir (`LeftAtUtc IS NULL`).
- `LeftAtUtc`, `EnteredAtUtc`'den önce olamaz.
- Tüm zamanlar UTC (`DATETIME2(3)`).
- Kayıtlar silinmez; `Status = 'inactive'` yapılır.

## Uygulama katmanında uygulanacak kurallar (veritabanı zorlamaz)

Bunlar şemada ifade edilemez, servis katmanı yazılırken ele alınmalıdır:

- **Başka ofisin okuyucusu reddedilir:** `Devices.OfficeId` ile `Staff.OfficeId` farklıysa kayıt oluşturulmaz.
- **`Attendance.OfficeId`** giriş anında kişinin o anki ofisinden kopyalanır. Kişi sonradan başka ofise geçse bile eski kayıtlar değişmez.
- **Giriş/çıkış yönü:** açık oturum varsa çıkış, yoksa giriş olarak kaydedilir. Hangi okuyucudan yapıldığı önemli değildir. (Şema, operatörün yön seçtiği akışı kaydetmez; bu bir ekip kararıdır.)
- **Admin şifresi:** `Admins` tablosunda şifre değil hash ve salt saklanır. Hash'i uygulama üretir. İlk admin hesabı repoya varsayılan şifreyle konmaz.

## Kurulum

1. Boş veritabanını oluştur (bir kez, `master` üzerinden):

   ```sql
   CREATE DATABASE RfidEntryTracking COLLATE Latin1_General_CI_AS;
   ```

2. `001_initial_schema.sql` dosyasını `RfidEntryTracking` veritabanına karşı çalıştır.
   - **SSMS:** dosyayı aç, araç çubuğunda veritabanı olarak `RfidEntryTracking` seçili olsun, çalıştır.
   - **sqlcmd:** `sqlcmd -S .\SQLEXPRESS -d RfidEntryTracking -I -b -i 001_initial_schema.sql`
     (`-I` filtered index için gereklidir, `-b` hatada durdurur.)

3. Kontrol: `SELECT name FROM sys.tables ORDER BY name;` yedi tablo döndürmelidir.

Script tekrar çalıştırılabilir; mevcut nesneleri yeniden oluşturmaz.

## Neler denendi

Script, Docker'da çalışan SQL Server 2022 Express (16.0.4265.3, Linux) üzerinde denenmiştir: kurulum, ikinci kez çalıştırma, kart UID biçimi, tekrarlanan UID, geçersiz `Status`, olmayan ofise bağlı kayıt, ikinci açık oturum ve çıkış zamanının girişten önce olması.

**Denenmedi:** Windows üzerindeki SQL Server Express (`.\SQLEXPRESS`, 16.0.1000.6), SSMS ile çalıştırma ve yanlış veritabanı koruması. Bu ortamlarda çalıştıran kişi sonucu bildirmelidir.

## İlgili belgeler

- [../../docs/database.md](../../docs/database.md) — önerilen (daha geniş) veri modeli
