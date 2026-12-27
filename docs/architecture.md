# RFID Entry Tracking System — Genel Mimari

Sürüm: 0.1 — Tasarım önerisi, 31 Ekim 2026

> **Not (güncel durum):** Bu belge ilk tasarım önerisidir; uygulanan sürüm daha sadedir. MovementDialog, Viewer rolü, ScanEvents/MovementEvents ve BootId/ACK protokolü gibi öğeler **uygulanmamıştır**. Gerçek durum için [handoffs.md](handoffs.md) ve `database/schema/001_initial_schema.sql` dosyasına bakın.

Bu belge üç el yazısı taslaktan ve paylaşılan proje kontrol raporundan hazırlanmıştır. Kodun mevcut davranışını doğrulayan bir uygulama raporu değildir. Notlarda yer alan gereksinimler ile uygulama için önerilen kararlar aşağıda ayrılmıştır.

## 1. Belge haritası

| Belge | İçerik |
|---|---|
| [team.md](team.md) | Ekip görev dağılımı ve birleşme noktaları |
| [contributing.md](contributing.md) | Git dal düzeni (`main`, `dev`, `feature/...`) ve PR akışı |
| [development.md](development.md) | Ekip teknoloji/sürüm standardı, yerel kurulum ve geliştirme ortamı rehberi |
| [database.md](database.md) | MSSQL tabloları, ilişkiler, bütünlük ve raporlama kuralları |
| [pages.md](pages.md) | Login, Dashboard, Management, Statistics ve kullanıcı akışları |
| [handoffs.md](handoffs.md) | Ekip sorumlulukları, servis sözleşmeleri, seri protokol ve entegrasyon testleri |

## 2. Notlardan gelen kapsam

- Donanım: ESP8266 NodeMCU V3, RFID-RC522, RGB LED; LCD ekran isteğe bağlı. Ekranın ölçüsü/modeli fotoğrafta kesin okunmadığından belirlenmemiştir.
- Firmware: Arduino ortamında C++; masaüstü: C# Windows Forms (.NET Framework 4.8, Visual Studio Community 2026); veritabanı: Microsoft SQL Server 2022 Express 16.x, yönetim için SSMS 22.11.3. Sürüm ayrıntıları ve doğrulanmış yerel kurulum için [development.md](development.md).
- Kullanıcı adı ve şifre ile uygulama girişi.
- Dashboard: yaklaşık %30 sol bağlantı/gezinme paneli, %70 son okunan kişi ve hareket listesi.
- Kart UID bilgisini seri porttan alma, SQL üzerinden sorgulama, sonucu arayüzde gösterme ve cihaza geri gönderme.
- Kayıtlı kart için yeşil, sistemde bulunmayan kart için kırmızı LED; LCD varsa sonuç metni.
- Kart ve kişi yönetimi.
- Giriş/çıkış yönünü kullanıcıya açılan bir pencere üzerinden manuel seçme; süreyi sistemin hesaplaması.
- Önceki haftada kişilerin kaç saat bulunduğunu gösteren grafik ve dışa aktarım.
- Veri taslağında Office, Users, Card ve giriş/çıkış kayıtları bulunuyor.

## 3. Önerilen MVP kararları

| Konu | Başlangıç kararı | Gerekçe |
|---|---|---|
| İletişim | USB seri, 9600 baud, 8N1, akış kontrolü yok | Mevcut cihaz bağlamıyla uyum |
| Çalışma modeli | Tek Windows uygulaması, tek bağlı okuyucu, seçili tek ofis | İlk entegrasyonu sınırlamak |
| Veri erişimi | ADO.NET, System.Data.SqlClient, parametreli sorgular | .NET Framework 4.8 projesine uygun basit katman |
| Ofis yetkisi | PersonOffices ilişki tablosu | Notlardaki kullanıcı listesini ilişkisel olarak temsil etmek |
| Giriş/çıkış | Her başarılı okumada operatör seçer | Tek okuyucudan fiziksel yön güvenilir çıkarılamaz |
| Kullanıcı ayrımı | People = takip edilen kişiler; AppAccounts = uygulama operatörleri | Personelin uygulama hesabı olması gerekmez |
| Kart sonucu | Kart tanındı ve hareket kaydedildi sonuçları ayrı | Yeşil LED hareketin kaydedildiğini yanlış anlatmamalı |
| Kart atama | MVP'de kart bir kişiye atanır, başka kişiye devredilmez | Geçmiş kimlik ilişkilerini korumak |
| Çevrimdışı | SQL/uygulama yokken hareket kaydı yapılmaz | Yerel senkronizasyon MVP kapsamı dışında |
| Dışa aktarım | İlk sürüm CSV | Excel ile açılabilir, .xlsx üretme zorunluluğu yok |

