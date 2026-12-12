#pragma once

#include <Arduino.h>
#include <stdarg.h>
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
#if defined(CONFIG_NIMBLE_ENABLED)
#include <services/gap/ble_svc_gap.h>
#endif
#endif

class BleBuoyBeacon {
public:
  static constexpr size_t CHECKIN_QUEUE_SIZE = 8;
  static constexpr size_t MAX_TRACKED_CONNS = 4;
  static constexpr uint32_t GATT_POST_WRITE_DISCONNECT_MS = 600;
  static constexpr uint32_t GATT_IDLE_TIMEOUT_MS = 12000;

  BleBuoyBeacon() = default;

  bool begin(uint8_t roverId) {
#if !ENABLE_BLE_BEACON
    (void)roverId;
    return false;
#else
    if (_active) {
      return true;
    }

    _roverId = (roverId > 0) ? roverId : 1;
    snprintf(_deviceName, sizeof(_deviceName), "WD-R%02u", _roverId);
    _errFlags = 0;
    if (!BLEDevice::init(_deviceName)) {
      _errFlags |= 0x01;
      logBle("[BLE] ERRO: BLEDevice::init falhou\n");
      return false;
    }
    BLEDevice::setPower(ESP_PWR_LVL_P9, ESP_BLE_PWR_TYPE_DEFAULT);
    BLEDevice::setPower(ESP_PWR_LVL_P9, ESP_BLE_PWR_TYPE_ADV);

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
    applyGapDeviceName();

    _advertising = BLEDevice::getAdvertising();
    _advertising->setScanResponse(true);
    _advertising->setMinInterval(0x00A0); // 100 ms (0xA0 * 0.625 ms)
    _advertising->setMaxInterval(0x00F0); // 150 ms (0xF0 * 0.625 ms)

    bool scanOk = applyScanResponse();

    // Seed initial zeroed valid beacon
    WdBleBeaconV1 initPkt;
    memset(&initPkt, 0, sizeof(initPkt));
    initPkt.version_flags = wd_ble_pack_version_flags(false, false, false, false);
    initPkt.rover_id = _roverId;
    initPkt.wind_dir_deg = 0xFFFF;
    initPkt.wind_kt_x2 = 0xFF;
    initPkt.race_sec = 0xFFFF;
    initPkt.crc16 = wd_ble_crc16(reinterpret_cast<const uint8_t *>(&initPkt),
                                 sizeof(initPkt) - sizeof(initPkt.crc16));
    bool advOk = applyAdvPayload(initPkt);
    bool startOk = _advertising->start();
    if (!scanOk) {
      _errFlags |= 0x02;
    }
    if (!advOk) {
      _errFlags |= 0x04;
    } else {
      _advUpdateCount++;
    }
    if (!startOk) {
      _errFlags |= 0x08;
    }

    _lastBeacon = initPkt;
    _hasLastBeacon = true;
    _lastAdvPushMs = millis();
    _lastMaintainMs = 0;
    clearConnections();
    _advRestartPending = false;
    _active = true;
    logBle("[BLE] Beacon ativo (%s, ADV 31B @ 0x%04X, scan=%d adv=%d start=%d)\n",
           _deviceName, WD_BLE_COMPANY_ID, scanOk ? 1 : 0, advOk ? 1 : 0,
           startOk ? 1 : 0);
    return startOk;
#endif
  }

