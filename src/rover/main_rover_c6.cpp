#include <Adafruit_NeoPixel.h>
#include <Arduino.h>
#include <RadioLib.h>
#include <SPI.h>
#include <esp_private/gpio.h>
#include <esp_task_wdt.h>

#include <HTTPClient.h>
#include <HTTPUpdate.h>
#include <Preferences.h>
#include <WiFi.h>

#include "actuators.h"
#include "anemometer_i2c.h"
#include "battery_monitor.h"
#include "ble_buoy_beacon.h"
#include "compass_bno055.h"
#include "config_common.h"
#include "gps_tracker.h"
#include "lora_protocol.h"
#include "rover_version.h"

// =========================================================================
// WINDDRAGONS ROVER - C6 COPROCESSOR FIRMWARE
// Placa: ESP32-C6-DevKitC-1
// Responsabilidade:
//  - LoRa SX1278 (Ra-02 433MHz em barramento FSPI de hardware)
//  - Power Module (Bateria LiPo 6S nos pinos analógicos ADC)
//  - Atuadores & Servos (ESC=21, Leme=20, Guincho=19, Rack=18)
//  - Ponte UART de alta velocidade com o Lafvin Master (TX=13, RX=22)
// =========================================================================

// Configuração NVS para o Rover ID
Preferences c6Prefs;
uint8_t roverId = 1;
bool joystickEnabled = false;

// Periféricos
GPSTracker gps;
CompassBNO055 compass;
AnemometerI2C anemometer;
ActuatorController actuators;
BatteryMonitor battery;
Adafruit_NeoPixel rgbLed(1, PIN_RGB_LED, NEO_GRB + NEO_KHZ800);
static uint8_t c6LedBrightPct = 80;
static uint32_t c6ModeColors[7] = {
    0x06B6D4, // 0: MOTOR_IDLE (Ciano)
    0x10B981, // 1: MOTOR_MANUAL (Verde)
    0xA855F7, // 2: MOTOR_HOLDING_STATION (Roxo)
    0xF59E0B, // 3: MOTOR_ANCHORED (Âmbar)
    0x3B82F6, // 4: MOTOR_MOVING_TO_TARGET (Azul)
    0xEC4899, // 5: MOTOR_RTL (Magenta)
    0xEF4444  // 6: MOTOR_FAILSAFE (Vermelho)
};
static uint32_t c6PreviewColor = 0;
static uint32_t c6PreviewUntilMs = 0;
static bool c6LedForceRefresh = true;
#if defined(PIN_STROBE_LEDS) && (PIN_STROBE_LEDS >= 0)
Adafruit_NeoPixel strobeLeds(NUM_STROBE_LEDS, PIN_STROBE_LEDS,
                             NEO_GRB + NEO_KHZ800);
enum LedStripTestMode : uint8_t {
  LED_MODE_OFF = 0,
  LED_MODE_STROBE = 1,
  LED_MODE_RAINBOW = 2,
  LED_MODE_CHASE = 3,
  LED_MODE_NAV = 4,
  LED_MODE_BEACON = 5,
  LED_MODE_POLICE = 6,
  LED_MODE_SOLID = 7,
  LED_MODE_MASK = 8
};
static LedStripTestMode ledTestMode = LED_MODE_OFF;
static uint8_t ledTestMask = 0;
static uint8_t ledModeAnims[7] = {
    DEFAULT_ROVER_LED_MODE_ANIMS[0], DEFAULT_ROVER_LED_MODE_ANIMS[1],
    DEFAULT_ROVER_LED_MODE_ANIMS[2], DEFAULT_ROVER_LED_MODE_ANIMS[3],
    DEFAULT_ROVER_LED_MODE_ANIMS[4], DEFAULT_ROVER_LED_MODE_ANIMS[5],
    DEFAULT_ROVER_LED_MODE_ANIMS[6]};
static uint8_t ledSolidR = 255, ledSolidG = 255, ledSolidB = 255;
static uint8_t ledStripCount = NUM_STROBE_LEDS;
static uint8_t ledStripBrightPct = 100;
static uint8_t buoyLightRole = BUOY_ROLE_NONE;
static bool ledForceRefresh = false;
static uint32_t bleStripFlashColor = 0;
static uint32_t bleStripFlashUntilMs = 0;
#endif

// Hardware SPI FSPI para LoRa SX1278
SPIClass loraSpiBus(FSPI);
SX1278 radio = new Module(PIN_C6_LORA_NSS, PIN_C6_LORA_DIO0, PIN_C6_LORA_RST,
                          RADIOLIB_NC, loraSpiBus);
bool loraReady = false;
float lastRssi = 0.0f;
float lastSnr = 0.0f;

// Flag de interrupção DIO0
volatile bool packetReceived = false;

#if defined(ESP8266) || defined(ESP32)
ICACHE_RAM_ATTR
#endif
void onDio0Rx() { packetReceived = true; }

// Estatísticas LoRa Rover (Comunicações com a Base Station)
uint32_t rxPollCount = 0;
uint32_t txTelemCount = 0;
uint32_t lastRxBaseMs = 0;

// UART Inter-ESP (DevKitC -> Lafvin)
HardwareSerial interSerial(1);

// BLE Beacon & Check-In (Dual-Mode BLE no Coprocessador C6)
BleBuoyBeacon bleBuoy;
static uint16_t bleCircuitId = 0;
static uint8_t bleBuoySeq = 0;
static uint8_t bleRaceState = WD_RACE_IDLE;
static uint16_t bleRaceSec = 0xFFFF;
static uint32_t bleRaceLastTickMs = 0;
static uint32_t lastBleAdvUpdateMs = 0;

void sendLoraStatToMaster() {
  uint32_t agoSec =
      (lastRxBaseMs > 0) ? (millis() - lastRxBaseMs) / 1000 : 999999;
  char statLine[128];
  // Formato:
  // LORA_STAT:<status>:<txTelems>:<rxPolls>:<lastRxSecAgo>:<rssi>:<snr>:<hasContact>
  snprintf(statLine, sizeof(statLine), "LORA_STAT:%s:%u:%u:%lu:%.1f:%.1f:%d\n",
           loraReady ? "OK" : "ERR", txTelemCount, rxPollCount,
           (unsigned long)agoSec, lastRssi, lastSnr,
           (lastRxBaseMs > 0 && agoSec < 10) ? 1 : 0);
  interSerial.print(statLine);
}

void sendCompassStatToMaster() {
  char cmpLine[160];
  // Formato:
  // COMPASS_STAT:<ready>:<heading>:<roll>:<pitch>:<calSys>:<calMag>:<offset>:<calGyro>:<calAccel>:<rawHeading>:<i2cAddr>
  snprintf(cmpLine, sizeof(cmpLine),
           "COMPASS_STAT:%d:%.1f:%.1f:%.1f:%u:%u:%.1f:%u:%u:%.1f:%u\n",
           compass.isReady() ? 1 : 0, compass.getHeading(), compass.getRoll(),
           compass.getPitch(), compass.getCalSys(), compass.getCalMag(),
           compass.getHeadingOffset(), compass.getCalGyro(),
           compass.getCalAccel(), compass.getRawHeading(),
           compass.getI2cAddress());
  interSerial.print(cmpLine);
}

void sendWindStatToMaster() {
  char wndLine[160];
  // Formato:
  // WIND_STAT:<ready>:<awsKn>:<gustKn>:<awaDeg>:<twsKn>:<twdDeg>:<trueValid>:<magStat>:<offDeg>:<fac>:<pulses>
  snprintf(wndLine, sizeof(wndLine),
           "WIND_STAT:%d:%.2f:%.2f:%.1f:%.2f:%.1f:%d:%u:%.1f:%.3f:%lu\n",
           anemometer.isReady() ? 1 : 0, anemometer.getApparentSpeedKnots(),
           anemometer.getGustKnots(), anemometer.getApparentDirDeg(),
           anemometer.getTrueSpeedKnots(), anemometer.getTrueDirDeg(),
           anemometer.isTrueWindValid() ? 1 : 0, anemometer.getMagStatus(),
           anemometer.getDirOffsetDeg(), anemometer.getSpeedFactor(),
           (unsigned long)anemometer.getTotalPulses());
  interSerial.print(wndLine);
}

void sendBleStatToMaster() {
  char bleLine[128];
  // Formato:
  // BLE_STAT:<active>:<adv>:<conn>:<devName>:<raceState>:<raceSec>:<advUpd>:<rxCnt>:<connCnt>:<errFlags>
  snprintf(bleLine, sizeof(bleLine),
           "BLE_STAT:%d:%d:%d:%s:%u:%u:%lu:%lu:%lu:%lu\n",
           bleBuoy.isActive() ? 1 : 0, bleBuoy.isAdvertising() ? 1 : 0,
           bleBuoy.isClientConnected() ? 1 : 0, bleBuoy.getDeviceName(),
           (unsigned)bleRaceState, (unsigned)bleRaceSec,
           (unsigned long)bleBuoy.getAdvUpdateCount(),
           (unsigned long)bleBuoy.getRxCheckInCount(),
           (unsigned long)bleBuoy.getConnectCount(),
           (unsigned long)bleBuoy.getErrorFlags());
  interSerial.print(bleLine);
}

// Estado de controlo e navegação
uint16_t telemetrySeq = 0;
uint32_t lastTelemetryTime = 0;
uint32_t lastControlReceivedTime = 0;
uint32_t lastLoRaControlMs = 0;
const uint32_t FAILSAFE_TIMEOUT_MS = 2500;
uint8_t currentMotorStatus = MOTOR_IDLE;
uint16_t lastExecutedCommandId = 0;

// Coordenadas autónomas (apenas em memória RAM durante a sessão atual)
double homeLat = 0.0;
double homeLng = 0.0;
bool hasHomeSet = false;
uint8_t autoHomeFixCount = 0;
double stationTargetLat = 0.0;
double stationTargetLng = 0.0;
double navTargetLat = 0.0;
double navTargetLng = 0.0;
float stationKeepingToleranceM = 2.0f;
float waypointArrivalRadiusM = 1.0f;

// Monitorização de deriva da âncora ("garrar") e recolocação segura
double anchorRefLat = 0.0;
double anchorRefLng = 0.0;
bool anchorRefValid = false;
uint16_t anchorDropDepthCm = 0;
uint8_t anchorWatchRadiusM = 18;
bool anchorWatchRefreshedOnDeploy = false;
float currentDriftM = 0.0f;
float currentDriftBearingDeg = 0.0f;
bool anchorDragAlert = false;
uint32_t anchorDragStartMs = 0;
uint8_t repositionState = REPOS_NONE;
double reposTargetLat = 0.0;
double reposTargetLng = 0.0;
uint16_t reposDropDepthCm = 0;
uint32_t reposPhaseStartMs = 0;

static const uint32_t ANCHOR_DRAG_DEBOUNCE_MS = 10000;
static const uint32_t REPOS_RETRACT_TIMEOUT_MS = 90000;
static const uint32_t REPOS_NAV_TIMEOUT_MS = 180000;
static const uint32_t REPOS_DROP_TIMEOUT_MS = 30000;
static const uint32_t REPOS_DISMISSED_HOLD_MS = 6000;

static inline uint8_t computeAnchorWatchRadiusM(uint16_t depthCm) {
  if (depthCm == 0) {
    return 18;
  }
  float dM = depthCm / 100.0f;
  return static_cast<uint8_t>(constrain(lroundf(dM * 1.15f + 5.0f), 12L, 35L));
}

static inline void cancelRepositionState(bool clearAnchorRef) {
  repositionState = REPOS_NONE;
  anchorDragAlert = false;
  anchorDragStartMs = 0;
  if (clearAnchorRef) {
    anchorRefValid = false;
    anchorWatchRefreshedOnDeploy = false;
  }
}

static inline void updateDriftFromRef(double refLat, double refLng) {
  currentDriftM = static_cast<float>(gps.distanceTo(refLat, refLng));
  double brg = gps.courseTo(refLat, refLng) + 180.0;
  while (brg >= 360.0)
    brg -= 360.0;
  while (brg < 0.0)
    brg += 360.0;
  currentDriftBearingDeg = static_cast<float>(brg);
}

void sendHomeStatToMaster() {
  char hmLine[96];
  // Formato: HOME_STAT:<hasHomeSet>:<homeLat7>:<homeLng7>
  long hLat7 = static_cast<long>(homeLat * 10000000.0);
  long hLng7 = static_cast<long>(homeLng * 10000000.0);
  snprintf(hmLine, sizeof(hmLine), "HOME_STAT:%d:%ld:%ld\n", hasHomeSet ? 1 : 0,
           hLat7, hLng7);
  interSerial.print(hmLine);
}

void setRoverHome(double lat, double lng) {
  homeLat = lat;
  homeLng = lng;
  hasHomeSet = true;
  gps.setHome(lat, lng);
  sendHomeStatToMaster();
}

bool setRoverHomeFromCurrentGps() {
  double lat = gps.getLatitude();
  double lng = gps.getLongitude();
  if (!gps.hasFix() && (lat == 0.0 && lng == 0.0)) {
    return false;
  }
  setRoverHome(lat, lng);
  return true;
}

void clearRoverHome() {
  hasHomeSet = false;
  autoHomeFixCount = 0;
  homeLat = 0.0;
  homeLng = 0.0;
  gps.clearHome();
  sendHomeStatToMaster();
}

void printLog(const char *format, ...) {
  char buf[256];
  va_list args;
  va_start(args, format);
  vsnprintf(buf, sizeof(buf), format, args);
  va_end(args);
  Serial.print(buf);
  Serial0.print(buf);
}

void maybeAutoSetHome() {
  if (hasHomeSet) {
    return;
  }
  double lat = gps.getLatitude();
  double lng = gps.getLongitude();
  if (gps.hasFix() && (lat != 0.0 || lng != 0.0)) {
    if (autoHomeFixCount < 3) {
      autoHomeFixCount++;
    }
    if (autoHomeFixCount >= 3) {
      setRoverHome(lat, lng);
      printLog("[C6 ROVER] ★ Home/RTL definido automaticamente no 1o fix GPS: "
               "%.6f, %.6f\n",
               homeLat, homeLng);
    }
  } else {
    autoHomeFixCount = 0;
  }
}

void setRgbColor(uint8_t r, uint8_t g, uint8_t b) {
  if (r == 0 && g == 0 && b == 0) {
    rgbLed.clear();
  } else {
    rgbLed.setPixelColor(0, rgbLed.Color(r, g, b));
  }
  rgbLed.show();
}

uint32_t parseHexColor24(const char *str, uint32_t fallback) {
  if (!str)
    return fallback;
  while (*str == ' ' || *str == '#')
    str++;
  if (strlen(str) < 6)
    return fallback;
  char buf[7];
  strncpy(buf, str, 6);
  buf[6] = '\0';
  char *endPtr = nullptr;
  unsigned long val = strtoul(buf, &endPtr, 16);
  if (endPtr != buf + 6)
    return fallback;
  return (uint32_t)(val & 0xFFFFFFUL);
}

void updateC6StatusLed(uint32_t now) {
  static uint32_t lastC6LedRender = 0;
  static uint32_t lastRgbPushMs = 0;
  static uint32_t lastRenderedPacked = 0xFFFFFFFFUL;
  static uint8_t lastRenderedPct = 255;

  if (!c6LedForceRefresh && (now - lastC6LedRender < 40))
    return;
  lastC6LedRender = now;

  uint8_t pct = (uint8_t)constrain(c6LedBrightPct, 0, 100);
  uint32_t activeRgb = 0;

  if (pct == 0) {
    activeRgb = 0;
  } else if (c6PreviewUntilMs > now) {
    activeRgb = ((now / 125) % 2 == 0) ? c6PreviewColor : 0;
  } else {
    uint8_t modeIdx = (currentMotorStatus < 7) ? currentMotorStatus : 0;
    uint32_t modeCol = c6ModeColors[modeIdx];
    if (currentMotorStatus == MOTOR_FAILSAFE) {
      bool blinkOn = ((now % 500) < 250);
      activeRgb = blinkOn ? modeCol : 0;
    } else {
      activeRgb = modeCol;
    }
  }

  bool periodicRefresh = (now - lastRgbPushMs >= 500);
  if (c6LedForceRefresh || periodicRefresh ||
      activeRgb != lastRenderedPacked || pct != lastRenderedPct) {
    c6LedForceRefresh = false;
    lastRgbPushMs = now;
    lastRenderedPacked = activeRgb;
    lastRenderedPct = pct;
    if (pct == 0 || activeRgb == 0) {
      setRgbColor(0, 0, 0);
    } else {
      uint8_t r = (uint8_t)((((activeRgb >> 16) & 0xFF) * (uint32_t)pct) / 100);
      uint8_t g = (uint8_t)((((activeRgb >> 8) & 0xFF) * (uint32_t)pct) / 100);
      uint8_t b = (uint8_t)(((activeRgb & 0xFF) * (uint32_t)pct) / 100);
      setRgbColor(r, g, b);
    }
  }
}

void updateBleBuoyAndCheckIns(uint32_t now);

void triggerBleVisualFlash(uint32_t hexColor, uint32_t durationMs = 2500) {
  uint32_t now = millis();
  c6PreviewColor = hexColor;
  c6PreviewUntilMs = now + durationMs;
  c6LedForceRefresh = true;
  updateC6StatusLed(now);
#if defined(PIN_STROBE_LEDS) && (PIN_STROBE_LEDS >= 0)
  bleStripFlashColor = hexColor;
  bleStripFlashUntilMs = now + durationMs;
  ledForceRefresh = true;
#endif
}

