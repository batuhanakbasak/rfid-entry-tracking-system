# Test sonuçları

Son çalıştırma: 2026-12-27. Araç: `vstest.console.exe` (MSTest v1), Debug ve Release çıktıları ayrı ayrı çalıştırıldı.

| Yapılandırma | Toplam | Geçti | Başarısız | Atlanan |
|---|---|---|---|---|
| Debug | 79 | 79 | 0 | 0 |
| Release | 79 | 79 | 0 | 0 |

Testler gerçek bir SQL Server Express üzerinde, ayrı bir deneme veritabanında (`RfidEntryTracking_Test`, `database/` scriptleri 001–004 ile kurulur) çalıştırıldı; gerçek `RfidEntryTracking` veritabanına dokunulmadı.

## Kapsam

| Test sınıfı | Konu | Test sayısı |
|---|---|---|
| AttendanceTests | Giriş/çıkış, 10 sn tekrar koruması, otomatik çıkış, manuel çıkış ve audit | 12 |
| CardServiceTests | Kart doğrulama, komut eşlemesi, DB hatası | 5 |
| ChangePasswordTests | Şifre değiştirme kuralları, hash/salt, log'da şifre olmaması | 9 |
| EnrollmentTests | Kart ekleme modu: zaman aşımı, ilk kart, sekme/form kapanışı | 10 |
| HistoryTests | History sorguları, filtreler, gruplama, sınır | 11 |
| LoggerTests | Dosya log'u, şifre maskeleme | 4 |
| ManualEntryTests | Manuel giriş kuralları, çakışma, audit | 10 |
| ParserTests | Seri mesaj ayrıştırma, UID doğrulama | 9 |
| StatisticsTests | Doğrulanmış/eksik/içeride süreleri, CSV | 9 |

## Tek tek sonuçlar

### AttendanceTests

- AutoCheckout_ClosesVisitsOlderThan24Hours_AsAuto: geçti
- AutoCheckout_LeavesRecentVisitsAlone: geçti
- CorrectingAutoOutVisit_KeepsTheOldValueInTheAudit: geçti
- FirstTap_OpensVisit_SecondTapAfterDelay_ClosesIt: geçti
- InactiveAndUnknownCards_WriteNothing: geçti
- ManualClose_ClosesOpenVisit_MarksManual_AndWritesAudit: geçti
- ManualClose_RejectsInvalidTimes_AndVisitsThatAreAlreadyFinal: geçti
- OpenVisitCounts_ForDeactivationWarnings: geçti
- RepeatedTap_WithinTenSeconds_IsIgnored: geçti
- SecondCardOfTheSamePerson_IsTreatedAsTheSamePerson: geçti
- TapAfterAutoCheckout_StartsAFreshVisit: geçti
- TwoOpenVisitsForOnePerson_AreImpossible: geçti

### CardServiceTests

- CommandFor_MapsResultsToDeviceCommands: geçti
- Verify_ActiveCard_IsKnown: geçti
- Verify_DatabaseDown_IsErrorNotException: geçti
- Verify_InactiveCardOrStaff_IsInactive: geçti
- Verify_UnregisteredCard_IsUnknown: geçti

### ChangePasswordTests

- ConcurrentChange_IsNotOverwritten: geçti
- DatabaseDown_IsReported_NotThrown: geçti
- EverySavedPassword_GetsItsOwnSalt: geçti
- InactiveOrMissingAccount_IsRefused: geçti
- InvalidInput_IsRejected_BeforeAnythingIsStored: geçti
- MinimumLength_IsEightCharacters: geçti
- Passwords_NeverAppearInTheLog: geçti
- Success_StoresNewHashAndSalt_AndOldPasswordStopsWorking: geçti
- WrongCurrentPassword_ChangesNothing: geçti

### EnrollmentTests

- AfterEnrollmentEnds_TapsAreRecordedAgain: geçti
- ClosingTheForm_EndsEnrollment: geçti
- DatabaseDown_ScanIsReportedAsError_AndNothingCrashes: geçti
- EndEnrollment_ReturnsToAttendance: geçti
- Enrollment_DeliversOnlyTheFirstCard: geçti
- Enrollment_TimesOut_AndFallsBackToAttendance: geçti
- PressingReadCardAgain_StartsANewSession_AcceptingANewCard: geçti
- StaleTimer_DoesNotCancelANewerSession: geçti
- SwitchingTab_EndsEnrollment: geçti
- TapDuringEnrollment_NeverCreatesAttendance: geçti

### HistoryTests

- CorrectionInReview_ShowsUpInHistory: geçti
- DatabaseDown_ReturnsAMessage_InsteadOfThrowing: geçti
- DefaultRange_ShowsOnlyTodaysVisits: geçti
- ExitTypes_AreMappedAndFiltered: geçti
- Grouping_OfNothing_IsEmpty: geçti
- NameSearch_IsPartial_CaseInsensitive_AndTreatsWildcardsAsText: geçti
- NewestFirst_AndGroupedByDay: geçti
- OfficeFilter_ReturnsOnlyThatOffice: geçti
- OpenVisit_ShowsTimeSoFar_AndHistoryIsReadOnly: geçti
- Panel_ListsRecords_AndMarksUnverifiedVisits: geçti
- TooManyRows_AreCappedAndFlagged: geçti

### LoggerTests

- Error_WritesDateClassAndDescription: geçti
- Messages_StayOnOneLine: geçti
- Passwords_AreMasked: geçti
- UnwritableFolder_NeverThrows: geçti

### ManualEntryTests

