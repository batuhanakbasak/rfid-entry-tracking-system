# Database — RFID Entry Tracking System

Durum: Önerilen MSSQL veri modeli. Bu dosya migration çalıştırmaz; SQL kurulum betiği değildir.

> **Not (güncel durum):** Bu belge ilk tasarım önerisidir; uygulanan sürüm şu tablolardan oluşur: SchemaVersions, Offices, Staff, Cards, Devices, Attendance, Admins ve (migration 003 ile) AttendanceAudit; güncel şema sürümü 4'tür (bkz. [../database/migrations/README.md](../database/migrations/README.md)). MovementDialog, Viewer rolü, ScanEvents/MovementEvents ve BootId/ACK protokolü gibi öğeler **uygulanmamıştır**. Gerçek durum için [handoffs.md](handoffs.md) ve `database/schema/001_initial_schema.sql` dosyasına bakın.


Motor ve araç standardı: Microsoft SQL Server 2022 Express (16.x), yönetim için SSMS 22.11.3. Kullanıcının bilgisayarında doğrulanmış yerel kurulum: instance `SQLEXPRESS` (`.\SQLEXPRESS`), Windows Authentication, motor sürümü 16.0.1000.6 RTM. Bu değerler diğer makinelerde doğrulanmış değildir. Uygulama veritabanı henüz oluşturulmamıştır. Ayrıntılar için [development.md](development.md).

## 1. El çiziminden ilişkisel modele geçiş

| El çizimindeki fikir | Önerilen model | Neden |
|---|---|---|
| Office.Users_id listesi | PersonOffices ilişki tablosu | Listeyi tek alanda tutmadan çoklu ofis ilişkisi |
| Users.card_id ve Card.user_id | Yalnız Cards.PersonId FK | Döngüsel referans ve iki ayrı doğruluk kaynağını önlemek |
| Card.Office_id | PersonOffices ve Readers.OfficeId | Kart sahibi yetkisi ile okuyucunun fiziksel ofisini ayırmak |
| entered: user, office, enter, leaving | AttendanceSessions | Açık/kapalı oturum ve süre hesabı |
| Kullanıcı adı/şifre | AppAccounts | Takip edilen personelden bağımsız operatör hesabı |

MVP'de bir kişinin birden fazla kartı olabilir. Aynı UID yalnızca tek karta aittir. Kart başka kişiye devredilmez; yanlış atama varsa kart pasiflenir ve veri düzeltme prosedürü planlanır. Devir gereksinimi gelirse CardAssignments geçmiş tablosu eklenir.

## 2. İlişkiler

```mermaid
erDiagram
    People ||--o{ Cards : owns
    People ||--o{ PersonOffices : authorized
    Offices ||--o{ PersonOffices : allows
    Offices ||--o{ Readers : contains
    Readers ||--o{ ScanEvents : produces
    Cards o|--o{ ScanEvents : resolves
    People ||--o{ AttendanceSessions : attends
    Offices ||--o{ AttendanceSessions : hosts
    AppAccounts ||--o{ MovementEvents : records
    ScanEvents ||--o| MovementEvents : yields
    AttendanceSessions ||--o{ MovementEvents : tracks
```

### Basit şema görünümü

El çizimindeki `Users` tablosu bu modelde `People` adını taşır. El çizimindeki `photo_path` (string) alanının karşılığı `People.PhotoRelativePath` alanıdır (NVARCHAR(260), NULL).

```mermaid
erDiagram
    People {
        int PersonId PK
        string PersonCode
        string FirstName
        string LastName
        string PhotoRelativePath "photo_path, NULL"
        bool IsActive
    }
    Cards {
        int CardId PK
        string Uid
        int PersonId FK
        bool IsActive
    }
    Offices {
        int OfficeId PK
        string OfficeCode
        string Name
    }
    PersonOffices {
        int PersonId PK, FK
        int OfficeId PK, FK
        bool IsActive
    }
    Readers {
        int ReaderId PK
        string DeviceCode
        int OfficeId FK
    }
    AttendanceSessions {
        long SessionId PK
        int PersonId FK
        int OfficeId FK
        datetime EnteredAtUtc
        datetime LeftAtUtc "NULL = açık"
    }
    People ||--o{ Cards : owns
    People ||--o{ PersonOffices : authorized
    Offices ||--o{ PersonOffices : allows
    Offices ||--o{ Readers : contains
    People ||--o{ AttendanceSessions : attends
    Offices ||--o{ AttendanceSessions : hosts
```

Bu görünüm okunabilirlik için yalnızca ana tabloları ve temel alanları gösterir; ScanEvents, MovementEvents ve AppAccounts yukarıdaki ilişki diyagramında ve Bölüm 4'te yer alır. Tam alan listesi Bölüm 4'tedir.

