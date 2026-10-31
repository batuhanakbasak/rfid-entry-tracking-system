# Page Yapısı — RFID Entry Tracking System

Durum: El yazısı ekran notlarına göre önerilen WinForms tasarımı. 'Page' kavramı masaüstünde her ana ekran için ayrı bir Form sınıfı olarak uygulanır.

Mevcut durum: Beş form (LoginForm, DashboardForm, ManagementForm, StatisticsForm, MovementDialog) `RfidEntryTracking/Forms/` altında oluşturulmuştur ve şu anda tamamen boştur. Navigasyon, giriş doğrulaması ve popup açma davranışı henüz uygulanmamıştır; aşağıdaki akışlar planlanan kullanımı anlatır.

## 1. Ekran haritası

```mermaid
flowchart TD
    L["LoginForm"] --> D["DashboardForm"]
    D --> Y["ManagementForm"]
    D --> S["StatisticsForm"]
    D --> P["MovementDialog"]
    Y --> C["Kart kayıt modu"]
    D -->|"Çıkış yap"| L
```

| Sınıf | Form başlığı (Text) | Görev |
|---|---|---|
| LoginForm | Login | Uygulamaya giriş ekranı |
| DashboardForm | Dashboard | Ana ekran |
| ManagementForm | Management | Yönetim ekranı, ayrı pencere |
| StatisticsForm | Statistics | İstatistik ekranı, ayrı pencere |
| MovementDialog | Entry / Exit | DashboardForm'dan `ShowDialog(owner)` ile açılacak modal giriş/çıkış popup'ı |

DashboardForm ana ekrandır; ayrı bir MainForm yoktur. Management ve Statistics, UserControl olarak başka bir forma yüklenmez, ayrı Form pencereleridir. Port bağlantısı sayfa değişince kapanmaz. MVP'de kart okuma yalnız Dashboard izleme modu veya Management kart kayıt modu açıkken işlenir; Statistics'e geçişte izleme durdurulur ve cihaz PAUSED durumuna alınır.

## 2. LoginForm

| Öğe | Davranış |
|---|---|
| Kullanıcı adı | Trim/normalize; boş bırakılamaz |
| Şifre | Maskeli alan, loglara yazılmaz |
| Giriş butonu | İşlem sırasında disabled; çift istek yok |
| Hata alanı | Yanlış kullanıcı/şifre için ortak mesaj |
| DB durumu | Bağlantı hatası kimlik doğrulama hatasından ayrı gösterilir |

Başarı: AuthSession(AccountId, Username, Role) ile DashboardForm açılır. Başarısız girişte kullanıcı bilgileri gösterilmez. İlk admin kaydı normal giriş ekranından serbest kayıt ile yapılmaz.

Önerilen roller: Admin = kart/personel/ofis yönetimi ve hareket onayı; Viewer = yalnız Statistics. Dashboard işlemleri Admin içindir. Servisler de aynı yetkiyi denetler.

## 3. DashboardForm

### Yerleşim

Notlardaki yaklaşık %30/%70 oranı SplitContainer ile uygulanır. Küçük ekranda minimum panel genişlikleri korunur.

| Bölüm | Kontroller |
|---|---|
| Sol %30 | COM ComboBox, Yenile, baud göstergesi 9600, Bağlan/Bağlantıyı Kes, okuyucu/ofis bilgisi, İzlemeyi Başlat/Durdur, Yönetim, İstatistik, Çıkış |
| Sağ üst | Son okunan kişinin fotoğrafı, ad/soyad, kodu, UID, kart/yetki sonucu |
| Sağ alt | Son hareketler DataGridView: zaman, kişi, ofis, IN/OUT, operatör |
| Alt durum | Port, okuyucu, DB, izleme modu ve son hata |

Port listesinden COM seçmek bağlantı kurmaz; Bağlan açıkça çağrılır. Ofis Readers kaydıyla doğrulanır. Seri portu Arduino Serial Monitor veya başka program kullanıyorsa 'Port kullanımda' gösterilir.

### Okuma davranışı

1. Geçerli SCAN alınır, kart sorgulanır.
2. Tanınmayan/pasif/yetkisiz kartta sağ panelde reddin nedeni gösterilir; hareket penceresi açılmaz.
3. Uygun kartta kişi gösterilir ve MovementDialog açılır.
4. DB commit sonrası son hareket listesi güncellenir.
5. DB kaydı başarılı, seri geri bildirim başarısız ise 'Hareket kaydedildi; cihaz bildirimi gönderilemedi' gösterilir. Hareket tekrar oluşturulmaz.

Reddedilen okumalar 'son hareket' tablosuna başarılı hareket gibi eklenmez. Alt panelde son olay mesajı olarak gösterilebilir; detayları ScanEvents'te tutulur.

## 4. MovementDialog

| Alan | İçerik |
|---|---|
| Başlık | Kişi adı, ofis |
| Bilgi | Mevcut içeride/dışarıda durumu ve açık ziyaret zamanı |
| Butonlar | Giriş, Çıkış, İptal |
| Süre | Önerilen 15 saniyelik onay zaman aşımı |

