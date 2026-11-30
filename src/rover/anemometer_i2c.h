#pragma once

#include "config_common.h"
#include <Arduino.h>
#include <Wire.h>
#include <math.h>

// =========================================================================
// DRIVER I2C PASSIVO PARA ANEMÓMETRO MAGNÉTICO COAXIAL (SUB-PLACA ANEMO_SUB)
// Barramento partilhado em J_WIND / J_IMU: SDA = GPIO 1, SCL = GPIO 11 (100 kHz)
//   - Direção (0..360°): ams AS5600-ASOM (0x36) no centro coaxial (0, 0)
//   - Velocidade (RPM):  TI DRV5033 (Hall 20kHz, R=8.00mm) -> NXP PCF8583T (0x50)
//                        em modo Contador de Eventos BCD (reg 0x00 = 0x20)
// =========================================================================

class AnemometerI2C {
public:
  static constexpr uint8_t AS5600_ADDR = 0x36;
  static constexpr uint8_t AS5600_REG_STATUS = 0x0B;
  static constexpr uint8_t AS5600_REG_RAW_ANGLE = 0x0C;

  static constexpr uint8_t PCF8583_ADDR = 0x50;
  static constexpr uint8_t PCF8583_REG_CTRL = 0x00;
  static constexpr uint8_t PCF8583_REG_CNT_LSB = 0x01; // Unidades/Dezenas BCD
  static constexpr uint8_t PCF8583_CTRL_EVENT_CNT = 0x20;

  // 2 ímanes axiais a 180° em R = 8.00 mm -> 2 pulsos por rotação
  static constexpr float PULSES_PER_REV = 2.0f;
  // Constante aerodinâmica base do rotor de 3 conchas (m/s por rev/s)
  static constexpr float BASE_MPS_PER_RPS = 0.62f;
  static constexpr float MPS_TO_KNOTS = 1.943844f;
  static constexpr uint8_t GUST_WINDOW_SAMPLES = 12; // 12 * 250ms = 3.0s

  bool begin(int sdaPin = PIN_C6_EXP_SDA, int sclPin = PIN_C6_EXP_SCL,
             bool initWire = false) {
    _sdaPin = sdaPin;
    _sclPin = sclPin;
    if (initWire) {
      Wire.begin(_sdaPin, _sclPin, 100000);
      Wire.setTimeOut(20);
    }
    return tryInitializeSensors(true);
  }

  void update() {
    uint32_t now = millis();

    // Hot-plug / recuperação silenciosa a cada 5 segundos se algum chip faltar
    if (!_dirReady || !_spdReady) {
      if (now - _lastRetryMs >= 5000) {
        _lastRetryMs = now;
        tryInitializeSensors(false);
      }
    }

    // 1. Leitura de direção AS5600 a 20 Hz (50 ms)
    if (_dirReady && (now - _lastDirReadMs >= 50)) {
      _lastDirReadMs = now;
      readDirectionSample();
    }

    // 2. Leitura de velocidade PCF8583 + janela de rajada 3s a 4 Hz (250 ms)
    if (_spdReady && (now - _lastSpdReadMs >= 250)) {
      readSpeedSample(now);
    }

    _ready = (_dirReady || _spdReady);
  }

  void updateTrueWind(float headingDeg, bool headingValid,
                      float gpsSpeedKnots, float gpsCourseDeg, bool gpsFix) {
    _lastHeadingDeg = headingDeg;
    _lastHeadingValid = headingValid;
    _lastGpsSpeedKn = gpsSpeedKnots;
    _lastGpsCourseDeg = gpsCourseDeg;
    _lastGpsFix = gpsFix;

    if (!headingValid && !(gpsFix && gpsSpeedKnots >= 0.5f)) {
      _trueValid = false;
      _trueSpeedKnots = _apparentSpeedKnots;
      _trueDirDeg = _apparentDirDeg;
      return;
    }

    float vesselHeading = headingValid ? headingDeg : gpsCourseDeg;
    float awaGeoDeg = wrap360(vesselHeading + _apparentDirDeg);
    float awaGeoRad = awaGeoDeg * DEG_TO_RAD;

    // Vetor do fluxo de ar sobre o convés (para onde o ar se desloca)
    float aws = _apparentSpeedKnots;
    float airFlowN = -aws * cosf(awaGeoRad);
    float airFlowE = -aws * sinf(awaGeoRad);

    float trueAirN = airFlowN;
    float trueAirE = airFlowE;
    if (gpsFix && gpsSpeedKnots >= 0.3f) {
      float cogRad = gpsCourseDeg * DEG_TO_RAD;
      float boatN = gpsSpeedKnots * cosf(cogRad);
      float boatE = gpsSpeedKnots * sinf(cogRad);
      trueAirN += boatN;
      trueAirE += boatE;
    }

    _trueSpeedKnots = hypotf(trueAirN, trueAirE);
    if (_trueSpeedKnots >= 0.15f) {
      // Convenção meteorológica náutica: direção DE ONDE sopra o vento
      _trueDirDeg = wrap360(atan2f(-trueAirE, -trueAirN) * RAD_TO_DEG);
    } else if (!_trueValid) {
      _trueDirDeg = awaGeoDeg;
    }
    _trueValid = true;
  }

