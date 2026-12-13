#ifndef ZIGBEE_MODE_ZCZR
#error "Arduino IDE [툴 -> Zigbee mode]에서 'Zigbee ZCZR (coordinator/router)'를 선택하세요."
#endif

#include "Zigbee.h"

// 사진과 같은 4채널 Songle 포토커플러 모듈은 보통 Active-Low (LOW일 때 ON)
// 만약 반대로 동작하면 false로 변경하세요.
#define RELAY_ACTIVE_LOW true
#define RELAY_ON  (RELAY_ACTIVE_LOW ? LOW : HIGH)
#define RELAY_OFF (RELAY_ACTIVE_LOW ? HIGH : LOW)

// ESP32-H2 제어 핀 (부트 스트래핑 핀 GPIO 8, 9 및 UART/USB 핀 제외)
const uint8_t RELAY_PINS[4] = {4, 5, 10, 11}; // 순서대로 IN1, IN2, IN3, IN4
const uint8_t BOOT_BUTTON_PIN = 9;            // 3초 이상 길게 누르면 페어링 초기화

// 4채널을 각각 Zigbee On/Off Light 엔드포인트(1~4)로 선언
ZigbeeLight zbLight1 = ZigbeeLight(1);
ZigbeeLight zbLight2 = ZigbeeLight(2);
ZigbeeLight zbLight3 = ZigbeeLight(3);
ZigbeeLight zbLight4 = ZigbeeLight(4);

void setRelay1(bool state) {
  digitalWrite(RELAY_PINS[0], state ? RELAY_ON : RELAY_OFF);
  Serial.printf("[CH1] %s\n", state ? "ON" : "OFF");
}
void setRelay2(bool state) {
  digitalWrite(RELAY_PINS[1], state ? RELAY_ON : RELAY_OFF);
  Serial.printf("[CH2] %s\n", state ? "ON" : "OFF");
}
void setRelay3(bool state) {
  digitalWrite(RELAY_PINS[2], state ? RELAY_ON : RELAY_OFF);
  Serial.printf("[CH3] %s\n", state ? "ON" : "OFF");
}
void setRelay4(bool state) {
  digitalWrite(RELAY_PINS[3], state ? RELAY_ON : RELAY_OFF);
  Serial.printf("[CH4] %s\n", state ? "ON" : "OFF");
}

void setup() {
  Serial.begin(115200);

  // 1. 부팅 순간 전등이 깜빡이지 않도록 OFF 레벨을 먼저 지정한 뒤 OUTPUT 전환
  for (int i = 0; i < 4; i++) {
    digitalWrite(RELAY_PINS[i], RELAY_OFF);
    pinMode(RELAY_PINS[i], OUTPUT);
  }
  pinMode(BOOT_BUTTON_PIN, INPUT_PULLUP);

  // 2. Z2M 식별 정보 및 상시 전원(Mains) 설정
  zbLight1.setManufacturerAndModel("CustomIoT", "ESP32H2-Relay4CH");
  zbLight1.setPowerSource(ZB_POWER_SOURCE_MAINS);

  // 3. 콜백 연결 및 엔드포인트 등록
  zbLight1.onLightChange(setRelay1);
  zbLight2.onLightChange(setRelay2);
  zbLight3.onLightChange(setRelay3);
  zbLight4.onLightChange(setRelay4);

  Zigbee.addEndpoint(&zbLight1);
  Zigbee.addEndpoint(&zbLight2);
  Zigbee.addEndpoint(&zbLight3);
  Zigbee.addEndpoint(&zbLight4);

  // 4. Router 모드로 Zigbee 메시 네트워크 참여
  Serial.println("Zigbee Router 모드로 시작 중...");
  if (!Zigbee.begin(ZIGBEE_ROUTER)) {
    Serial.println("Zigbee 시작 실패 - 재부팅합니다.");
    ESP.restart();
  }

  Serial.print("Z2M 코디네이터 연결 대기 중");
  while (!Zigbee.connected()) {
    Serial.print(".");
    delay(500);
  }
  Serial.println("\nZigbee 메시 네트워크 연결 완료!");
}

void loop() {
  // BOOT 버튼(GPIO 9)을 3초 이상 길게 누르면 페어링 정보 초기화
  if (digitalRead(BOOT_BUTTON_PIN) == LOW) {
    delay(100);
    unsigned long pressedAt = millis();
    while (digitalRead(BOOT_BUTTON_PIN) == LOW) {
      delay(50);
      if (millis() - pressedAt > 3000) {
        Serial.println("Zigbee 페어링 초기화 및 재부팅...");
        delay(500);
        Zigbee.factoryReset();
      }
    }
  }
  delay(100);
}