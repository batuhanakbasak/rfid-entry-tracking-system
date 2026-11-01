# database

SQL Server veritabanı kaynaklarının yeri. Sorumlu: Hüseyin.

Durum: Başlangıç şeması ([schema/001_initial_schema.sql](schema/001_initial_schema.sql)) ve geliştirme için bir test admini ([seeds/001_dev_admin.sql](seeds/001_dev_admin.sql)) vardır. Migration henüz yoktur.

Bu belge, veritabanını kendi bilgisayarında **sıfırdan** kurmak isteyen herkes için adım adım rehberdir. Herkes kendi bilgisayarında kendi SQL Server'ını çalıştırır; ortak bir sunucu yoktur. Herkesin veritabanı aynı iki scriptle kurulur, bu yüzden tablolar herkeste aynı olur.

## Özet

1. SQL Server 2022 Express ve SSMS'i kur
2. SSMS ile `.\SQLEXPRESS`'e bağlan
3. `RfidEntryTracking` veritabanını oluştur
4. `schema/001_initial_schema.sql` scriptini çalıştır (tablolar)
5. `seeds/001_dev_admin.sql` scriptini çalıştır (test admini)
6. Uygulamada `test_admin` / `TestAdmin123!` ile giriş yap

## 1. Gerekli yazılımlar

| Yazılım | Sürüm | Neden |
|---|---|---|
| Microsoft SQL Server **2022 Express** | 16.x | Veritabanı motoru, ekip standardı |
| SQL Server Management Studio (**SSMS**) | 22.x (ekipte 22.11.3) | Veritabanını görmek ve script çalıştırmak için arayüz |

Sürüm bilgisi ve doğrulanmış yerel kurulum için [../docs/development.md](../docs/development.md).

### SQL Server 2022 Express kurulumu

1. İndir: <https://www.microsoft.com/en-us/sql-server/sql-server-downloads> sayfasında **Express** sürümünü seç.
2. Kurulum türü olarak **Basic** seç, lisansı kabul et ve kur.
   - Basic kurulum motoru `SQLEXPRESS` adında bir instance olarak kurar ve Windows kimlik doğrulamasını kullanır.
   - Kurulumu yapan Windows kullanıcısı genelde otomatik olarak yönetici (sysadmin) olur. Bu yüzden ayrıca bir SQL kullanıcısı oluşturmana gerek yoktur.
3. Kurulum bitince **SQL Server (SQLEXPRESS)** servisinin çalıştığından emin ol: Windows'ta *Services* uygulamasını aç, listede bu servisin durumu *Running* olmalı.

Kurulumda *Custom* seçtiysen veya instance adını değiştirdiysen, aşağıdaki `.\SQLEXPRESS` yerine kendi instance adını kullan ve Windows kullanıcının yönetici olduğundan emin ol.

### SSMS kurulumu

1. İndir: <https://aka.ms/ssmsfullsetup>
2. Kur. Kurulum sonrası *Help → About* ile sürümü görebilirsin.

## 2. SQL Server'a bağlan

SSMS'i aç. Açılan *Connect to Server* penceresinde:

| Ayar | Değer |
|---|---|
| Server name | `.\SQLEXPRESS` |
| Authentication | Windows Authentication |
| Encryption | Mandatory |
| Trust Server Certificate | işaretli (True) |

*Trust Server Certificate* yalnızca kendi bilgisayarındaki geliştirme veritabanı içindir. Uzak veya gerçek bir sunucuda bu ayar kullanılmaz.

Bağlanınca soldaki *Object Explorer*'da sunucu adını görürsün. Sürümü doğrulamak için *New Query* aç ve çalıştır:

```sql
SELECT
    SERVERPROPERTY('ProductVersion') AS ProductVersion,
    SERVERPROPERTY('Edition') AS Edition;
```

`ProductVersion` `16.` ile başlamalı, `Edition` `Express Edition` içermelidir.

## 3. Veritabanını oluştur

