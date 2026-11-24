#pragma once

#include "config_common.h"
#include "lora_protocol.h"
#include "network_config.h"
#include "sd_card_manager.h"
#include "web_console.h"
#include <Arduino.h>
#include <ArduinoJson.h>
#include <Preferences.h>
#include <vector>

// ==========================================
// ESTADOS DE OPERAÇÃO DA ESTAÇÃO BASE
// ==========================================
enum BaseOperationState : uint8_t {
  BASE_OP_STORAGE = 0,        // Storage - Not in use
  BASE_OP_WAITING_ROVERS = 1, // Waiting Rover List - Connected and waiting
  BASE_OP_IDLE = 2,           // Idle - Rover list ready
  BASE_OP_GO = 3              // Go - In mission
};

inline const char *get_base_op_state_str(BaseOperationState state) {
  switch (state) {
  case BASE_OP_STORAGE:
    return "STORAGE";
  case BASE_OP_WAITING_ROVERS:
    return "WAITING ROVERS";
  case BASE_OP_IDLE:
    return "IDLE";
  case BASE_OP_GO:
    return "GO";
  default:
    return "STORAGE";
  }
}

inline const char *get_base_op_state_badge(BaseOperationState state) {
  switch (state) {
  case BASE_OP_STORAGE:
    return "STOR";
  case BASE_OP_WAITING_ROVERS:
    return "WAIT";
  case BASE_OP_IDLE:
    return "IDLE";
  case BASE_OP_GO:
    return "GO";
  default:
    return "STOR";
  }
}

inline const char *get_base_op_state_desc(BaseOperationState state) {
  switch (state) {
  case BASE_OP_STORAGE:
    return "Not in use";
  case BASE_OP_WAITING_ROVERS:
    return "Connected and waiting";
  case BASE_OP_IDLE:
    return "Rover list ready";
  case BASE_OP_GO:
    return "In mission";
  default:
    return "Not in use";
  }
}

inline bool parse_base_op_state(const char *str, BaseOperationState &outState) {
  if (!str)
    return false;
  while (*str == ' ' || *str == '\t' || *str == '\r' || *str == '\n')
    str++;
  if (*str == '\0')
    return false;

  // GO / IN MISSION
  if (strcasecmp(str, "GO") == 0 || strcasecmp(str, "MISSION") == 0 ||
      strcasecmp(str, "IN_MISSION") == 0 ||
      strcasecmp(str, "IN MISSION") == 0 ||
      strcasecmp(str, "IN-MISSION") == 0 || strcasecmp(str, "RUN") == 0 ||
      strcasecmp(str, "RUNNING") == 0 || strcasecmp(str, "RACE") == 0 ||
      strcasecmp(str, "RACING") == 0 || strcasecmp(str, "ACTIVE") == 0 ||
      strcasecmp(str, "REGATA") == 0 || strcmp(str, "3") == 0) {
    outState = BASE_OP_GO;
    return true;
  }

  // IDLE / ROVER LIST READY
  if (strcasecmp(str, "IDLE") == 0 || strcasecmp(str, "READY") == 0 ||
      strcasecmp(str, "ROVER_LIST_READY") == 0 ||
      strcasecmp(str, "ROVER LIST READY") == 0 ||
      strcasecmp(str, "ROVER-LIST-READY") == 0 ||
      strcasecmp(str, "LIST_READY") == 0 ||
      strcasecmp(str, "LIST READY") == 0 ||
      strcasecmp(str, "LIST-READY") == 0 || strcmp(str, "2") == 0) {
    outState = BASE_OP_IDLE;
    return true;
  }

  // WAITING ROVERS / CONNECTED AND WAITING
  if (strcasecmp(str, "WAITING") == 0 ||
      strcasecmp(str, "WAITING_ROVERS") == 0 ||
      strcasecmp(str, "WAITING ROVERS") == 0 ||
      strcasecmp(str, "WAITING-ROVERS") == 0 || strcasecmp(str, "WAIT") == 0 ||
      strcasecmp(str, "WAITING_ROVER_LIST") == 0 ||
      strcasecmp(str, "WAITING ROVER LIST") == 0 ||
      strcasecmp(str, "WAITING-ROVER-LIST") == 0 ||
      strcasecmp(str, "CONNECTED_AND_WAITING") == 0 ||
      strcasecmp(str, "CONNECTED AND WAITING") == 0 ||
      strcasecmp(str, "CONNECTED-AND-WAITING") == 0 ||
      strcasecmp(str, "WAITING_LIST") == 0 ||
      strcasecmp(str, "WAITING LIST") == 0 || strcmp(str, "1") == 0) {
    outState = BASE_OP_WAITING_ROVERS;
    return true;
  }

  // STORAGE / NOT IN USE
  if (strcasecmp(str, "STORAGE") == 0 || strcasecmp(str, "NOT_IN_USE") == 0 ||
      strcasecmp(str, "NOT IN USE") == 0 ||
      strcasecmp(str, "NOT-IN-USE") == 0 || strcasecmp(str, "STANDBY") == 0 ||
      strcasecmp(str, "STOP") == 0 || strcasecmp(str, "PAUSE") == 0 ||
      strcasecmp(str, "PAUSED") == 0 || strcmp(str, "0") == 0) {
    outState = BASE_OP_STORAGE;
    return true;
  }

  return false;
}

inline BaseOperationState parse_base_op_state(const char *str) {
  BaseOperationState s = BASE_OP_STORAGE;
  parse_base_op_state(str, s);
  return s;
}

// ==========================================
// ESTRUTURA DE BÓIA DE PERCURSO DO CIRCUITO (COM OU SEM ROVER)
// ==========================================
#define MAX_CIRCUIT_BUOYS 16

struct CircuitBuoy {
  uint8_t id;
  char name[32];
  char mac[18];
  char role[24];     // "start", "mark", "finish", "gate"
  char rounding[16]; // "port", "starboard", "gate", "none"
  uint8_t buoy_light_role;
  double lat;
  double lng;
  bool has_rover;
};

// ==========================================
// ESTRUTURA DO ROVER NA FROTA DE REGATA / MISSÃO
// ==========================================
struct FleetRover {
  uint8_t id;
  char code[16];
  char name[32];
  char mac[18];
  char role[24];     // "start", "mark", "finish", "gate"
  char rounding[16]; // "port", "starboard", "gate", "none"
  uint8_t buoy_light_role;
  uint8_t led_mode_anims[7]; // Bitmask de animação náutica por modo (0=IDLE..6=FAILSAFE)
  double target_lat;
  double target_lng;

  // Telemetria em tempo real
  double lat;
  double lng;
  float speed_knots;
  float heading_deg;
  bool compass_active;
  bool home_set;
  float roll_deg;
  float pitch_deg;
  uint8_t compass_cal_sys;
  uint8_t compass_cal_mag;
  uint8_t compass_cal_imu;
  bool wind_active;
  bool wind_true;
  float wind_speed_knots;
  float wind_gust_knots;
  float wind_dir_deg;
  uint8_t wind_mag_status;
  uint8_t battery_pct;
  float battery_voltage;
  uint8_t motor_status;
  uint8_t anchor_status;
  float anchor_depth_m; // Profundidade real atingida (medida por encoder)
  int16_t rssi;
  uint32_t last_seen_ms;
  bool is_online;
  bool auto_registered;
};

// Pending command queued for LoRa transmission
struct QueuedCommand {
  uint8_t target_rover_id;
  uint16_t command_id;
  uint8_t action;
  uint16_t depth_cm;
  uint16_t duration_s;
  int32_t target_lat;
  int32_t target_lng;
};