## 3. Ortak kurallar

- Kimlikler aksi belirtilmedikçe INT IDENTITY PRIMARY KEY; büyük olay tabloları BIGINT IDENTITY.
- Metinler NVARCHAR, UID ve protokol kodları VARCHAR. Nullable alanlar açıkça belirtilmiştir.
- Tarihler UTC, DATETIME2(3); adlarında Utc son eki kullanılır. Varsayılan SQL zamanı SYSUTCDATETIME().
- İş kuralı enum değerleri CHECK constraint ile kısıtlanır; serbest metin yazılmaz.
- People, Cards, Offices ve hesaplarda fiziksel silme yerine IsActive kullanılır. Tarihsel FK'lerde cascade delete yoktur.
- INSERT/UPDATE parametreli sorgularla yapılır. DTO değerleri SQL'e string birleştirerek eklenmez.
- Kişi adı/fotoğrafı değişince geçmiş listesi güncel profili gösterir. Tarihsel isim anlık görüntüsü MVP kapsamı dışında.

## 4. Tablolar

### Offices

| Alan | Tip / kısıt | Açıklama |
|---|---|---|
| OfficeId | INT PK | Ofis kimliği |
| OfficeCode | VARCHAR(32), UNIQUE | Kısa sabit kod |
| Name | NVARCHAR(120), NOT NULL | Ofis adı |
| TimeZoneId | NVARCHAR(100), NOT NULL | Windows zaman dilimi kimliği |
| IsActive | BIT, default 1 | Kullanılabilirlik |

### People

| Alan | Tip / kısıt | Açıklama |
|---|---|---|
| PersonId | INT PK | Kişi kimliği |
| PersonCode | VARCHAR(32), UNIQUE | Öğrenci/personel kodu |
| FirstName | NVARCHAR(80), NOT NULL | Ad |
| LastName | NVARCHAR(80), NOT NULL | Soyad |
| PhotoRelativePath | NVARCHAR(260), NULL | Yönetilen fotoğraf klasörüne göre yol (el çizimindeki `photo_path`, string) |
| IsActive | BIT, default 1 | Kişi aktif mi? |
| CreatedAtUtc | DATETIME2(3) | Oluşturma |
| RowVersion | ROWVERSION | Yönetim ekranında eşzamanlı düzenleme kontrolü |

Fotoğraflar öneri olarak `%LocalAppData%/RFIDEntryTracking/photos/` altında tutulur; DB'ye mutlak bilgisayar yolu yazılmaz. Dosya adı uygulama tarafından üretilir, dışarıdan alınan dosya adı doğrudan kullanılmaz. DB ve fotoğraf klasörü birlikte yedeklenir. Fotoğraf yoksa varsayılan avatar kullanılır.

### Cards

| Alan | Tip / kısıt | Açıklama |
|---|---|---|
| CardId | INT PK | Dahili kimlik |
| Uid | VARCHAR(20), UNIQUE, NOT NULL | Büyük harf, boşluksuz hex |
| PersonId | INT FK People, NOT NULL | Kart sahibi |
| IsActive | BIT, default 1 | Kart etkinliği |
| AssignedAtUtc | DATETIME2(3) | Atama zamanı |

Geçerli UID uzunluğu 8, 14 veya 20 hex karakterdir (4/7/10 bayt). Başındaki sıfırlar korunur. Hex doğrulaması servis katmanında, uzunluk ve büyük harf kontrolü DB kısıtlarıyla da uygulanır. VARCHAR karşılaştırma/collation davranışı migration'da açıkça seçilir.

### PersonOffices

| Alan | Tip / kısıt | Açıklama |
|---|---|---|
| PersonId | INT FK People, birleşik PK | Kişi |
| OfficeId | INT FK Offices, birleşik PK | İzinli ofis |
| IsActive | BIT, default 1 | İzin etkinliği |

Aynı kişi–ofis çifti tek satırdır. Yetki kaldırıldığında satır silinmez, pasiflenir.

### Readers

| Alan | Tip / kısıt | Açıklama |
|---|---|---|
| ReaderId | INT PK | Okuyucu |
| DeviceCode | VARCHAR(32), UNIQUE | Firmware DEVICE_ID ile eşleşir |
| OfficeId | INT FK Offices | Cihazın bağlı olduğu ofis |
| Name | NVARCHAR(80) | Görünen ad |
| IsActive | BIT, default 1 | Etkinlik |

COM3 gibi port adları bilgisayara özgüdür, Reader kimliği yerine kullanılmaz. Port seçimi yerel ayardır. UI'da seçilen ofis Readers.OfficeId ile aynı olmalı; okuyucu başka ofise açık oturum yokken yönetimden taşınabilir. Geçmiş ScanEvents.OfficeIdSnapshot korunur.