- EntryOnly_OpensAVisit_AndAuditsIt: geçti
- EntryWithExit_IsACompleteManualVisit: geçti
- History_MarksManualEntries: geçti
- History_StillWorks_WhenMigration004IsMissing: geçti
- InactiveStaffOrOffice_IsRejected: geçti
- InvalidTimes_AreRejected_AndNothingIsWritten: geçti
- LaterCardTap_ClosesTheManualVisit: geçti
- OverlapWithAnotherVisit_IsRejected: geçti
- StaffList_HasOnlyActivePeople: geçti
- Statistics_CountManualVisitWithExitAsVerified: geçti

### ParserTests

- Feed_AcceptsLfCrLfAndCr: geçti
- Feed_GarbageWithoutLineEnd_IsDroppedAndParserRecovers: geçti
- Feed_SplitMessage_ProducesOneLine: geçti
- Feed_TwoMessagesInOneChunk_ProducesTwoLines: geçti
- IsAllowedCommand_OnlyTheProtocolCommands: geçti
- IsValidUid_OnlyUppercaseHexOfAllowedLength: geçti
- Reset_DiscardsIncompleteLine: geçti
- TryParseScan_InvalidInput_IsRejected: geçti
- TryParseScan_ValidUids: geçti

### StatisticsTests

- AutoOut_IsIncomplete_AndNotCountedAsWorkTime: geçti
- ClosedByCardTap_IsVerifiedWorkTime: geçti
- Csv_NeutralisesSpreadsheetFormulasAndQuotes: geçti
- Csv_UsesTheNewColumnsAndComma: geçti
- Details_CarryTheKind: geçti
- DurationFormat_HoursAndMinutes: geçti
- ManualCorrection_CountsAsVerified: geçti
- OpenVisit_ShowsElapsedTimeSeparately: geçti
- VisitsAreClippedToTheSelectedRange: geçti

## Veritabanı kurulum doğrulaması (2026-12-27)

Gerçek `RfidEntryTracking` veritabanına **dokunulmadı**; tüm denemeler ayrı geçici veritabanlarında yapıldı ve sonra silindi.

- **Yedek:** Gerçek veritabanının tam yedeği alındı (`COPY_ONLY, CHECKSUM`) ve `RESTORE VERIFYONLY ... WITH CHECKSUM` ile doğrulandı ("The backup set on file 1 is valid"). Yedek yeni bir veritabanına geri yüklendi; tablo satır sayıları ve içerik sağlama toplamları kaynakla aynı çıktı.
- **Migration 003 ve 004, gerçek verinin geri yüklenmiş kopyasında:** 003 → 004 uygulandı, ardından ikisi birkaç kez tekrar çalıştırıldı. Her adımdan sonra tüm tabloların (Offices, Staff, Cards, Devices, Attendance, Admins, SchemaVersions) sağlama toplamları ve satır sayıları aynı kaldı; `SchemaVersions` 1–4. Ek olarak elle eklenen bir `AttendanceAudit` satırı ve `Attendance.Note/EnteredManually` değerleri tekrar çalıştırmadan sonra korundu.
- **`database/setup_database.ps1`:** sıfırdan kurulum (4 adım + yönetici); aynı komutun tekrarı (hiçbir şey uygulanmadı, yönetici değişmedi); eksik migration'lı mevcut veritabanı: onaysız çalıştırma iptal edilir ve veri değişmez, `-Yes` ile yalnızca 003 ve 004 uygulanır, yönetici sağlama toplamı değişmez; ulaşılamayan sunucu, bulunamayan sqlcmd, etkileşimsiz çalıştırmada yönetici bilgisi verilmemesi (çıkış kodu 2), geçersiz kullanıcı adı / kısa şifre; `-UseDevAdmin -IncludeDemoData`; demo verinin varsayılan olarak eklenmemesi. Script'in oluşturduğu yöneticinin hash'i uygulamanın kendi `PasswordHasher.Verify` metoduyla doğrulandı (doğru şifre kabul, yanlış şifre ret).
- **Uygulamanın şema kontrolü (`SchemaCheck`):** sürüm 2 veritabanında uyarı üretir ve log'a yazar; şeması hiç kurulmamış boş veritabanında "not set up" uyarısı verir; sürüm 4'te uyarı vermez; ulaşılamayan veritabanında uyarı vermez (Login ekranı bildirir).
- Bu denemelerde bir hata bulundu ve düzeltildi: etkileşimsiz çalıştırmada onay sorusu boş cevapla geçiliyordu (script şimdi iptal ediyor); şema kontrolü, `SchemaVersions` tablosu hiç olmayan veritabanında hata veriyordu (şimdi iki ayrı sorgu).

## Yapılmayanlar

- Gerçek okuyucu ve LED davranışı (donanım) otomatik testlerle sınanmadı; elle denenmelidir.
- Arayüz otomatik tıklama testiyle sınanmadı; ekranlar yalnızca bir kez görüntüye çevrilip gözle kontrol edildi.
- Başka bir Windows bilgisayarda kurulum denenmedi.
- Migration 003 ve 004 gerçek `RfidEntryTracking` veritabanına uygulanmadı (kullanıcı onayı bekleniyor).
- `setup_database.ps1` ve şema kontrolü başka bir fiziksel bilgisayarda, başka bir Windows kullanıcısıyla ve farklı bir SQL Server sürümüyle denenmedi; bu doğrulamalar elle yapılmış deneme senaryolarıdır, otomatik test projesi değildir.

## Not

Test projesi (`RfidEntryTracking.Tests`) sunum öncesinde depodan ve çözümden kaldırıldı; bu belge son başarılı sonucu saklar. Test kaynakları hiç commit edilmediği için git geçmişinde yoktur; kaldırılmadan önce depo dışına `C:/Users/batuh/rfid-tests-backup-20261227.zip` olarak yedeklendi (istenirse silinebilir).