class FleetManager {
public:
  FleetManager()
      : _sd(nullptr), _opState(BASE_OP_STORAGE), _circuitId(0),
        selectedRoverIndex(-1), _roversFromPortal(false),
        _c6LedBrightness(80) {
    memset(_stationName, 0, sizeof(_stationName));
    memset(_raceId, 0, sizeof(_raceId));
    memset(_missionName, 0, sizeof(_missionName));
    strncpy(_stationName, BASE_STATION_ID, sizeof(_stationName) - 1);
    strncpy(_raceId, "REGATA-DEFAULT", sizeof(_raceId) - 1);
    strncpy(_missionName, "Percurso de Regata", sizeof(_missionName) - 1);
    resetC6ModeColorsDefault();
    resetRoverLedModeAnimsDefault();
    rovers.reserve(MAX_FLEET_ROVERS);
    circuitBuoys.reserve(MAX_CIRCUIT_BUOYS);
    _removedRoverIds.reserve(MAX_FLEET_ROVERS);
    commandQueue.reserve(8);
    rovers.clear();
    circuitBuoys.clear();
    _portalApiKey = sanitizeApiKey(WINDDRAGONS_DEFAULT_API_KEY);
  }

  // Verifica se um endereço MAC corresponde a um Rover físico atribuído
  // (contém ':' e não é vazio, 'null', 'BOY-XX' ou '00:00:00:00:00:00')
  static bool isAssignedRoverMac(const char *mac) {
    if (!mac || strlen(mac) < 8)
      return false;
    if (strchr(mac, ':') == nullptr)
      return false;
    if (strcasecmp(mac, "00:00:00:00:00:00") == 0 ||
        strcasecmp(mac, "null") == 0 || strcasecmp(mac, "none") == 0)
      return false;
    return true;
  }

  // --- Configuração do LED RGB do Coprocessador C6 (GPIO 8) ---
  // Índices de Modo da Estação Base:
  //   0: BASE_OP_STORAGE        (Storage / Standby)        -> #A855F7 (Roxo)
  //   1: BASE_OP_WAITING_ROVERS (Waiting Rover List)       -> #F59E0B (Âmbar)
  //   2: BASE_OP_IDLE           (Idle / Rover List Ready)  -> #06B6D4 (Ciano)
  //   3: BASE_OP_GO             (Go / In Mission)          -> #10B981 (Verde)
  //   4: RF_ERROR               (Falha LoRa SX1278 2 Hz)   -> #EF4444
  //   (Vermelho)
  static constexpr uint8_t C6_LED_MODE_COUNT = 5;

  static const char *getDefaultC6ModeColor(uint8_t idx) {
    switch (idx) {
    case 0:
      return "#A855F7"; // Storage (Roxo)
    case 1:
      return "#F59E0B"; // Waiting Rovers (Âmbar)
    case 2:
      return "#06B6D4"; // Idle (Ciano)
    case 3:
      return "#10B981"; // Go / In Mission (Verde)
    case 4:
      return "#EF4444"; // Erro RF / LoRa Offline (Vermelho)
    default:
      return "#A855F7";
    }
  }

  void resetC6ModeColorsDefault() {
    for (uint8_t i = 0; i < C6_LED_MODE_COUNT; i++) {
      _c6ModeColors[i] = getDefaultC6ModeColor(i);
    }
  }

  static String normalizeHexColor(const String &raw, const char *fallback) {
    String s = raw;
    s.trim();
    if (s.startsWith("#"))
      s = s.substring(1);
    if (s.length() != 6)
      return String(fallback);
    for (size_t i = 0; i < 6; i++) {
      char c = s[i];
      bool ok = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') ||
                (c >= 'A' && c <= 'F');
      if (!ok)
        return String(fallback);
    }
    s.toUpperCase();
    return "#" + s;
  }

  uint8_t getC6LedBrightness() const { return _c6LedBrightness; }
  void setC6LedBrightness(uint8_t val) {
    _c6LedBrightness = (val > 100) ? 100 : val;
  }

  String getC6ModeColor(uint8_t idx) const {
    if (idx >= C6_LED_MODE_COUNT)
      return String("#A855F7");
    return _c6ModeColors[idx];
  }

  void setC6ModeColor(uint8_t idx, const String &hex) {
    if (idx >= C6_LED_MODE_COUNT)
      return;
    _c6ModeColors[idx] = normalizeHexColor(hex, getDefaultC6ModeColor(idx));
  }

  void getScaledModeColorRgb(uint8_t idx, uint8_t &rOut, uint8_t &gOut,
                             uint8_t &bOut) const {
    String hex = getC6ModeColor(idx);
    if (hex.startsWith("#"))
      hex = hex.substring(1);
    uint32_t val = (uint32_t)strtoul(hex.c_str(), nullptr, 16);
    uint8_t r = (val >> 16) & 0xFF;
    uint8_t g = (val >> 8) & 0xFF;
    uint8_t b = val & 0xFF;
    rOut = (uint8_t)(((uint16_t)r * _c6LedBrightness) / 100);
    gOut = (uint8_t)(((uint16_t)g * _c6LedBrightness) / 100);
    bOut = (uint8_t)(((uint16_t)b * _c6LedBrightness) / 100);
  }

  // Constrói comando UART compacto:
  // CMD:C6LED:CFG:<brt>:<c0>:<c1>:<c2>:<c3>:<c4>
  String buildC6LedCfgCommand() const {
    String cmd = "CMD:C6LED:CFG:" + String(_c6LedBrightness);
    for (uint8_t i = 0; i < C6_LED_MODE_COUNT; i++) {
      String h = _c6ModeColors[i];
      if (h.startsWith("#"))
        h = h.substring(1);
      cmd += ":" + h;
    }
    return cmd;
  }

  // --- Configuração de Animação e Sinalização Náutica dos Rovers por Modo (0..6) ---
  void resetRoverLedModeAnimsDefault(uint8_t roverId = 0xFF) {
    if (roverId == 0xFF || roverId == 0) {
      for (uint8_t i = 0; i < 7; i++) {
        _roverLedModeAnims[i] = DEFAULT_ROVER_LED_MODE_ANIMS[i];
      }
    }
    for (auto &r : rovers) {
      if (roverId == 0xFF || r.id == roverId) {
        for (uint8_t i = 0; i < 7; i++) {
          r.led_mode_anims[i] = DEFAULT_ROVER_LED_MODE_ANIMS[i];
        }
      }
    }
  }

  uint8_t getRoverLedModeAnim(uint8_t modeIdx, uint8_t roverId = 0) const {
    if (modeIdx >= 7)
      return DEFAULT_ROVER_LED_MODE_ANIMS[0];
    if (roverId > 0 && roverId != 0xFF) {
      for (const auto &r : rovers) {
        if (r.id == roverId) {
          return r.led_mode_anims[modeIdx] & 0x7F;
        }
      }
    }
    return _roverLedModeAnims[modeIdx] & 0x7F;
  }

  void setRoverLedModeAnims(const uint8_t masks[7], uint8_t roverId = 0xFF,
                            bool save = true) {
    if (roverId == 0xFF || roverId == 0) {
      for (uint8_t i = 0; i < 7; i++) {
        _roverLedModeAnims[i] = masks[i] & 0x7F;
      }
    }
    for (auto &r : rovers) {
      if (roverId == 0xFF || r.id == roverId) {
        for (uint8_t i = 0; i < 7; i++) {
          r.led_mode_anims[i] = masks[i] & 0x7F;
        }
      }
    }
    if (save) {
      saveMissionConfig();
    }
  }

  void queueRoverLedModeAnims(uint8_t targetRoverId, const uint8_t masks[7]) {
    int32_t lat7 = 0, lng7 = 0;
    pack_led_mode_anims(masks, lat7, lng7);
    uint16_t cmdId = (uint16_t)((millis() & 0x7FFF) + 500);
    queueCommand(targetRoverId, cmdId, ACTION_SET_LED_ANIMS, 0, 0, lat7, lng7);
  }

  void begin(SDCardManager *sd = nullptr) {
    _sd = sd;
    loadMissionConfig();
  }

  void setSDCardManager(SDCardManager *sd) {
    _sd = sd;
    if (_sd && _sd->isReady()) {
      loadMissionConfig();
    }
  }