  bool reinit() {
    _dirReady = false;
    _spdReady = false;
    _ready = false;
    _dirFailCount = 0;
    _spdFailCount = 0;
    _emaInit = false;
    return tryInitializeSensors(true);
  }

  float zeroCurrentDirection() {
    float newOff = wrap180(-_rawDirDeg);
    _dirOffsetDeg = newOff;
    _emaInit = false;
    _apparentDirDeg = 0.0f;
    if (_trueValid) {
      updateTrueWind(_lastHeadingDeg, _lastHeadingValid, _lastGpsSpeedKn,
                     _lastGpsCourseDeg, _lastGpsFix);
    }
    return _dirOffsetDeg;
  }

  void setCalibration(float offsetDeg, float speedFactor) {
    _dirOffsetDeg = wrap180(offsetDeg);
    if (speedFactor >= 0.10f && speedFactor <= 5.00f) {
      _speedFactor = speedFactor;
    }
    _emaInit = false;
  }

  void resetPulseCounter() {
    _totalPulses = 0;
    if (_spdReady) {
      initPcf8583Counter();
    }
  }

  // Estado
  bool isReady() const { return _ready; }
  bool isDirReady() const { return _dirReady; }
  bool isSpdReady() const { return _spdReady; }
  bool isTrueWindValid() const { return _trueValid; }
  uint8_t getMagStatus() const { return _magStatus; }

  // Leituras aparentes e reais
  float getRawDirDeg() const { return _rawDirDeg; }
  float getApparentDirDeg() const { return _apparentDirDeg; }
  float getApparentSpeedMps() const { return _apparentSpeedMps; }
  float getApparentSpeedKnots() const { return _apparentSpeedKnots; }
  float getGustKnots() const { return _gustSpeedKnots; }
  float getTrueDirDeg() const { return _trueDirDeg; }
  float getTrueSpeedKnots() const { return _trueSpeedKnots; }

  // Valores efetivos para telemetria (Real se válido, senão Aparente)
  float getEffectiveSpeedKnots() const {
    return _trueValid ? _trueSpeedKnots : _apparentSpeedKnots;
  }
  float getEffectiveDirDeg() const {
    return _trueValid ? _trueDirDeg : _apparentDirDeg;
  }

  // Calibração e diagnóstico
  float getDirOffsetDeg() const { return _dirOffsetDeg; }
  float getSpeedFactor() const { return _speedFactor; }
  uint32_t getTotalPulses() const { return _totalPulses; }

  const char *getMagStatusStr() const {
    switch (_magStatus) {
    case 1:
      return "OK";
    case 2:
      return "FRACO";
    case 3:
      return "FORTE";
    default:
      return "AUSENTE";
    }
  }

private:
  int _sdaPin = PIN_C6_EXP_SDA;
  int _sclPin = PIN_C6_EXP_SCL;

  bool _ready = false;
  bool _dirReady = false;
  bool _spdReady = false;
  bool _trueValid = false;

  uint8_t _dirFailCount = 0;
  uint8_t _spdFailCount = 0;
  uint8_t _magStatus = 0; // 0=Ausente, 1=OK, 2=Fraco, 3=Forte

  uint32_t _lastRetryMs = 0;
  uint32_t _lastDirReadMs = 0;
  uint32_t _lastSpdReadMs = 0;
  uint32_t _lastNonZeroPulseMs = 0;
  uint32_t _lastPulseCount = 0;
  uint32_t _totalPulses = 0;

