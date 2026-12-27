#include <SPI.h>
#include <MFRC522.h>

#define SS_PIN D4
#define RST_PIN MFRC522::UNUSED_PIN

#define LED_GREEN D1
#define LED_BLUE  D2

MFRC522 rfid(SS_PIN, RST_PIN);

unsigned long ledTimer = 0;
bool ledActive = false;

void setup() {
  Serial.begin(9600);

  SPI.begin();
  rfid.PCD_Init();

  pinMode(LED_GREEN, OUTPUT);
  pinMode(LED_BLUE, OUTPUT);

  allOff();

  Serial.setTimeout(100);
  Serial.println("READY");
}

void loop() {

  // C# tarafından gelen komutlar
  if (Serial.available()) {

    String command = Serial.readStringUntil('\n');
    command.trim();

    if (command == "KNOWN" || command == "CARD_SAVED") {
      allOff();
      digitalWrite(LED_GREEN, HIGH);
      ledTimer = millis();
      ledActive = true;
    }

    else if (command == "UNKNOWN_CARD") {
      allOff();
      digitalWrite(LED_BLUE, HIGH);
      ledTimer = millis();
      ledActive = true;
    }

    else if (command == "HELLO") {
      Serial.println("READY");
    }
  }

  // LED'i 1 saniye sonra kapat
  if (ledActive && millis() - ledTimer >= 1000) {
    allOff();
    ledActive = false;
  }

  // Kart kontrolü
  if (!rfid.PICC_IsNewCardPresent()) return;
  if (!rfid.PICC_ReadCardSerial()) return;

  String uid = "";

  for (byte i = 0; i < rfid.uid.size; i++) {

    if (rfid.uid.uidByte[i] < 0x10) {
      uid += "0";
    }

    uid += String(rfid.uid.uidByte[i], HEX);
  }

  uid.toUpperCase();

  // UID'yi C# uygulamasına gönder
  Serial.println("SCAN|" + uid);

  rfid.PICC_HaltA();
  rfid.PCD_StopCrypto1();
}

void allOff() {
  digitalWrite(LED_GREEN, LOW);
  digitalWrite(LED_BLUE, LOW);
}
