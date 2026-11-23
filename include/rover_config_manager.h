#pragma once

#include "config_common.h"
#include "lora_protocol.h"
#include "sd_card_manager.h"
#include <Arduino.h>
#include <ArduinoJson.h>
#include <Preferences.h>

/**
 * Estrutura de configuração geral do Rover
 */
struct RoverConfig {
  uint8_t roverId;
  String apSsid;
  String apPassword;
  uint8_t screenBrightness;    // 0 - 100%
  uint8_t batteryCells;        // 3, 4, or 6
  uint16_t batteryCapacityMah; // e.g. 3000 mAh
  float anchorDrumDiamMm;      // Diâmetro do tambor do guincho da âncora (mm,
                               // ex: 30.0)
  uint8_t
      anchorPulsesPerRev; // Número de pulsos/ímanes por volta do tambor (ex: 1)
  uint8_t
      rackAngleEngaged; // Ângulo de encosto / travado da cremalheira (0-180°)
  uint8_t rackAngleReleased; // Ângulo livre / solto da cremalheira (0-180°)
  bool rackInverted;         // Inverter direção do servo da cremalheira
  bool motorInverted;        // Inverter sentido de rotação do motor ESC principal
  bool joystickEnabled;  // Habilitar/desabilitar leitura do joystick analógico
                         // físico (GPIO 3 / GPIO 0)
  bool joystickInvertX;  // Inverter Eixo X (Horizontal / Leme) do Joystick
  bool joystickInvertY;  // Inverter Eixo Y (Vertical / Propulsão) do Joystick
  bool joystickCalibrated; // Se o wizard de calibração já foi concluído
  uint16_t joyCenterX;     // ADC neutro X
  uint16_t joyCenterY;     // ADC neutro Y
  uint16_t joyXLeft;       // ADC fim de curso Esquerda
  uint16_t joyXRight;      // ADC fim de curso Direita
  uint16_t joyYUp;         // ADC fim de curso Cima
  uint16_t joyYDown;       // ADC fim de curso Baixo
  uint8_t ledCount;        // Quantidade de LEDs WS2812B na fita (GPIO 19)
  uint8_t ledBrightness; // Brilho da fita de LEDs WS2812B (5 - 100%)
  uint8_t ledModeAnims[7]; // Bitmask de Animação e Sinalização Náutica WS2812B por MotorStatus (0=IDLE..6=FAILSAFE)
  uint8_t c6LedBrightness; // Intensidade do LED RGB onboard da C6 (GPIO 8, 0 -
                           // 100%)
  String c6ModeColors[7];  // Cores #RRGGBB para cada MotorStatus
                           // (0=IDLE..6=FAILSAFE)
  float windDirOffsetDeg;  // Offset angular do catavento AS5600 (-180..+180 deg)
  float windSpeedFactor;   // Fator multiplicador de calibração da velocidade do vento (0.10..5.00)
};

static constexpr const char *DEFAULT_C6_MODE_COLORS[7] = {
    "#06B6D4", // 0: MOTOR_IDLE (Ciano)
    "#10B981", // 1: MOTOR_MANUAL (Verde)
    "#A855F7", // 2: MOTOR_HOLDING_STATION (Roxo)
    "#F59E0B", // 3: MOTOR_ANCHORED (Âmbar)
    "#3B82F6", // 4: MOTOR_MOVING_TO_TARGET (Azul)
    "#EC4899", // 5: MOTOR_RTL (Magenta)
    "#EF4444"  // 6: MOTOR_FAILSAFE (Vermelho)
};

/**
 * RoverConfigManager - Gere as configurações principais do Rover (ID, SSID,
 * Password AP, Brilho Ecrã, Bateria, Âncora) Sincroniza bidirecionalmente entre
 * o Cartão MicroSD (/config.json) e a memória NVS.
 */
