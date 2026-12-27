# Kısa canlı demo senaryosu

Hazırlık: migration 003 ve (isteğe bağlı) demo veri uygulanmış, cihaz bağlı, Dashboard'da port seçilmiş olmalı.

1. **Giriş:** `test_admin` ile gir; Dashboard açılır. "Inside now" listesi demo verisindeki 3 kişiyi (veya boş) gösterir.
2. **Kart okut (giriş):** Kayıtlı bir kartı okut → yeşil LED, kişi listeye eklenir, geçen süre canlı artar.
3. **Tekrar okut:** 10 saniye içinde ikinci okuma yok sayılır (tekrar koruması); 10 sn sonra okutunca çıkış kaydedilir.
4. **Kayıtsız kart:** Mavi LED, Dashboard'da uyarı.
5. **Manuel giriş:** Live sekmesinde *Add Entry...* → kişi, giriş saati (isteğe bağlı çıkış saati) ve not; onay sonrası kişi içeride görünür (veya tamamlanmış ziyaret eklenir). Kişinin zaten içeride olduğu veya çakışan bir ziyareti olduğu durumda reddedilir.
6. **Manuel çıkış:** Listeden birini seç → *Close Visit...* → çıkış saatini ve notu gir, onayla. Kayıt "manual" olarak işaretlenir.
6. **Kart ekleme:** Management > Cards > *Read Card* (en fazla 30 sn); ilk kart UID kutusuna düşer, ikinci kart yazmaz; kaydedince yeşil LED ve Attendance moduna dönülür. Sekme değiştirme/kapatma da beklemeyi bitirir.
7. **Review:** Management > Review sekmesinde otomatik kapanmış (AUTO_OUT) ziyaretleri düzelt; eski değer audit tablosunda kalır.
8. **Statistics:** Tarih aralığını seç; süreler `H:mm`; "doğrulanmış" ve "eksik (AUTO_OUT)" ayrı, içeridekiler ayrı; CSV dışa aktar.
9. **History:** Dashboard > History sekmesi: bugünün kayıtları, günlere göre gruplu; tarih/ad/ofis/çıkış tipi filtreleri; AUTO_OUT satırı sarı ve "Unverified". Review'da düzeltince burada MANUAL görünür.
10. **Şifre:** Dashboard > Change Password ile şifre değiştirme (demo hesabının şifresini sunumdan önce eski haline getir).
11. **Pasif personel:** Açık ziyareti olan bir personeli pasifleştirmeye çalış → uyarı çıkar.

Not: Donanım adımları (2–4, 6) gerçek cihazla elle denenmelidir; otomatik testler cihazı kapsamaz.
