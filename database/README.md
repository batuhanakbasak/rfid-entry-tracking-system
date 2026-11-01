# database

SQL Server veritabanı kaynaklarının yeri. Sorumlu: Hüseyin.

Durum: Başlangıç şema scripti vardır ([schema/001_initial_schema.sql](schema/001_initial_schema.sql)). Örnek veri (seed) ve migration henüz yoktur.

## Veritabanı

| Konu | Değer |
|---|---|
| Veritabanı adı | `RfidEntryTracking` |
| Collation | `Latin1_General_CI_AS` |
| Oluşturma | Script veritabanını **oluşturmaz**; veritabanı önceden elle açılır ([schema/README.md](schema/README.md)) |

Şema, bu repodaki modelden bilinçli olarak sadeleştirilmiştir. [../docs/database.md](../docs/database.md) daha geniş bir veri modeli önerir; kurulan şema onunla birebir aynı değildir.

## Teknoloji standardı

- Microsoft SQL Server 2022 Express — 16.x
- Yönetim: SQL Server Management Studio (SSMS) 22.11.3

Doğrulanmış yerel kurulum bilgileri ve kurulum sırası için [../docs/development.md](../docs/development.md).

## Klasörler

| Klasör | Amaç |
|---|---|
| [schema/](schema/README.md) | Başlangıç şema scriptleri |
| [seeds/](seeds/README.md) | Yalnızca geliştirme/test için, kişisel veri içermeyen örnek veriler |
| [migrations/](migrations/README.md) | Başlangıç şemasından sonraki sıralı SQL değişiklikleri |

## İlgili belgeler

- [../docs/database.md](../docs/database.md) — önerilen veri modeli
- [../docs/handoffs.md](../docs/handoffs.md) — teslim noktaları ve sözleşmeler
- [../docs/team.md](../docs/team.md) — görev dağılımı

SQL şemasındaki değişiklikler ekip koordinasyonu gerektirir ([../docs/contributing.md](../docs/contributing.md)).