  void initDefaultSlots() {
    rovers.clear();
    _roversFromPortal = false;
    for (uint8_t i = 1; i <= MAX_FLEET_ROVERS; ++i) {
      FleetRover r;
      memset(&r, 0, sizeof(r));
      r.id = i;
      snprintf(r.code, sizeof(r.code), "ROVER-%02d", i);
      snprintf(r.name, sizeof(r.name), "Rover %02d", i);
      snprintf(r.mac, sizeof(r.mac), "00:00:00:00:00:%02X", i);
      r.battery_voltage = 12.0f;
      r.is_online = false;
      for (uint8_t m = 0; m < 7; m++) {
        r.led_mode_anims[m] = _roverLedModeAnims[m];
      }

      // Sugestão de papéis iniciais para teste
      if (i == 1)
        strncpy(r.role, "largada CR", sizeof(r.role) - 1);
      else if (i == 2)
        strncpy(r.role, "largada", sizeof(r.role) - 1);
      else if (i == 3)
        strncpy(r.role, "boia 1", sizeof(r.role) - 1);
      else if (i == 4)
        strncpy(r.role, "boia 2", sizeof(r.role) - 1);
      else if (i == 5)
        strncpy(r.role, "chegada CR", sizeof(r.role) - 1);
      else if (i == 6)
        strncpy(r.role, "chegada", sizeof(r.role) - 1);
      else
        snprintf(r.role, sizeof(r.role), "boia %d", i - 2);

      rovers.push_back(r);
    }
  }

  void clearRovers() {
    rovers.clear();
    circuitBuoys.clear();
    _removedRoverIds.clear();
    selectedRoverIndex = -1;
    _roversFromPortal = false;
    saveMissionConfig();
  }

  bool isRoverRemovedLocally(uint8_t id) const {
    for (uint8_t remId : _removedRoverIds) {
      if (remId == id)
        return true;
    }
    return false;
  }

  bool removeRoverById(uint8_t id, bool save = true) {
    for (size_t i = 0; i < rovers.size(); ++i) {
      if (rovers[i].id == id) {
        if (!isRoverRemovedLocally(id)) {
          _removedRoverIds.push_back(id);
        }
        rovers.erase(rovers.begin() + i);
        if (rovers.empty()) {
          selectedRoverIndex = -1;
        } else if (selectedRoverIndex >= (int16_t)rovers.size()) {
          selectedRoverIndex = (int16_t)rovers.size() - 1;
        } else if (selectedRoverIndex > (int16_t)i) {
          selectedRoverIndex--;
        }
        if (save) {
          saveMissionConfig();
        }
        Serial.printf("[MISSION] Rover #%u removido (%u restantes)\n", id,
                      (unsigned)rovers.size());
        return true;
      }
    }
    return false;
  }

  bool removeSelectedRover(bool save = true) {
    FleetRover *r = getSelectedRover();
    if (!r)
      return false;
    return removeRoverById(r->id, save);
  }

  bool hasReceivedRoversFromPortal() const { return _roversFromPortal; }
  void setRoversFromPortal(bool v) { _roversFromPortal = v; }

  // --- API Key do Portal Cloud ---
  static String sanitizeApiKey(String key) {
    key.replace("\r", "");
    key.replace("\n", "");
    key.trim();
    if (key.length() > 256) {
      key = key.substring(0, 256);
    }
    return key;
  }

  const String &getPortalApiKey() const { return _portalApiKey; }
  bool hasPortalApiKey() const { return _portalApiKey.length() > 0; }

  String getPortalApiKeyMasked() const {
    size_t len = _portalApiKey.length();
    if (len == 0) {
      return "";
    }
    if (len <= 8) {
      return "****";
    }
    return _portalApiKey.substring(0, 4) + "****" +
           _portalApiKey.substring(len - 4);
  }

  void setPortalApiKey(const String &key, bool save = true) {
    _portalApiKey = sanitizeApiKey(key);
    if (_portalApiKey.length() > 0) {
      Serial.printf("[PORTAL] API Key atualizada (%u caracteres, %s)\n",
                    (unsigned)_portalApiKey.length(),
                    getPortalApiKeyMasked().c_str());
    } else {
      Serial.println("[PORTAL] API Key removida.");
    }
    if (save) {
      saveMissionConfig();
    }
  }

  // --- Gestão de Estados de Operação ---
  BaseOperationState getOperationState() const { return _opState; }
  const char *getOperationStateStr() const {
    return get_base_op_state_str(_opState);
  }
  const char *getOperationStateBadge() const {
    return get_base_op_state_badge(_opState);
  }
  const char *getOperationStateDesc() const {
    return get_base_op_state_desc(_opState);
  }

  void setOperationState(BaseOperationState state, bool save = true) {
    if (_opState == state) {
      return; // Estado não mudou. Evitar escrita repetida em Flash/SD e ruído
              // de logs
    }
    _opState = state;
    Serial.printf("[MISSION] Estado da Estacao Base alterado para: %s (%s)\n",
                  get_base_op_state_str(_opState),
                  get_base_op_state_desc(_opState));
    if (save) {
      saveMissionConfig();
    }
  }

  bool setOperationStateFromStr(const char *stateStr, bool save = true) {
    if (!stateStr)
      return false;
    BaseOperationState s;
    if (parse_base_op_state(stateStr, s)) {
      setOperationState(s, save);
      return true;
    } else {
      Serial.printf(
          "[MISSION] Aviso: Estado desconhecido recebido do Portal: '%s'\n",
          stateStr);
      return false;
    }
  }

  const char *getStationName() const { return _stationName; }
  void setStationName(const char *name, bool save = true) {
    if (name && strlen(name) > 0) {
      strncpy(_stationName, name, sizeof(_stationName) - 1);
      _stationName[sizeof(_stationName) - 1] = '\0';
      if (save) {
        saveMissionConfig();
      }
    }
  }

  const char *getRaceId() const { return _raceId; }
  const char *getMissionName() const { return _missionName; }
  int32_t getCircuitId() const { return _circuitId; }
  const char *getCircuitName() const { return _missionName; }

  bool setCircuitInfo(int32_t circuitId, const char *circuitName,
                      bool save = true) {
    bool changed = false;
    if (circuitId > 0 && _circuitId != circuitId) {
      _circuitId = circuitId;
      if (strcmp(_raceId, "REGATA-DEFAULT") == 0 || strlen(_raceId) == 0) {
        snprintf(_raceId, sizeof(_raceId), "CIRCUITO-%d", (int)circuitId);
      }
      changed = true;
    }
    if (circuitName && strlen(circuitName) > 0 &&
        strcmp(_missionName, circuitName) != 0) {
      strncpy(_missionName, circuitName, sizeof(_missionName) - 1);
      _missionName[sizeof(_missionName) - 1] = '\0';
      changed = true;
    }
    if (changed) {
      Serial.printf("[MISSION] Circuito sincronizado do Portal: #%d - %s\n",
                    (int)_circuitId, _missionName);
      if (save) {
        saveMissionConfig();
      }
    }
    return changed;
  }

  void setMissionInfo(const char *raceId, const char *missionName,
                      bool save = true) {
    if (raceId && strlen(raceId) > 0) {
      strncpy(_raceId, raceId, sizeof(_raceId) - 1);
      _raceId[sizeof(_raceId) - 1] = '\0';
    }
    if (missionName && strlen(missionName) > 0) {
      strncpy(_missionName, missionName, sizeof(_missionName) - 1);
      _missionName[sizeof(_missionName) - 1] = '\0';
    }
    if (save) {
      saveMissionConfig();
    }
  }

