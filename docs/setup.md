# Kurulum (başka bir Windows bilgisayar)

Bu belge uygulamayı sıfırdan bir Windows bilgisayara kurmayı anlatır. Veritabanı kurulumunun ayrıntıları ve elle kurulum için: [../database/README.md](../database/README.md).

## 1. Gerekenler

| Gereksinim | Sürüm / not |
|---|---|
| Windows | 10 veya 11 |
| .NET Framework | **4.8** (Windows 11 ve güncel Windows 10'da hazır gelir; eski sürümlerde ayrıca kurulur) |
| SQL Server **Express** | 2022 (16.x), örnek (instance) adı **`SQLEXPRESS`**, Windows kimlik doğrulaması |
| **sqlcmd** | SQL Server Express kurulumuyla gelir; ayrı kurulacaksa "sqlcmd command line utilities" paketi. `setup_database.ps1` ve elle kurulum için **gereklidir** |
| Windows PowerShell | 5.1 (Windows ile birlikte gelir) |
| ESP8266 USB sürücüsü | NodeMCU'nun çipine göre CH340 veya CP210x; Aygıt Yöneticisi'nde bir COM portu görünmeli |
| Visual Studio | Yalnızca uygulamayı **derlemek** için. Hazır `Release` çıktısı varsa gerekmez |
| SSMS | İsteğe bağlı (veritabanını görmek için) |

`sqlcmd` kontrolü: yeni bir terminalde `sqlcmd -?` çalışmalı. Bulunamıyorsa SQL Server'ı veya sqlcmd paketini kurup **yeni bir terminal** aç.

## 2. Veritabanını kur (önerilen yol)

Depodaki `database` klasörüyle birlikte, PowerShell'de depo kökünden:

```text
powershell -ExecutionPolicy Bypass -File database\setup_database.ps1
```

Script sırayla:

1. `sqlcmd` var mı ve SQL Server'a (varsayılan `.\SQLEXPRESS`) bağlanılabiliyor mu diye bakar,
2. `RfidEntryTracking` veritabanı yoksa oluşturur (`Latin1_General_CI_AS`),
3. `SchemaVersions` tablosuna bakıp **yalnızca eksik** schema/migration dosyalarını sırayla uygular (001 → 002 → 003 → 004),
4. hiç yönetici yoksa **ilk yöneticiyi** oluşturur: kullanıcı adını ve şifreyi (en az 8 karakter) sorar,
5. sonunda özetini yazar.

Güvenceler:

- Var olan veritabanını **silmez** ve veriye dokunmaz; yalnızca eksik migration'ları uygular. Var olan bir veritabanına migration uygulamadan önce onay ister (`-Yes` ile sorulmaz) ve yedek komutunu hatırlatır.
- Var olan bir yöneticinin **şifresini değiştirmez**; `Admins` doluysa hesap oluşturmaz.
- Demo veri **varsayılan olarak eklenmez**.
- Hata olursa neyin başarısız olduğunu ve ne yapılacağını yazar; scriptler tekrar çalıştırılabilir olduğundan düzeltip yeniden başlatmak güvenlidir.

Parametreler:

| Parametre | Anlamı |
|---|---|
| `-Server ".\SQLEXPRESS"` | Farklı sunucu veya örnek adı |
| `-AdminUsername ad -AdminPassword (Read-Host -AsSecureString)` | Soru sormadan ilk yönetici (etkileşimsiz çalıştırma için) |
| `-UseDevAdmin` | Herkese açık geliştirme hesabını (`test_admin` / `TestAdmin123!`) ekler; yalnızca demo/geliştirme |
| `-IncludeDemoData` | Sahte "Demo ..." ofis/personel/ziyaret verisini de yükler (sunum için) |
| `-Yes` | Var olan veritabanında onay sormaz |
| `-Database` | Yalnızca deneme için başka bir veritabanı adı (uygulama `RfidEntryTracking` bekler) |

Çıkış kodları: `0` başarılı, `1` hata, `2` veritabanı hazır ama yönetici yok (etkileşimsiz çalıştırmada kimlik bilgisi verilmedi).

Örnek, sunum bilgisayarı için (demo hesap ve veri ile):

```text
powershell -ExecutionPolicy Bypass -File database\setup_database.ps1 -UseDevAdmin -IncludeDemoData
```

Gerçek kullanım için kendi yöneticini oluştur (script şifreyi sorar):

```text
powershell -ExecutionPolicy Bypass -File database\setup_database.ps1
```

## 3. Veritabanını elle kur (script kullanılmazsa)

Önce veritabanını oluştur, sonra scriptleri bu sırayla çalıştır (`-I` ve `-b` zorunludur):

```text
sqlcmd -S .\SQLEXPRESS -E -C -Q "CREATE DATABASE RfidEntryTracking COLLATE Latin1_General_CI_AS"
sqlcmd -S .\SQLEXPRESS -d RfidEntryTracking -E -C -I -b -i database\schema\001_initial_schema.sql
sqlcmd -S .\SQLEXPRESS -d RfidEntryTracking -E -C -I -b -i database\migrations\002_attendance_leave_reason.sql
sqlcmd -S .\SQLEXPRESS -d RfidEntryTracking -E -C -I -b -i database\migrations\003_attendance_manual_audit.sql
sqlcmd -S .\SQLEXPRESS -d RfidEntryTracking -E -C -I -b -i database\migrations\004_attendance_manual_entry.sql
sqlcmd -S .\SQLEXPRESS -d RfidEntryTracking -E -C -I -b -i database\seeds\001_dev_admin.sql
```

Son satır herkese açık geliştirme yöneticisini ekler (`test_admin`); gerçek kullanımda onun yerine `setup_database.ps1` ile kendi yöneticini oluştur. İsteğe bağlı demo veri: `database\seeds\002_demo_data.sql` (kaldırmak için `003_demo_data_cleanup.sql`).

Doğrulama: `sqlcmd -S .\SQLEXPRESS -d RfidEntryTracking -E -C -Q "SELECT Version FROM dbo.SchemaVersions ORDER BY 1"` çıktısı 1, 2, 3, 4 olmalı.

Veritabanı adı tam olarak `RfidEntryTracking` olmalıdır, scriptler farklı adı reddeder.

## 4. SQL Server'a erişim izni (başka Windows kullanıcısı için)

Uygulama SQL Server'a **Windows kimliğiyle** bağlanır (`Integrated Security=True`). SQL Server Express'i kuran kullanıcı otomatik yetkilidir; uygulamayı **başka bir Windows kullanıcısı** açacaksa onun girişi tanımlanmalı (yönetici olarak, SSMS veya sqlcmd ile):

```sql
CREATE LOGIN [BILGISAYAR\kullanici] FROM WINDOWS;
USE RfidEntryTracking;
CREATE USER [BILGISAYAR\kullanici] FOR LOGIN [BILGISAYAR\kullanici];
ALTER ROLE db_datareader ADD MEMBER [BILGISAYAR\kullanici];
ALTER ROLE db_datawriter ADD MEMBER [BILGISAYAR\kullanici];
```

Uygulama yalnızca sorgu çalıştırır, tablo/şema değiştirmez; bu iki rol kodun sorgularına göre yeterlidir (başka bir bilgisayarda denenmedi). Yoksa girişte "Could not connect to the database" görülür; ayrıntı log dosyasındadır.

## 5. Bağlantı dizesi (SQL Server adresini değiştirme)

`RfidEntryTracking.exe.config` (kaynakta `RfidEntryTracking/App.config`) içinde `RfidEntryTracking` adlı bağlantı dizesi:

```text
Server=.\SQLEXPRESS;Database=RfidEntryTracking;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=5;
```

- Farklı sunucu veya örnek için yalnızca `Server=` değişir (ör. `Server=PC-ADI\SQLEXPRESS`). Değişiklikten sonra uygulamayı yeniden başlat.
- `TrustServerCertificate=True` yerel/kapalı ağ kurulumu içindir.
- Şifre içeren bir bağlantı dizesi kullanılırsa log'a şifre yazılmaz (maskelenir); yine de gerçek şifreyi repoya koyma.
- `.exe.config` dosyası `.exe` ile aynı klasörde durmalıdır.

## 6. Uygulamayı çalıştır

1. Derleme: `RfidEntryTracking.slnx` aç → **Release** → Build. Çıktı: `RfidEntryTracking\bin\Release\` (`RfidEntryTracking.exe` ve `RfidEntryTracking.exe.config` birlikte kopyalanır; başka dosya gerekmez).
2. Uygulamayı aç ve ilk yönetici hesabıyla giriş yap. Geliştirme hesabını kullandıysan hemen **Dashboard > Change Password** ile değiştir.
3. Dashboard'da COM portunu seç ve **Connect**'e bas. Port numarası bilgisayara göre değişir.
4. Hata logları: `%LocalAppData%\RfidEntryTracking\logs\app-yyyyMMdd.log` (30 gün saklanır).

### Başlangıçta şema kontrolü

Uygulama açılırken veritabanında gerekli şema sürümünün (şu an **4**) olup olmadığına bakar. Eksikse, giriş yaptıktan sonra İngilizce bir uyarı gösterir ("The database schema is out of date ...") ve nedenini log dosyasına yazar. Uygulama yine de çalışır; yalnızca eksik migration'lara bağlı özellikler (Close Visit, Review düzeltmesi, Add Entry) çalışmaz. Çözüm: `setup_database.ps1`'i çalıştırıp uygulamayı yeniden başlatmak. Veritabanına hiç ulaşılamıyorsa uyarı yerine Login ekranı "Could not connect to the database" der.

## 7. Yedek

Var olan bir veritabanına migration uygulamadan önce yedek al (klasör var olmalı):

```text
sqlcmd -S .\SQLEXPRESS -E -C -Q "BACKUP DATABASE RfidEntryTracking TO DISK = N'C:\Yedek\RfidEntryTracking.bak' WITH COPY_ONLY, CHECKSUM, INIT"
sqlcmd -S .\SQLEXPRESS -E -C -Q "RESTORE VERIFYONLY FROM DISK = N'C:\Yedek\RfidEntryTracking.bak' WITH CHECKSUM"
```

## 8. Sorun giderme

| Belirti | Çözüm |
|---|---|
| `sqlcmd was not found` | SQL Server / sqlcmd paketini kur, yeni terminal aç |
| `Could not connect to '...'` | SQL Server servisi çalışıyor mu (services.msc), örnek adı doğru mu, Windows hesabın girişe yetkili mi |
| `This sqlcmd is too old` | Güncel sqlcmd / ODBC sürücüsü kur (`-C` seçeneği gerekir) |
| Login: "Could not connect to the database" | Aynı nedenler; ayrıntı log dosyasında |
| Açılışta "schema is out of date" uyarısı | `setup_database.ps1` çalıştır, uygulamayı yeniden başlat |
| Script: `QUOTED_IDENTIFIER` hatası | `sqlcmd`'yi `-I` ile çalıştır (script bunu zaten yapar) |

## 9. Testler

Otomatik test projesi sunum öncesi depodan kaldırıldı. Son başarılı sonuçlar (Debug ve Release, 79/79) ve veritabanı kurulum doğrulaması [test-results.md](test-results.md) içinde saklanır.
