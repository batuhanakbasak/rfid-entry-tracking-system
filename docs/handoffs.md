# Handoffs ve Entegrasyon Sözleşmeleri

Durum: Firmware, UI, veritabanı ve iş mantığı geliştiren kişilerin ortak uygulama sözleşmesi. Sorumlu kişiler ve dosya sahipliği [team.md](team.md) belgesinde kesinleşmiştir; bu belge teknik teslim noktalarını ve sözleşmeleri anlatır. Bu belge mevcut Arduino çıktısının bu protokole uyduğunu iddia etmez; firmware ve masaüstü birlikte uyarlanmalıdır.

## 1. İş paketleri ve teslim noktaları

| Rol / iş paketi (sorumlu) | Teslim | Birleştiği arayüz | Tamamlanma kanıtı |
|---|---|---|---|
| Firmware (Hüseyin) | .ino, pin tablosu, örnek seri çıktı | Protokol v1 | SCAN üretir; RESULT/FINAL ile RGB değiştirir |
| Serial entegrasyonu | SerialDeviceService + parser | CardScanned olayı | Parçalı/birleşik satır, kopma, reconnect testi |
| Database (Hüseyin) | Sıralı SQL migration, repository | IDataSession / repository metotları | FK, UID UNIQUE, tek açık oturum testi |
| İş mantığı | CardService, AttendanceService, StatisticsService | DTO ve servis arayüzleri | IN/OUT, rollback, idempotency senaryoları |
| UI (Mehmet Ali: LoginForm, StatisticsForm; Onur Kaan: ManagementForm; Batuhan Akbaşak: DashboardForm, MovementDialog) | Form dosyaları | Servisler ve sonuç DTO'ları | Sahte servisle gezinme ve pencere akışı |
| Entegrasyon sahibi | Program.cs bağlantıları, uçtan uca test | Tüm katmanlar | Gerçek karttan SQL ve LED'e tam akış |

Program.cs, Contracts/ ve SQL şemasına birer entegrasyon sahibi atanmalı. Aynı Form.Designer.cs dosyasını iki kişi eşzamanlı değiştirmemeli. UI geliştiricileri farklı Form dosyalarını sahiplenebilir.

### Birleşme noktaları

Aşağıdaki akışlar planlanan entegrasyonlardır; kodda henüz uygulanmamıştır.

| Birleşme noktası | İlgili kişiler |
|---|---|
| LoginForm → DashboardForm | Mehmet Ali ve Batuhan |
| DashboardForm → ManagementForm | Batuhan ve Onur Kaan |
| DashboardForm → StatisticsForm | Batuhan ve Mehmet Ali |
| DashboardForm → MovementDialog | Batuhan |
| Ekranların veri gereksinimleri → SQL katmanı | İlgili ekran sahibi ve Hüseyin |
| Donanım mesajları → Dashboard/MovementDialog | Hüseyin ve Batuhan |

`RfidEntryTracking.csproj`, `Program.cs`, `RfidEntryTracking.slnx`, ortak veri modelleri ve servis sözleşmeleri, SQL şeması ve seri haberleşme sözleşmesindeki değişiklikler ekip koordinasyonu gerektirir. Dal ve PR düzeni için [contributing.md](contributing.md).

## 2. Ortak DTO ve servis sözleşmesi

| Sözleşme | Alanlar / çıktı |
|---|---|
| AuthSession | AccountId:int, Username:string, Role:Admin/Viewer |
| ScanKey | ReaderId:int, BootId:string, SequenceNo:long |
| CardScan | ScanKey, Uid:string, ReceivedAtUtc:DateTime |
| CardValidationResult | ScanId:long, Code, PersonId?:int, DisplayName?, PhotoRelativePath?, OpenSession? |
| MovementRequest | ScanId:long, Direction:IN/OUT, AccountId:int |
| MovementResult | Code, MovementId?:long, SessionId?:long, OccurredAtUtc?:DateTime |
| StatisticsFilter | OfficeId:int, PersonId?:int, StartUtc:DateTime, EndUtc:DateTime |
| StatisticsRow | PersonId, DisplayName, OfficeId, ClosedVisitCount, TotalSeconds:long, OpenVisitCount |