  // --- Telemetria e Status ---
  void updateTelemetry(const PacketTelemetry &pkt, int16_t rssi) {
    if (pkt.rover_id == 0 || pkt.rover_id == BROADCAST_ROVER_ID)
      return;

    for (size_t i = 0; i < rovers.size(); ++i) {
      auto &r = rovers[i];
      if (r.id == pkt.rover_id) {
        r.lat = pkt.lat_deg7 / 10000000.0;
        r.lng = pkt.lng_deg7 / 10000000.0;
        r.speed_knots = (pkt.speed_cm_s / 51.4444f);
        r.heading_deg = pkt.heading_deg10 / 10.0f;
        r.compass_active = unpack_compass_active(pkt.compass_flags);
        r.home_set = unpack_home_set(pkt.compass_flags);
        r.roll_deg = pkt.roll_deg10 / 10.0f;
        r.pitch_deg = pkt.pitch_deg10 / 10.0f;
        r.compass_cal_sys = unpack_compass_cal_sys(pkt.compass_flags);
        r.compass_cal_mag = unpack_compass_cal_mag(pkt.compass_flags);
        r.compass_cal_imu = unpack_compass_cal_imu(pkt.compass_flags);
        r.wind_active = unpack_wind_active(pkt.wind_flags);
        r.wind_true = unpack_wind_true(pkt.wind_flags);
        r.wind_speed_knots = pkt.wind_speed_kn10 / 10.0f;
        r.wind_gust_knots = pkt.wind_gust_kn10 / 10.0f;
        r.wind_dir_deg = pkt.wind_dir_deg10 / 10.0f;
        r.wind_mag_status = unpack_wind_mag_status(pkt.wind_flags);
        r.battery_pct = pkt.battery_pct;
        r.battery_voltage = pkt.battery_mv / 1000.0f;
        r.motor_status = pkt.motor_status;
        r.anchor_status = pkt.anchor_status;
        r.anchor_depth_m = pkt.anchor_depth_cm / 100.0f;
        r.rssi = rssi;
        r.last_seen_ms = millis();
        r.is_online = true;
        if (!hasSelectedRover()) {
          selectedRoverIndex = (int16_t)i;
        }
        return;
      }
    }

    // Auto-registo dinâmico caso o Rover ainda não esteja na lista da Base
    if (rovers.size() < MAX_FLEET_ROVERS) {
      FleetRover r;
      memset(&r, 0, sizeof(r));
      r.id = pkt.rover_id;
      snprintf(r.code, sizeof(r.code), "ROVER-%02d", r.id);
      snprintf(r.name, sizeof(r.name), "Rover %02d", r.id);
      snprintf(r.mac, sizeof(r.mac), "00:00:00:00:00:%02X", r.id);
      strncpy(r.role, "boia 1", sizeof(r.role) - 1);
      r.lat = pkt.lat_deg7 / 10000000.0;
      r.lng = pkt.lng_deg7 / 10000000.0;
      r.speed_knots = (pkt.speed_cm_s / 51.4444f);
      r.heading_deg = pkt.heading_deg10 / 10.0f;
      r.compass_active = unpack_compass_active(pkt.compass_flags);
      r.home_set = unpack_home_set(pkt.compass_flags);
      r.roll_deg = pkt.roll_deg10 / 10.0f;
      r.pitch_deg = pkt.pitch_deg10 / 10.0f;
      r.compass_cal_sys = unpack_compass_cal_sys(pkt.compass_flags);
      r.compass_cal_mag = unpack_compass_cal_mag(pkt.compass_flags);
      r.compass_cal_imu = unpack_compass_cal_imu(pkt.compass_flags);
      r.wind_active = unpack_wind_active(pkt.wind_flags);
      r.wind_true = unpack_wind_true(pkt.wind_flags);
      r.wind_speed_knots = pkt.wind_speed_kn10 / 10.0f;
      r.wind_gust_knots = pkt.wind_gust_kn10 / 10.0f;
      r.wind_dir_deg = pkt.wind_dir_deg10 / 10.0f;
      r.wind_mag_status = unpack_wind_mag_status(pkt.wind_flags);
      r.battery_pct = pkt.battery_pct;
      r.battery_voltage = pkt.battery_mv / 1000.0f;
      r.motor_status = pkt.motor_status;
      r.anchor_status = pkt.anchor_status;
      r.anchor_depth_m = pkt.anchor_depth_cm / 100.0f;
      r.rssi = rssi;
      r.last_seen_ms = millis();
      r.is_online = true;
      r.auto_registered = true;
      rovers.push_back(r);
      if (!hasSelectedRover()) {
        selectedRoverIndex = (int16_t)(rovers.size() - 1);
      }
      Serial.printf("[MISSION] Auto-registado ROVER-%02d via telemetria LoRa "
                    "(RSSI: %d dBm)\n",
                    r.id, rssi);
    }
  }

  void checkOnlineStatus() {
    uint32_t now = millis();
    for (auto &r : rovers) {
      if (r.is_online && (now - r.last_seen_ms > ROVER_OFFLINE_TIMEOUT_MS)) {
        r.is_online = false;
      }
    }
  }

  const std::vector<FleetRover> &getRovers() const { return rovers; }

  std::vector<FleetRover> &getRoversMutable() { return rovers; }

  const std::vector<CircuitBuoy> &getCircuitBuoys() const {
    return circuitBuoys;
  }

  bool hasSelectedRover() const {
    return (selectedRoverIndex >= 0 &&
            selectedRoverIndex < (int16_t)rovers.size());
  }

  FleetRover *getSelectedRover() {
    if (!hasSelectedRover())
      return nullptr;
    return &rovers[selectedRoverIndex];
  }

  FleetRover *getRoverById(uint8_t id) {
    for (auto &r : rovers) {
      if (r.id == id)
        return &r;
    }
    return nullptr;
  }

  bool selectRoverById(uint8_t id) {
    if (id == 0) {
      selectedRoverIndex = -1;
      return true;
    }
    for (size_t i = 0; i < rovers.size(); ++i) {
      if (rovers[i].id == id) {
        selectedRoverIndex = (int16_t)i;
        return true;
      }
    }
    return false;
  }

  void clearSelectedRover() { selectedRoverIndex = -1; }

  void selectNextRover() {
    if (!rovers.empty()) {
      if (selectedRoverIndex < 0)
        selectedRoverIndex = 0;
      else
        selectedRoverIndex = (selectedRoverIndex + 1) % rovers.size();
    }
  }

  uint8_t getSelectedRoverId() const {
    if (hasSelectedRover()) {
      return rovers[selectedRoverIndex].id;
    }
    return rovers.empty() ? 0 : rovers[0].id;
  }

  // --- Fila de Comandos LoRa ---
  void queueCommand(uint8_t roverId, uint16_t cmdId, uint8_t action,
                    uint16_t depthCm = 0, uint16_t durationS = 0,
                    int32_t lat = 0, int32_t lng = 0) {
    QueuedCommand cmd;
    cmd.target_rover_id = roverId;
    cmd.command_id = cmdId;
    cmd.action = action;
    cmd.depth_cm = depthCm;
    cmd.duration_s = durationS;
    cmd.target_lat = lat;
    cmd.target_lng = lng;
    commandQueue.push_back(cmd);
  }

  bool hasPendingCommand() const { return !commandQueue.empty(); }

  QueuedCommand popPendingCommand() {
    if (commandQueue.empty()) {
      return {0, 0, 0, 0, 0, 0, 0};
    }
    QueuedCommand cmd = commandQueue.front();
    commandQueue.erase(commandQueue.begin());
    return cmd;
  }

  uint8_t resolveRoverCodeToId(const char *code) const {
    if (!code || strlen(code) == 0)
      return 1;

    // 1. Procurar por code exato (ex: "ROVER-01")
    for (const auto &r : rovers) {
      if (strcasecmp(r.code, code) == 0) {
        return r.id;
      }
    }
    // 2. Procurar por nome (ex: "WD-Largada-CR")
    for (const auto &r : rovers) {
      if (strcasecmp(r.name, code) == 0) {
        return r.id;
      }
    }
    // 3. Procurar por MAC Address
    for (const auto &r : rovers) {
      if (strcasecmp(r.mac, code) == 0) {
        return r.id;
      }
    }
    // 4. Procurar por Role (ex: "largada CR")
    for (const auto &r : rovers) {
      if (strcasecmp(r.role, code) == 0) {
        return r.id;
      }
    }
    // 5. Tentar parsing numérico ROVER-XX ou ID direto
    int id = 0;
    if (sscanf(code, "ROVER-%d", &id) == 1 && id > 0) {
      return static_cast<uint8_t>(id);
    }
    if (sscanf(code, "%d", &id) == 1 && id > 0) {
      return static_cast<uint8_t>(id);
    }
    return 1;
  }

  bool isRoverListDifferent(const std::vector<FleetRover> &newList) const {
    if (newList.size() != rovers.size())
      return true;
    for (size_t i = 0; i < newList.size(); ++i) {
      if (newList[i].id != rovers[i].id)
        return true;
      if (strcmp(newList[i].name, rovers[i].name) != 0)
        return true;
      if (strcmp(newList[i].mac, rovers[i].mac) != 0)
        return true;
      if (strcmp(newList[i].role, rovers[i].role) != 0)
        return true;
      if (strcmp(newList[i].rounding, rovers[i].rounding) != 0)
        return true;
      if (fabs(newList[i].target_lat - rovers[i].target_lat) > 0.000001)
        return true;
      if (fabs(newList[i].target_lng - rovers[i].target_lng) > 0.000001)
        return true;
    }
    return false;
  }