  void updateBeacon(const WdBleBeaconV1 &beacon) {
#if !ENABLE_BLE_BEACON
    (void)beacon;
#else
    if (!_active || _advertising == nullptr ||
        _activeConnCount >= getMaxConnections()) {
      return;
    }
    if (_hasLastBeacon &&
        memcmp(&beacon, &_lastBeacon, sizeof(WdBleBeaconV1)) == 0) {
      return;
    }

    bool idChanged = (beacon.rover_id > 0 && beacon.rover_id != _roverId);
    bool priorityChanged = !_hasLastBeacon || idChanged ||
                           beacon.buoy_role != _lastBeacon.buoy_role ||
                           beacon.buoy_seq != _lastBeacon.buoy_seq ||
                           beacon.race_state != _lastBeacon.race_state ||
                           beacon.race_sec != _lastBeacon.race_sec ||
                           beacon.circuit_id != _lastBeacon.circuit_id;
    uint32_t now = millis();
    if (!priorityChanged && (now - _lastAdvPushMs < 2000)) {
      return;
    }

    if (idChanged) {
      _roverId = beacon.rover_id;
      snprintf(_deviceName, sizeof(_deviceName), "WD-R%02u", _roverId);
      applyGapDeviceName();
    }

#if defined(CONFIG_NIMBLE_ENABLED)
    // NimBLE returns BLE_HS_EBUSY if ble_gap_adv_set_data() is called while advertising
    _advertising->stop();
    if (idChanged) {
      applyScanResponse();
    }
    bool advOk = applyAdvPayload(beacon);
    bool startOk = _advertising->start();
    if (advOk) {
      _advUpdateCount++;
    }
    if (!advOk || !startOk) {
      _errFlags |= 0x10;
      logBle("[BLE] WARN updateBeacon adv=%d start=%d\n", advOk ? 1 : 0,
             startOk ? 1 : 0);
    }
#else
    if (idChanged) {
      applyScanResponse();
    }
    if (applyAdvPayload(beacon)) {
      _advUpdateCount++;
    } else {
      _errFlags |= 0x10;
    }
#endif

    _lastBeacon = beacon;
    _hasLastBeacon = true;
    _lastAdvPushMs = now;
#endif
  }

  void maintain(uint32_t now) {
#if !ENABLE_BLE_BEACON
    (void)now;
#else
    if (!_active) {
      return;
    }

    if (_advertising != nullptr && _activeConnCount < getMaxConnections()) {
      if (_advRestartPending) {
        _advRestartPending = false;
        if (!isAdvertising()) {
          _advertising->start();
        }
      }
    }

    if (now - _lastMaintainMs < 150) {
      return;
    }
    _lastMaintainMs = now;

    if (_advertising != nullptr && _activeConnCount < getMaxConnections() &&
        !isAdvertising()) {
      _advertising->start();
    }

    if (_server == nullptr || _activeConnCount == 0) {
      return;
    }

    uint16_t toDisconnect[MAX_TRACKED_CONNS];
    size_t discCount = 0;
    portENTER_CRITICAL(&_mux);
    for (size_t i = 0; i < MAX_TRACKED_CONNS; i++) {
      if (!_conns[i].inUse) {
        continue;
      }
      bool postWriteExpired =
          (_conns[i].writtenMs != 0 &&
           (now - _conns[i].writtenMs) >= GATT_POST_WRITE_DISCONNECT_MS);
      bool idleExpired = (now - _conns[i].connectedMs) >= GATT_IDLE_TIMEOUT_MS;
      if (postWriteExpired || idleExpired) {
        toDisconnect[discCount++] = _conns[i].handle;
        // Advance timestamps so disconnect isn't re-issued on the next tick
        _conns[i].connectedMs = now;
        if (_conns[i].writtenMs != 0) {
          _conns[i].writtenMs = now;
        }
      }
    }
    portEXIT_CRITICAL(&_mux);

    for (size_t i = 0; i < discCount; i++) {
      if (toDisconnect[i] == 0xFFFF) {
        unregisterConnection(0xFFFF);
        continue;
      }
      logBle("[BLE] A desligar cliente GATT %u (idle/pos-escrita)\n",
             (unsigned)toDisconnect[i]);
      _server->disconnect(toDisconnect[i]);
    }
#endif
  }

