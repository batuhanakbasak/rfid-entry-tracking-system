# Geliştirme Ortamı

Durum: Ekip standardı ve geliştirici makinesinde görülen kurulum bilgileri. Bu belge yalnızca dokümantasyondur; kurulum, güncelleme veya veritabanı işlemi yapmaz. Diğer belgelerde sürüm bilgisi tekrarlanırsa ayrıntılar için bu belge esas alınır.

## 1. Ekip standardı ve yerel kurulum

### Ekip standardı

| Konu | Standart |
|---|---|
| Dil | C# |
| Arayüz | Windows Forms (WinForms) |
| Hedef framework | .NET Framework 4.8 |
| IDE | Visual Studio Community 2026 |
| Veritabanı | Microsoft SQL Server 2022 Express — 16.x |
| Yönetim uygulaması | SQL Server Management Studio (SSMS) 22.11.3 |
| Proje ve namespace | RfidEntryTracking |
| Sürüm kontrolü | Git ve GitHub |
| Donanım | ESP8266 NodeMCU, MFRC522/RC522 ve RGB LED |
| Bilgisayar–cihaz bağlantısı | USB üzerinden seri port |

SQL Server tarafında ekip standardı "2022 Express, 16.x" sürüm ailesidir. Tam build numarası bir ekip standardı olarak sabitlenmemiştir (bkz. Bölüm 8).

### Doğrulanmış yerel geliştirme ortamı

Aşağıdaki bilgiler kullanıcının kendi bilgisayarında kullanıcı tarafından doğrulanmıştır. Diğer ekip üyelerinin bilgisayarlarında doğrulandığı anlamına gelmez.

| Bileşen | Doğrulanan değer |
|---|---|
| Visual Studio | Community 2026; son görülen kurulu sürüm 18.11.0 |
| SQL Server ürünü | Microsoft SQL Server 2022 Express |
| Edition | Express Edition (64-bit) |
| Tam motor sürümü | 16.0.1000.6 |
| ProductLevel | RTM |
| Instance adı | SQLEXPRESS |
| Yerel sunucu adresi | `.\SQLEXPRESS` |
| Kimlik doğrulama | Windows Authentication |
| SSMS sürümü | 22.11.3 (tam sürüm 22.11.3+171.12328.437) |

Kullanıcı SSMS ile bağlantıyı kurmuş ve aşağıdaki sürüm sorgusunu başarıyla çalıştırmıştır.

Notlar:

- 16.0.1000.6 kullanıcının mevcut motor kurulumudur. Bu build "en güncel", "önerilen güvenlik seviyesi" veya "tüm güncellemeleri yapılmış" olarak tanımlanmamıştır.
- 18.11.0 yerel Visual Studio build bilgisidir. Ekibin tamamı ayrıca karar verilmedikçe bu IDE build'ine sabitlenmiş değildir.
- SQL Server güncellemeleri ekipçe koordine edilmelidir. Güncelleme yapıldığında sorgu ile görülen tam build numarası bu belgeye işlenmelidir.

## 2. Kurulum sırası

1. **Visual Studio Community 2026.**
2. **.NET masaüstü geliştirme** iş yükü ve **.NET Framework 4.8** hedefleme araçları. Visual Studio Installer'da .NET Framework 4.8 hedefleme paketinin seçili olduğunu kontrol edin.
3. **SQL Server 2022 Express.**
4. **SSMS 22.11.3.**
5. **Git deposunun klonlanması:** `git clone https://github.com/batuhanakbasak/rfid-entry-tracking-system.git`
6. **`RfidEntryTracking.slnx` dosyasının açılması.** Çözüm tek proje içerir: `RfidEntryTracking/RfidEntryTracking.csproj`. Documentation Solution Folder'ı yalnızca belge görünürlüğü içindir.
7. **Debug derlemesi:** Debug yapılandırmasında Build Solution.
8. **SSMS üzerinden yerel SQL Server bağlantısının kontrolü** (Bölüm 3 ve 4).

SQL Server'ın kurulmuş olması ile uygulamanın veritabanına entegre edilmiş olması farklı aşamalardır. Repoda şu anda SQL kurulum veya şema scripti yoktur; uygulama veritabanı ve tablolar oluşturulmamıştır. Bu nedenle bu belgede çalıştırılacak bir şema kurulum adımı yoktur.

## 3. Yerel SSMS bağlantısı

Kullanıcının bilgisayarında doğrulanan SSMS bağlantı ayarları:

| Ayar | Değer |
|---|---|
| Server name | `.\SQLEXPRESS` |
| Authentication | Windows Authentication |
| Encryption | Mandatory |
| Trust Server Certificate | True — yalnızca yerel geliştirme kapsamında |