Bunlar ekip için önerilen ortak başlangıç kararlarıdır; kodlanmış veya kullanıcı tarafından tek tek onaylanmış özellikler olarak değerlendirilmemelidir.

## 4. Katmanlar

```mermaid
flowchart TD
    H["RC522 / RGB / opsiyonel LCD"] <--> F["ESP8266 firmware"]
    F <--> S["SerialDeviceService"]
    S <--> A["Uygulama servisleri"]
    U["WinForms ekranları"] <--> A
    A <--> R["Repository katmanı"]
    R <--> D["Microsoft SQL Server"]
```

| Katman | Sorumluluk | Yapmaması gereken |
|---|---|---|
| Firmware | UID okuma, olay kimliği, sonuç gösterme | SQL sorgusu veya kişi yetkisi kararı |
| SerialDeviceService | Tek port sahipliği, satır tamponu, protokol ayrıştırma | Form kontrollerini doğrudan değiştirme |
| Uygulama servisleri | Kart doğrulama, hareket kuralları, yetki, transaction | Form düzenini yönetme |
| Repository | Parametreli SQL, veri eşleme | Mesaj kutusu açma |
| WinForms | Görüntüleme, operatör seçimi, gezinme | Kendi SQL veya seri port bağlantısını açma |

## 5. Önerilen depo düzeni

Mevcut `RfidEntryTracking.slnx` ve `RfidEntryTracking/` isimleri korunur. Başlangıçta yeni solution veya çok sayıda csproj gerekmez.

```text
RfidEntryTracking.slnx
RfidEntryTracking/
  Program.cs
  App.config
  Forms/LoginForm.cs
  Forms/DashboardForm.cs
  Forms/ManagementForm.cs
  Forms/StatisticsForm.cs
  Forms/MovementDialog.cs
  Models/
  Contracts/
  Services/
  Data/Repositories/
firmware/esp8266/
database/schema/
database/seeds/
database/migrations/
docs/architecture.md
docs/database.md
docs/pages.md
docs/handoffs.md
docs/development.md
docs/team.md
docs/contributing.md
.github/pull_request_template.md
.gitignore
```

Bu ağaç hedef yapıdır. SDK olmayan projede yeni .cs dosyalarının csproj Compile girdilerine eklenmesi gerekir.

Arayüz iskeleti: Her ana ekran ayrı bir Form sınıfıdır (LoginForm, DashboardForm, ManagementForm, StatisticsForm) ve MovementDialog bağımsız bir Form sınıfıdır. DashboardForm ana ekrandır; ayrı bir MainForm yoktur ve ekranlar UserControl olarak başka bir forma yüklenmez. Dört form `Forms/` altındadır ve çalışır durumdadır (MovementDialog kaldırıldı). Program.cs uygulamayı LoginForm ile başlatır.

## 6. Uçtan uca akış

1. Operatör LoginForm üzerinden giriş yapar; DashboardForm açılır.
2. Dashboard'da COM port ve ofis seçilir, bağlantı kurulur.
3. Firmware `SCAN` gönderir. Masaüstü önce biçimi ve olay tekrarını kontrol eder.
4. Kart/personel/ofis yetkisi SQL'den doğrulanır. Tanıma sonucu hem ekrana hem cihaza bildirilir.
5. Uygun kart için MovementDialog açılır. Operatör giriş veya çıkış seçer.
6. AttendanceService aynı bilgileri transaction içinde yeniden doğrular, hareketi ve oturumu birlikte kaydeder.
7. SQL commit başarılıysa UI yenilenir ve cihaza kayıt başarı sonucu gönderilir. DB başarısızsa başarı gösterilmez.
8. Operatör iptal ederse kartın tanınmış olması korunur fakat hareket ve süre oluşmaz.