  bool restartAdvertising() {
#if !ENABLE_BLE_BEACON
    return false;
#else
    if (!_active || _advertising == nullptr) {
      return begin(_roverId);
    }

    uint16_t toDisconnect[MAX_TRACKED_CONNS];
    size_t discCount = 0;
    portENTER_CRITICAL(&_mux);
    for (size_t i = 0; i < MAX_TRACKED_CONNS; i++) {
      if (_conns[i].inUse) {
        toDisconnect[discCount++] = _conns[i].handle;
      }
    }
    portEXIT_CRITICAL(&_mux);

    for (size_t i = 0; i < discCount; i++) {
      if (toDisconnect[i] == 0xFFFF) {
        unregisterConnection(0xFFFF);
      } else if (_server != nullptr) {
        _server->disconnect(toDisconnect[i]);
      }
    }

    _advertising->stop();
    applyGapDeviceName();
    applyScanResponse();
    if (_hasLastBeacon) {
      applyAdvPayload(_lastBeacon);
    }
    bool startOk = _advertising->start();
    _advRestartPending = !startOk;
    logBle("[BLE] Advertising reiniciado em quente (ok=%d)\n", startOk ? 1 : 0);
    return startOk;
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
    clearConnections();
    _advRestartPending = false;
    _hasLastBeacon = false;
    if (_advertising != nullptr) {
      _advertising->stop();
    }
    BLEDevice::deinit(false);
    _advertising = nullptr;
    _checkInChar = nullptr;
    _service = nullptr;
    _server = nullptr;
    logBle("[BLE] Beacon parado (Wi-Fi / OTA)\n");
#endif
  }

  bool isActive() const { return _active; }
  bool isAdvertising() {
#if !ENABLE_BLE_BEACON
    return false;
#elif defined(CONFIG_NIMBLE_ENABLED)
    return _active && _advertising != nullptr && _advertising->isAdvertising();
#else
    return _active && !_clientConnected;
#endif
  }
  bool isClientConnected() const { return _clientConnected; }
  const char *getDeviceName() const { return _deviceName; }
  uint32_t getAdvUpdateCount() const { return _advUpdateCount; }
  uint32_t getConnectCount() const { return _connectCount; }
  uint32_t getRxCheckInCount() const { return _rxCheckInCount; }
  uint32_t getErrorFlags() const { return _errFlags; }

private:
  bool _active = false;
  volatile bool _clientConnected = false;
  uint8_t _roverId = 1;
  char _deviceName[16] = "WD-R01";
  WdBleBeaconV1 _lastBeacon = {};
  bool _hasLastBeacon = false;
  uint32_t _lastAdvPushMs = 0;
  uint32_t _advUpdateCount = 0;
  volatile uint32_t _connectCount = 0;
  volatile uint32_t _rxCheckInCount = 0;
  volatile uint32_t _errFlags = 0;

  static void logBle(const char *fmt, ...) {
    char buf[160];
    va_list args;
    va_start(args, fmt);
    vsnprintf(buf, sizeof(buf), fmt, args);
    va_end(args);
    Serial.print(buf);
    Serial0.print(buf);
  }

#if ENABLE_BLE_BEACON
  static constexpr uint8_t getMaxConnections() {
#if defined(CONFIG_NIMBLE_ENABLED) && defined(CONFIG_BT_NIMBLE_MAX_CONNECTIONS)
    return static_cast<uint8_t>(CONFIG_BT_NIMBLE_MAX_CONNECTIONS);
#else
    return 1;
#endif
  }

  struct ConnSlot {
    bool inUse;
    uint16_t handle;
    uint32_t connectedMs;
    uint32_t writtenMs;
  };

  BLEServer *_server = nullptr;
  BLEService *_service = nullptr;
  BLECharacteristic *_checkInChar = nullptr;
  BLEAdvertising *_advertising = nullptr;

  portMUX_TYPE _mux = portMUX_INITIALIZER_UNLOCKED;
  ConnSlot _conns[MAX_TRACKED_CONNS] = {};
  volatile uint8_t _activeConnCount = 0;
  volatile bool _advRestartPending = false;
  uint32_t _lastMaintainMs = 0;

  WdBleCheckInV1 _queue[CHECKIN_QUEUE_SIZE] = {};
  size_t _qHead = 0;
  size_t _qTail = 0;
  size_t _qCount = 0;