.NET Framework 4.8/C# proje sürümüne uygun normal class/enum kullanılır; nullable referans türü veya record gibi yeni sözdizimine varsayılan olarak güvenilmez. Tablodaki `?`, kavramsal opsiyonelliği anlatır.

Önerilen asenkron servis metotları:

```text
AuthService.LoginAsync(username, password) -> AuthSession / LoginError
CardService.ValidateScanAsync(cardScan) -> CardValidationResult
AttendanceService.RecordAsync(movementRequest) -> MovementResult
AttendanceService.CancelScanAsync(scanId, reason) -> void
CardService.AssignCardAsync(personId, uid, authSession) -> CardDto
StatisticsService.GetSummaryAsync(filter) -> List<StatisticsRow>
ExportService.WriteCsvAsync(rows, outputPath) -> ExportResult
SerialDeviceService.ConnectAsync(portName) -> DeviceInfo
SerialDeviceService.SetModeAsync(mode) -> ModeResult
SerialDeviceService.SendValidationAsync(scanKey, code, text) -> SendResult
SerialDeviceService.SendFinalAsync(scanKey, code, text) -> SendResult
```

AuthSession ve roller güvenilir uygulama oturumundan alınır; UI'dan gelen rastgele AccountId yetkilendirme kanıtı değildir. Repository'ler ortak transaction/connection alabilmeli; AttendanceService içindeki her repository ayrı transaction açamaz.

## 3. Seri protokol v1

### Taşıma

- 9600 baud, 8 veri biti, parity None, 1 stop bit, handshake None.
- Her mesaj ASCII ve LF (`\n`) ile biter; CRLF alındığında CR temizlenir.
- Alan ayracı `|`. Maksimum satır 256 bayt; taşan tampon LF'ye kadar atılır ve protokol hatası gösterilir.
- Metin alanı en çok 32 ASCII karakterdir; `|`, CR ve LF yasaktır. LCD için Türkçe karakter yerine ASCII kısa metin kullanılır.
- DataReceived bir mesaj sınırı değildir: veri tampona eklenir, yalnız tamamlanmış satırlar ayrıştırılır.
- Debug/boot çıktıları protokol değildir; tanınmayan satırlar veri olarak işlenmez. ESP açılışındaki farklı baud çıktısı SCAN kabul edilmez.

### Kimlik ve el sıkışma

Masaüstü bağlantı sonrası `HELLO|1` gönderir. Firmware şu yanıtı verir:

```text
READY|1|READER01|7A09D41BC283456F91A8C72E3105B6D4
```

Alanlar: protokol sürümü, DeviceCode, BootId. BootId her fiziksel yeniden başlangıçta yeni 128 bit nonce (32 hex) olarak oluşturulur; aynı boot içinde reconnect olduğunda korunur. Firmware sayaç taşmadan önce yeni boot oturumu üretmeli ve yeniden READY vermelidir. DB aynı olay anahtarını farklı UID ile alırsa reddeder.

READY sonrası cihaz PAUSED başlar. Masaüstü DeviceCode'u Readers ile eşleştirir, DB'yi kontrol eder ve modu seçer.

```text
MODE|ATTENDANCE
MODE_ACK|ATTENDANCE
MODE|ENROLLMENT
MODE_ACK|ENROLLMENT
MODE|PAUSED
MODE_ACK|PAUSED
```

MODE_ACK 2 saniyede alınmazsa okuma başlamaz. Masaüstü yalnız ilgili modda SCAN işler. Bu kontrol yalnız cihazın moduna bırakılmaz.

### Tarama ve karar mesajları