Scriptler veritabanını **kendileri oluşturmaz**. Önce elle, bir kez oluşturulur. *New Query* penceresinde (veritabanı olarak `master` seçiliyken):

```sql
CREATE DATABASE RfidEntryTracking COLLATE Latin1_General_CI_AS;
```

| Konu | Değer |
|---|---|
| Veritabanı adı | `RfidEntryTracking` (adı değiştirme, scriptler bu adı bekler) |
| Collation | `Latin1_General_CI_AS` |

Object Explorer'da *Databases* düğümünü yenile (sağ tık → *Refresh*); `RfidEntryTracking` görünmeli.

## 4. Tabloları kur

1. SSMS'te *File → Open → File* ile [schema/001_initial_schema.sql](schema/001_initial_schema.sql) dosyasını aç.
2. Araç çubuğundaki veritabanı kutusundan **`RfidEntryTracking`** seçili olduğundan emin ol. (`master` seçiliyse script *Wrong database* diye durur, tablolar yanlış yerde oluşmaz.)
3. **Execute** (F5) ile çalıştır.

Hata yoksa *Messages* sekmesinde sadece `Commands completed successfully` benzeri satırlar görürsün. Kontrol için yeni bir sorgu:

```sql
SELECT name FROM sys.tables ORDER BY name;
```

Yedi tablo dönmeli: `Admins`, `Attendance`, `Cards`, `Devices`, `Offices`, `SchemaVersions`, `Staff`.

Script tekrar çalıştırılabilir; mevcut tabloları bozmaz. Tablolar ve kuralların açıklaması: [schema/README.md](schema/README.md).

## 5. Test adminini ekle

[seeds/001_dev_admin.sql](seeds/001_dev_admin.sql) dosyasını aynı şekilde aç, veritabanı olarak `RfidEntryTracking` seçili olsun, çalıştır.

Kontrol:

```sql
SELECT Username, PasswordAlgorithm FROM dbo.Admins;
```

`test_admin` ve `PBKDF2-SHA256` dönmeli.

## Kullanıcılar ve hesaplar: hangisi ne işe yarar?

Burada iki farklı "kullanıcı" kavramı var, karıştırma:

| Hesap | Nerede | Ne için |
|---|---|---|
| **SQL Server girişi** (Windows hesabın) | SQL Server | SSMS ile veritabanına bağlanmak ve script çalıştırmak. Ayrıca bir şey oluşturmana gerek yok, Windows kullanıcın zaten yöneticidir |
| **`test_admin`** | `Admins` tablosunda bir satır | **Masaüstü uygulamasının Login ekranına** girmek. SQL Server'la ilgisi yoktur |

`test_admin` yalnızca uygulamada bir özelliği denerken giriş yapmak içindir:

| | |
|---|---|
| Kullanıcı adı | `test_admin` |
| Şifre | `TestAdmin123!` |

- Şifre bilerek herkese açık, uydurma bir geliştirme şifresidir.
- Veritabanında şifre değil yalnızca **hash** saklanır (PBKDF2-SHA256, 600000 iterasyon, 16 bayt tuz, 32 bayt hash). Login kodu şifreyi aynı parametrelerle hash'leyip karşılaştırmalıdır.
- Gerçek bir ortamda bu hesap kullanılmaz ve bu seed çalıştırılmaz.
- Kendi admininin olmasını istersen `Admins`'e kendi kaydını ekleyebilirsin; ama şifre veya şifrenin hash'ini repoya koyma.

## Uygulamanın bağlantısı

Uygulamanın veritabanına bağlanması henüz yazılmadı; `App.config` içinde bağlantı dizesi yoktur ve bu ekibin açık kararıdır ([../docs/development.md](../docs/development.md)). Yerel kurulumun tipik bağlantısı şuna benzer (öneri, repoda tanımlı değil):

```text
Server=.\SQLEXPRESS;Database=RfidEntryTracking;Integrated Security=True;TrustServerCertificate=True;
```