class RoverConfigManager {
public:
  RoverConfigManager() : _sdCard(nullptr) {
    _config.roverId = 1;
    _config.apSsid = "WindDragons-Rover-01";
    _config.apPassword = "password123";
    _config.screenBrightness = 85;
    _config.batteryCells = 4;
    _config.batteryCapacityMah = 3000;
    _config.anchorDrumDiamMm = 30.0f;
    _config.anchorPulsesPerRev = 1;
    _config.rackAngleEngaged = RACK_POS_ENGAGED;
    _config.rackAngleReleased = RACK_POS_RELEASED;
    _config.rackInverted = RACK_SERVO_INVERTED_DEFAULT;
    _config.motorInverted = false;
    _config.joystickEnabled = false;
    _config.joystickInvertX = false;
    _config.joystickInvertY = false;
    _config.joystickCalibrated = false;
    _config.joyCenterX = 1600;
    _config.joyCenterY = 1600;
    _config.joyXLeft = 50;
    _config.joyXRight = 3200;
    _config.joyYUp = 50;
    _config.joyYDown = 3200;
    _config.ledCount = NUM_STROBE_LEDS;
    _config.ledBrightness = 100;
    _config.c6LedBrightness = 80;
    for (uint8_t i = 0; i < 7; i++) {
      _config.ledModeAnims[i] = DEFAULT_ROVER_LED_MODE_ANIMS[i];
      _config.c6ModeColors[i] = DEFAULT_C6_MODE_COLORS[i];
    }
    _config.windDirOffsetDeg = 0.0f;
    _config.windSpeedFactor = 1.0f;
  }

  static String normalizeHexColor(const String &raw, const char *fallback) {
    String s = raw;
    s.trim();
    if (s.startsWith("#"))
      s = s.substring(1);
    if (s.length() != 6)
      return String(fallback);
    for (uint8_t i = 0; i < 6; i++) {
      char c = s.charAt(i);
      bool valid = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') ||
                   (c >= 'A' && c <= 'F');
      if (!valid)
        return String(fallback);
    }
    s.toUpperCase();
    return "#" + s;
  }

  void begin(SDCardManager *sd = nullptr) {
    _sdCard = sd;
    loadConfig();
  }

  void setSDCardManager(SDCardManager *sd) {
    _sdCard = sd;
    if (_sdCard && _sdCard->isReady()) {
      if (_sdCard->fileExists("/config.json")) {
        loadConfigFromSD();
      } else {
        saveConfigToSD();
      }
    }
  }

  RoverConfig getConfig() const { return _config; }
  uint8_t getRoverId() const { return _config.roverId; }
  String getApSsid() const { return _config.apSsid; }
  String getApPassword() const { return _config.apPassword; }
  uint8_t getScreenBrightness() const { return _config.screenBrightness; }
  uint8_t getBatteryCells() const { return _config.batteryCells; }
  uint16_t getBatteryCapacityMah() const { return _config.batteryCapacityMah; }
  float getAnchorDrumDiamMm() const { return _config.anchorDrumDiamMm; }
  uint8_t getAnchorPulsesPerRev() const { return _config.anchorPulsesPerRev; }
  uint8_t getRackAngleEngaged() const { return _config.rackAngleEngaged; }
  uint8_t getRackAngleReleased() const { return _config.rackAngleReleased; }
  bool isRackInverted() const { return _config.rackInverted; }
  bool isMotorInverted() const { return _config.motorInverted; }
  bool isJoystickEnabled() const { return _config.joystickEnabled; }
  bool isJoystickInvertX() const { return _config.joystickInvertX; }
  bool isJoystickInvertY() const { return _config.joystickInvertY; }
  bool isJoystickCalibrated() const { return _config.joystickCalibrated; }
  uint16_t getJoyCenterX() const { return _config.joyCenterX; }
  uint16_t getJoyCenterY() const { return _config.joyCenterY; }
  uint16_t getJoyXLeft() const { return _config.joyXLeft; }
  uint16_t getJoyXRight() const { return _config.joyXRight; }
  uint16_t getJoyYUp() const { return _config.joyYUp; }
  uint16_t getJoyYDown() const { return _config.joyYDown; }
  uint8_t getLedCount() const { return _config.ledCount; }
  uint8_t getLedBrightness() const { return _config.ledBrightness; }
  uint8_t getLedModeAnim(uint8_t idx) const {
    if (idx >= 7)
      return DEFAULT_ROVER_LED_MODE_ANIMS[0];
    return _config.ledModeAnims[idx];
  }
  uint8_t getC6LedBrightness() const { return _config.c6LedBrightness; }
  String getC6ModeColor(uint8_t idx) const {
    if (idx >= 7)
      return String(DEFAULT_C6_MODE_COLORS[0]);
    return _config.c6ModeColors[idx];
  }
  float getWindDirOffsetDeg() const { return _config.windDirOffsetDeg; }
  float getWindSpeedFactor() const { return _config.windSpeedFactor; }

  void setRoverId(uint8_t id) { _config.roverId = id; }

  void setApSsid(const String &ssid) { _config.apSsid = ssid; }

  void setApPassword(const String &password) { _config.apPassword = password; }

  void setScreenBrightness(uint8_t brightness) {
    if (brightness > 100)
      brightness = 100;
    _config.screenBrightness = brightness;
  }

