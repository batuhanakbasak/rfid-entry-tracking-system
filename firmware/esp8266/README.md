# firmware/esp8266

| Dosya | Amaç |
|---|---|
| [rfid_reader/rfid_reader.ino](rfid_reader/rfid_reader.ino) | Çalışan firmware (Arduino IDE sketch'i; klasör adı sketch adıyla aynı olmalıdır) |

## Pinler

| Sinyal | Pin |
|---|---|
| MFRC522 SS (SDA) | D4 |
| MFRC522 SCK / MISO / MOSI | D5 / D6 / D7 (varsayılan SPI) |
| MFRC522 RST | kullanılmıyor |
| Yeşil LED | D1 |
| Mavi LED | D2 |
| D0 | kullanılmıyor |

Baud rate: 9600. Protokol ve LED eşlemesi: [../README.md](../README.md).

Yükleme: Arduino IDE'de ESP8266 kartı (NodeMCU) ve MFRC522 kütüphanesi kurulu olmalı; `rfid_reader.ino` açılıp yüklenir. Kesin core/kütüphane sürümleri kaydedilmemiştir.