Bunlar SSMS bağlantı ayarlarıdır. Uygulamanın kendi bağlantı dizesi `App.config` içindedir (`System.Data.SqlClient`, Windows kimlik doğrulaması); bkz. [setup.md](setup.md).

"Trust Server Certificate: True" yerel geliştirme kolaylığıdır. Uzak sunucu veya üretim ortamı standardı değildir ve tüm makinelerde zorunlu bir uygulama yapılandırması olarak tanımlanmamıştır.

## 4. Sürüm doğrulama

SSMS'te yerel sunucuya bağlanıp çalıştırılabilecek salt okunur sorgu (örnektir; bu belge hazırlanırken çalıştırılmamıştır):

```sql
SELECT
    SERVERPROPERTY('ProductVersion') AS ProductVersion,
    SERVERPROPERTY('ProductLevel') AS ProductLevel,
    SERVERPROPERTY('Edition') AS Edition;
```

Kullanıcının bildirdiği mevcut sonuç:

| Sütun | Değer |
|---|---|
| ProductVersion | 16.0.1000.6 |
| ProductLevel | RTM |
| Edition | Express Edition (64-bit) |

SSMS sürümü, SSMS içinde Help (Yardım) → About (Hakkında) ekranından kontrol edilir.

## 5. Gerçek uygulama bağımlılıkları

Aşağıdaki bilgi repodaki proje ve yapılandırma dosyalarının incelenmesine dayanır (`RfidEntryTracking/RfidEntryTracking.csproj`, `App.config`, `Properties/Settings.settings`).

- **Hedef framework:** .NET Framework 4.8 (`TargetFrameworkVersion` v4.8; `App.config` içinde `sku=".NETFramework,Version=v4.8"`).
- **NuGet bağımlılığı:** Tanımlı değil. `packages.config`, `PackageReference` veya `nuget.config` yok.
- **Framework assembly referansları (NuGet paketi değildir):** System, System.Core, System.Xml.Linq, System.Data.DataSetExtensions, Microsoft.CSharp, System.Data, System.Deployment, System.Drawing, System.Net.Http, System.Windows.Forms, System.Xml.
- **Yapılandırma:** `App.config` `startup` bölümünü ve `RfidEntryTracking` adlı bağlantı dizesini içerir (bkz. [setup.md](setup.md)). `Settings.settings` kaldırılmıştır.

SSMS'in kendi bileşenleri (SMO, DacFX, Microsoft.Data.SqlClient vb.) ve SSMS Hakkında ekranında görünen .NET Framework 4.0.30319.42000 değeri uygulamanın bağımlılığı veya hedef framework'ü değildir. Uygulama hedefi .NET Framework 4.8'dir.

`System.Data` assembly referansı projede mevcuttur; ancak bu, hangi SQL istemcisinin kullanılacağı kararı anlamına gelmez (bkz. Bölüm 7).

## 6. Mevcut uygulama durumu

Uygulama çalışır durumdadır: giriş, Dashboard (seri port ve canlı okutma günlüğü), Management (ofis, personel, kart), Statistics (grafik ve CSV), otomatik giriş/çıkış ve 24 saatlik otomatik çıkış. Arayüz İngilizcedir. Ayrıntı için [handoffs.md](handoffs.md), [pages.md](pages.md) ve [architecture.md](architecture.md) belgelerine bakın.

## 7. Belirlenecek (açık kararlar)

- Uygulamanın veritabanı adı.
- Uygulamanın kullanacağı SQL istemci paketi ve veri erişim yöntemi. [architecture.md](architecture.md) ADO.NET ve System.Data.SqlClient kullanımını başlangıç önerisi olarak belirtir; bu karar henüz kesinleşmemiştir ve projede bu yönde bir paket tanımı yoktur.
- Uygulamaya ait bağlantı yapılandırmasının yönetimi (parola veya gerçek bağlantı sırrı repoya yazılmamalıdır).
- Şema kurulum ve değişiklik scriptlerinin yönetimi.
- SQL Server için ekipçe uygulanacak güncelleme/build seviyesi.
- ESP8266 core ve MFRC522 kütüphane sürümleri.
- Seri haberleşme sözleşmesindeki henüz kesinleşmemiş değerler. [handoffs.md](handoffs.md) protokol v1'i öneri olarak tanımlar ve mevcut Arduino çıktısının buna uyduğunu iddia etmez; RGB pinleri de belgelerde bilinmemektedir.

## 8. Sürüm güncellemeleri

SQL Server, Visual Studio veya SSMS güncellendiğinde ekip bilgilendirilir ve güncel sürüm değerleri Bölüm 1'deki tabloya işlenir. SQL Server için tam build numarası Bölüm 4'teki sorgu ile alınır.