  void setBatteryCells(uint8_t cells) {
    if (cells == 3 || cells == 4 || cells == 6) {
      _config.batteryCells = cells;
    }
  }

  void setBatteryCapacityMah(uint16_t mah) {
    if (mah >= 500 && mah <= 50000) {
      _config.batteryCapacityMah = mah;
    }
  }

  void setAnchorCalibration(float diamMm, uint8_t pulsesPerRev) {
    if (diamMm >= 5.0f && diamMm <= 500.0f)
      _config.anchorDrumDiamMm = diamMm;
    if (pulsesPerRev >= 1 && pulsesPerRev <= 24)
      _config.anchorPulsesPerRev = pulsesPerRev;
    saveConfig();
  }

  void setWindCalibration(float offsetDeg, float speedFactor,
                          bool save = true) {
    while (offsetDeg > 180.0f)
      offsetDeg -= 360.0f;
    while (offsetDeg <= -180.0f)
      offsetDeg += 360.0f;
    _config.windDirOffsetDeg = offsetDeg;
    if (speedFactor >= 0.10f && speedFactor <= 5.00f) {
      _config.windSpeedFactor = speedFactor;
    }
    if (save)
      saveConfig();
  }

  void setRackConfig(uint8_t engagedAngle, uint8_t releasedAngle,
                     bool inverted) {
    if (engagedAngle <= 180)
      _config.rackAngleEngaged = engagedAngle;
    if (releasedAngle <= 180)
      _config.rackAngleReleased = releasedAngle;
    _config.rackInverted = inverted;
    saveConfig();
  }

  void setMotorInverted(bool invert, bool save = true) {
    _config.motorInverted = invert;
    if (save)
      saveConfig();
  }

  void setJoystickEnabled(bool enabled) {
    _config.joystickEnabled = enabled;
    saveConfig();
  }

  void setJoystickInvertX(bool invert, bool save = true) {
    _config.joystickInvertX = invert;
    if (save)
      saveConfig();
  }

  void setJoystickInvertY(bool invert, bool save = true) {
    _config.joystickInvertY = invert;
    if (save)
      saveConfig();
  }

  void setJoystickCalibration(uint16_t cx, uint16_t cy, uint16_t xl,
                              uint16_t xr, uint16_t yu, uint16_t yd,
                              bool save = true) {
    _config.joystickCalibrated = true;
    _config.joyCenterX = constrain((int)cx, 0, 4095);
    _config.joyCenterY = constrain((int)cy, 0, 4095);
    _config.joyXLeft = constrain((int)xl, 0, 4095);
    _config.joyXRight = constrain((int)xr, 0, 4095);
    _config.joyYUp = constrain((int)yu, 0, 4095);
    _config.joyYDown = constrain((int)yd, 0, 4095);
    if (save)
      saveConfig();
  }

  void setLedConfig(uint8_t count, uint8_t brightness) {
    if (count >= 1 && count <= 120)
      _config.ledCount = count;
    if (brightness <= 100)
      _config.ledBrightness = brightness;
    saveConfig();
  }

  void setLedModeAnim(uint8_t idx, uint8_t mask, bool save = false) {
    if (idx < 7) {
      _config.ledModeAnims[idx] = mask & 0x7F;
      if (save)
        saveConfig();
    }
  }

  void resetLedModeAnimsDefault(bool save = true) {
    for (uint8_t i = 0; i < 7; i++) {
      _config.ledModeAnims[i] = DEFAULT_ROVER_LED_MODE_ANIMS[i];
    }
    if (save)
      saveConfig();
  }

  String buildLedModeAnimsCommand() const {
    String cmd = "CMD:LED:MODECFG";
    for (uint8_t i = 0; i < 7; i++) {
      cmd += ":" + String(_config.ledModeAnims[i] & 0x7F);
    }
    return cmd;
  }

  void setC6LedBrightness(uint8_t brightness, bool save = false) {
    if (brightness > 100)
      brightness = 100;
    _config.c6LedBrightness = brightness;
    if (save)
      saveConfig();
  }