#if defined(PIN_STROBE_LEDS) && (PIN_STROBE_LEDS >= 0)
static void renderNauticalAnimMask(uint8_t mask, uint32_t now, uint16_t nLeds,
                                   bool &wasLit) {
  static uint8_t lastMask = 0xFF;
  static uint8_t lastActiveBit = 0xFF;
  static uint8_t lastBuoyRole = 0xFF;
  static bool lastPhaseLit = false;

  mask &= 0x7F;
  if (mask == NAV_ANIM_OFF) {
    if (wasLit || lastMask != 0 || ledForceRefresh) {
      wasLit = false;
      lastMask = 0;
      lastActiveBit = 0;
      ledForceRefresh = false;
      strobeLeds.clear();
      strobeLeds.show();
    }
    return;
  }

  // Se Strobe Náutico (Bit 0) estiver selecionado:
  // - Quando isolado: duplo-flash branco (40ms ON, 60ms OFF, 40ms ON, 460ms
  // OFF)
  // - Quando combinado com outras animações: sobrepõe o duplo-flash branco na
  // janela ativa (0..40ms e 100..140ms)
  //   e executa as restantes animações nos 460ms restantes do ciclo!
  if (mask & NAV_ANIM_STROBE) {
    uint32_t strobePhase = now % 600;
    bool strobeFlash =
        (strobePhase < 40) || (strobePhase >= 100 && strobePhase < 140);
    uint8_t baseMask = mask & ~NAV_ANIM_STROBE;
    if (baseMask == 0) {
      if (strobeFlash != lastPhaseLit || lastMask != mask ||
          lastActiveBit != NAV_ANIM_STROBE || ledForceRefresh) {
        lastPhaseLit = strobeFlash;
        wasLit = strobeFlash;
        lastMask = mask;
        lastActiveBit = NAV_ANIM_STROBE;
        ledForceRefresh = false;
        uint32_t color = strobeFlash ? strobeLeds.Color(255, 255, 255) : 0;
        for (uint16_t i = 0; i < nLeds; i++) {
          strobeLeds.setPixelColor(i, color);
        }
        strobeLeds.show();
      }
      return;
    } else if (strobeFlash) {
      if (!lastPhaseLit || lastActiveBit != NAV_ANIM_STROBE ||
          lastMask != mask || ledForceRefresh) {
        lastPhaseLit = true;
        wasLit = true;
        lastMask = mask;
        lastActiveBit = NAV_ANIM_STROBE;
        ledForceRefresh = false;
        uint32_t color = strobeLeds.Color(255, 255, 255);
        for (uint16_t i = 0; i < nLeds; i++) {
          strobeLeds.setPixelColor(i, color);
        }
        strobeLeds.show();
      }
      return;
    } else if (lastActiveBit == NAV_ANIM_STROBE) {
      // Saiu da janela do flash Strobe -> forçar atualização da animação base
      ledForceRefresh = true;
    }
  }

  uint8_t baseMask = mask & ~NAV_ANIM_STROBE;
  uint8_t activeBits[6];
  uint8_t bitCount = 0;
  const uint8_t candidateBits[6] = {NAV_ANIM_NAV,     NAV_ANIM_BEACON,
                                    NAV_ANIM_RAINBOW, NAV_ANIM_CHASE,
                                    NAV_ANIM_POLICE,  NAV_ANIM_BUOY};
  for (uint8_t b = 0; b < 6; b++) {
    if (baseMask & candidateBits[b]) {
      // Se Boia estiver combinada com outra animação mas buoyLightRole for
      // NONE, ignorar o slot da boia para não criar pausa apagada
      if (candidateBits[b] == NAV_ANIM_BUOY &&
          buoyLightRole == BUOY_ROLE_NONE && baseMask != NAV_ANIM_BUOY) {
        continue;
      }
      activeBits[bitCount++] = candidateBits[b];
    }
  }

  if (bitCount == 0) {
    if (wasLit || lastMask != mask || ledForceRefresh) {
      wasLit = false;
      lastMask = mask;
      lastActiveBit = 0;
      ledForceRefresh = false;
      strobeLeds.clear();
      strobeLeds.show();
    }
    return;
  }

  uint8_t chosenBit =
      (bitCount == 1) ? activeBits[0] : activeBits[(now / 1800) % bitCount];
  if (chosenBit != lastActiveBit || lastMask != mask) {
    ledForceRefresh = true;
  }
  lastMask = mask;
  lastActiveBit = chosenBit;

  if (chosenBit == NAV_ANIM_NAV) {
    if (ledForceRefresh || !wasLit) {
      wasLit = true;
      lastPhaseLit = true;
      ledForceRefresh = false;
      uint16_t half = nLeds / 2;
      for (uint16_t i = 0; i < nLeds; i++) {
        strobeLeds.setPixelColor(i, (i < half) ? strobeLeds.Color(255, 0, 0)
                                               : strobeLeds.Color(0, 255, 0));
      }
      strobeLeds.show();
    }
  } else if (chosenBit == NAV_ANIM_BEACON) {
    uint32_t phase = now % 500;
    bool isOn = (phase < 250);
    if (isOn != lastPhaseLit || ledForceRefresh) {
      lastPhaseLit = isOn;
      wasLit = isOn;
      ledForceRefresh = false;
      uint32_t color = isOn ? strobeLeds.Color(255, 80, 0) : 0;
      for (uint16_t i = 0; i < nLeds; i++) {
        strobeLeds.setPixelColor(i, color);
      }
      strobeLeds.show();
    }
  } else if (chosenBit == NAV_ANIM_RAINBOW) {
    wasLit = true;
    lastPhaseLit = true;
    ledForceRefresh = false;
    uint16_t baseHue = (uint16_t)((now * 24UL) & 0xFFFF);
    for (uint16_t i = 0; i < nLeds; i++) {
      uint16_t pixelHue = baseHue + (i * 65536UL / (nLeds > 0 ? nLeds : 1));
      strobeLeds.setPixelColor(
          i, strobeLeds.gamma32(strobeLeds.ColorHSV(pixelHue)));
    }
    strobeLeds.show();
  } else if (chosenBit == NAV_ANIM_CHASE) {
    wasLit = true;
    lastPhaseLit = true;
    ledForceRefresh = false;
    uint8_t cR =
        (ledSolidR == 0 && ledSolidG == 0 && ledSolidB == 0) ? 6 : ledSolidR;
    uint8_t cG =
        (ledSolidR == 0 && ledSolidG == 0 && ledSolidB == 0) ? 182 : ledSolidG;
    uint8_t cB =
        (ledSolidR == 0 && ledSolidG == 0 && ledSolidB == 0) ? 212 : ledSolidB;
    uint16_t periodSteps = (nLeds > 1) ? ((nLeds - 1) * 2) : 1;
    uint16_t step = (now / 70) % periodSteps;
    int head = (step < nLeds) ? step : (periodSteps - step);
    for (uint16_t i = 0; i < nLeds; i++) {
      int dist = abs((int)i - head);
      if (dist == 0) {
        strobeLeds.setPixelColor(i, strobeLeds.Color(cR, cG, cB));
      } else if (dist == 1) {
        strobeLeds.setPixelColor(i, strobeLeds.Color(cR / 4, cG / 4, cB / 4));
      } else if (dist == 2) {
        strobeLeds.setPixelColor(i,
                                 strobeLeds.Color(cR / 16, cG / 16, cB / 16));
      } else {
        strobeLeds.setPixelColor(i, 0);
      }
    }
    strobeLeds.show();
  } else if (chosenBit == NAV_ANIM_POLICE) {
    wasLit = true;
    lastPhaseLit = true;
    ledForceRefresh = false;
    bool side = ((now / 120) % 2) == 0;
    uint16_t half = nLeds / 2;
    if (half == 0)
      half = 1;
    for (uint16_t i = 0; i < nLeds; i++) {
      bool firstHalf = (i < half);
      strobeLeds.setPixelColor(i, (firstHalf == side)
                                      ? strobeLeds.Color(255, 0, 0)
                                      : strobeLeds.Color(0, 40, 255));
    }
    strobeLeds.show();
  } else if (chosenBit == NAV_ANIM_BUOY) {
    if (buoyLightRole == BUOY_ROLE_NONE) {
      if (wasLit || lastBuoyRole != buoyLightRole || ledForceRefresh) {
        wasLit = false;
        lastPhaseLit = false;
        lastBuoyRole = buoyLightRole;
        ledForceRefresh = false;
        strobeLeds.clear();
        strobeLeds.show();
      }
    } else {
      bool isOn = ((now % 2000) < 1600);
      if (isOn != lastPhaseLit || lastBuoyRole != buoyLightRole ||
          ledForceRefresh) {
        lastPhaseLit = isOn;
        wasLit = isOn;
        lastBuoyRole = buoyLightRole;
        ledForceRefresh = false;
        if (!isOn) {
          strobeLeds.clear();
        } else if (buoyLightRole == BUOY_ROLE_GATE) {
          uint16_t half = nLeds / 2;
          if (half == 0)
            half = 1;
          for (uint16_t i = 0; i < nLeds; i++) {
            strobeLeds.setPixelColor(i, (i < half)
                                            ? strobeLeds.Color(255, 0, 0)
                                            : strobeLeds.Color(0, 255, 0));
          }
        } else {
          uint32_t color = 0;
          switch (buoyLightRole) {
          case BUOY_ROLE_PORT:
            color = strobeLeds.Color(255, 0, 0);
            break;
          case BUOY_ROLE_STARBOARD:
            color = strobeLeds.Color(0, 255, 0);
            break;
          case BUOY_ROLE_START:
            color = strobeLeds.Color(255, 180, 0);
            break;
          case BUOY_ROLE_FINISH:
            color = strobeLeds.Color(0, 140, 255);
            break;
          default:
            color = 0;
            break;
          }
          for (uint16_t i = 0; i < nLeds; i++) {
            strobeLeds.setPixelColor(i, color);
          }
        }
        strobeLeds.show();
      }
    }
  }
}
#endif

void updateStrobeLeds(uint32_t now) {
#if defined(PIN_STROBE_LEDS) && (PIN_STROBE_LEDS >= 0)
  static uint32_t lastStrobeRender = 0;
  if (!ledForceRefresh && (now - lastStrobeRender < 25))
    return;
  lastStrobeRender = now;

  static bool wasLit = false;
  static LedStripTestMode lastRenderedMode = LED_MODE_OFF;
  uint16_t nLeds = strobeLeds.numPixels();
  if (nLeds == 0)
    nLeds = ledStripCount;

  if (ledStripBrightPct == 0) {
    if (wasLit || ledForceRefresh) {
      wasLit = false;
      ledForceRefresh = false;
      strobeLeds.clear();
      strobeLeds.show();
    }
    return;
  }

  // Prioridade 1: Alarme ativo (manual ou comando) ou Teste Strobe Náutico ->
  // Estroboscópio náutico branco duplo-flash
  if (actuators.isAlarmActive() || ledTestMode == LED_MODE_STROBE) {
    if (lastRenderedMode != LED_MODE_STROBE) {
      lastRenderedMode = LED_MODE_STROBE;
      ledForceRefresh = true;
    }
    renderNauticalAnimMask(NAV_ANIM_STROBE, now, nLeds, wasLit);
  }
  // Prioridade 1.5: Flash visual temporário de ponte BLE (Relógio <-> Rover <-> Site)
  else if (bleStripFlashUntilMs > now) {
    static bool lastBleFlashOn = false;
    bool flashOn = ((now / 125) % 2) == 0;
    if (ledForceRefresh || flashOn != lastBleFlashOn || lastRenderedMode != LED_MODE_SOLID) {
      lastBleFlashOn = flashOn;
      wasLit = flashOn;
      lastRenderedMode = LED_MODE_SOLID;
      ledForceRefresh = false;
      uint32_t c = flashOn
                       ? strobeLeds.Color((bleStripFlashColor >> 16) & 0xFF,
                                          (bleStripFlashColor >> 8) & 0xFF,
                                          bleStripFlashColor & 0xFF)
                       : 0;
      for (uint16_t i = 0; i < nLeds; i++) {
        strobeLeds.setPixelColor(i, c);
      }
      strobeLeds.show();
    }
  }
  // Prioridade 2: Modos de Teste e Sinalização Interativos
  else if (ledTestMode == LED_MODE_SOLID) {
    if (lastRenderedMode != LED_MODE_SOLID || ledForceRefresh || !wasLit) {
      wasLit = true;
      lastRenderedMode = LED_MODE_SOLID;
      ledForceRefresh = false;
      uint32_t color = strobeLeds.Color(ledSolidR, ledSolidG, ledSolidB);
      for (uint16_t i = 0; i < nLeds; i++) {
        strobeLeds.setPixelColor(i, color);
      }
      strobeLeds.show();
    }
  } else if (ledTestMode == LED_MODE_RAINBOW) {
    if (lastRenderedMode != LED_MODE_RAINBOW) {
      lastRenderedMode = LED_MODE_RAINBOW;
      ledForceRefresh = true;
    }
    renderNauticalAnimMask(NAV_ANIM_RAINBOW, now, nLeds, wasLit);
  } else if (ledTestMode == LED_MODE_CHASE) {
    if (lastRenderedMode != LED_MODE_CHASE) {
      lastRenderedMode = LED_MODE_CHASE;
      ledForceRefresh = true;
    }
    renderNauticalAnimMask(NAV_ANIM_CHASE, now, nLeds, wasLit);
  } else if (ledTestMode == LED_MODE_NAV) {
    if (lastRenderedMode != LED_MODE_NAV) {
      lastRenderedMode = LED_MODE_NAV;
      ledForceRefresh = true;
    }
    renderNauticalAnimMask(NAV_ANIM_NAV, now, nLeds, wasLit);
  } else if (ledTestMode == LED_MODE_BEACON) {
    if (lastRenderedMode != LED_MODE_BEACON) {
      lastRenderedMode = LED_MODE_BEACON;
      ledForceRefresh = true;
    }
    renderNauticalAnimMask(NAV_ANIM_BEACON, now, nLeds, wasLit);
  } else if (ledTestMode == LED_MODE_POLICE) {
    if (lastRenderedMode != LED_MODE_POLICE) {
      lastRenderedMode = LED_MODE_POLICE;
      ledForceRefresh = true;
    }
    renderNauticalAnimMask(NAV_ANIM_POLICE, now, nLeds, wasLit);
  } else if (ledTestMode == LED_MODE_MASK) {
    if (lastRenderedMode != LED_MODE_MASK) {
      lastRenderedMode = LED_MODE_MASK;
      ledForceRefresh = true;
    }
    renderNauticalAnimMask(ledTestMask, now, nLeds, wasLit);
  }
  // Prioridade 3: Execução Automática por Modo de Operação (0=IDLE ..
  // 6=FAILSAFE) Permite executar qualquer animação ou combinação de animações
  // configurada para o modo atual!
  else {
    if (lastRenderedMode != LED_MODE_OFF) {
      lastRenderedMode = LED_MODE_OFF;
      ledForceRefresh = true;
    }
    uint8_t modeIdx = (currentMotorStatus < 7) ? currentMotorStatus : 0;
    uint8_t activeMask = ledModeAnims[modeIdx];
    renderNauticalAnimMask(activeMask, now, nLeds, wasLit);
  }
#endif
}

void sendLoRaTelemetry() {
  if (!loraReady)
    return;

  PacketTelemetry packet;
  memset(&packet, 0, sizeof(packet));

  packet.magic = LORA_MAGIC_BYTE;
  packet.msg_type = MSG_TELEMETRY;
  packet.rover_id = roverId;
  packet.seq_num = telemetrySeq++;

  packet.lat_deg7 = gps.getLatDeg7();
  packet.lng_deg7 = gps.getLngDeg7();
  packet.speed_cm_s = static_cast<uint16_t>(gps.getSpeedKnots() * 51.4444f);
  packet.heading_deg10 = static_cast<uint16_t>(gps.getHeading() * 10.0f);
  packet.satellites = gps.getSatellites();
  packet.fix_quality = gps.getFixQuality();

  packet.battery_mv = battery.getVoltageMv();
  packet.battery_pct = battery.getPercentage();
  packet.motor_status = currentMotorStatus;
  packet.anchor_status = actuators.getAnchorStatus();
  packet.anchor_depth_cm = actuators.getAnchorDepthCm();
  packet.last_cmd_id = lastExecutedCommandId;

  // Telemetria BNO055 9-DOF IMU / Bússola + Estado Home/RTL (Bit 6)
  packet.roll_deg10 = static_cast<int16_t>(roundf(compass.getRoll() * 10.0f));
  packet.pitch_deg10 = static_cast<int16_t>(roundf(compass.getPitch() * 10.0f));
  packet.compass_flags = pack_compass_flags(
      compass.isReady(), compass.getCalSys(), compass.getCalMag(),
      compass.getCalGyro(), compass.getCalAccel(), hasHomeSet);

  // Telemetria do Anemómetro Magnético Coaxial (TWS/TWD ou AWS/AWA + Rajada 3s)
  float wSpd = anemometer.getEffectiveSpeedKnots();
  float wGust = anemometer.getGustKnots();
  float wDir = anemometer.getEffectiveDirDeg();
  while (wDir >= 360.0f)
    wDir -= 360.0f;
  while (wDir < 0.0f)
    wDir += 360.0f;
  packet.wind_speed_kn10 =
      static_cast<uint16_t>(constrain(roundf(wSpd * 10.0f), 0.0f, 6500.0f));
  packet.wind_gust_kn10 =
      static_cast<uint16_t>(constrain(roundf(wGust * 10.0f), 0.0f, 6500.0f));
  packet.wind_dir_deg10 =
      static_cast<uint16_t>(constrain(roundf(wDir * 10.0f), 0.0f, 3599.0f));
  packet.wind_flags =
      pack_wind_flags(anemometer.isReady(), anemometer.isTrueWindValid(),
                      anemometer.getMagStatus(), anemometer.isDirReady(),
                      anemometer.isSpdReady());

  packet.drift_dist_dm = static_cast<uint16_t>(
      constrain(roundf(currentDriftM * 10.0f), 0.0f, 65535.0f));
  float dBrg = currentDriftBearingDeg;
  while (dBrg >= 360.0f)
    dBrg -= 360.0f;
  while (dBrg < 0.0f)
    dBrg += 360.0f;
  packet.drift_bearing_deg10 =
      static_cast<uint16_t>(constrain(roundf(dBrg * 10.0f), 0.0f, 3599.0f));
  packet.drift_flags =
      pack_drift_flags(repositionState, anchorRefValid, anchorDragAlert);
  packet.watch_radius_m = anchorWatchRadiusM;

  packet.checksum =
      calculate_checksum(reinterpret_cast<const uint8_t *>(&packet),
                         sizeof(packet) - sizeof(packet.checksum));

  txTelemCount++;
  radio.standby();
  radio.transmit(reinterpret_cast<uint8_t *>(&packet), sizeof(packet));
  packetReceived = false;
  radio.startReceive();
  lastTelemetryTime = millis();
  sendLoraStatToMaster();
}

