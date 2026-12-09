#pragma once

#include <Arduino.h>
#include <string.h>

#ifndef ENABLE_BLE_BEACON
#define ENABLE_BLE_BEACON 1
#endif

#include "ble_buoy_protocol.h"

#if ENABLE_BLE_BEACON
#include <BLEAdvertising.h>
#include <BLEDevice.h>
#include <BLEServer.h>
#include <BLEUtils.h>
#endif

class BleBuoyBeacon {
public:
  static constexpr size_t CHECKIN_QUEUE_SIZE = 8;

  BleBuoyBeacon() = default;

  bool begin(uint8_t roverId) {
#if !ENABLE_BLE_BEACON
    (void)roverId;
    return false;
#else
    if (_active) {
      return true;
    }

    snprintf(_deviceName, sizeof(_deviceName), "WD-R%02u", roverId);
    BLEDevice::init(_deviceName);
    BLEDevice::setPower(ESP_PWR_LVL_P9);

    _server = BLEDevice::createServer();
    _serverCallbacks._owner = this;
    _server->setCallbacks(&_serverCallbacks);

    _service = _server->createService(WD_BLE_SERVICE_UUID);
    _checkInChar = _service->createCharacteristic(
        WD_BLE_CHECKIN_CHAR_UUID,
        BLECharacteristic::PROPERTY_WRITE | BLECharacteristic::PROPERTY_WRITE_NR);
    _charCallbacks._owner = this;
    _checkInChar->setCallbacks(&_charCallbacks);
    _service->start();

    _advertising = BLEDevice::getAdvertising();
    _advertising->setScanResponse(true);
    _advertising->setMinInterval(0x0200); // 320 ms (0x200 * 0.625 ms)
    _advertising->setMaxInterval(0x0320); // 500 ms (0x320 * 0.625 ms)

    BLEAdvertisementData scanData;
    scanData.setName(_deviceName);
    scanData.setCompleteServices(BLEUUID(WD_BLE_SERVICE_UUID));
    _advertising->setScanResponseData(scanData);

    // Seed initial zeroed valid beacon
    WdBleBeaconV1 initPkt;
    memset(&initPkt, 0, sizeof(initPkt));
    initPkt.version_flags = wd_ble_pack_version_flags(false, false, false, false);
    initPkt.rover_id = roverId;
    initPkt.wind_dir_deg = 0xFFFF;
    initPkt.wind_kt_x2 = 0xFF;
    initPkt.race_sec = 0xFFFF;
    initPkt.crc16 = wd_ble_crc16(reinterpret_cast<const uint8_t *>(&initPkt),
                                 sizeof(initPkt) - sizeof(initPkt.crc16));
    applyAdvPayload(initPkt);

    _advertising->start();
    _clientConnected = false;
    _active = true;
    Serial.printf("[BLE] Beacon ativo (%s, ADV 24B @ 0x%04X)\n", _deviceName,
                  WD_BLE_COMPANY_ID);
    return true;
#endif
  }

  void updateBeacon(const WdBleBeaconV1 &beacon) {
#if !ENABLE_BLE_BEACON
    (void)beacon;
#else
    if (!_active || _advertising == nullptr || _clientConnected) {
      return;
    }
    applyAdvPayload(beacon);
#endif
  }

  bool popCheckIn(WdBleCheckInV1 &out) {
#if !ENABLE_BLE_BEACON
    (void)out;
    return false;
#else
    bool found = false;
    portENTER_CRITICAL(&_mux);
    if (_qCount > 0) {
      out = _queue[_qTail];
      _qTail = (_qTail + 1) % CHECKIN_QUEUE_SIZE;
      _qCount--;
      found = true;
    }
    portEXIT_CRITICAL(&_mux);
    return found;
#endif
  }

