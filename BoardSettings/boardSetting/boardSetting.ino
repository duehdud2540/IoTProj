#ifndef ZIGBEE_MODE_ED
#error "Tools -> Zigbee mode에서 'Zigbee ED (end device)'를 선택하세요."
#endif

#include <Wire.h>
#include "Zigbee.h"
#include "Adafruit_SHT4x.h"

#define TEMP_SENSOR_ENDPOINT_NUMBER 10
#define REPORT_INTERVAL_MS 30000  // 30초

// XIAO ESP32-C6 안테나 스위치 핀
#define RF_SWITCH_POWER 3
#define RF_SWITCH_SELECT 14

ZigbeeTempSensor zbTempSensor = ZigbeeTempSensor(TEMP_SENSOR_ENDPOINT_NUMBER);
Adafruit_SHT4x sht4 = Adafruit_SHT4x();

unsigned long lastReportTime = 0;

void setup() {
  Serial.begin(115200);
  delay(1000);

  // 1. XIAO ESP32-C6 내장 안테나 활성화 (외장 안테나 사용 시 GPIO 14를 HIGH로 변경)
  pinMode(RF_SWITCH_POWER, OUTPUT);
  digitalWrite(RF_SWITCH_POWER, LOW);
  pinMode(RF_SWITCH_SELECT, OUTPUT);
  digitalWrite(RF_SWITCH_SELECT, LOW);

  // 2. SHT40 센서 초기화 (XIAO ESP32-C6 기본 I2C: D4=SDA, D5=SCL)
  Wire.begin();
  if (!sht4.begin()) {
    Serial.println("SHT40 센서를 찾을 수 없습니다. 배선을 확인하세요.");
    while (1) delay(100);
  }
  sht4.setPrecision(SHT4X_HIGH_PRECISION);
  sht4.setHeater(SHT4X_NO_HEATER);

  // 3. Zigbee 엔드포인트 설정
  zbTempSensor.setManufacturerAndModel("DIY", "XIAO_SHT40");
  zbTempSensor.setMinMaxValue(-40, 125);       // 온도 범위 (°C)
  zbTempSensor.setTolerance(0.1);              // 온도 오차
  zbTempSensor.addHumiditySensor(0, 100, 1.0); // 습도 클러스터 추가 (0~100%, 오차 1%)

  Zigbee.addEndpoint(&zbTempSensor);

  // 4. Zigbee 네트워크 시작 및 페어링 대기
  Serial.println("Zigbee 시작 중...");
  if (!Zigbee.begin()) {
    Serial.println("Zigbee 초기화 실패. 재부팅합니다.");
    ESP.restart();
  }

  Serial.print("코디네이터(ZBDongle-P) 연결 대기 중");
  while (!Zigbee.connected()) {
    Serial.print(".");
    delay(500);
  }
  Serial.println("\nZigbee 연결 완료!");
}

void loop() {
  unsigned long now = millis();

  // 30초마다 측정 및 전송 (첫 실행 시 바로 전송)
  if (lastReportTime == 0 || (now - lastReportTime >= REPORT_INTERVAL_MS)) {
    lastReportTime = now;

    sensors_event_t humidity, temp;
    sht4.getEvent(&humidity, &temp);

    float t = temp.temperature;
    float h = humidity.relative_humidity;

    // Zigbee 클러스터 값 업데이트 및 즉시 리포트 전송
    zbTempSensor.setTemperature(t);
    zbTempSensor.setHumidity(h);
    zbTempSensor.report();

    Serial.printf("전송 완료 -> 온도: %.2f °C, 습도: %.2f %%\n", t, h);
  }

  // BOOT 버튼(GPIO 9)을 3초 이상 누르면 Zigbee 페어링 초기화
  if (digitalRead(BOOT_PIN) == LOW) {
    delay(100);
    unsigned long startTime = millis();
    while (digitalRead(BOOT_PIN) == LOW) {
      delay(50);
      if (millis() - startTime > 3000) {
        Serial.println("Zigbee 페어링 초기화 후 재부팅...");
        Zigbee.factoryReset();
      }
    }
  }

  delay(50);
}