void updateBleBuoyAndCheckIns(uint32_t now) {
  if (!bleBuoy.isActive()) {
    return;
  }
  bleBuoy.maintain(now);

  // Avanço local do cronómetro oficial da regata (1 Hz) entre atualizações
  if ((bleRaceState == WD_RACE_COUNTDOWN || bleRaceState == WD_RACE_GO) &&
      bleRaceSec != 0xFFFF && (now - bleRaceLastTickMs >= 1000)) {
    uint32_t elapsed = (now - bleRaceLastTickMs) / 1000;
    bleRaceLastTickMs += elapsed * 1000;
    if (bleRaceState == WD_RACE_COUNTDOWN) {
      if (elapsed >= bleRaceSec) {
        bleRaceState = WD_RACE_GO;
        bleRaceSec = static_cast<uint16_t>(elapsed - bleRaceSec);
      } else {
        bleRaceSec = static_cast<uint16_t>(bleRaceSec - elapsed);
      }
    } else if (bleRaceState == WD_RACE_GO) {
      uint32_t nextSec = static_cast<uint32_t>(bleRaceSec) + elapsed;
      bleRaceSec = (nextSec <= 3600) ? static_cast<uint16_t>(nextSec) : 3600;
    }
  }

  // Atualizar pacote BLE Beacon de 24 bytes a cada 500 ms
  if (now - lastBleAdvUpdateMs >= 500) {
    lastBleAdvUpdateMs = now;
    WdBleBeaconV1 pkt;
    memset(&pkt, 0, sizeof(pkt));

    bool gpsValid = gps.hasFix();
    bool windValid = anemometer.isReady() && anemometer.isDirReady();
    bool timerActive =
        (bleRaceState == WD_RACE_COUNTDOWN || bleRaceState == WD_RACE_GO);

    pkt.version_flags =
        wd_ble_pack_version_flags(gpsValid, windValid, timerActive, false);
    pkt.rover_id = roverId;
#if defined(PIN_STROBE_LEDS) && (PIN_STROBE_LEDS >= 0)
    pkt.buoy_role = buoyLightRole;
#else
    pkt.buoy_role = BUOY_ROLE_NONE;
#endif
    pkt.buoy_seq = bleBuoySeq;
    pkt.lat_deg7 = gpsValid ? gps.getLatDeg7() : 0;
    pkt.lng_deg7 = gpsValid ? gps.getLngDeg7() : 0;

    if (windValid) {
      float wDir = anemometer.getEffectiveDirDeg();
      while (wDir >= 360.0f)
        wDir -= 360.0f;
      while (wDir < 0.0f)
        wDir += 360.0f;
      pkt.wind_dir_deg =
          static_cast<uint16_t>(constrain(roundf(wDir), 0.0f, 359.0f));
      if (anemometer.isSpdReady()) {
        float wSpd = anemometer.getEffectiveSpeedKnots();
        pkt.wind_kt_x2 =
            static_cast<uint8_t>(constrain(roundf(wSpd * 2.0f), 0.0f, 254.0f));
      } else {
        pkt.wind_kt_x2 = 0xFF;
      }
    } else {
      pkt.wind_dir_deg = 0xFFFF;
      pkt.wind_kt_x2 = 0xFF;
    }

    pkt.race_state = bleRaceState;
    pkt.race_sec = bleRaceSec;
    pkt.battery_pct = battery.getPercentage();
    pkt.motor_anchor = static_cast<uint8_t>(
        ((currentMotorStatus & 0x0F) << 4) |
        (actuators.getAnchorStatus() & 0x0F));
    pkt.circuit_id = bleCircuitId;
    pkt.crc16 = wd_ble_crc16(reinterpret_cast<const uint8_t *>(&pkt),
                             sizeof(pkt) - sizeof(pkt.crc16));
    bleBuoy.updateBeacon(pkt);
  }

  // Encaminhar Check-Ins BLE de atletas (Relógio -> Boia -> LoRa -> Base)
  WdBleCheckInV1 ci;
  while (bleBuoy.popCheckIn(ci)) {
    uint8_t wpIdx = (ci.flags_wp >> 4) & 0x0F;
    uint8_t passType = ci.flags_wp & 0x0F;
    uint8_t roleNow = BUOY_ROLE_NONE;
#if defined(PIN_STROBE_LEDS) && (PIN_STROBE_LEDS >= 0)
    roleNow = buoyLightRole;
#endif
    char line[96];
    snprintf(line, sizeof(line), "BLE_CHECKIN:%lu:%u:%u:%u:%u\n",
             (unsigned long)ci.rider_id, roleNow, ci.speed_cm_s, wpIdx,
             passType);
    interSerial.print(line);

    if (loraReady) {
      static uint8_t roverCheckInSeq = 0;
      if (++roverCheckInSeq == 0) {
        roverCheckInSeq = 1;
      }
      PacketRiderCheckIn loraCi;
      memset(&loraCi, 0, sizeof(loraCi));
      loraCi.magic = LORA_MAGIC_BYTE;
      loraCi.msg_type = MSG_RIDER_CHECKIN;
      loraCi.rover_id = roverId;
      loraCi.buoy_role = roleNow;
      loraCi.rider_id = ci.rider_id;
      loraCi.lat_deg7 = ci.lat_deg7;
      loraCi.lng_deg7 = ci.lng_deg7;
      loraCi.speed_cm_s = ci.speed_cm_s;
      loraCi.flags_wp = ci.flags_wp;
      loraCi.reserved[0] = roverCheckInSeq;
      loraCi.checksum = calculate_checksum(
          reinterpret_cast<const uint8_t *>(&loraCi),
          sizeof(loraCi) - sizeof(loraCi.checksum));
      for (int txTry = 0; txTry < 2; txTry++) {
        radio.standby();
        radio.transmit(reinterpret_cast<uint8_t *>(&loraCi), sizeof(loraCi));
        packetReceived = false;
        radio.startReceive();
        if (txTry == 0) {
          delay(40);
        }
      }
    }

    triggerBleVisualFlash((passType == WD_PASS_ACK) ? 0x10B981 : 0x00E5FF, 2500);

    printLog("[BLE] %s rider=%lu wp=%u pass=%u (%s) val=%u\n",
             (passType == WD_PASS_ACK) ? "ACK" : "Check-In",
             (unsigned long)ci.rider_id, wpIdx, passType,
             wd_ble_pass_type_label(passType), (unsigned)ci.speed_cm_s);
    sendBleStatToMaster();
  }
}

void processIncomingLoRa(uint8_t *buffer, int len) {
  if (len < 4)
    return;
  if (buffer[0] != LORA_MAGIC_BYTE)
    return;

  uint8_t msgType = buffer[1];
  uint8_t targetRoverId = buffer[2];
  if (targetRoverId != 0xFF && targetRoverId != roverId)
    return;

  lastRssi = radio.getRSSI();
  lastSnr = radio.getSNR();
  rxPollCount++;
  lastRxBaseMs = millis();
  lastControlReceivedTime = millis();

  if (msgType == MSG_POLL_REQUEST) {
    printLog("[C6 ROVER] <<< LoRa Poll da Base recebido! A "
             "responder com "
             "telemetria (TX #%u)\n",
             telemetrySeq);
    sendLoRaTelemetry();
    sendLoraStatToMaster();
    return;
  }

  if (msgType == MSG_MANUAL_CONTROL &&
      len >= (int)sizeof(PacketManualControl)) {
    PacketManualControl *ctrl = reinterpret_cast<PacketManualControl *>(buffer);
    uint16_t calc = calculate_checksum(buffer, sizeof(PacketManualControl) -
                                                   sizeof(ctrl->checksum));
    if (ctrl->checksum != 0 && calc != ctrl->checksum)
      return;

    lastLoRaControlMs = millis();
    uint8_t prevStatus = currentMotorStatus;
    if (ctrl->mode_request == MOTOR_IDLE && ctrl->throttle == 0 &&
        ctrl->rudder == 0) {
      actuators.stopMotor();
      actuators.centerRudder();
      currentMotorStatus = MOTOR_IDLE;
      cancelRepositionState(false);
    } else {
      // Override manual incondicional: sobrepõe-se sempre a qualquer modo
      // autónomo (HOLD / GOTO / RTL / ANCHORED)
      currentMotorStatus = MOTOR_MANUAL;
      cancelRepositionState(ctrl->throttle != 0);
      actuators.setThrottle(ctrl->throttle);
      actuators.setRudder(ctrl->rudder);
    }
    static int8_t lastLoRaJog = 0;
    if (ctrl->anchor_jog != lastLoRaJog || ctrl->anchor_jog != 0) {
      actuators.jogWinch(ctrl->anchor_jog);
      lastLoRaJog = ctrl->anchor_jog;
    }
    static uint32_t lastCtrlFeedbackMs = 0;
    if (currentMotorStatus != prevStatus) {
      c6LedForceRefresh = true;
      if (millis() - lastCtrlFeedbackMs >= 200) {
        lastCtrlFeedbackMs = millis();
        delay(10);
        sendLoRaTelemetry();
      }
    }
    static uint32_t lastCtrlRgbMs = 0;
    if (millis() - lastCtrlRgbMs >= 1000) {
      lastCtrlRgbMs = millis();
      c6LedForceRefresh = true;
    }
    printLog("[C6 ROVER] <<< LoRa CTRL recebido: Thr=%d%%, "
             "Rud=%d%%, Jog=%d "
             "(RSSI=%.1f dBm)\n",
             ctrl->throttle, ctrl->rudder, ctrl->anchor_jog, lastRssi);
    sendLoraStatToMaster();
  } else if (msgType == MSG_ACTION_COMMAND &&
             len >= (int)sizeof(PacketActionCommand)) {
    PacketActionCommand *cmd = reinterpret_cast<PacketActionCommand *>(buffer);
    uint16_t calc = calculate_checksum(buffer, sizeof(PacketActionCommand) -
                                                   sizeof(cmd->checksum));
    if (cmd->checksum != 0 && calc != cmd->checksum)
      return;

    bool duplicateCmd =
        (cmd->command_id != 0 && cmd->command_id == lastExecutedCommandId);
    lastExecutedCommandId = cmd->command_id;
    printLog("[C6 ROVER] <<< LoRa ACAO recebida: CmdID=#%u | "
             "Acao=%u (%s) | "
             "Depth=%u cm\n",
             cmd->command_id, cmd->action, get_action_str(cmd->action),
             cmd->target_depth_cm);

    switch (cmd->action) {
    case ACTION_HOLD_STATION:
      cancelRepositionState(false);
      if (cmd->target_lat_deg7 != 0 || cmd->target_lng_deg7 != 0) {
        stationTargetLat = cmd->target_lat_deg7 / 10000000.0;
        stationTargetLng = cmd->target_lng_deg7 / 10000000.0;
      } else if (!duplicateCmd ||
                 currentMotorStatus != MOTOR_HOLDING_STATION) {
        stationTargetLat = gps.getLatitude();
        stationTargetLng = gps.getLongitude();
      }
      currentMotorStatus = MOTOR_HOLDING_STATION;
      c6LedForceRefresh = true;
      break;
    case ACTION_STOP:
      cancelRepositionState(true);
      actuators.emergencyStop();
      currentMotorStatus = MOTOR_IDLE;
      c6LedForceRefresh = true;
      break;
    case ACTION_DROP_ANCHOR:
      actuators.stopMotor();
      actuators.centerRudder();
      cancelRepositionState(false);
      if (!duplicateCmd || currentMotorStatus != MOTOR_ANCHORED) {
        anchorDropDepthCm = cmd->target_depth_cm;
        uint16_t effDepthCm = (cmd->target_depth_cm > 0)
                                  ? cmd->target_depth_cm
                                  : actuators.getAnchorDepthCm();
        anchorWatchRadiusM =
            (cmd->duration_s >= 5 && cmd->duration_s <= 60)
                ? static_cast<uint8_t>(cmd->duration_s)
                : computeAnchorWatchRadiusM(effDepthCm);
        anchorWatchRefreshedOnDeploy = false;
        if (cmd->target_lat_deg7 != 0 || cmd->target_lng_deg7 != 0) {
          anchorRefLat = cmd->target_lat_deg7 / 10000000.0;
          anchorRefLng = cmd->target_lng_deg7 / 10000000.0;
          anchorRefValid = true;
        } else if ((navTargetLat != 0.0 || navTargetLng != 0.0) &&
                   gps.hasFix() &&
                   gps.distanceTo(navTargetLat, navTargetLng) <= 200.0) {
          anchorRefLat = navTargetLat;
          anchorRefLng = navTargetLng;
          anchorRefValid = true;
        } else if (gps.hasFix()) {
          anchorRefLat = gps.getLatitude();
          anchorRefLng = gps.getLongitude();
          anchorRefValid = true;
        } else {
          anchorRefValid = false;
        }
        actuators.commandDropAnchor(cmd->target_depth_cm);
      }
      currentMotorStatus = MOTOR_ANCHORED;
      c6LedForceRefresh = true;
      break;
    case ACTION_RETRIEVE_ANCHOR:
      cancelRepositionState(true);
      actuators.stopMotor();
      actuators.centerRudder();
      if (!duplicateCmd) {
        actuators.commandRetractAnchor();
      }
      currentMotorStatus = MOTOR_IDLE;
      c6LedForceRefresh = true;
      break;
    case ACTION_STOP_ANCHOR:
      actuators.stopWinch();
      break;
    case ACTION_NAVIGATE:
      cancelRepositionState(true);
      if (cmd->target_lat_deg7 != 0 || cmd->target_lng_deg7 != 0) {
        navTargetLat = cmd->target_lat_deg7 / 10000000.0;
        navTargetLng = cmd->target_lng_deg7 / 10000000.0;
        currentMotorStatus = MOTOR_MOVING_TO_TARGET;
        c6LedForceRefresh = true;
      } else if (navTargetLat != 0.0 || navTargetLng != 0.0) {
        currentMotorStatus = MOTOR_MOVING_TO_TARGET;
        c6LedForceRefresh = true;
      }
      break;
    case ACTION_RTL:
      cancelRepositionState(true);
      if (cmd->target_lat_deg7 != 0 || cmd->target_lng_deg7 != 0) {
        setRoverHome(cmd->target_lat_deg7 / 10000000.0,
                     cmd->target_lng_deg7 / 10000000.0);
      } else if (!hasHomeSet && gps.hasHome()) {
        homeLat = gps.getHomeLatitude();
        homeLng = gps.getHomeLongitude();
        hasHomeSet = true;
      }
      if (hasHomeSet) {
        navTargetLat = homeLat;
        navTargetLng = homeLng;
        currentMotorStatus = MOTOR_RTL;
        c6LedForceRefresh = true;
        printLog("[C6 ROVER] ★ RTL ATIVADO -> Regressar a Home (%.6f, %.6f)\n",
                 homeLat, homeLng);
      } else {
        actuators.stopMotor();
        actuators.centerRudder();
        currentMotorStatus = MOTOR_IDLE;
        c6LedForceRefresh = true;
        printLog("[C6 ROVER] ⚠ RTL sem Home definido -> Paragem segura "
                 "(IDLE)!\n");
      }
      break;
    case ACTION_SET_HOME:
      if (cmd->target_lat_deg7 != 0 || cmd->target_lng_deg7 != 0) {
        setRoverHome(cmd->target_lat_deg7 / 10000000.0,
                     cmd->target_lng_deg7 / 10000000.0);
        printLog(
            "[C6 ROVER] ★ Posicao Home/RTL definida via LoRa (coordenadas): "
            "%.6f, %.6f\n",
            homeLat, homeLng);
      } else if (setRoverHomeFromCurrentGps()) {
        printLog("[C6 ROVER] ★ Posicao Home/RTL definida via LoRa (GPS atual): "
                 "%.6f, %.6f\n",
                 homeLat, homeLng);
      } else {
        printLog(
            "[C6 ROVER] ⚠ SET_HOME via LoRa: Sem coordenadas GPS validas!\n");
      }
      break;
    case ACTION_ALARM:
      if (!duplicateCmd) {
        actuators.triggerAlarm(cmd->duration_s > 0 ? cmd->duration_s : 10);
      }
      break;
    case ACTION_PING:
      break;
    case ACTION_MANUAL:
      cancelRepositionState(false);
      if (!duplicateCmd || currentMotorStatus != MOTOR_MANUAL) {
        actuators.stopMotor();
        actuators.centerRudder();
      }
      currentMotorStatus = MOTOR_MANUAL;
      lastControlReceivedTime = millis();
      c6LedForceRefresh = true;
      break;
    case 13: // RELAX RACK
      actuators.relaxRack();
      break;
    case 14: // WINCH LOWER
      actuators.setWinchMicroseconds(1200);
      break;
    case 15: // ZERO ANCHOR
      if (!duplicateCmd) {
        actuators.zeroAnchorCounter();
      }
      break;
    case 16: // ENGAGE RACK
      actuators.engageRack();
      break;
    case 17: // RELEASE RACK
      actuators.releaseRack();
      break;
    case ACTION_SET_BUOY_ROLE: { // 18: SET BUOY ROLE (LEDs de Regata)
#if defined(PIN_STROBE_LEDS) && (PIN_STROBE_LEDS >= 0)
      uint8_t newRole =
          (uint8_t)(cmd->target_depth_cm > 0 ? cmd->target_depth_cm
                                             : cmd->duration_s);
      if (newRole > BUOY_ROLE_GATE)
        newRole = BUOY_ROLE_NONE;
      buoyLightRole = newRole;
      c6Prefs.putUChar("buoy_role", buoyLightRole);
      ledTestMode = LED_MODE_OFF;
      ledForceRefresh = true;
      updateStrobeLeds(millis());
      printLog("[C6 ROVER] ★ Funcao de Boia nos LEDs definida via LoRa: %u "
               "(%s)\n",
               buoyLightRole, get_buoy_light_role_str(buoyLightRole));
#endif
      break;
    }
    case ACTION_SET_LED_ANIMS: { // 20: SET LED MODE ANIMATIONS (0..6)
#if defined(PIN_STROBE_LEDS) && (PIN_STROBE_LEDS >= 0)
      uint8_t unpacked[7];
      if (unpack_led_mode_anims(cmd->target_lat_deg7, cmd->target_lng_deg7,
                                unpacked)) {
        for (uint8_t i = 0; i < 7; i++) {
          ledModeAnims[i] = unpacked[i] & 0x7F;
          char key[12];
          snprintf(key, sizeof(key), "led_m%u", i);
          c6Prefs.putUChar(key, ledModeAnims[i]);
        }
      } else if (cmd->target_depth_cm < 7) {
        uint8_t mIdx = (uint8_t)cmd->target_depth_cm;
        ledModeAnims[mIdx] = (uint8_t)(cmd->duration_s & 0x7F);
        char key[12];
        snprintf(key, sizeof(key), "led_m%u", mIdx);
        c6Prefs.putUChar(key, ledModeAnims[mIdx]);
      }
      ledTestMode = LED_MODE_OFF;
      ledForceRefresh = true;
      updateStrobeLeds(millis());
      char syncMsg[96];
      snprintf(syncMsg, sizeof(syncMsg), "LED_MODES:%u:%u:%u:%u:%u:%u:%u\n",
               ledModeAnims[0], ledModeAnims[1], ledModeAnims[2],
               ledModeAnims[3], ledModeAnims[4], ledModeAnims[5],
               ledModeAnims[6]);
      interSerial.print(syncMsg);
      printLog("[C6 ROVER] ★ Animacoes Nauticas por Modo definidas via LoRa: "
               "[%u, %u, %u, %u, %u, %u, %u]\n",
               ledModeAnims[0], ledModeAnims[1], ledModeAnims[2],
               ledModeAnims[3], ledModeAnims[4], ledModeAnims[5],
               ledModeAnims[6]);
#endif
      break;
    }
    case ACTION_BLE_SIGNAL: { // 21: SITE -> BASE -> ROVER -> WATCH (BLE Beacon)
      uint8_t sigState = (cmd->target_depth_cm <= WD_RACE_PING)
                             ? static_cast<uint8_t>(cmd->target_depth_cm)
                             : WD_RACE_IDLE;
      uint16_t sigSec = cmd->duration_s;
      if (sigState != WD_RACE_COUNTDOWN && sigState != WD_RACE_GO &&
          sigSec == 0 && cmd->command_id != 0) {
        sigSec = cmd->command_id;
      }
      bleRaceState = sigState;
      bleRaceSec = sigSec;
      if (cmd->target_lat_deg7 != 0) {
        bleCircuitId = static_cast<uint16_t>(cmd->target_lat_deg7 & 0xFFFF);
        uint8_t bSeq = static_cast<uint8_t>((cmd->target_lat_deg7 >> 16) & 0xFF);
        if (bSeq > 0) {
          bleBuoySeq = bSeq;
        }
      }
      bleRaceLastTickMs = millis();
      lastBleAdvUpdateMs = 0;
      updateBleBuoyAndCheckIns(millis());

      uint32_t sigColor = 0x06B6D4; // IDLE = Ciano
      switch (sigState) {
      case WD_RACE_PING:
        sigColor = 0xEC4899; // Magenta
        break;
      case WD_RACE_COUNTDOWN:
        sigColor = 0xF59E0B; // Âmbar
        break;
      case WD_RACE_GO:
        sigColor = 0x10B981; // Verde
        break;
      case WD_RACE_AP:
        sigColor = 0xF97316; // Laranja
        break;
      case WD_RACE_RECALL:
        sigColor = 0xEAB308; // Amarelo
        break;
      case WD_RACE_ABORT:
        sigColor = 0xEF4444; // Vermelho
        break;
      default:
        break;
      }
      triggerBleVisualFlash(sigColor, 2800);

      char sigLine[64];
      snprintf(sigLine, sizeof(sigLine), "BLE_SIGNAL:%u:%u:%u\n", sigState,
               sigSec, cmd->command_id);
      interSerial.print(sigLine);
      printLog("[C6 ROVER] ★ Sinal BLE %s (sec/id=%u, cmd=#%u) -> Relógio\n",
               wd_ble_race_state_label(sigState), sigSec, cmd->command_id);
      sendBleStatToMaster();
      break;
    }
    case ACTION_REPOSITION_BUOY: { // 22: Operador aprovou recolocação segura
      if (!duplicateCmd || repositionState == REPOS_NONE ||
          repositionState == REPOS_REQUESTED) {
        double tgtLat = 0.0;
        double tgtLng = 0.0;
        if (cmd->target_lat_deg7 != 0 || cmd->target_lng_deg7 != 0) {
          tgtLat = cmd->target_lat_deg7 / 10000000.0;
          tgtLng = cmd->target_lng_deg7 / 10000000.0;
        } else if (anchorRefValid) {
          tgtLat = anchorRefLat;
          tgtLng = anchorRefLng;
        } else if (navTargetLat != 0.0 || navTargetLng != 0.0) {
          tgtLat = navTargetLat;
          tgtLng = navTargetLng;
        }

        if (tgtLat == 0.0 && tgtLng == 0.0) {
          printLog("[C6 ROVER] ⚠ REPOSITION_BUOY ignorado: sem coordenadas alvo validas!\n");
          break;
        }

        reposTargetLat = tgtLat;
        reposTargetLng = tgtLng;
        reposDropDepthCm =
            (cmd->target_depth_cm > 0) ? cmd->target_depth_cm : anchorDropDepthCm;
        actuators.stopMotor();
        actuators.centerRudder();
        anchorDragAlert = false;
        anchorDragStartMs = 0;
        repositionState = REPOS_RETRACTING_ANCHOR;
        reposPhaseStartMs = millis();
        currentMotorStatus = MOTOR_IDLE;
        c6LedForceRefresh = true;

        if (actuators.getAnchorStatus() != ANCHOR_RETRACTED) {
          actuators.commandRetractAnchor();
        }
        printLog("[C6 ROVER] ★ RECOLOCACAO APROVADA -> 1) A recolher ancora "
                 "(motor bloqueado) para alvo (%.6f, %.6f) depth=%ucm\n",
                 reposTargetLat, reposTargetLng, reposDropDepthCm);
      }
      break;
    }
    case ACTION_DISMISS_DRAG: { // 23: Operador aceitou nova posição da boia
      if (gps.hasFix()) {
        anchorRefLat = gps.getLatitude();
        anchorRefLng = gps.getLongitude();
        anchorRefValid = true;
      }
      anchorDragAlert = false;
      anchorDragStartMs = 0;
      currentDriftM = 0.0f;
      currentDriftBearingDeg = 0.0f;
      repositionState = REPOS_DISMISSED;
      reposPhaseStartMs = millis();
      printLog("[C6 ROVER] ★ Alerta de deriva aceite pelo operador -> Nova "
               "referencia de ancora (%.6f, %.6f)\n",
               anchorRefLat, anchorRefLng);
      break;
    }
    default:
      break;
    }

    // Responder imediatamente com Telemetria LoRa atualizada para a
    // Base confirmar a ação
    delay(15);
    sendLoRaTelemetry();
    lastTelemetryTime = millis();
    sendLoraStatToMaster();
  }
}