### AppAccounts

| Alan | Tip / kısıt | Açıklama |
|---|---|---|
| AccountId | INT PK | Uygulama operatörü |
| Username | NVARCHAR(64), UNIQUE | Normalize edilmiş kullanıcı adı |
| PasswordHash | VARBINARY(256) | Parola türevinin baytları |
| PasswordSalt | VARBINARY(64) | Hesaba özgü rastgele salt |
| PasswordAlgorithm | VARCHAR(32) | Seçilen doğrulanmış algoritma kodu |
| PasswordWorkFactor | INT, > 0 | Algoritmaya uygun maliyet parametresi |
| Role | VARCHAR(16), CHECK Admin/Viewer | Uygulama yetkisi |
| IsActive | BIT, default 1 | Hesap etkinliği |
| CreatedAtUtc | DATETIME2(3) | Oluşturma |

Parola hash ayrıntıları implementasyon öncesi seçilecek; özel kriptografi tasarlanmaz. AppAccounts, donanımdan okunan kişilerle otomatik eşleştirilmez. İlk admin güvenli yerel kurulumla oluşturulur.

### ScanEvents

Bir fiziksel okuma/protokol olayı için tek satır. Başarılı, reddedilmiş ve iptal edilmiş okumaları izler.

| Alan | Tip / kısıt | Açıklama |
|---|---|---|
| ScanId | BIGINT PK | Olay |
| ReaderId | INT FK Readers | Kaynak cihaz |
| OfficeIdSnapshot | INT FK Offices | Okuma anındaki ofis |
| BootId | CHAR(32) | Firmware başlangıcına özgü hex nonce |
| SequenceNo | BIGINT, CHECK 0..4294967295 | Firmware sayaç değeri |
| Uid | VARCHAR(20) | Gelen normalize UID |
| CardId | INT FK Cards, NULL | Biliniyorsa kart |
| ReceivedAtUtc | DATETIME2(3) | Masaüstünün aldığı zaman |
| Status | VARCHAR(24) | Aşağıdaki durumlar |
| FinalizedAtUtc | DATETIME2(3), NULL | Sonuç zamanı |

UNIQUE(ReaderId, BootId, SequenceNo). Aynı anahtar farklı UID ile gelirse protokol hatasıdır; yeni hareket oluşturulmaz.

Status: PENDING, RECORDED, REJECTED, CANCELLED, EXPIRED, ENROLLMENT. Reddin ayrıntısı ResultCode VARCHAR(32) nullable alanda saklanır. Aynı olaya ait son yanıtın tekrar üretilebilmesi için ResultMessage NVARCHAR(80) nullable eklenir.

DB erişilemiyorsa ScanEvents dahil hiçbir kaydın kalıcılığı garanti edilmez. UI bunu açıkça gösterir, firmware ERROR alır. Geçmiş tamamlanmamış PENDING kayıtlar açılışta EXPIRED yapılır; otomatik hareket oluşturulmaz.

### AttendanceSessions

| Alan | Tip / kısıt | Açıklama |
|---|---|---|
| SessionId | BIGINT PK | Bir kişinin bir ofisteki ziyareti |
| PersonId | INT FK People | Kişi |
| OfficeId | INT FK Offices | Ofis |
| EnteredAtUtc | DATETIME2(3), NOT NULL | Kaydedilen giriş |
| LeftAtUtc | DATETIME2(3), NULL | NULL = açık oturum |

CHECK(LeftAtUtc IS NULL OR LeftAtUtc >= EnteredAtUtc).
MVP'de bir kişi sistem genelinde aynı anda tek açık oturuma sahip olabilir. Başka ofise giriş için önce mevcut oturum kapatılır.

```sql
CREATE UNIQUE INDEX UX_AttendanceSessions_OpenPerson
ON dbo.AttendanceSessions(PersonId)
WHERE LeftAtUtc IS NULL;
```

Bu örnek, tablonun oluşturulmasından sonra kullanılacak bir kısıt örneğidir; tam migration değildir.

### MovementEvents

Yalnızca transaction ile başarıyla kaydedilmiş giriş/çıkışlar.

| Alan | Tip / kısıt | Açıklama |
|---|---|---|
| MovementId | BIGINT PK | Hareket |
| ScanId | BIGINT FK ScanEvents, UNIQUE | Aynı tarama iki hareket oluşturamaz |
| SessionId | BIGINT FK AttendanceSessions | Ziyaret |
| Direction | VARCHAR(3), CHECK IN/OUT | Operatör seçimi |
| OccurredAtUtc | DATETIME2(3) | Onaylanıp kaydedilen hareket zamanı |
| RecordedByAccountId | INT FK AppAccounts | İşlemi yapan operatör |