  void getScaledC6ModeColorRgb(uint8_t idx, uint8_t &rOut, uint8_t &gOut,
                               uint8_t &bOut) const {
    if (_config.c6LedBrightness == 0) {
      rOut = 0;
      gOut = 0;
      bOut = 0;
      return;
    }
    String hex = getC6ModeColor(idx < 7 ? idx : 0);
    if (hex.startsWith("#"))
      hex = hex.substring(1);
    uint32_t val = (uint32_t)strtoul(hex.c_str(), nullptr, 16);
    uint8_t r = (val >> 16) & 0xFF;
    uint8_t g = (val >> 8) & 0xFF;
    uint8_t b = val & 0xFF;
    rOut = (uint8_t)(((uint16_t)r * _config.c6LedBrightness) / 100);
    gOut = (uint8_t)(((uint16_t)g * _config.c6LedBrightness) / 100);
    bOut = (uint8_t)(((uint16_t)b * _config.c6LedBrightness) / 100);
  }

  void setC6ModeColor(uint8_t idx, const String &hex, bool save = false) {
    if (idx < 7) {
      _config.c6ModeColors[idx] =
          normalizeHexColor(hex, DEFAULT_C6_MODE_COLORS[idx]);
      if (save)
        saveConfig();
    }
  }

  void resetC6ModeColorsDefault(bool save = true) {
    for (uint8_t i = 0; i < 7; i++) {
      _config.c6ModeColors[i] = DEFAULT_C6_MODE_COLORS[i];
    }
    if (save)
      saveConfig();
  }

  String buildC6LedCfgCommand() const {
    String cmd = "CMD:C6LED:CFG:" + String(_config.c6LedBrightness);
    for (uint8_t i = 0; i < 7; i++) {
      String h = _config.c6ModeColors[i];
      if (h.startsWith("#"))
        h = h.substring(1);
      cmd += ":" + h;
    }
    return cmd;
  }

  void updateConfig(uint8_t id, const String &ssid, const String &password,
                    uint8_t brightness = 255, uint8_t cells = 0,
                    uint16_t capacityMah = 0) {
    _config.roverId = (id > 0) ? id : 1;
    if (ssid.length() > 0)
      _config.apSsid = ssid;
    if (password.length() >= 8)
      _config.apPassword = password;
    if (brightness <= 100) {
      _config.screenBrightness = brightness;
    }
    if (cells == 3 || cells == 4 || cells == 6) {
      _config.batteryCells = cells;
    }
    if (capacityMah >= 500 && capacityMah <= 50000) {
      _config.batteryCapacityMah = capacityMah;
    }
    saveConfig();
  }

