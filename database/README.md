# database

SQL Server veritabanı kaynaklarının yeri. Sorumlu: Hüseyin.

Durum: Başlangıç şeması ([schema/001_initial_schema.sql](schema/001_initial_schema.sql)), migration'lar 002–004 ([migrations/](migrations/README.md)), geliştirme test admini ve demo veri ([seeds/](seeds/README.md)) ile kurulumu otomatikleştiren [setup_database.ps1](setup_database.ps1) bulunur. Güncel şema sürümü **4**; uygulama açılışta bunu kontrol eder.

Bu belge, veritabanını kendi bilgisayarında **sıfırdan** kurmak isteyen herkes için adım adım rehberdir. Herkes kendi bilgisayarında kendi SQL Server'ını çalıştırır; ortak bir sunucu yoktur. Herkesin veritabanı aynı scriptlerle kurulur, bu yüzden tablolar herkeste aynı olur.

## Özet (önerilen yol)

1. SQL Server 2022 Express'i kur (örnek adı `SQLEXPRESS`; `sqlcmd` onunla gelir). SSMS isteğe bağlıdır.
2. Depo kökünde çalıştır:
   ```text
   powershell -ExecutionPolicy Bypass -File database\setup_database.ps1
   ```
   Script bağlantıyı kontrol eder, veritabanı yoksa oluşturur, **yalnızca eksik** schema/migration dosyalarını sırayla uygular ve yönetici yoksa ilk yöneticiyi oluşturur. Var olan veritabanını silmez, var olan yöneticinin şifresini değiştirmez, demo veriyi varsayılan olarak eklemez.
3. Uygulamada oluşturduğun yönetici hesabıyla giriş yap.

Parametreler, hata durumları ve başka bilgisayara kurulum: [../docs/setup.md](../docs/setup.md). Aşağıdaki bölümler aynı işi **elle** (SSMS veya `sqlcmd` ile) yapmayı anlatır.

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

Yedi tablo dönmeli: `Admins`, `Attendance`, `Cards`, `Devices`, `Offices`, `SchemaVersions`, `Staff`. Migration 003 sekizinci tabloyu (`AttendanceAudit`) ekler.

Script tekrar çalıştırılabilir; mevcut tabloları bozmaz. Tablolar ve kuralların açıklaması: [schema/README.md](schema/README.md).

## 4b. Migration'ları uygula

001'den sonra sırayla, aynı veritabanına karşı ([migrations/README.md](migrations/README.md)):

```text
sqlcmd -S .\SQLEXPRESS -d RfidEntryTracking -E -C -I -b -i database\migrations\002_attendance_leave_reason.sql
sqlcmd -S .\SQLEXPRESS -d RfidEntryTracking -E -C -I -b -i database\migrations\003_attendance_manual_audit.sql
sqlcmd -S .\SQLEXPRESS -d RfidEntryTracking -E -C -I -b -i database\migrations\004_attendance_manual_entry.sql
```

`-I` (QUOTED_IDENTIFIER açık) ve `-b` zorunludur. Kontrol: `SELECT Version FROM dbo.SchemaVersions ORDER BY 1;` → 1, 2, 3, 4.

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
- Gerçek bir ortamda bu hesap kullanılmaz ve bu seed çalıştırılmaz. Gerçek kullanım için `setup_database.ps1`'i `-UseDevAdmin` **olmadan** çalıştır: kendi kullanıcı adını ve şifreni sorar, aynı PBKDF2-SHA256 şemasıyla hash'leyip kaydeder.
- Giriş yaptıktan sonra şifre **Dashboard > Change Password** ile değiştirilebilir. Seed ve script, var olan bir yöneticinin şifresine dokunmaz.

## Uygulamanın bağlantısı

Uygulama `App.config` (derlenmiş hâliyle `RfidEntryTracking.exe.config`) içindeki `RfidEntryTracking` adlı bağlantı dizesini kullanır:

```text
Server=.\SQLEXPRESS;Database=RfidEntryTracking;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=5;
```

Farklı sunucu için yalnızca `Server=` değişir. Windows kimlik doğrulaması kullanıldığından uygulamayı açan Windows kullanıcısının SQL Server'da girişi ve veritabanında okuma/yazma yetkisi olmalıdır ([../docs/setup.md](../docs/setup.md) bölüm 4). Parola içeren bir bağlantı dizesi repoya yazılmaz.

Uygulama açılışta `dbo.SchemaVersions` tablosundaki en büyük sürümü okur ve gerekli sürümden (4) düşükse İngilizce uyarı gösterip log'a yazar; veritabanını kendisi oluşturmaz veya değiştirmez.

## Veritabanını sıfırlamak

Baştan kurmak istersen (tüm veri silinir), SSMS'te:

```sql
USE master;
ALTER DATABASE RfidEntryTracking SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
DROP DATABASE RfidEntryTracking;
```

Sonra `setup_database.ps1`'i yeniden çalıştır (veya 3. adımdan elle başla).

## Sorun giderme

| Belirti | Çözüm |
|---|---|
| `Wrong database. Connect to RfidEntryTracking first.` | Araç çubuğundaki veritabanı kutusundan `RfidEntryTracking` seç, tekrar çalıştır |
| SSMS bağlanamıyor (*server not found*) | *Services*'te **SQL Server (SQLEXPRESS)** çalışıyor mu bak; instance adını kontrol et |
| Sertifika hatası (*certificate chain not trusted*) | Bağlantı penceresinde *Trust Server Certificate* kutusunu işaretle |
| `Cannot open database "RfidEntryTracking"` | Veritabanı henüz oluşturulmamış: `setup_database.ps1`'i çalıştır veya 3. adımı yap |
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

- 001 scripti Docker'daki SQL Server 2022 Express'te (Linux) denendi.
- 2026-12-27: `.\SQLEXPRESS` (SQL Server 2022 Express 16.0, Windows) üzerinde `setup_database.ps1`, migration 003 ve 004 ayrı deneme veritabanlarında doğrulandı: sıfırdan kurulum, gerçek verinin yedekten geri yüklenmiş kopyasına migration uygulama, tekrar çalıştırma (veri değişmedi), mevcut yöneticiye dokunmama, hatalı sunucu / eksik sqlcmd / eksik kimlik bilgisi senaryoları. Ayrıntı: [../docs/test-results.md](../docs/test-results.md).
- Henüz denenmedi: başka bir fiziksel bilgisayarda kurulum, farklı Windows kullanıcısıyla bağlanma, SSMS ile elle kurulum adımlarının her biri.

## Klasörler

| Klasör | Amaç |
|---|---|
| [schema/](schema/README.md) | Başlangıç şema scriptleri |
| [seeds/](seeds/README.md) | Yalnızca geliştirme/test için, kişisel veri içermeyen örnek veriler |
| [migrations/](migrations/README.md) | Başlangıç şemasından sonraki sıralı SQL değişiklikleri |
| [setup_database.ps1](setup_database.ps1) | Veritabanını kuran / eksik migration'ları uygulayan PowerShell scripti |

## İlgili belgeler

- [../docs/database.md](../docs/database.md) — önerilen veri modeli (bu repodaki şema bundan bilinçli olarak sadeleştirilmiştir)
- [../docs/development.md](../docs/development.md) — geliştirme ortamı ve sürümler
- [../docs/handoffs.md](../docs/handoffs.md) — teslim noktaları ve sözleşmeler
- [../docs/team.md](../docs/team.md) — görev dağılımı

SQL şemasındaki değişiklikler ekip koordinasyonu gerektirir ([../docs/contributing.md](../docs/contributing.md)).