Parola veya gerçek bağlantı bilgisi içeren bir dize repoya yazılmaz.

## Veritabanını sıfırlamak

Baştan kurmak istersen (tüm veri silinir), SSMS'te:

```sql
USE master;
ALTER DATABASE RfidEntryTracking SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
DROP DATABASE RfidEntryTracking;
```

Sonra 3. adımdan başla.

## Sorun giderme

| Belirti | Çözüm |
|---|---|
| `Wrong database. Connect to RfidEntryTracking first.` | Araç çubuğundaki veritabanı kutusundan `RfidEntryTracking` seç, tekrar çalıştır |
| SSMS bağlanamıyor (*server not found*) | *Services*'te **SQL Server (SQLEXPRESS)** çalışıyor mu bak; instance adını kontrol et |
| Sertifika hatası (*certificate chain not trusted*) | Bağlantı penceresinde *Trust Server Certificate* kutusunu işaretle |
| `Cannot open database "RfidEntryTracking"` | Veritabanı henüz oluşturulmamış, 3. adımı yap |
| `Invalid object name 'dbo.Admins'` (seed hatası) | Önce 4. adımdaki şema scriptini çalıştır |
| `INSERT failed ... QUOTED_IDENTIFIER` (sqlcmd ile) | `sqlcmd`'yi `-I` bayrağıyla çalıştır |

## Docker ile kurulum (isteğe bağlı)

Windows'ta SQL Server Express kurmak yerine Docker kullanmak isteyenler için (Hüseyin'in geliştirme yöntemi). Ekip standardı yukarıdaki yerel kurulumdur; bu yol zorunlu değildir.

```text
docker run -e 'ACCEPT_EULA=Y' -e 'MSSQL_SA_PASSWORD=<güçlü bir şifre>' -e 'MSSQL_PID=Express' \
  -p 1433:1433 --name mssql-rfid -v mssql-rfid-data:/var/opt/mssql \
  -d mcr.microsoft.com/mssql/server:2022-latest
```

- Apple Silicon (M serisi) Mac'te komuta `--platform linux/amd64` ekle ve Docker Desktop'ta Rosetta emülasyonunu aç.
- `sa` şifresi en az 8 karakter olmalı, büyük harf, küçük harf, rakam ve sembolden en az üçünü içermelidir.
- Docker'da Windows kimlik doğrulaması yoktur; SQL kimlik doğrulaması ile bağlanılır: `localhost,1433`, kullanıcı `sa`. Ardından 3.–5. adımları aynen uygula.
- Şifreyi repoya yazma.

## Doğrulama durumu

Scriptler, Docker'daki SQL Server 2022 Express (16.0.4265.3, Linux) üzerinde denenmiştir. **Windows'ta `.\SQLEXPRESS` ve SSMS ile bu rehberin adımları henüz denenmedi.** Bu rehberi izleyen biri bir adımın farklı çıktığını görürse bu belgeyi düzeltmelidir. Uygulamanın Login kodu ile `test_admin` girişi de henüz denenmedi (Login yazılmadı).

## Klasörler

| Klasör | Amaç |
|---|---|
| [schema/](schema/README.md) | Başlangıç şema scriptleri |
| [seeds/](seeds/README.md) | Yalnızca geliştirme/test için, kişisel veri içermeyen örnek veriler |
| [migrations/](migrations/README.md) | Başlangıç şemasından sonraki sıralı SQL değişiklikleri |

## İlgili belgeler

- [../docs/database.md](../docs/database.md) — önerilen veri modeli (bu repodaki şema bundan bilinçli olarak sadeleştirilmiştir)
- [../docs/development.md](../docs/development.md) — geliştirme ortamı ve sürümler
- [../docs/handoffs.md](../docs/handoffs.md) — teslim noktaları ve sözleşmeler
- [../docs/team.md](../docs/team.md) — görev dağılımı

SQL şemasındaki değişiklikler ekip koordinasyonu gerektirir ([../docs/contributing.md](../docs/contributing.md)).