  bool isPortalRoverListDifferent(
      const std::vector<FleetRover> &newList) const {
    size_t portalIdx = 0;
    for (size_t i = 0; i < rovers.size(); ++i) {
      if (rovers[i].auto_registered)
        continue;
      if (portalIdx >= newList.size())
        return true;
      const auto &cur = rovers[i];
      const auto &nxt = newList[portalIdx];
      if (nxt.id != cur.id)
        return true;
      if (strcmp(nxt.name, cur.name) != 0)
        return true;
      if (strcmp(nxt.mac, cur.mac) != 0)
        return true;
      if (strcmp(nxt.role, cur.role) != 0)
        return true;
      if (strcmp(nxt.rounding, cur.rounding) != 0)
        return true;
      if (fabs(nxt.target_lat - cur.target_lat) > 0.000001)
        return true;
      if (fabs(nxt.target_lng - cur.target_lng) > 0.000001)
        return true;
      portalIdx++;
    }
    return portalIdx != newList.size();
  }

  bool isCircuitBuoysDifferent(const std::vector<CircuitBuoy> &newBuoys) const {
    if (newBuoys.size() != circuitBuoys.size())
      return true;
    for (size_t i = 0; i < newBuoys.size(); ++i) {
      if (newBuoys[i].id != circuitBuoys[i].id)
        return true;
      if (strcmp(newBuoys[i].name, circuitBuoys[i].name) != 0)
        return true;
      if (strcmp(newBuoys[i].role, circuitBuoys[i].role) != 0)
        return true;
      if (strcmp(newBuoys[i].rounding, circuitBuoys[i].rounding) != 0)
        return true;
      if (fabs(newBuoys[i].lat - circuitBuoys[i].lat) > 0.000001)
        return true;
      if (fabs(newBuoys[i].lng - circuitBuoys[i].lng) > 0.000001)
        return true;
    }
    return false;
  }

  // --- Atualização a partir do Portal Cloud ---
  void updateFromPortalMission(JsonObject mObj,
                               const char *opStateStr = nullptr) {
    bool metaChanged = false;
    if (mObj["circuit_id"].is<int>()) {
      int cId = mObj["circuit_id"].as<int>();
      if (cId > 0 && _circuitId != cId) {
        _circuitId = cId;
        if (strcmp(_raceId, "REGATA-DEFAULT") == 0 || strlen(_raceId) == 0) {
          snprintf(_raceId, sizeof(_raceId), "CIRCUITO-%d", cId);
        }
        metaChanged = true;
      }
    }
    if (mObj["race_id"].is<const char *>()) {
      const char *rId = mObj["race_id"].as<const char *>();
      if (strlen(rId) > 0 && strcmp(_raceId, rId) != 0) {
        strncpy(_raceId, rId, sizeof(_raceId) - 1);
        _raceId[sizeof(_raceId) - 1] = '\0';
        metaChanged = true;
      }
    }
    const char *mName = nullptr;
    if (mObj["circuit_name"].is<const char *>()) {
      mName = mObj["circuit_name"].as<const char *>();
    } else if (mObj["mission_name"].is<const char *>()) {
      mName = mObj["mission_name"].as<const char *>();
    } else if (mObj["name"].is<const char *>()) {
      mName = mObj["name"].as<const char *>();
    }
    if (mName && strlen(mName) > 0 && strcmp(_missionName, mName) != 0) {
      strncpy(_missionName, mName, sizeof(_missionName) - 1);
      _missionName[sizeof(_missionName) - 1] = '\0';
      metaChanged = true;
    }

    // Se opStateStr não veio na raiz, tenta extrair de mObj
    if (!opStateStr) {
      if (mObj["operation_state"].is<const char *>())
        opStateStr = mObj["operation_state"].as<const char *>();
      else if (mObj["state"].is<const char *>())
        opStateStr = mObj["state"].as<const char *>();
      else if (mObj["status"].is<const char *>())
        opStateStr = mObj["status"].as<const char *>();
      else if (mObj["op_state"].is<const char *>())
        opStateStr = mObj["op_state"].as<const char *>();
    }

    bool updateList = mObj["update_rover_list"] | false;
    JsonArray roversArray = mObj["rovers"].as<JsonArray>();

    if (!roversArray.isNull()) {
      String rArrStr;
      serializeJson(roversArray, rArrStr);
      Serial.printf("[MISSION] Portal enviou array 'rovers' com %u elementos:\n",
                    (unsigned)roversArray.size());
      size_t off = 0;
      while (off < rArrStr.length()) {
        size_t n =
            (rArrStr.length() - off > 128) ? 128 : (rArrStr.length() - off);
        Serial.write(reinterpret_cast<const uint8_t *>(rArrStr.c_str() + off),
                     n);
        off += n;
        if (off < rArrStr.length())
          delay(2);
      }
      Serial.print("\n");
      webConsole.logf("[PORTAL] Array 'rovers' recebido: %u item(ns)",
                      (unsigned)roversArray.size());
    }

    if (metaChanged || updateList || _opState == BASE_OP_WAITING_ROVERS) {
      _removedRoverIds.clear();
    }

    bool listChanged = false;
    if ((updateList || !roversArray.isNull()) && roversArray.size() > 0) {
      std::vector<FleetRover> newList;
      newList.reserve(MAX_FLEET_ROVERS);
      std::vector<CircuitBuoy> newBuoys;
      newBuoys.reserve(MAX_CIRCUIT_BUOYS);

      uint8_t itemIdx = 0;
      for (JsonObject rJson : roversArray) {
        itemIdx++;
        uint8_t itemId = rJson["rover_id"] | (rJson["id"] | itemIdx);

        const char *name = rJson["name"] | "";
        const char *mac = rJson["mac_address"] | (rJson["mac"] | "");
        const char *role = rJson["role"] | "mark";
        const char *rounding =
            rJson["rounding"] | (rJson["rounding_side"] | "none");
        double tLat = 0.0, tLng = 0.0;
        if (rJson["coordinates"].is<JsonObject>()) {
          JsonObject coord = rJson["coordinates"].as<JsonObject>();
          tLat = coord["lat"] | 0.0;
          tLng = coord["lng"] | 0.0;
        }
        if (tLat == 0.0 && tLng == 0.0) {
          tLat = rJson["target_lat"] | (rJson["lat"] | 0.0);
          tLng = rJson["target_lng"] | (rJson["lng"] | 0.0);
        }

        bool isRealRover = isAssignedRoverMac(mac);
        uint8_t lightRole = resolve_buoy_light_role(role, rounding);

        // Guardar no percurso completo do circuito (para plotar no mapa)
        if (newBuoys.size() < MAX_CIRCUIT_BUOYS) {
          CircuitBuoy b;
          memset(&b, 0, sizeof(b));
          b.id = itemId;
          if (strlen(name) > 0) {
            strncpy(b.name, name, sizeof(b.name) - 1);
          } else {
            snprintf(b.name, sizeof(b.name), "Boia %u", itemId);
          }
          if (strlen(mac) > 0) {
            strncpy(b.mac, mac, sizeof(b.mac) - 1);
          }
          strncpy(b.role, strlen(role) > 0 ? role : "mark", sizeof(b.role) - 1);
          strncpy(b.rounding, strlen(rounding) > 0 ? rounding : "none",
                  sizeof(b.rounding) - 1);
          b.buoy_light_role = lightRole;
          b.lat = tLat;
          b.lng = tLng;
          b.has_rover = isRealRover;
          newBuoys.push_back(b);
        }

        Serial.printf(
            "[MISSION]   -> Item #%u: id=%u | name='%s' | mac='%s' | role='%s' "
            "| rounding='%s' (LED:%s) | lat=%.6f lng=%.6f [%s]\n",
            itemIdx, itemId, name, mac, role, rounding,
            get_buoy_light_role_str(lightRole), tLat, tLng,
            isRealRover ? "ROVER ATRIBUIDO" : "BOIA PERCURSO");
        webConsole.logf("[PORTAL] #%u: %s (%s/%s) -> %s", itemId, name, role,
                        rounding, isRealRover ? "ROVER" : "BOIA");

        // Na lista de Rovers só entram os que têm um Rover físico atribuído (MAC válido)
        if (!isRealRover) {
          continue;
        }
        if (newList.size() >= MAX_FLEET_ROVERS) {
          continue;
        }
        if (isRoverRemovedLocally(itemId)) {
          continue;
        }

        FleetRover r;
        memset(&r, 0, sizeof(r));
        r.id = itemId;
        snprintf(r.code, sizeof(r.code), "ROVER-%02d", r.id);
        if (strlen(name) > 0) {
          strncpy(r.name, name, sizeof(r.name) - 1);
        } else {
          snprintf(r.name, sizeof(r.name), "Rover %02d", r.id);
        }
        strncpy(r.mac, mac, sizeof(r.mac) - 1);
        strncpy(r.role, strlen(role) > 0 ? role : "mark", sizeof(r.role) - 1);
        strncpy(r.rounding, strlen(rounding) > 0 ? rounding : "none",
                sizeof(r.rounding) - 1);
        r.buoy_light_role = lightRole;
        r.target_lat = tLat;
        r.target_lng = tLng;
        r.battery_voltage = 12.0f;
        r.is_online = false;
        for (uint8_t m = 0; m < 7; m++) {
          r.led_mode_anims[m] = _roverLedModeAnims[m];
        }

        // Manter telemetria anterior se já existia
        FleetRover *prev = getRoverById(r.id);
        if (prev) {
          for (uint8_t m = 0; m < 7; m++) {
            r.led_mode_anims[m] = prev->led_mode_anims[m];
          }
          r.lat = prev->lat;
          r.lng = prev->lng;
          r.speed_knots = prev->speed_knots;
          r.heading_deg = prev->heading_deg;
          r.compass_active = prev->compass_active;
          r.home_set = prev->home_set;
          r.roll_deg = prev->roll_deg;
          r.pitch_deg = prev->pitch_deg;
          r.compass_cal_sys = prev->compass_cal_sys;
          r.compass_cal_mag = prev->compass_cal_mag;
          r.compass_cal_imu = prev->compass_cal_imu;
          r.wind_active = prev->wind_active;
          r.wind_true = prev->wind_true;
          r.wind_speed_knots = prev->wind_speed_knots;
          r.wind_gust_knots = prev->wind_gust_knots;
          r.wind_dir_deg = prev->wind_dir_deg;
          r.wind_mag_status = prev->wind_mag_status;
          r.battery_pct = prev->battery_pct;
          r.battery_voltage = prev->battery_voltage;
          r.motor_status = prev->motor_status;
          r.anchor_status = prev->anchor_status;
          r.anchor_depth_m = prev->anchor_depth_m;
          r.rssi = prev->rssi;
          r.last_seen_ms = prev->last_seen_ms;
          r.is_online = prev->is_online;
        }

        newList.push_back(r);
      }

      if (isCircuitBuoysDifferent(newBuoys)) {
        listChanged = true;
      }
      circuitBuoys.clear();
      for (const auto &b : newBuoys) {
        circuitBuoys.push_back(b);
      }

      _roversFromPortal = true;
      if (isPortalRoverListDifferent(newList)) {
        uint8_t prevSelId = getSelectedRoverId();
        std::vector<FleetRover> preservedAuto;
        preservedAuto.reserve(MAX_FLEET_ROVERS);
        for (const auto &cur : rovers) {
          if (!cur.auto_registered || !cur.is_online)
            continue;
          bool inPortal = false;
          for (const auto &item : newList) {
            if (item.id == cur.id) {
              inPortal = true;
              break;
            }
          }
          if (!inPortal) {
            preservedAuto.push_back(cur);
          }
        }

        // Copiar mantendo a capacidade pré-alocada no arranque para evitar fragmentação da heap
        rovers.clear();
        for (const auto &item : newList) {
          rovers.push_back(item);
          // Enviar comando LoRa ao Rover para atualizar a cor/modo dos LEDs da bóia
          queueCommand(item.id, 900 + item.id, ACTION_SET_BUOY_ROLE,
                       item.buoy_light_role, item.buoy_light_role);
        }
        for (const auto &autoItem : preservedAuto) {
          if (rovers.size() >= MAX_FLEET_ROVERS)
            break;
          rovers.push_back(autoItem);
        }
        if (rovers.empty()) {
          selectedRoverIndex = -1;
        } else if (prevSelId == 0 || !selectRoverById(prevSelId)) {
          selectedRoverIndex = 0;
        }
        listChanged = true;
        Serial.printf(
            "[MISSION] Lista atualizada pelo Portal: %u rover(s) atribuido(s) | %u boia(s) no percurso\n",
            (unsigned)newList.size(), (unsigned)circuitBuoys.size());

        // Transição automática para IDLE se estava à espera de lista
        if (_opState == BASE_OP_WAITING_ROVERS && !rovers.empty()) {
          setOperationState(BASE_OP_IDLE, false);
          Serial.println("[MISSION] Transição automatica: WAITING_ROVERS -> "
                         "IDLE (Lista pronta)");
        }
      }
    }

    // Se o portal instruiu uma mudança de estado explícita
    if (opStateStr && strlen(opStateStr) > 0) {
      setOperationStateFromStr(opStateStr, false);
    }

    // Só salvar em MicroSD / NVS se realmente mudou a lista ou metadados da
    // missão
    if (listChanged || metaChanged) {
      saveMissionConfig();
    }
  }