void updateAnchorDriftAndReposition(uint32_t now) {
  // 1. Calcular telemetria de deriva ao vivo em função do estado ativo
  if (!gps.hasFix()) {
    currentDriftM = 0.0f;
    currentDriftBearingDeg = 0.0f;
  } else if (repositionState == REPOS_RETRACTING_ANCHOR ||
             repositionState == REPOS_MOVING_TO_TARGET ||
             repositionState == REPOS_RE_ANCHORING) {
    updateDriftFromRef(reposTargetLat, reposTargetLng);
  } else if (currentMotorStatus == MOTOR_ANCHORED) {
    if (!anchorRefValid) {
      anchorRefLat = gps.getLatitude();
      anchorRefLng = gps.getLongitude();
      anchorRefValid = true;
    }
    if (!anchorWatchRefreshedOnDeploy &&
        actuators.getAnchorStatus() == ANCHOR_DEPLOYED &&
        actuators.getAnchorDepthCm() > 0) {
      anchorWatchRadiusM =
          computeAnchorWatchRadiusM(actuators.getAnchorDepthCm());
      anchorWatchRefreshedOnDeploy = true;
    }
    updateDriftFromRef(anchorRefLat, anchorRefLng);
  } else if (currentMotorStatus == MOTOR_HOLDING_STATION &&
             (stationTargetLat != 0.0 || stationTargetLng != 0.0)) {
    updateDriftFromRef(stationTargetLat, stationTargetLng);
  } else {
    currentDriftM = 0.0f;
    currentDriftBearingDeg = 0.0f;
  }

  // 2. Máquina de estados Human-in-the-Loop de recolocação segura
  if (repositionState == REPOS_DISMISSED) {
    if ((now - reposPhaseStartMs) >= REPOS_DISMISSED_HOLD_MS) {
      repositionState = REPOS_NONE;
    }
    return;
  }

  if (repositionState == REPOS_NONE) {
    if (currentMotorStatus == MOTOR_ANCHORED && anchorRefValid && gps.hasFix() &&
        actuators.getAnchorStatus() != ANCHOR_DEPLOYING) {
      if (currentDriftM > static_cast<float>(anchorWatchRadiusM)) {
        if (anchorDragStartMs == 0) {
          anchorDragStartMs = now;
        } else if ((now - anchorDragStartMs) >= ANCHOR_DRAG_DEBOUNCE_MS) {
          anchorDragAlert = true;
          repositionState = REPOS_REQUESTED;
          printLog("[C6 ROVER] ⚠ GARRAR DETETADO (Deriva=%.1fm > Raio=%um @ "
                   "%.0f deg) -> Pedido de recolocacao enviado! Motor mantido PARADO.\n",
                   currentDriftM, anchorWatchRadiusM, currentDriftBearingDeg);
          sendLoRaTelemetry();
        }
      } else {
        anchorDragStartMs = 0;
      }
    } else {
      anchorDragStartMs = 0;
    }
    return;
  }

  if (repositionState == REPOS_RETRACTING_ANCHOR) {
    // Regra de segurança: NUNCA rodar a hélice enquanto recolhe a âncora
    actuators.stopMotor();
    actuators.centerRudder();
    if (actuators.getAnchorStatus() == ANCHOR_RETRACTED) {
      repositionState = REPOS_MOVING_TO_TARGET;
      reposPhaseStartMs = now;
      navTargetLat = reposTargetLat;
      navTargetLng = reposTargetLng;
      currentMotorStatus = MOTOR_MOVING_TO_TARGET;
      c6LedForceRefresh = true;
      printLog("[C6 ROVER] ★ Ancora recolhida em seguranca -> 2) A navegar "
               "para reposicionar em (%.6f, %.6f)\n",
               navTargetLat, navTargetLng);
      sendLoRaTelemetry();
    } else if ((now - reposPhaseStartMs) >= REPOS_RETRACT_TIMEOUT_MS) {
      actuators.stopWinch();
      actuators.stopMotor();
      actuators.centerRudder();
      repositionState = REPOS_NONE;
      currentMotorStatus = MOTOR_IDLE;
      c6LedForceRefresh = true;
      printLog("[C6 ROVER] ⚠ Timeout (90s) ao recolher ancora -> Recolocacao "
               "abortada com seguranca (IDLE)!\n");
      sendLoRaTelemetry();
    }
    return;
  }

  if (repositionState == REPOS_MOVING_TO_TARGET) {
    if ((now - reposPhaseStartMs) >= REPOS_NAV_TIMEOUT_MS) {
      actuators.stopMotor();
      actuators.centerRudder();
      repositionState = REPOS_NONE;
      stationTargetLat = reposTargetLat;
      stationTargetLng = reposTargetLng;
      currentMotorStatus = MOTOR_HOLDING_STATION;
      c6LedForceRefresh = true;
      printLog("[C6 ROVER] ⚠ Timeout navegacao na recolocacao -> Modo HOLD_STATION.\n");
      sendLoRaTelemetry();
    }
    return;
  }

  if (repositionState == REPOS_RE_ANCHORING) {
    actuators.stopMotor();
    actuators.centerRudder();
    if (actuators.getAnchorStatus() == ANCHOR_DEPLOYED ||
        (now - reposPhaseStartMs) >= REPOS_DROP_TIMEOUT_MS) {
      uint16_t effDepthCm = (actuators.getAnchorDepthCm() > 0)
                                ? actuators.getAnchorDepthCm()
                                : reposDropDepthCm;
      if (effDepthCm > 0) {
        anchorWatchRadiusM = computeAnchorWatchRadiusM(effDepthCm);
      }
      anchorWatchRefreshedOnDeploy =
          (actuators.getAnchorStatus() == ANCHOR_DEPLOYED);
      repositionState = REPOS_NONE;
      printLog("[C6 ROVER] ★ Recolocacao concluida e ancora trancada! Raio vigia=%um\n",
               anchorWatchRadiusM);
      sendLoRaTelemetry();
    }
  }
}

void updateAutonomousNavigation() {
  if (currentMotorStatus != MOTOR_HOLDING_STATION &&
      currentMotorStatus != MOTOR_MOVING_TO_TARGET &&
      currentMotorStatus != MOTOR_RTL) {
    return;
  }

  if (!gps.hasFix()) {
    actuators.stopMotor();
    actuators.centerRudder();
    return;
  }

  if (currentMotorStatus == MOTOR_HOLDING_STATION) {
    double distM = gps.distanceTo(stationTargetLat, stationTargetLng);
    if (distM > stationKeepingToleranceM) {
      double targetCourse = gps.courseTo(stationTargetLat, stationTargetLng);
      double headingError = targetCourse - gps.getHeading();
      while (headingError > 180.0)
        headingError -= 360.0;
      while (headingError < -180.0)
        headingError += 360.0;

      int8_t rudder =
          constrain(static_cast<int>(headingError * 1.6f), -100, 100);
      actuators.setRudder(rudder);
      // Throttle adaptativo dimensionado para vento 20-30 kt e mareta 50 cm
      int8_t throttle = 70;
      if (fabs(headingError) > 65.0) {
        throttle = 28;
      } else if (distM < 3.5) {
        throttle = 30;
      } else if (distM < 8.0) {
        throttle = 45;
      } else if (distM < 15.0) {
        throttle = 60;
      }
      actuators.setThrottle(throttle);
    } else {
      actuators.stopMotor();
      actuators.centerRudder();
    }
  } else if (currentMotorStatus == MOTOR_MOVING_TO_TARGET ||
             currentMotorStatus == MOTOR_RTL) {
    double distM = gps.distanceTo(navTargetLat, navTargetLng);
    if (distM <= waypointArrivalRadiusM) {
      actuators.stopMotor();
      actuators.centerRudder();
      if (currentMotorStatus == MOTOR_MOVING_TO_TARGET &&
          repositionState == REPOS_MOVING_TO_TARGET) {
        repositionState = REPOS_RE_ANCHORING;
        reposPhaseStartMs = millis();
        currentMotorStatus = MOTOR_ANCHORED;
        anchorRefLat = reposTargetLat;
        anchorRefLng = reposTargetLng;
        anchorRefValid = true;
        anchorDragAlert = false;
        anchorDragStartMs = 0;
        anchorWatchRefreshedOnDeploy = false;
        actuators.commandDropAnchor(reposDropDepthCm);
        c6LedForceRefresh = true;
        printLog("[C6 ROVER] ★ Chegada ao ponto de recolocacao (Dist=%.2fm) "
                 "-> 3) A lancar ancora (depth=%ucm)!\n",
                 distM, reposDropDepthCm);
        sendLoRaTelemetry();
      } else if (currentMotorStatus == MOTOR_MOVING_TO_TARGET) {
        stationTargetLat = navTargetLat;
        stationTargetLng = navTargetLng;
        currentMotorStatus = MOTOR_HOLDING_STATION;
        c6LedForceRefresh = true;
        printLog("[C6 ROVER] ★ Chegada ao Destino concluida (Dist=%.2fm <= "
                 "Raio=%.2fm) -> HOLD_STATION!\n",
                 distM, waypointArrivalRadiusM);
      } else {
        currentMotorStatus = MOTOR_IDLE;
        c6LedForceRefresh = true;
        printLog("[C6 ROVER] ★ Chegada a Home/RTL concluida (Dist=%.2fm <= "
                 "Raio=%.2fm)!\n",
                 distM, waypointArrivalRadiusM);
      }
    } else {
      double targetCourse = gps.courseTo(navTargetLat, navTargetLng);
      double headingError = targetCourse - gps.getHeading();
      while (headingError > 180.0)
        headingError -= 360.0;
      while (headingError < -180.0)
        headingError += 360.0;

      int8_t rudder =
          constrain(static_cast<int>(headingError * 1.8f), -100, 100);
      actuators.setRudder(rudder);
      // Throttle adaptativo para vencer rajadas 20-30 kt com aproximação suave
      int8_t throttle = 72;
      if (fabs(headingError) > 65.0) {
        throttle = 30;
      } else if (distM <= 3.5) {
        throttle = 30;
      } else if (distM <= 10.0) {
        throttle = 50;
      }
      actuators.setThrottle(throttle);
    }
  }
}

void performHttpOta(const char *ssid, const char *pass, const char *url) {
  while (interSerial.available()) {
    interSerial.read();
  }

  printLog("\n[OTA] ==========================================\n");
  printLog("[OTA] Inicio de Atualizacao OTA no Coprocessador C6!\n");
  printLog("[OTA] Versao Atual: %s\n", ROVER_C6_VERSION);
  printLog("[OTA] Rede WiFi    : %s\n", ssid);
  printLog("[OTA] URL Alvo     : %s\n", url);
  printLog("[OTA] ==========================================\n");

  // PASSO 1: Preparação & Paragem de Atuadores
  // Cor: ROXO / MAGENTA (40, 0, 40)
  setRgbColor(40, 0, 40);
  actuators.stopMotor();
  actuators.centerRudder();
  actuators.stopWinch();
  currentMotorStatus = MOTOR_IDLE;

  // Libertar LoRa
  if (loraReady) {
    radio.sleep();
  }

  // Notificar Master pela UART que o OTA foi iniciado
  interSerial.println("PONG:OTA:STARTING");
  interSerial.flush();
  delay(100);

  // PASSO 2: Conexão à rede Wi-Fi
  // Cor: LARANJA / AMARELO (50, 25, 0)
  setRgbColor(50, 25, 0);
  interSerial.println("PONG:OTA:WIFI_CONNECTING");
  interSerial.flush();

  bleBuoy.stop();
  WiFi.mode(WIFI_STA);
  WiFi.setSleep(false);
  WiFi.disconnect(false);
  delay(100);
  WiFi.begin(ssid, (pass && strlen(pass) > 0) ? pass : nullptr);

  uint32_t startConn = millis();
  bool connected = false;
  while (millis() - startConn < 12000) {
    esp_task_wdt_reset();
    if (WiFi.status() == WL_CONNECTED) {
      connected = true;
      break;
    }
    delay(200);
    printLog(".");
  }

  if (!connected) {
    printLog("\n[OTA] ERRO: Falha ao conectar a rede WiFi '%s'\n", ssid);
    // PASSO ERRO: VERMELHO INTENSO (70, 0, 0)
    setRgbColor(70, 0, 0);
    interSerial.println("PONG:OTA:FAIL_WIFI");
    interSerial.flush();
    WiFi.disconnect(true);
    WiFi.mode(WIFI_OFF);
    bleBuoy.begin(roverId);
    while (interSerial.available()) {
      interSerial.read();
    }
    if (loraReady)
      radio.startReceive();
    return;
  }

  printLog("\n[OTA] Conectado ao WiFi! IP: %s\n",
           WiFi.localIP().toString().c_str());

  // PASSO 3: Wi-Fi Conectado / A Contactar Servidor Web
  // Cor: CIANO (0, 45, 50)
  setRgbColor(0, 45, 50);
  interSerial.println("PONG:OTA:DOWNLOADING");
  interSerial.flush();

  WiFiClient client;
  client.setTimeout(25000);
  httpUpdate.rebootOnUpdate(false); // Manter controlo para confirmar ao Master
                                    // antes de reiniciar

  int lastPct = -1;
  bool blink = false;

  // Registar callbacks para cada fase do processo
  httpUpdate.onStart([&]() {
    printLog("[OTA] Download e gravacao da Flash iniciados!\n");
    // PASSO 4: Download & Flash Write
    // Cor: AZUL PROFUNDO (0, 0, 60)
    setRgbColor(0, 0, 60);
    interSerial.println("PONG:OTA:FLASH_START");
    interSerial.flush();
  });

  httpUpdate.onProgress([&](int current, int total) {
    esp_task_wdt_reset();
    int pct = (total > 0) ? (current * 100 / total) : 0;
    if (pct != lastPct && (pct % 5 == 0 || pct == 100)) {
      lastPct = pct;
      blink = !blink;
      // Alternar tom de azul durante a escrita na Flash para
      // feedback visual dinâmico
      if (blink) {
        setRgbColor(0, 0, 60); // Azul profundo
      } else {
        setRgbColor(0, 30, 60); // Azul-claro
      }
      char progMsg[32];
      snprintf(progMsg, sizeof(progMsg), "PONG:OTA:PROGRESS:%d", pct);
      interSerial.println(progMsg);
      interSerial.flush();
      printLog("[OTA] Progresso Flash: %d%% (%d / %d bytes)\n", pct, current,
               total);
    }
  });

  httpUpdate.onEnd([&]() {
    printLog("[OTA] Gravacao da Flash terminada com integridade "
             "verificada!\n");
    // PASSO 5: Sucesso / Concluído
    // Cor: VERDE BRILHANTE (0, 70, 0)
    setRgbColor(0, 70, 0);
    interSerial.println("PONG:OTA:PROGRESS:100");
    interSerial.flush();
  });

  httpUpdate.onError([&](int err) {
    printLog("[OTA] Erro durante atualizacao HTTP: %d\n", err);
    // PASSO ERRO: VERMELHO INTENSO (70, 0, 0)
    setRgbColor(70, 0, 0);
  });

  t_httpUpdate_return ret = httpUpdate.update(client, url);

  if (ret == HTTP_UPDATE_OK) {
    printLog("[OTA] ★★★ SUCESSO! Novo firmware gravado na Flash! ★★★\n");
    // PASSO 5: SUCESSO TOTAL
    // Cor: VERDE BRILHANTE (0, 80, 0)
    setRgbColor(0, 80, 0);
    interSerial.println("PONG:OTA:SUCCESS");
    interSerial.flush();
    delay(1200);
    ESP.restart();
  } else {
    int errCode = httpUpdate.getLastError();
    String errStr = httpUpdate.getLastErrorString();
    errStr.replace("\r", " ");
    errStr.replace("\n", " ");
    errStr.trim();
    if (errStr.length() > 40) {
      errStr = errStr.substring(0, 40);
    }
    printLog("[OTA] Falha na gravacao OTA: (%d) %s\n", errCode, errStr.c_str());
    // PASSO ERRO: VERMELHO INTENSO (80, 0, 0)
    setRgbColor(80, 0, 0);
    char failMsg[96];
    if (errStr.length() > 0) {
      snprintf(failMsg, sizeof(failMsg), "PONG:OTA:FAIL:%d:%s", errCode,
               errStr.c_str());
    } else {
      snprintf(failMsg, sizeof(failMsg), "PONG:OTA:FAIL:%d", errCode);
    }
    interSerial.println(failMsg);
    interSerial.flush();
    WiFi.disconnect(true);
    WiFi.mode(WIFI_OFF);
    bleBuoy.begin(roverId);
    while (interSerial.available()) {
      interSerial.read();
    }
    if (loraReady)
      radio.startReceive();
  }
}