  float _rawDirDeg = 0.0f;
  float _apparentDirDeg = 0.0f;
  float _apparentSpeedMps = 0.0f;
  float _apparentSpeedKnots = 0.0f;
  float _gustSpeedKnots = 0.0f;
  float _trueDirDeg = 0.0f;
  float _trueSpeedKnots = 0.0f;
  float _lastHeadingDeg = 0.0f;
  bool _lastHeadingValid = false;
  float _lastGpsSpeedKn = 0.0f;
  float _lastGpsCourseDeg = 0.0f;
  bool _lastGpsFix = false;

  float _dirOffsetDeg = 0.0f;
  float _speedFactor = 1.0f;

  bool _emaInit = false;
  float _emaSin = 0.0f;
  float _emaCos = 1.0f;

  float _gustRing[GUST_WINDOW_SAMPLES] = {0};
  uint8_t _gustIdx = 0;

  static float wrap360(float deg) {
    while (deg >= 360.0f)
      deg -= 360.0f;
    while (deg < 0.0f)
      deg += 360.0f;
    return deg;
  }

  static float wrap180(float deg) {
    while (deg > 180.0f)
      deg -= 360.0f;
    while (deg <= -180.0f)
      deg += 360.0f;
    return deg;
  }

  bool tryInitializeSensors(bool verbose) {
    // 1. Verificar AS5600 (0x36)
    if (!_dirReady && probeAddr(AS5600_ADDR)) {
      uint8_t st = 0;
      if (readReg(AS5600_ADDR, AS5600_REG_STATUS, &st, 1)) {
        _dirReady = true;
        _dirFailCount = 0;
        updateMagStatus(st);
        if (verbose) {
          Serial.printf(
              "[WIND] ★ AS5600 (0x%02X) detetado em J_WIND | Iman=%s\n",
              AS5600_ADDR, getMagStatusStr());
        }
      }
    }

    // 2. Verificar e configurar PCF8583 (0x50) em modo Event Counter BCD
    if (!_spdReady && probeAddr(PCF8583_ADDR)) {
      if (initPcf8583Counter()) {
        _spdReady = true;
        _spdFailCount = 0;
        if (verbose) {
          Serial.printf("[WIND] ★ PCF8583T (0x%02X) inicializado em Modo "
                        "Event Counter (0x20)\n",
                        PCF8583_ADDR);
        }
      }
    }

    _ready = (_dirReady || _spdReady);
    if (!_ready && verbose) {
      Serial.printf("[WIND] Anemómetro ainda não detetado em J_WIND "
                    "(SDA=GPIO%d, SCL=GPIO%d | AS5600=0x%02X, PCF8583=0x%02X)\n",
                    _sdaPin, _sclPin, AS5600_ADDR, PCF8583_ADDR);
    }
    return _ready;
  }

  bool initPcf8583Counter() {
    // Configurar registo 0x00 = 0x20 (Event Counter mode, contagem ativa) e zerar 0x01..0x03
    Wire.beginTransmission(PCF8583_ADDR);
    Wire.write(PCF8583_REG_CTRL);
    Wire.write(PCF8583_CTRL_EVENT_CNT);
    Wire.write((uint8_t)0x00);
    Wire.write((uint8_t)0x00);
    Wire.write((uint8_t)0x00);
    if (Wire.endTransmission() != 0) {
      return false;
    }
    _lastPulseCount = 0;
    _lastSpdReadMs = millis();
    _lastNonZeroPulseMs = _lastSpdReadMs;
    return true;
  }

  void updateMagStatus(uint8_t statusByte) {
    bool md = (statusByte & 0x20) != 0; // Magnet detected
    bool ml = (statusByte & 0x10) != 0; // Magnet too weak
    bool mh = (statusByte & 0x08) != 0; // Magnet too strong
    if (!md) {
      _magStatus = 0;
    } else if (mh) {
      _magStatus = 3;
    } else if (ml) {
      _magStatus = 2;
    } else {
      _magStatus = 1;
    }
  }