Önemli: Kartın tanınması, kişinin fiziksel olarak kapıdan geçtiğinin kanıtı değildir. Bu proje takip sistemidir; kapı kilidi/röle kontrolü kapsamda yoktur. UID de kriptografik kimlik doğrulama olarak değerlendirilmez.

## 7. Ortak çalışma kuralları

- Tek Composition Root: Program.cs servisleri oluşturur, DashboardForm'a aktarır.
- Bir adet SerialDeviceService uygulama ömrü boyunca portu yönetir.
- SerialPort.DataReceived bir arka plan iş parçacığında çalışır. UI güncellemeleri BeginInvoke/Invoke ile yapılır; DB işi UI iş parçacığını bloklamaz.
- Hareket komutları tek kuyrukta sırayla işlenir. MVP'de bir anda yalnızca bir MovementDialog açık olur.
- Veritabanı işlemi tamamlanmadan cihaz veya ekranda 'Giriş kaydedildi' gösterilmez.
- DB zamanı UTC datetime2(3); kullanıcıya gösterim ve haftalık sınırlar yapılandırılmış yerel zaman dilimine göre.
- Şifre düz metin saklanmaz. AppAccounts hash algoritması, salt ve maliyet bilgilerini taşır; doğrulanmış bir parola hash uygulaması seçilir.
- SQL bağlantısında mümkünse Windows kimlik doğrulaması. Parola/gerçek bağlantı sırrı repoya yazılmaz.
- Uygulama hesabının Admin/Viewer rolü servis katmanında da kontrol edilir; yalnızca buton gizlemek yetmez.
- Çıkış yapıldığında seri bağlantı ve bekleyen diyalog kapatılır; alınmış verinin hangi hesap adına işlendiği değiştirilemez.

## 8. Uygulama sırası ve tamamlanma ölçütü

1. Ortak DTO ve seri protokol örnekleri üzerinde anlaşma.
2. SQL migration ve örnek ofis/personel/kart; ilk admin hesabı güvenli yerel kurulumla açılır, repoda varsayılan şifre tutulmaz.
3. Sahte cihaz servisi ile dashboard ve yönetim ekranları.
4. Gerçek firmware ile UID ve LED testi.
5. Transaction içinde giriş/çıkış ve tekrar önleme.
6. Haftalık rapor ve CSV.
7. Login, yetki, bağlantı kopması ve yeniden başlatma testleri.

MVP bitti sayılması için: kayıtlı/kayıtsız kart ayrımı, manuel giriş/çıkış, çift giriş/çıkış engeli, kalıcı kayıt, haftalık süre toplamı, CSV ve yeniden başlatma sonrası verilerin korunması gösterilmelidir.

## 9. Açık kararlar

- LCD modeli ve bağlantı tipi; 'yoksa çalışmalı' şartı korunur.
- RGB pinleri ve seri çıkıştaki mevcut Arduino kodu: bu belgede bilinmiyor, pin tahmini yapılmadı.
- Ofis sayısı, çoklu bilgisayar gereksinimi ve paylaşımlı/uzak SQL Server kurulumu (yerel `.\SQLEXPRESS` geliştirme kurulumu için [development.md](development.md)).
- Viewer rolünün gerçek erişim kapsamı; başlangıç önerisi yalnızca istatistik görüntüleme.
- Saklama/yedekleme süresi ve personel fotoğrafı yönetimi.
- Ekip üyeleri ve görev sahipleri [team.md](team.md) belgesinde kesinleşmiştir; teknik teslim noktaları [handoffs.md](handoffs.md) belgesindedir. Git çalışma düzeni için [contributing.md](contributing.md).

## 10. Teknik kaynaklar

- Microsoft SerialPort.DataReceived: https://learn.microsoft.com/en-us/dotnet/api/system.io.ports.serialport.datareceived
- SQL Server filtered indexes: https://learn.microsoft.com/en-us/sql/relational-databases/indexes/create-filtered-indexes
- SQL Server CREATE INDEX: https://learn.microsoft.com/en-us/sql/t-sql/statements/create-index-transact-sql

Bu kaynaklar iş parçacığı ve indeks davranışına dayanak sağlar. Projeye ait iş kuralları bu belgelerde önerilen tasarım kararlarıdır.