void setup() {
  Serial.begin(115200);
  Serial0.begin(115200);
  Serial.setTxTimeoutMs(0);
  delay(500);

  // Carregar ID e Bateria da memória NVS
  c6Prefs.begin("rover_c6", false);
  roverId = c6Prefs.getUChar("id", 1);
  joystickEnabled = c6Prefs.getBool("joy_en", false);
  waypointArrivalRadiusM = c6Prefs.getFloat("rtl_rad", 1.0f);
  if (waypointArrivalRadiusM < 0.3f || waypointArrivalRadiusM > 15.0f)
    waypointArrivalRadiusM = 1.0f;
  stationKeepingToleranceM = c6Prefs.getFloat("hold_rad", 2.0f);
  if (stationKeepingToleranceM < 0.5f || stationKeepingToleranceM > 20.0f)
    stationKeepingToleranceM = 2.0f;
  uint8_t c6Cells = c6Prefs.getUChar("cells", 4);
  if (c6Cells == 3 || c6Cells == 4 || c6Cells == 6) {
    battery.setCellCount(c6Cells);
  }

  printLog("\n====================================================="
           "==\n");
  printLog("  WINDDRAGONS ROVER-%02d: C6 COPROCESSOR (LORA+NAV+ACT)\n",
           roverId);
  printLog("  Firmware: Coprocessador C6 %s (%s)\n", ROVER_C6_VERSION,
           ROVER_BUILD_DATE);
  printLog("  Identificador NVS ativo: ROVER-%02d | Bateria: %uS\n", roverId,
           battery.getCellCount());
  printLog("=======================================================\n");

  // 1. LED RGB NeoPixel da C6 (GPIO 8) - Carregar Brilho e Cores por Modo da
  // NVS
  c6LedBrightPct = c6Prefs.getUChar("c6l_brt", 80);
  if (c6LedBrightPct > 100)
    c6LedBrightPct = 80;
  static const char *defaultHex[7] = {"06B6D4", "10B981", "A855F7", "F59E0B",
                                      "3B82F6", "EC4899", "EF4444"};
  for (uint8_t i = 0; i < 7; i++) {
    char key[12];
    snprintf(key, sizeof(key), "c6l_m%u", i);
    String savedHex = c6Prefs.getString(key, defaultHex[i]);
    c6ModeColors[i] = parseHexColor24(savedHex.c_str(), c6ModeColors[i]);
  }
  rgbLed.begin();
  if (c6LedBrightPct == 0) {
    setRgbColor(0, 0, 0);
  } else {
    setRgbColor((uint8_t)((30U * c6LedBrightPct) / 100),
                (uint8_t)((30U * c6LedBrightPct) / 100),
                0); // Yellow: Booting
  }

  // 2. Inter-ESP UART
  // Libertar explicitamente o pino TX (GPIO 13 na V1 partilhado com USB D+) do HWCDC,
  // cujo deinit() deixa o pino em OUTPUT_OPEN_DRAIN e impede a UART de puxar a linha a HIGH.
  pinMode(PIN_INTER_ESP_C6_TX, OUTPUT);
  digitalWrite(PIN_INTER_ESP_C6_TX, HIGH);
  interSerial.setRxBufferSize(512);
  interSerial.begin(INTER_ESP_BAUDRATE, SERIAL_8N1, PIN_INTER_ESP_C6_RX,
                    PIN_INTER_ESP_C6_TX);
  gpio_od_disable((gpio_num_t)PIN_INTER_ESP_C6_TX);
  interSerial.println("PONG:VER:" ROVER_C6_VERSION);
  interSerial.flush();
  printLog("[UART] Canal serie com Lafvin iniciado nos pinos "
           "TX=%d, RX=%d "
           "(%d baud) | FW: %s\n",
           PIN_INTER_ESP_C6_TX, PIN_INTER_ESP_C6_RX, INTER_ESP_BAUDRATE,
           ROVER_C6_VERSION);

  // 3. Monitor de Bateria LiPo (3S, 4S ou 6S)
  battery.beginDirectAdc();
  Serial.printf("[BATT] Monitor %uS LiPo ativo nos pinos "
                "VOLT=GPIO%d, CURR=GPIO%d\n",
                battery.getCellCount(), PIN_C6_ADC_VOLT, PIN_C6_ADC_CURR);

  // 4. GPS Quectel LC29H (em bancada desligado para não colidir com
  // UART0 de debug)
  gps.begin(false);
  Serial.println("[GPS ] GPS Quectel preparado (modo bancada/simulado)");

  // 4b. Bússola 9-DOF GY-BNO055 na ilha J_IMU/J_EXP (SDA=GPIO1,
  // SCL=GPIO11)
  float cmpOffset = c6Prefs.getFloat("cmp_off", 0.0f);
  compass.setHeadingOffset(cmpOffset);
  compass.begin(PIN_C6_EXP_SDA, PIN_C6_EXP_SCL);

  // 4c. Anemómetro Magnético Coaxial I2C na porta J_WIND (AS5600 0x36 +
  // PCF8583 0x50 partilhando Wire a 100 kHz)
  float wndOff = c6Prefs.getFloat("wnd_off", 0.0f);
  float wndFac = c6Prefs.getFloat("wnd_fac", 1.0f);
  anemometer.setCalibration(wndOff, wndFac);
  anemometer.begin(PIN_C6_EXP_SDA, PIN_C6_EXP_SCL, false);

  // 5. Atuadores (Direct PWM / PCA9685)
  float ancDiam = c6Prefs.getFloat("anc_diam", 30.0f);
  uint8_t ancPulses = c6Prefs.getUChar("anc_pulses", 1);
  uint8_t rckVer = c6Prefs.getUChar("rck_ver", 0);
  if (rckVer < RACK_CONFIG_SAFE_VERSION) {
    c6Prefs.putUChar("rck_eng", RACK_POS_ENGAGED);
    c6Prefs.putUChar("rck_rel", RACK_POS_RELEASED);
    c6Prefs.putBool("rck_inv", RACK_SERVO_INVERTED_DEFAULT);
    c6Prefs.putUChar("rck_ver", RACK_CONFIG_SAFE_VERSION);
    Serial.println("[ACT ] Calibracao antiga da cremalheira limpa -> Iniciado "
                   "em neutro seguro (90° / 1500 us)");
  }
  uint8_t rckEng = c6Prefs.getUChar("rck_eng", RACK_POS_ENGAGED);
  uint8_t rckRel = c6Prefs.getUChar("rck_rel", RACK_POS_RELEASED);
  bool rckInv = c6Prefs.getBool("rck_inv", RACK_SERVO_INVERTED_DEFAULT);
  bool motInv = c6Prefs.getBool("mot_inv", false);
  if (rckEng == 10 && rckRel == 160) {
    rckEng = RACK_POS_ENGAGED;
    rckRel = RACK_POS_RELEASED;
    rckInv = RACK_SERVO_INVERTED_DEFAULT;
    c6Prefs.putUChar("rck_eng", rckEng);
    c6Prefs.putUChar("rck_rel", rckRel);
    c6Prefs.putBool("rck_inv", rckInv);
  }
  actuators.setRackConfig(rckEng, rckRel, rckInv, false);
  actuators.setMotorInverted(motInv);
  actuators.begin();
  actuators.setAnchorLogCallback([](const char *msg) {
    if (msg && msg[0] != '\0') {
      interSerial.println(msg);
    }
  });
  actuators.setAnchorCalibration(ancDiam, ancPulses);
  Serial.printf("[ACT ] Atuadores inicializados (ESC=GPIO%d, Leme=GPIO%d, "
                "Guincho=GPIO%d, Rack=GPIO%d [Encosto=%u°, Livre=%u°, "
                "Inv=%d], "
                "FimCurso=GPIO%d, Hall=GPIO%d | Tambor=%.1fmm)\n",
                PIN_C6_MOTOR_ESC, PIN_C6_SERVO_RUD, PIN_C6_WINCH,
                PIN_C6_SERVO_RACK, rckEng, rckRel, rckInv ? 1 : 0,
                PIN_ANCHOR_DETECTOR, PIN_ANCHOR_HALL, ancDiam);

// 6. Fita / Módulo de LEDs WS2812B Strobe
#if defined(PIN_STROBE_LEDS) && (PIN_STROBE_LEDS >= 0)
  ledStripCount = c6Prefs.getUChar("led_cnt", NUM_STROBE_LEDS);
  if (ledStripCount < 1 || ledStripCount > 120)
    ledStripCount = NUM_STROBE_LEDS;
  ledStripBrightPct = c6Prefs.getUChar("led_brt", 100);
  if (ledStripBrightPct > 100)
    ledStripBrightPct = 100;
  buoyLightRole = c6Prefs.getUChar("buoy_role", BUOY_ROLE_NONE);
  if (buoyLightRole > BUOY_ROLE_GATE)
    buoyLightRole = BUOY_ROLE_NONE;
  for (uint8_t i = 0; i < 7; i++) {
    char key[12];
    snprintf(key, sizeof(key), "led_m%u", i);
    ledModeAnims[i] =
        c6Prefs.getUChar(key, DEFAULT_ROVER_LED_MODE_ANIMS[i]) & 0x7F;
  }
  strobeLeds.begin();
  if (ledStripCount != strobeLeds.numPixels()) {
    strobeLeds.updateLength(ledStripCount);
  }
  strobeLeds.setBrightness(
      ledStripBrightPct == 0 ? 0 : map(ledStripBrightPct, 1, 100, 3, 254));
  strobeLeds.clear();
  strobeLeds.show();
  ledForceRefresh = true;
  Serial.printf("[STROBE] LEDs WS2812B Strobe iniciados no GPIO %d "
                "(%u LEDs, Brilho=%u%%, Boia=%s)\n",
                PIN_STROBE_LEDS, ledStripCount, ledStripBrightPct,
                get_buoy_light_role_str(buoyLightRole));
#endif

  // 7. LoRa SX1278 (FSPI Hardware)
  pinMode(PIN_C6_LORA_NSS, OUTPUT);
  digitalWrite(PIN_C6_LORA_NSS, HIGH);
  pinMode(PIN_C6_LORA_DIO0, INPUT);

  loraSpiBus.begin(PIN_C6_LORA_SCK, PIN_C6_LORA_MISO, PIN_C6_LORA_MOSI,
                   PIN_C6_LORA_NSS);
  delay(50);

  Serial.println("[LORA] A inicializar RadioLib SX1278 (433.0 MHz)...");
  int state = radio.begin(LORA_FREQUENCY, LORA_BANDWIDTH, LORA_SPREAD_FACTOR,
                          LORA_CODING_RATE, LORA_SYNC_WORD, LORA_OUTPUT_POWER,
                          LORA_PREAMBLE_LEN, 0);
  if (state == RADIOLIB_ERR_NONE) {
    loraReady = true;
    radio.setPacketReceivedAction(onDio0Rx);
    packetReceived = false;
    radio.startReceive();
    Serial.println("[LORA] ★★★ SX1278 PRONTO E EM ESCUTA RX! ★★★");
    c6LedForceRefresh = true;
    updateC6StatusLed(millis());
  } else {
    loraReady = false;
    Serial.printf("[LORA] Falha na inicialização (código: %d)\n", state);
    setRgbColor(40, 0, 0); // Red
  }

  // 8. Bluetooth Low Energy (Beacon 24B + Check-In GATT 16B)
  bleBuoy.begin(roverId);
  sendBleStatToMaster();
}

