# RFID Entry Tracking System

RFID kartlarıyla ofis giriş/çıkışlarını izlemeyi hedefleyen bir Windows Forms masaüstü uygulaması. Planlanan akışta ESP8266 tabanlı okuyucu kart UID bilgisini USB seri port üzerinden gönderir, uygulama SQL Server üzerinden kişiyi doğrular ve operatör giriş/çıkışı kaydeder.

> **Durum:** Çalışan uygulama: giriş, Dashboard (içerideki kişiler, manuel çıkış), Management, Statistics, seri port ile otomatik giriş/çıkış. Kurulum: [docs/setup.md](docs/setup.md), sunum akışı: [docs/demo.md](docs/demo.md).

## Teknoloji ve ekip standardı

| Konu | Standart |
|---|---|
| Dil | C# |
| Arayüz | Windows Forms (WinForms) |
| Hedef framework | .NET Framework 4.8 |
| IDE | Visual Studio Community 2026 |
| Veritabanı | Microsoft SQL Server 2022 Express — 16.x |
| Yönetim uygulaması | SQL Server Management Studio (SSMS) 22.11.3 |
| Proje ve namespace | RfidEntryTracking |
| Sürüm kontrolü | Git ve GitHub |
| Donanım | ESP8266 NodeMCU, MFRC522/RC522, RGB LED |
| Bilgisayar–cihaz bağlantısı | USB seri port |

### Doğrulanmış yerel sürümler

Geliştiricinin kendi bilgisayarında görülen değerler (diğer makinelerde doğrulanmış değildir): Visual Studio Community 2026 18.11.0, SQL Server 2022 Express 16.0.1000.6 RTM (`.\SQLEXPRESS`, Windows Authentication), SSMS 22.11.3. Ayrıntılar için [docs/development.md](docs/development.md).

## Mevcut uygulama durumu

Uygulanmış olan:

- `RfidEntryTracking.slnx` çözümü ve .NET Framework 4.8 hedefli WinForms projesi.
- Çalışan uygulama: giriş, Dashboard, Management (ofis/personel/kart), Statistics (grafik ve CSV), seri port ile RFID okuma ve otomatik giriş/çıkış. Arayüz İngilizcedir.
- `Program.cs` uygulamayı `LoginForm` ile başlatır.

Ekranlar:

- `LoginForm` — giriş ekranı
- `DashboardForm` — ana ekran
- `ManagementForm` — ayrı form
- `StatisticsForm` — ayrı form

Teknik ayrıntılar (seri protokol, giriş/çıkış kuralları, ekranlar): [docs/handoffs.md](docs/handoffs.md). SQL şeması `database/schema/` altındadır.

## Ekip

| Ekip üyesi | Sorumluluk | Ana kapsam |
|---|---|---|
| Mehmet Ali | Login ve Statistics ekranları | `LoginForm`, `StatisticsForm` |
| Onur Kaan | Management ekranı | `ManagementForm` |
| Batuhan Akbaşak | Dashboard ve seri haberleşme | `DashboardForm`, `Services/` |
| Hüseyin | SQL veritabanı ve donanım kodları | `database/`, `firmware/` |

Ayrıntılar: [docs/team.md](docs/team.md)

## Git çalışma düzeni

`main` onaylanmış kararlı sürümdür, `dev` ekip çalışmalarının birleştiği geliştirme dalıdır. Çalışma, güncel `dev` üzerinden açılan `feature/...` dalında yapılır; `feature → dev` Pull Request en az bir diğer ekip üyesi tarafından incelenir ve PR üzerinden birleştirilir. Sürüm hazır olduğunda `dev → main` için ayrı PR açılır. `main` ve `dev` dallarına günlük commit doğrudan gönderilmez.

Ayrıntılar: [docs/contributing.md](docs/contributing.md)

## Belgeler

- [Belge dizini](docs/README.md)
- [Ekip ve görev dağılımı](docs/team.md)
- [Katkı ve Git çalışma düzeni](docs/contributing.md)
- [Geliştirme ortamı](docs/development.md)
- [Mimari](docs/architecture.md)
- [Veritabanı](docs/database.md)
- [Ekranlar](docs/pages.md)
- [Handoff ve entegrasyon sözleşmeleri](docs/handoffs.md)
- [Kurulum (başka Windows bilgisayar)](docs/setup.md) — `database/setup_database.ps1` ile veritabanı kurulumu
- [Sunum / demo senaryosu](docs/demo.md)
- [Test sonuçları](docs/test-results.md)

## Klasör yapısı

```text
RfidEntryTracking.slnx
RfidEntryTracking/
  Program.cs
  App.config
  Forms/            LoginForm, DashboardForm, ManagementForm, StatisticsForm
  Services/         Seri port, kart doğrulama, giriş/çıkış
  Data/ Auth/ Statistics/
  Properties/
database/           SQL kaynakları (schema/, migrations/, seeds/)
firmware/           ESP8266 firmware (esp8266/rfid_reader/rfid_reader.ino)
docs/               Proje belgeleri
.github/            Pull request şablonu
```