  // --- Persistência: MicroSD e Memória NVS ---
  bool loadMissionConfig() {
    bool loaded = false;

    // 0. Carregar preferências do LED C6 da NVS como base
    {
      Preferences prefs;
      if (prefs.begin("base_mission", true)) {
        _c6LedBrightness = prefs.getUChar("c6l_brt", 80);
        if (_c6LedBrightness > 100)
          _c6LedBrightness = 100;
        for (uint8_t i = 0; i < C6_LED_MODE_COUNT; i++) {
          char key[12];
          snprintf(key, sizeof(key), "c6l_m%u", i);
          String c = prefs.getString(key, getDefaultC6ModeColor(i));
          _c6ModeColors[i] = normalizeHexColor(c, getDefaultC6ModeColor(i));
        }
        for (uint8_t i = 0; i < 7; i++) {
          char key[12];
          snprintf(key, sizeof(key), "rled_m%u", i);
          _roverLedModeAnims[i] =
              prefs.getUChar(key, DEFAULT_ROVER_LED_MODE_ANIMS[i]) & 0x7F;
        }
        _portalApiKey = sanitizeApiKey(
            prefs.getString("portal_key", WINDDRAGONS_DEFAULT_API_KEY));
        prefs.end();
      }
    }

    // 1. Tentar ler do MicroSD (/config/rovers.json ou /rovers.json)
    if (_sd && _sd->isReady()) {
      const char *path =
          _sd->fileExists("/config/rovers.json")
              ? "/config/rovers.json"
              : (_sd->fileExists("/rovers.json") ? "/rovers.json" : nullptr);

      if (path) {
        String jsonStr = _sd->readFile(path, 8192);
        if (jsonStr.length() > 0) {
          JsonDocument doc;
          DeserializationError err = deserializeJson(doc, jsonStr);
          if (!err) {
            if (doc["operation_state"].is<const char *>()) {
              _opState = parse_base_op_state(
                  doc["operation_state"].as<const char *>());
            }
            if (doc["station_name"].is<const char *>()) {
              const char *sn = doc["station_name"].as<const char *>();
              if (strlen(sn) > 0) {
                strncpy(_stationName, sn, sizeof(_stationName) - 1);
                _stationName[sizeof(_stationName) - 1] = '\0';
              }
            }
            if (doc["circuit_id"].is<int>()) {
              _circuitId = doc["circuit_id"].as<int>();
            }
            if (doc["race_id"].is<const char *>()) {
              strncpy(_raceId, doc["race_id"].as<const char *>(),
                      sizeof(_raceId) - 1);
              _raceId[sizeof(_raceId) - 1] = '\0';
            }
            if (doc["circuit_name"].is<const char *>()) {
              const char *cn = doc["circuit_name"].as<const char *>();
              if (strlen(cn) > 0) {
                strncpy(_missionName, cn, sizeof(_missionName) - 1);
                _missionName[sizeof(_missionName) - 1] = '\0';
              }
            } else if (doc["mission_name"].is<const char *>()) {
              const char *mn = doc["mission_name"].as<const char *>();
              if (strlen(mn) > 0) {
                strncpy(_missionName, mn, sizeof(_missionName) - 1);
                _missionName[sizeof(_missionName) - 1] = '\0';
              }
            }
            if (doc["source"].is<const char *>() &&
                strcmp(doc["source"].as<const char *>(), "portal") == 0) {
              _roversFromPortal = true;
            }
            if (doc["portal_api_key"].is<const char *>()) {
              _portalApiKey =
                  sanitizeApiKey(doc["portal_api_key"].as<const char *>());
            }
            if (!doc["c6_led_brightness"].isNull()) {
              int c6b = doc["c6_led_brightness"].as<int>();
              if (c6b < 0)
                c6b = 0;
              if (c6b > 100)
                c6b = 100;
              _c6LedBrightness = (uint8_t)c6b;
            }
            if (doc["c6_mode_colors"].is<JsonArray>()) {
              JsonArray cArr = doc["c6_mode_colors"].as<JsonArray>();
              uint8_t idx = 0;
              for (JsonVariant v : cArr) {
                if (idx >= C6_LED_MODE_COUNT)
                  break;
                if (v.is<const char *>()) {
                  _c6ModeColors[idx] = normalizeHexColor(
                      String(v.as<const char *>()), getDefaultC6ModeColor(idx));
                }
                idx++;
              }
            }
            if (doc["rover_led_mode_anims"].is<JsonArray>()) {
              JsonArray rlArr = doc["rover_led_mode_anims"].as<JsonArray>();
              uint8_t idx = 0;
              for (JsonVariant v : rlArr) {
                if (idx >= 7)
                  break;
                if (v.is<int>()) {
                  _roverLedModeAnims[idx] = (uint8_t)(v.as<int>() & 0x7F);
                }
                idx++;
              }
            }

            bool hasExplicitBuoys = false;
            circuitBuoys.clear();
            if (doc["circuit_buoys"].is<JsonArray>()) {
              hasExplicitBuoys = true;
              JsonArray bArr = doc["circuit_buoys"].as<JsonArray>();
              for (JsonObject bObj : bArr) {
                if (circuitBuoys.size() >= MAX_CIRCUIT_BUOYS)
                  break;
                CircuitBuoy b;
                memset(&b, 0, sizeof(b));
                b.id = bObj["id"] | (circuitBuoys.size() + 1);
                strncpy(b.name, bObj["name"] | "", sizeof(b.name) - 1);
                strncpy(b.mac, bObj["mac_address"] | (bObj["mac"] | ""),
                        sizeof(b.mac) - 1);
                strncpy(b.role, bObj["role"] | "mark", sizeof(b.role) - 1);
                strncpy(b.rounding,
                        bObj["rounding"] | (bObj["rounding_side"] | "none"),
                        sizeof(b.rounding) - 1);
                b.buoy_light_role = resolve_buoy_light_role(b.role, b.rounding);
                b.lat = bObj["lat"] | (bObj["target_lat"] | 0.0);
                b.lng = bObj["lng"] | (bObj["target_lng"] | 0.0);
                b.has_rover = bObj["has_rover"] | isAssignedRoverMac(b.mac);
                circuitBuoys.push_back(b);
              }
            }

            bool filteredLegacyBuoys = false;
            if (doc["rovers"].is<JsonArray>()) {
              JsonArray arr = doc["rovers"].as<JsonArray>();
              rovers.clear();
              uint8_t idx = 0;
              for (JsonObject rObj : arr) {
                idx++;
                const char *macStr = rObj["mac_address"] | (rObj["mac"] | "");
                bool validMac = isAssignedRoverMac(macStr);
                const char *roleStr = rObj["role"] | "mark";
                const char *rndStr =
                    rObj["rounding"] | (rObj["rounding_side"] | "none");
                uint8_t lightRole = resolve_buoy_light_role(roleStr, rndStr);
                double rLat = rObj["target_lat"] | (rObj["lat"] | 0.0);
                double rLng = rObj["target_lng"] | (rObj["lng"] | 0.0);

                if (!hasExplicitBuoys &&
                    circuitBuoys.size() < MAX_CIRCUIT_BUOYS) {
                  CircuitBuoy b;
                  memset(&b, 0, sizeof(b));
                  b.id = rObj["id"] | idx;
                  strncpy(b.name, rObj["name"] | "", sizeof(b.name) - 1);
                  strncpy(b.mac, macStr, sizeof(b.mac) - 1);
                  strncpy(b.role, roleStr, sizeof(b.role) - 1);
                  strncpy(b.rounding, rndStr, sizeof(b.rounding) - 1);
                  b.buoy_light_role = lightRole;
                  b.lat = rLat;
                  b.lng = rLng;
                  b.has_rover = validMac;
                  circuitBuoys.push_back(b);
                }

                if (!validMac) {
                  filteredLegacyBuoys = true;
                  continue;
                }

                if (rovers.size() >= MAX_FLEET_ROVERS)
                  continue;

                FleetRover r;
                memset(&r, 0, sizeof(r));
                r.id = rObj["id"] | (rovers.size() + 1);
                snprintf(r.code, sizeof(r.code), "ROVER-%02d", r.id);
                strncpy(r.name, rObj["name"] | "", sizeof(r.name) - 1);
                strncpy(r.mac, macStr, sizeof(r.mac) - 1);
                strncpy(r.role, roleStr, sizeof(r.role) - 1);
                strncpy(r.rounding, rndStr, sizeof(r.rounding) - 1);
                r.buoy_light_role = lightRole;
                r.target_lat = rLat;
                r.target_lng = rLng;
                r.battery_voltage = 12.0f;
                r.is_online = false;
                for (uint8_t m = 0; m < 7; m++) {
                  r.led_mode_anims[m] = _roverLedModeAnims[m];
                }
                if (rObj["led_mode_anims"].is<JsonArray>()) {
                  JsonArray mArr = rObj["led_mode_anims"].as<JsonArray>();
                  uint8_t mIdx = 0;
                  for (JsonVariant mv : mArr) {
                    if (mIdx >= 7)
                      break;
                    if (mv.is<int>()) {
                      r.led_mode_anims[mIdx] = (uint8_t)(mv.as<int>() & 0x7F);
                    }
                    mIdx++;
                  }
                }
                rovers.push_back(r);
              }
            }
            loaded = true;
            Serial.printf(
                "[MISSION] Carregado de %s (SD): %u rovers | %u boias de circuito | Estado: %s\n",
                path, rovers.size(), circuitBuoys.size(),
                get_base_op_state_str(_opState));
            if (filteredLegacyBuoys) {
              saveMissionConfig();
            }
          }
        }
      }
    }

    // 2. Se não carregou do SD, carregar da memória NVS
    if (!loaded) {
      Preferences prefs;
      if (prefs.begin("base_mission", true)) {
        _opState = static_cast<BaseOperationState>(
            prefs.getUChar("op_state", BASE_OP_STORAGE));
        _circuitId = prefs.getInt("circuit_id", 0);
        String stName = prefs.getString("st_name", BASE_STATION_ID);
        String rId = prefs.getString("race_id", "REGATA-DEFAULT");
        String mName = prefs.getString("m_name", "Percurso de Regata");
        if (stName.length() > 0) {
          strncpy(_stationName, stName.c_str(), sizeof(_stationName) - 1);
          _stationName[sizeof(_stationName) - 1] = '\0';
        }
        strncpy(_raceId, rId.c_str(), sizeof(_raceId) - 1);
        _raceId[sizeof(_raceId) - 1] = '\0';
        strncpy(_missionName, mName.c_str(), sizeof(_missionName) - 1);
        _missionName[sizeof(_missionName) - 1] = '\0';
        uint8_t count = prefs.getUChar("r_count", 0);
        if (count <= MAX_FLEET_ROVERS) {
          rovers.clear();
          for (uint8_t i = 0; i < count; ++i) {
            char prefix[16];
            snprintf(prefix, sizeof(prefix), "r%d_", i);
            FleetRover r;
            memset(&r, 0, sizeof(r));
            r.id = prefs.getUChar((String(prefix) + "id").c_str(), i + 1);
            snprintf(r.code, sizeof(r.code), "ROVER-%02d", r.id);
            strncpy(
                r.name,
                prefs.getString((String(prefix) + "name").c_str(), "").c_str(),
                sizeof(r.name) - 1);
            strncpy(
                r.mac,
                prefs.getString((String(prefix) + "mac").c_str(), "").c_str(),
                sizeof(r.mac) - 1);
            strncpy(
                r.role,
                prefs.getString((String(prefix) + "role").c_str(), "mark").c_str(),
                sizeof(r.role) - 1);
            strncpy(
                r.rounding,
                prefs.getString((String(prefix) + "rnd").c_str(), "none").c_str(),
                sizeof(r.rounding) - 1);
            r.buoy_light_role = resolve_buoy_light_role(r.role, r.rounding);
            r.battery_voltage = 12.0f;
            r.is_online = false;
            for (uint8_t m = 0; m < 7; m++) {
              r.led_mode_anims[m] = _roverLedModeAnims[m];
            }
            if (isAssignedRoverMac(r.mac)) {
              rovers.push_back(r);
            }
          }
          loaded = true;
          _roversFromPortal = prefs.getBool("from_portal", false);
          Serial.printf(
              "[MISSION] Carregado da memoria NVS: %u rovers | Estado: %s\n",
              rovers.size(), get_base_op_state_str(_opState));
        }
        prefs.end();
      }
    }

    // Selecionar automaticamente o primeiro rover caso nenhum esteja
    // selecionado
    if (rovers.empty()) {
      selectedRoverIndex = -1;
    } else if (!hasSelectedRover()) {
      selectedRoverIndex = 0;
    }

    // Se ainda não existia configuração e o SD está disponível, salvar inicial
    if (!loaded && _sd && _sd->isReady()) {
      saveMissionConfig();
    }

    return loaded;
  }

