# firmware

Donanım tarafı kaynakları. Sorumlu: Hüseyin.

Durum: Gerçek firmware kaynağı [esp8266/rfid_reader/rfid_reader.ino](esp8266/rfid_reader/rfid_reader.ino) dosyasındadır (ekip tarafından kullanılan sürüm olduğu doğrulandı).

## Donanım

- ESP8266 NodeMCU
- MFRC522/RC522 RFID okuyucu
- İki LED: **D1 yeşil**, **D2 mavi** (D0 kullanılmaz)
- Bilgisayarla bağlantı: USB seri port, 9600 baud

**Kırmızı LED yoktur** (fiziksel olarak arızalı). Firmware ve uygulama kırmızı LED varsaymaz.

## Seri protokol

Satır tabanlı, her mesaj `\n` ile biter.

| Yön | Mesaj | Anlamı | LED |
|---|---|---|---|
| Cihaz → PC | `READY` | Cihaz açıldı / `HELLO`'ya cevap | – |
| PC → Cihaz | `HELLO` | Cihaz var mı? | – |
| Cihaz → PC | `SCAN\|<UID>` | Kart okundu (büyük harf HEX) | – |
| PC → Cihaz | `KNOWN` | Doğrulanmış kart, giriş/çıkış kaydedildi | yeşil (D1), 1 sn |
| PC → Cihaz | `CARD_SAVED` | Yeni kart kaydedildi | yeşil (D1), 1 sn |
| PC → Cihaz | `UNKNOWN_CARD` | Kayıtsız kart | mavi (D2), 1 sn |

Pasif kart, veritabanı hatası veya reddedilen işlemde uygulama cihaza **hiçbir başarı komutu göndermez**; durum Dashboard'da gösterilir ve log'a yazılır.

## Doğrulanmayanlar

Gerçek okuyucu ve LED davranışı bu repodaki otomatik testlerle sınanmamıştır; donanım testi elle yapılmalıdır (bkz. [../docs/demo.md](../docs/demo.md)).

İlgili: [../docs/handoffs.md](../docs/handoffs.md)