void handleIncomingCommand(const char *cmdStr) {
  if (!cmdStr || strlen(cmdStr) == 0 || strcmp(cmdStr, "NONE") == 0)
    return;

  uint32_t now = millis();
  if (strncmp(cmdStr, "CMD:JOY:", 8) == 0) {
    int thr = 0, rud = 0;
    if (sscanf(cmdStr + 8, "%d:%d", &thr, &rud) == 2) {
      // Ignora joystick local se estiver desativado ou se houver
      // controlo LoRa ativo da Base
      if (!joystickEnabled ||
          (lastLoRaControlMs > 0 && (now - lastLoRaControlMs < 3000))) {
        return;
      }
      actuators.setThrottle(thr);
      actuators.setRudder(rud);
      if (thr != 0 || rud != 0) {
        if (currentMotorStatus != MOTOR_MANUAL) {
          c6LedForceRefresh = true;
        }
        currentMotorStatus = MOTOR_MANUAL;
      }
      lastControlReceivedTime = now;
    }
  } else if (strncmp(cmdStr, "CMD:JOY_EN:", 11) == 0) {
    int en = atoi(cmdStr + 11);
    bool wasEnabled = joystickEnabled;
    joystickEnabled = (en != 0);
    c6Prefs.putBool("joy_en", joystickEnabled);
    if (!joystickEnabled && wasEnabled) {
      actuators.stopMotor();
      actuators.centerRudder();
      if (currentMotorStatus == MOTOR_MANUAL) {
        currentMotorStatus = MOTOR_IDLE;
      }
    }
    printLog("[C6 ROVER] Joystick fisico onboard %s\n",
             joystickEnabled ? "ATIVADO" : "DESATIVADO (ignorado)");
  } else if (strcmp(cmdStr, "CMD:MODE:MANUAL") == 0) {
    cancelRepositionState(false);
    actuators.stopMotor();
    actuators.centerRudder();
    currentMotorStatus = MOTOR_MANUAL;
    lastControlReceivedTime = now;
    c6LedForceRefresh = true;
    printLog("[C6 ROVER] Modo Manual ativado via Web/Lafvin\n");
  } else if (strcmp(cmdStr, "CMD:MODE:HOLD") == 0) {
    cancelRepositionState(false);
    stationTargetLat = gps.getLatitude();
    stationTargetLng = gps.getLongitude();
    currentMotorStatus = MOTOR_HOLDING_STATION;
    c6LedForceRefresh = true;
    printLog("[C6 ROVER] ★ Modo HOLD STATION ativado em (%.6f, %.6f)\n",
             stationTargetLat, stationTargetLng);
  } else if (strncmp(cmdStr, "CMD:MODE:GOTO:", 14) == 0) {
    long tLat7 = 0, tLng7 = 0;
    if (sscanf(cmdStr + 14, "%ld:%ld", &tLat7, &tLng7) == 2 &&
        (tLat7 != 0 || tLng7 != 0)) {
      cancelRepositionState(true);
      navTargetLat = (double)tLat7 / 10000000.0;
      navTargetLng = (double)tLng7 / 10000000.0;
      currentMotorStatus = MOTOR_MOVING_TO_TARGET;
      c6LedForceRefresh = true;
      printLog("[C6 ROVER] ★ Modo GOTO ativado -> Destino (%.6f, %.6f)\n",
               navTargetLat, navTargetLng);
    }
  } else if (strcmp(cmdStr, "CMD:MODE:RTL") == 0) {
    cancelRepositionState(true);
    if (!hasHomeSet && gps.hasHome()) {
      homeLat = gps.getHomeLatitude();
      homeLng = gps.getHomeLongitude();
      hasHomeSet = true;
    }
    if (hasHomeSet) {
      navTargetLat = homeLat;
      navTargetLng = homeLng;
      currentMotorStatus = MOTOR_RTL;
      c6LedForceRefresh = true;
      printLog(
          "[C6 ROVER] ★ Modo RTL ativado -> Regressar a Home (%.6f, %.6f)\n",
          homeLat, homeLng);
    } else {
      actuators.stopMotor();
      actuators.centerRudder();
      currentMotorStatus = MOTOR_IDLE;
      c6LedForceRefresh = true;
      printLog("[C6 ROVER] ⚠ CMD:MODE:RTL sem Home definido -> Paragem segura "
               "(IDLE)!\n");
    }
  } else if (strcmp(cmdStr, "CMD:SET_HOME") == 0) {
    if (setRoverHomeFromCurrentGps()) {
      printLog(
          "[C6 ROVER] ★ Posicao Home/RTL definida (GPS atual): %.6f, %.6f\n",
          homeLat, homeLng);
    } else {
      printLog("[C6 ROVER] ⚠ CMD:SET_HOME: Sem coordenadas GPS!\n");
    }
  } else if (strncmp(cmdStr, "CMD:SET_HOME:", 13) == 0) {
    long hLat7 = 0, hLng7 = 0;
    if (sscanf(cmdStr + 13, "%ld:%ld", &hLat7, &hLng7) == 2 &&
        (hLat7 != 0 || hLng7 != 0)) {
      setRoverHome((double)hLat7 / 10000000.0, (double)hLng7 / 10000000.0);
      printLog("[C6 ROVER] ★ Posicao Home/RTL definida em RAM: %.6f, %.6f\n",
               homeLat, homeLng);
    } else if (setRoverHomeFromCurrentGps()) {
      printLog(
          "[C6 ROVER] ★ Posicao Home/RTL definida (GPS atual): %.6f, %.6f\n",
          homeLat, homeLng);
    }
  } else if (strcmp(cmdStr, "CMD:CLEAR_HOME") == 0) {
    clearRoverHome();
    if (currentMotorStatus == MOTOR_RTL) {
      actuators.stopMotor();
      actuators.centerRudder();
      currentMotorStatus = MOTOR_IDLE;
    }
    printLog("[C6 ROVER] Posicao Home/RTL limpa da RAM\n");
  } else if (strncmp(cmdStr, "CMD:NAV_RADIUS:", 15) == 0) {
    float rtlR = waypointArrivalRadiusM;
    float holdR = stationKeepingToleranceM;
    if (sscanf(cmdStr + 15, "%f:%f", &rtlR, &holdR) >= 1) {
      waypointArrivalRadiusM = constrain(rtlR, 0.3f, 15.0f);
      if (holdR >= 0.5f && holdR <= 20.0f) {
        stationKeepingToleranceM = holdR;
      }
      c6Prefs.putFloat("rtl_rad", waypointArrivalRadiusM);
      c6Prefs.putFloat("hold_rad", stationKeepingToleranceM);
      printLog("[C6 ROVER] ★ Raio de chegada RTL=%.1fm | Hold=%.1fm gravado em "
               "NVS\n",
               waypointArrivalRadiusM, stationKeepingToleranceM);
    }
  } else if (strncmp(cmdStr, "CMD:TX_TELEM", 12) == 0) {
    sendLoRaTelemetry();
  } else if (strncmp(cmdStr, "CMD:GET_LORA", 12) == 0) {
    sendLoraStatToMaster();
  } else if (strncmp(cmdStr, "CMD:LEME:", 9) == 0) {
    int val = atoi(cmdStr + 9);
    if (currentMotorStatus != MOTOR_MANUAL) {
      currentMotorStatus = MOTOR_MANUAL;
      c6LedForceRefresh = true;
    }
    actuators.setRudder(val);
    lastControlReceivedTime = now;
  } else if (strncmp(cmdStr, "CMD:MOTOR:", 10) == 0) {
    int val = atoi(cmdStr + 10);
    if (currentMotorStatus != MOTOR_MANUAL) {
      currentMotorStatus = MOTOR_MANUAL;
      c6LedForceRefresh = true;
    }
    actuators.setThrottle(val);
    lastControlReceivedTime = now;
  } else if (strncmp(cmdStr, "CMD:MOTOR_INV:", 14) == 0) {
    int inv = atoi(cmdStr + 14);
    bool invBool = (inv != 0);
    actuators.setMotorInverted(invBool);
    c6Prefs.putBool("mot_inv", invBool);
    printLog("[C6 ROVER] ★ Sentido do Motor ESC gravado em NVS: %s\n",
             invBool ? "INVERTIDO (REVERSO)" : "NORMAL (PADRAO)");
  } else if (strncmp(cmdStr, "CMD:WINCH:", 10) == 0) {
    int pulse = atoi(cmdStr + 10);
    if (pulse <= 0) {
      actuators.stopWinch();
    } else {
      actuators.setWinchMicroseconds(pulse);
    }
  } else if (strcmp(cmdStr, "CMD:RACK:RELEASE") == 0) {
    actuators.releaseRack();
  } else if (strcmp(cmdStr, "CMD:RACK:ENGAGE") == 0) {
    actuators.engageRack();
  } else if (strcmp(cmdStr, "CMD:RACK:RELAX") == 0) {
    actuators.relaxRack();
  } else if (strncmp(cmdStr, "CMD:RACK:ANGLE:", 15) == 0) {
    int ang = atoi(cmdStr + 15);
    actuators.setRackAngle((uint8_t)constrain(ang, 0, 180));
  } else if (strncmp(cmdStr, "CMD:RACK_CFG:", 13) == 0) {
    int eng = RACK_POS_ENGAGED, rel = RACK_POS_RELEASED,
        inv = RACK_SERVO_INVERTED_DEFAULT ? 1 : 0;
    if (sscanf(cmdStr + 13, "%d:%d:%d", &eng, &rel, &inv) >= 2) {
      eng = constrain(eng, 0, 180);
      rel = constrain(rel, 0, 180);
      bool invBool = (inv != 0);
      if (eng == 10 && rel == 160) {
        printLog("[C6 ROVER] ⚠ Ignorada config legada extrema (10°/160°) vinda "
                 "do Master; mantido neutro seguro 90°\n");
      } else {
        actuators.setRackConfig((uint8_t)eng, (uint8_t)rel, invBool, true);
        c6Prefs.putUChar("rck_eng", (uint8_t)eng);
        c6Prefs.putUChar("rck_rel", (uint8_t)rel);
        c6Prefs.putBool("rck_inv", invBool);
        c6Prefs.putUChar("rck_ver", RACK_CONFIG_SAFE_VERSION);
        printLog("[C6 ROVER] Config Cremalheira gravada: "
                 "Encosto=%d°, Livre=%d°, "
                 "Invertido=%s\n",
                 eng, rel, invBool ? "SIM" : "NAO");
      }
    }
  } else if (strcmp(cmdStr, "CMD:EMERGENCY_STOP") == 0) {
    cancelRepositionState(true);
    actuators.emergencyStop();
    currentMotorStatus = MOTOR_IDLE;
    c6LedForceRefresh = true;
  } else if (strcmp(cmdStr, "CMD:DROP_ANCHOR") == 0) {
    cancelRepositionState(false);
    anchorDropDepthCm = 0;
    anchorWatchRadiusM = computeAnchorWatchRadiusM(0);
    anchorWatchRefreshedOnDeploy = false;
    if (gps.hasFix()) {
      anchorRefLat = gps.getLatitude();
      anchorRefLng = gps.getLongitude();
      anchorRefValid = true;
    } else {
      anchorRefValid = false;
    }
    actuators.stopMotor();
    actuators.centerRudder();
    actuators.commandDropAnchor(0);
    currentMotorStatus = MOTOR_ANCHORED;
    c6LedForceRefresh = true;
  } else if (strncmp(cmdStr, "CMD:DROP_ANCHOR:", 16) == 0) {
    int dep = atoi(cmdStr + 16);
    cancelRepositionState(false);
    anchorDropDepthCm = dep > 0 ? (uint16_t)dep : 0;
    anchorWatchRadiusM = computeAnchorWatchRadiusM(anchorDropDepthCm);
    anchorWatchRefreshedOnDeploy = false;
    if (gps.hasFix()) {
      anchorRefLat = gps.getLatitude();
      anchorRefLng = gps.getLongitude();
      anchorRefValid = true;
    } else {
      anchorRefValid = false;
    }
    actuators.stopMotor();
    actuators.centerRudder();
    actuators.commandDropAnchor(anchorDropDepthCm);
    currentMotorStatus = MOTOR_ANCHORED;
    c6LedForceRefresh = true;
  } else if (strcmp(cmdStr, "CMD:RELEASE_ANCHOR") == 0) {
    actuators.releaseRack();
  } else if (strcmp(cmdStr, "CMD:RETRACT_ANCHOR") == 0) {
    cancelRepositionState(true);
    actuators.stopMotor();
    actuators.centerRudder();
    actuators.commandRetractAnchor();
    currentMotorStatus = MOTOR_IDLE;
    c6LedForceRefresh = true;
  } else if (strcmp(cmdStr, "CMD:STOP_ANCHOR") == 0) {
    actuators.stopWinch();
  } else if (strncmp(cmdStr, "CMD:BATT:", 9) == 0) {
    int cells = atoi(cmdStr + 9);
    if (cells == 3 || cells == 4 || cells == 6) {
      battery.setCellCount((uint8_t)cells);
      c6Prefs.putUChar("cells", (uint8_t)cells);
      printLog("[C6 ROVER] ★ Bateria configurada para %uS e "
               "gravada em NVS\n",
               cells);
    }
  } else if (strcmp(cmdStr, "CMD:BATT_DIAG") == 0 ||
             strcmp(cmdStr, "BATT") == 0) {
    battery.update();
    char diagMsg[180];
    snprintf(diagMsg, sizeof(diagMsg),
             "[BATT DIAG] Pino VOLT (GPIO%d/J_BATT-3)=%.1f mV -> "
             "%.2f V | "
             "Pino CURR (GPIO%d/J_BATT-2)=%.1f mV -> %.2f A\n",
             PIN_C6_ADC_VOLT, battery.getRawVoltAdcMv(),
             battery.getVoltageMv() / 1000.0f, PIN_C6_ADC_CURR,
             battery.getRawCurrAdcMv(), battery.getCurrentAmps());
    printLog("%s", diagMsg);
    interSerial.print(diagMsg);
  } else if (strncmp(cmdStr, "CMD:ALARM:", 10) == 0) {
    int dur = atoi(cmdStr + 10);
    if (dur > 0) {
      actuators.triggerAlarm((uint16_t)dur);
      printLog("[C6 ROVER] Alarme/Strobe WS2812B ATIVADO (%d seg)\n", dur);
    } else {
      actuators.stopAlarm();
#if defined(PIN_STROBE_LEDS) && (PIN_STROBE_LEDS >= 0)
      ledTestMode = LED_MODE_OFF;
      ledForceRefresh = true;
#endif
      printLog("[C6 ROVER] Alarme/Strobe WS2812B DESLIGADO\n");
    }
#if defined(PIN_STROBE_LEDS) && (PIN_STROBE_LEDS >= 0)
  } else if (strcmp(cmdStr, "CMD:LED:OFF") == 0) {
    actuators.stopAlarm();
    ledTestMode = LED_MODE_OFF;
    ledForceRefresh = true;
    updateStrobeLeds(now);
    printLog("[C6 ROVER] ★ Fita de LEDs WS2812B DESLIGADA (Standby)\n");
  } else if (strncmp(cmdStr, "CMD:LED:MODE:", 13) == 0) {
    const char *m = cmdStr + 13;
    actuators.stopAlarm();
    if (strcasecmp(m, "OFF") == 0) {
      ledTestMode = LED_MODE_OFF;
    } else if (strcasecmp(m, "STROBE") == 0) {
      ledTestMode = LED_MODE_STROBE;
    } else if (strcasecmp(m, "RAINBOW") == 0) {
      ledTestMode = LED_MODE_RAINBOW;
    } else if (strcasecmp(m, "CHASE") == 0) {
      if (ledSolidR == 0 && ledSolidG == 0 && ledSolidB == 0) {
        ledSolidR = 6;
        ledSolidG = 182;
        ledSolidB = 212;
      }
      ledTestMode = LED_MODE_CHASE;
    } else if (strcasecmp(m, "NAV") == 0) {
      ledTestMode = LED_MODE_NAV;
    } else if (strcasecmp(m, "BEACON") == 0) {
      ledTestMode = LED_MODE_BEACON;
    } else if (strcasecmp(m, "POLICE") == 0) {
      ledTestMode = LED_MODE_POLICE;
    } else if (strcasecmp(m, "SOLID") == 0) {
      ledTestMode = LED_MODE_SOLID;
    } else if (strcasecmp(m, "BUOY_PORT") == 0 || strcasecmp(m, "PORT") == 0) {
      buoyLightRole = BUOY_ROLE_PORT;
      c6Prefs.putUChar("buoy_role", buoyLightRole);
      ledTestMode = LED_MODE_OFF;
    } else if (strcasecmp(m, "BUOY_STARBOARD") == 0 ||
               strcasecmp(m, "STARBOARD") == 0) {
      buoyLightRole = BUOY_ROLE_STARBOARD;
      c6Prefs.putUChar("buoy_role", buoyLightRole);
      ledTestMode = LED_MODE_OFF;
    } else if (strcasecmp(m, "BUOY_START") == 0 ||
               strcasecmp(m, "START") == 0) {
      buoyLightRole = BUOY_ROLE_START;
      c6Prefs.putUChar("buoy_role", buoyLightRole);
      ledTestMode = LED_MODE_OFF;
    } else if (strcasecmp(m, "BUOY_FINISH") == 0 ||
               strcasecmp(m, "FINISH") == 0) {
      buoyLightRole = BUOY_ROLE_FINISH;
      c6Prefs.putUChar("buoy_role", buoyLightRole);
      ledTestMode = LED_MODE_OFF;
    } else if (strcasecmp(m, "BUOY_GATE") == 0 || strcasecmp(m, "GATE") == 0) {
      buoyLightRole = BUOY_ROLE_GATE;
      c6Prefs.putUChar("buoy_role", buoyLightRole);
      ledTestMode = LED_MODE_OFF;
    } else if (strcasecmp(m, "BUOY_NONE") == 0) {
      buoyLightRole = BUOY_ROLE_NONE;
      c6Prefs.putUChar("buoy_role", buoyLightRole);
      ledTestMode = LED_MODE_OFF;
    }
    ledForceRefresh = true;
    updateStrobeLeds(now);
    printLog("[C6 ROVER] ★ Fita de LEDs WS2812B Modo='%s' | Boia=%s (%u LEDs "
             "no GPIO %d)\n",
             m, get_buoy_light_role_str(buoyLightRole), ledStripCount,
             PIN_STROBE_LEDS);
  } else if (strncmp(cmdStr, "CMD:LED:BUOY:", 13) == 0) {
    const char *bStr = cmdStr + 13;
    uint8_t newRole = BUOY_ROLE_NONE;
    if (isdigit((unsigned char)bStr[0])) {
      newRole = (uint8_t)atoi(bStr);
    } else if (strcasecmp(bStr, "PORT") == 0 ||
               strcasecmp(bStr, "BOMBORDO") == 0) {
      newRole = BUOY_ROLE_PORT;
    } else if (strcasecmp(bStr, "STARBOARD") == 0 ||
               strcasecmp(bStr, "ESTIBORDO") == 0) {
      newRole = BUOY_ROLE_STARBOARD;
    } else if (strcasecmp(bStr, "START") == 0 ||
               strcasecmp(bStr, "LARGADA") == 0) {
      newRole = BUOY_ROLE_START;
    } else if (strcasecmp(bStr, "FINISH") == 0 ||
               strcasecmp(bStr, "META") == 0) {
      newRole = BUOY_ROLE_FINISH;
    } else if (strcasecmp(bStr, "GATE") == 0 ||
               strcasecmp(bStr, "PORTA") == 0) {
      newRole = BUOY_ROLE_GATE;
    }
    if (newRole > BUOY_ROLE_GATE)
      newRole = BUOY_ROLE_NONE;
    buoyLightRole = newRole;
    c6Prefs.putUChar("buoy_role", buoyLightRole);
    ledTestMode = LED_MODE_OFF;
    ledForceRefresh = true;
    updateStrobeLeds(now);
    printLog("[C6 ROVER] ★ Funcao de Boia nos LEDs definida: %u (%s)\n",
             buoyLightRole, get_buoy_light_role_str(buoyLightRole));
  } else if (strncmp(cmdStr, "CMD:LED:SOLID:", 14) == 0) {
    int r = 255, g = 255, b = 255;
    if (sscanf(cmdStr + 14, "%d:%d:%d", &r, &g, &b) == 3) {
      actuators.stopAlarm();
      ledSolidR = (uint8_t)constrain(r, 0, 255);
      ledSolidG = (uint8_t)constrain(g, 0, 255);
      ledSolidB = (uint8_t)constrain(b, 0, 255);
      if (ledSolidR == 0 && ledSolidG == 0 && ledSolidB == 0) {
        ledTestMode = LED_MODE_OFF;
      } else {
        ledTestMode = LED_MODE_SOLID;
      }
      ledForceRefresh = true;
      updateStrobeLeds(now);
      printLog("[C6 ROVER] ★ Fita de LEDs WS2812B Cor Solida "
               "RGB(%u, %u, %u)\n",
               ledSolidR, ledSolidG, ledSolidB);
    }
  } else if (strncmp(cmdStr, "CMD:LED:BRIGHT:", 15) == 0) {
    int brt = atoi(cmdStr + 15);
    ledStripBrightPct = (uint8_t)constrain(brt, 0, 100);
    strobeLeds.setBrightness(
        ledStripBrightPct == 0 ? 0 : map(ledStripBrightPct, 1, 100, 3, 254));
    c6Prefs.putUChar("led_brt", ledStripBrightPct);
    ledForceRefresh = true;
    updateStrobeLeds(now);
    printLog("[C6 ROVER] ★ Brilho da Fita de LEDs ajustado para %u%%\n",
             ledStripBrightPct);
  } else if (strncmp(cmdStr, "CMD:LED:CFG:", 12) == 0) {
    int cnt = NUM_STROBE_LEDS, brt = 100;
    if (sscanf(cmdStr + 12, "%d:%d", &cnt, &brt) >= 1) {
      ledStripCount = (uint8_t)constrain(cnt, 1, 120);
      ledStripBrightPct = (uint8_t)constrain(brt, 0, 100);
      if (ledStripCount != strobeLeds.numPixels()) {
        strobeLeds.clear();
        strobeLeds.show();
        strobeLeds.updateLength(ledStripCount);
      }
      strobeLeds.setBrightness(
          ledStripBrightPct == 0 ? 0 : map(ledStripBrightPct, 1, 100, 3, 254));
      c6Prefs.putUChar("led_cnt", ledStripCount);
      c6Prefs.putUChar("led_brt", ledStripBrightPct);
      ledForceRefresh = true;
      updateStrobeLeds(now);
      printLog("[C6 ROVER] ★ Config Fita LEDs gravada: %u LEDs | "
               "Brilho=%u%%\n",
               ledStripCount, ledStripBrightPct);
    }
  } else if (strncmp(cmdStr, "CMD:LED:MODECFG:", 16) == 0) {
    int m[7] = {0, 0, 0, 0, 0, 0, 0};
    int n = sscanf(cmdStr + 16, "%d:%d:%d:%d:%d:%d:%d", &m[0], &m[1], &m[2],
                   &m[3], &m[4], &m[5], &m[6]);
    if (n >= 1) {
      for (int i = 0; i < 7 && i < n; i++) {
        ledModeAnims[i] = (uint8_t)(m[i] & 0x7F);
        char key[12];
        snprintf(key, sizeof(key), "led_m%d", i);
        c6Prefs.putUChar(key, ledModeAnims[i]);
      }
      ledTestMode = LED_MODE_OFF;
      ledForceRefresh = true;
      updateStrobeLeds(now);
      printLog("[C6 ROVER] ★ Config Animacoes Nauticas por Modo gravada: "
               "[%u, %u, %u, %u, %u, %u, %u]\n",
               ledModeAnims[0], ledModeAnims[1], ledModeAnims[2],
               ledModeAnims[3], ledModeAnims[4], ledModeAnims[5],
               ledModeAnims[6]);
    }
  } else if (strncmp(cmdStr, "CMD:LED:TESTMASK:", 17) == 0) {
    int mask = atoi(cmdStr + 17);
    actuators.stopAlarm();
    ledTestMask = (uint8_t)(mask & 0x7F);
    if (ledTestMask == 0) {
      ledTestMode = LED_MODE_OFF;
    } else {
      ledTestMode = LED_MODE_MASK;
    }
    ledForceRefresh = true;
    updateStrobeLeds(now);
    printLog(
        "[C6 ROVER] ★ Teste Combinacao Animacoes WS2812B Mask=0x%02X (%u)\n",
        ledTestMask, ledTestMask);
#endif
  } else if (strncmp(cmdStr, "CMD:C6LED:BRIGHT:", 17) == 0) {
    int brt = atoi(cmdStr + 17);
    c6LedBrightPct = (uint8_t)constrain(brt, 0, 100);
    c6Prefs.putUChar("c6l_brt", c6LedBrightPct);
    c6LedForceRefresh = true;
    updateC6StatusLed(now);
    printLog("[C6 ROVER] ★ Intensidade do LED RGB da C6 (GPIO %d) "
             "ajustada para %u%%\n",
             PIN_RGB_LED, c6LedBrightPct);
  } else if (strncmp(cmdStr, "CMD:C6LED:MODE:", 15) == 0) {
    int idx = -1;
    char hexBuf[16] = "";
    if (sscanf(cmdStr + 15, "%d:%15s", &idx, hexBuf) == 2 && idx >= 0 &&
        idx < 7) {
      c6ModeColors[idx] = parseHexColor24(hexBuf, c6ModeColors[idx]);
      char key[12], normHex[8];
      snprintf(key, sizeof(key), "c6l_m%d", idx);
      snprintf(normHex, sizeof(normHex), "%06lX",
               (unsigned long)c6ModeColors[idx]);
      c6Prefs.putString(key, normHex);
      c6PreviewColor = c6ModeColors[idx];
      c6PreviewUntilMs = now + 2200;
      c6LedForceRefresh = true;
      updateC6StatusLed(now);
      printLog("[C6 ROVER] ★ Cor do Modo %d (%s) no LED da C6 "
               "definida para #%s\n",
               idx, get_motor_status_str((uint8_t)idx), normHex);
    }
  } else if (strncmp(cmdStr, "CMD:C6LED:TEST:", 15) == 0) {
    uint32_t col = parseHexColor24(cmdStr + 15, 0x06B6D4);
    c6PreviewColor = col;
    c6PreviewUntilMs = now + 3000;
    c6LedForceRefresh = true;
    updateC6StatusLed(now);
    printLog("[C6 ROVER] ★ Pré-visualização de cor #%06lX no LED "
             "RGB da C6 (3s)\n",
             (unsigned long)col);
  } else if (strncmp(cmdStr, "CMD:C6LED:CFG:", 14) == 0) {
    int brt = c6LedBrightPct;
    char h[7][12] = {"", "", "", "", "", "", ""};
    int n = sscanf(cmdStr + 14,
                   "%d:%11[^:]:%11[^:]:%11[^:]:%11[^:]:%11[^:]:%11["
                   "^:]:%11[^:\r\n]",
                   &brt, h[0], h[1], h[2], h[3], h[4], h[5], h[6]);
    if (n >= 1) {
      c6LedBrightPct = (uint8_t)constrain(brt, 0, 100);
      c6Prefs.putUChar("c6l_brt", c6LedBrightPct);
      for (int i = 0; i < 7 && (i + 2) <= n; i++) {
        c6ModeColors[i] = parseHexColor24(h[i], c6ModeColors[i]);
        char key[12], normHex[8];
        snprintf(key, sizeof(key), "c6l_m%d", i);
        snprintf(normHex, sizeof(normHex), "%06lX",
                 (unsigned long)c6ModeColors[i]);
        c6Prefs.putString(key, normHex);
      }
      c6PreviewUntilMs = 0;
      c6LedForceRefresh = true;
      updateC6StatusLed(now);
      printLog("[C6 ROVER] ★ Config Completa LED RGB C6 gravada: "
               "Intensidade=%u%% | IDLE=#%06lX MANUAL=#%06lX "
               "HOLD=#%06lX ANCHOR=#%06lX GOTO=#%06lX RTL=#%06lX "
               "FAILSAFE=#%06lX\n",
               c6LedBrightPct, (unsigned long)c6ModeColors[0],
               (unsigned long)c6ModeColors[1], (unsigned long)c6ModeColors[2],
               (unsigned long)c6ModeColors[3], (unsigned long)c6ModeColors[4],
               (unsigned long)c6ModeColors[5], (unsigned long)c6ModeColors[6]);
    }
  } else if (strcmp(cmdStr, "CMD:ZERO_ANCHOR") == 0) {
    actuators.zeroAnchorCounter();
    printLog("[C6 ROVER] Contador da ancora ZERADO (0.0 cm / 0 "
             "voltas)\n");
  } else if (strncmp(cmdStr, "CMD:ANC_CFG:", 12) == 0) {
    float d = 30.0f;
    int p = 1;
    if (sscanf(cmdStr + 12, "%f:%d", &d, &p) >= 1) {
      actuators.setAnchorCalibration(d, (uint8_t)p);
      c6Prefs.putFloat("anc_diam", d);
      c6Prefs.putUChar("anc_pulses", (uint8_t)p);
      printLog("[C6 ROVER] Calibracao da ancora gravada: "
               "Diam=%.1fmm, Pulsos=%d\n",
               d, p);
    }
  } else if (strcmp(cmdStr, "CMD:COMPASS_ZERO") == 0) {
    float newOff = compass.zeroCurrentHeading();
    c6Prefs.putFloat("cmp_off", newOff);
    sendCompassStatToMaster();
    printLog("[C6 ROVER] ★ Bussola BNO055 alinhada a Proa (0.0°) | "
             "Offset=%.1f° gravado em NVS\n",
             newOff);
  } else if (strncmp(cmdStr, "CMD:COMPASS_OFFSET:", 19) == 0) {
    float off = atof(cmdStr + 19);
    compass.setHeadingOffset(off);
    c6Prefs.putFloat("cmp_off", compass.getHeadingOffset());
    sendCompassStatToMaster();
    printLog("[C6 ROVER] ★ Offset da bussola BNO055 gravado em "
             "NVS: %.1f°\n",
             compass.getHeadingOffset());
  } else if (strcmp(cmdStr, "CMD:COMPASS_REINIT") == 0) {
    bool ok = compass.reinit();
    sendCompassStatToMaster();
    printLog("[C6 ROVER] ★ Re-scan / Reinicializacao BNO055 em "
             "J_EXP: %s\n",
             ok ? "ONLINE (Modo NDOF 9-Eixos)"
                : "NAO DETETADO (Verificar ligacoes J_EXP)");
  } else if (strcmp(cmdStr, "CMD:COMPASS_DIAG") == 0) {
    compass.update();
    sendCompassStatToMaster();
    printLog("[C6 DIAG] GY-BNO055 (J_EXP SDA=GPIO%d, SCL=GPIO%d): "
             "%s | I2C=0x%02X | Proa=%.1f° (Bruto=%.1f°, "
             "Offset=%.1f°) | Roll=%.1f° Pitch=%.1f° | "
             "Cal[Sys=%u/3 Gyro=%u/3 Acc=%u/3 Mag=%u/3]\n",
             PIN_C6_EXP_SDA, PIN_C6_EXP_SCL,
             compass.isReady() ? "ONLINE (NDOF)" : "OFFLINE",
             compass.getI2cAddress(), compass.getHeading(),
             compass.getRawHeading(), compass.getHeadingOffset(),
             compass.getRoll(), compass.getPitch(), compass.getCalSys(),
             compass.getCalGyro(), compass.getCalAccel(), compass.getCalMag());
  } else if (strcmp(cmdStr, "CMD:WIND_ZERO") == 0) {
    float newOff = anemometer.zeroCurrentDirection();
    c6Prefs.putFloat("wnd_off", newOff);
    sendWindStatToMaster();
    printLog("[C6 ROVER] ★ Catavento AS5600 alinhado a Proa (0.0°) | "
             "Offset=%.1f° gravado em NVS\n",
             newOff);
  } else if (strncmp(cmdStr, "CMD:WIND_CFG:", 13) == 0) {
    float off = anemometer.getDirOffsetDeg();
    float fac = anemometer.getSpeedFactor();
    int n = sscanf(cmdStr + 13, "%f:%f", &off, &fac);
    if (n >= 1) {
      anemometer.setCalibration(off,
                                (n >= 2) ? fac : anemometer.getSpeedFactor());
      c6Prefs.putFloat("wnd_off", anemometer.getDirOffsetDeg());
      c6Prefs.putFloat("wnd_fac", anemometer.getSpeedFactor());
      sendWindStatToMaster();
      printLog("[C6 ROVER] ★ Calibracao Vento gravada em NVS: Offset=%.1f° | "
               "Fator=%.3f\n",
               anemometer.getDirOffsetDeg(), anemometer.getSpeedFactor());
    }
  } else if (strcmp(cmdStr, "CMD:WIND_REINIT") == 0) {
    bool ok = anemometer.reinit();
    sendWindStatToMaster();
    printLog("[C6 ROVER] ★ Re-scan I2C Anemometro J_WIND: %s (AS5600=%s, "
             "PCF8583=%s)\n",
             ok ? "ONLINE" : "OFFLINE", anemometer.isDirReady() ? "OK" : "NO",
             anemometer.isSpdReady() ? "OK" : "NO");
  } else if (strcmp(cmdStr, "CMD:WIND_DIAG") == 0) {
    anemometer.update();
    sendWindStatToMaster();
    printLog("[C6 DIAG] ANEMOMETRO J_WIND (SDA=GPIO%d, SCL=GPIO%d): %s | "
             "AS5600(0x36)=%s Iman=%s | PCF8583(0x50)=%s Pulsos=%lu | "
             "Aparente=%.1f kn @ %.0f° (Raj=%.1f kn) | Real=%.1f kn @ %.0f° "
             "(Valid=%d) | Off=%.1f° Fac=%.3f\n",
             PIN_C6_EXP_SDA, PIN_C6_EXP_SCL,
             anemometer.isReady() ? "ONLINE" : "OFFLINE",
             anemometer.isDirReady() ? "OK" : "NO",
             anemometer.getMagStatusStr(),
             anemometer.isSpdReady() ? "OK" : "NO",
             (unsigned long)anemometer.getTotalPulses(),
             anemometer.getApparentSpeedKnots(), anemometer.getApparentDirDeg(),
             anemometer.getGustKnots(), anemometer.getTrueSpeedKnots(),
             anemometer.getTrueDirDeg(), anemometer.isTrueWindValid() ? 1 : 0,
             anemometer.getDirOffsetDeg(), anemometer.getSpeedFactor());
  } else if (strncmp(cmdStr, "CMD:OTA:", 8) == 0) {
    // Formato esperado: CMD:OTA:<ssid>|<pass>|<url>
    char otaSsid[64] = "";
    char otaPass[64] = "";
    char otaUrl[160] = "";
    const char *p = cmdStr + 8;
    const char *sep1 = strchr(p, '|');
    if (sep1) {
      size_t lenSsid = sep1 - p;
      if (lenSsid > sizeof(otaSsid) - 1)
        lenSsid = sizeof(otaSsid) - 1;
      strncpy(otaSsid, p, lenSsid);
      otaSsid[lenSsid] = '\0';

      const char *p2 = sep1 + 1;
      const char *sep2 = strchr(p2, '|');
      if (sep2) {
        size_t lenPass = sep2 - p2;
        if (lenPass > sizeof(otaPass) - 1)
          lenPass = sizeof(otaPass) - 1;
        strncpy(otaPass, p2, lenPass);
        otaPass[lenPass] = '\0';

        strncpy(otaUrl, sep2 + 1, sizeof(otaUrl) - 1);
        otaUrl[sizeof(otaUrl) - 1] = '\0';
      }
    }
    printLog("[C6 ROVER] >>> Comando OTA recebido! SSID='%s', "
             "URL='%s'\n",
             otaSsid, otaUrl);
    if (strlen(otaSsid) > 0 && strlen(otaUrl) > 0) {
      performHttpOta(otaSsid, otaPass, otaUrl);
    }
  } else if (strncmp(cmdStr, "CMD:BLE_RACE:", 13) == 0) {
    unsigned int rState = 0, rSec = 65535, cId = 0, bSeq = 0;
    int n = sscanf(cmdStr + 13, "%u:%u:%u:%u", &rState, &rSec, &cId, &bSeq);
    if (n >= 1) {
      bleRaceState = static_cast<uint8_t>(rState <= WD_RACE_PING ? rState : 0);
      if (n >= 2) {
        bleRaceSec = static_cast<uint16_t>(rSec <= 65535 ? rSec : 0xFFFF);
      }
      if (n >= 3) {
        bleCircuitId = static_cast<uint16_t>(cId & 0xFFFF);
      }
      if (n >= 4) {
        bleBuoySeq = static_cast<uint8_t>(bSeq & 0xFF);
      }
      bleRaceLastTickMs = now;
      lastBleAdvUpdateMs = 0;
      printLog("[BLE] Estado regata atualizado: state=%u sec=%u circuit=%u seq=%u\n",
               bleRaceState, bleRaceSec, bleCircuitId, bleBuoySeq);
      sendBleStatToMaster();
    }
  } else if (strcmp(cmdStr, "CMD:BLE_STAT") == 0) {
    sendBleStatToMaster();
  } else if (strncmp(cmdStr, "CMD:BLE_TEST:", 13) == 0) {
    static uint16_t localBleTestSeq = 0;
    const char *sub = cmdStr + 13;
    if (strcmp(sub, "PING") == 0) {
      bleRaceState = WD_RACE_PING;
      bleRaceSec = ++localBleTestSeq;
      bleRaceLastTickMs = now;
      lastBleAdvUpdateMs = 0;
      updateBleBuoyAndCheckIns(now);
      triggerBleVisualFlash(0xEC4899, 2500);
      interSerial.printf("BLE_SIGNAL:6:%u:0\n", (unsigned)bleRaceSec);
      printLog("[BLE TEST] PING local #%u -> Relogio\n", (unsigned)bleRaceSec);
      sendBleStatToMaster();
    } else if (strcmp(sub, "CD") == 0) {
      bleRaceState = WD_RACE_COUNTDOWN;
      bleRaceSec = 60;
      bleRaceLastTickMs = now;
      lastBleAdvUpdateMs = 0;
      updateBleBuoyAndCheckIns(now);
      triggerBleVisualFlash(0xF59E0B, 2500);
      interSerial.print("BLE_SIGNAL:1:60:0\n");
      printLog("[BLE TEST] COUNTDOWN 60s local -> Relogio\n");
      sendBleStatToMaster();
    } else if (strcmp(sub, "GO") == 0) {
      bleRaceState = WD_RACE_GO;
      bleRaceSec = 0;
      bleRaceLastTickMs = now;
      lastBleAdvUpdateMs = 0;
      updateBleBuoyAndCheckIns(now);
      triggerBleVisualFlash(0x10B981, 2500);
      interSerial.print("BLE_SIGNAL:2:0:0\n");
      printLog("[BLE TEST] GO local -> Relogio\n");
      sendBleStatToMaster();
    } else if (strcmp(sub, "IDLE") == 0) {
      bleRaceState = WD_RACE_IDLE;
      bleRaceSec = 0xFFFF;
      bleRaceLastTickMs = now;
      lastBleAdvUpdateMs = 0;
      updateBleBuoyAndCheckIns(now);
      triggerBleVisualFlash(0x06B6D4, 1500);
      interSerial.print("BLE_SIGNAL:0:65535:0\n");
      printLog("[BLE TEST] Estado BLE reposto para IDLE\n");
      sendBleStatToMaster();
    } else if (strcmp(sub, "LORA_PING") == 0) {
      uint16_t seqVal = ++localBleTestSeq;
      uint32_t syntheticRider = 0x524F5600UL | roverId;
      uint8_t wpIdx = static_cast<uint8_t>(seqVal & 0x0F);
      uint8_t flagsWp = static_cast<uint8_t>((wpIdx << 4) | WD_PASS_PING);
      uint8_t roleNow = BUOY_ROLE_NONE;
#if defined(PIN_STROBE_LEDS) && (PIN_STROBE_LEDS >= 0)
      roleNow = buoyLightRole;
#endif
      interSerial.printf("BLE_CHECKIN:%lu:%u:%u:%u:0\n",
                         (unsigned long)syntheticRider, (unsigned)roleNow,
                         (unsigned)seqVal, (unsigned)wpIdx);
      if (loraReady) {
        static uint8_t roverTestLoRaSeq = 0;
        if (++roverTestLoRaSeq == 0) {
          roverTestLoRaSeq = 1;
        }
        PacketRiderCheckIn loraCi;
        memset(&loraCi, 0, sizeof(loraCi));
        loraCi.magic = LORA_MAGIC_BYTE;
        loraCi.msg_type = MSG_RIDER_CHECKIN;
        loraCi.rover_id = roverId;
        loraCi.buoy_role = roleNow;
        loraCi.rider_id = syntheticRider;
        loraCi.lat_deg7 = gps.hasFix() ? gps.getLatDeg7() : 0;
        loraCi.lng_deg7 = gps.hasFix() ? gps.getLngDeg7() : 0;
        loraCi.speed_cm_s = seqVal;
        loraCi.flags_wp = flagsWp;
        loraCi.reserved[0] = roverTestLoRaSeq;
        loraCi.checksum = calculate_checksum(
            reinterpret_cast<const uint8_t *>(&loraCi),
            sizeof(loraCi) - sizeof(loraCi.checksum));
        for (int txTry = 0; txTry < 2; txTry++) {
          radio.standby();
          radio.transmit(reinterpret_cast<uint8_t *>(&loraCi), sizeof(loraCi));
          packetReceived = false;
          radio.startReceive();
          if (txTry == 0) {
            delay(40);
          }
        }
      }
      triggerBleVisualFlash(0x00E5FF, 2500);
      printLog("[BLE TEST] PING LoRa #%u enviado Rover -> Base -> Site\n",
               (unsigned)seqVal);
      sendBleStatToMaster();
    }
  } else if (strcmp(cmdStr, "CMD:BLE_RESTART") == 0) {
    bleBuoy.restartAdvertising();
    lastBleAdvUpdateMs = 0;
    updateBleBuoyAndCheckIns(millis());
    printLog("[BLE TEST] Beacon BLE reiniciado no C6\n");
    sendBleStatToMaster();
  } else if (strncmp(cmdStr, "CMD:GET_VER", 11) == 0 ||
             strncmp(cmdStr, "CMD:VER", 7) == 0) {
    interSerial.println("PONG:VER:" ROVER_C6_VERSION);
    interSerial.flush();
  }
}