```text
SCAN|7A09D41BC283456F91A8C72E3105B6D4|42|04A10B2C
RESULT|7A09D41BC283456F91A8C72E3105B6D4|42|KNOWN|CARD_RECOGNIZED
FINAL|7A09D41BC283456F91A8C72E3105B6D4|42|IN_OK|ENTRY_RECORDED
ACK|7A09D41BC283456F91A8C72E3105B6D4|42|FINAL
```

| Mesaj | Yön | Anlam |
|---|---|---|
| SCAN | Cihaz → Windows | BootId, sayaç, UID |
| RESULT | Windows → cihaz | İlk kart doğrulama sonucu |
| FINAL | Windows → cihaz | Hareket veya enrollment işleminin nihai sonucu |
| ACK | Cihaz → Windows | RESULT veya FINAL fazının alındığı |
| PING / PONG | İki yön | Bağlantı canlılığı |

RESULT için ACK son alanı RESULT olur. Masaüstü tek seri yazma kuyruğu kullanır; 2 saniyede ACK gelmezse aynı mesajı en fazla iki kez yeniden gönderir. Firmware aynı mesajı tekrar aldığında yalnız ACK tekrarlar, LED gösterim süresini sürekli uzatmaz. FINAL alınmış olaya ait geç gelen RESULT yok sayılır ve ACK'lenir. Süresi dolmuş/başka boot'a ait yanıtlar yeni kartın LED durumunu değiştirmez.

### ResultCode tablosu

| Faz | Kod | Anlam / cihaz |
|---|---|---|
| RESULT | KNOWN | Kart/kişi/ofis uygun; 0.5 sn yeşil, sonra bekleme |
| RESULT | UNKNOWN_CARD | Kart yok; kırmızı, hareket yok |
| RESULT | INACTIVE_CARD | Kart pasif; kırmızı |
| RESULT | INACTIVE_PERSON | Kişi pasif; kırmızı |
| RESULT | OFFICE_DENIED | Ofis yetkisi yok; kırmızı |
| RESULT | BUSY | Başka işlem açık; mavi kısa uyarı |
| RESULT | ENROLL_READY | UID kayıt alanına alındı; mavi |
| RESULT | ERROR | Sorgu/iletişim hatası; kırmızı yanıp sönme |
| FINAL | IN_OK / OUT_OK | SQL commit başarılı; 1.5 sn yeşil |
| FINAL | CARD_SAVED | Kart ataması kaydedildi; yeşil |
| FINAL | CANCELLED / TIMEOUT | Hareket/kart ataması kaydedilmedi; mavi |
| FINAL | ALREADY_INSIDE / NO_OPEN_SESSION | İş kuralı reddi; kırmızı |
| FINAL | OTHER_OFFICE_OPEN | Başka ofiste açık ziyaret; kırmızı |
| FINAL | VALIDATION_CHANGED | Onay öncesi kart/kişi/yetki değişti; kırmızı |
| FINAL | CLOCK_ERROR / ERROR | Kayıt başarısız; kırmızı yanıp sönme |

RGB mavi hazır/bekleme anlamında önerilmiştir. Donanım ortak katot varsayımı firmware pin belgesiyle doğrulanır. LCD yokken tüm işlevler çalışır; ad/soyadın tamamı masaüstünde gösterilir, cihaza varsayılan olarak kişi adı gönderilmez.

### Süre ve tekrar yönetimi

