# database/migrations

`schema/001_initial_schema.sql` sonrası sıralı, geriye uyumlu ve tekrar çalıştırılabilir (idempotent) değişiklikler. Sırayla uygulanır; her biri `SchemaVersions` tablosuna kayıt düşer.

| Dosya | İçerik |
|---|---|
| [002_attendance_leave_reason.sql](002_attendance_leave_reason.sql) | `Attendance.LeftReason` (`scan`/`auto`) |
| [003_attendance_manual_audit.sql](003_attendance_manual_audit.sql) | `Attendance.Note`, `ClosedByAdminId`, `LeftReason='manual'`, `AttendanceAudit` tablosu |
| [004_attendance_manual_entry.sql](004_attendance_manual_entry.sql) | `Attendance.EnteredManually`, audit eylemi `manual_entry` (manuel giriş) |

Uygulama:

```text
sqlcmd -S .\SQLEXPRESS -d RfidEntryTracking -E -C -I -b -i database\migrations\003_attendance_manual_audit.sql
sqlcmd -S .\SQLEXPRESS -d RfidEntryTracking -E -C -I -b -i database\migrations_attendance_manual_entry.sql
```

`setup_database.ps1` bu dosyaları `SchemaVersions` kaydına bakarak doğru sırayla uygular; elle çalıştırırken `-I` ve `-b` bayrakları zorunludur. Uygulama açılışta gerekli sürümü (şu an 4) kontrol eder; yeni migration eklenirse `Data\SchemaCheck.RequiredVersion` değeri de artırılmalıdır.

Hiçbir tablo silinmez, mevcut kayıtlar değişmez. Migration 003 uygulanmadan Dashboard'daki "içerideki kişiler" listesi çalışır, ancak **manuel çıkış ve Management > Review sekmesi** için 003, **manuel giriş (Add Entry)** için 003 + 004 gerekir. History 004 olmadan da çalışır (giriş tipi o durumda RFID görünür).
