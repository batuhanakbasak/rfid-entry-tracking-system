# Ekip ve Görev Dağılımı

Durum: Kesinleşen ekip görev dağılımı. Aşağıdaki sorumluluklar planlanan iş paylaşımıdır; ilgili ekranların ve bileşenlerin geliştirilmiş olduğu anlamına gelmez. Şu anda formlar boş iskelettir ve ekranlar arası yönlendirme kodda uygulanmamıştır.

## 1. Görev dağılımı

| Ekip üyesi | Sorumluluk | Ana kapsam |
|---|---|---|
| Mehmet Ali | Login ve Statistics ekranları | `LoginForm`, `StatisticsForm` |
| Onur Kaan | Management ekranı | `ManagementForm` |
| Batuhan Akbaşak | Dashboard ve giriş/çıkış popup'ı | `DashboardForm`, `MovementDialog` |
| Hüseyin | SQL veritabanı ve donanım kodları | `database/`, `firmware/` |

Soyadı belgelerde yazılmamış ekip üyelerinin soyadları tahmin edilmemiştir.

### Dosya sahipliği

Form sorumluluğu ilgili `.cs`, `.Designer.cs` ve varsa `.resx` dosyalarını kapsar. Şu anda hiçbir formun `.resx` dosyası yoktur.

| Sorumlu | Dosyalar |
|---|---|
| Mehmet Ali | `RfidEntryTracking/Forms/LoginForm.cs`, `RfidEntryTracking/Forms/LoginForm.Designer.cs` |
| Mehmet Ali | `RfidEntryTracking/Forms/StatisticsForm.cs`, `RfidEntryTracking/Forms/StatisticsForm.Designer.cs` |
| Onur Kaan | `RfidEntryTracking/Forms/ManagementForm.cs`, `RfidEntryTracking/Forms/ManagementForm.Designer.cs` |
| Batuhan Akbaşak | `RfidEntryTracking/Forms/DashboardForm.cs`, `RfidEntryTracking/Forms/DashboardForm.Designer.cs` |
| Batuhan Akbaşak | `RfidEntryTracking/Forms/MovementDialog.cs`, `RfidEntryTracking/Forms/MovementDialog.Designer.cs` |
| Hüseyin | `database/` (bkz. [database/README.md](../database/README.md)) |
| Hüseyin | `firmware/` (bkz. [firmware/README.md](../firmware/README.md)) |

## 2. Ekran mimarisi

- `LoginForm`: giriş ekranı.
- `DashboardForm`: ana ekran.
- `ManagementForm`: ayrı yönetim formu.
- `StatisticsForm`: ayrı istatistik formu.
- `MovementDialog`: Dashboard üzerinden açılması planlanan modal giriş/çıkış penceresi.

Ayrı bir `MainForm` veya `UserControl` tabanlı sayfa mimarisi yoktur. Ekran ayrıntıları için [pages.md](pages.md).

## 3. Birleşme noktaları

Aşağıdaki akışlar planlanan entegrasyonlardır; kodda uygulanmış değildir.

| Birleşme noktası | İlgili kişiler |
|---|---|
| LoginForm → DashboardForm | Mehmet Ali ve Batuhan |
| DashboardForm → ManagementForm | Batuhan ve Onur Kaan |
| DashboardForm → StatisticsForm | Batuhan ve Mehmet Ali |
| DashboardForm → MovementDialog | Batuhan |
| Ekranların veri gereksinimleri → SQL katmanı | İlgili ekran sahibi ve Hüseyin |
| Donanım mesajları → Dashboard/MovementDialog | Hüseyin ve Batuhan |

## 4. Ortak dosyalar

Aşağıdaki dosya ve sözleşmelerdeki değişiklikler ekip koordinasyonu gerektirir; tek kişi tek taraflı değiştirmez:

- `RfidEntryTracking/RfidEntryTracking.csproj`
- `RfidEntryTracking/Program.cs`
- `RfidEntryTracking.slnx`
- Ortak veri modelleri ve servis sözleşmeleri
- SQL şeması
- Seri haberleşme sözleşmesi

Aynı `.Designer.cs` dosyası iki kişi tarafından eşzamanlı değiştirilmemelidir. Çalışma düzeni için [contributing.md](contributing.md).

## 5. Görev teslim raporu

Her görev tesliminde (PR açıklamasında veya teslim notunda) şunlar raporlanır:

- Değişen dosyalar.
- Yapılan iş.
- Yapılan kontrol ve sonucu.
- Başka ekip üyesinden beklenen veri, metot veya mesaj.
- Bilinen eksikler.

Bu belge yeni metot imzası, veri erişim yöntemi veya seri protokol tanımlamaz; teknik sözleşmeler için [handoffs.md](handoffs.md).
