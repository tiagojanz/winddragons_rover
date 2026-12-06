#pragma once

#include "network_config.h"
#include "sd_card_manager.h"
#include <Arduino.h>
#include <ArduinoJson.h>
#include <Preferences.h>
#include <WiFi.h>
#include <functional>
#include <vector>

struct SavedNetwork {
  String ssid;
  String password;
  bool is_default;
};

struct ScannedNetwork {
  String ssid;
  int32_t rssi;
  bool open;
};

class WiFiConfigManager {
public:
  WiFiConfigManager()
      : _isApMode(false), _apSsid("WindDragons-Base"), _apPass("12345678"),
        _sdCard(nullptr) {}

  void begin(SDCardManager *sd = nullptr) {
    if (sd)
      _sdCard = sd;
    loadNetworks();
  }

  void setSDCardManager(SDCardManager *sd) {
    _sdCard = sd;
    // Se o cartao acabou de ser detetado, sincronizar redes
    if (_sdCard && _sdCard->isReady()) {
      if (_sdCard->fileExists("/wifi_networks.json")) {
        loadNetworksFromSD();
      } else if (!_networks.empty()) {
        saveNetworksToSD();
      }
    }
  }

  void loadNetworks() {
    _networks.clear();

    // 1. Tentar carregar primeiro do cartao SD (se disponivel e com ficheiro
    // presente)
    bool loadedFromSD = false;
    if (_sdCard && _sdCard->isReady() &&
        _sdCard->fileExists("/wifi_networks.json")) {
      loadedFromSD = loadNetworksFromSD();
    }

    // 2. Se nao carregou do SD, carregar da memoria NVS
    if (!loadedFromSD) {
      Preferences prefs;
      prefs.begin("wind_wifi", true); // read-only
      int count = prefs.getInt("count", 0);

      for (int i = 0; i < count; ++i) {
        String kSsid = "s" + String(i);
        String kPass = "p" + String(i);
        String kDef = "d" + String(i);

        SavedNetwork net;
        net.ssid = prefs.getString(kSsid.c_str(), "");
        net.password = prefs.getString(kPass.c_str(), "");
        net.is_default = prefs.getBool(kDef.c_str(), false);

        if (net.ssid.length() > 0) {
          _networks.push_back(net);
        }
      }
      prefs.end();
    }

    // 3. Se nenhuma rede existir, inicializar com a rede padrao do firmware
    if (_networks.empty()) {
      SavedNetwork defaultNet;
      defaultNet.ssid = WIFI_SSID;
      defaultNet.password = WIFI_PASSWORD;
      defaultNet.is_default = true;
      _networks.push_back(defaultNet);
      saveNetworks();
    } else {
      normalizeOrderOnLoad();
      if (loadedFromSD) {
        // Guardar tambem na NVS para redundancia
        saveNetworksToNVS();
      } else if (_sdCard && _sdCard->isReady()) {
        // Guardar no SD para sincronizar
        saveNetworksToSD();
      }
    }
  }

  void saveNetworks() {
    saveNetworksToNVS();
    saveNetworksToSD();
  }

  void saveNetworksToNVS() {
    Preferences prefs;
    prefs.begin("wind_wifi", false); // read-write
    prefs.clear();
    prefs.putInt("count", _networks.size());

    for (size_t i = 0; i < _networks.size(); ++i) {
      String kSsid = "s" + String(i);
      String kPass = "p" + String(i);
      String kDef = "d" + String(i);

      prefs.putString(kSsid.c_str(), _networks[i].ssid);
      prefs.putString(kPass.c_str(), _networks[i].password);
      prefs.putBool(kDef.c_str(), _networks[i].is_default);
    }
    prefs.end();
  }

  void saveNetworksToSD() {
    if (!_sdCard || !_sdCard->isReady())
      return;

    JsonDocument doc;
    JsonArray arr = doc.to<JsonArray>();

    for (const auto &n : _networks) {
      JsonObject obj = arr.add<JsonObject>();
      obj["ssid"] = n.ssid;
      obj["password"] = n.password;
      obj["is_default"] = n.is_default;
    }

    String jsonStr;
    serializeJsonPretty(doc, jsonStr);
    if (_sdCard->writeFile("/wifi_networks.json", jsonStr.c_str())) {
      Serial.println(
          "[WIFI] Redes guardadas no cartao SD (/wifi_networks.json)");
    } else {
      Serial.println("[WIFI] Falha ao gravar redes no cartao SD");
    }
  }