void loop() {
  uint32_t now = millis();

  // 1. Atualizar sensores e atuadores
  gps.update();
  maybeAutoSetHome();
  compass.update();
  gps.setCompassData(compass.isReady(), compass.getHeading(), compass.getRoll(),
                     compass.getPitch(), compass.getCalSys(),
                     compass.getCalMag(), compass.getHeadingOffset(),
                     compass.getCalGyro(), compass.getCalAccel(),
                     compass.getRawHeading(), compass.getI2cAddress());
  anemometer.update();
  bool headingValidForWind =
      compass.isReady() || (gps.hasFix() && gps.getSpeedKnots() >= 0.5f);
  anemometer.updateTrueWind(gps.getHeading(), headingValidForWind,
                            gps.getSpeedKnots(), gps.getGpsCourse(),
                            gps.hasFix());
  gps.setWindData(anemometer.isReady(), anemometer.getApparentSpeedKnots(),
                  anemometer.getGustKnots(), anemometer.getApparentDirDeg(),
                  anemometer.getTrueSpeedKnots(), anemometer.getTrueDirDeg(),
                  anemometer.isTrueWindValid(), anemometer.getMagStatus(),
                  anemometer.getDirOffsetDeg(), anemometer.getSpeedFactor(),
                  anemometer.getTotalPulses());
  battery.update();
  actuators.update();
  updateStrobeLeds(now);
  updateC6StatusLed(now);
  updateBleBuoyAndCheckIns(now);

  // 2. Vigia de âncora & Navegação autónoma (10 Hz)
  static uint32_t lastNavUpdate = 0;
  if (now - lastNavUpdate >= 100) {
    lastNavUpdate = now;
    updateAnchorDriftAndReposition(now);
    updateAutonomousNavigation();
  }

  // 3. Receção LoRa SX1278 (Interrupção DIO0 ou pino HIGH)
  bool hasPacket = packetReceived;
  if (!hasPacket && digitalRead(PIN_C6_LORA_DIO0) == HIGH) {
    hasPacket = true;
  }

  if (loraReady && hasPacket) {
    packetReceived = false;
    uint8_t buffer[64];
    int len = radio.getPacketLength();
    if (len > 0 && len <= (int)sizeof(buffer)) {
      int state = radio.readData(buffer, len);
      if (state == RADIOLIB_ERR_NONE) {
        processIncomingLoRa(buffer, len);
      }
    }
    packetReceived = false;
    radio.startReceive();
  }

  // Atualizar 'now' após leitura LoRa para evitar underflow
  // unsigned (now < lastControlReceivedTime)
  now = millis();

  // 4. Failsafe Watchdog (Apenas corta se o motor principal estiver
  // ativo em modo manual e perder sinal)
  if (currentMotorStatus == MOTOR_MANUAL && actuators.getThrottle() != 0 &&
      ((int32_t)(now - lastControlReceivedTime) >
       (int32_t)FAILSAFE_TIMEOUT_MS)) {
    actuators.stopMotor();
    actuators.stopWinch();
    currentMotorStatus = MOTOR_FAILSAFE;
    c6LedForceRefresh = true;
    updateC6StatusLed(now);
  }

  // 5. Envio periódico de telemetria LoRa para a Base (1.5s quando a Base
  // está em contacto ativo por Poll para evitar colisões, 1.0s caso contrário)
  uint32_t telemIntervalMs =
      (lastRxBaseMs > 0 && (now - lastRxBaseMs < 3500)) ? 1500 : 1000;
  if (now - lastTelemetryTime >= telemIntervalMs) {
    lastTelemetryTime = now;
    sendLoRaTelemetry();
    printLog("[C6 ROVER] >>> LoRa Telemetria #%u enviada pelo ar "
             "(433MHz) | "
             "Bat=%.2fV (%u%%) | Total TX: %u | RX Polls: %u\n",
             telemetrySeq, battery.getVoltageMv() / 1000.0f,
             battery.getPercentage(), txTelemCount, rxPollCount);
  }

  // 6. Comunicação UART com o Lafvin Master
  while (interSerial.available()) {
    char c = (char)interSerial.read();
    static char rxBuf[256];
    static size_t rxIdx = 0;

    if (c == '\n' || c == '\r') {
      if (rxIdx > 0) {
        rxBuf[rxIdx] = '\0';

        if (strncmp(rxBuf, "CMD:", 4) == 0 || strcmp(rxBuf, "BATT") == 0 ||
            strcmp(rxBuf, "BATTERY") == 0) {
          // Comando direto via UART recebido do Master Lafvin
          lastControlReceivedTime = now;
          printLog("[C6 ROVER] <<< %s\n", rxBuf);
          handleIncomingCommand(rxBuf);
        } else if (strncmp(rxBuf, "PING:", 5) == 0) {
          uint32_t seq = 0;
          uint32_t incomingId = 0;
          char cmdStr[64] = "NONE";
          long lat7 = 0, lng7 = 0;
          float spd = 0.0f, head = 0.0f;
          uint32_t sats = 0, fix = 0;
          int parsed = sscanf(rxBuf + 5, "%u:%u:%63[^:]:%ld:%ld:%f:%f:%u:%u",
                              &seq, &incomingId, cmdStr, &lat7, &lng7, &spd,
                              &head, &sats, &fix);
          if (parsed >= 2 && incomingId > 0 && incomingId != roverId) {
            roverId = (uint8_t)incomingId;
            c6Prefs.putUChar("id", roverId);
            printLog("[C6 ROVER] ★ ID sincronizado com Lafvin e "
                     "gravado em "
                     "NVS: %u\n",
                     roverId);
          }
          if (parsed >= 9) {
            gps.setValues((double)lat7 / 10000000.0, (double)lng7 / 10000000.0,
                          spd, head, (uint8_t)sats, fix > 0);
            maybeAutoSetHome();
          }

          // PING recebido do Lafvin Master: ligação local UART está
          // 100% viva
          lastControlReceivedTime = now;

          // Se vier um comando embutido no PING:
          if (strcmp(cmdStr, "NONE") != 0) {
            handleIncomingCommand(cmdStr);
          }

          // Resposta rica de telemetria para o Lafvin Master:
          // PONG:<seq>:<batMv>:<batA>:<batPct>:<lat7>:<lng7>:<spd>:<head>:<sats>:<fix>:<motSt>:<rud>:<thr>:<winch>:<rack>:<depth>:<loraSt>:<rssi>:<snr>:<ancSt>:<pulses>:<topLimit>
          char pong[256];
          snprintf(pong, sizeof(pong),
                   "PONG:%u:%u:%.2f:%u:%ld:%ld:%.1f:%.1f:%u:%u:%u:%"
                   "d:%d:%d:%d:%"
                   "u:%s:%.1f:%.1f:%u:%ld:%d\n",
                   seq, battery.getVoltageMv(), battery.getCurrentAmps(),
                   battery.getPercentage(), (long)gps.getLatDeg7(),
                   (long)gps.getLngDeg7(), gps.getSpeedKnots(),
                   gps.getHeading(), gps.getSatellites(), gps.getFixQuality(),
                   currentMotorStatus, actuators.getRudder(),
                   actuators.getThrottle(), actuators.getWinchPulseUs(),
                   actuators.isRackReleased() ? 1 : 0,
                   actuators.getAnchorDepthCm(), loraReady ? "RF_OK" : "RF_ERR",
                   lastRssi, lastSnr, actuators.getAnchorStatus(),
                   actuators.getAnchorHallPulses(),
                   actuators.isAnchorAtTopLimit() ? 1 : 0);
          interSerial.print(pong);
          sendLoraStatToMaster();
          sendCompassStatToMaster();
          sendWindStatToMaster();
          sendHomeStatToMaster();
          sendBleStatToMaster();
          printLog("[C6 ROVER] <<< %s | >>> PONG: Bat=%.2fV / "
                   "%.2fA (%d%%) "
                   "LoRa=%s | Head=%.1f° (%s) | Winch=%dus | "
                   "Depth=%ucm\n",
                   rxBuf, battery.getVoltageMv() / 1000.0f,
                   battery.getCurrentAmps(), battery.getPercentage(),
                   loraReady ? "RF_OK" : "RF_ERR", gps.getHeading(),
                   compass.isReady() ? "BNO055" : "GPS_COG",
                   actuators.getWinchPulseUs(), actuators.getAnchorDepthCm());
        }
        rxIdx = 0;
      }
    } else {
      if (rxIdx < sizeof(rxBuf) - 1)
        rxBuf[rxIdx++] = c;
    }
  }

  // 7. Consola de comandos Serial (ex: SET_ID 2, WINCH 1800, ALARM
  // 10, LIMIT, ZERO, ANC_CFG)
  Stream *cmdStream = nullptr;
  if (Serial.available())
    cmdStream = &Serial;
  else if (Serial0.available())
    cmdStream = &Serial0;

  if (cmdStream != nullptr) {
    String cmd = cmdStream->readStringUntil('\n');
    cmd.trim();
    if (cmd.startsWith("SET_ID ") || cmd.startsWith("ID ")) {
      int newId = cmd.substring(cmd.indexOf(' ') + 1).toInt();
      if (newId >= 1 && newId <= 254) {
        roverId = (uint8_t)newId;
        c6Prefs.putUChar("id", roverId);
        printLog("[C6] ★ ID guardado em NVS: %d\n", newId);
      }
    } else if (cmd.startsWith("WINCH ")) {
      int pulse = cmd.substring(6).toInt();
      if (pulse <= 0) {
        actuators.stopWinch();
        printLog("[C6] Guincho parado (Sinal 0V no GPIO %d)\n", PIN_C6_WINCH);
      } else {
        actuators.setWinchMicroseconds(pulse);
        printLog("[C6] Guincho acionado: %d us no GPIO %d\n", pulse,
                 PIN_C6_WINCH);
      }
    } else if (cmd == "WINCH_STOP" || cmd == "STOP") {
      actuators.stopWinch();
      printLog("[C6] Guincho parado (0V)\n");
    } else if (cmd == "RACK RELEASE") {
      actuators.releaseRack();
      printLog("[C6] Trinco da cremalheira SOLTO (%u graus, inv=%d)\n",
               actuators.getRackAngleReleased(),
               actuators.isRackInverted() ? 1 : 0);
    } else if (cmd == "RACK ENGAGE") {
      actuators.engageRack();
      printLog("[C6] Trinco da cremalheira TRAVADO (%u graus, inv=%d)\n",
               actuators.getRackAngleEngaged(),
               actuators.isRackInverted() ? 1 : 0);
    } else if (cmd == "RACK RELAX") {
      actuators.relaxRack();
      printLog("[C6] Trinco relaxado\n");
    } else if (cmd.startsWith("RACK_CFG ")) {
      int eng = RACK_POS_ENGAGED, rel = RACK_POS_RELEASED,
          inv = RACK_SERVO_INVERTED_DEFAULT ? 1 : 0;
      if (sscanf(cmd.c_str() + 9, "%d %d %d", &eng, &rel, &inv) >= 2) {
        eng = constrain(eng, 0, 180);
        rel = constrain(rel, 0, 180);
        bool invBool = (inv != 0);
        actuators.setRackConfig((uint8_t)eng, (uint8_t)rel, invBool, true);
        c6Prefs.putUChar("rck_eng", (uint8_t)eng);
        c6Prefs.putUChar("rck_rel", (uint8_t)rel);
        c6Prefs.putBool("rck_inv", invBool);
        printLog("[C6] Calibracao Cremalheira: Encosto=%d°, Livre=%d°, "
                 "Invertido=%d\n",
                 eng, rel, invBool ? 1 : 0);
      }
    } else if (cmd.startsWith("RACK ")) {
      int ang = cmd.substring(5).toInt();
      actuators.setRackAngle((uint8_t)constrain(ang, 0, 180));
      printLog("[C6] Trinco da cremalheira movido para %d graus\n",
               constrain(ang, 0, 180));
    } else if (cmd.startsWith("ALARM ") || cmd == "ALARM") {
      int dur = 10;
      if (cmd.startsWith("ALARM "))
        dur = cmd.substring(6).toInt();
      if (dur > 0) {
        actuators.triggerAlarm((uint16_t)dur);
        printLog("[C6] Alarme/Strobe WS2812B ativado por %d seg\n", dur);
      } else {
        actuators.stopAlarm();
#if defined(PIN_STROBE_LEDS) && (PIN_STROBE_LEDS >= 0)
        ledTestMode = LED_MODE_OFF;
        ledForceRefresh = true;
#endif
        printLog("[C6] Alarme/Strobe WS2812B desligado\n");
      }
#if defined(PIN_STROBE_LEDS) && (PIN_STROBE_LEDS >= 0)
    } else if (cmd.startsWith("LED ")) {
      String sub = cmd.substring(4);
      sub.trim();
      if (sub.equalsIgnoreCase("OFF") || sub == "0") {
        handleIncomingCommand("CMD:LED:OFF");
      } else if (sub.equalsIgnoreCase("STROBE") ||
                 sub.equalsIgnoreCase("RAINBOW") ||
                 sub.equalsIgnoreCase("CHASE") || sub.equalsIgnoreCase("NAV") ||
                 sub.equalsIgnoreCase("BEACON") ||
                 sub.equalsIgnoreCase("POLICE")) {
        String c = "CMD:LED:MODE:" + sub;
        handleIncomingCommand(c.c_str());
      } else {
        int r = 255, g = 255, b = 255;
        if (sscanf(sub.c_str(), "%d %d %d", &r, &g, &b) == 3) {
          char c[48];
          snprintf(c, sizeof(c), "CMD:LED:SOLID:%d:%d:%d", r, g, b);
          handleIncomingCommand(c);
        }
      }
#endif
    } else if (cmd == "LIMIT" || cmd == "ANCHOR") {
      printLog("[C6] Fim de curso da ancora (GPIO %d): %s (Nivel "
               "digital: %d)\n",
               PIN_ANCHOR_DETECTOR,
               actuators.isAnchorAtTopLimit() ? "ACIONADO (NO TOPO)" : "LIVRE",
               digitalRead(PIN_ANCHOR_DETECTOR));
      printLog("[C6] Sensor Hall DRV5032 (GPIO %d): Nivel=%d | "
               "Pulsos=%ld | "
               "Voltas=%.2f | Profundidade=%u cm (Tambor=%.1fmm)\n",
               PIN_ANCHOR_HALL, digitalRead(PIN_ANCHOR_HALL),
               actuators.getAnchorHallPulses(),
               actuators.getAnchorRevolutions(), actuators.getAnchorDepthCm(),
               actuators.getAnchorDrumDiamMm());
    } else if (cmd == "ZERO_ANCHOR" || cmd == "ZERO") {
      actuators.zeroAnchorCounter();
      printLog("[C6] Contador de cabo da ancora ZERADO (0.0 cm)\n");
    } else if (cmd.startsWith("ANC_CFG ")) {
      float d = 30.0f;
      int p = 1;
      if (sscanf(cmd.c_str() + 8, "%f %d", &d, &p) >= 1) {
        actuators.setAnchorCalibration(d, (uint8_t)p);
        c6Prefs.putFloat("anc_diam", d);
        c6Prefs.putUChar("anc_pulses", (uint8_t)p);
        printLog("[C6] Calibracao da ancora definida: Diam=%.1fmm, "
                 "Pulsos=%d\n",
                 d, p);
      }
    } else if (cmd == "BATT" || cmd == "BATTERY") {
      battery.update();
      printLog("[C6] Bateria (%uS): %.2f V (%u%%) | Corrente: %.2f A | "
               "ADC Bruto: VOLT(GPIO%d/J_BATT-3)=%.1f mV, "
               "CURR(GPIO%d/J_BATT-2)=%.1f mV\n",
               battery.getCellCount(), battery.getVoltageMv() / 1000.0f,
               battery.getPercentage(), battery.getCurrentAmps(),
               PIN_C6_ADC_VOLT, battery.getRawVoltAdcMv(), PIN_C6_ADC_CURR,
               battery.getRawCurrAdcMv());
    } else if (cmd == "COMPASS" || cmd == "BNO055") {
      printLog("[C6] Bussola GY-BNO055 (J_EXP SDA=GPIO%d, "
               "SCL=GPIO%d): %s\n",
               PIN_C6_EXP_SDA, PIN_C6_EXP_SCL,
               compass.isReady() ? "ONLINE (Modo NDOF 9-Eixos)"
                                 : "OFFLINE (Fallback GPS COG)");
      if (compass.isReady()) {
        printLog("[C6]   I2C=0x%02X | Proa=%.1f° (Bruto=%.1f°, "
                 "Offset=%.1f°) | "
                 "Roll=%.1f° Pitch=%.1f° | Cal[Sys=%u Gyro=%u "
                 "Acc=%u Mag=%u]\n",
                 compass.getI2cAddress(), compass.getHeading(),
                 compass.getRawHeading(), compass.getHeadingOffset(),
                 compass.getRoll(), compass.getPitch(), compass.getCalSys(),
                 compass.getCalGyro(), compass.getCalAccel(),
                 compass.getCalMag());
      }
    } else if (cmd == "COMPASS_ZERO") {
      float newOff = compass.zeroCurrentHeading();
      c6Prefs.putFloat("cmp_off", newOff);
      printLog("[C6] ★ Bussola alinhada a Proa (0.0°) | "
               "Offset=%.1f° guardado "
               "em NVS\n",
               newOff);
    } else if (cmd.startsWith("COMPASS_OFFSET ")) {
      float off = cmd.substring(15).toFloat();
      compass.setHeadingOffset(off);
      c6Prefs.putFloat("cmp_off", compass.getHeadingOffset());
      printLog("[C6] ★ Offset da bussola definido para %.1f° e "
               "guardado em NVS\n",
               compass.getHeadingOffset());
    } else if (cmd == "WIND") {
      handleIncomingCommand("CMD:WIND_DIAG");
    } else if (cmd == "WIND_ZERO") {
      handleIncomingCommand("CMD:WIND_ZERO");
    }
  }
}
