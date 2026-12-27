# Handoffs ve Entegrasyon Sözleşmeleri

Durum: Bu belge **kodun şu anki halini** anlatır (branch: `test_genel`, `feature/serial-communication` üzerine kurulu). Önceki sürümde planlanan v1 protokolü (BootId, ACK, MODE, RESULT/FINAL, PING) ve DTO/servis listesi uygulanmadı; basit protokol ve sade servis yapısı kullanıldı. Sorumlu kişiler [team.md](team.md), dal düzeni [contributing.md](contributing.md).

## 1. Katmanlar ve sahipleri

| Katman | Dosyalar | Görevi |
|---|---|---|
| Giriş | `Program.cs` | LoginForm → `AppCoordinator.Start()` → DashboardForm |
| Auth | `Auth/*`, `Data/AdminRepository` | PBKDF2 ile yönetici girişi |
| Forms | `LoginForm`, `DashboardForm`, `ManagementForm` (+ `.Staff.cs`, `.Cards.cs`), `StatisticsForm` | Tüm ekranlar; arayüz metinleri İngilizce |
| Services | `SerialDeviceService`, `SerialMessageParser`, `AppCoordinator`, `CardService`, `AttendanceService` | Seri port, kart doğrulama, giriş/çıkış, otomatik çıkış |
| Statistics | `StatisticsService`, `ExportService`, DTO'lar | Süre hesabı ve CSV |
| Data | `*Repository`, `Db` | Doğrudan SQL (parametreli); `App.config` içindeki bağlantı bilgisi |
| Veritabanı | `database/` | Şema, migration, seed |

Formlar seri portu kendileri açmaz; tek sahibi `SerialDeviceService.Instance`'tır. Kart okutmalarını yalnız `AppCoordinator` dinler, böylece her okutma bir kez işlenir.

## 2. Akış

```text
Kart okutulur → Arduino "SCAN|<UID>" yollar
  → SerialDeviceService (satır birleştirme, UID doğrulama) → CardScanned
  → AppCoordinator (mod kontrolü)
      Attendance: CardService.Verify → AttendanceService.Record (tek SQL transaction)
                  → cihaza KNOWN / UNKNOWN_CARD → Dashboard günlüğü + "Inside" sayacı
      Enrollment: UID yalnız Cards sekmesindeki kutuya yazılır, SQL yazımı yok
```

Modlar (`Attendance`, `Enrollment`, `Paused`) yalnız masaüstünde tutulur, Arduino bilmez.

## 3. Seri protokol (uygulanan)

- 9600 baud, 8N1, handshake yok, ASCII, satır sonu `\n` (CR/CRLF de kabul edilir). Tampon sınırı 1024 karakter.
- Bağlanınca masaüstü `HELLO` gönderir; cihaz `READY` yanıtlayana kadar (zaman aşımına kadar) tekrar eder.
- UID 8, 14 veya 20 HEX karakter; boşluk, `-`, `:` temizlenir, büyük harfe çevrilir.

| Mesaj | Yön | Anlam |
|---|---|---|
| `HELLO` | PC → cihaz | El sıkışma |
| `READY` | cihaz → PC | Cihaz hazır |
| `SCAN\|<UID>` | cihaz → PC | Kart okundu |
| `KNOWN` | PC → cihaz | Kart aktif ve kayıt yapıldı (yeşil) |
| `UNKNOWN_CARD` | PC → cihaz | Kart kayıtlı değil |
| `CARD_SAVED` | PC → cihaz | Yeni kart SQL'e kaydedildi |

Pasif kart ve veritabanı hatasında cihaza yanıt gönderilmez. Başka komutlar `IsAllowedCommand` ile reddedilir. Kablo çekilmesi 1 saniyelik port kontrolüyle yakalanır; bağlantı kopunca `SerialError` olayı ve `Disconnect` çalışır.

## 4. Giriş/çıkış kuralları (`AttendanceRepository`)

- Durum kişiye bağlıdır, karta değil; kişi satırı `UPDLOCK` ile kilitlenir.
- Açık ziyaret yoksa okutma **giriş** açar, varsa **çıkış** kapatır (`LeftReason = 'scan'`).
- 10 saniye içinde aynı kişinin tekrar okutması `Duplicate` sayılır, kayıt yazılmaz.
- 24 saati dolan ziyaret giriş + 24 saat ile kapatılır (`LeftReason = 'auto'`). Uygulama açılışında ve her dakika arka planda çalışır; okutma sırasında da önce kontrol edilir.
- Cihaz kaydı (`Devices`) ofis başına otomatik oluşur (`USB-OFFICE-<id>`).