  bool loadConfig() {
    bool loadedFromSD = false;

    // 1. Tentar ler primeiro do MicroSD (/config.json)
    if (_sdCard && _sdCard->isReady() && _sdCard->fileExists("/config.json")) {
      loadedFromSD = loadConfigFromSD();
    }

    // 2. Se não carregou do SD, carregar da memória não-volátil NVS
    if (!loadedFromSD) {
      Preferences prefs;
      prefs.begin("rover_cfg", true);
      _config.roverId = prefs.getUChar("id", 1);
      _config.apSsid = prefs.getString("ssid", "WindDragons-Rover-01");
      _config.apPassword = prefs.getString("pass", "password123");
      _config.screenBrightness = prefs.getUChar("bright", 85);
      _config.batteryCells = prefs.getUChar("cells", 4);
      if (_config.batteryCells != 3 && _config.batteryCells != 4 &&
          _config.batteryCells != 6) {
        _config.batteryCells = 4;
      }
      _config.batteryCapacityMah = prefs.getUShort("cap_mah", 3000);
      if (_config.batteryCapacityMah < 500 ||
          _config.batteryCapacityMah > 50000) {
        _config.batteryCapacityMah = 3000;
      }
      _config.anchorDrumDiamMm = prefs.getFloat("anc_diam", 30.0f);
      if (_config.anchorDrumDiamMm < 5.0f ||
          _config.anchorDrumDiamMm > 500.0f) {
        _config.anchorDrumDiamMm = 30.0f;
      }
      _config.anchorPulsesPerRev = prefs.getUChar("anc_pulses", 1);
      if (_config.anchorPulsesPerRev < 1 || _config.anchorPulsesPerRev > 24) {
        _config.anchorPulsesPerRev = 1;
      }
      _config.rackAngleEngaged = prefs.getUChar("rck_eng", RACK_POS_ENGAGED);
      if (_config.rackAngleEngaged > 180)
        _config.rackAngleEngaged = RACK_POS_ENGAGED;
      _config.rackAngleReleased = prefs.getUChar("rck_rel", RACK_POS_RELEASED);
      if (_config.rackAngleReleased > 180)
        _config.rackAngleReleased = RACK_POS_RELEASED;
      _config.rackInverted =
          prefs.getBool("rck_inv", RACK_SERVO_INVERTED_DEFAULT);
      if (_config.rackAngleEngaged == 10 && _config.rackAngleReleased == 160) {
        _config.rackAngleEngaged = RACK_POS_ENGAGED;
        _config.rackAngleReleased = RACK_POS_RELEASED;
        _config.rackInverted = RACK_SERVO_INVERTED_DEFAULT;
      }
      _config.joystickEnabled = prefs.getBool("joy_en", false);
      _config.motorInverted = prefs.getBool("mot_inv", false);
      _config.joystickInvertX = prefs.getBool("joy_inv_x", false);
      _config.joystickInvertY = prefs.getBool("joy_inv_y", false);
      _config.joystickCalibrated = prefs.getBool("joy_cal", false);
      _config.joyCenterX = prefs.getUShort("joy_cx", 1600);
      _config.joyCenterY = prefs.getUShort("joy_cy", 1600);
      _config.joyXLeft = prefs.getUShort("joy_xl", 50);
      _config.joyXRight = prefs.getUShort("joy_xr", 3200);
      _config.joyYUp = prefs.getUShort("joy_yu", 50);
      _config.joyYDown = prefs.getUShort("joy_yd", 3200);
      _config.ledCount = prefs.getUChar("led_cnt", NUM_STROBE_LEDS);
      if (_config.ledCount < 1 || _config.ledCount > 120)
        _config.ledCount = NUM_STROBE_LEDS;
      _config.ledBrightness = prefs.getUChar("led_brt", 100);
      if (_config.ledBrightness > 100)
        _config.ledBrightness = 100;
      _config.c6LedBrightness = prefs.getUChar("c6l_brt", 80);
      if (_config.c6LedBrightness > 100)
        _config.c6LedBrightness = 80;
      for (uint8_t i = 0; i < 7; i++) {
        char key[12];
        snprintf(key, sizeof(key), "led_m%u", i);
        _config.ledModeAnims[i] =
            prefs.getUChar(key, DEFAULT_ROVER_LED_MODE_ANIMS[i]) & 0x7F;
        snprintf(key, sizeof(key), "c6l_m%u", i);
        String raw = prefs.getString(key, DEFAULT_C6_MODE_COLORS[i]);
        _config.c6ModeColors[i] =
            normalizeHexColor(raw, DEFAULT_C6_MODE_COLORS[i]);
      }
      _config.windDirOffsetDeg = prefs.getFloat("wnd_off", 0.0f);
      while (_config.windDirOffsetDeg > 180.0f)
        _config.windDirOffsetDeg -= 360.0f;
      while (_config.windDirOffsetDeg <= -180.0f)
        _config.windDirOffsetDeg += 360.0f;
      _config.windSpeedFactor = prefs.getFloat("wnd_fac", 1.0f);
      if (_config.windSpeedFactor < 0.10f || _config.windSpeedFactor > 5.00f) {
        _config.windSpeedFactor = 1.0f;
      }
      prefs.end();
      Serial.printf(
          "[CONFIG] Carregado da memoria NVS -> ID: %u | SSID AP: %s | Brilho: "
          "%u%% | Bateria: %uS (%u mAh) | Âncora: Tambor=%.1fmm (%u p/rev) | "
          "Cremalheira: Encosto=%u° Livre=%u° Inv=%d | Joystick=%s | LEDs=%u "
          "(%u%%)\n",
          _config.roverId, _config.apSsid.c_str(), _config.screenBrightness,
          _config.batteryCells, _config.batteryCapacityMah,
          _config.anchorDrumDiamMm, _config.anchorPulsesPerRev,
          _config.rackAngleEngaged, _config.rackAngleReleased,
          _config.rackInverted ? 1 : 0,
          _config.joystickEnabled ? "ATIVO" : "DESATIVADO", _config.ledCount,
          _config.ledBrightness);
    }

    // 3. Se o cartão SD estiver presente mas ainda não possuir o /config.json,
    // criar com valores padrão
    if (_sdCard && _sdCard->isReady() && !_sdCard->fileExists("/config.json")) {
      saveConfigToSD();
    }

    return true;
  }