- Dışarıda kişi: Giriş etkin, Çıkış devre dışı.
- Aynı ofiste içeride kişi: Çıkış etkin, Giriş devre dışı.
- Başka ofiste açık oturum: iki işlem de kapalı; önceki ofiste çıkış gerektiği açıklanır.
- Onayda AttendanceService durumu yeniden kontrol eder; UI'ın eski bilgisine güvenilmez.
- İptal, pencerenin X ile kapanması ve zaman aşımı hareket oluşturmaz.
- Kayıt devam ederken onay butonları kapanır. Transaction başladıktan sonra pencereyi kapatmak otomatik rollback talebi olarak yorumlanmaz; sonuç beklenir.
- Aynı anda ikinci pencere açılmaz. Yeni taramaya BUSY dönülür; sonraki deneme yeni olay kimliğiyle yapılır.

## 5. ManagementForm

### Sekmeler

| Sekme | İşlev |
|---|---|
| Kişiler | Ad, soyad, kod, fotoğraf, aktiflik ekle/düzenle |
| Kartlar | Kartı okut, kişi seç, atama yap, pasifleştir |
| Ofis ve yetkiler | Ofisler ve PersonOffices ilişkileri |
| Okuyucu | DeviceCode–ofis eşleşmesi |
| Uygulama hesapları | Admin/Viewer hesapları, parola sıfırlama |

Hesap yönetimi ve Reader ayarları el çiziminde açıkça yer almıyor; giriş ve ofis eşleşmesini sürdürülebilir kılmak için önerilen yönetim alt bölümleridir.

### Kart kayıt modu

1. Admin kişi seçer; açık hareket penceresi olmadığında 'Kartı okut' başlatılır.
2. AppMode ENROLLMENT olur; cihaza mod mesajı gider. Dashboard hareket akışı devre dışıdır.
3. SCAN yalnız UID alanını doldurur; AttendanceSessions/MovementEvents oluşturulmaz.
4. Aynı UID mevcutsa sahibi gösterilir, sessizce başka kişiye atanmaz.
5. Kaydet: CardService validasyon ve UNIQUE kontrolü yapar.
6. İptal/zaman aşımı: önceki moda dönülür. Kayıt işlemi ve UID yakalama ayrı adımlardır.

RowVersion uyuşmazlığında kullanıcıya kaydın başka yerde değiştiği bildirilir; son değişiklik sessizce ezilmez. Kişiyi veya kartı pasifleştirmeden önce açık ziyaret varsa uyarılır; açık ziyaretin kapatılması normal OUT akışıyla yapılır.

## 6. StatisticsForm

| Kontrol | İçerik |
|---|---|
| Tarih aralığı | Varsayılan önceki takvim haftası |
| Filtre | Ofis, kişi |
| Sütun grafik | Kişi başına kayıtlı bulunma saati |
| Özet tablo | Kişi, ofis, kapalı ziyaret sayısı, toplam saat, açık ziyaret sayısı |
| Detay tablo | Oturum giriş/çıkışları, aralığa katkı |
| Export CSV | Ekrandaki filtrelerle aynı veri |

Geçersiz tarih aralığı engellenir. Veri yoksa boş durum gösterilir. Grafik ve export aynı StatisticsService sorgu sonucunu kullanır; iki farklı süre hesabı yazılmaz.

CSV: UTF-8 BOM, açık sütun başlıkları, ISO 8601 tarih/saat ve zaman dilimi bilgisi; sayısal toplam süre için TotalSeconds alanı da bulunur. Metin alanlarının =, +, -, @ gibi elektronik tablo formülü başlatabilecek içerikleri güvenli metin olarak kaçırılır. İlk sürümde export edilen gerçek .xlsx değildir.

## 7. Ortak hata ve yaşam döngüsü

| Durum | UI davranışı |
|---|---|
| Port yok | Yenile ve kabloyu kontrol et mesajı |
| Port kullanımda | Bağlantı açılmaz; diğer program kapatılır |
| DB yok | Kayıt butonları kapanır, başarı rengi verilmez |
| Firmware sürümü farklı | Protokol uyumsuzluğu; izleme başlamaz |
| Tanınmayan cihaz | Yönetimden eşleştirme gerekir |
| Kablo kopar | Offline; bekleyen diyalog iptal edilir, commit başlamış işlem sonucu ayrıca takip edilir |
| Çıkış yap | İzleme durur, yeni okumalar işlenmez, pending işlemler sonlandırılır |
| Sayfa değişimi | Açık onay varsa tamamla/iptal et; sonra mod değiştir |

## 8. UI kabul kontrolü

- Login olmadan uygulama iş ekranları açılmıyor.
- Dashboard oranları, son kişi fotoğrafı ve DataGridView çalışıyor.
- Her okumada aynı formun ikinci kopyası açılmıyor.
- Sayfa değişince COM port için ikinci SerialPort nesnesi oluşmuyor.
- Enrollment okumaları yoklama kaydına dönüşmüyor.
- Viewer doğrudan servis çağrısıyla da kayıt değiştiremiyor.
- Statistics ve CSV aynı tarih filtresiyle aynı toplamı gösteriyor.