Session.PersonId ile Scan.Card.PersonId ve ofis eşleşmesi AttendanceService içinde aynı transaction'da doğrulanır. FK tek başına bu çapraz eşitliği sağlamaz.

## 5. Transaction ve tekrar kuralları

1. ScanEvents, protokol olayını UNIQUE anahtarla bir kez oluşturur. Tekrar ise mevcut sonuç döner.
2. Onay sırasında transaction açılır. Aynı PersonId için kilitlenen People satırı (`UPDLOCK, HOLDLOCK`) üzerinden o kişiye ait işlemler sıralanır. Tüm hareket yazıcıları bu yolu kullanmalıdır.
3. ScanEvents satırı kilitlenir; hâlâ PENDING olduğu, operatör rolü, kart, kişi, okuyucu ve ofis yetkisi yeniden kontrol edilir.
4. IN: açık oturum yoksa AttendanceSessions eklenir. Varsa ALREADY_INSIDE veya OTHER_OFFICE_OPEN döner.
5. OUT: aynı ofiste açık oturum varsa LeftAtUtc güncellenir. Yoksa NO_OPEN_SESSION veya OTHER_OFFICE_OPEN döner.
6. Tek SQL zamanı alınır; oturum ve MovementEvents aynı zaman değerini kullanır. Saat girişin önüne düşmüşse CLOCK_ERROR ile kayıt reddedilir.
7. MovementEvents eklenir, ScanEvents RECORDED olur, transaction commit edilir. Hata varsa tüm hareket değişiklikleri rollback edilir; uygun durumda ScanEvents ayrıca reddedilmiş olarak sonlandırılır.
8. Sonuç cihaza/UI'a commit'ten sonra bildirilir. Commit sonrası seri yanıt kaybolursa DB hareketi geri alınmaz; aynı scan tekrarına aynı sonuç gönderilir.

## 6. İndeksler

- Cards.Uid UNIQUE.
- PersonOffices(PersonId, OfficeId) PK.
- ScanEvents(ReaderId, BootId, SequenceNo) UNIQUE.
- MovementEvents.ScanId UNIQUE.
- AttendanceSessions.PersonId üzerinde yalnız açık oturumları kapsayan UNIQUE filtered index.
- AttendanceSessions(OfficeId, EnteredAtUtc) INCLUDE(PersonId, LeftAtUtc).
- MovementEvents(OccurredAtUtc) INCLUDE(SessionId, Direction).
- ScanEvents(ReceivedAtUtc) INCLUDE(ReaderId, Uid, Status).

## 7. Haftalık süre hesabı

Önceki hafta = ofisin zaman diliminde önceki Pazartesi 00:00 dahil, bu Pazartesi 00:00 hariç. Sınırlar yerel takvimde hesaplanır ve ayrı ayrı UTC'ye dönüştürülür; yaz/kış saati farkı hesaba katılır.

Bir kapalı oturum için rapora katkı:

`max(0, min(LeftAtUtc, EndUtc) - max(EnteredAtUtc, StartUtc))`

Yalnız aralığa kesişen kapalı oturumlar toplanır. Sınırı aşan ziyaret yalnız ilgili kısmıyla sayılır. Kişi ve ofis bazında saniye toplanır, saat = toplam saniye / 3600.0; yuvarlama yalnız gösterimde yapılır.

Açık oturumlar tamamlanan süre toplamına katılmaz; raporda ayrı 'çıkışı eksik' uyarısı ve sayı olarak gösterilir. Bu tercih bilinçli olarak eksik süreyi görünür tutar. İleride açık oturum süresi istenirse 'geçici süre' ayrı ölçü olur. Rapor adlandırması 'ofiste kayıtlı bulunma süresi'dir; otomatik olarak çalışma/maaş süresi sayılmaz.

## 8. Kabul senaryoları

| Senaryo | Beklenen |
|---|---|
| Aynı UID ikinci kişiye atanır | UNIQUE ihlali, anlaşılır uyarı |
| Aynı kişi için eşzamanlı iki IN | Bir açık oturum, tek başarılı giriş |
| Aynı scan iki kez onaylanır | Tek MovementEvents |
| OUT ama açık ziyaret yok | NO_OPEN_SESSION |
| Giriş Pazar 23:00, çıkış Pazartesi 01:00 | Her haftaya yalnız kendi kesişimi |
| Personel pasiflenir | Yeni işlem reddedilir, eski rapor korunur |
| DB hatası transaction ortasında | Kısmi oturum/hareket kalmaz |
| Uygulama kapanırken PENDING var | Sonraki açılışta EXPIRED; hareket yok |

## 9. Kaynaklar

- https://learn.microsoft.com/en-us/sql/relational-databases/indexes/create-filtered-indexes
- https://learn.microsoft.com/en-us/sql/t-sql/statements/create-index-transact-sql