- Firmware aynı kart anten üstünde tutulurken sürekli yeni SCAN üretmez. Kart en az 300 ms ayrıldıktan sonra yeniden okutma yeni olaydır; ek önerilen 2 sn debounce uygulanır.
- İlk RESULT 5 saniyede gelmezse aynı SCAN anahtarıyla en fazla iki tekrar yapılır. Her tekrarda yeni sayaç üretilmez.
- KNOWN sonrasında cihaz 20 saniye FINAL bekler; UI penceresi 15 saniyede zaman aşımına uğrar. Cihaz zaman aşımı DB hareketini geri almaz; DB gerçeği UI'da gösterilir.
- Enrollment modu en fazla 60 saniye açıktır. İlk UID alındıktan sonra yeni UID kabul edilmez; Kaydet/İptal beklenir. Bu faz için FINAL bekleme süresi 65 saniyedir.
- BUSY yeni olay için terminal reddir; otomatik tekrar başarıya çevrilmez. Kullanıcı yeniden kartı ayırıp okutmalıdır.
- Uygulama her 5 saniyede PING yollar; 15 saniye geçerli PONG/mesaj gelmezse offline. Firmware de host canlılığı kaybolduğunda PAUSED'a döner.
- MVP çevrimdışı SCAN kuyruğu tutmaz. Host olmadan UID tanıma veya hareket başarı sonucu üretmez.

## 4. Paralel geliştirme için birleşme sırası

1. Contracts enum/DTO adları, SQL şeması ve protokol v1 birlikte sabitlenir.
2. UI sahte ICardService/IStatisticsService ile çalışır; firmware örnek terminal komutlarıyla test edilir.
3. DB geliştiricisi repository ve migration teslim eder; UI doğrudan SQL'e bağlanmaz.
4. Serial geliştiricisi SCAN olayını gerçek cihazdan üretir; iş mantığına CardScan verir.
5. Entegrasyon sahibi Program.cs'te gerçek servisleri bağlar ve aşağıdaki senaryoları yürütür.
6. Protokol/şema/DTO değişikliği ayrı görevde tüm tüketicilere bildirilir; tek taraflı alan adı değiştirilmez.

## 5. Birleşim testleri

| Test | Kabul |
|---|---|
| SCAN iki DataReceived parçasıyla gelir | Tek geçerli olay |
| İki SCAN tek pakette gelir | İkisi ayrıştırılır; biri pending ise diğerine BUSY |
| Aynı SCAN tekrar gelir | Yeni diyalog ve ikinci kayıt yok |
| FINAL ACK kaybolur | Aynı FINAL yeniden gider; ikinci SQL yazımı yok |
| Kart masada sürekli tutulur | Sürekli pencere açılmaz |
| Kayıtlı kart, Giriş | Tek açık oturum + bir IN + IN_OK |
| Aynı kart tekrar Giriş | ALREADY_INSIDE, ikinci oturum yok |
| Çıkış | Aynı oturum kapanır, OUT_OK |
| İptal / 15 sn zaman aşımı | Hareket yok, scan sonlandırılmış |
| DB yok | Başarı mesajı yok, ERROR; kalıcılık iddiası yok |
| SQL commit oldu, kablo çekildi | Kayıt kalır; yeniden okutma çift giriş üretmez |
| Enrollment | UID alanına gelir; AttendanceSessions değişmez |
| Bilinmeyen reader/sürüm | İzleme engellenir |
| İki eşzamanlı hareket | UNIQUE + transaction kuralları korunur |
| Haftayı aşan ziyaret | İlgili aralığa kesişen süre sayılır |

## 6. Teslim raporu şablonu

```markdown
## Teslim
- İş paketi / sorumlu:
- Commit veya branch (varsa):
- Değişen dosyalar:
- Sağlanan DTO / servis / protokol sürümü:
- SQL migration sürümü:
- Yapılan iş / başka ekip üyesinden beklenen veri, metot veya mesaj:
- Çalıştırılan testler ve gerçek çıktılar:
- Donanımla doğrulananlar:
- Ortam ve sürümler (Visual Studio, .NET Framework 4.8, SQL Server, SSMS; [development.md](development.md) ile uyumlu mu / fark varsa):
- Doğrulanamayanlar / engeller:
- Diğer modülden beklenenler:
```

## 7. Kapsam sınırı

Bu doküman görev paylaşımını tanımlar; kişilere mesaj göndermez, görev atamaz ve repo üzerinde değişiklik yapmaz. PIN bağlantısı, gerçek firmware uyarlaması, SQL migration ve uygulama kodu ayrı implementasyon işleridir.