## 5. Ekranlar

| Ekran | Özet |
|---|---|
| Login | Kullanıcı adı/şifre; DEBUG derlemede test hesabı önceden dolu gelir |
| Dashboard | COM port seçme/bağlanma, canlı okutma günlüğü, "Inside" sayacı, Management ve Statistics düğmeleri; **Exit** Login ekranına geri döner (seri bağlantı kapatılır), pencerenin X düğmesi programı kapatır |
| Management | Offices, Staff, Cards sekmeleri: ekle, güncelle, aktif/pasif, sil; kart UID'si cihazdan okutularak girilebilir |
| Statistics | Ofis/kişi filtresi, tablolar, sütun ve pasta grafik, CSV dışa aktarma. **Varsayılan aralık: bugünün tarihi (bilgisayar saati) bitiş, 7 gün öncesi başlangıç**; iki tarih de değiştirilebilir |

Süre hesabı: kapalı ziyaretin seçilen aralıkla kesişen kısmı sayılır; açık ziyaretler yalnız sayılır, süreye eklenmez. Ekran, grafik ve CSV aynı `StatisticsResult` nesnesini kullanır.

## 6. Sadeleştirme (test_genel)

Kullanılmayan kod kaldırıldı: `MovementDialog`, `Properties/Settings*` ve `Resources*`, `CardRepository.SetOwner/GetActiveStaff`, tek parametreli `Find`/`Verify`, `AppMode.Paused` ve `ModeChanged`, `MessageReceived` olayı. Active/inactive değerleri `RecordStatus` içinde toplandı; Staff ve Cards sekmeleri ortak yardımcıları (`ManagementForm.cs`) kullanıyor; veritabanı hata yakalama tek `RunDb` fonksiyonunda.

## 7. Dil

Arayüz metinleri, hata mesajları ve veritabanına yazılan varsayılan cihaz adı (`USB Reader`) İngilizcedir. Visual Studio'nun ürettiği Türkçe tasarımcı yorumları (`*.Designer.cs`) olduğu gibi bırakıldı. Eski veritabanı kayıtları (ör. daha önce eklenmiş `USB Okuyucu`) otomatik değişmez.

## 8. Ortak dosyalar

`RfidEntryTracking.csproj`, `Program.cs`, `RfidEntryTracking.slnx`, SQL şeması ve seri komut listesindeki değişiklikler ekip koordinasyonu gerektirir. Aynı `*.Designer.cs` dosyasını iki kişi eşzamanlı değiştirmemelidir.

## 9. Birleşim testleri

| Test | Beklenen |
|---|---|
| SCAN iki parçada gelir | Tek geçerli okutma |
| Bilinmeyen kart | `UNKNOWN_CARD` gider, kayıt yok |
| Pasif kart/kişi | Cihaza yanıt yok, günlükte "INACTIVE" |
| Kayıtlı kart, ilk okutma | Giriş açılır, `KNOWN` |
| Aynı kart 10 sn içinde | Duplicate, ikinci kayıt yok |
| Sonraki okutma | Çıkış kapanır |
| 24 saat dolmuş ziyaret | Otomatik kapanır; yeni okutma yeni giriş açar |
| Enrollment | UID kutuya gelir, `Attendance` değişmez; Add sonrası `CARD_SAVED` |
| Veritabanı kapalı | Cihaza başarı yanıtı gitmez, günlükte "DATABASE ERROR" |
| USB çekilir | Bağlantı koptu mesajı, Dashboard "Not connected" |
| Statistics ilk açılış | Başlangıç = bugün − 7 gün, bitiş = bugün |
| Haftayı aşan ziyaret | Yalnız aralıkla kesişen süre sayılır |

## 10. Teslim raporu şablonu

```markdown
## Teslim
- İş paketi / sorumlu:
- Branch / commit:
- Değişen dosyalar:
- SQL migration sürümü (varsa):
- Çalıştırılan testler ve gerçek çıktılar:
- Donanımla doğrulananlar:
- Doğrulanamayanlar / engeller:
```

## Sunum hazırlığı güncellemesi (test_genel)

