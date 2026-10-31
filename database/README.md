# database

SQL Server veritabanı kaynaklarının yeri. Sorumlu: Hüseyin.

Durum: Henüz SQL scripti yoktur. Veritabanı, tablo, kullanıcı veya örnek veri oluşturulmamıştır.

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
