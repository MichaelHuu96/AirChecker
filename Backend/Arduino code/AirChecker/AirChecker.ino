#include <WiFi.h>
#include <HTTPClient.h>
#include <Wire.h>
#include <SensirionI2cScd4x.h>
#include <ArduinoJson.h>
#include <time.h>

// ---------- USER SETTINGS ----------
const char *WIFI_SSID = "Airties_Air4960R_PP3L";
const char *WIFI_PASSWORD = "nrnpyp3734";
const char *DEVICE_ID = "esp32-room-1";
const char *BACKEND_URL = "http://192.168.111.2:8000/readings";
// -----------------------------------

// Your board (ESP-WROOM-32 dev board) standard I2C pins
static const int I2C_SDA_PIN = 21;
static const int I2C_SCL_PIN = 22;

// Send every 10 seconds
static const unsigned long SEND_INTERVAL_MS = 10000;
unsigned long lastSendMs = 0;

SensirionI2cScd4x scd4x;

void scanI2cDevices() {
  Serial.println("Scanning I2C bus...");
  int found = 0;
  for (uint8_t addr = 1; addr < 127; addr++) {
    Wire.beginTransmission(addr);
    uint8_t err = Wire.endTransmission();
    if (err == 0) {
      Serial.print("I2C device found at 0x");
      if (addr < 16) {
        Serial.print("0");
      }
      Serial.println(addr, HEX);
      found++;
    }
  }
  if (found == 0) {
    Serial.println("No I2C devices found");
  }
}

void connectWiFi() {
  if (WiFi.status() == WL_CONNECTED) {
    return;
  }

  WiFi.mode(WIFI_STA);
  WiFi.begin(WIFI_SSID, WIFI_PASSWORD);

  Serial.print("Connecting to WiFi");
  while (WiFi.status() != WL_CONNECTED) {
    delay(500);
    Serial.print(".");
  }
  Serial.println();
  Serial.print("WiFi connected, IP: ");
  Serial.println(WiFi.localIP());
}

void syncTimeNtp() {
  // UTC time from NTP, used for ISO timestamp in JSON payload.
  configTime(0, 0, "pool.ntp.org", "time.nist.gov");
  Serial.print("Syncing time");
  struct tm timeinfo;
  for (int i = 0; i < 20; i++) {
    if (getLocalTime(&timeinfo, 300)) {
      Serial.println(" OK");
      return;
    }
    Serial.print(".");
  }
  Serial.println(" failed (will keep trying in loop)");
}

String isoTimestampUtc() {
  struct tm timeinfo;
  if (!getLocalTime(&timeinfo, 200)) {
    // Fallback keeps payload valid JSON if NTP is not ready yet.
    return "1970-01-01T00:00:00Z";
  }

  char buffer[25];
  strftime(buffer, sizeof(buffer), "%Y-%m-%dT%H:%M:%SZ", &timeinfo);
  return String(buffer);
}

bool readSCD41(uint16_t &co2, float &tempC, float &rh) {
  uint16_t error = 0;
  char errorMessage[256];
  bool dataReady = false;

  error = scd4x.getDataReadyStatus(dataReady);
  if (error) {
    errorToString(error, errorMessage, sizeof(errorMessage));
    Serial.print("SCD41 getDataReadyStatus error: ");
    Serial.println(errorMessage);
    return false;
  }

  if (!dataReady) {
    Serial.println("SCD41 data not ready yet");
    return false;
  }

  error = scd4x.readMeasurement(co2, tempC, rh);
  if (error) {
    errorToString(error, errorMessage, sizeof(errorMessage));
    Serial.print("SCD41 readMeasurement error: ");
    Serial.println(errorMessage);
    return false;
  }

  // 0 means invalid sample in this library/context.
  if (co2 == 0) {
    Serial.println("SCD41 invalid sample (co2=0), skipping");
    return false;
  }

  return true;
}

void postReading(uint16_t co2, float tempC, float rh) {
  if (WiFi.status() != WL_CONNECTED) {
    Serial.println("WiFi disconnected, reconnecting...");
    connectWiFi();
  }

  HTTPClient http;
  http.begin(BACKEND_URL);
  http.addHeader("Content-Type", "application/json");

  StaticJsonDocument<256> doc;
  doc["device_id"] = DEVICE_ID;
  doc["co2_ppm"] = co2;
  doc["temperature_c"] = tempC;
  doc["humidity_rh"] = rh;
  doc["timestamp"] = isoTimestampUtc();

  String payload;
  serializeJson(doc, payload);

  int statusCode = http.POST(payload);
  if (statusCode > 0) {
    Serial.print("POST status: ");
    Serial.println(statusCode);
    String response = http.getString();
    Serial.print("Response: ");
    Serial.println(response);
  } else {
    Serial.print("POST failed, error: ");
    Serial.println(http.errorToString(statusCode));
  }

  http.end();
}

void setup() {
  Serial.begin(115200);
  delay(300);
  Serial.println();
  Serial.println("AirChecker starting...");

  connectWiFi();
  syncTimeNtp();

  Wire.begin(I2C_SDA_PIN, I2C_SCL_PIN);
  Wire.setClock(100000);
  delay(100);
  scanI2cDevices();
  scd4x.begin(Wire, SCD41_I2C_ADDR_62);

  uint16_t error = 0;
  char errorMessage[256];

  // Use Sensirion recommended startup sequence for a clean sensor state.
  error = scd4x.wakeUp();
  if (error) {
    errorToString(error, errorMessage, sizeof(errorMessage));
    Serial.print("SCD41 wakeUp error: ");
    Serial.println(errorMessage);
  }

  error = scd4x.stopPeriodicMeasurement();
  if (error) {
    errorToString(error, errorMessage, sizeof(errorMessage));
    Serial.print("SCD41 stopPeriodicMeasurement error: ");
    Serial.println(errorMessage);
  }

  error = scd4x.reinit();
  if (error) {
    errorToString(error, errorMessage, sizeof(errorMessage));
    Serial.print("SCD41 reinit error: ");
    Serial.println(errorMessage);
  }

  delay(500);

  error = scd4x.startPeriodicMeasurement();
  if (error) {
    errorToString(error, errorMessage, sizeof(errorMessage));
    Serial.print("SCD41 startPeriodicMeasurement error: ");
    Serial.println(errorMessage);
  } else {
    Serial.println("SCD41 periodic measurement started");
    Serial.println("Waiting for first measurement (~5s)...");
    delay(5500);
  }
}

void loop() {
  if (WiFi.status() != WL_CONNECTED) {
    connectWiFi();
  }

  // Retry NTP if it failed during startup.
  static unsigned long lastNtpRetry = 0;
  if (millis() - lastNtpRetry > 30000) {
    lastNtpRetry = millis();
    struct tm t;
    if (!getLocalTime(&t, 100)) {
      syncTimeNtp();
    }
  }

  unsigned long now = millis();
  if (now - lastSendMs < SEND_INTERVAL_MS) {
    delay(100);
    return;
  }
  lastSendMs = now;

  uint16_t co2 = 0;
  float tempC = 0.0f;
  float rh = 0.0f;

  if (!readSCD41(co2, tempC, rh)) {
    return;
  }

  Serial.print("CO2: ");
  Serial.print(co2);
  Serial.print(" ppm, Temp: ");
  Serial.print(tempC, 2);
  Serial.print(" C, RH: ");
  Serial.print(rh, 2);
  Serial.println(" %");

  postReading(co2, tempC, rh);
}