  bool saveMissionConfig() {
    // 1. Guardar na memória Flash NVS
    Preferences prefs;
    if (prefs.begin("base_mission", false)) {
      prefs.putUChar("op_state", static_cast<uint8_t>(_opState));
      prefs.putInt("circuit_id", _circuitId);
      prefs.putString("st_name", _stationName);
      prefs.putString("race_id", _raceId);
      prefs.putString("m_name", _missionName);
      prefs.putString("portal_key", _portalApiKey);
      prefs.putBool("from_portal", _roversFromPortal);
      prefs.putUChar("c6l_brt", _c6LedBrightness);
      for (uint8_t i = 0; i < C6_LED_MODE_COUNT; i++) {
        char key[12];
        snprintf(key, sizeof(key), "c6l_m%u", i);
        prefs.putString(key, _c6ModeColors[i]);
      }
      for (uint8_t i = 0; i < 7; i++) {
        char key[12];
        snprintf(key, sizeof(key), "rled_m%u", i);
        prefs.putUChar(key, _roverLedModeAnims[i] & 0x7F);
      }
      uint8_t savedCount = 0;
      for (size_t i = 0; i < rovers.size(); ++i) {
        if (rovers[i].auto_registered)
          continue;
        char prefix[16];
        snprintf(prefix, sizeof(prefix), "r%d_", (int)savedCount);
        prefs.putUChar((String(prefix) + "id").c_str(), rovers[i].id);
        prefs.putString((String(prefix) + "name").c_str(), rovers[i].name);
        prefs.putString((String(prefix) + "mac").c_str(), rovers[i].mac);
        prefs.putString((String(prefix) + "role").c_str(), rovers[i].role);
        prefs.putString((String(prefix) + "rnd").c_str(), rovers[i].rounding);
        savedCount++;
      }
      prefs.putUChar("r_count", savedCount);
      prefs.end();
    }

    // 2. Guardar no Cartão MicroSD (/config/rovers.json)
    if (_sd && _sd->isReady()) {
      // Garantir que a directoria /config existe
      if (!_sd->fileExists("/config")) {
        _sd->createDir("/config");
      }

      JsonDocument doc;
      doc["station_name"] = _stationName;
      doc["portal_api_key"] = _portalApiKey;
      doc["operation_state"] = get_base_op_state_str(_opState);
      doc["circuit_id"] = _circuitId;
      doc["circuit_name"] = _missionName;
      doc["race_id"] = _raceId;
      doc["mission_name"] = _missionName;
      doc["source"] = _roversFromPortal ? "portal" : "manual";
      doc["c6_led_brightness"] = _c6LedBrightness;
      JsonArray cArr = doc["c6_mode_colors"].to<JsonArray>();
      for (uint8_t i = 0; i < C6_LED_MODE_COUNT; i++) {
        cArr.add(_c6ModeColors[i]);
      }
      JsonArray rlArr = doc["rover_led_mode_anims"].to<JsonArray>();
      for (uint8_t i = 0; i < 7; i++) {
        rlArr.add(_roverLedModeAnims[i] & 0x7F);
      }
      doc["updated_at"] = millis();

      JsonArray arr = doc["rovers"].to<JsonArray>();
      for (const auto &r : rovers) {
        if (r.auto_registered)
          continue;
        JsonObject rObj = arr.add<JsonObject>();
        rObj["id"] = r.id;
        rObj["name"] = r.name;
        rObj["mac_address"] = r.mac;
        rObj["role"] = r.role;
        rObj["rounding"] = r.rounding;
        rObj["rounding_side"] = r.rounding;
        rObj["target_lat"] = r.target_lat;
        rObj["target_lng"] = r.target_lng;
        rObj["lat"] = r.target_lat;
        rObj["lng"] = r.target_lng;
        JsonArray rAnims = rObj["led_mode_anims"].to<JsonArray>();
        for (uint8_t m = 0; m < 7; m++) {
          rAnims.add(r.led_mode_anims[m] & 0x7F);
        }
      }

      JsonArray bArr = doc["circuit_buoys"].to<JsonArray>();
      for (const auto &b : circuitBuoys) {
        JsonObject bObj = bArr.add<JsonObject>();
        bObj["id"] = b.id;
        bObj["name"] = b.name;
        bObj["mac_address"] = b.mac;
        bObj["role"] = b.role;
        bObj["rounding"] = b.rounding;
        bObj["rounding_side"] = b.rounding;
        bObj["lat"] = b.lat;
        bObj["lng"] = b.lng;
        bObj["has_rover"] = b.has_rover;
      }

      String jsonStr;
      serializeJsonPretty(doc, jsonStr);
      jsonStr += "\n";

      bool ok = _sd->writeFile("/config/rovers.json", jsonStr.c_str());
      if (!ok) {
        // Tenta gravar na raiz caso /config falhe
        ok = _sd->writeFile("/rovers.json", jsonStr.c_str());
        if (ok) {
          Serial.println(
              "[MISSION] Ficheiro /rovers.json guardado na raiz do MicroSD");
        }
      } else {
        Serial.println("[MISSION] Ficheiro /config/rovers.json guardado com "
                       "sucesso no MicroSD!");
      }
      return ok;
    }

    return true;
  }

private:
  SDCardManager *_sd;
  BaseOperationState _opState;
  int32_t _circuitId;
  char _stationName[32];
  char _raceId[32];
  char _missionName[64];

  std::vector<FleetRover> rovers;
  std::vector<CircuitBuoy> circuitBuoys;
  std::vector<uint8_t> _removedRoverIds;
  std::vector<QueuedCommand> commandQueue;
  int16_t selectedRoverIndex;
  bool _roversFromPortal;
  uint8_t _c6LedBrightness;
  String _c6ModeColors[C6_LED_MODE_COUNT];
  uint8_t _roverLedModeAnims[7];
  String _portalApiKey;
};
