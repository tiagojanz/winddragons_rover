#pragma once

#include <stddef.h>
#include <stdint.h>

// =========================================================================
// WINDDRAGONS BLE PROTOCOL V1 (Buoy Rover <-> Smartwatch Garmin / Apple)
// =========================================================================
// Dual-mode BLE on the Rover ESP32-C6 coprocessor:
//   1. Connectionless Broadcast (Manufacturer Specific Data, Company ID 0x5744):
//      24-byte WdBleBeaconV1 payload inside the 31-byte Advertising PDU.
//   2. Fast GATT Check-In Characteristic:
//      16-byte WdBleCheckInV1 written by nearby watches and forwarded over LoRa.
// =========================================================================

static constexpr uint16_t WD_BLE_COMPANY_ID = 0x5744; // "WD" (LE: 0x44, 0x57)
static constexpr uint8_t WD_BLE_PROTO_VERSION = 1;

#define WD_BLE_SERVICE_UUID "57440001-5749-4E44-4452-41474F4E5331"
#define WD_BLE_CHECKIN_CHAR_UUID "57440002-5749-4E44-4452-41474F4E5331"
static_assert(sizeof(WD_BLE_SERVICE_UUID) == 37, "WD_BLE_SERVICE_UUID must be a 36-char RFC 4122 UUID");
static_assert(sizeof(WD_BLE_CHECKIN_CHAR_UUID) == 37, "WD_BLE_CHECKIN_CHAR_UUID must be a 36-char RFC 4122 UUID");

enum WdBleRaceState : uint8_t {
  WD_RACE_IDLE = 0,
  WD_RACE_COUNTDOWN = 1,
  WD_RACE_GO = 2,
  WD_RACE_AP = 3,
  WD_RACE_RECALL = 4,
  WD_RACE_ABORT = 5,
  WD_RACE_PING = 6
};

enum WdBlePassType : uint8_t {
  WD_PASS_PING = 0,
  WD_PASS_START = 1,
  WD_PASS_MARK = 2,
  WD_PASS_FINISH = 3,
  WD_PASS_ACK = 4
};

inline const char *wd_ble_race_state_label(uint8_t st) {
  switch (st) {
  case WD_RACE_COUNTDOWN:
    return "COUNTDOWN";
  case WD_RACE_GO:
    return "GO";
  case WD_RACE_AP:
    return "AP";
  case WD_RACE_RECALL:
    return "RECALL";
  case WD_RACE_ABORT:
    return "ABORT";
  case WD_RACE_PING:
    return "PING";
  case WD_RACE_IDLE:
  default:
    return "IDLE";
  }
}

inline const char *wd_ble_pass_type_label(uint8_t pt) {
  switch (pt) {
  case WD_PASS_START:
    return "START";
  case WD_PASS_MARK:
    return "MARK";
  case WD_PASS_FINISH:
    return "FINISH";
  case WD_PASS_ACK:
    return "ACK";
  case WD_PASS_PING:
  default:
    return "PING";
  }
}

// -------------------------------------------------------------------------
// 1. Buoy -> Watch Broadcast Beacon Payload (24 bytes, Little-Endian)
// -------------------------------------------------------------------------
struct __attribute__((packed)) WdBleBeaconV1 {
  uint8_t version_flags; // [7:4]=proto v1, bit3=gps_valid, bit2=wind_valid,
                         // bit1=race_timer_active, bit0=tx_is_base
  uint8_t rover_id;      // 1..254 (0 = Base Station)
  uint8_t buoy_role;     // BuoyLightRole (0..5)
  uint8_t buoy_seq;      // Course waypoint seq (0..255)
  int32_t lat_deg7;      // Latitude * 1e7
  int32_t lng_deg7;      // Longitude * 1e7
  uint16_t wind_dir_deg; // True/Effective Wind Dir 0..359 (0xFFFF = invalid)
  uint8_t wind_kt_x2;    // Wind Speed in 0.5 kt steps (0xFF = invalid)
  uint8_t race_state;    // WdBleRaceState (0..5)
  uint16_t race_sec;     // Countdown/elapsed seconds (0xFFFF = inactive)
  uint8_t battery_pct;   // 0..100%
  uint8_t motor_anchor;  // [7:4]=MotorStatus (0..6), [3:0]=AnchorStatus (0..3)
  uint16_t circuit_id;   // Active WindDragons circuit ID (0 = none)
  uint16_t crc16;        // CRC-16/CCITT-FALSE over bytes 0..21
};

static_assert(sizeof(WdBleBeaconV1) == 24, "WdBleBeaconV1 must be 24 bytes");

// -------------------------------------------------------------------------
// 2. Watch -> Buoy GATT Check-In Payload (16 bytes, Little-Endian)
// -------------------------------------------------------------------------
struct __attribute__((packed)) WdBleCheckInV1 {
  uint8_t version;     // 1
  uint32_t rider_id;   // Stable WindDragons rider ID or API token hash
  int32_t lat_deg7;    // Watch Latitude * 1e7
  int32_t lng_deg7;    // Watch Longitude * 1e7
  uint16_t speed_cm_s; // Watch speed in cm/s
  uint8_t flags_wp;    // [7:4]=waypoint index (0..15), [3:0]=WdBlePassType
};

static_assert(sizeof(WdBleCheckInV1) == 16, "WdBleCheckInV1 must be 16 bytes");

// CRC-16/CCITT-FALSE (init=0xFFFF, poly=0x1021)
inline uint16_t wd_ble_crc16(const uint8_t *data, size_t len) {
  uint16_t crc = 0xFFFF;
  for (size_t i = 0; i < len; ++i) {
    crc ^= static_cast<uint16_t>(data[i]) << 8;
    for (uint8_t b = 0; b < 8; ++b) {
      if (crc & 0x8000) {
        crc = static_cast<uint16_t>((crc << 1) ^ 0x1021);
      } else {
        crc = static_cast<uint16_t>(crc << 1);
      }
    }
  }
  return crc;
}

inline uint8_t wd_ble_pack_version_flags(bool gpsValid, bool windValid,
                                         bool timerActive, bool txIsBase) {
  return static_cast<uint8_t>(((WD_BLE_PROTO_VERSION & 0x0F) << 4) |
                              (gpsValid ? 0x08 : 0x00) |
                              (windValid ? 0x04 : 0x00) |
                              (timerActive ? 0x02 : 0x00) |
                              (txIsBase ? 0x01 : 0x00));
}
