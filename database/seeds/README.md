# database/seeds

Yalnızca geliştirme ve test için kullanılacak örnek veriler. Bu klasördeki veriler kişisel veri içermemelidir ve **gerçek / canlı bir veritabanında çalıştırılmaz**.

| Dosya | İçerik |
|---|---|
| [001_dev_admin.sql](001_dev_admin.sql) | Uygulamaya giriş için tek bir test admini |
| [002_demo_data.sql](002_demo_data.sql) | Sunum için demo veri (3 `Demo ...` ofisi, 8 personel, `DE0000xx` kartları, ~6 günlük geçmiş, 2 AUTO_OUT, 1 manuel düzeltme, 3 içeride kişi) |
| [003_demo_data_cleanup.sql](003_demo_data_cleanup.sql) | Yalnızca demo satırlarını siler |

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

Hash'in `TestAdmin123!` şifresine ait olduğu PBKDF2-SHA256 ile elle hesaplanarak doğrulanmıştır; uygulama Login koduyla giriş yapılabilir. `setup_database.ps1 -UseDevAdmin` bu seed'i çalıştırır; `-UseDevAdmin` olmadan script kendi yöneticini oluşturur.

## Dikkat

Repoya varsayılan parola konmaması ekip belgelerinde yazılı bir kuraldır ([../../docs/architecture.md](../../docs/architecture.md)). Bu dosya o kuralın bilinçli bir istisnasıdır: yalnızca geliştirme amaçlı, herkese açık ve uydurma bir hesap. Gerçek bir yönetici hesabı bu klasöre **asla** konmaz.

## Demo verisi

`002_demo_data.sql` migration 003'ten sonra çalıştırılır, tekrar çalıştırılabilir ve **mevcut gerçek kayıtlara dokunmaz** (yalnızca `Demo ` ile başlayan ofisler ve `DE` kartları ekler). Sunum sonrası `003_demo_data_cleanup.sql` yalnızca bu demo satırlarını kaldırır.

```text
sqlcmd -S .\SQLEXPRESS -d RfidEntryTracking -E -C -I -b -i database\seeds\002_demo_data.sql
```

Geçici bir veritabanında denendi: 3 ofis, 8 personel, 8 kart; tekrar çalıştırma ve temizleme beklendiği gibi. Gerçek `RfidEntryTracking` veritabanında çalıştırılmadı.