- **Dashboard:** içerideki kişiler tablosu (canlı süre), manuel çıkış (onay, geçerli saat, not). Manuel kapatma `LeftReason='manual'` olarak ayrışır.
- **Çıkış nedenleri:** `scan` doğrulanmış, `manual` admin kapatması/düzeltmesi (doğrulanmış sayılır), `auto` = AUTO_OUT (doğrulanmamış, eksik; Management > Review'dan düzeltilir), NULL = içeride. Değişiklikler `AttendanceAudit` tablosunda izlenir (migration 003).
- **Statistics:** süreler `H:mm`; yalnızca doğrulanmış süre toplanır; AUTO_OUT sayısı ve içeridekiler ayrı gösterilir; grafikler 2B; CSV başlığı yeni sütunlara göre değişti.
- **Enrollment:** en fazla 30 sn; sekme değişimi, form kapanışı veya iptalde biter; ilk kart alındıktan sonra ikinci kart yok sayılır; kaydın ardından Attendance moduna dönülür; enrollment sırasında yoklama kaydı oluşmaz.
- **Cihaz:** `firmware/esp8266/rfid_reader/rfid_reader.ino`; kırmızı LED yok; pasif kart/DB hatası/reddedilen işlemde cihaza başarı komutu gönderilmez.
- **Log:** `%LocalAppData%\RfidEntryTracking\logs`; şifreler maskelenir.
- **Testler:** 79 MSTest Debug ve Release'te geçti; sonuçlar [test-results.md](test-results.md) içinde. Test projesi sunum öncesi depodan kaldırıldı. Kurulum: [setup.md](setup.md), demo: [demo.md](demo.md).

### Dashboard History ve Change Password

- **History sekmesi** (Dashboard > History): `dbo.Attendance` tablosundan salt-okunur liste; yeni tablo yoktur, canlı Scan Log'dan bağımsızdır. Varsayılan bugün; tarih aralığı, ad arama, ofis ve çıkış tipi (RFID / MANUAL / AUTO_OUT / Inside now) filtreleri; günlere göre gruplu, en yeni üstte; en fazla 1000 kayıt. İçerideki kişinin çıkışı boş, durumu `Inside`; düzeltilmemiş AUTO_OUT satırı sarı ve `Unverified (not corrected)`. Giriş tarihi seçilen aralıktaki ziyaretler listelenir. Düzeltme yine Management > Review'dan yapılır.
- **Change Password** (Dashboard): mevcut şifre doğrulanır, yeni şifre en az 8 karakter ve tekrar ile aynı olmalı; yeni rastgele salt + PBKDF2-SHA256 (600000) ile saklanır; şifreler log'a yazılmaz. Rol/kullanıcı ekleme yoktur.

### Manuel giriş (Add Entry)

Dashboard > Live > *Add Entry...*: aktif bir personel için unutulan giriş eklenir (isteğe bağlı çıkışla). Giriş/çıkış gelecekte olamaz, çıkış girişten sonra olmalı, aynı kişinin başka bir ziyaretiyle (veya şu an içeride olmasıyla) çakışamaz. Kayıt `EnteredManually=1` olur, çıkış verilmişse `LeftReason='manual'`; her kayıt `AttendanceAudit`'e `manual_entry` olarak yazılır. Çıkış verilmezse kişi içeridedir ve sonraki kart okutması ziyareti kapatır. Migration 004 gerekir. History'de "Entry type" sütununda MANUAL görünür. Cihaz FK'si için ofis başına `MANUAL-<officeId>` adlı sözde cihaz satırı oluşturulur.

### Veritabanı kurulumu ve şema kontrolü

- `database/setup_database.ps1`: bağlantıyı kontrol eder, veritabanı yoksa oluşturur, yalnızca eksik schema/migration dosyalarını sırayla uygular, yönetici yoksa ilk yöneticiyi oluşturur (var olanın şifresine dokunmaz), demo veriyi yalnızca `-IncludeDemoData` ile ekler. Ayrıntı: [setup.md](setup.md).
- Uygulama açılışta `SchemaVersions` içindeki sürümü `SchemaCheck.RequiredVersion` (4) ile karşılaştırır; eksikse giriş sonrası İngilizce uyarı gösterir ve log'a yazar. Yeni migration eklenirse bu sabit de artırılmalıdır.
- Login sırasında veritabanı hatası artık log dosyasına yazılır.