  bool loadNetworksFromSD() {
    if (!_sdCard || !_sdCard->isReady())
      return false;
    if (!_sdCard->fileExists("/wifi_networks.json"))
      return false;

    String content = _sdCard->readFile("/wifi_networks.json", 8192);
    if (content.length() == 0)
      return false;

    JsonDocument doc;
    DeserializationError err = deserializeJson(doc, content);
    if (err || !doc.is<JsonArray>()) {
      Serial.printf("[WIFI] Erro ao interpretar /wifi_networks.json: %s\n",
                    err.c_str());
      return false;
    }

    JsonArray arr = doc.as<JsonArray>();
    if (arr.size() == 0)
      return false;

    _networks.clear();
    for (JsonObject obj : arr) {
      SavedNetwork net;
      net.ssid = obj["ssid"] | "";
      net.password = obj["password"] | "";
      net.is_default = obj["is_default"] | false;
      if (net.ssid.length() > 0) {
        _networks.push_back(net);
      }
    }

    normalizeOrderOnLoad();
    Serial.printf("[WIFI] %u redes carregadas com sucesso do cartao SD!\n",
                  _networks.size());
    return true;
  }

  const std::vector<SavedNetwork> &getNetworks() const { return _networks; }

  int getNetworkIndex(const String &ssid) const {
    if (ssid.length() == 0)
      return -1;
    for (size_t i = 0; i < _networks.size(); ++i) {
      if (_networks[i].ssid.equalsIgnoreCase(ssid)) {
        return (int)i;
      }
    }
    return -1;
  }

  bool setNetworkOrder(const String &ssid, size_t newIndex) {
    int curIdx = getNetworkIndex(ssid);
    if (curIdx < 0 || _networks.empty())
      return false;
    if (newIndex >= _networks.size()) {
      newIndex = _networks.size() - 1;
    }
    if ((size_t)curIdx != newIndex) {
      SavedNetwork item = _networks[curIdx];
      _networks.erase(_networks.begin() + curIdx);
      _networks.insert(_networks.begin() + newIndex, item);
    }
    syncDefaultWithOrder();
    saveNetworks();
    return true;
  }

  bool moveNetwork(const String &ssid, int delta) {
    int curIdx = getNetworkIndex(ssid);
    if (curIdx < 0 || _networks.empty())
      return false;
    int target = curIdx + delta;
    if (target < 0)
      target = 0;
    if (target >= (int)_networks.size())
      target = (int)_networks.size() - 1;
    return setNetworkOrder(ssid, (size_t)target);
  }

  bool hasSavedNetwork(const String &ssid) const {
    if (ssid.length() == 0)
      return false;
    for (const auto &n : _networks) {
      if (n.ssid == "WIFI_NETWORK_NAME")
        continue;
      if (n.ssid.equalsIgnoreCase(ssid)) {
        return true;
      }
    }
    return false;
  }

  const std::vector<ScannedNetwork> &getScannedNetworks() const {
    return _scannedNetworks;
  }

  const std::vector<ScannedNetwork> &scanNetworks() {
    _scannedNetworks.clear();
    // Se estiver em AP puro, ativar AP+STA para permitir scan sem desligar o AP
    wifi_mode_t curMode = WiFi.getMode();
    if (curMode == WIFI_AP) {
      WiFi.mode(WIFI_AP_STA);
      delay(50);
    } else if (curMode == WIFI_OFF) {
      WiFi.mode(WIFI_STA);
      delay(50);
    }

    int n = WiFi.scanNetworks(false, false);
    if (n > 0) {
      for (int i = 0; i < n; ++i) {
        String s = WiFi.SSID(i);
        if (s.length() == 0)
          continue;
        int32_t r = WiFi.RSSI(i);
        bool isOpen = (WiFi.encryptionType(i) == WIFI_AUTH_OPEN);

        // Evitar SSIDs duplicados (manter o de melhor sinal)
        bool exists = false;
        for (auto &item : _scannedNetworks) {
          if (item.ssid.equalsIgnoreCase(s)) {
            if (r > item.rssi)
              item.rssi = r;
            exists = true;
            break;
          }
        }
        if (!exists) {
          ScannedNetwork sn;
          sn.ssid = s;
          sn.rssi = r;
          sn.open = isOpen;
          _scannedNetworks.push_back(sn);
        }
      }
    }
    WiFi.scanDelete();
    return _scannedNetworks;
  }

  bool addOrUpdateNetwork(const String &ssid, const String &password,
                          bool makeDefault = false) {
    if (ssid.length() == 0)
      return false;

    int existingIdx = getNetworkIndex(ssid);
    if (existingIdx >= 0) {
      _networks[existingIdx].password = password;
      if (makeDefault && existingIdx != 0) {
        SavedNetwork item = _networks[existingIdx];
        _networks.erase(_networks.begin() + existingIdx);
        _networks.insert(_networks.begin(), item);
      }
    } else {
      SavedNetwork net;
      net.ssid = ssid;
      net.password = password;
      net.is_default = false;
      if (makeDefault || _networks.empty()) {
        _networks.insert(_networks.begin(), net);
      } else {
        _networks.push_back(net);
      }
    }

    syncDefaultWithOrder();
    saveNetworks();
    return true;
  }