  bool saveConfig() {
    // Guarda na memória Flash (NVS)
    Preferences prefs;
    prefs.begin("rover_cfg", false);
    prefs.putUChar("id", _config.roverId);
    prefs.putString("ssid", _config.apSsid);
    prefs.putString("pass", _config.apPassword);
    prefs.putUChar("bright", _config.screenBrightness);
    prefs.putUChar("cells", _config.batteryCells);
    prefs.putUShort("cap_mah", _config.batteryCapacityMah);
    prefs.putFloat("anc_diam", _config.anchorDrumDiamMm);
    prefs.putUChar("anc_pulses", _config.anchorPulsesPerRev);
    prefs.putUChar("rck_eng", _config.rackAngleEngaged);
    prefs.putUChar("rck_rel", _config.rackAngleReleased);
    prefs.putBool("rck_inv", _config.rackInverted);
    prefs.putBool("mot_inv", _config.motorInverted);
    prefs.putBool("joy_en", _config.joystickEnabled);
    prefs.putBool("joy_inv_x", _config.joystickInvertX);
    prefs.putBool("joy_inv_y", _config.joystickInvertY);
    prefs.putBool("joy_cal", _config.joystickCalibrated);
    prefs.putUShort("joy_cx", _config.joyCenterX);
    prefs.putUShort("joy_cy", _config.joyCenterY);
    prefs.putUShort("joy_xl", _config.joyXLeft);
    prefs.putUShort("joy_xr", _config.joyXRight);
    prefs.putUShort("joy_yu", _config.joyYUp);
    prefs.putUShort("joy_yd", _config.joyYDown);
    prefs.putUChar("led_cnt", _config.ledCount);
    prefs.putUChar("led_brt", _config.ledBrightness);
    prefs.putUChar("c6l_brt", _config.c6LedBrightness);
    for (uint8_t i = 0; i < 7; i++) {
      char key[12];
      snprintf(key, sizeof(key), "led_m%u", i);
      prefs.putUChar(key, _config.ledModeAnims[i] & 0x7F);
      snprintf(key, sizeof(key), "c6l_m%u", i);
      prefs.putString(key, _config.c6ModeColors[i]);
    }
    prefs.putFloat("wnd_off", _config.windDirOffsetDeg);
    prefs.putFloat("wnd_fac", _config.windSpeedFactor);
    prefs.end();

    // Guarda no Cartão MicroSD
    if (_sdCard && _sdCard->isReady()) {
      saveConfigToSD();
    }
    return true;
  }

