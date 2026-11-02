# database/seeds

Yalnızca geliştirme ve test için kullanılacak örnek veriler. Bu klasördeki veriler kişisel veri içermemelidir ve **gerçek / canlı bir veritabanında çalıştırılmaz**.

| Dosya | İçerik |
|---|---|
| [001_dev_admin.sql](001_dev_admin.sql) | Uygulamaya giriş için tek bir test admini |

## Test admini

Uygulama içinde bir özelliği denerken Login ekranında bu hesap kullanılır. Bu bir **uygulama hesabıdır** (`Admins` tablosunda bir satır), SQL Server girişi değildir.

| Alan | Değer |
|---|---|
| Kullanıcı adı | `test_admin` |
| Şifre | `TestAdmin123!` |

Bu şifre bilerek herkese açık, uydurma bir geliştirme şifresidir. Gerçek bir şifre değildir ve gerçek bir ortamda kullanılmamalıdır.

Veritabanında şifre değil yalnızca hash saklanır:

| Alan | Değer |
|---|---|
| `PasswordAlgorithm` | `PBKDF2-SHA256` |
| `PasswordWorkFactor` | `600000` (iterasyon sayısı) |
| `PasswordSalt` | 16 bayt |
| `PasswordHash` | 32 bayt |

Giriş kodu şifreyi aynı algoritma ve parametrelerle hash'leyip karşılaştırmalıdır. Hash yalnızca bu parametrelerle üretilirse eşleşir.

## Çalıştırma

Önce `schema/001_initial_schema.sql` uygulanmış olmalıdır (aksi halde `Admins` tablosu yoktur). Sonra, `RfidEntryTracking` veritabanına karşı:

- **SSMS:** dosyayı aç, veritabanı olarak `RfidEntryTracking` seçili olsun, çalıştır.
- **sqlcmd:** `sqlcmd -S .\SQLEXPRESS -d RfidEntryTracking -I -b -i 001_dev_admin.sql`

Script tekrar çalıştırılabilir; `test_admin` zaten varsa hiçbir şey yapmaz. Kontrol: `SELECT Username, PasswordAlgorithm FROM dbo.Admins;`

## Neler denendi

Hash'in `TestAdmin123!` şifresine ait olduğu PBKDF2-SHA256 ile elle hesaplanarak doğrulanmıştır. Docker'daki SQL Server 2022 Express'te satır eklendi ve alan uzunlukları doğru çıktı. **Denenmedi:** uygulamanın Login koduyla gerçek bir giriş (Login henüz yazılmadı) ve Windows'ta SQL Server Express.

## Dikkat

Repoya varsayılan parola konmaması ekip belgelerinde yazılı bir kuraldır ([../../docs/architecture.md](../../docs/architecture.md)). Bu dosya o kuralın bilinçli bir istisnasıdır: yalnızca geliştirme amaçlı, herkese açık ve uydurma bir hesap. Gerçek bir yönetici hesabı bu klasöre **asla** konmaz.