  bool setDefault(const String &ssid) {
    int idx = getNetworkIndex(ssid);
    if (idx < 0)
      return false;
    if (idx != 0) {
      SavedNetwork item = _networks[idx];
      _networks.erase(_networks.begin() + idx);
      _networks.insert(_networks.begin(), item);
    }
    syncDefaultWithOrder();
    saveNetworks();
    return true;
  }

  bool removeNetwork(const String &ssid) {
    bool removed = false;
    for (auto it = _networks.begin(); it != _networks.end();) {
      if (it->ssid.equalsIgnoreCase(ssid)) {
        it = _networks.erase(it);
        removed = true;
      } else {
        ++it;
      }
    }
    if (removed) {
      syncDefaultWithOrder();
      saveNetworks();
    }
    return removed;
  }

  /**
   * Tenta conectar-se ao WiFi respeitando exatamente a ordem configurada
   * (_networks[0..N-1]). Retorna true se conectou, false se todas falharam.
   */
  bool autoConnect(uint32_t timeoutPerNetworkMs = 10000,
                   std::function<void(const char *ssid)> onAttempt = nullptr) {
    WiFi.mode(WIFI_STA);
    delay(50);
    WiFi.disconnect(false);
    delay(100);

    size_t total = _networks.size();
    for (size_t i = 0; i < total; ++i) {
      const auto &n = _networks[i];
      if (n.ssid == "WIFI_NETWORK_NAME" || n.ssid.isEmpty())
        continue;
      Serial.printf("[WIFI] A tentar ligar (#%u/%u): %s ...\n",
                    (unsigned)(i + 1), (unsigned)total, n.ssid.c_str());
      if (onAttempt)
        onAttempt(n.ssid.c_str());
      if (attemptConnection(n.ssid, n.password, timeoutPerNetworkMs)) {
        _isApMode = false;
        _connectedSsid = n.ssid;
        return true;
      }
      Serial.printf("[WIFI] Falhou a ligacao a #%u (%s).\n", (unsigned)(i + 1),
                    n.ssid.c_str());
    }

    return false;
  }

  /**
   * Tenta conectar-se diretamente a uma rede guardada especificada pelo seu
   * SSID. Retorna true se conectou, false se falhou ou nao foi encontrada.
   */
  bool connectTo(const String &ssid, uint32_t timeoutMs = 10000) {
    String pass = "";
    bool found = false;
    for (const auto &n : _networks) {
      if (n.ssid.equalsIgnoreCase(ssid)) {
        pass = n.password;
        found = true;
        break;
      }
    }

    if (!found) {
      Serial.printf("[WIFI] Rede '%s' nao encontrada na lista de guardadas!\n",
                    ssid.c_str());
      return false;
    }

    WiFi.mode(WIFI_STA);
    delay(50);
    WiFi.disconnect(false);
    delay(100);

    Serial.printf("[WIFI] A tentar ligar manualmente a: %s ...\n",
                  ssid.c_str());
    if (attemptConnection(ssid, pass, timeoutMs)) {
      _isApMode = false;
      _connectedSsid = ssid;
      Serial.printf("[WIFI] Conectado com sucesso a %s! IP: %s\n", ssid.c_str(),
                    WiFi.localIP().toString().c_str());
      return true;
    }

    Serial.printf("[WIFI] Falhou a ligacao a %s.\n", ssid.c_str());
    return false;
  }

  bool isConnectedTo(const String &ssid) const {
    return isConnected() && getSSID().equalsIgnoreCase(ssid);
  }

  /**
   * Inicia o modo Ponto de Acesso (Access Point)
   */
  void startAccessPoint(const char *ssid = nullptr,
                        const char *pass = nullptr) {
    if (ssid)
      _apSsid = ssid;
    if (pass)
      _apPass = pass;

    WiFi.setAutoReconnect(false);
    WiFi.disconnect(true, false);
    delay(50);
    WiFi.mode(WIFI_AP);
    WiFi.setSleep(false);
    delay(50);

    // IP padrão 192.168.4.1
    IPAddress apIP(192, 168, 4, 1);
    IPAddress gateway(192, 168, 4, 1);
    IPAddress subnet(255, 255, 255, 0);
    WiFi.softAPConfig(apIP, gateway, subnet);

    bool ok = WiFi.softAP(_apSsid.c_str(),
                          _apPass.length() > 0 ? _apPass.c_str() : nullptr);
    _isApMode = true;
    _connectedSsid = _apSsid;

    Serial.println("==========================================");
    Serial.printf("[WIFI] MODO ACCESS POINT INICIADO (%s)\n",
                  ok ? "OK" : "ERRO");
    Serial.printf(" SSID: %s\n", _apSsid.c_str());
    Serial.printf(" Password: %s\n",
                  _apPass.length() > 0 ? _apPass.c_str() : "(Aberta)");
    Serial.printf(" IP: %s\n", WiFi.softAPIP().toString().c_str());
    Serial.println("==========================================");
  }