  void stop() {
#if ENABLE_BLE_BEACON
    if (!_active) {
      return;
    }
    _active = false;
    _clientConnected = false;
    if (_advertising != nullptr) {
      _advertising->stop();
    }
    BLEDevice::deinit(false);
    _advertising = nullptr;
    _checkInChar = nullptr;
    _service = nullptr;
    _server = nullptr;
    Serial.println("[BLE] Beacon parado (Wi-Fi / OTA)");
#endif
  }

  bool isActive() const { return _active; }

private:
  bool _active = false;
  volatile bool _clientConnected = false;
  char _deviceName[16] = "WD-R01";

#if ENABLE_BLE_BEACON
  BLEServer *_server = nullptr;
  BLEService *_service = nullptr;
  BLECharacteristic *_checkInChar = nullptr;
  BLEAdvertising *_advertising = nullptr;

  portMUX_TYPE _mux = portMUX_INITIALIZER_UNLOCKED;
  WdBleCheckInV1 _queue[CHECKIN_QUEUE_SIZE] = {};
  size_t _qHead = 0;
  size_t _qTail = 0;
  size_t _qCount = 0;

  void enqueueCheckIn(const WdBleCheckInV1 &pkt) {
    portENTER_CRITICAL(&_mux);
    if (_qCount < CHECKIN_QUEUE_SIZE) {
      _queue[_qHead] = pkt;
      _qHead = (_qHead + 1) % CHECKIN_QUEUE_SIZE;
      _qCount++;
    }
    portEXIT_CRITICAL(&_mux);
  }

  void applyAdvPayload(const WdBleBeaconV1 &beacon) {
    // 2 bytes Company ID LE (0x44, 0x57) + 24 bytes WdBleBeaconV1 = 26 bytes
    // + 2B AD header + 3B Flags = 31 bytes exact ADV PDU
    uint8_t mfg[2 + sizeof(WdBleBeaconV1)];
    mfg[0] = static_cast<uint8_t>(WD_BLE_COMPANY_ID & 0xFF);
    mfg[1] = static_cast<uint8_t>((WD_BLE_COMPANY_ID >> 8) & 0xFF);
    memcpy(mfg + 2, &beacon, sizeof(WdBleBeaconV1));

    BLEAdvertisementData advData;
    advData.setFlags(ESP_BLE_ADV_FLAG_GEN_DISC | ESP_BLE_ADV_FLAG_BREDR_NOT_SPT);
    String mfgStr(reinterpret_cast<const char *>(mfg), sizeof(mfg));
    advData.setManufacturerData(mfgStr);
    _advertising->setAdvertisementData(advData);
  }

  class ServerCallbacks : public BLEServerCallbacks {
  public:
    BleBuoyBeacon *_owner = nullptr;
    void onConnect(BLEServer *pServer) override {
      (void)pServer;
      if (_owner != nullptr) {
        _owner->_clientConnected = true;
      }
    }
    void onDisconnect(BLEServer *pServer) override {
      (void)pServer;
      if (_owner != nullptr) {
        _owner->_clientConnected = false;
        if (_owner->_active && _owner->_advertising != nullptr) {
          _owner->_advertising->start();
        }
      }
    }
  };

  class CheckInCharCallbacks : public BLECharacteristicCallbacks {
  public:
    BleBuoyBeacon *_owner = nullptr;
    void onWrite(BLECharacteristic *pCharacteristic) override {
      if (_owner == nullptr || pCharacteristic == nullptr) {
        return;
      }
      String val = pCharacteristic->getValue();
      if (val.length() != sizeof(WdBleCheckInV1)) {
        return;
      }
      WdBleCheckInV1 pkt;
      memcpy(&pkt, val.c_str(), sizeof(WdBleCheckInV1));
      if (pkt.version != WD_BLE_PROTO_VERSION) {
        return;
      }
      _owner->enqueueCheckIn(pkt);
    }
  };

  ServerCallbacks _serverCallbacks;
  CheckInCharCallbacks _charCallbacks;
#endif
};