  void clearConnections() {
    portENTER_CRITICAL(&_mux);
    memset(_conns, 0, sizeof(_conns));
    _activeConnCount = 0;
    _clientConnected = false;
    portEXIT_CRITICAL(&_mux);
  }

  void recomputeConnCountLocked() {
    uint8_t cnt = 0;
    for (size_t i = 0; i < MAX_TRACKED_CONNS; i++) {
      if (_conns[i].inUse) {
        cnt++;
      }
    }
    _activeConnCount = cnt;
    _clientConnected = (cnt > 0);
  }

  void registerConnection(uint16_t handle) {
    uint32_t now = millis();
    portENTER_CRITICAL(&_mux);
    int freeIdx = -1;
    int existingIdx = -1;
    for (size_t i = 0; i < MAX_TRACKED_CONNS; i++) {
      if (_conns[i].inUse && _conns[i].handle == handle) {
        existingIdx = static_cast<int>(i);
        break;
      }
      if (!_conns[i].inUse && freeIdx < 0) {
        freeIdx = static_cast<int>(i);
      }
    }
    int idx = (existingIdx >= 0) ? existingIdx : freeIdx;
    if (idx >= 0) {
      _conns[idx].inUse = true;
      _conns[idx].handle = handle;
      _conns[idx].connectedMs = now;
      _conns[idx].writtenMs = 0;
    }
    recomputeConnCountLocked();
    _connectCount = _connectCount + 1;
    _advRestartPending = true;
    portEXIT_CRITICAL(&_mux);
    logBle("[BLE] Cliente GATT ligado (handle=%u, ativos=%u/%u)\n",
           (unsigned)handle, (unsigned)_activeConnCount,
           (unsigned)getMaxConnections());
  }

  void unregisterConnection(uint16_t handle) {
    portENTER_CRITICAL(&_mux);
    for (size_t i = 0; i < MAX_TRACKED_CONNS; i++) {
      if (_conns[i].inUse && (handle == 0xFFFF || _conns[i].handle == handle)) {
        _conns[i].inUse = false;
        _conns[i].handle = 0;
        _conns[i].connectedMs = 0;
        _conns[i].writtenMs = 0;
      }
    }
    recomputeConnCountLocked();
    _advRestartPending = true;
    portEXIT_CRITICAL(&_mux);
    logBle("[BLE] Cliente GATT desligado (handle=%u, ativos=%u)\n",
           (unsigned)handle, (unsigned)_activeConnCount);
  }

  void markConnectionsWritten() {
    uint32_t now = millis();
    portENTER_CRITICAL(&_mux);
    for (size_t i = 0; i < MAX_TRACKED_CONNS; i++) {
      if (_conns[i].inUse && _conns[i].writtenMs == 0) {
        _conns[i].writtenMs = now;
      }
    }
    portEXIT_CRITICAL(&_mux);
  }

  void enqueueCheckIn(const WdBleCheckInV1 &pkt) {
    portENTER_CRITICAL(&_mux);
    if (_qCount < CHECKIN_QUEUE_SIZE) {
      _queue[_qHead] = pkt;
      _qHead = (_qHead + 1) % CHECKIN_QUEUE_SIZE;
      _qCount++;
    }
    portEXIT_CRITICAL(&_mux);
  }

  void applyGapDeviceName() {
#if defined(CONFIG_NIMBLE_ENABLED)
    ble_svc_gap_device_name_set(_deviceName);
#elif defined(CONFIG_BLUEDROID_ENABLED)
    esp_ble_gap_set_device_name(_deviceName);
#endif
  }

  bool applyScanResponse() {
    BLEAdvertisementData scanData;
    scanData.setName(_deviceName);
    scanData.setCompleteServices(BLEUUID(WD_BLE_SERVICE_UUID));
    return _advertising->setScanResponseData(scanData);
  }