  bool loadConfigFromSD() {
    if (!_sdCard || !_sdCard->isReady() || !_sdCard->fileExists("/config.json"))
      return false;

    String jsonStr = _sdCard->readFile("/config.json", 2048);
    if (jsonStr.length() == 0)
      return false;

    JsonDocument doc;
    DeserializationError err = deserializeJson(doc, jsonStr);
    if (err) {
      Serial.printf("[CONFIG] Erro ao interpretar /config.json: %s\n",
                    err.c_str());
      return false;
    }

    if (doc["rover_id"].is<uint8_t>()) {
      _config.roverId = doc["rover_id"].as<uint8_t>();
    }
    if (doc["ap_ssid"].is<const char *>()) {
      _config.apSsid = doc["ap_ssid"].as<String>();
    } else if (doc["ssid"].is<const char *>()) {
      _config.apSsid = doc["ssid"].as<String>();
    }
    if (doc["ap_password"].is<const char *>()) {
      _config.apPassword = doc["ap_password"].as<String>();
    } else if (doc["password"].is<const char *>()) {
      _config.apPassword = doc["password"].as<String>();
    }
    if (doc["screen_brightness"].is<uint8_t>()) {
      _config.screenBrightness = doc["screen_brightness"].as<uint8_t>();
    } else if (doc["brightness"].is<uint8_t>()) {
      _config.screenBrightness = doc["brightness"].as<uint8_t>();
    }
    if (_config.screenBrightness > 100)
      _config.screenBrightness = 100;

    if (doc["battery_cells"].is<uint8_t>()) {
      uint8_t c = doc["battery_cells"].as<uint8_t>();
      if (c == 3 || c == 4 || c == 6)
        _config.batteryCells = c;
    } else if (doc["cells"].is<uint8_t>()) {
      uint8_t c = doc["cells"].as<uint8_t>();
      if (c == 3 || c == 4 || c == 6)
        _config.batteryCells = c;
    }

    if (doc["battery_capacity_mah"].is<uint16_t>()) {
      uint16_t m = doc["battery_capacity_mah"].as<uint16_t>();
      if (m >= 500 && m <= 50000)
        _config.batteryCapacityMah = m;
    } else if (doc["capacity_mah"].is<uint16_t>()) {
      uint16_t m = doc["capacity_mah"].as<uint16_t>();
      if (m >= 500 && m <= 50000)
        _config.batteryCapacityMah = m;
    }

    if (doc["anchor_drum_diam_mm"].is<float>()) {
      float d = doc["anchor_drum_diam_mm"].as<float>();
      if (d >= 5.0f && d <= 500.0f)
        _config.anchorDrumDiamMm = d;
    }
    if (doc["anchor_pulses_per_rev"].is<uint8_t>()) {
      uint8_t p = doc["anchor_pulses_per_rev"].as<uint8_t>();
      if (p >= 1 && p <= 24)
        _config.anchorPulsesPerRev = p;
    }
    if (doc["rack_angle_engaged"].is<int>()) {
      int eng = doc["rack_angle_engaged"].as<int>();
      if (eng >= 0 && eng <= 180)
        _config.rackAngleEngaged = (uint8_t)eng;
    }
    if (doc["rack_angle_released"].is<int>()) {
      int rel = doc["rack_angle_released"].as<int>();
      if (rel >= 0 && rel <= 180)
        _config.rackAngleReleased = (uint8_t)rel;
    }
    if (doc["rack_inverted"].is<bool>()) {
      _config.rackInverted = doc["rack_inverted"].as<bool>();
    }
    if (doc["motor_inverted"].is<bool>()) {
      _config.motorInverted = doc["motor_inverted"].as<bool>();
    }
    if (_config.rackAngleEngaged == 10 && _config.rackAngleReleased == 160) {
      _config.rackAngleEngaged = RACK_POS_ENGAGED;
      _config.rackAngleReleased = RACK_POS_RELEASED;
      _config.rackInverted = RACK_SERVO_INVERTED_DEFAULT;
    }
    if (doc["joystick_user_set"].is<bool>() &&
        doc["joystick_user_set"].as<bool>() &&
        doc["joystick_enabled"].is<bool>()) {
      _config.joystickEnabled = doc["joystick_enabled"].as<bool>();
    }
    if (doc["joystick_invert_x"].is<bool>()) {
      _config.joystickInvertX = doc["joystick_invert_x"].as<bool>();
    }
    if (doc["joystick_invert_y"].is<bool>()) {
      _config.joystickInvertY = doc["joystick_invert_y"].as<bool>();
    }
    if (doc["joy_calibrated"].is<bool>()) {
      _config.joystickCalibrated = doc["joy_calibrated"].as<bool>();
    }
    if (doc["joy_center_x"].is<uint16_t>()) {
      _config.joyCenterX = doc["joy_center_x"].as<uint16_t>();
    }
    if (doc["joy_center_y"].is<uint16_t>()) {
      _config.joyCenterY = doc["joy_center_y"].as<uint16_t>();
    }
    if (doc["joy_x_left"].is<uint16_t>()) {
      _config.joyXLeft = doc["joy_x_left"].as<uint16_t>();
    }
    if (doc["joy_x_right"].is<uint16_t>()) {
      _config.joyXRight = doc["joy_x_right"].as<uint16_t>();
    }
    if (doc["joy_y_up"].is<uint16_t>()) {
      _config.joyYUp = doc["joy_y_up"].as<uint16_t>();
    }
    if (doc["joy_y_down"].is<uint16_t>()) {
      _config.joyYDown = doc["joy_y_down"].as<uint16_t>();
    }
    if (doc["led_count"].is<int>()) {
      int lc = doc["led_count"].as<int>();
      if (lc >= 1 && lc <= 120)
        _config.ledCount = (uint8_t)lc;
    }
    if (doc["led_brightness"].is<int>()) {
      int lb = doc["led_brightness"].as<int>();
      if (lb >= 0 && lb <= 100)
        _config.ledBrightness = (uint8_t)lb;
    }
    if (doc["led_mode_anims"].is<JsonArray>()) {
      JsonArray arr = doc["led_mode_anims"].as<JsonArray>();
      uint8_t idx = 0;
      for (JsonVariant v : arr) {
        if (idx >= 7)
          break;
        if (v.is<int>()) {
          _config.ledModeAnims[idx] = (uint8_t)(v.as<int>() & 0x7F);
        }
        idx++;
      }
    }
    if (doc["c6_led_brightness"].is<int>()) {
      int cb = doc["c6_led_brightness"].as<int>();
      if (cb >= 0 && cb <= 100)
        _config.c6LedBrightness = (uint8_t)cb;
    }
    if (doc["c6_mode_colors"].is<JsonArray>()) {
      JsonArray arr = doc["c6_mode_colors"].as<JsonArray>();
      uint8_t idx = 0;
      for (JsonVariant v : arr) {
        if (idx >= 7)
          break;
        if (v.is<const char *>()) {
          _config.c6ModeColors[idx] =
              normalizeHexColor(v.as<String>(), DEFAULT_C6_MODE_COLORS[idx]);
        }
        idx++;
      }
    }
    if (doc["wind_dir_offset_deg"].is<float>() ||
        doc["wind_dir_offset_deg"].is<int>()) {
      float wOff = doc["wind_dir_offset_deg"].as<float>();
      while (wOff > 180.0f)
        wOff -= 360.0f;
      while (wOff <= -180.0f)
        wOff += 360.0f;
      _config.windDirOffsetDeg = wOff;
    }
    if (doc["wind_speed_factor"].is<float>() ||
        doc["wind_speed_factor"].is<int>()) {
      float wFac = doc["wind_speed_factor"].as<float>();
      if (wFac >= 0.10f && wFac <= 5.00f) {
        _config.windSpeedFactor = wFac;
      }
    }

    Serial.printf(
        "[CONFIG] Carregado de /config.json (MicroSD) -> ID: %u | SSID AP: %s "
        "| Brilho: %u%% | Bateria: %uS (%u mAh) | Âncora: Tambor=%.1fmm (%u "
        "p/rev) | Cremalheira: Encosto=%u° Livre=%u° Inv=%d | Joystick=%s | "
        "LEDs=%u (%u%%)\n",
        _config.roverId, _config.apSsid.c_str(), _config.screenBrightness,
        _config.batteryCells, _config.batteryCapacityMah,
        _config.anchorDrumDiamMm, _config.anchorPulsesPerRev,
        _config.rackAngleEngaged, _config.rackAngleReleased,
        _config.rackInverted ? 1 : 0,
        _config.joystickEnabled ? "ATIVO" : "DESATIVADO", _config.ledCount,
        _config.ledBrightness);
    return true;
  }