  void readDirectionSample() {
    uint8_t buf[3] = {0};
    if (!readReg(AS5600_ADDR, AS5600_REG_STATUS, buf, 3)) {
      _dirFailCount++;
      if (_dirFailCount >= 10) {
        _dirReady = false;
        _dirFailCount = 0;
        _magStatus = 0;
        Serial.println("[WIND] AVISO: AS5600 desligado em J_WIND!");
      }
      return;
    }
    _dirFailCount = 0;
    updateMagStatus(buf[0]);

    uint16_t raw12 =
        (uint16_t)(((uint16_t)(buf[1] & 0x0F) << 8) | (uint16_t)buf[2]);
    _rawDirDeg = (static_cast<float>(raw12) * 360.0f) / 4096.0f;

    float degWithOffset = wrap360(_rawDirDeg + _dirOffsetDeg);
    float rad = degWithOffset * DEG_TO_RAD;
    float s = sinf(rad);
    float c = cosf(rad);

    if (!_emaInit) {
      _emaSin = s;
      _emaCos = c;
      _emaInit = true;
    } else {
      constexpr float ALPHA_DIR = 0.20f;
      _emaSin = (1.0f - ALPHA_DIR) * _emaSin + ALPHA_DIR * s;
      _emaCos = (1.0f - ALPHA_DIR) * _emaCos + ALPHA_DIR * c;
    }

    _apparentDirDeg = wrap360(atan2f(_emaSin, _emaCos) * RAD_TO_DEG);
  }

  void readSpeedSample(uint32_t now) {
    uint32_t dtMs = now - _lastSpdReadMs;
    if (dtMs == 0)
      return;

    uint8_t bcd[3] = {0};
    if (!readReg(PCF8583_ADDR, PCF8583_REG_CNT_LSB, bcd, 3)) {
      _spdFailCount++;
      if (_spdFailCount >= 6) {
        _spdReady = false;
        _spdFailCount = 0;
        Serial.println("[WIND] AVISO: PCF8583T desligado em J_WIND!");
      }
      return;
    }
    _spdFailCount = 0;
    _lastSpdReadMs = now;

    // Validar nibbles BCD (0..9) em cada byte
    for (int i = 0; i < 3; i++) {
      if ((bcd[i] & 0x0F) > 9 || ((bcd[i] >> 4) & 0x0F) > 9) {
        return; // Leitura BCD corrompida, ignora este ciclo
      }
    }

    uint32_t d0 = (uint32_t)(bcd[0] & 0x0F) + 10UL * ((bcd[0] >> 4) & 0x0F);
    uint32_t d1 = (uint32_t)(bcd[1] & 0x0F) + 10UL * ((bcd[1] >> 4) & 0x0F);
    uint32_t d2 = (uint32_t)(bcd[2] & 0x0F) + 10UL * ((bcd[2] >> 4) & 0x0F);
    uint32_t count = d0 + d1 * 100UL + d2 * 10000UL;

    uint32_t deltaPulses = (count >= _lastPulseCount)
                               ? (count - _lastPulseCount)
                               : ((1000000UL - _lastPulseCount) + count);
    _lastPulseCount = count;

    if (deltaPulses > 5000UL) {
      deltaPulses = 0;
    }
    _totalPulses += deltaPulses;

    float dtSec = static_cast<float>(dtMs) / 1000.0f;
    float instMps = 0.0f;
    if (deltaPulses > 0) {
      _lastNonZeroPulseMs = now;
      float rps = (static_cast<float>(deltaPulses) / PULSES_PER_REV) / dtSec;
      instMps = (BASE_MPS_PER_RPS * rps + 0.18f) * _speedFactor;
      _apparentSpeedMps = 0.55f * _apparentSpeedMps + 0.45f * instMps;
    } else {
      if (now - _lastNonZeroPulseMs >= 750UL) {
        _apparentSpeedMps = 0.0f;
      } else {
        _apparentSpeedMps *= 0.55f;
      }
    }

    _apparentSpeedKnots = _apparentSpeedMps * MPS_TO_KNOTS;

    // Atualizar janela deslizante de 3 segundos para rajada máxima
    _gustRing[_gustIdx] = _apparentSpeedKnots;
    _gustIdx = (_gustIdx + 1) % GUST_WINDOW_SAMPLES;

    float maxGust = 0.0f;
    for (uint8_t i = 0; i < GUST_WINDOW_SAMPLES; i++) {
      if (_gustRing[i] > maxGust) {
        maxGust = _gustRing[i];
      }
    }
    _gustSpeedKnots = maxGust;
  }

  bool probeAddr(uint8_t addr) {
    Wire.beginTransmission(addr);
    return (Wire.endTransmission() == 0);
  }

  bool readReg(uint8_t addr, uint8_t reg, uint8_t *buf, uint8_t len) {
    Wire.beginTransmission(addr);
    Wire.write(reg);
    if (Wire.endTransmission(false) != 0) {
      return false;
    }
    if (Wire.requestFrom(addr, len) != len) {
      return false;
    }
    for (uint8_t i = 0; i < len; i++) {
      buf[i] = Wire.read();
    }
    return true;
  }
};