  bool applyAdvPayload(const WdBleBeaconV1 &beacon) {
    // 3B Flags + 28B Manufacturer Specific Data (2B header + 2B CID + 24B payload) = 31B
    uint8_t raw[31];
    raw[0] = 2;
    raw[1] = ESP_BLE_AD_TYPE_FLAG;
    raw[2] = ESP_BLE_ADV_FLAG_GEN_DISC | ESP_BLE_ADV_FLAG_BREDR_NOT_SPT;
    raw[3] = static_cast<uint8_t>(1 + 2 + sizeof(WdBleBeaconV1)); // 27
    raw[4] = ESP_BLE_AD_MANUFACTURER_SPECIFIC_TYPE;               // 0xFF
    raw[5] = static_cast<uint8_t>(WD_BLE_COMPANY_ID & 0xFF);
    raw[6] = static_cast<uint8_t>((WD_BLE_COMPANY_ID >> 8) & 0xFF);
    memcpy(raw + 7, &beacon, sizeof(WdBleBeaconV1));

    BLEAdvertisementData advData;
    advData.addData(reinterpret_cast<char *>(raw), sizeof(raw));
    return _advertising->setAdvertisementData(advData);
  }

  class ServerCallbacks : public BLEServerCallbacks {
  public:
    BleBuoyBeacon *_owner = nullptr;
#if defined(CONFIG_NIMBLE_ENABLED)
    void onConnect(BLEServer *pServer, ble_gap_conn_desc *desc) override {
      (void)pServer;
      if (_owner != nullptr) {
        if (desc != nullptr) {
          const uint8_t *a = desc->peer_ota_addr.val;
          logBle("[BLE] Peer GATT %02X:%02X:%02X:%02X:%02X:%02X (type=%u)\n",
                 a[5], a[4], a[3], a[2], a[1], a[0],
                 (unsigned)desc->peer_ota_addr.type);
        }
        _owner->registerConnection(desc ? desc->conn_handle : 0xFFFF);
      }
    }
    void onDisconnect(BLEServer *pServer, ble_gap_conn_desc *desc) override {
      (void)pServer;
      if (_owner != nullptr) {
        _owner->unregisterConnection(desc ? desc->conn_handle : 0xFFFF);
      }
    }
#elif defined(CONFIG_BLUEDROID_ENABLED)
    void onConnect(BLEServer *pServer, esp_ble_gatts_cb_param_t *param) override {
      (void)pServer;
      if (_owner != nullptr) {
        _owner->registerConnection(param ? param->connect.conn_id : 0xFFFF);
      }
    }
    void onDisconnect(BLEServer *pServer, esp_ble_gatts_cb_param_t *param) override {
      (void)pServer;
      if (_owner != nullptr) {
        _owner->unregisterConnection(param ? param->disconnect.conn_id : 0xFFFF);
      }
    }
#endif
  };

  class CheckInCharCallbacks : public BLECharacteristicCallbacks {
  public:
    BleBuoyBeacon *_owner = nullptr;
    void onWrite(BLECharacteristic *pCharacteristic) override {
      if (_owner == nullptr || pCharacteristic == nullptr) {
        return;
      }
      const uint8_t *raw = pCharacteristic->getData();
      size_t len = pCharacteristic->getLength();
      if (raw == nullptr || len != sizeof(WdBleCheckInV1)) {
        _owner->_errFlags |= 0x20;
        logBle("[BLE] Check-In GATT ignorado (len=%u)\n", (unsigned)len);
        return;
      }
      WdBleCheckInV1 pkt;
      memcpy(&pkt, raw, sizeof(WdBleCheckInV1));
      if (pkt.version != WD_BLE_PROTO_VERSION) {
        _owner->_errFlags |= 0x20;
        logBle("[BLE] Check-In GATT versao invalida (%u)\n", pkt.version);
        return;
      }
      _owner->_rxCheckInCount = _owner->_rxCheckInCount + 1;
      _owner->enqueueCheckIn(pkt);
      _owner->markConnectionsWritten();
    }
  };

  ServerCallbacks _serverCallbacks;
  CheckInCharCallbacks _charCallbacks;
#endif
};