  bool saveConfigToSD() {
    if (!_sdCard || !_sdCard->isReady())
      return false;

    JsonDocument doc;
    doc["rover_id"] = _config.roverId;
    doc["ap_ssid"] = _config.apSsid;
    doc["ap_password"] = _config.apPassword;
    doc["screen_brightness"] = _config.screenBrightness;
    doc["battery_cells"] = _config.batteryCells;
    doc["battery_capacity_mah"] = _config.batteryCapacityMah;
    doc["anchor_drum_diam_mm"] = _config.anchorDrumDiamMm;
    doc["anchor_pulses_per_rev"] = _config.anchorPulsesPerRev;
    doc["rack_angle_engaged"] = _config.rackAngleEngaged;
    doc["rack_angle_released"] = _config.rackAngleReleased;
    doc["rack_inverted"] = _config.rackInverted;
    doc["motor_inverted"] = _config.motorInverted;
    doc["joystick_enabled"] = _config.joystickEnabled;
    doc["joystick_invert_x"] = _config.joystickInvertX;
    doc["joystick_invert_y"] = _config.joystickInvertY;
    doc["joy_calibrated"] = _config.joystickCalibrated;
    doc["joy_center_x"] = _config.joyCenterX;
    doc["joy_center_y"] = _config.joyCenterY;
    doc["joy_x_left"] = _config.joyXLeft;
    doc["joy_x_right"] = _config.joyXRight;
    doc["joy_y_up"] = _config.joyYUp;
    doc["joy_y_down"] = _config.joyYDown;
    doc["joystick_user_set"] = true;
    doc["led_count"] = _config.ledCount;
    doc["led_brightness"] = _config.ledBrightness;
    JsonArray ledAnims = doc["led_mode_anims"].to<JsonArray>();
    for (uint8_t i = 0; i < 7; i++) {
      ledAnims.add(_config.ledModeAnims[i] & 0x7F);
    }
    doc["c6_led_brightness"] = _config.c6LedBrightness;
    JsonArray c6Colors = doc["c6_mode_colors"].to<JsonArray>();
    for (uint8_t i = 0; i < 7; i++) {
      c6Colors.add(_config.c6ModeColors[i]);
    }
    doc["wind_dir_offset_deg"] = _config.windDirOffsetDeg;
    doc["wind_speed_factor"] = _config.windSpeedFactor;

    String jsonStr;
    serializeJsonPretty(doc, jsonStr);
    jsonStr += "\n";

    bool ok = _sdCard->writeFile("/config.json", jsonStr.c_str());
    if (ok) {
      Serial.println(
          "[CONFIG] Ficheiro /config.json gravado com sucesso no MicroSD!");
    } else {
      Serial.println("[CONFIG] Erro ao gravar /config.json no MicroSD");
    }
    return ok;
  }

private:
  SDCardManager *_sdCard;
  RoverConfig _config;
};