  bool isAPMode() const { return _isApMode; }
  bool isConnected() const {
    return !_isApMode && (WiFi.status() == WL_CONNECTED);
  }

  String getIPAddress() const {
    if (_isApMode) {
      return WiFi.softAPIP().toString();
    } else if (WiFi.status() == WL_CONNECTED) {
      return WiFi.localIP().toString();
    }
    return "0.0.0.0";
  }

  String getSSID() const {
    if (_isApMode) {
      return _apSsid;
    } else if (WiFi.status() == WL_CONNECTED) {
      return _connectedSsid.length() > 0 ? _connectedSsid : WiFi.SSID();
    }
    return "Desconectado";
  }

  int8_t getRSSI() const {
    if (_isApMode)
      return 0;
    return WiFi.RSSI();
  }

  uint8_t getAPStationCount() const {
    if (!_isApMode)
      return 0;
    return WiFi.softAPgetStationNum();
  }

  String getAPPassword() const { return _apPass; }

  String getPasswordFor(const String &ssid) const {
    for (const auto &n : _networks) {
      if (n.ssid.equalsIgnoreCase(ssid))
        return n.password;
    }
    return "";
  }

  String getConnectedPassword() const {
    if (_isApMode)
      return _apPass;
    return getPasswordFor(_connectedSsid);
  }

private:
  bool _isApMode;
  String _apSsid;
  String _apPass;
  String _connectedSsid;
  std::vector<SavedNetwork> _networks;
  std::vector<ScannedNetwork> _scannedNetworks;
  SDCardManager *_sdCard;

  void syncDefaultWithOrder() {
    for (size_t i = 0; i < _networks.size(); ++i) {
      _networks[i].is_default = (i == 0);
    }
  }

  void normalizeOrderOnLoad() {
    if (_networks.empty())
      return;
    if (!_networks[0].is_default) {
      for (size_t i = 1; i < _networks.size(); ++i) {
        if (_networks[i].is_default) {
          SavedNetwork item = _networks[i];
          _networks.erase(_networks.begin() + i);
          _networks.insert(_networks.begin(), item);
          break;
        }
      }
    }
    syncDefaultWithOrder();
  }

  bool attemptConnection(const String &ssid, const String &pass,
                         uint32_t timeoutMs) {
    // Desligar SoftAP anterior se ativo para libertar o canal de radio do
    // ESP32-C6
    if (WiFi.getMode() == WIFI_AP || WiFi.getMode() == WIFI_AP_STA) {
      WiFi.softAPdisconnect(true);
      delay(60);
    }
    WiFi.mode(WIFI_STA);
    WiFi.setSleep(false);
    WiFi.setMinSecurity(WIFI_AUTH_OPEN);
    WiFi.setAutoReconnect(true);
    WiFi.disconnect(false, true);
    delay(120);

    if (timeoutMs < 12000)
      timeoutMs = 12000;

    Serial.printf("[WIFI] Handshake STA -> SSID='%s' (len=%u, passLen=%u, "
                  "timeout=%lu ms)\n",
                  ssid.c_str(), (unsigned)ssid.length(),
                  (unsigned)pass.length(), (unsigned long)timeoutMs);

    if (pass.length() > 0) {
      WiFi.begin(ssid.c_str(), pass.c_str());
    } else {
      WiFi.begin(ssid.c_str());
    }

    uint32_t start = millis();
    bool retried = false;
    while (WiFi.status() != WL_CONNECTED && (millis() - start < timeoutMs)) {
      delay(250);
      wl_status_t st = WiFi.status();
      Serial.printf(".(%d)", (int)st);
      if (!retried && (millis() - start > 5000) &&
          (st == WL_CONNECT_FAILED || st == WL_DISCONNECTED ||
           st == WL_NO_SSID_AVAIL)) {
        retried = true;
        Serial.printf("\n[WIFI] Retry handshake p/ '%s'...\n", ssid.c_str());
        WiFi.disconnect(false, true);
        delay(150);
        if (pass.length() > 0) {
          WiFi.begin(ssid.c_str(), pass.c_str());
        } else {
          WiFi.begin(ssid.c_str());
        }
      }
    }
    Serial.println();

    if (WiFi.status() == WL_CONNECTED) {
      return true;
    }

    // Interromper a tentativa pendente para libertar o estado do ESP-IDF antes
    // da proxima rede
    WiFi.disconnect(false, true);
    delay(100);
    return false;
  }
};
