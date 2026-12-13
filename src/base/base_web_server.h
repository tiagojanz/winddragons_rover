#pragma once

#include "base_display.h"
#include "base_network.h"
#include "base_version.h"
#include "fleet_manager.h"
#include "lora_protocol.h"
#include "network_config.h"
#include "qrcode_helper.h"
#include "sd_card_manager.h"
#include "web_console.h"
#include "wifi_config_manager.h"
#include <Arduino.h>
#include <ArduinoJson.h>
#include <Preferences.h>
#include <Update.h>
#include <WebServer.h>
#include <errno.h>
#include <esp_mac.h>
#include <esp_task_wdt.h>
#include <lwip/sockets.h>
#undef read
#undef write
#undef close
#undef connect
#undef send
#undef recv
#undef select
#undef bind
#undef listen
#undef accept

struct BaseLoraDiagnostics {
  bool hwReady = false;
  bool isPolling = true;
  uint32_t txPolls = 0;
  uint32_t rxTelems = 0;
  uint32_t lastRxSecAgo = 999999;
  float rssi = 0.0f;
  float snr = 0.0f;
};

class BaseWebServer {
public:
  BaseWebServer(WiFiConfigManager &wifiMgr, FleetManager &fleet,
                SDCardManager *sdCard = nullptr, BaseNetwork *network = nullptr)
      : _server(80), _wifi(wifiMgr), _fleet(fleet), _sd(sdCard),
        _network(network), _webControlActive(false), _webControlBurstCount(0),
        _webThrottle(0), _webRudder(0), _webAnchorJog(0),
        _webTargetRoverId(0), _lastWebControlTime(0), _isBusy(false),
        _uploadSuccess(false), _uploadCurrentPath(""), _display(nullptr) {}

  String getMacAddress() {
    String mac = WiFi.macAddress();
    if (mac.isEmpty() || mac == "00:00:00:00:00:00") {
      uint8_t baseMac[6];
      esp_read_mac(baseMac, ESP_MAC_WIFI_STA);
      char macStr[18];
      snprintf(macStr, sizeof(macStr), "%02X:%02X:%02X:%02X:%02X:%02X",
               baseMac[0], baseMac[1], baseMac[2], baseMac[3], baseMac[4],
               baseMac[5]);
      mac = String(macStr);
    }
    return mac;
  }

  void begin() {
    setupRoutes();
    _server.begin();
    _server.enableDelay(false);
    Serial.println("[BASE HTTP] Servidor Web ativo na porta 80");
  }

  void abortActiveClient() {
    WiFiClient c = _server.client();
    if (c) {
      c.stop();
    }
    _isBusy = false;
  }

  void handleClient() {
    bool staDown = (!_wifi.isAPMode() && WiFi.status() != WL_CONNECTED);
    if (staDown) {
      WiFiClient c = _server.client();
      if (c) {
        c.stop();
        _server.handleClient();
      }
    } else {
      _server.handleClient();
    }

    // Timeout de seguranca para jog manual do guincho via web (2 segundos sem
    // novo comando -> parar jog)
    if (_webControlActive && (millis() - _lastWebControlTime > 2000)) {
      if (_webAnchorJog != 0) {
        _webAnchorJog = 0;
        _webControlBurstCount = 3;
      } else if (_webControlBurstCount == 0) {
        _webControlActive = false;
      }
    }

    // Timeout de seguranca para OTA do C6 (35 segundos sem progresso ->
    // cancelar estado e restaurar ecrã)
    bool isOtaInProgress =
        (_c6OtaState != "IDLE" && _c6OtaState != "SUCCESS" &&
         _c6OtaState != "ERROR" && _c6OtaState != "FAIL_TIMEOUT" &&
         strncmp(_c6OtaState.c_str(), "FAIL", 4) != 0);
    if (isOtaInProgress && _c6OtaTimestamp > 0 &&
        (millis() - _c6OtaTimestamp > 35000)) {
      Serial.println("[BASE OTA C6] Timeout: Sem resposta do Coprocessador C6 "
                     "por 35s. A restaurar operacao normal.");
      _c6OtaState = "FAIL_TIMEOUT";
      _c6OtaDetail =
          "Timeout: Coprocessador C6 nao respondeu (desligado ou inacessivel)";
      _c6OtaTimestamp = 0;
      if (_display) {
        _display->showOtaScreen("COPROCESSADOR C6", "ERRO: TIMEOUT C6", 0,
                                "C6 nao respondeu. Ecra restaurado.", UI_RED);
      }
      _otaAutoClearMs = millis() + 3000;
    }

    if (_otaAutoClearMs > 0 && millis() >= _otaAutoClearMs) {
      _otaAutoClearMs = 0;
      _isBusy = false;
      if (_display)
        _display->setOtaActive(false);
      _c6OtaState = "IDLE";
    }

    if (_restartScheduled > 0 && millis() >= _restartScheduled) {
      _restartScheduled = 0;
      delay(300);
      ESP.restart();
    }
  }

  typedef std::function<void(const char *)> CommandQueueCallback;
  void setCommandQueueCallback(CommandQueueCallback cb) {
    _commandQueueCb = cb;
  }

  void setC6OtaStatus(const char *status) {
    if (!status)
      return;
    _c6OtaTimestamp = millis();
    Serial.printf("[BASE HTTP] C6 OTA Estado: %s\n", status);

    if (strncmp(status, "PROGRESS:", 9) == 0) {
      int pct = atoi(status + 9);
      _c6OtaProgress = pct;
      _c6OtaState = "FLASHING";
      char detail[48];
      snprintf(detail, sizeof(detail), "A gravar Flash C6 (%d%%)...", pct);
      _c6OtaDetail = String(detail);
      if (_display) {
        _display->showOtaScreen("COPROCESSADOR C6", "PASSO 1/2: A GRAVAR FLASH",
                                pct, detail, UI_BLUE);
      }
    } else if (strcmp(status, "STARTING") == 0) {
      _c6OtaState = "STARTING";
      _c6OtaProgress = 20;
      _c6OtaDetail = "C6 a inicializar modo OTA...";
      if (_display) {
        _display->showOtaScreen("COPROCESSADOR C6", "PASSO 1/2: PREPARACAO C6",
                                20, _c6OtaDetail.c_str(), UI_MAGENTA);
      }
    } else if (strcmp(status, "WIFI_CONNECTING") == 0) {
      _c6OtaState = "WIFI_CONNECTING";
      _c6OtaProgress = 25;
      _c6OtaDetail = "C6 a ligar ao WiFi...";
      if (_display) {
        _display->showOtaScreen("COPROCESSADOR C6", "PASSO 1/2: LIGAR AO WIFI",
                                25, _c6OtaDetail.c_str(), UI_ORANGE);
      }
    } else if (strcmp(status, "DOWNLOADING") == 0 ||
               strcmp(status, "FLASH_START") == 0) {
      _c6OtaState = "DOWNLOADING";
      _c6OtaProgress = 30;
      _c6OtaDetail = "C6 a descarregar e a gravar Flash...";
      if (_display) {
        _display->showOtaScreen("COPROCESSADOR C6", "PASSO 1/2: A DESCARREGAR",
                                30, _c6OtaDetail.c_str(), UI_CYAN);
      }
    } else if (strcmp(status, "SUCCESS") == 0) {
      _c6OtaState = "SUCCESS";
      _c6OtaProgress = 100;
      _c6OtaDetail = "Coprocessador C6 atualizado com 100% de sucesso!";
      if (_display) {
        _display->showOtaScreen("COPROCESSADOR C6", "PASSO 1/2: SUCESSO!", 100,
                                "C6 OK! A aguardar Master Lafvin...", UI_GREEN);
      }
    } else if (strncmp(status, "FAIL", 4) == 0) {
      _c6OtaState = String(status);
      _c6OtaDetail = "Falha na gravacao do Coprocessador C6";
      if (_display) {
        _display->showOtaScreen("COPROCESSADOR C6", "PASSO 1/2: FALHA NO C6", 0,
                                status, UI_RED);
      }
      _otaAutoClearMs = millis() + 4000;
    } else {
      _c6OtaState = String(status);
      if (_display) {
        _display->showOtaScreen("COPROCESSADOR C6", "PASSO 1/2: ESTADO",
                                _c6OtaProgress, status, UI_CYAN);
      }
    }
  }

  void setC6Version(const char *ver) {
    if (ver && strlen(ver) > 0) {
      _c6Version = String(ver);
    }
  }

  String getC6Version() const { return _c6Version; }

  void setSD(SDCardManager *sd) { _sd = sd; }
  void setDisplay(BaseDisplay *display) { _display = display; }
  void setCurrentNavModePtr(uint8_t *ptr) { _currentNavModePtr = ptr; }
  void setLoraReadyPtr(bool *ready) { _loraReady = ready; }
  void setLoraDiagnosticsPtr(const BaseLoraDiagnostics *diag) {
    _loraDiag = diag;
  }
  bool isBusy() const { return _isBusy; }
  bool isWebControlActive() const { return _webControlActive; }
  bool consumeWebControlBurst() {
    if (_webControlBurstCount > 0) {
      _webControlBurstCount--;
      if (_webControlBurstCount == 0 && _webAnchorJog == 0) {
        _webControlActive = false;
      }
      return true;
    }
    return (_webAnchorJog != 0);
  }
  void clearWebControl() {
    _webThrottle = 0;
    _webRudder = 0;
    _webAnchorJog = 0;
    _webTargetRoverId = 0;
    _webControlBurstCount = 0;
    _webControlActive = false;
  }
  uint8_t getWebTargetRoverId() const { return _webTargetRoverId; }
  int8_t getWebThrottle() const { return _webThrottle; }
  int8_t getWebRudder() const { return _webRudder; }
  int8_t getWebAnchorJog() const { return _webAnchorJog; }

private:
  WebServer _server;
  WiFiConfigManager &_wifi;
  FleetManager &_fleet;
  SDCardManager *_sd;
  BaseNetwork *_network;
  BaseDisplay *_display;
  uint8_t *_currentNavModePtr = nullptr;
  bool *_loraReady = nullptr;
  const BaseLoraDiagnostics *_loraDiag = nullptr;

  bool _webControlActive;
  uint8_t _webControlBurstCount;
  int8_t _webThrottle;
  int8_t _webRudder;
  int8_t _webAnchorJog;
  uint8_t _webTargetRoverId;
  uint32_t _lastWebControlTime;

  File _uploadFile;
  bool _isBusy;
  bool _uploadSuccess;
  String _uploadCurrentPath;

  CommandQueueCallback _commandQueueCb = nullptr;
  String _c6Version = "Desconhecido";
  String _c6OtaState = "IDLE";
  String _c6OtaDetail = "";
  uint8_t _c6OtaProgress = 0;
  uint32_t _c6OtaTimestamp = 0;
  uint32_t _otaAutoClearMs = 0;
  size_t _lafvinOtaBytes = 0;
  uint32_t _restartScheduled = 0;

  bool writeClientBounded(WiFiClient &client, const uint8_t *data, size_t len,
                          uint32_t stallTimeoutMs = 800) {
    int sock = client.fd();
    if (sock < 0 || !client.connected()) {
      return false;
    }
    size_t sent = 0;
    uint32_t lastProgressMs = millis();
    while (sent < len) {
      if (!client.connected() ||
          (!_wifi.isAPMode() && WiFi.status() != WL_CONNECTED)) {
        client.stop();
        return false;
      }
      if ((uint32_t)(millis() - lastProgressMs) >= stallTimeoutMs) {
        client.stop();
        return false;
      }
      fd_set wfds;
      FD_ZERO(&wfds);
      FD_SET(sock, &wfds);
      struct timeval tv = {0, 50000};
      int sel = lwip_select(sock + 1, nullptr, &wfds, nullptr, &tv);
      if (sel < 0) {
        client.stop();
        return false;
      }
      if (sel > 0 && FD_ISSET(sock, &wfds)) {
        ssize_t w = lwip_send(sock, data + sent, len - sent, MSG_DONTWAIT);
        if (w > 0) {
          sent += (size_t)w;
          lastProgressMs = millis();
        } else if (w < 0 && errno != EAGAIN && errno != EWOULDBLOCK) {
          client.stop();
          return false;
        }
      }
      esp_task_wdt_reset();
      yield();
    }
    return true;
  }

  bool streamFileBounded(File &f, size_t fileSize, uint32_t maxDurationMs = 6000,
                         uint32_t stallTimeoutMs = 800) {
    WiFiClient client = _server.client();
    client.setNoDelay(true);
    client.setTimeout(1000);
    static uint8_t buf[1024];
    size_t remaining = fileSize;
    uint32_t transferStartMs = millis();
    bool ok = true;
    while (remaining > 0 && client.connected()) {
      if (!_wifi.isAPMode() && WiFi.status() != WL_CONNECTED) {
        client.stop();
        ok = false;
        break;
      }
      if ((uint32_t)(millis() - transferStartMs) > maxDurationMs) {
        client.stop();
        ok = false;
        break;
      }
      size_t toRead = (remaining < sizeof(buf)) ? remaining : sizeof(buf);
      _sd->prepareBus();
      size_t n = f.read(buf, toRead);
      if (n == 0) {
        client.stop();
        ok = false;
        break;
      }
      if (!writeClientBounded(client, buf, n, stallTimeoutMs)) {
        ok = false;
        break;
      }
      remaining -= n;
    }
    return ok;
  }

  bool handleStaticFile(String path = "") {
    if (!_sd || !_sd->isReady())
      return false;

    if (path.isEmpty()) {
      path = _server.uri();
    }
    path = WebServer::urlDecode(path);
    int qIdx = path.indexOf('?');
    if (qIdx != -1) {
      path = path.substring(0, qIdx);
    }
    if (!path.startsWith("/"))
      path = "/" + path;

    if (!_sd->fileExists(path.c_str())) {
      return false;
    }

    _isBusy = true;
    _sd->prepareBus();
    File f = _sd->openFile(path.c_str(), FILE_READ);
    if (!f || f.isDirectory()) {
      if (f)
        f.close();
      digitalWrite(PIN_SD_CS, HIGH);
      _isBusy = false;
      return false;
    }

    String contentType = "application/octet-stream";
    if (path.endsWith(".html") || path.endsWith(".htm"))
      contentType = "text/html; charset=utf-8";
    else if (path.endsWith(".otf"))
      contentType = "font/otf";
    else if (path.endsWith(".ttf"))
      contentType = "font/ttf";
    else if (path.endsWith(".woff"))
      contentType = "font/woff";
    else if (path.endsWith(".woff2"))
      contentType = "font/woff2";
    else if (path.endsWith(".css"))
      contentType = "text/css; charset=utf-8";
    else if (path.endsWith(".js"))
      contentType = "application/javascript; charset=utf-8";
    else if (path.endsWith(".png"))
      contentType = "image/png";
    else if (path.endsWith(".jpg") || path.endsWith(".jpeg"))
      contentType = "image/jpeg";
    else if (path.endsWith(".svg"))
      contentType = "image/svg+xml";
    else if (path.endsWith(".ico"))
      contentType = "image/x-icon";
    else if (path.endsWith(".json"))
      contentType = "application/json";

    _server.sendHeader("Access-Control-Allow-Origin", "*");
    _server.sendHeader("Connection", "close");
    if (path.endsWith(".otf") || path.endsWith(".ttf") ||
        path.endsWith(".woff") || path.endsWith(".woff2")) {
      _server.sendHeader("Cache-Control",
                         "public, max-age=31536000, immutable");
    } else if (path.endsWith(".html") || path.endsWith(".htm") ||
               path.endsWith(".css") || path.endsWith(".js")) {
      _server.sendHeader("Cache-Control",
                         "no-cache, no-store, must-revalidate");
      _server.sendHeader("Pragma", "no-cache");
      _server.sendHeader("Expires", "0");
    }

    size_t fileSize = f.size();
    _server.setContentLength(fileSize);
    _server.send(200, contentType, "");

    streamFileBounded(f, fileSize, 6000, 800);
    f.close();
    digitalWrite(PIN_SD_CS, HIGH);
    _isBusy = false;
    return true;
  }

  bool tryServeSdFile(const String &path) {
    if (!_sd || !_sd->isReady())
      return false;

    // Na Base Station, páginas HTML devem vir estritamente de /www/base/
    if (path.startsWith("/www/") && !path.startsWith("/www/base/") &&
        !path.startsWith("/www/rover/")) {
      String basePath = "/www/base/" + path.substring(5);
      if (_sd->fileExists(basePath.c_str())) {
        return handleStaticFile(basePath);
      }
      // Se for ficheiro HTML (.html), NÃO permitir fallback para /www/ raiz
      // para evitar servir páginas do Rover
      if (path.endsWith(".html") || path.endsWith(".htm")) {
        return false;
      }
    }

    if (!_sd->fileExists(path.c_str())) {
      return false;
    }
    return handleStaticFile(path);
  }

  void setupRoutes() {
    // Rotas principais (Prioridade ao Cartão SD /www/base/... com fallback para
    // /www/... e Flash)
    _server.on("/", [this]() {
      if (_wifi.isAPMode()) {
        if (tryServeSdFile("/www/wifi.html"))
          return;
        handleWifiPage();
      } else {
        if (tryServeSdFile("/www/mission.html") ||
            tryServeSdFile("/www/index.html"))
          return;
        handleMissionPage(); // Na Base Station, a página principal de operação
                             // é a Missão & Regata
      }
    });
    _server.on("/index.html", [this]() {
      if (_wifi.isAPMode()) {
        if (tryServeSdFile("/www/wifi.html"))
          return;
        handleWifiPage();
      } else {
        if (tryServeSdFile("/www/mission.html") ||
            tryServeSdFile("/www/index.html"))
          return;
        handleMissionPage();
      }
    });

    _server.on("/portal", [this]() {
      if (tryServeSdFile("/www/portal.html"))
        return;
      handlePortalPage();
    });
    _server.on("/cloud", [this]() {
      if (tryServeSdFile("/www/portal.html"))
        return;
      handlePortalPage();
    });
    _server.on("/wifi", [this]() {
      if (tryServeSdFile("/www/wifi.html"))
        return;
      handleWifiPage();
    });
    _server.on("/config", [this]() {
      if (tryServeSdFile("/www/config.html"))
        return;
      handleConfigPage();
    });
    _server.on("/settings", [this]() {
      if (tryServeSdFile("/www/config.html"))
        return;
      handleConfigPage();
    });
    _server.on("/gps", [this]() {
      if (_wifi.isAPMode()) {
        _server.sendHeader("Location", "/wifi");
        _server.send(302, "text/plain", "");
        return;
      }
      _server.sendHeader("Location", "/mission#map");
      _server.send(302, "text/plain", "");
    });
    _server.on("/battery", [this]() {
      if (_wifi.isAPMode()) {
        _server.sendHeader("Location", "/wifi");
        _server.send(302, "text/plain", "");
        return;
      }
      _server.sendHeader("Location", "/mission#battery");
      _server.send(302, "text/plain", "");
    });
    _server.on("/control", [this]() {
      if (_wifi.isAPMode()) {
        _server.sendHeader("Location", "/wifi");
        _server.send(302, "text/plain", "");
        return;
      }
      _server.sendHeader("Location", "/mission#control");
      _server.send(302, "text/plain", "");
    });
    _server.on("/mission", [this]() {
      if (_wifi.isAPMode()) {
        _server.sendHeader("Location", "/wifi");
        _server.send(302, "text/plain", "");
        return;
      }
      if (tryServeSdFile("/www/mission.html") ||
          tryServeSdFile("/www/index.html"))
        return;
      handleMissionPage();
    });
    _server.on("/regata", [this]() {
      if (_wifi.isAPMode()) {
        _server.sendHeader("Location", "/wifi");
        _server.send(302, "text/plain", "");
        return;
      }
      _server.sendHeader("Location", "/mission#setup");
      _server.send(302, "text/plain", "");
    });
    _server.on("/sd", [this]() {
      if (tryServeSdFile("/www/sd.html"))
        return;
      handleSdPage();
    });

    // APIs JSON
    _server.on("/api/status", [this]() { handleApiStatus(); });
    _server.on("/api/lora/status", [this]() {
      JsonDocument doc;
      JsonObject lObj = doc.to<JsonObject>();
      lObj["hw_ready"] =
          _loraDiag ? _loraDiag->hwReady : (_loraReady ? *_loraReady : false);
      lObj["role"] = "base";
      lObj["freq_mhz"] = LORA_FREQUENCY;
      lObj["bw_khz"] = LORA_BANDWIDTH;
      lObj["sf"] = LORA_SPREAD_FACTOR;
      lObj["cr"] = "4/5";
      lObj["power_dbm"] = LORA_OUTPUT_POWER;
      lObj["is_polling"] = _loraDiag ? _loraDiag->isPolling : true;
      lObj["tx_polls"] = _loraDiag ? _loraDiag->txPolls : 0;
      lObj["rx_telemetry"] = _loraDiag ? _loraDiag->rxTelems : 0;
      lObj["last_comm_seconds_ago"] =
          _loraDiag ? _loraDiag->lastRxSecAgo : 999999;
      lObj["rssi"] = _loraDiag ? _loraDiag->rssi : 0.0f;
      lObj["snr"] = _loraDiag ? _loraDiag->snr : 0.0f;
      String res;
      serializeJson(doc, res);
      _server.send(200, "application/json", res);
    });
    _server.on("/api/lora/poll", HTTP_POST, [this]() {
      if (_commandQueueCb) {
        _commandQueueCb("CMD:POLL:255");
        _server.send(200, "application/json",
                     "{\"status\":\"ok\",\"message\":\"Poll transmitido via "
                     "LoRa 433MHz\"}");
      } else {
        _server.send(500, "application/json",
                     "{\"status\":\"error\",\"message\":\"Callback UART "
                     "indisponivel\"}");
      }
    });
    _server.on("/api/scan", [this]() { handleApiScan(); });
    _server.on("/api/wifi/save", [this]() { handleApiWifiSave(); });
    _server.on("/api/wifi/setdefault", [this]() { handleApiWifiSetDefault(); });
    _server.on("/api/wifi/delete", [this]() { handleApiWifiDelete(); });
    _server.on("/api/wifi/connect", [this]() { handleApiWifiConnect(); });
    _server.on("/api/wifi/reconnect", [this]() { handleApiWifiReconnect(); });

    // Gestão de Missão e Lista de Rovers
    _server.on("/api/mission", HTTP_GET, [this]() { handleApiMission(); });
    _server.on("/api/mission/state", HTTP_POST,
               [this]() { handleApiMissionState(); });
    _server.on("/api/mission/rovers", HTTP_POST,
               [this]() { handleApiMissionRovers(); });
    _server.on("/api/mission/rover/remove", HTTP_POST,
               [this]() { handleApiMissionRoverRemove(); });
    _server.on("/api/rover/delete", HTTP_POST,
               [this]() { handleApiMissionRoverRemove(); });
    _server.on("/api/mission/clear", HTTP_POST,
               [this]() { handleApiMissionClear(); });

    // Configuração do Ecrã LCD da Base e LED RGB do Coprocessador C6
    _server.on("/api/display", HTTP_GET, [this]() { handleApiDisplayGet(); });
    _server.on("/api/display", HTTP_POST, [this]() { handleApiDisplayPost(); });
    _server.on("/api/display/brightness",
               [this]() { handleApiDisplayBrightness(); });
    _server.on("/api/control/c6_led", [this]() { handleApiC6LedControl(); });
    _server.on("/api/control/rover_leds",
               [this]() { handleApiRoverLedAnims(); });
    _server.on("/api/portal/config", HTTP_GET,
               [this]() { handleApiPortalConfigGet(); });
    _server.on("/api/portal/config", HTTP_POST,
               [this]() { handleApiPortalConfigPost(); });
    _server.on("/api/portal/last_json", HTTP_GET,
               [this]() { handleApiPortalLastJson(); });

    // Controle de atuadores e comandos
    _server.on("/api/control/actuator", [this]() { handleApiActuator(); });
    _server.on("/api/control/action", [this]() { handleApiAction(); });
    _server.on("/api/rover/target", HTTP_POST, [this]() { handleApiAction(); });
    _server.on("/api/select_rover", [this]() { handleApiSelectRover(); });

    // Zonas Interditas por Maré & Navegação Segura
    _server.on("/api/no-go-zones", HTTP_GET,
               [this]() { handleApiNoGoZones(); });
    _server.on("/api/no-go-zones/sync", HTTP_POST, [this]() {
      _fleet.requestZonesSync();
      if (_network) {
        _network->triggerImmediateSync();
      }
      _server.send(200, "application/json",
                   "{\"status\":\"ok\",\"msg\":\"Sincronizacao de zonas "
                   "solicitada\"}");
    });

    // Gestão do Cartão SD da Base Station
    _server.on("/api/sd/list", [this]() { handleApiSdList(); });
    _server.on("/api/sd/read", [this]() { handleApiSdRead(); });
    _server.on("/api/sd/download", [this]() { handleApiSdDownload(); });
    _server.on("/api/sd/save", [this]() { handleApiSdSave(); });
    _server.on("/api/sd/delete", [this]() { handleApiSdDelete(); });
    _server.on("/api/sd/delete_dir", [this]() { handleApiSdDeleteDir(); });
    _server.on("/api/sd/mkdir", [this]() { handleApiSdMkdir(); });

    // Upload de ficheiros para o SD da Base
    _server.on(
        "/api/sd/upload", HTTP_POST, [this]() { handleApiSdUploadFinish(); },
        [this]() { handleApiSdUploadData(); });

    // Servir binário c6.bin para o Coprocessador C6 via HTTP
    _server.on("/firmware/c6.bin", HTTP_GET, [this]() {
      if (_sd && _sd->isReady() && _sd->fileExists("/firmware/c6.bin")) {
        File f = _sd->openFile("/firmware/c6.bin", FILE_READ);
        if (f) {
          _server.streamFile(f, "application/octet-stream");
          f.close();
          return;
        }
      }
      _server.send(404, "text/plain",
                   "Firmware c6.bin nao encontrado no cartao SD");
    });

    // Endpoints de atualizacao Dual OTA da Base (C6 + Lafvin)
    _server.on(
        "/api/ota/c6", HTTP_POST, [this]() { handleOtaC6UploadFinish(); },
        [this]() { handleOtaC6UploadData(); });
    _server.on("/api/ota/c6/status", HTTP_GET,
               [this]() { handleApiOtaC6Status(); });
    _server.on("/api/ota/cancel", HTTP_ANY, [this]() { handleApiOtaCancel(); });
    _server.on("/api/system/reboot", HTTP_ANY, [this]() {
      _server.send(200, "application/json",
                   "{\"success\":true,\"msg\":\"A reiniciar Base Station em 1 "
                   "segundo...\"}");
      _restartScheduled = millis() + 1000;
    });
    _server.on(
        "/api/ota/lafvin", HTTP_POST, [this]() { handleApiOtaLafvinFinish(); },
        [this]() { handleApiOtaLafvinData(); });

    // Endpoints de Consola e Monitor de Logs em Tempo Real
    _server.on("/api/console", HTTP_GET, [this]() {
      uint32_t since = 0;
      if (_server.hasArg("since")) {
        since = (uint32_t)_server.arg("since").toInt();
      }
      _server.send(200, "application/json", webConsole.getJsonSince(since));
    });
    _server.on("/api/console/send", HTTP_POST, [this]() {
      String cmd = "";
      if (_server.hasArg("cmd")) {
        cmd = _server.arg("cmd");
      } else if (_server.hasArg("plain")) {
        cmd = _server.arg("plain");
      }
      cmd.trim();
      if (cmd.length() > 0) {
        if (cmd.equalsIgnoreCase("CLEAR")) {
          webConsole.clear();
          _server.send(200, "application/json",
                       "{\"status\":\"ok\",\"action\":\"cleared\"}");
          return;
        }
        if (_commandQueueCb) {
          _commandQueueCb(cmd.c_str());
        }
        webConsole.logf("[CONSOLE TX] %s", cmd.c_str());
        _server.send(200, "application/json", "{\"status\":\"ok\"}");
        return;
      }
      _server.send(400, "application/json",
                   "{\"status\":\"error\",\"msg\":\"Missing cmd\"}");
    });
    _server.on("/api/console/clear", HTTP_POST, [this]() {
      webConsole.clear();
      _server.send(200, "application/json", "{\"status\":\"ok\"}");
    });

    // Servir fontes Font Awesome do SD se disponíveis
    _server.on("/system/fonts/Font%20Awesome%206%20Pro-Solid-900.woff2",
               HTTP_GET, [this]() {
                 if (!handleStaticFile(
                         "/system/fonts/Font Awesome 6 Pro-Solid-900.woff2")) {
                   _server.send(404, "text/plain",
                                "Fonte woff2 nao encontrada no SD");
                 }
               });
    _server.on(
        "/system/fonts/Font Awesome 6 Pro-Solid-900.woff2", HTTP_GET, [this]() {
          if (!handleStaticFile(
                  "/system/fonts/Font Awesome 6 Pro-Solid-900.woff2")) {
            _server.send(404, "text/plain", "Fonte woff2 nao encontrada no SD");
          }
        });
    _server.on("/system/fonts/Font%20Awesome%206%20Pro-Solid-900.otf", HTTP_GET,
               [this]() {
                 if (!handleStaticFile(
                         "/system/fonts/Font Awesome 6 Pro-Solid-900.otf")) {
                   _server.send(404, "text/plain",
                                "Fonte otf nao encontrada no SD");
                 }
               });
    _server.on(
        "/system/fonts/Font Awesome 6 Pro-Solid-900.otf", HTTP_GET, [this]() {
          if (!handleStaticFile(
                  "/system/fonts/Font Awesome 6 Pro-Solid-900.otf")) {
            _server.send(404, "text/plain", "Fonte otf nao encontrada no SD");
          }
        });

    _server.onNotFound([this]() {
      if (_server.uri().startsWith("/") && !_server.uri().startsWith("/www/")) {
        if (handleStaticFile("/www/base" + _server.uri())) {
          return;
        }
        // Na raiz /www/ apenas servir ficheiros estáticos (css, js, imagens,
        // fontes), nunca HTML
        String uri = _server.uri();
        if (!uri.endsWith(".html") && !uri.endsWith(".htm")) {
          if (handleStaticFile("/www" + uri)) {
            return;
          }
        }
      }
      if (handleStaticFile(_server.uri())) {
        return;
      }
      // Em modo AP redirecionar para /wifi
      if (_wifi.isAPMode()) {
        _server.sendHeader("Location", "/wifi");
        _server.send(302, "text/plain", "");
      } else {
        _server.send(404, "text/plain", "Pagina nao encontrada");
      }
    });
  }

  // -------------------------------------------------------------
  // CSS & HTML TEMPLATES
  // -------------------------------------------------------------
  String getHtmlHeader(const String &title, const String &activeTab) {
    String html = "<!DOCTYPE html><html lang='pt'><head><meta charset='UTF-8'>";
    html +=
        "<meta name='viewport' content='width=device-width,initial-scale=1'>";
    html += "<title>" + title + " - WindDragons</title>";
    html += "<style>";
    html += ":root{--bg:#0b1329;--card:#16203c;--card-border:#233258;--primary:"
            "#06b6d4;--primary-hover:#0891b2;--text:#f8fafc;--muted:#94a3b8;--"
            "green:#10b981;--yellow:#f59e0b;--red:#ef4444;}";
    html +=
        "*{box-sizing:border-box;margin:0;padding:0;font-family:-apple-system,"
        "BlinkMacSystemFont,'Segoe UI',Roboto,Helvetica,Arial,sans-serif;}";
    html += "body{background:var(--bg);color:var(--text);padding-bottom:40px;"
            "line-height:1.5;}";
    html += ".navbar{background:linear-gradient(135deg,#0e1a38,#162348);border-"
            "bottom:1px solid var(--card-border);padding:14px "
            "20px;display:flex;align-items:center;justify-content:space-"
            "between;flex-wrap:wrap;gap:10px;}";
    html += ".brand{font-size:1.25rem;font-weight:700;color:var(--text);"
            "display:flex;align-items:center;gap:8px;}";
    html += ".brand span{color:var(--primary);}";
    html += ".badge{padding:4px "
            "10px;border-radius:999px;font-size:0.75rem;font-weight:600;text-"
            "transform:uppercase;}";
    html += ".badge-ap{background:#78350f;color:#fde68a;}";
    html += ".badge-sta{background:#064e3b;color:#a7f3d0;}";
    html += ".nav-links{display:flex;gap:8px;background:rgba(0,0,0,0.25);"
            "padding:4px;border-radius:10px;border:1px solid "
            "var(--card-border);overflow-x:auto;}";
    html +=
        ".nav-item{padding:8px "
        "14px;border-radius:8px;color:var(--muted);text-decoration:none;font-"
        "size:0.875rem;font-weight:600;white-space:nowrap;transition:0.2s;}";
    html +=
        ".nav-item:hover{color:var(--text);background:rgba(255,255,255,0.05);}";
    html += ".nav-item.active{background:var(--primary);color:#0f172a;}";
    html += ".container{max-width:960px;margin:24px auto;padding:0 16px;}";
    html += ".card{background:var(--card);border:1px solid "
            "var(--card-border);border-radius:14px;padding:20px;margin-bottom:"
            "20px;box-shadow:0 10px 15px -3px rgba(0,0,0,0.3);}";
    html += ".card-title{font-size:1.1rem;font-weight:700;margin-bottom:14px;"
            "display:flex;align-items:center;justify-content:space-between;"
            "color:var(--text);}";
    html += ".grid-2{display:grid;grid-template-columns:repeat(auto-fit,minmax("
            "280px,1fr));gap:16px;}";
    html += ".grid-4{display:grid;grid-template-columns:repeat(auto-fit,minmax("
            "140px,1fr));gap:12px;}";
    html += ".stat-box{background:rgba(0,0,0,0.2);padding:14px;border-radius:"
            "10px;border:1px solid rgba(255,255,255,0.05);}";
    html += ".stat-label{font-size:0.75rem;color:var(--muted);text-transform:"
            "uppercase;font-weight:600;}";
    html += ".stat-value{font-size:1.35rem;font-weight:700;margin-top:4px;"
            "color:var(--text);}";
    html +=
        ".btn{display:inline-flex;align-items:center;justify-content:center;"
        "padding:10px "
        "18px;border-radius:8px;font-weight:600;font-size:0.875rem;cursor:"
        "pointer;border:none;transition:0.2s;text-decoration:none;gap:6px;}";
    html += ".btn-primary{background:var(--primary);color:#0f172a;}";
    html += ".btn-primary:hover{background:var(--primary-hover);}";
    html += ".btn-danger{background:var(--red);color:#fff;}";
    html += ".btn-secondary{background:#334155;color:#fff;}";
    html += ".btn-secondary:hover{background:#475569;}";
    html += ".btn-group{display:flex;gap:8px;flex-wrap:wrap;}";
    html += "table{width:100%;border-collapse:collapse;margin-top:10px;}";
    html += "th,td{padding:10px 12px;text-align:left;border-bottom:1px solid "
            "var(--card-border);font-size:0.875rem;}";
    html += "th{color:var(--muted);font-weight:600;}";
    html += "input,select{width:100%;padding:10px "
            "12px;background:#0f172a;border:1px solid "
            "var(--card-border);color:#fff;border-radius:8px;margin-top:6px;"
            "font-size:0.9rem;}";
    html += ".form-group{margin-bottom:14px;}";
    html += ".progress-bg{width:100%;height:16px;background:#0f172a;border-"
            "radius:8px;overflow:hidden;margin-top:8px;}";
    html += ".progress-bar{height:100%;transition:width 0.3s;}";
    html += ".slider{width:100%;-webkit-appearance:none;height:10px;background:"
            "#0f172a;border-radius:5px;outline:none;}";
    html += ".slider::-webkit-slider-thumb{-webkit-appearance:none;width:24px;"
            "height:24px;border-radius:50%;background:var(--primary);cursor:"
            "pointer;}";
    html += "</style></head><body>";

    // Navbar
    html += "<header class='navbar'>";
    html += "<div class='brand'>🌊 WindDragons <span>Base Station</span></div>";
    html += "<div class='nav-links'>";
    if (_wifi.isAPMode()) {
      html += "<a href='/wifi' class='nav-item " +
              String(activeTab == "wifi" ? "active" : "") +
              "'>Configuração WiFi (Modo AP)</a>";
      html += "<a href='/portal' class='nav-item " +
              String(activeTab == "portal" ? "active" : "") + "'>☁️ Portal</a>";
      html += "<a href='/config' class='nav-item " +
              String(activeTab == "config" ? "active" : "") +
              "'>⚙️ Configuração</a>";
      html += "<a href='/mission' class='nav-item " +
              String(activeTab == "mission" ? "active" : "") +
              "'>🏁 Missão</a>";
    } else {
      html += "<a href='/mission' class='nav-item " +
              String(activeTab == "mission" ? "active" : "") +
              "'>🏁 Missão</a>";
      html += "<a href='/portal' class='nav-item " +
              String(activeTab == "portal" ? "active" : "") + "'>☁️ Portal</a>";
      html += "<a href='/config' class='nav-item " +
              String(activeTab == "config" ? "active" : "") +
              "'>⚙️ Configuração</a>";
      html += "<a href='/wifi' class='nav-item " +
              String(activeTab == "wifi" ? "active" : "") + "'>📡 WiFi</a>";
      html += "<a href='/sd' class='nav-item " +
              String(activeTab == "sd" ? "active" : "") + "'>💾 Cartão SD</a>";
    }
    html += "</div>";
    html += "<div style='display:flex;align-items:center;gap:8px;'>";
    String opColor = "#64748b";
    if (_fleet.getOperationState() == BASE_OP_WAITING_ROVERS)
      opColor = "#f59e0b";
    else if (_fleet.getOperationState() == BASE_OP_IDLE)
      opColor = "#06b6d4";
    else if (_fleet.getOperationState() == BASE_OP_GO)
      opColor = "#10b981";
    html += "<span class='badge' style='background:" + opColor +
            ";color:#fff;' title='" + String(_fleet.getOperationStateDesc()) +
            "'>● " + String(_fleet.getOperationStateStr()) + "</span>";

    if (_wifi.isAPMode()) {
      html += "<span class='badge badge-ap'>MODO AP: " + _wifi.getSSID() +
              "</span>";
    } else {
      html += "<span class='badge badge-sta'>WIFI: " + _wifi.getIPAddress() +
              "</span>";
    }
    html += "</div></header><main class='container'>";
    return html;
  }

  String getHtmlFooter() {
    return "</main><footer "
           "style='text-align:center;color:var(--muted);font-size:0.75rem;"
           "margin-top:20px;'>WindDragons Telemetry System &copy; "
           "2026</footer></body></html>";
  }

  // -------------------------------------------------------------
  // PÁGINA 1: CONFIGURAÇÃO DE WIFI
  // -------------------------------------------------------------
  void handleWifiPage() {
    String html = getHtmlHeader("Configuração WiFi", "wifi");

    String mac = getMacAddress();
    String qrSvg = generateQrCodeSvg(mac.c_str(), 140);

    // Card 1: Estado Atual da Conexão & Identificação com QR Code
    html += "<div class='card'>";
    html += "<div class='card-title'><span>Estado da Ligação de Rede & "
            "Identificação</span><span class='badge' "
            "style='background:#065f46;color:#6ee7b7;'>● QR Code "
            "Ativo</span></div>";
    html += "<div "
            "style='display:flex;align-items:center;gap:24px;flex-wrap:wrap;"
            "margin-bottom:16px;'>";
    html += "<div style='text-align:center;'>";
    html += qrSvg;
    html += "<div "
            "style='font-size:0.75rem;color:var(--muted);margin-top:6px;'>"
            "Digitalizar MAC</div>";
    html += "</div>";
    html += "<div style='flex:1;min-width:240px;'>";
    html += "<div class='grid-2'>";
    html += "<div class='stat-box'><div class='stat-label'>ID Único / MAC "
            "Hardware (Portal)</div><div class='stat-value' "
            "style='color:var(--primary);font-family:monospace;font-size:1."
            "15rem;word-break:break-all;'>" +
            mac + "</div></div>";
    html += "<div class='stat-box'><div class='stat-label'>Nome da Estação "
            "Base</div><div class='stat-value' style='color:var(--yellow);'>" +
            String(_fleet.getStationName()) + "</div></div>";
    html += "<div class='stat-box'><div class='stat-label'>Modo de "
            "Operação</div><div class='stat-value' style='color:" +
            String(_wifi.isAPMode() ? "var(--yellow)" : "var(--green)") + "'>";
    html +=
        _wifi.isAPMode() ? "Ponto de Acesso (AP)" : "Conectado à Rede (STA)";
    html += "</div></div>";
    html += "<div class='stat-box'><div class='stat-label'>Endereço "
            "IP</div><div class='stat-value' style='color:var(--primary);'>" +
            _wifi.getIPAddress() + "</div></div>";
    html += "</div></div></div>";
    html += "<div class='grid-2'>";
    html +=
        "<div class='stat-box'><div class='stat-label'>SSID Ativo</div><div "
        "class='stat-value' style='word-break:break-all;'>" +
        _wifi.getSSID() + "</div></div>";
    html += "<div class='stat-box'><div class='stat-label'>" +
            String(_wifi.isAPMode() ? "Dispositivos Conectados"
                                    : "Sinal WiFi (RSSI)") +
            "</div>";
    html += "<div class='stat-value'>" +
            String(_wifi.isAPMode() ? String(_wifi.getAPStationCount())
                                    : String(_wifi.getRSSI()) + " dBm") +
            "</div></div>";
    html += "</div>";

    if (_wifi.isAPMode()) {
      html +=
          "<div "
          "style='margin-top:16px;padding:12px;background:#451a03;border-left:"
          "4px solid var(--yellow);border-radius:6px;font-size:0.875rem;'>";
      html += "<strong>Modo Ponto de Acesso:</strong> Conecte-se à rede WiFi "
              "gerada pela Base e configure abaixo a sua rede de casa/porto "
              "com marcação de Default.";
      html += "</div>";
    }
    html += "</div>";

    // Card 2: Lista de Redes Guardadas
    html += "<div class='card'>";
    html += "<div class='card-title'><span>Redes WiFi Guardadas</span> <span "
            "style='font-size:0.8rem;color:var(--muted);'>Persistência "
            "NVS</span></div>";
    const auto &nets = _wifi.getNetworks();
    if (nets.empty()) {
      html += "<p style='color:var(--muted);font-size:0.875rem;'>Nenhuma rede "
              "guardada no momento.</p>";
    } else {
      html += "<table><thead><tr><th>SSID</th><th>Estado</th><th>Ações</th></"
              "tr></thead><tbody>";
      for (const auto &n : nets) {
        bool isCurrent =
            _wifi.isConnected() && _wifi.getSSID().equalsIgnoreCase(n.ssid);
        html += "<tr><td><strong>" + n.ssid + "</strong></td>";
        html += "<td>";
        if (isCurrent) {
          html += "<span class='badge' "
                  "style='background:#059669;color:#fff;margin-right:4px;'>● "
                  "LIGADA</span> ";
        }
        if (n.is_default) {
          html += "<span class='badge' "
                  "style='background:#065f46;color:#6ee7b7;'>★ PADRÃO</span>";
        } else if (!isCurrent) {
          html +=
              "<span "
              "style='color:var(--muted);font-size:0.8rem;'>Secundária</span>";
        }
        html += "</td>";
        html += "<td><div class='btn-group'>";
        if (isCurrent) {
          html += "<button disabled class='btn' style='padding:6px "
                  "10px;background:#334155;color:#94a3b8;cursor:default;'>"
                  "Ativa</button>";
        } else {
          html += "<button onclick='connectNetwork(\"" + n.ssid +
                  "\")' class='btn btn-primary' style='padding:6px "
                  "10px;background:#2563eb;'>Ligar</button>";
        }
        if (!n.is_default) {
          html += "<button onclick='setDefault(\"" + n.ssid +
                  "\")' class='btn btn-secondary' style='padding:6px "
                  "10px;'>Definir Padrão</button>";
        }
        html += "<button onclick='deleteNetwork(\"" + n.ssid +
                "\")' class='btn btn-danger' style='padding:6px "
                "10px;'>Eliminar</button>";
        html += "</div></td></tr>";
      }
      html += "</tbody></table>";
    }
    html += "</div>";

    // Card 3: Adicionar / Atualizar Rede
    html += "<div class='card'>";
    html += "<div class='card-title'>Adicionar Nova Ligação WiFi</div>";
    html += "<form id='wifiForm' onsubmit='saveWifi(event)'>";
    html += "<div class='form-group'><label class='stat-label'>Nome da Rede "
            "(SSID):</label><input type='text' id='ssid' name='ssid' required "
            "placeholder='ex: MeuRoteador'></div>";
    html += "<div class='form-group'><label class='stat-label'>Palavra-passe "
            "(Password):</label><input type='password' id='pass' name='pass' "
            "placeholder='Password da rede WiFi'></div>";
    html +=
        "<div class='form-group' "
        "style='display:flex;align-items:center;gap:10px;margin-top:10px;'>";
    html += "<input type='checkbox' id='is_default' name='is_default' "
            "style='width:auto;margin:0;'>";
    html += "<label for='is_default' "
            "style='cursor:pointer;font-size:0.875rem;'>Marcar esta rede como "
            "<strong>Padrão (Default)</strong> no arranque</label>";
    html += "</div>";
    html += "<div class='btn-group' style='margin-top:14px;'>";
    html += "<button type='submit' class='btn btn-primary'>Guardar "
            "Ligação</button>";
    html += "<button type='button' onclick='scanNetworks()' class='btn "
            "btn-secondary'>Procurar Redes Próximas</button>";
    if (_wifi.isAPMode()) {
      html += "<button type='button' onclick='reconnectSTA()' class='btn' "
              "style='background:var(--green);color:#fff;'>Tentar Ligar e Sair "
              "do AP</button>";
    }
    html += "</div></form>";
    html += "<div id='scanResults' style='margin-top:16px;'></div>";
    html += "</div>";

    // Script interativo WiFi
    html += "<script>";
    html += "function saveWifi(e){e.preventDefault();const "
            "s=document.getElementById('ssid').value;const "
            "p=document.getElementById('pass').value;const "
            "d=document.getElementById('is_default').checked;";
    html += "fetch('/api/wifi/"
            "save',{method:'POST',headers:{'Content-Type':'application/"
            "json'},body:JSON.stringify({ssid:s,password:p,is_default:d})})";
    html +=
        ".then(r=>r.json()).then(res=>{alert(res.msg);location.reload();});}";
    html +=
        "function connectNetwork(s){if(confirm('Ligar à rede WiFi \"'+s+'\" "
        "agora?')){fetch('/api/wifi/"
        "connect',{method:'POST',headers:{'Content-Type':'application/"
        "json'},body:JSON.stringify({ssid:s})}).then(r=>r.json()).then(res=>{"
        "alert(res.msg||('A ligar à rede "
        "'+s+'...'));setTimeout(()=>location.reload(),6000);}).catch(()=>{"
        "alert('Comando enviado. A recarregar em 6 "
        "segundos...');setTimeout(()=>location.reload(),6000);});}}";
    html +=
        "function "
        "setDefault(s){fetch('/api/wifi/"
        "setdefault',{method:'POST',headers:{'Content-Type':'application/"
        "json'},body:JSON.stringify({ssid:s})}).then(()=>location.reload());}";
    html +=
        "function deleteNetwork(s){if(confirm('Eliminar rede "
        "'+s+'?')){fetch('/api/wifi/"
        "delete',{method:'POST',headers:{'Content-Type':'application/"
        "json'},body:JSON.stringify({ssid:s})}).then(()=>location.reload());}}";
    html += "function reconnectSTA(){if(confirm('Reiniciar o WiFi para "
            "conectar à rede "
            "padrão?')){fetch('/api/wifi/"
            "reconnect',{method:'POST'}).then(r=>r.json()).then(res=>{alert("
            "res.msg);setTimeout(()=>location.reload(),5000);});}}";
    html += "function scanNetworks(){const "
            "d=document.getElementById('scanResults');d.innerHTML='<p "
            "style=\"color:var(--primary);\">A pesquisar redes WiFi ao "
            "alcance...</p>';";
    html += "fetch('/api/"
            "scan').then(r=>r.json()).then(list=>{if(!list||!list.length){d."
            "innerHTML='<p>Nenhuma rede encontrada.</p>';return;}";
    html += "let "
            "h='<table><thead><tr><th>SSID</th><th>Sinal</th><th>Segurança</"
            "th><th>Ação</th></tr></thead><tbody>';";
    html +=
        "list.forEach(item=>{h+='<tr><td><strong>'+item.ssid+'</strong></"
        "td><td>'+item.rssi+' "
        "dBm</td><td>'+(item.secure?'Protegida':'Aberta')+'</td><td><button "
        "onclick=\"document.getElementById(\\'ssid\\').value=\\''+item.ssid+'"
        "\\';document.getElementById(\\'pass\\').focus();\" class=\"btn "
        "btn-secondary\" style=\"padding:4px "
        "8px;\">Selecionar</button></td></tr>';});";
    html += "h+='</tbody></table>';d.innerHTML=h;});}";
    html += "</script>";

    html += getHtmlFooter();
    _server.send(200, "text/html", html);
  }

  // -------------------------------------------------------------
  // PÁGINA: CONFIGURAÇÃO DA BASE STATION (LCD, VERSÕES & OTA)
  // -------------------------------------------------------------
  void handleConfigPage() {
    String html = getHtmlHeader("Configuração", "config");

    // Card 1: Brilho do Ecrã LCD (Display LCD ST7789)
    uint8_t curBright = _display ? _display->getBrightness() : 85;
    html += "<div class='card'>";
    html += "<div class='card-title'><span><i class='fa-solid fa-sun'></i> "
            "Brilho do Ecrã (Display LCD ST7789)</span><span "
            "id='brightValBadge' class='badge' "
            "style='background:#1e293b;color:var(--primary);font-size:0.9rem;"
            "font-weight:700;'>" +
            String(curBright) + "%</span></div>";
    html += "<p "
            "style='color:var(--muted);font-size:0.875rem;margin-bottom:16px;'>"
            "Ajuste o brilho da retroiluminação por PWM (LEDC GPIO 22). Ao "
            "mover o cursor, o ecrã atualiza em tempo real.</p>";
    html += "<div "
            "style='background:rgba(0,0,0,0.25);padding:18px;border-radius:"
            "12px;border:1px solid var(--card-border);'>";
    html += "<div "
            "style='display:flex;align-items:center;justify-content:space-"
            "between;margin-bottom:10px;'>";
    html += "<span style='font-size:0.85rem;color:var(--muted);'><i "
            "class='fa-solid fa-moon'></i> 5% Mínimo</span>";
    html += "<span id='brightDisplayVal' "
            "style='font-size:1.8rem;font-weight:700;color:var(--primary);'>" +
            String(curBright) + "%</span>";
    html += "<span style='font-size:0.85rem;color:var(--muted);'><i "
            "class='fa-solid fa-sun'></i> 100% Máximo</span>";
    html += "</div>";
    html += "<input type='range' id='cfg_bright' min='5' max='100' step='1' "
            "value='" +
            String(curBright) +
            "' class='slider' oninput='onBrightSlide(this.value)' "
            "onchange='onBrightChange(this.value)'>";
    html +=
        "<div style='display:flex;gap:8px;margin-top:16px;flex-wrap:wrap;'>";
    html += "<button type='button' onclick='setPreset(25)' class='btn "
            "btn-secondary' style='padding:6px 12px;font-size:0.8rem;'><i "
            "class='fa-solid fa-moon'></i> 25% (Poupança)</button>";
    html += "<button type='button' onclick='setPreset(50)' class='btn "
            "btn-secondary' style='padding:6px 12px;font-size:0.8rem;'><i "
            "class='fa-solid fa-cloud-sun'></i> 50% (Normal)</button>";
    html += "<button type='button' onclick='setPreset(75)' class='btn "
            "btn-secondary' style='padding:6px 12px;font-size:0.8rem;'><i "
            "class='fa-solid fa-sun'></i> 75% (Dia)</button>";
    html += "<button type='button' onclick='setPreset(100)' class='btn "
            "btn-secondary' style='padding:6px 12px;font-size:0.8rem;'><i "
            "class='fa-solid fa-bolt'></i> 100% (Sol Máximo)</button>";
    html += "</div></div></div>";

    // Card 3B: Controlo de Cor por Modo e Intensidade do LED RGB do
    // Coprocessador C6
    uint8_t curC6LedBright = _fleet.getC6LedBrightness();
    html += "<div class='card' id='baseC6LedConfigCard'>";
    html += "<div class='card-title'><span><i class='fa-solid fa-lightbulb' "
            "style='color:#38bdf8;'></i> LED RGB do Coprocessador C6 — Cor por "
            "Modo &amp; Intensidade</span>";
    html += "<span id='c6LedBrightBadge' class='badge' "
            "style='background:#1e293b;color:#38bdf8;font-size:0.9rem;font-"
            "weight:700;'>" +
            String(curC6LedBright) + "%</span></div>";
    html += "<p "
            "style='color:var(--muted);font-size:0.875rem;margin-bottom:16px;'>"
            "Personalize a intensidade global (0% a 100%) e a cor do LED RGB "
            "endereçável do Coprocessador ESP32-C6 (GPIO 8) e do Master para "
            "cada estado operacional da Estação Base.</p>";

    html += "<div "
            "style='background:rgba(0,0,0,0.25);padding:18px;border-radius:"
            "12px;border:1px solid var(--card-border);margin-bottom:16px;'>";
    html += "<div "
            "style='display:flex;align-items:center;justify-content:space-"
            "between;margin-bottom:10px;'>";
    html += "<span style='font-size:0.85rem;color:var(--muted);'><i "
            "class='fa-solid fa-power-off'></i> 0% Desligado</span>";
    html += "<span id='c6LedBrightDisplayVal' "
            "style='font-size:1.75rem;font-weight:700;color:#38bdf8;'>" +
            String(curC6LedBright) + "%</span>";
    html += "<span style='font-size:0.85rem;color:var(--muted);'><i "
            "class='fa-solid fa-sun'></i> 100% Máximo</span>";
    html += "</div>";
    html += "<input type='range' id='cfg_c6_led_bright' min='0' max='100' "
            "step='1' value='" +
            String(curC6LedBright) +
            "' class='slider' style='accent-color:#38bdf8;' "
            "oninput='onC6LedBrightSlide(this.value)' "
            "onchange='onC6LedBrightChange(this.value)'>";
    html +=
        "<div style='display:flex;gap:8px;margin-top:14px;flex-wrap:wrap;'>";
    html += "<button type='button' onclick='setC6LedBrightPreset(0)' "
            "class='btn btn-secondary' style='padding:6px "
            "12px;font-size:0.8rem;'>0% (Off)</button>";
    html += "<button type='button' onclick='setC6LedBrightPreset(25)' "
            "class='btn btn-secondary' style='padding:6px "
            "12px;font-size:0.8rem;'>25% (Noturno)</button>";
    html += "<button type='button' onclick='setC6LedBrightPreset(50)' "
            "class='btn btn-secondary' style='padding:6px "
            "12px;font-size:0.8rem;'>50% (Médio)</button>";
    html += "<button type='button' onclick='setC6LedBrightPreset(80)' "
            "class='btn btn-secondary' style='padding:6px "
            "12px;font-size:0.8rem;'>80% (Padrão)</button>";
    html += "<button type='button' onclick='setC6LedBrightPreset(100)' "
            "class='btn btn-secondary' style='padding:6px "
            "12px;font-size:0.8rem;'>100% (Sol Máximo)</button>";
    html += "</div></div>";

    struct BaseC6ModeUiItem {
      uint8_t idx;
      const char *title;
      const char *desc;
      const char *icon;
    };
    const BaseC6ModeUiItem modeItems[5] = {
        {0, "Storage (Standby)", "Estação em repouso / fora de prova",
         "fa-box-archive"},
        {1, "Waiting Rover List", "Conectada ao Portal à espera de lista",
         "fa-hourglass-half"},
        {2, "Idle (Lista Pronta)", "Frota carregada e pronta para largada",
         "fa-anchor"},
        {3, "Go (Em Missão)", "Regata ativa com polling LoRa em tempo real",
         "fa-rocket"},
        {4, "Erro LoRa / Alerta RF", "Pisca a 2 Hz se o rádio SX1278 falhar",
         "fa-triangle-exclamation"}};

    html += "<div class='grid-2' style='margin-bottom:16px;'>";
    for (int i = 0; i < 5; i++) {
      String hexCol = _fleet.getC6ModeColor(i);
      html += "<div style='background:rgba(15,23,42,0.65);padding:12px "
              "14px;border-radius:10px;border:1px solid "
              "var(--card-border);display:flex;align-items:center;justify-"
              "content:space-between;gap:10px;'>";
      html += "<div style='min-width:0;flex:1;'>";
      html += "<div "
              "style='font-weight:700;font-size:0.9rem;color:var(--text);"
              "display:flex;align-items:center;gap:6px;'>";
      html += "<span id='c6ModeDot_" + String(i) +
              "' "
              "style='display:inline-block;width:10px;height:10px;border-"
              "radius:50%;background:" +
              hexCol + ";box-shadow:0 0 8px " + hexCol + ";'></span>";
      html += "<i class='fa-solid " + String(modeItems[i].icon) +
              "' style='color:var(--muted);font-size:0.8rem;'></i> " +
              String(modeItems[i].title);
      html += "</div>";
      html +=
          "<div style='font-size:0.75rem;color:var(--muted);margin-top:2px;'>" +
          String(modeItems[i].desc) + "</div>";
      html += "</div>";
      html += "<div style='display:flex;align-items:center;gap:6px;'>";
      html +=
          "<input type='color' id='c6ModeColor_" + String(i) + "' value='" +
          hexCol + "' onchange='onC6ModeColorPick(" + String(i) +
          ", this.value)' "
          "style='width:42px;height:36px;padding:2px;border-radius:8px;border:"
          "1px solid "
          "var(--card-border);background:#0f172a;cursor:pointer;margin:0;'>";
      html += "<span id='c6ModeHex_" + String(i) +
              "' "
              "style='font-family:monospace;font-size:0.78rem;color:var(--"
              "muted);width:62px;'>" +
              hexCol + "</span>";
      html += "<button type='button' onclick='testC6ModeColor(" + String(i) +
              ")' class='btn btn-secondary' style='padding:6px "
              "10px;font-size:0.75rem;' title='Testar cor durante 3s no LED "
              "físico'><i class='fa-solid fa-eye'></i></button>";
      html += "</div></div>";
    }
    html += "</div>";

    html += "<div "
            "style='display:flex;align-items:center;justify-content:space-"
            "between;flex-wrap:wrap;gap:10px;'>";
    html += "<div style='display:flex;gap:8px;flex-wrap:wrap;'>";
    html += "<button type='button' onclick='saveAllC6LedConfig()' class='btn "
            "btn-primary'><i class='fa-solid fa-floppy-disk'></i> Guardar "
            "Cores &amp; Intensidade</button>";
    html += "<button type='button' onclick='resetC6LedDefaults()' class='btn "
            "btn-secondary'><i class='fa-solid fa-rotate-left'></i> Repor "
            "Cores Padrão</button>";
    html += "</div>";
    html +=
        "<span id='c6LedFeedback' "
        "style='font-size:0.82rem;color:var(--green);font-weight:600;'></span>";
    html += "</div></div>";

    // Card 3b: Definir Animação e Sinalização Náutica nos Rovers por Modo (0..6) via LoRa
    html += "<div class='card' style='border-color:#a855f7;' id='roverLedAnimsCard'>";
    html += "<div class='card-title' style='display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;'>";
    html += "<span><i class='fa-solid fa-wand-magic-sparkles' style='color:#a855f7;'></i> Animação e Sinalização Náutica dos Rovers por Modo (0 a 6) — Controlo Remoto LoRa</span>";
    html += "<span class='badge' style='background:#3b0764;color:#e9d5ff;border:1px solid #7e22ce;'>MULTI-SELEÇÃO &amp; ENVIO LORA</span>";
    html += "</div>";
    html += "<p style='color:var(--muted);font-size:0.85rem;margin-bottom:12px;'>Defina a partir da Estação Base qual a <b>animação náutica</b> (ou <b>combinação de animações</b>) que os Rovers devem executar na fita WS2812B em cada modo de operação (0=IDLE a 6=FAILSAFE). Pode aplicar ao Rover ativo ou transmitir para todos os Rovers da frota.</p>";
    html += "<div style='display:grid;grid-template-columns:repeat(auto-fit,minmax(280px,1fr));gap:10px;margin-bottom:14px;' id='baseRoverLedModeGrid'></div>";
    html += "<div style='display:flex;flex-wrap:wrap;gap:10px;align-items:center;'>";
    html += "<button type='button' onclick='sendRoverLedModeAnims(false)' class='btn btn-primary' style='background:#7e22ce;color:#fff;'><i class='fa-solid fa-satellite-dish'></i> Enviar para Rover Selecionado</button>";
    html += "<button type='button' onclick='sendRoverLedModeAnims(true)' class='btn btn-primary' style='background:#0284c7;color:#fff;'><i class='fa-solid fa-tower-broadcast'></i> Enviar para TODOS os Rovers (Frota)</button>";
    html += "<button type='button' onclick='resetRoverLedModeAnims()' class='btn btn-secondary'><i class='fa-solid fa-rotate-left'></i> Repor Padrão Náutico</button>";
    html += "<span id='roverLedAnimsFeedback' style='font-size:0.82rem;color:var(--green);font-weight:600;'></span>";
    html += "</div></div>";

    // Card 4: Versão das Placas & Atualização de Firmware Over-The-Air (OTA)
    html += "<div class='card' style='border-color:var(--primary);'>";
    html += "<div class='card-title'><span><i class='fa-solid "
            "fa-cloud-arrow-up'></i> Versão das Placas & Atualização "
            "Over-The-Air (OTA)</span><span class='badge' "
            "style='background:#1e293b;color:var(--primary);font-size:0.85rem;"
            "font-weight:700;'>Dual ESP32-C6</span></div>";
    html += "<p "
            "style='color:var(--muted);font-size:0.875rem;margin-bottom:16px;'>"
            "Envie um único pacote <code>base_firmware.zip</code> contendo os "
            "binários de ambos os processadores (ou um ficheiro "
            "<code>.bin</code> individual). A atualização é sequencial e à "
            "prova de falhas: o Coprocessador C6 (LoRa 433MHz) é atualizado "
            "primeiro, seguido pelo Master Lafvin.</p>";

    html += "<div style='display:grid;grid-template-columns:1fr "
            "1fr;gap:12px;margin-bottom:16px;'>";
    html += "<div "
            "style='background:rgba(15,23,42,0.7);padding:14px;border-radius:"
            "8px;border:1px solid var(--card-border);'>";
    html +=
        "<div "
        "style='color:var(--muted);font-size:0.75rem;text-transform:uppercase;"
        "font-weight:600;margin-bottom:4px;'><i class='fa-solid fa-microchip' "
        "style='color:var(--primary);margin-right:6px;'></i>Master Lafvin "
        "(LCD+SD+WiFi)</div>";
    html += "<div id='fwLafvinVer' "
            "style='font-size:1.3rem;font-weight:700;color:var(--green);'>" +
            String(BASE_LAFVIN_VERSION) + "</div>";
    html += "<div "
            "style='color:var(--muted);font-size:0.7rem;margin-top:2px;'>"
            "ST7789 Display, MicroSD, Web & Gestão</div>";
    html += "</div>";
    html += "<div "
            "style='background:rgba(15,23,42,0.7);padding:14px;border-radius:"
            "8px;border:1px solid var(--card-border);'>";
    html += "<div "
            "style='color:var(--muted);font-size:0.75rem;text-transform:"
            "uppercase;font-weight:600;margin-bottom:4px;'><i class='fa-solid "
            "fa-satellite-dish' "
            "style='color:var(--yellow);margin-right:6px;'></i>Coprocessador "
            "C6 (LoRa 433MHz)</div>";
    html += "<div id='fwC6Ver' "
            "style='font-size:1.3rem;font-weight:700;color:var(--yellow);'>" +
            (_c6Version.isEmpty() ? "A detetar..." : _c6Version) + "</div>";
    html +=
        "<div style='color:var(--muted);font-size:0.7rem;margin-top:2px;'>LoRa "
        "SX1278 (Hardware FSPI dedicado)</div>";
    html += "</div></div>";

    // Form OTA fallback
    html += "<form method='POST' action='/api/ota/lafvin' "
            "enctype='multipart/form-data' "
            "style='display:flex;gap:10px;align-items:center;flex-wrap:wrap;'>";
    html += "<input type='file' name='file' accept='.bin' required "
            "style='flex:1;min-width:200px;'>";
    html += "<button type='submit' class='btn btn-primary' onclick='return "
            "confirm(\"Gravar firmware no Master Lafvin agora?\")'><i "
            "class='fa-solid fa-upload'></i> Atualizar Master (.bin)</button>";
    html += "</form>";
    html += "</div>";

    // Script interativo
    html += "<script>";
    html += "let slideTimer=null;";
    html += "function onBrightSlide(v){const "
            "elVal=document.getElementById('brightDisplayVal');if(elVal)elVal."
            "innerText=v+'%';const "
            "elBadge=document.getElementById('brightValBadge');if(elBadge)"
            "elBadge.innerText=v+'%';if(slideTimer)clearTimeout(slideTimer);"
            "slideTimer=setTimeout(()=>{fetch('/api/display/"
            "brightness?val='+v,{method:'POST'}).catch(()=>{});},60);}";
    html += "function "
            "onBrightChange(v){fetch('/api/display/"
            "brightness?val='+v,{method:'POST'}).catch(()=>{});}";
    html += "function setPreset(v){const "
            "el=document.getElementById('cfg_bright');if(el)el.value=v;"
            "onBrightSlide(v);onBrightChange(v);}";
    html += "fetch('/api/display').then(r=>r.json()).then(d=>{const "
            "b=d.screen_brightness??d.brightness??85;const "
            "el=document.getElementById('cfg_bright');if(el)el.value=b;const "
            "elVal=document.getElementById('brightDisplayVal');if(elVal)elVal."
            "innerText=b+'%';const "
            "elBadge=document.getElementById('brightValBadge');if(elBadge)"
            "elBadge.innerText=b+'%';if(d.c6_led_brightness!==undefined){const "
            "cb=d.c6_led_brightness;const "
            "cel=document.getElementById('cfg_c6_led_bright');if(cel)cel.value="
            "cb;const "
            "cval=document.getElementById('c6LedBrightDisplayVal');if(cval)"
            "cval.innerText=cb+'%';const "
            "cbg=document.getElementById('c6LedBrightBadge');if(cbg)cbg."
            "innerText=cb+'%';}if(Array.isArray(d.c6_mode_colors)){d.c6_mode_"
            "colors.forEach((col,idx)=>applyC6ModeUiColor(idx,col));}if(Array.isArray(d.rover_led_mode_anims)&&d.rover_led_mode_anims.length===7){baseRoverLedAnims=d.rover_led_mode_anims;renderBaseRoverLedAnims();}}).catch(("
            ")=>{});";
    html += "const BASE_LED_ANIM_DEFS=[{bit:0,label:'OFF',color:'#475569'},{bit:1,label:'Strobe',color:'#64748b'},{bit:2,label:'NAV BB/EB',color:'#059669'},{bit:4,label:'Beacon',color:'#d97706'},{bit:8,label:'Rainbow',color:'#9333ea'},{bit:16,label:'Chase',color:'#0284c7'},{bit:32,label:'Police',color:'#dc2626'},{bit:64,label:'Boia Regata',color:'#0d9488'}];";
    html += "const BASE_ROVER_MODES=[{name:'0 • IDLE (Standby)',desc:'Aguardando missão / motores parados'},{name:'1 • MANUAL (Comando)',desc:'Controlo manual ativo'},{name:'2 • HOLD STATION (Manter)',desc:'Manutenção autónoma de posição'},{name:'3 • ANCHORED (Ancorado)',desc:'Âncora lançada no fundo'},{name:'4 • GOTO TARGET (Navegar)',desc:'Navegação para Waypoint'},{name:'5 • RTL (Regresso Home)',desc:'Retorno ao ponto de partida'},{name:'6 • FAILSAFE (Emergência)',desc:'Perda de sinal / segurança'}];";
    html += "let baseRoverLedAnims=[64,2,64,64,2,4,4];";
    html += "function fmtBaseRoverAnim(mask){if(!mask)return 'OFF';const n=[];BASE_LED_ANIM_DEFS.forEach(d=>{if(d.bit&&((mask&d.bit)===d.bit))n.push(d.label);});return n.join(' + ')||'OFF';}";
    html += "function renderBaseRoverLedAnims(){const g=document.getElementById('baseRoverLedModeGrid');if(!g)return;g.innerHTML=BASE_ROVER_MODES.map((mm,m)=>{const mask=baseRoverLedAnims[m]||0;const chips=BASE_LED_ANIM_DEFS.map(d=>{const act=(d.bit===0)?(mask===0):((mask&d.bit)===d.bit);return `<button type=\"button\" onclick=\"toggleBaseRoverAnimBit(${m},${d.bit})\" style=\"padding:4px 8px;font-size:0.72rem;border-radius:6px;border:1px solid ${act?'#f8fafc':'#334155'};background:${act?d.color:'rgba(15,23,42,0.8)'};color:${act?'#fff':'#94a3b8'};cursor:pointer;font-weight:${act?700:500};\">${act?'✓ ':''}${d.label}</button>`;}).join('');return `<div style=\"background:rgba(2,6,23,0.65);border:1px solid #334155;border-radius:8px;padding:10px;\"><div style=\"display:flex;justify-content:space-between;align-items:center;margin-bottom:4px;\"><strong style=\"font-size:0.82rem;\">${mm.name}</strong><span class=\"badge\" style=\"background:${mask?'#3b0764':'#1e293b'};color:${mask?'#e9d5ff':'var(--muted)'};font-size:0.68rem;\">${fmtBaseRoverAnim(mask)}</span></div><div style=\"font-size:0.71rem;color:var(--muted);margin-bottom:8px;\">${mm.desc}</div><div style=\"display:flex;flex-wrap:wrap;gap:5px;\">${chips}</div></div>`;}).join('');}";
    html += "function toggleBaseRoverAnimBit(m,bit){if(bit===0)baseRoverLedAnims[m]=0;else baseRoverLedAnims[m]=((baseRoverLedAnims[m]||0)^bit)&0x7F;renderBaseRoverLedAnims();}";
    html += "function showRoverAnimFb(msg,isErr){const fb=document.getElementById('roverLedAnimsFeedback');if(!fb)return;fb.style.color=isErr?'var(--red)':'var(--green)';fb.innerText=msg;setTimeout(()=>{if(fb.innerText===msg)fb.innerText='';},4000);}";
    html += "function sendRoverLedModeAnims(allRovers){fetch('/api/control/rover_leds',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({broadcast:!!allRovers,led_mode_anims:baseRoverLedAnims,send_lora:true})}).then(r=>r.json()).then(d=>{if(Array.isArray(d.rover_led_mode_anims)){baseRoverLedAnims=d.rover_led_mode_anims;renderBaseRoverLedAnims();}showRoverAnimFb(d.msg||'Enviado via LoRa!');}).catch(()=>showRoverAnimFb('Erro ao enviar',true));}";
    html += "function resetRoverLedModeAnims(){fetch('/api/control/rover_leds',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({broadcast:true,reset_defaults:true,send_lora:true})}).then(r=>r.json()).then(d=>{if(Array.isArray(d.rover_led_mode_anims)){baseRoverLedAnims=d.rover_led_mode_anims;renderBaseRoverLedAnims();}showRoverAnimFb(d.msg||'Padrão reposto!');}).catch(()=>showRoverAnimFb('Erro ao repor',true));}";
    html += "setTimeout(renderBaseRoverLedAnims,50);";
    html += "let c6LedSlideTimer=null;";
    html += "function parseC6Brt(v,def=80){const "
            "n=parseInt(v,10);return "
            "Number.isNaN(n)?def:Math.max(0,Math.min(100,n));}";
    html += "function showC6LedFeedback(msg,isErr){const "
            "fb=document.getElementById('c6LedFeedback');if(!fb)return;fb."
            "style.color=isErr?'var(--red)':'var(--green)';fb.innerText=msg;"
            "setTimeout(()=>{if(fb.innerText===msg)fb.innerText='';},3000);}";
    html += "function onC6LedBrightSlide(v){const pct=parseC6Brt(v,0);const "
            "d=document.getElementById('c6LedBrightDisplayVal');if(d)d."
            "innerText=pct+'%';const "
            "b=document.getElementById('c6LedBrightBadge');if(b)b.innerText="
            "pct+'%';if(c6LedSlideTimer)clearTimeout(c6LedSlideTimer);"
            "c6LedSlideTimer=setTimeout(()=>{fetch('/api/control/"
            "c6_led',{method:'POST',headers:{'Content-Type':'application/"
            "json'},body:JSON.stringify({brightness:pct})}).catch(()=>{"
            "});},80);}";
    html +=
        "function "
        "onC6LedBrightChange(v){const pct=parseC6Brt(v,0);fetch('/api/control/"
        "c6_led',{method:'POST',headers:{'Content-Type':'application/"
        "json'},body:JSON.stringify({brightness:pct})}).then(r=>r."
        "json()).then(d=>{if(d.success)showC6LedFeedback('Intensidade LED "
        "C6: '+d.c6_led_brightness+'%');}).catch(()=>{});}";
    html += "function setC6LedBrightPreset(v){const "
            "el=document.getElementById('cfg_c6_led_bright');if(el)el.value=v;"
            "onC6LedBrightSlide(v);onC6LedBrightChange(v);}";
    html +=
        "function applyC6ModeUiColor(idx,hex){const h=hex.toUpperCase();const "
        "inp=document.getElementById('c6ModeColor_'+idx);if(inp)inp.value=h;"
        "const "
        "txt=document.getElementById('c6ModeHex_'+idx);if(txt)txt.innerText=h;"
        "const "
        "dot=document.getElementById('c6ModeDot_'+idx);if(dot){dot.style."
        "background=h;dot.style.boxShadow='0 0 8px '+h;}}";
    html +=
        "function "
        "onC6ModeColorPick(idx,hex){applyC6ModeUiColor(idx,hex);fetch('/api/"
        "control/c6_led',{method:'POST',headers:{'Content-Type':'application/"
        "json'},body:JSON.stringify({mode_idx:idx,color:hex})}).then(r=>r.json("
        ")).then(d=>{if(d.success)showC6LedFeedback(d.msg||'Cor "
        "atualizada!');}).catch(()=>{});}";
    html += "function testC6ModeColor(idx){const "
            "inp=document.getElementById('c6ModeColor_'+idx);const "
            "hex=inp?inp.value:'#38BDF8';fetch('/api/control/"
            "c6_led',{method:'POST',headers:{'Content-Type':'application/"
            "json'},body:JSON.stringify({test_color:hex})}).then(r=>r.json())."
            "then(d=>{if(d.success)showC6LedFeedback('A testar "
            "'+hex.toUpperCase()+' no LED C6 (3s)...');}).catch(()=>{});}";
    html +=
        "function saveAllC6LedConfig(){const "
        "brt=parseC6Brt(document.getElementById('cfg_c6_led_bright')?.value,80)"
        ";"
        "const colors=[];for(let "
        "i=0;i<5;i++){colors.push(document.getElementById('c6ModeColor_'+i)?."
        "value||'#A855F7');}fetch('/api/control/"
        "c6_led',{method:'POST',headers:{'Content-Type':'application/"
        "json'},body:JSON.stringify({brightness:brt,colors:colors})}).then(r=>"
        "r.json()).then(d=>{if(d.success)showC6LedFeedback('Configuração do "
        "LED C6 guardada!');}).catch(()=>showC6LedFeedback('Erro ao "
        "guardar',true));}";
    html +=
        "function resetC6LedDefaults(){if(!confirm('Repor as cores padrão e "
        "intensidade (80%) do LED do Coprocessador "
        "C6?'))return;fetch('/api/control/"
        "c6_led',{method:'POST',headers:{'Content-Type':'application/"
        "json'},body:JSON.stringify({reset_defaults:true})}).then(r=>r.json())."
        "then(d=>{if(d.success){const brt=d.c6_led_brightness??80;const "
        "el=document.getElementById('cfg_c6_led_bright');if(el)el.value=brt;"
        "const "
        "dv=document.getElementById('c6LedBrightDisplayVal');if(dv)dv."
        "innerText=brt+'%';const "
        "bg=document.getElementById('c6LedBrightBadge');if(bg)bg.innerText=brt+"
        "'%';if(Array.isArray(d.c6_mode_colors)){d.c6_mode_colors.forEach((c,"
        "idx)=>applyC6ModeUiColor(idx,c));}showC6LedFeedback('Cores padrão "
        "repostas!');}}).catch(()=>{});}";
    html += "</script>";

    html += getHtmlFooter();
    _server.send(200, "text/html", html);
  }

  // -------------------------------------------------------------
  // PÁGINA: ESTADO DO PORTAL CLOUD
  // -------------------------------------------------------------
  void handlePortalPage() {
    String html = getHtmlHeader("Portal Cloud", "portal");
    String mac = getMacAddress();

    bool isConnected = _network && _network->isConnected();
    bool syncOk = _network && _network->isSyncSuccess();
    int httpCode = _network ? _network->getLastHttpStatus() : 0;
    uint32_t okCount = _network ? _network->getSuccessCount() : 0;
    uint32_t failCount = _network ? _network->getFailCount() : 0;

    html += "<div class='card'>";
    html += "<div class='card-title'><span>Estado da Ligação ao Portal "
            "Cloud</span>";
    if (syncOk) {
      html += "<span class='badge' style='background:#065f46;color:#6ee7b7;'>● "
              "SINCRONIZADO (ONLINE)</span>";
    } else if (isConnected) {
      html += "<span class='badge' style='background:#78350f;color:#fde68a;'>● "
              "A CONECTAR...</span>";
    } else {
      html += "<span class='badge' style='background:#7f1d1d;color:#fca5a5;'>● "
              "DESLIGADO</span>";
    }
    html += "</div>";

    html += "<div class='grid-4'>";
    html += "<div class='stat-box'><div class='stat-label'>Código "
            "HTTP</div><div class='stat-value' style='color:" +
            String(syncOk ? "var(--green)" : "var(--red)") + "'>" +
            (httpCode > 0 ? String(httpCode) : "--") + "</div></div>";
    html += "<div class='stat-box'><div class='stat-label'>Syncs OK</div><div "
            "class='stat-value' style='color:var(--green);'>" +
            String(okCount) + "</div></div>";
    html += "<div class='stat-box'><div class='stat-label'>Falhas</div><div "
            "class='stat-value' style='color:" +
            String(failCount == 0 ? "var(--muted)" : "var(--red)") + "'>" +
            String(failCount) + "</div></div>";
    html +=
        "<div class='stat-box'><div class='stat-label'>Ciclo Envio</div><div "
        "class='stat-value' style='color:var(--primary);'>3.0s</div></div>";
    html += "</div>";

    String qrSvg = generateQrCodeSvg(mac.c_str(), 140);
    html += "<div "
            "style='margin-top:16px;display:flex;align-items:center;gap:20px;"
            "flex-wrap:wrap;'>";
    html += "<div style='text-align:center;'>";
    html += qrSvg;
    html += "<div "
            "style='font-size:0.75rem;color:var(--muted);margin-top:6px;'>"
            "Digitalizar MAC Station</div>";
    html += "</div>";
    html += "<div style='flex:1;min-width:240px;'>";
    html += "<div class='grid-2'>";
    html += "<div class='stat-box'><div class='stat-label'>Endereço MAC de "
            "Hardware (Station ID)</div><div class='stat-value' "
            "style='color:var(--primary);font-family:monospace;'>" +
            mac + "</div></div>";
    html += "<div class='stat-box'><div class='stat-label'>Nome da Estação "
            "Base</div><div class='stat-value' style='color:var(--yellow);'>" +
            String(_fleet.getStationName()) + "</div></div>";
    html += "</div>";
    String circuitLabel =
        (_fleet.getCircuitId() > 0)
            ? ("#" + String(_fleet.getCircuitId()) + " — " +
               String(_fleet.getMissionName()))
            : String(_fleet.getMissionName());
    html += "<div style='margin-top:12px;' class='stat-box'><div "
            "class='stat-label'>Circuito Atribuído pelo Portal</div><div "
            "class='stat-value' style='font-size:1.15rem;color:var(--green);'>" +
            circuitLabel + "</div></div>";
    html +=
        "<div style='margin-top:12px;' class='stat-box'><div "
        "class='stat-label'>Endpoint Cloud API</div><div class='stat-value' "
        "style='font-size:0.95rem;font-family:monospace;color:var(--text);word-"
        "break:break-all;'>" +
        String(WINDDRAGONS_API_URL) + "</div></div>";
    html += "</div></div>";
    html += "</div>";

    // Card: Autenticação do Portal (API Key)
    bool hasApiKey = _fleet.hasPortalApiKey();
    String maskedKey = _fleet.getPortalApiKeyMasked();
    size_t keyLen = _fleet.getPortalApiKey().length();
    html += "<div class='card'>";
    html += "<div class='card-title'><span>🔑 Autenticação do Portal (API Key)</span>";
    if (hasApiKey) {
      html += "<span id='apiKeyStatusBadge' class='badge' "
              "style='background:#065f46;color:#6ee7b7;'>CHAVE CONFIGURADA</span>";
    } else {
      html += "<span id='apiKeyStatusBadge' class='badge' "
              "style='background:#7f1d1d;color:#fca5a5;'>NÃO CONFIGURADA</span>";
    }
    html += "</div>";
    html += "<p style='color:var(--muted);font-size:0.875rem;margin-bottom:12px;'>"
            "Chave enviada automaticamente no cabeçalho HTTP <code>X-API-Key</code> "
            "em todas as comunicações com o Portal WindDragons.</p>";
    html += "<div class='stat-box' style='margin-bottom:14px;'>"
            "<div class='stat-label'>Estado Atual da Chave</div>"
            "<div class='stat-value' id='apiKeyMaskedVal' "
            "style='font-family:monospace;font-size:1rem;color:" +
            String(hasApiKey ? "var(--green)" : "var(--yellow)") + ";'>" +
            (hasApiKey ? (maskedKey + " (" + String((unsigned)keyLen) + " caracteres)")
                       : String("Sem API Key definida")) +
            "</div></div>";
    html += "<form onsubmit='savePortalApiKey(event)'>";
    html += "<div class='form-group'><label class='stat-label'>Nova API Key do Portal:</label>"
            "<div style='display:flex;gap:8px;align-items:center;margin-top:6px;'>"
            "<input type='password' id='portalApiKeyInput' autocomplete='off' spellcheck='false' "
            "placeholder='" +
            String(hasApiKey ? "Introduza nova API Key para substituir..."
                             : "Cole aqui a API Key do Portal WindDragons...") +
            "' style='margin-top:0;flex:1;font-family:monospace;'>"
            "<button type='button' id='btnToggleApiKey' onclick='toggleApiKeyVisibility()' "
            "class='btn btn-secondary' style='padding:10px 14px;'>Mostrar</button>"
            "</div></div>";
    html += "<div class='btn-group'>"
            "<button type='submit' class='btn btn-primary'>Guardar API Key</button>";
    if (hasApiKey) {
      html += "<button type='button' id='btnClearApiKey' onclick='clearPortalApiKey()' "
              "class='btn btn-danger'>Remover Chave</button>";
    }
    html += "</div>"
            "<div id='apiKeyFeedback' style='margin-top:10px;font-size:0.85rem;'></div>"
            "</form></div>";

    // Tabela de Rovers do Portal
    html += "<div class='card'>";
    html += "<div class='card-title'><span>Rovers da Missão (Enviados pelo "
            "Portal)</span>";
    bool hasRovers =
        _fleet.hasReceivedRoversFromPortal() && !_fleet.getRovers().empty();
    if (hasRovers) {
      html += "<span class='badge' "
              "style='background:rgba(16,185,129,0.15);color:var(--green);'>" +
              String(_fleet.getRovers().size()) + " Rovers</span>";
    } else {
      html += "<span class='badge' "
              "style='background:rgba(255,255,255,0.06);color:var(--muted);'>0 "
              "Rovers</span>";
    }
    html += "</div>";

    if (!hasRovers) {
      html += "<div style='text-align:center;color:var(--muted);padding:28px "
              "16px;'>";
      html += "<p "
              "style='margin:0;font-size:1rem;color:var(--text);'><strong>"
              "Nenhum rover enviado pelo Portal ainda.</strong></p>";
      html +=
          "<p style='margin:6px 0 0 0;font-size:0.85rem;color:var(--muted);'>A "
          "lista será apresentada automaticamente assim que o portal responder "
          "com os rovers atribuídos à missão.</p>";
      html += "</div>";
    } else {
      html += "<div style='overflow-x:auto;'><table><thead><tr>";
      html += "<th>Código</th><th>Nome</th><th>Função "
              "(Role)</th><th>MAC</th><th>Estado</th><th>Bateria</th>";
      html += "</tr></thead><tbody>";
      for (const auto &rov : _fleet.getRovers()) {
        html += "<tr>";
        html += "<td><strong>" + String(rov.code) + "</strong></td>";
        html += "<td>" + String(rov.name) + "</td>";
        html +=
            "<td><span class='badge' "
            "style='background:rgba(59,130,246,0.15);color:var(--primary);'>" +
            String(rov.role) + "</span></td>";
        html += "<td style='font-family:monospace;font-size:0.85rem;'>" +
                String(rov.mac) + "</td>";
        html += "<td><span class='badge' style='background:" +
                String(rov.is_online ? "#065f46" : "#7f1d1d") +
                ";color:" + String(rov.is_online ? "#6ee7b7" : "#fca5a5") +
                ";'>" + String(rov.is_online ? "ONLINE" : "OFFLINE") +
                "</span></td>";
        html += "<td>" + String(rov.battery_pct) + "%</td>";
        html += "</tr>";
      }
      html += "</tbody></table></div>";
    }
    html += "</div>";

    // Card: Última Comunicação JSON do Portal
    html += "<div class='card'>";
    html += "<div class='card-title'><span>📄 Última Comunicação JSON do Portal</span>"
            "<span id='lastJsonHttpBadge' class='badge' style='background:#334155;color:#cbd5e1;'>--</span>"
            "</div>";
    html += "<div class='btn-group' style='margin-bottom:10px;'>"
            "<button type='button' id='btnJsonTabRx' onclick=\"setPortalJsonTab('rx')\" class='btn btn-primary' style='padding:6px 12px;font-size:0.8rem;'>Resposta Portal (RX)</button>"
            "<button type='button' id='btnJsonTabTx' onclick=\"setPortalJsonTab('tx')\" class='btn btn-secondary' style='padding:6px 12px;font-size:0.8rem;'>Pedido Base (TX)</button>"
            "<button type='button' id='btnToggleJsonPause' onclick='togglePortalJsonPause()' class='btn btn-secondary' style='padding:6px 12px;font-size:0.8rem;'>Pausar</button>"
            "<button type='button' onclick='copyLastPortalJson()' class='btn btn-secondary' style='padding:6px 12px;font-size:0.8rem;'>Copiar JSON</button>"
            "<button type='button' onclick='fetchLastPortalJson(true)' class='btn btn-secondary' style='padding:6px 12px;font-size:0.8rem;'>Atualizar</button>"
            "</div>";
    html += "<pre id='portalLastJsonPre' style='background:#090e1a;border:1px solid var(--card-border);border-radius:10px;padding:12px;margin:0;max-height:420px;overflow:auto;font-family:monospace;font-size:0.8rem;line-height:1.45;color:#e2e8f0;white-space:pre-wrap;word-break:break-word;'>A carregar...</pre>";
    html += "</div>";

    html += "<script>"
            "function toggleApiKeyVisibility(){"
            "const inp=document.getElementById('portalApiKeyInput');"
            "const btn=document.getElementById('btnToggleApiKey');"
            "if(!inp)return;"
            "const show=inp.type==='password';"
            "inp.type=show?'text':'password';"
            "if(btn)btn.innerText=show?'Ocultar':'Mostrar';"
            "}"
            "function savePortalApiKey(e){"
            "e.preventDefault();"
            "const inp=document.getElementById('portalApiKeyInput');"
            "const fb=document.getElementById('apiKeyFeedback');"
            "const key=(inp?inp.value:'').replace(/[\\r\\n]+/g,'').trim();"
            "if(!key){if(fb){fb.style.color='var(--yellow)';fb.innerText='Introduza uma API Key válida antes de guardar.';}return;}"
            "fetch('/api/portal/config',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({api_key:key})})"
            ".then(r=>r.json()).then(d=>{"
            "if(d.success){if(fb){fb.style.color='var(--green)';fb.innerText=d.message||'API Key guardada com sucesso!';}setTimeout(()=>location.reload(),800);}"
            "else{if(fb){fb.style.color='var(--red)';fb.innerText=d.message||'Erro ao guardar API Key.';}}"
            "}).catch(()=>{if(fb){fb.style.color='var(--red)';fb.innerText='Erro de comunicação com a Estação Base.';}});"
            "}"
            "function clearPortalApiKey(){"
            "if(!confirm('Tem a certeza que deseja remover a API Key do Portal?'))return;"
            "const fb=document.getElementById('apiKeyFeedback');"
            "fetch('/api/portal/config',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({api_key:'',clear:true})})"
            ".then(r=>r.json()).then(d=>{"
            "if(d.success){if(fb){fb.style.color='var(--green)';fb.innerText=d.message||'API Key removida.';}setTimeout(()=>location.reload(),800);}"
            "}).catch(()=>{if(fb){fb.style.color='var(--red)';fb.innerText='Erro de comunicação com a Estação Base.';}});"
            "}"
            "let lastPortalJsonData=null,portalJsonTab='rx',portalJsonPaused=false,lastRenderedJson='';"
            "function formatPortalJson(raw){if(!raw)return 'Sem comunicação registada ainda.';try{return JSON.stringify(JSON.parse(raw),null,2);}catch(e){return raw;}}"
            "function setPortalJsonTab(t){portalJsonTab=t;const rx=document.getElementById('btnJsonTabRx');const tx=document.getElementById('btnJsonTabTx');if(rx&&tx){rx.className=t==='rx'?'btn btn-primary':'btn btn-secondary';tx.className=t==='tx'?'btn btn-primary':'btn btn-secondary';}renderPortalJson(true);}"
            "function togglePortalJsonPause(){portalJsonPaused=!portalJsonPaused;const b=document.getElementById('btnToggleJsonPause');if(b)b.innerText=portalJsonPaused?'Retomar':'Pausar';}"
            "function renderPortalJson(force){const pre=document.getElementById('portalLastJsonPre');if(!pre||!lastPortalJsonData)return;const raw=portalJsonTab==='tx'?(lastPortalJsonData.request_json||''):(lastPortalJsonData.response_json||'');const txt=formatPortalJson(raw);if(force||txt!==lastRenderedJson){pre.textContent=txt;lastRenderedJson=txt;}}"
            "function fetchLastPortalJson(force){if(portalJsonPaused&&!force)return;fetch('/api/portal/last_json').then(r=>r.json()).then(d=>{lastPortalJsonData=d;const b=document.getElementById('lastJsonHttpBadge');if(b)b.innerText=d.http_status?('HTTP '+d.http_status):'--';renderPortalJson(force);}).catch(()=>{});}"
            "function copyLastPortalJson(){const pre=document.getElementById('portalLastJsonPre');if(!pre)return;const txt=pre.textContent||'';if(navigator.clipboard&&navigator.clipboard.writeText){navigator.clipboard.writeText(txt).catch(()=>{});}else{const ta=document.createElement('textarea');ta.value=txt;document.body.appendChild(ta);ta.select();document.execCommand('copy');document.body.removeChild(ta);}}"
            "setInterval(()=>fetchLastPortalJson(false),3000);"
            "document.addEventListener('DOMContentLoaded',()=>fetchLastPortalJson(true));"
            "</script>";

    html += getHtmlFooter();
    _server.send(200, "text/html", html);
  }

  // -------------------------------------------------------------
  // PÁGINAS REDIRECIONADAS PARA A MISSÃO UNIFICADA
  // -------------------------------------------------------------
  void handleGpsPage() {
    _server.sendHeader("Location", "/mission#map");
    _server.send(302, "text/plain", "");
  }

  void handleBatteryPage() {
    _server.sendHeader("Location", "/mission#battery");
    _server.send(302, "text/plain", "");
  }

  // -------------------------------------------------------------
  // PÁGINA: GESTÃO DE MISSÃO, REGATA & ESTADO DE OPERAÇÃO
  // -------------------------------------------------------------
  void handleMissionPage() {
    String html = getHtmlHeader("Gestão de Missão & Regata", "mission");

    BaseOperationState currentState = _fleet.getOperationState();

    // 1. Card de Estado de Operação da Estação Base
    html += "<div class='card'>";
    html += "<div class='card-title'><span>🚩 Estado de Operação da Estação "
            "Base</span>";
    String curBadgeColor = "#64748b";
    if (currentState == BASE_OP_WAITING_ROVERS)
      curBadgeColor = "#f59e0b";
    else if (currentState == BASE_OP_IDLE)
      curBadgeColor = "#06b6d4";
    else if (currentState == BASE_OP_GO)
      curBadgeColor = "#10b981";
    html += "<span class='badge' id='badgeState' style='background:" +
            curBadgeColor + ";color:#fff;font-size:0.85rem;padding:6px 14px;'>";
    html += String(_fleet.getOperationStateStr()) + " - " +
            String(_fleet.getOperationStateDesc()) + "</span>";
    html += "</div>";

    html += "<div "
            "style='display:grid;grid-template-columns:repeat(auto-fit,minmax("
            "200px,1fr));gap:12px;margin-top:14px;'>";

    // Botão Storage
    html += "<button onclick=\"setState('STORAGE')\" id='btnStateSTORAGE' "
            "class='btn' "
            "style='display:flex;flex-direction:column;align-items:flex-start;"
            "padding:14px;background:" +
            String(currentState == BASE_OP_STORAGE
                       ? "#475569;border:2px solid #94a3b8;"
                       : "rgba(255,255,255,0.05);") +
            "color:#fff;'>";
    html +=
        "<span style='font-size:1.05rem;font-weight:700;'>📦 Storage</span>";
    html += "<span "
            "style='font-size:0.75rem;color:var(--muted);margin-top:4px;'>Not "
            "in use (Standby)</span>";
    html += "</button>";

    // Botão Waiting Rover List
    html += "<button onclick=\"setState('WAITING_ROVERS')\" "
            "id='btnStateWAITING_ROVERS' class='btn' "
            "style='display:flex;flex-direction:column;align-items:flex-start;"
            "padding:14px;background:" +
            String(currentState == BASE_OP_WAITING_ROVERS
                       ? "#b45309;border:2px solid #f59e0b;"
                       : "rgba(255,255,255,0.05);") +
            "color:#fff;'>";
    html += "<span style='font-size:1.05rem;font-weight:700;'>⏳ Waiting Rover "
            "List</span>";
    html += "<span "
            "style='font-size:0.75rem;color:var(--muted);margin-top:4px;'>"
            "Connected and waiting</span>";
    html += "</button>";

    // Botão Idle
    html +=
        "<button onclick=\"setState('IDLE')\" id='btnStateIDLE' class='btn' "
        "style='display:flex;flex-direction:column;align-items:flex-start;"
        "padding:14px;background:" +
        String(currentState == BASE_OP_IDLE
                   ? "#0e7490;border:2px solid #06b6d4;"
                   : "rgba(255,255,255,0.05);") +
        "color:#fff;'>";
    html += "<span style='font-size:1.05rem;font-weight:700;'>⚓ Idle</span>";
    html += "<span "
            "style='font-size:0.75rem;color:var(--muted);margin-top:4px;'>"
            "Rover list ready</span>";
    html += "</button>";

    // Botão Go
    html +=
        "<button onclick=\"setState('GO')\" id='btnStateGO' class='btn' "
        "style='display:flex;flex-direction:column;align-items:flex-start;"
        "padding:14px;background:" +
        String(currentState == BASE_OP_GO ? "#047857;border:2px solid #10b981;"
                                          : "rgba(255,255,255,0.05);") +
        "color:#fff;'>";
    html += "<span style='font-size:1.05rem;font-weight:700;'>🚀 Go</span>";
    html +=
        "<span style='font-size:0.75rem;color:var(--muted);margin-top:4px;'>In "
        "mission (Ativo)</span>";
    html += "</button>";

    html += "</div></div>";

    // 2. Card de Informação da Regata / Prova
    html += "<div class='card'>";
    html += "<div class='card-title'>⛵ Dados do Percurso / Regata</div>";
    html += "<div class='grid-2'>";
    html += "<div class='form-group'><label class='stat-label'>ID da Regata / "
            "Prova</label>";
    html += "<input type='text' id='raceIdInput' value='" +
            String(_fleet.getRaceId()) +
            "' placeholder='ex: REGATA-TEJO-2026-R1'></div>";
    html += "<div class='form-group'><label class='stat-label'>Nome da Missão "
            "/ Prova</label>";
    html += "<input type='text' id='missionNameInput' value='" +
            String(_fleet.getMissionName()) +
            "' placeholder='ex: Trofeu de Outono - Prova 1'></div>";
    html += "</div></div>";

    // 3. Card de Bóias / Rovers da Missão
    html += "<div class='card'>";
    html += "<div class='card-title'><span>🛰️ Lista de Bóias da Missão "
            "(Persistente no MicroSD)</span>";
    html += "<span "
            "style='font-size:0.8rem;color:var(--muted);font-weight:normal;'>/"
            "config/rovers.json</span></div>";

    html += "<div style='overflow-x:auto;'>";
    html += "<table id='roversTable'>";
    html += "<thead><tr>";
    html += "<th>ID</th><th>Nome</th><th>MAC Address</th><th>Papel / "
            "Role</th><th>Coord. Alvo (Lat, Lng)</th><th>Status "
            "LoRa</th><th>Ações</th>";
    html += "</tr></thead><tbody id='roversTbody'>";

    for (const auto &r : _fleet.getRovers()) {
      html += "<tr id='rRow_" + String(r.id) + "'>";
      html += "<td><strong>" + String(r.id) + "</strong></td>";
      html += "<td><input type='text' class='r-name' value='" + String(r.name) +
              "' style='width:120px;padding:6px;'></td>";
      html += "<td><input type='text' class='r-mac' value='" + String(r.mac) +
              "' style='width:140px;font-family:monospace;padding:6px;'></td>";
      html += "<td><select class='r-role' style='width:120px;padding:6px;'>";
      const char *roles[] = {"largada CR", "largada", "boia 1",     "boia 2",
                             "boia 3",     "boia 4",  "chegada CR", "chegada"};
      for (const char *ro : roles) {
        String sel = (strcmp(r.role, ro) == 0) ? "selected" : "";
        html += "<option value='" + String(ro) + "' " + sel + ">" + String(ro) +
                "</option>";
      }
      html += "</select></td>";
      html += "<td><div style='display:flex;gap:4px;'><input type='number' "
              "step='0.000001' class='r-lat' value='" +
              String(r.target_lat, 6) +
              "' placeholder='Lat' style='width:90px;padding:6px;'><input "
              "type='number' step='0.000001' class='r-lng' value='" +
              String(r.target_lng, 6) +
              "' placeholder='Lng' style='width:90px;padding:6px;'></div></td>";
      html += "<td>";
      if (r.is_online) {
        html += "<span class='badge' "
                "style='background:#064e3b;color:#a7f3d0;'>ONLINE (" +
                String(r.battery_pct) + "%)</span>";
        if (r.anchor_depth_m > 0.05f) {
          html += "<div "
                  "style='font-size:0.75rem;color:var(--yellow);margin-top:2px;"
                  "'>Âncora: " +
                  String(r.anchor_depth_m, 2) + "m</div>";
        }
      } else {
        html += "<span class='badge' "
                "style='background:#7f1d1d;color:#fecaca;'>OFFLINE</span>";
      }
      html += "</td>";
      bool isSelected = (_fleet.getSelectedRoverId() == r.id);
      html += "<td><div style='display:flex;gap:4px;'>";
      if (isSelected) {
        html += "<button onclick='changeRover(0)' class='btn' "
                "style='background:#059669;color:#fff;padding:4px "
                "8px;font-size:0.75rem;' title='Clique para desmarcar'>★ Ativo "
                "no LCD</button>";
      } else {
        html += "<button onclick='changeRover(" + String(r.id) +
                ")' class='btn btn-primary' style='padding:4px "
                "8px;font-size:0.75rem;'>Selecionar</button>";
      }
      html += "<button onclick='deleteRow(" + String(r.id) +
              ")' class='btn btn-danger' style='padding:4px "
              "8px;font-size:0.75rem;'>🗑️</button>";
      html += "</div></td>";
      html += "</tr>";
    }

    html += "</tbody></table></div>";

    // Botões de ação da tabela
    html +=
        "<div style='display:flex;gap:10px;margin-top:16px;flex-wrap:wrap;'>";
    html += "<button onclick='addRow()' class='btn btn-secondary'>➕ Adicionar "
            "Bóia</button>";
    html += "<button onclick='saveRovers()' class='btn btn-primary' "
            "style='padding:10px 24px;'>💾 Guardar Lista no MicroSD</button>";
    html += "<button onclick='removeSelectedRover()' class='btn btn-danger'>🗑️ "
            "Remover Rover Selecionado</button>";
    html += "<button onclick='clearRovers()' class='btn btn-danger' "
            "style='background:#78350f;'>🔄 Limpar Lista</button>";
    html += "</div>";

    html += "</div>";

    // Scripts da Página de Missão
    html += "<script>";
    html += "function setState(st){";
    html += "fetch('/api/mission/"
            "state',{method:'POST',headers:{'Content-Type':'application/"
            "json'},body:JSON.stringify({state:st})})";
    html += ".then(r=>r.json()).then(res=>{if(res.status==='ok'){location."
            "reload();}});";
    html += "}";

    html += "function deleteRow(id){const "
            "row=document.getElementById('rRow_'+id);if(row)row.remove();}";
    html += "function "
            "changeRover(id){fetch('/api/"
            "select_rover',{method:'POST',headers:{'Content-Type':'application/"
            "json'},body:JSON.stringify({rover_id:parseInt(id)})}).then(()=>"
            "location.reload());}";
    html += "function removeSelectedRover(){if(confirm('Tem a certeza que "
            "deseja remover o Rover selecionado da frota?')){fetch('/api/"
            "mission/rover/remove',{method:'POST',headers:{'Content-Type':"
            "'application/json'},body:'{}'}).then(r=>r.json()).then(res=>{"
            "if(res.status==='ok'){location.reload();}else{alert(res.message||"
            "'Nenhum rover selecionado');}});}}";

    html += "function addRow(){";
    html += "const tbody=document.getElementById('roversTbody');";
    html += "const id=tbody.children.length+1;";
    html += "const tr=document.createElement('tr');tr.id='rRow_'+id;";
    html += "tr.innerHTML=`<td><strong>${id}</strong></td>`+";
    html += "`<td><input type='text' class='r-name' value='WD-Boia-${id}' "
            "style='width:120px;padding:6px;'></td>`+";
    html +=
        "`<td><input type='text' class='r-mac' value='00:00:00:00:00:0${id}' "
        "style='width:140px;font-family:monospace;padding:6px;'></td>`+";
    html += "`<td><select class='r-role' style='width:120px;padding:6px;'>`+";
    html += "`<option value='largada CR'>largada CR</option><option "
            "value='largada'>largada</option>`+";
    html += "`<option value='boia 1'>boia 1</option><option value='boia "
            "2'>boia 2</option>`+";
    html += "`<option value='boia 3'>boia 3</option><option value='chegada "
            "CR'>chegada CR</option><option value='chegada'>chegada</option>`+";
    html += "`</select></td>`+";
    html += "`<td><div style='display:flex;gap:4px;'><input type='number' "
            "step='0.000001' class='r-lat' value='0.000000' "
            "style='width:90px;padding:6px;'><input type='number' "
            "step='0.000001' class='r-lng' value='0.000000' "
            "style='width:90px;padding:6px;'></div></td>`+";
    html += "`<td><span class='badge' "
            "style='background:#334155;color:#94a3b8;'>NOVO</span></td>`+";
    html += "`<td><button onclick='deleteRow(${id})' class='btn btn-danger' "
            "style='padding:4px 8px;font-size:0.75rem;'>🗑️</button></td>`;";
    html += "tbody.appendChild(tr);";
    html += "}";

    html += "function saveRovers(){";
    html += "const raceId=document.getElementById('raceIdInput').value;";
    html +=
        "const missionName=document.getElementById('missionNameInput').value;";
    html += "const rows=document.querySelectorAll('#roversTbody tr');";
    html += "const rovers=[];";
    html += "rows.forEach((r,idx)=>{";
    html += "const name=r.querySelector('.r-name').value;";
    html += "const mac=r.querySelector('.r-mac').value;";
    html += "const role=r.querySelector('.r-role').value;";
    html += "const lat=parseFloat(r.querySelector('.r-lat').value)||0.0;";
    html += "const lng=parseFloat(r.querySelector('.r-lng').value)||0.0;";
    html += "rovers.push({id:idx+1,name:name,mac_address:mac,role:role,lat:lat,"
            "lng:lng});";
    html += "});";
    html += "fetch('/api/mission/"
            "rovers',{method:'POST',headers:{'Content-Type':'application/"
            "json'},body:JSON.stringify({race_id:raceId,mission_name:"
            "missionName,rovers:rovers})})";
    html += ".then(r=>r.json()).then(res=>{alert('Lista de '+res.rover_count+' "
            "boias guardada no MicroSD com sucesso!');location.reload();});";
    html += "}";

    html += "function clearRovers(){if(confirm('Tem a certeza que deseja repor "
            "a lista de boias?')){";
    html += "fetch('/api/mission/"
            "clear',{method:'POST'}).then(r=>r.json()).then(res=>{location."
            "reload();});";
    html += "}}";

    html += "</script>";
    html += getHtmlFooter();
    _server.send(200, "text/html", html);
  }

  void handleControlPage() {
    _server.sendHeader("Location", "/mission#control");
    _server.send(302, "text/plain", "");
  }

  // -------------------------------------------------------------
  // APIS JSON
  // -------------------------------------------------------------
  void handleApiStatus() {
    JsonDocument doc;
    String mac = getMacAddress();

    doc["station_id"] = mac;
    doc["mac_address"] = mac;
    doc["station_name"] = _fleet.getStationName();
    doc["operation_state"] = _fleet.getOperationStateStr();
    doc["operation_state_id"] =
        static_cast<uint8_t>(_fleet.getOperationState());
    doc["operation_state_desc"] = _fleet.getOperationStateDesc();
    doc["circuit_id"] = _fleet.getCircuitId();
    doc["circuit_name"] = _fleet.getMissionName();
    doc["race_id"] = _fleet.getRaceId();
    doc["mission_name"] = _fleet.getMissionName();

    doc["wifi"]["mac"] = mac;
    doc["wifi"]["ap"] = _wifi.isAPMode();
    doc["wifi"]["ssid"] = _wifi.getSSID();
    doc["wifi"]["ip"] = _wifi.getIPAddress();
    doc["wifi"]["rssi"] = _wifi.getRSSI();
    doc["selected_rover_id"] = _fleet.getSelectedRoverId();
    doc["portal_rovers_received"] = _fleet.hasReceivedRoversFromPortal();
    doc["portal_api_key_configured"] = _fleet.hasPortalApiKey();
    doc["screen_brightness"] = _display ? _display->getBrightness() : 85;
    doc["display"]["brightness"] = _display ? _display->getBrightness() : 85;
    doc["display"]["screen_brightness"] =
        _display ? _display->getBrightness() : 85;
    doc["display"]["joy_screen"] =
        _display ? _display->isJoystickScreenEnabled() : false;
    doc["c6_led_brightness"] = _fleet.getC6LedBrightness();
    JsonArray c6Cols = doc["c6_mode_colors"].to<JsonArray>();
    for (uint8_t i = 0; i < FleetManager::C6_LED_MODE_COUNT; i++) {
      c6Cols.add(_fleet.getC6ModeColor(i));
    }
    JsonArray rLedAnims = doc["rover_led_mode_anims"].to<JsonArray>();
    for (uint8_t i = 0; i < 7; i++) {
      rLedAnims.add(_fleet.getRoverLedModeAnim(i));
    }
    doc["lora_ready"] = _loraReady ? *_loraReady : false;
    doc["lora_enabled"] = (bool)ENABLE_LORA;

    JsonObject lObj = doc["lora"].to<JsonObject>();
    lObj["hw_ready"] =
        _loraDiag ? _loraDiag->hwReady : (_loraReady ? *_loraReady : false);
    lObj["role"] = "base";
    lObj["freq_mhz"] = LORA_FREQUENCY;
    lObj["bw_khz"] = LORA_BANDWIDTH;
    lObj["sf"] = LORA_SPREAD_FACTOR;
    lObj["cr"] = "4/5";
    lObj["power_dbm"] = LORA_OUTPUT_POWER;
    lObj["is_polling"] = _loraDiag ? _loraDiag->isPolling : true;
    lObj["tx_polls"] = _loraDiag ? _loraDiag->txPolls : 0;
    lObj["rx_telemetry"] = _loraDiag ? _loraDiag->rxTelems : 0;
    lObj["last_comm_seconds_ago"] =
        _loraDiag ? _loraDiag->lastRxSecAgo : 999999;
    lObj["rssi"] = _loraDiag ? _loraDiag->rssi : 0.0f;
    lObj["snr"] = _loraDiag ? _loraDiag->snr : 0.0f;

    JsonObject ver = doc["version"].to<JsonObject>();
    ver["bundle"] = BASE_FIRMWARE_VERSION_STR;
    ver["lafvin"] = BASE_LAFVIN_VERSION;
    ver["c6"] = _c6Version.isEmpty() ? "Desconhecido" : _c6Version;
    ver["build_date"] = BASE_BUILD_DATE;

    if (_network) {
      JsonObject cObj = doc["cloud"].to<JsonObject>();
      cObj["connected"] = _network->isConnected();
      cObj["sync_success"] = _network->isSyncSuccess();
      cObj["last_http_status"] = _network->getLastHttpStatus();
      cObj["success_count"] = _network->getSuccessCount();
      cObj["fail_count"] = _network->getFailCount();
      cObj["last_sync_ms"] = _network->getLastSyncTime();
      cObj["endpoint"] = WINDDRAGONS_API_URL;
      cObj["circuit_id"] = _fleet.getCircuitId();
      cObj["circuit_name"] = _fleet.getMissionName();
      cObj["api_key_configured"] = _fleet.hasPortalApiKey();
      cObj["api_key_masked"] = _fleet.getPortalApiKeyMasked();
      cObj["api_key_length"] = _fleet.getPortalApiKey().length();
    }

    const TideSummary &tide = _fleet.getTideSummary();
    if (tide.valid) {
      JsonObject tObj = doc["tide"].to<JsonObject>();
      tObj["valid"] = true;
      tObj["height_m"] = serialized(String(tide.height_m, 2));
      tObj["height_30m_m"] = serialized(String(tide.height_30m_m, 2));
      tObj["min_30m_m"] = serialized(String(tide.min_30m_m, 2));
      tObj["status"] = tide.status;
      if (strlen(tide.next_extreme_type) > 0) {
        tObj["next_extreme_type"] = tide.next_extreme_type;
        tObj["next_extreme_time"] = tide.next_extreme_time;
        tObj["next_extreme_m"] = serialized(String(tide.next_extreme_m, 2));
      }
    }

    JsonObject ngMeta = doc["no_go_zones_meta"].to<JsonObject>();
    ngMeta["total"] = _fleet.getNoGoZoneCount();
    ngMeta["active"] = _fleet.getActiveNoGoZoneCount();
    ngMeta["rev"] = _fleet.getNoGoZonesRev();

    FleetRover *sel = _fleet.getSelectedRover();
    if (sel) {
      JsonObject sObj = doc["selected"].to<JsonObject>();
      sObj["id"] = sel->id;
      sObj["code"] = sel->code;
      sObj["name"] = sel->name;
      sObj["mac"] = sel->mac;
      sObj["role"] = sel->role;
      sObj["rounding"] = sel->rounding;
      sObj["rounding_side"] = sel->rounding;
      sObj["buoy_light_role"] = sel->buoy_light_role;
      sObj["target_lat"] = sel->target_lat;
      sObj["target_lng"] = sel->target_lng;
      sObj["lat"] = sel->lat;
      sObj["lng"] = sel->lng;
      sObj["speed_knots"] = sel->speed_knots;
      sObj["heading_deg"] = sel->heading_deg;
      sObj["compass_active"] = sel->compass_active;
      sObj["heading_source"] = sel->compass_active ? "BNO055" : "GPS_COG";
      sObj["roll_deg"] = sel->roll_deg;
      sObj["pitch_deg"] = sel->pitch_deg;
      sObj["compass_cal_sys"] = sel->compass_cal_sys;
      sObj["compass_cal_mag"] = sel->compass_cal_mag;
      sObj["compass_cal_imu"] = sel->compass_cal_imu;
      sObj["wind_active"] = sel->wind_active;
      sObj["wind_true"] = sel->wind_true;
      sObj["wind_speed_knots"] = sel->wind_speed_knots;
      sObj["wind_gust_knots"] = sel->wind_gust_knots;
      sObj["wind_dir_deg"] = sel->wind_dir_deg;
      sObj["wind_mag_status"] = sel->wind_mag_status;
      sObj["battery_pct"] = sel->battery_pct;
      sObj["battery_voltage"] = sel->battery_voltage;
      sObj["motor_status"] = get_motor_status_str(sel->motor_status);
      sObj["motor_status_id"] = sel->motor_status;
      sObj["anchor_status"] = get_anchor_status_str(sel->anchor_status);
      sObj["anchor_status_id"] = sel->anchor_status;
      sObj["anchor_depth_m"] = sel->anchor_depth_m;
      sObj["drift_m"] = sel->drift_m;
      sObj["drift_bearing_deg"] = sel->drift_bearing_deg;
      sObj["watch_radius_m"] = sel->watch_radius_m;
      sObj["anchor_ref_valid"] = sel->anchor_ref_valid;
      sObj["anchor_drag_alert"] = sel->anchor_drag_alert;
      sObj["reposition_state"] = get_reposition_state_str(sel->reposition_state);
      sObj["rssi"] = sel->rssi;
      sObj["last_cmd_id"] = sel->last_cmd_id;
      sObj["is_online"] = sel->is_online;
      sObj["home_set"] = sel->home_set;
      const RoverActiveRoute *selRoute = _fleet.getRoverRoute(sel->id);
      if (selRoute) {
        sObj["route_active"] = true;
        sObj["route_wp_idx"] = selRoute->current_idx;
        JsonArray wpArr = sObj["route_waypoints"].to<JsonArray>();
        for (uint8_t w = 0; w < selRoute->waypoint_count; ++w) {
          JsonArray pt = wpArr.add<JsonArray>();
          pt.add(serialized(String(selRoute->waypoints[w].lat, 6)));
          pt.add(serialized(String(selRoute->waypoints[w].lng, 6)));
        }
      }
      JsonArray sLedAnims = sObj["led_mode_anims"].to<JsonArray>();
      for (uint8_t m = 0; m < 7; m++) {
        sLedAnims.add(sel->led_mode_anims[m] & 0x7F);
      }
    }

    JsonArray roversArr = doc["rovers"].to<JsonArray>();
    for (const auto &r : _fleet.getRovers()) {
      JsonObject rObj = roversArr.add<JsonObject>();
      rObj["id"] = r.id;
      rObj["code"] = r.code;
      rObj["name"] = r.name;
      rObj["mac"] = r.mac;
      rObj["role"] = r.role;
      rObj["rounding"] = r.rounding;
      rObj["rounding_side"] = r.rounding;
      rObj["buoy_light_role"] = r.buoy_light_role;
      JsonArray rAnims = rObj["led_mode_anims"].to<JsonArray>();
      for (uint8_t m = 0; m < 7; m++) {
        rAnims.add(r.led_mode_anims[m] & 0x7F);
      }
      rObj["target_lat"] = r.target_lat;
      rObj["target_lng"] = r.target_lng;
      rObj["lat"] = r.lat;
      rObj["lng"] = r.lng;
      rObj["speed_knots"] = r.speed_knots;
      rObj["heading_deg"] = r.heading_deg;
      rObj["compass_active"] = r.compass_active;
      rObj["heading_source"] = r.compass_active ? "BNO055" : "GPS_COG";
      rObj["roll_deg"] = r.roll_deg;
      rObj["pitch_deg"] = r.pitch_deg;
      rObj["compass_cal_sys"] = r.compass_cal_sys;
      rObj["compass_cal_mag"] = r.compass_cal_mag;
      rObj["compass_cal_imu"] = r.compass_cal_imu;
      rObj["wind_active"] = r.wind_active;
      rObj["wind_true"] = r.wind_true;
      rObj["wind_speed_knots"] = r.wind_speed_knots;
      rObj["wind_gust_knots"] = r.wind_gust_knots;
      rObj["wind_dir_deg"] = r.wind_dir_deg;
      rObj["wind_mag_status"] = r.wind_mag_status;
      rObj["battery_pct"] = r.battery_pct;
      rObj["battery_voltage"] = r.battery_voltage;
      rObj["motor_status"] = get_motor_status_str(r.motor_status);
      rObj["motor_status_id"] = r.motor_status;
      rObj["anchor_status"] = get_anchor_status_str(r.anchor_status);
      rObj["anchor_status_id"] = r.anchor_status;
      rObj["anchor_depth_m"] = r.anchor_depth_m;
      rObj["drift_m"] = r.drift_m;
      rObj["drift_bearing_deg"] = r.drift_bearing_deg;
      rObj["watch_radius_m"] = r.watch_radius_m;
      rObj["anchor_ref_valid"] = r.anchor_ref_valid;
      rObj["anchor_drag_alert"] = r.anchor_drag_alert;
      rObj["reposition_state"] = get_reposition_state_str(r.reposition_state);
      rObj["rssi"] = r.rssi;
      rObj["last_cmd_id"] = r.last_cmd_id;
      rObj["is_online"] = r.is_online;
      rObj["home_set"] = r.home_set;
      const RoverActiveRoute *rRoute = _fleet.getRoverRoute(r.id);
      if (rRoute) {
        rObj["route_active"] = true;
        rObj["route_wp_idx"] = rRoute->current_idx;
        JsonArray wpArr = rObj["route_waypoints"].to<JsonArray>();
        for (uint8_t w = 0; w < rRoute->waypoint_count; ++w) {
          JsonArray pt = wpArr.add<JsonArray>();
          pt.add(serialized(String(rRoute->waypoints[w].lat, 6)));
          pt.add(serialized(String(rRoute->waypoints[w].lng, 6)));
        }
      }
    }

    JsonArray buoysArr = doc["circuit_buoys"].to<JsonArray>();
    for (const auto &b : _fleet.getCircuitBuoys()) {
      JsonObject bObj = buoysArr.add<JsonObject>();
      bObj["id"] = b.id;
      bObj["name"] = b.name;
      bObj["mac"] = b.mac;
      bObj["mac_address"] = b.mac;
      bObj["role"] = b.role;
      bObj["rounding"] = b.rounding;
      bObj["rounding_side"] = b.rounding;
      bObj["buoy_light_role"] = b.buoy_light_role;
      bObj["lat"] = b.lat;
      bObj["lng"] = b.lng;
      bObj["target_lat"] = b.lat;
      bObj["target_lng"] = b.lng;
      bObj["has_rover"] = b.has_rover;
    }

    String res;
    serializeJson(doc, res);
    _server.send(200, "application/json", res);
  }

  void handleApiNoGoZones() {
    JsonDocument doc;
    const TideSummary &tide = _fleet.getTideSummary();
    if (tide.valid) {
      JsonObject tObj = doc["tide"].to<JsonObject>();
      tObj["valid"] = true;
      tObj["height_m"] = serialized(String(tide.height_m, 2));
      tObj["height_30m_m"] = serialized(String(tide.height_30m_m, 2));
      tObj["min_30m_m"] = serialized(String(tide.min_30m_m, 2));
      tObj["status"] = tide.status;
      tObj["next_extreme_type"] = tide.next_extreme_type;
      tObj["next_extreme_time"] = tide.next_extreme_time;
      tObj["next_extreme_m"] = serialized(String(tide.next_extreme_m, 2));
    } else {
      doc["tide"] = nullptr;
    }

    doc["total_count"] = _fleet.getNoGoZoneCount();
    doc["active_count"] = _fleet.getActiveNoGoZoneCount();
    doc["rev"] = _fleet.getNoGoZonesRev();

    JsonArray zArr = doc["zones"].to<JsonArray>();
    const NoGoZone *zones = _fleet.getNoGoZones();
    for (uint8_t i = 0; i < _fleet.getNoGoZoneCount(); ++i) {
      const NoGoZone &z = zones[i];
      JsonObject zObj = zArr.add<JsonObject>();
      zObj["id"] = z.id;
      zObj["name"] = z.name;
      zObj["is_tidal"] = z.is_tidal;
      zObj["active_now"] = z.active_now;
      zObj["min_safe_tide_m"] = z.is_tidal ? z.min_safe_tide_m : 0.0f;
      zObj["buffer_m"] = z.buffer_m;
      JsonArray pArr = zObj["polygon"].to<JsonArray>();
      for (uint8_t v = 0; v < z.vertex_count; ++v) {
        JsonArray pt = pArr.add<JsonArray>();
        pt.add(serialized(String(z.vertices[v].lat, 6)));
        pt.add(serialized(String(z.vertices[v].lng, 6)));
      }
    }

    String res;
    serializeJson(doc, res);
    _server.send(200, "application/json", res);
  }

  void handleApiMission() {
    JsonDocument doc;
    doc["status"] = "ok";
    doc["operation_state"] = _fleet.getOperationStateStr();
    doc["operation_state_id"] =
        static_cast<uint8_t>(_fleet.getOperationState());
    doc["operation_state_desc"] = _fleet.getOperationStateDesc();
    doc["circuit_id"] = _fleet.getCircuitId();
    doc["circuit_name"] = _fleet.getMissionName();
    doc["race_id"] = _fleet.getRaceId();
    doc["mission_name"] = _fleet.getMissionName();
    doc["selected_rover_id"] = _fleet.getSelectedRoverId();
    doc["portal_rovers_received"] = _fleet.hasReceivedRoversFromPortal();
    doc["portal_api_key_configured"] = _fleet.hasPortalApiKey();
    JsonArray mRLedAnims = doc["rover_led_mode_anims"].to<JsonArray>();
    for (uint8_t i = 0; i < 7; i++) {
      mRLedAnims.add(_fleet.getRoverLedModeAnim(i));
    }

    JsonArray roversArr = doc["rovers"].to<JsonArray>();
    for (const auto &r : _fleet.getRovers()) {
      JsonObject rObj = roversArr.add<JsonObject>();
      rObj["id"] = r.id;
      rObj["code"] = r.code;
      rObj["name"] = r.name;
      rObj["mac"] = r.mac;
      rObj["mac_address"] = r.mac;
      rObj["role"] = r.role;
      rObj["rounding"] = r.rounding;
      rObj["rounding_side"] = r.rounding;
      rObj["buoy_light_role"] = r.buoy_light_role;
      JsonArray rAnims = rObj["led_mode_anims"].to<JsonArray>();
      for (uint8_t m = 0; m < 7; m++) {
        rAnims.add(r.led_mode_anims[m] & 0x7F);
      }
      rObj["target_lat"] = r.target_lat;
      rObj["target_lng"] = r.target_lng;
      rObj["lat"] = r.lat;
      rObj["lng"] = r.lng;
      rObj["speed_knots"] = r.speed_knots;
      rObj["heading_deg"] = r.heading_deg;
      rObj["compass_active"] = r.compass_active;
      rObj["heading_source"] = r.compass_active ? "BNO055" : "GPS_COG";
      rObj["roll_deg"] = r.roll_deg;
      rObj["pitch_deg"] = r.pitch_deg;
      rObj["compass_cal_sys"] = r.compass_cal_sys;
      rObj["compass_cal_mag"] = r.compass_cal_mag;
      rObj["compass_cal_imu"] = r.compass_cal_imu;
      rObj["wind_active"] = r.wind_active;
      rObj["wind_true"] = r.wind_true;
      rObj["wind_speed_knots"] = r.wind_speed_knots;
      rObj["wind_gust_knots"] = r.wind_gust_knots;
      rObj["wind_dir_deg"] = r.wind_dir_deg;
      rObj["wind_mag_status"] = r.wind_mag_status;
      rObj["battery_pct"] = r.battery_pct;
      rObj["battery_voltage"] = r.battery_voltage;
      rObj["motor_status"] = get_motor_status_str(r.motor_status);
      rObj["anchor_status"] = get_anchor_status_str(r.anchor_status);
      rObj["anchor_depth_m"] = r.anchor_depth_m;
      rObj["drift_m"] = r.drift_m;
      rObj["drift_bearing_deg"] = r.drift_bearing_deg;
      rObj["watch_radius_m"] = r.watch_radius_m;
      rObj["anchor_ref_valid"] = r.anchor_ref_valid;
      rObj["anchor_drag_alert"] = r.anchor_drag_alert;
      rObj["reposition_state"] = get_reposition_state_str(r.reposition_state);
      rObj["rssi"] = r.rssi;
      rObj["last_cmd_id"] = r.last_cmd_id;
      rObj["is_online"] = r.is_online;
      rObj["home_set"] = r.home_set;
      const RoverActiveRoute *rRoute = _fleet.getRoverRoute(r.id);
      if (rRoute) {
        rObj["route_active"] = true;
        rObj["route_wp_idx"] = rRoute->current_idx;
        JsonArray wpArr = rObj["route_waypoints"].to<JsonArray>();
        for (uint8_t w = 0; w < rRoute->waypoint_count; ++w) {
          JsonArray pt = wpArr.add<JsonArray>();
          pt.add(serialized(String(rRoute->waypoints[w].lat, 6)));
          pt.add(serialized(String(rRoute->waypoints[w].lng, 6)));
        }
      }
    }

    JsonArray buoysArr = doc["circuit_buoys"].to<JsonArray>();
    for (const auto &b : _fleet.getCircuitBuoys()) {
      JsonObject bObj = buoysArr.add<JsonObject>();
      bObj["id"] = b.id;
      bObj["name"] = b.name;
      bObj["mac"] = b.mac;
      bObj["mac_address"] = b.mac;
      bObj["role"] = b.role;
      bObj["rounding"] = b.rounding;
      bObj["rounding_side"] = b.rounding;
      bObj["buoy_light_role"] = b.buoy_light_role;
      bObj["lat"] = b.lat;
      bObj["lng"] = b.lng;
      bObj["target_lat"] = b.lat;
      bObj["target_lng"] = b.lng;
      bObj["has_rover"] = b.has_rover;
    }

    String res;
    serializeJson(doc, res);
    _server.send(200, "application/json", res);
  }

  void handleApiMissionState() {
    if (!_server.hasArg("plain")) {
      _server.send(400, "application/json",
                   "{\"status\":\"error\",\"message\":\"Sem payload JSON\"}");
      return;
    }
    JsonDocument doc;
    DeserializationError err = deserializeJson(doc, _server.arg("plain"));
    if (err || !doc["state"].is<const char *>()) {
      _server.send(
          400, "application/json",
          "{\"status\":\"error\",\"message\":\"Campo 'state' invalido\"}");
      return;
    }
    const char *stateStr = doc["state"].as<const char *>();
    _fleet.setOperationStateFromStr(stateStr, true);

    JsonDocument resp;
    resp["status"] = "ok";
    resp["operation_state"] = _fleet.getOperationStateStr();
    resp["operation_state_desc"] = _fleet.getOperationStateDesc();
    String out;
    serializeJson(resp, out);
    _server.send(200, "application/json", out);
  }

  void handleApiMissionRovers() {
    if (!_server.hasArg("plain")) {
      _server.send(400, "application/json",
                   "{\"status\":\"error\",\"message\":\"Sem payload JSON\"}");
      return;
    }
    JsonDocument doc;
    DeserializationError err = deserializeJson(doc, _server.arg("plain"));
    if (err) {
      _server.send(400, "application/json",
                   "{\"status\":\"error\",\"message\":\"JSON invalido\"}");
      return;
    }

    int cId = doc["circuit_id"] | 0;
    const char *raceId = doc["race_id"] | "";
    const char *missionName =
        doc["circuit_name"] | (doc["mission_name"] | "");
    if (cId > 0) {
      _fleet.setCircuitInfo(cId, missionName, false);
    }
    if (strlen(raceId) > 0 || strlen(missionName) > 0) {
      _fleet.setMissionInfo(raceId, missionName, false);
    }

    if (doc["rovers"].is<JsonArray>()) {
      JsonArray arr = doc["rovers"].as<JsonArray>();
      std::vector<FleetRover> newList;
      for (JsonObject rObj : arr) {
        FleetRover r;
        memset(&r, 0, sizeof(r));
        r.id = rObj["id"] | (newList.size() + 1);
        snprintf(r.code, sizeof(r.code), "ROVER-%02d", r.id);
        strncpy(r.name, rObj["name"] | "", sizeof(r.name) - 1);
        strncpy(r.mac, rObj["mac_address"] | (rObj["mac"] | ""),
                sizeof(r.mac) - 1);
        strncpy(r.role, rObj["role"] | "mark", sizeof(r.role) - 1);
        strncpy(r.rounding,
                rObj["rounding"] | (rObj["rounding_side"] | "none"),
                sizeof(r.rounding) - 1);
        r.buoy_light_role = resolve_buoy_light_role(r.role, r.rounding);
        r.target_lat = rObj["lat"] | (rObj["target_lat"] | 0.0);
        r.target_lng = rObj["lng"] | (rObj["target_lng"] | 0.0);
        r.battery_voltage = 12.0f;
        r.is_online = false;

        FleetRover *prev = _fleet.getRoverById(r.id);
        if (prev) {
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
          r.battery_pct = prev->battery_pct;
          r.battery_voltage = prev->battery_voltage;
          r.motor_status = prev->motor_status;
          r.anchor_status = prev->anchor_status;
          r.anchor_depth_m = prev->anchor_depth_m;
          r.drift_m = prev->drift_m;
          r.drift_bearing_deg = prev->drift_bearing_deg;
          r.watch_radius_m = prev->watch_radius_m;
          r.anchor_ref_valid = prev->anchor_ref_valid;
          r.anchor_drag_alert = prev->anchor_drag_alert;
          r.reposition_state = prev->reposition_state;
          r.rssi = prev->rssi;
          r.last_seen_ms = prev->last_seen_ms;
          r.is_online = prev->is_online;
        }
        newList.push_back(r);
      }

      auto &mutRovers = _fleet.getRoversMutable();
      mutRovers.clear();
      for (const auto &item : newList) {
        mutRovers.push_back(item);
        _fleet.queueCommand(item.id, 900 + item.id, ACTION_SET_BUOY_ROLE,
                            item.buoy_light_role, item.buoy_light_role);
      }
      if (newList.empty()) {
        _fleet.clearSelectedRover();
      } else if (!_fleet.hasSelectedRover()) {
        _fleet.selectRoverById(newList[0].id);
      }
      if (!newList.empty() &&
          _fleet.getOperationState() == BASE_OP_WAITING_ROVERS) {
        _fleet.setOperationState(BASE_OP_IDLE, false);
      }
    }

    if (doc["operation_state"].is<const char *>()) {
      _fleet.setOperationStateFromStr(doc["operation_state"].as<const char *>(),
                                      false);
    }

    _fleet.saveMissionConfig();

    JsonDocument resp;
    resp["status"] = "ok";
    resp["rover_count"] = _fleet.getRovers().size();
    resp["operation_state"] = _fleet.getOperationStateStr();
    String out;
    serializeJson(resp, out);
    _server.send(200, "application/json", out);
  }

  void handleApiMissionRoverRemove() {
    uint8_t targetId = _fleet.getSelectedRoverId();
    if (_server.hasArg("plain") && _server.arg("plain").length() > 0) {
      JsonDocument doc;
      if (!deserializeJson(doc, _server.arg("plain"))) {
        if (!doc["rover_id"].isNull()) {
          targetId = doc["rover_id"].as<uint8_t>();
        }
      }
    }
    if (targetId == 0 || !_fleet.removeRoverById(targetId, true)) {
      _server.send(404, "application/json",
                   "{\"status\":\"error\",\"message\":\"Rover nao encontrado "
                   "na frota\"}");
      return;
    }
    if (_display) {
      _display->setRoverListIdx(0, _fleet.getRovers().size());
      _display->showFeedback("ROVER REMOVIDO VIA WEB", 1500);
      if (_display->getCurrentPage() == BASE_PAGE_ROVER_MENU ||
          _display->getCurrentPage() == BASE_PAGE_ROVER_MODE ||
          _display->getCurrentPage() == BASE_PAGE_ROVER_REMOVE ||
          _display->getCurrentPage() == BASE_PAGE_ROVER_CONTROL) {
        _display->setPage(BASE_PAGE_ROVER_LIST);
      }
    }
    JsonDocument resp;
    resp["status"] = "ok";
    resp["removed_id"] = targetId;
    resp["rover_count"] = _fleet.getRovers().size();
    resp["selected_rover_id"] = _fleet.getSelectedRoverId();
    String out;
    serializeJson(resp, out);
    _server.send(200, "application/json", out);
  }

  void handleApiMissionClear() {
    _fleet.clearRovers();
    _fleet.setOperationState(BASE_OP_WAITING_ROVERS, true);
    _server.send(200, "application/json",
                 "{\"status\":\"ok\",\"message\":\"Missao reiniciada e lista "
                 "em espera\"}");
  }

  void handleApiDisplayGet() {
    bool joyScr = _display ? _display->isJoystickScreenEnabled() : false;
    uint8_t bright = _display ? _display->getBrightness() : 85;
    Preferences prefs;
    if (prefs.begin("base_display", true)) {
      joyScr = prefs.getBool("joy_scr", joyScr);
      bright = prefs.getUChar("brightness", bright);
      prefs.end();
    }
    JsonDocument doc;
    doc["joy_screen"] = joyScr;
    doc["page_count"] = joyScr ? 4 : 3;
    doc["screen_brightness"] = bright;
    doc["brightness"] = bright;
    doc["c6_led_brightness"] = _fleet.getC6LedBrightness();
    JsonArray c6Cols = doc["c6_mode_colors"].to<JsonArray>();
    for (uint8_t i = 0; i < FleetManager::C6_LED_MODE_COUNT; i++) {
      c6Cols.add(_fleet.getC6ModeColor(i));
    }
    JsonArray rLedAnims = doc["rover_led_mode_anims"].to<JsonArray>();
    for (uint8_t i = 0; i < 7; i++) {
      rLedAnims.add(_fleet.getRoverLedModeAnim(i));
    }
    String out;
    serializeJson(doc, out);
    _server.send(200, "application/json", out);
  }

  void handleApiC6LedControl() {
    bool changed = false;
    String msg = "Configuração do LED do Coprocessador C6 atualizada";

    if (_server.hasArg("val") || _server.hasArg("brightness")) {
      int v = _server.hasArg("val") ? _server.arg("val").toInt()
                                    : _server.arg("brightness").toInt();
      if (v < 0)
        v = 0;
      if (v > 100)
        v = 100;
      _fleet.setC6LedBrightness((uint8_t)v);
      changed = true;
      if (_commandQueueCb) {
        String cmd = "CMD:C6LED:BRIGHT:" + String(v);
        _commandQueueCb(cmd.c_str());
      }
      msg = "Intensidade do LED C6 ajustada para " + String(v) + "%";
    } else if (_server.hasArg("plain")) {
      JsonDocument doc;
      DeserializationError err = deserializeJson(doc, _server.arg("plain"));
      if (err) {
        _server.send(400, "application/json",
                     "{\"success\":false,\"msg\":\"JSON inválido\"}");
        return;
      }

      if (doc["reset_defaults"] | false) {
        _fleet.resetC6ModeColorsDefault();
        _fleet.setC6LedBrightness(80);
        changed = true;
        if (_commandQueueCb) {
          String cmd = _fleet.buildC6LedCfgCommand();
          _commandQueueCb(cmd.c_str());
        }
        msg = "Cores e intensidade padrão do LED C6 repostas!";
      } else {
        bool sendFullCfg = false;
        if (!doc["brightness"].isNull() || !doc["c6_led_brightness"].isNull()) {
          int v = (int)_fleet.getC6LedBrightness();
          if (!doc["brightness"].isNull()) {
            v = doc["brightness"].as<int>();
          } else if (!doc["c6_led_brightness"].isNull()) {
            v = doc["c6_led_brightness"].as<int>();
          }
          if (v < 0)
            v = 0;
          if (v > 100)
            v = 100;
          _fleet.setC6LedBrightness((uint8_t)v);
          changed = true;
          if (doc["colors"].isNull() && doc["mode_colors"].isNull() &&
              doc["mode_idx"].isNull() && doc["mode_index"].isNull()) {
            if (_commandQueueCb) {
              String cmd = "CMD:C6LED:BRIGHT:" + String(v);
              _commandQueueCb(cmd.c_str());
            }
          } else {
            sendFullCfg = true;
          }
          msg = "Intensidade do LED C6 ajustada para " + String(v) + "%";
        }

        if ((!doc["mode_idx"].isNull() || !doc["mode_index"].isNull()) &&
            (doc["color"].is<const char *>() ||
             doc["hex"].is<const char *>())) {
          int idx = !doc["mode_idx"].isNull() ? doc["mode_idx"].as<int>()
                                              : doc["mode_index"].as<int>();
          String hex = doc["color"].is<const char *>()
                           ? String(doc["color"].as<const char *>())
                           : String(doc["hex"].as<const char *>());
          if (idx >= 0 && idx < FleetManager::C6_LED_MODE_COUNT) {
            _fleet.setC6ModeColor((uint8_t)idx, hex);
            String cleanHex = _fleet.getC6ModeColor((uint8_t)idx);
            changed = true;
            if (!sendFullCfg && _commandQueueCb) {
              String h =
                  cleanHex.startsWith("#") ? cleanHex.substring(1) : cleanHex;
              String cmd = "CMD:C6LED:MODE:" + String(idx) + ":" + h;
              _commandQueueCb(cmd.c_str());
            }
            msg = "Cor do modo #" + String(idx + 1) + " guardada (" + cleanHex +
                  ")";
          }
        }

        if (doc["colors"].is<JsonArray>() ||
            doc["mode_colors"].is<JsonArray>()) {
          JsonArray arr = doc["colors"].is<JsonArray>()
                              ? doc["colors"].as<JsonArray>()
                              : doc["mode_colors"].as<JsonArray>();
          uint8_t idx = 0;
          for (JsonVariant v : arr) {
            if (idx >= FleetManager::C6_LED_MODE_COUNT)
              break;
            if (v.is<const char *>()) {
              _fleet.setC6ModeColor(idx, String(v.as<const char *>()));
            }
            idx++;
          }
          changed = true;
          sendFullCfg = true;
          msg = "Todas as cores e intensidade do LED C6 foram guardadas!";
        }

        if (sendFullCfg && _commandQueueCb) {
          String cmd = _fleet.buildC6LedCfgCommand();
          _commandQueueCb(cmd.c_str());
        }

        if (doc["test_color"].is<const char *>() ||
            doc["test_hex"].is<const char *>()) {
          const char *rawTest = doc["test_color"].is<const char *>()
                                    ? doc["test_color"].as<const char *>()
                                    : doc["test_hex"].as<const char *>();
          String testHex =
              FleetManager::normalizeHexColor(String(rawTest), "#38BDF8");
          String h = testHex.startsWith("#") ? testHex.substring(1) : testHex;
          if (_commandQueueCb) {
            String cmd = "CMD:C6LED:TEST:" + h;
            _commandQueueCb(cmd.c_str());
          }
          msg = "A testar cor " + testHex + " no LED C6...";
        }
      }
    }

    if (changed) {
      _fleet.saveMissionConfig();
    }

    JsonDocument res;
    res["success"] = true;
    res["c6_led_brightness"] = _fleet.getC6LedBrightness();
    JsonArray cols = res["c6_mode_colors"].to<JsonArray>();
    for (uint8_t i = 0; i < FleetManager::C6_LED_MODE_COUNT; i++) {
      cols.add(_fleet.getC6ModeColor(i));
    }
    res["msg"] = msg;
    String out;
    serializeJson(res, out);
    _server.send(200, "application/json", out);
  }

  void handleApiRoverLedAnims() {
    uint8_t selId = _fleet.getSelectedRoverId();
    if (_server.method() == HTTP_GET && !_server.hasArg("plain")) {
      uint8_t qRid = _server.hasArg("rover_id")
                         ? (uint8_t)_server.arg("rover_id").toInt()
                         : selId;
      JsonDocument res;
      res["success"] = true;
      res["rover_id"] = qRid;
      JsonArray arr = res["rover_led_mode_anims"].to<JsonArray>();
      for (uint8_t i = 0; i < 7; i++) {
        arr.add(_fleet.getRoverLedModeAnim(i, qRid));
      }
      String out;
      serializeJson(res, out);
      _server.send(200, "application/json", out);
      return;
    }

    JsonDocument doc;
    if (_server.hasArg("plain")) {
      DeserializationError err = deserializeJson(doc, _server.arg("plain"));
      if (err) {
        _server.send(400, "application/json",
                     "{\"success\":false,\"msg\":\"JSON inválido\"}");
        return;
      }
    }

    bool broadcast = doc["broadcast"] | false;
    int rawRid = doc["rover_id"] | (broadcast ? 255 : (selId > 0 ? selId : 255));
    uint8_t targetId = (rawRid <= 0 || rawRid >= 255 || broadcast)
                           ? 0xFF
                           : (uint8_t)rawRid;
    bool sendLora = doc["send_lora"].isNull() ? true : doc["send_lora"].as<bool>();

    uint8_t masks[7];
    for (uint8_t i = 0; i < 7; i++) {
      masks[i] = _fleet.getRoverLedModeAnim(i, targetId);
    }

    String msg = "Configuração de animações náuticas enviada!";
    if (doc["reset_defaults"] | false) {
      _fleet.resetRoverLedModeAnimsDefault(targetId);
      for (uint8_t i = 0; i < 7; i++) {
        masks[i] = DEFAULT_ROVER_LED_MODE_ANIMS[i];
      }
      _fleet.saveMissionConfig();
      msg = (targetId == 0xFF)
                ? "Animações náuticas padrão repostas e enviadas via LoRa para TODOS os Rovers!"
                : ("Animações náuticas padrão repostas e enviadas via LoRa para ROVER-" +
                   String(targetId) + "!");
    } else if (doc["led_mode_anims"].is<JsonArray>() ||
               doc["rover_led_mode_anims"].is<JsonArray>()) {
      JsonArray arr = doc["led_mode_anims"].is<JsonArray>()
                          ? doc["led_mode_anims"].as<JsonArray>()
                          : doc["rover_led_mode_anims"].as<JsonArray>();
      uint8_t idx = 0;
      for (JsonVariant v : arr) {
        if (idx >= 7)
          break;
        if (v.is<int>()) {
          masks[idx] = (uint8_t)(v.as<int>() & 0x7F);
        }
        idx++;
      }
      _fleet.setRoverLedModeAnims(masks, targetId, true);
      msg = (targetId == 0xFF)
                ? "Animações náuticas por modo guardadas e colocadas na fila LoRa para TODOS os Rovers!"
                : ("Animações náuticas por modo guardadas e colocadas na fila LoRa para ROVER-" +
                   String(targetId) + "!");
    }

    if (sendLora) {
      _fleet.queueRoverLedModeAnims(targetId, masks);
      if (targetId == 0xFF) {
        for (const auto &r : _fleet.getRovers()) {
          _fleet.queueRoverLedModeAnims(r.id, masks);
        }
      }
    }

    JsonDocument res;
    res["success"] = true;
    res["rover_id"] = targetId;
    res["msg"] = msg;
    JsonArray outArr = res["rover_led_mode_anims"].to<JsonArray>();
    for (uint8_t i = 0; i < 7; i++) {
      outArr.add(masks[i]);
    }
    String out;
    serializeJson(res, out);
    _server.send(200, "application/json", out);
  }

  void handleApiPortalConfigGet() {
    JsonDocument res;
    res["status"] = "ok";
    res["api_key_configured"] = _fleet.hasPortalApiKey();
    res["api_key_masked"] = _fleet.getPortalApiKeyMasked();
    res["api_key_length"] = _fleet.getPortalApiKey().length();
    res["endpoint"] = WINDDRAGONS_API_URL;
    String out;
    serializeJson(res, out);
    _server.send(200, "application/json", out);
  }

  void handleApiPortalConfigPost() {
    bool hasKeyField = false;
    bool clearFlag = false;
    String newKey;

    if (_server.hasArg("plain")) {
      JsonDocument doc;
      DeserializationError err = deserializeJson(doc, _server.arg("plain"));
      if (err) {
        _server.send(400, "application/json",
                     "{\"status\":\"error\",\"success\":false,\"message\":\"JSON inválido\"}");
        return;
      }
      clearFlag = doc["clear"] | false;
      if (doc["api_key"].is<const char *>()) {
        newKey = doc["api_key"].as<const char *>();
        hasKeyField = true;
      }
    } else if (_server.hasArg("api_key")) {
      newKey = _server.arg("api_key");
      hasKeyField = true;
    }

    if (clearFlag) {
      _fleet.setPortalApiKey("", true);
    } else if (hasKeyField) {
      _fleet.setPortalApiKey(newKey, true);
    } else {
      _server.send(400, "application/json",
                   "{\"status\":\"error\",\"success\":false,\"message\":\"Campo 'api_key' em falta\"}");
      return;
    }

    if (_network) {
      _network->triggerImmediateSync();
    }

    JsonDocument res;
    res["status"] = "ok";
    res["success"] = true;
    res["api_key_configured"] = _fleet.hasPortalApiKey();
    res["api_key_masked"] = _fleet.getPortalApiKeyMasked();
    res["api_key_length"] = _fleet.getPortalApiKey().length();
    res["message"] = _fleet.hasPortalApiKey()
                         ? "API Key guardada com sucesso!"
                         : "API Key removida.";
    String out;
    serializeJson(res, out);
    _server.send(200, "application/json", out);
  }

  void handleApiPortalLastJson() {
    JsonDocument res;
    res["status"] = "ok";
    res["http_status"] = _network ? _network->getLastHttpStatus() : 0;
    res["sync_success"] = _network ? _network->isSyncSuccess() : false;
    res["success_count"] = _network ? _network->getSuccessCount() : 0;
    res["fail_count"] = _network ? _network->getFailCount() : 0;
    res["last_response_ms"] = _network ? _network->getLastResponseMs() : 0;
    res["uptime_ms"] = millis();
    res["endpoint"] = WINDDRAGONS_API_URL;
    res["response_json"] = _network ? _network->getLastResponseJson() : "";
    res["request_json"] = _network ? _network->getLastRequestJson() : "";
    String out;
    serializeJson(res, out);
    _server.send(200, "application/json", out);
  }

  void handleApiDisplayPost() {
    if (!_server.hasArg("plain")) {
      _server.send(400, "application/json",
                   "{\"status\":\"error\",\"msg\":\"Sem payload\"}");
      return;
    }
    JsonDocument doc;
    DeserializationError err = deserializeJson(doc, _server.arg("plain"));
    if (err) {
      _server.send(400, "application/json",
                   "{\"status\":\"error\",\"msg\":\"JSON invalido\"}");
      return;
    }
    bool joyScr = _display ? _display->isJoystickScreenEnabled() : false;
    uint8_t bright = _display ? _display->getBrightness() : 85;
    bool hasJoy = false;
    bool hasBright = false;

    Preferences prefs;
    if (prefs.begin("base_display", false)) {
      if (!doc["joy_screen"].isNull()) {
        joyScr = doc["joy_screen"].as<bool>();
        prefs.putBool("joy_scr", joyScr);
        hasJoy = true;
      }
      if (!doc["screen_brightness"].isNull() || !doc["brightness"].isNull()) {
        int bVal = !doc["screen_brightness"].isNull()
                       ? doc["screen_brightness"].as<int>()
                       : doc["brightness"].as<int>();
        bright = (uint8_t)constrain(bVal, 0, 100);
        prefs.putUChar("brightness", bright);
        hasBright = true;
      }
      prefs.end();
    }
    if (hasJoy && _display) {
      _display->setJoystickScreenEnabled(joyScr);
      Serial.printf("[BASE CONFIG] 4º Ecra (Teste Joystick): %s\n",
                    joyScr ? "ATIVADO" : "DESATIVADO");
    }
    if (hasBright && _display) {
      _display->setBrightness(bright);
      Serial.printf("[BASE CONFIG] Brilho do Ecra: %u%%\n", bright);
    }

    JsonDocument res;
    res["status"] = "ok";
    res["joy_screen"] = joyScr;
    res["screen_brightness"] = bright;
    res["brightness"] = bright;
    String out;
    serializeJson(res, out);
    _server.send(200, "application/json", out);
  }

  void handleApiDisplayBrightness() {
    uint8_t val = _display ? _display->getBrightness() : 85;
    if (_server.hasArg("val")) {
      val = _server.arg("val").toInt();
    } else if (_server.hasArg("plain")) {
      JsonDocument doc;
      DeserializationError err = deserializeJson(doc, _server.arg("plain"));
      if (!err) {
        if (!doc["screen_brightness"].isNull())
          val = (uint8_t)constrain(doc["screen_brightness"].as<int>(), 0, 100);
        else if (!doc["brightness"].isNull())
          val = (uint8_t)constrain(doc["brightness"].as<int>(), 0, 100);
      }
    }
    if (val > 100)
      val = 100;

    if (_display) {
      _display->saveBrightness(val);
    } else {
      Preferences prefs;
      if (prefs.begin("base_display", false)) {
        prefs.putUChar("brightness", val);
        prefs.end();
      }
    }

    JsonDocument res;
    res["success"] = true;
    res["screen_brightness"] = val;
    res["brightness"] = val;
    res["msg"] = "Brilho do ecrã ajustado para " + String(val) + "%";
    String out;
    serializeJson(res, out);
    _server.send(200, "application/json", out);
  }

  void handleApiScan() {
    const auto &scanned = _wifi.scanNetworks();
    JsonDocument doc;
    JsonArray arr = doc.to<JsonArray>();

    for (const auto &sn : scanned) {
      JsonObject item = arr.add<JsonObject>();
      item["ssid"] = sn.ssid;
      item["rssi"] = sn.rssi;
      item["secure"] = !sn.open;
    }

    String res;
    serializeJson(doc, res);
    _server.send(200, "application/json", res);
  }

  void handleApiWifiSave() {
    if (!_server.hasArg("plain")) {
      _server.send(400, "application/json", "{\"error\":\"Missing body\"}");
      return;
    }
    JsonDocument doc;
    DeserializationError err = deserializeJson(doc, _server.arg("plain"));
    if (err) {
      _server.send(400, "application/json", "{\"error\":\"Invalid JSON\"}");
      return;
    }

    String ssid = doc["ssid"] | "";
    String pass = doc["password"].is<const char *>()
                      ? String(doc["password"].as<const char *>())
                      : String(doc["pass"] | "");
    bool isDef = doc["is_default"] | false;

    if (ssid.length() == 0) {
      _server.send(400, "application/json", "{\"error\":\"SSID vazio\"}");
      return;
    }

    _wifi.addOrUpdateNetwork(ssid, pass, isDef);
    _server.send(200, "application/json",
                 "{\"msg\":\"Rede WiFi guardada com sucesso!\"}");
  }

  void handleApiWifiSetDefault() {
    if (!_server.hasArg("plain")) {
      _server.send(400, "application/json", "{\"error\":\"Missing body\"}");
      return;
    }
    JsonDocument doc;
    deserializeJson(doc, _server.arg("plain"));
    String ssid = doc["ssid"] | "";
    _wifi.setDefault(ssid);
    _server.send(200, "application/json",
                 "{\"msg\":\"Rede padrao atualizada!\"}");
  }

  void handleApiWifiDelete() {
    if (!_server.hasArg("plain")) {
      _server.send(400, "application/json", "{\"error\":\"Missing body\"}");
      return;
    }
    JsonDocument doc;
    deserializeJson(doc, _server.arg("plain"));
    String ssid = doc["ssid"] | "";
    _wifi.removeNetwork(ssid);
    _server.send(200, "application/json", "{\"msg\":\"Rede removida!\"}");
  }

  void handleApiWifiConnect() {
    if (!_server.hasArg("plain")) {
      _server.send(400, "application/json", "{\"error\":\"Missing body\"}");
      return;
    }
    JsonDocument doc;
    DeserializationError err = deserializeJson(doc, _server.arg("plain"));
    if (err) {
      _server.send(400, "application/json", "{\"error\":\"JSON invalido\"}");
      return;
    }
    String ssid = doc["ssid"] | "";
    if (ssid.length() == 0) {
      _server.send(400, "application/json", "{\"error\":\"SSID vazio\"}");
      return;
    }

    _server.send(200, "application/json",
                 "{\"msg\":\"A iniciar ligacao a '" + ssid +
                     "'... Verifique o visor LCD da Base.\"}");
    delay(400);

    bool ok = _wifi.connectTo(ssid, 10000);
    if (!ok) {
      Serial.println(
          "[BASE] Ligacao manual falhou. A restaurar Ponto de Acesso...");
      _wifi.startAccessPoint("WindDragons-Base", "12345678");
    }
  }

  void handleApiWifiReconnect() {
    _server.send(
        200, "application/json",
        "{\"msg\":\"A reiniciar WiFi para tentar ligar em modo cliente...\"}");
    delay(500);
    _wifi.autoConnect();
  }

  void handleApiActuator() {
    if (!_server.hasArg("plain")) {
      _server.send(400, "application/json", "{\"error\":\"Missing body\"}");
      return;
    }
    JsonDocument doc;
    deserializeJson(doc, _server.arg("plain"));

    uint8_t targetRid = doc["rover_id"] | _fleet.getSelectedRoverId();
    if (targetRid == 0)
      targetRid = 1;
    if (targetRid != BROADCAST_ROVER_ID) {
      _webTargetRoverId = targetRid;
      _fleet.cancelPendingForRover(targetRid, true);
    }

    _webThrottle = constrain(doc["throttle"] | 0, -100, 100);
    _webRudder = constrain(doc["rudder"] | 0, -100, 100);
    _webAnchorJog = constrain(doc["anchor_jog"] | 0, -1, 1);
    _lastWebControlTime = millis();
    _webControlActive = true;
    _webControlBurstCount = 8;
    if (_currentNavModePtr) {
      *_currentNavModePtr = MOTOR_MANUAL;
    }

    _server.send(200, "application/json", "{\"status\":\"ok\"}");
  }

  void handleApiAction() {
    if (!_server.hasArg("plain")) {
      _server.send(400, "application/json", "{\"error\":\"Missing body\"}");
      return;
    }
    JsonDocument doc;
    DeserializationError err = deserializeJson(doc, _server.arg("plain"));
    if (err) {
      _server.send(400, "application/json", "{\"error\":\"JSON invalido\"}");
      return;
    }

    uint8_t action = doc["action"] | 0;
    uint8_t targetRid = doc["rover_id"] | _fleet.getSelectedRoverId();
    if (targetRid == 0)
      targetRid = 1;
    uint16_t depth = doc["depth_cm"] | 0;
    uint16_t duration = doc["duration_s"] | 0;
    bool force = doc["force"] | false;

    double lat = doc["lat"] | (doc["target_lat"] | 0.0);
    double lng = doc["lng"] | (doc["target_lng"] | 0.0);
    int32_t latDeg7 = static_cast<int32_t>(round(lat * 10000000.0));
    int32_t lngDeg7 = static_cast<int32_t>(round(lng * 10000000.0));

    // Se foram fornecidas coordenadas e nenhuma ação específica foi
    // selecionada, define ACTION_NAVIGATE (6)
    if (action == 0 && (latDeg7 != 0 || lngDeg7 != 0)) {
      action = ACTION_NAVIGATE;
    }

    FleetRover *r = (targetRid != BROADCAST_ROVER_ID)
                        ? _fleet.getRoverById(targetRid)
                        : nullptr;
    SafeRoutePlan navPlan;
    memset(&navPlan, 0, sizeof(navPlan));
    String msg;

    if (action == ACTION_STOP) {
      clearWebControl();
      if (_currentNavModePtr) {
        *_currentNavModePtr = MOTOR_IDLE;
      }
      _fleet.queueEmergencyStop(targetRid, _fleet.nextCommandId());
      msg = (targetRid == BROADCAST_ROVER_ID)
                ? "PARAGEM DE EMERGÊNCIA colocada em prioridade máxima para TODOS os Rovers"
                : ("PARAGEM DE EMERGÊNCIA colocada em prioridade máxima para ROVER-" +
                   String(targetRid));
    } else if (action == ACTION_NAVIGATE && (latDeg7 != 0 || lngDeg7 != 0)) {
      clearWebControl();
      bool ok = _fleet.queueSafeNavigate(targetRid, _fleet.nextCommandId(),
                                         lat, lng, force, navPlan);
      if (!ok && navPlan.target_blocked) {
        JsonDocument errDoc;
        errDoc["status"] = "blocked";
        errDoc["requires_force"] = true;
        errDoc["zone"] = navPlan.blocked_zone_name;
        errDoc["rover_id"] = targetRid;
        errDoc["msg"] = String("Destino dentro de zona interdita ativa (") +
                        navPlan.blocked_zone_name + ").";
        String errOut;
        serializeJson(errDoc, errOut);
        _server.send(409, "application/json", errOut);
        return;
      }
      if (_currentNavModePtr)
        *_currentNavModePtr = MOTOR_MOVING_TO_TARGET;
      if (navPlan.detour) {
        msg = "Rota segura com desvio (" + String(navPlan.waypoint_count) +
              " waypoints) enviada para ROVER-" + String(targetRid);
      } else {
        msg = "Comando '" + String(get_action_str(action)) +
              "' colocado na fila LoRa para ROVER-" + String(targetRid);
      }
    } else if (action == ACTION_RTL) {
      clearWebControl();
      if (_currentNavModePtr) {
        *_currentNavModePtr = MOTOR_RTL;
      }
      if (targetRid == BROADCAST_ROVER_ID) {
        bool hasZones = (_fleet.getActiveNoGoZoneCount() > 0);
        if (!hasZones) {
          _fleet.queueCommand(BROADCAST_ROVER_ID, _fleet.nextCommandId(),
                              ACTION_RTL, 0, 0, latDeg7, lngDeg7);
        }
        uint8_t detourCnt = 0;
        for (const auto &rv : _fleet.getRovers()) {
          SafeRoutePlan rtlPlan;
          _fleet.queueSafeRtl(rv.id, _fleet.nextCommandId(), lat, lng, rtlPlan);
          if (rtlPlan.detour)
            detourCnt++;
        }
        if (detourCnt > 0) {
          navPlan.detour = true;
          msg = "RETURN HOME (RTL) com desvio seguro em " + String(detourCnt) +
                " bóia(s)";
        } else {
          msg = "RETURN HOME (RTL) enviado para TODAS as bóias (" +
                String(_fleet.getRovers().size()) +
                (hasZones ? ")" : " + broadcast)");
        }
      } else {
        _fleet.queueSafeRtl(targetRid, _fleet.nextCommandId(), lat, lng,
                            navPlan);
        if (navPlan.detour) {
          msg = "RETURN HOME (RTL) com desvio seguro (" +
                String(navPlan.waypoint_count) + " waypoints) para ROVER-" +
                String(targetRid);
        } else {
          msg = "Comando '" + String(get_action_str(action)) +
                "' colocado na fila LoRa para ROVER-" + String(targetRid);
          if (r && !r->home_set && latDeg7 == 0 && lngDeg7 == 0) {
            msg += " (AVISO: Home RTL ainda nao confirmado)";
          }
        }
      }
    } else if (action == ACTION_REPOSITION_BUOY) {
      clearWebControl();
      if (lat == 0.0 && lng == 0.0 && r) {
        lat = r->target_lat;
        lng = r->target_lng;
      }
      bool ok = _fleet.queueSafeReposition(
          targetRid, _fleet.nextCommandId(), lat, lng, depth, force, navPlan);
      if (!ok && navPlan.target_blocked) {
        JsonDocument errDoc;
        errDoc["status"] = "blocked";
        errDoc["requires_force"] = true;
        errDoc["zone"] = navPlan.blocked_zone_name;
        errDoc["rover_id"] = targetRid;
        errDoc["msg"] = String("Alvo de recolocacao dentro de zona interdita ativa (") +
                        navPlan.blocked_zone_name + ").";
        String errOut;
        serializeJson(errDoc, errOut);
        _server.send(409, "application/json", errOut);
        return;
      }
      latDeg7 = static_cast<int32_t>(round(lat * 10000000.0));
      lngDeg7 = static_cast<int32_t>(round(lng * 10000000.0));
      if (r) {
        r->anchor_drag_alert = false;
        r->reposition_state = REPOS_RETRACTING_ANCHOR;
      }
      msg = "Recolocacao aprovada para ROVER-" + String(targetRid) +
            " (1. Recolher ancora -> 2. Navegar -> 3. Re-ancorar)";
    } else if (action == ACTION_DISMISS_DRAG) {
      if (r) {
        r->anchor_drag_alert = false;
        r->reposition_state = REPOS_DISMISSED;
      }
      _fleet.queueCommand(targetRid, _fleet.nextCommandId(), action, depth,
                          duration, latDeg7, lngDeg7);
      msg = "Deriva aceite para ROVER-" + String(targetRid) +
            " (nova referencia definida)";
    } else {
      if (r && (lat != 0.0 || lng != 0.0)) {
        r->target_lat = lat;
        r->target_lng = lng;
      }
      if (action == ACTION_HOLD_STATION) {
        clearWebControl();
        if (_currentNavModePtr)
          *_currentNavModePtr = MOTOR_HOLDING_STATION;
      } else if (action == ACTION_DROP_ANCHOR) {
        clearWebControl();
        if (_currentNavModePtr)
          *_currentNavModePtr = MOTOR_ANCHORED;
      } else if (action == ACTION_NAVIGATE) {
        clearWebControl();
        if (_currentNavModePtr)
          *_currentNavModePtr = MOTOR_MOVING_TO_TARGET;
      } else if (action == ACTION_MANUAL) {
        clearWebControl();
        if (_currentNavModePtr)
          *_currentNavModePtr = MOTOR_MANUAL;
      } else if (action == ACTION_RETRIEVE_ANCHOR) {
        clearWebControl();
        if (_currentNavModePtr)
          *_currentNavModePtr = MOTOR_IDLE;
      } else if (action == ACTION_SET_HOME) {
        _fleet.recordRoverHome(targetRid, lat, lng);
      }
      _fleet.queueCommand(targetRid, _fleet.nextCommandId(), action, depth,
                          duration, latDeg7, lngDeg7);
      msg = "Comando '" + String(get_action_str(action)) +
            "' colocado na fila LoRa para ROVER-" + String(targetRid);
    }

    if (latDeg7 != 0 || lngDeg7 != 0) {
      msg += " (Alvo: " + String(lat, 6) + ", " + String(lng, 6) + ")";
    }
    JsonDocument respDoc;
    respDoc["status"] = "queued";
    respDoc["msg"] = msg;
    respDoc["rover_id"] = targetRid;
    respDoc["action"] = action;
    respDoc["lat"] = serialized(String(lat, 6));
    respDoc["lng"] = serialized(String(lng, 6));
    if (navPlan.detour) {
      respDoc["detour"] = true;
      respDoc["waypoints"] = navPlan.waypoint_count;
      respDoc["extra_m"] = (navPlan.total_dist_m > navPlan.direct_dist_m)
                               ? (navPlan.total_dist_m - navPlan.direct_dist_m)
                               : 0;
    }
    String respOut;
    serializeJson(respDoc, respOut);
    _server.send(200, "application/json", respOut);
  }

  void handleApiSelectRover() {
    if (!_server.hasArg("plain")) {
      _server.send(400, "application/json", "{\"error\":\"Missing body\"}");
      return;
    }
    JsonDocument doc;
    deserializeJson(doc, _server.arg("plain"));
    uint8_t rid = doc["rover_id"] | 0;

    _fleet.selectRoverById(rid);
    if (rid == 0) {
      Serial.println(
          "[BASE] Rover desselecionado via Web (Nenhum rover selecionado)");
    } else {
      Serial.printf("[BASE] Rover %u selecionado via Web\n", rid);
    }
    _server.send(200, "application/json",
                 "{\"status\":\"ok\",\"selected_rover_id\":" + String(rid) +
                     "}");
  }

  // -------------------------------------------------------------
  // PÁGINA 5: EXPLORADOR DO CARTÃO MICROSD (BASE STATION)
  // -------------------------------------------------------------
  void handleSdPage() {
    String html = getHtmlHeader("Explorador do Cartão MicroSD", "sd");

    bool sdOk = _sd && _sd->isReady();
    uint64_t totalMb = sdOk ? (_sd->getTotalBytes() / (1024ULL * 1024ULL)) : 0;
    uint64_t usedMb = sdOk ? (_sd->getUsedBytes() / (1024ULL * 1024ULL)) : 0;
    uint64_t freeMb = sdOk ? (_sd->getFreeBytes() / (1024ULL * 1024ULL)) : 0;
    uint8_t usedPct =
        (totalMb > 0) ? (uint8_t)((usedMb * 100ULL) / totalMb) : 0;

    html += "<div class='card'>";
    html += "<div class='card-title'><span>💾 Armazenamento MicroSD - Base "
            "Station</span>";
    if (sdOk) {
      html += "<span class='badge' "
              "style='background:#065f46;color:#6ee7b7;'>FAT32 PRONTO</span>";
    } else {
      html += "<span class='badge' "
              "style='background:#7f1d1d;color:#fca5a5;'>NÃO DETETADO</span>";
    }
    html += "</div>";

    if (!sdOk) {
      html += "<div style='padding:20px;text-align:center;'>";
      html +=
          "<p "
          "style='color:var(--yellow);font-size:1.1rem;margin-bottom:8px;'>⚠️ "
          "Cartão MicroSD não detetado ou não montado na Base Station.</p>";
      html += "<p style='color:var(--muted);font-size:0.875rem;'>Insira um "
              "cartão formatado em FAT32 no slot MicroSD da Base Station e "
              "reinicie o dispositivo.</p>";
      html += "</div></div>";
      html += getHtmlFooter();
      _server.send(200, "text/html", html);
      return;
    }

    // Barra de progresso do Cartão
    html += "<div "
            "style='display:flex;justify-content:space-between;align-items:"
            "baseline;flex-wrap:wrap;gap:8px;font-size:0.875rem;margin-bottom:"
            "8px;'>";
    html += "<span style='color:var(--muted);'>Espaço Utilizado: <strong "
            "style='color:var(--text);font-size:0.95rem;'>" +
            String((uint32_t)usedMb) + " MB</strong> de " +
            String((uint32_t)totalMb) + " MB (" + String(usedPct) + "%)</span>";
    html += "<span style='color:var(--muted);'>Livre: <strong "
            "style='color:var(--green);font-size:0.95rem;'>" +
            String((uint32_t)freeMb) + " MB</strong></span>";
    html += "</div>";
    html += "<div class='progress-bg' style='height:10px;margin-top:0;'><div "
            "class='progress-bar' style='width:" +
            String(usedPct) + "%;background:var(--primary);'></div></div>";
    html += "</div>";

    // Card Explorador
    html += "<div class='card'>";
    html +=
        "<div class='card-title' style='margin-bottom:10px;'><span>Explorador "
        "de Ficheiros (/www/base/ & Logs)</span></div>";

    // Barra de Ações & Breadcrumbs
    html += "<div "
            "style='display:flex;gap:8px;align-items:center;flex-wrap:wrap;"
            "margin-bottom:14px;'>";
    html += "<button onclick='loadDir(\"/\")' class='btn btn-secondary' "
            "style='padding:6px 12px;'>📁 Raiz (/)</button>";
    html += "<button onclick='loadDir(\"/www\")' class='btn btn-secondary' "
            "style='padding:6px 12px;'>🌐 /www</button>";
    html += "<button onclick='loadDir(\"/www/base\")' class='btn btn-primary' "
            "style='padding:6px 12px;'>🏠 /www/base</button>";
    html += "<button onclick='createNewDir()' class='btn btn-secondary' "
            "style='padding:6px 12px;'>➕ Nova Pasta</button>";
    html += "<span id='curDirLabel' "
            "style='color:var(--primary);font-weight:700;font-size:0.9rem;"
            "margin-left:auto;'>/</span>";
    html += "</div>";

    // Tabela de ficheiros
    html +=
        "<div id='fileListWrap' style='background:rgba(0,0,0,0.25);border:1px "
        "solid "
        "var(--card-border);border-radius:10px;padding:8px;min-height:160px;'>";
    html += "<p style='color:var(--muted);text-align:center;padding:20px;'>A "
            "carregar ficheiros do cartão SD...</p>";
    html += "</div>";

    // Upload Form
    html += "<div style='margin-top:20px;padding-top:16px;border-top:1px solid "
            "var(--card-border);'>";
    html += "<div class='stat-label' style='margin-bottom:8px;'>Carregar Novo "
            "Ficheiro para a Pasta Atual:</div>";
    html += "<form id='upForm' method='POST' action='/api/sd/upload' "
            "enctype='multipart/form-data' "
            "style='display:flex;gap:10px;align-items:center;flex-wrap:wrap;'>";
    html += "<input type='hidden' id='upDir' name='dir' value='/'>";
    html += "<input type='file' id='upFile' name='file' required "
            "style='flex:1;min-width:200px;margin:0;'>";
    html += "<button type='submit' class='btn btn-primary'>⬆ Enviar "
            "Ficheiro</button>";
    html += "</form></div>";

    html += "</div>";

    // Script interativo
    html += "<script>";
    html += "let curPath='/';";
    html += "function loadDir(dir){";
    html += "curPath=dir;";
    html += "document.getElementById('curDirLabel').innerText=curPath;";
    html += "document.getElementById('upDir').value=curPath;";
    html += "const w=document.getElementById('fileListWrap');";
    html += "w.innerHTML='<p "
            "style=\"color:var(--muted);text-align:center;padding:20px;\">A "
            "ler diretoria...</p>';";
    html += "fetch('/api/sd/"
            "list?dir='+encodeURIComponent(curPath)).then(r=>r.json()).then("
            "data=>{";
    html += "if(!data.files||!data.files.length){w.innerHTML='<p "
            "style=\"color:var(--muted);text-align:center;padding:20px;\">"
            "Pasta vazia.</p>';return;}";
    html += "let "
            "t='<table><thead><tr><th>Nome</th><th>Tipo</th><th>Tamanho</"
            "th><th>Ações</th></tr></thead><tbody>';";
    html += "if(curPath!=='/'){";
    html += "const upDir=curPath.substring(0,curPath.lastIndexOf('/'))||'/';";
    html +=
        "t+='<tr><td><a href=\"#\" onclick=\"loadDir(\\''+upDir+'\\');return "
        "false;\" "
        "style=\"color:var(--primary);text-decoration:none;font-weight:700;\">"
        "⬅ .. (Pasta Acima)</a></td><td>PASTA</td><td>-</td><td>-</td></tr>';";
    html += "}";
    html += "data.files.forEach(f=>{";
    html += "t+='<tr>';";
    html += "if(f.is_dir){";
    html += "t+='<td><a href=\"#\" onclick=\"loadDir(\\''+f.path+'\\');return "
            "false;\" "
            "style=\"color:var(--primary);text-decoration:none;font-weight:700;"
            "\">📁 '+f.name+'/</a></td><td>PASTA</td><td>-</td>';";
    html += "t+='<td><div class=\"btn-group\"><button "
            "onclick=\"deleteItem(\\''+f.path+'\\',true)\" class=\"btn "
            "btn-danger\" style=\"padding:4px "
            "8px;font-size:0.75rem;\">Eliminar</button></div></td>';";
    html += "}else{";
    html +=
        "t+='<td>📄 '+f.name+'</td><td>FICHEIRO</td><td>'+f.size+' B</td>';";
    html += "t+='<td><div class=\"btn-group\"><a "
            "href=\"/api/sd/download?file='+encodeURIComponent(f.path)+'\" "
            "class=\"btn btn-secondary\" style=\"padding:4px "
            "8px;font-size:0.75rem;\">Baixar</a><button "
            "onclick=\"deleteItem(\\''+f.path+'\\',false)\" class=\"btn "
            "btn-danger\" style=\"padding:4px "
            "8px;font-size:0.75rem;\">Eliminar</button></div></td>';";
    html += "}";
    html += "t+='</tr>';";
    html += "});";
    html += "t+='</tbody></table>';";
    html += "w.innerHTML=t;";
    html += "}).catch(()=>{w.innerHTML='<p "
            "style=\"color:var(--red);text-align:center;padding:20px;\">Erro "
            "ao ler o cartão SD.</p>';});";
    html += "}";
    html +=
        "function deleteItem(p,isDir){if(confirm('Eliminar \"'+p+'\" do cartão "
        "SD?')){fetch('/api/sd/"
        "delete',{method:'POST',headers:{'Content-Type':'application/"
        "json'},body:JSON.stringify({path:p,is_dir:isDir})}).then(r=>r.json())."
        "then(res=>{alert(res.msg);loadDir(curPath);});}}";
    html += "function createNewDir(){const name=prompt('Nome da nova "
            "pasta:');if(!name)return;const "
            "full=(curPath==='/'?'/'+name:(curPath+'/'+name));fetch('/api/sd/"
            "mkdir',{method:'POST',headers:{'Content-Type':'application/"
            "json'},body:JSON.stringify({dir:full})}).then(r=>r.json()).then("
            "res=>{alert(res.msg);loadDir(curPath);});}";
    html += "loadDir('/www/base');";
    html += "</script>";

    html += getHtmlFooter();
    _server.send(200, "text/html", html);
  }

  // -------------------------------------------------------------
  // APIS DO CARTÃO MICROSD
  // -------------------------------------------------------------
  void handleApiSdList() {
    String dir = "/";
    if (_server.hasArg("dir")) {
      dir = _server.arg("dir");
      if (!dir.startsWith("/"))
        dir = "/" + dir;
    }

    JsonDocument doc;
    doc["ready"] = (_sd && _sd->isReady());
    doc["current_dir"] = dir;
    doc["card_type"] = (_sd && _sd->isReady()) ? _sd->getCardTypeStr() : "NONE";
    doc["total_mb"] =
        (_sd && _sd->isReady())
            ? (uint32_t)(_sd->getTotalBytes() / (1024ULL * 1024ULL))
            : 0;
    doc["used_mb"] = (_sd && _sd->isReady())
                         ? (uint32_t)(_sd->getUsedBytes() / (1024ULL * 1024ULL))
                         : 0;
    doc["free_mb"] = (_sd && _sd->isReady())
                         ? (uint32_t)(_sd->getFreeBytes() / (1024ULL * 1024ULL))
                         : 0;

    JsonArray arr = doc["files"].to<JsonArray>();
    if (_sd && _sd->isReady()) {
      auto entries = _sd->listEntries(dir.c_str());
      for (const auto &e : entries) {
        JsonObject item = arr.add<JsonObject>();
        item["name"] = e.name;
        item["path"] =
            e.path.length() > 0
                ? e.path
                : (dir == "/" ? ("/" + e.name) : (dir + "/" + e.name));
        item["size"] = (uint32_t)e.size;
        item["is_dir"] = e.isDirectory;
      }
    }

    String res;
    serializeJson(doc, res);
    _server.send(200, "application/json", res);
  }

  void handleApiSdRead() {
    String path = "";
    if (_server.hasArg("file")) {
      path = _server.arg("file");
    } else if (_server.hasArg("path")) {
      path = _server.arg("path");
    } else {
      _server.send(400, "text/plain", "Parâmetro 'file' ou 'path' ausente");
      return;
    }
    if (!path.startsWith("/"))
      path = "/" + path;

    if (!_sd || !_sd->isReady() || !_sd->fileExists(path.c_str())) {
      _server.send(404, "text/plain", "Ficheiro não encontrado no SD");
      return;
    }

    String content = _sd->readFile(path.c_str(), 16384);
    _server.send(200, "text/plain; charset=utf-8", content);
  }

  void handleApiSdDownload() {
    String path = "";
    if (_server.hasArg("file")) {
      path = _server.arg("file");
    } else if (_server.hasArg("path")) {
      path = _server.arg("path");
    } else {
      _server.send(400, "text/plain", "Parâmetro 'file' ou 'path' ausente");
      return;
    }
    if (!path.startsWith("/"))
      path = "/" + path;

    if (!_sd || !_sd->isReady() || !_sd->fileExists(path.c_str())) {
      _server.send(404, "text/plain", "Ficheiro não encontrado no cartão SD");
      return;
    }

    _isBusy = true;
    _sd->prepareBus();
    File f = _sd->openFile(path.c_str(), FILE_READ);
    if (!f || f.isDirectory()) {
      if (f)
        f.close();
      digitalWrite(PIN_SD_CS, HIGH);
      _isBusy = false;
      _server.send(400, "text/plain", "Ficheiro inválido ou é diretório");
      return;
    }

    String filename = path.substring(path.lastIndexOf('/') + 1);
    _server.sendHeader("Content-Disposition",
                       "attachment; filename=\"" + filename + "\"");
    _server.sendHeader("Connection", "close");
    size_t fileSize = f.size();
    _server.setContentLength(fileSize);
    _server.send(200, "application/octet-stream", "");
    streamFileBounded(f, fileSize, 15000, 1200);
    f.close();
    digitalWrite(PIN_SD_CS, HIGH);
    _isBusy = false;
  }

  void handleApiSdSave() {
    if (!_server.hasArg("plain")) {
      _server.send(400, "application/json", "{\"error\":\"Missing body\"}");
      return;
    }
    JsonDocument doc;
    deserializeJson(doc, _server.arg("plain"));

    String path = doc["file"] | (doc["path"] | "");
    String content = doc["content"] | "";
    if (!path.startsWith("/"))
      path = "/" + path;

    if (!_sd || !_sd->isReady()) {
      _server.send(500, "application/json",
                   "{\"success\":false,\"msg\":\"Cartão SD não disponível\"}");
      return;
    }

    bool ok = _sd->writeFile(path.c_str(), content.c_str());

    // Se gravou redes wifi, atualizar wifiConfig
    if (ok && path == "/wifi_networks.json") {
      _wifi.loadNetworksFromSD();
    }

    JsonDocument res;
    res["success"] = ok;
    res["msg"] = ok ? "Ficheiro guardado com sucesso no cartão SD!"
                    : "Erro ao gravar no cartão SD";
    String out;
    serializeJson(res, out);
    _server.send(200, "application/json", out);
  }

  void handleApiSdDelete() {
    if (!_server.hasArg("plain")) {
      _server.send(400, "application/json", "{\"error\":\"Missing body\"}");
      return;
    }
    JsonDocument doc;
    deserializeJson(doc, _server.arg("plain"));

    String path = doc["path"] | (doc["file"] | (doc["dir"] | ""));
    bool isDir = doc["is_dir"] | false;
    if (!path.startsWith("/"))
      path = "/" + path;

    while (path.length() > 1 && path.endsWith("/")) {
      path = path.substring(0, path.length() - 1);
    }

    if (path == "/" || path == "") {
      _server.send(
          400, "application/json",
          "{\"success\":false,\"msg\":\"Não é permitido apagar a raiz (/)\"}");
      return;
    }

    if (!_sd || !_sd->isReady()) {
      _server.send(500, "application/json",
                   "{\"success\":false,\"msg\":\"Cartão SD não disponível\"}");
      return;
    }

    bool ok = false;
    if (isDir) {
      ok = _sd->deleteDir(path.c_str(), true);
    } else {
      ok = _sd->deleteFile(path.c_str());
      if (!ok) {
        ok = _sd->deleteDir(path.c_str(), true);
      }
    }

    JsonDocument res;
    res["success"] = ok;
    res["msg"] = ok ? (isDir ? "Diretório eliminado com sucesso!"
                             : "Item eliminado do cartão SD!")
                    : "Erro ao eliminar do cartão SD";
    String out;
    serializeJson(res, out);
    _server.send(200, "application/json", out);
  }

  void handleApiSdDeleteDir() {
    if (!_server.hasArg("plain")) {
      _server.send(400, "application/json", "{\"error\":\"Missing body\"}");
      return;
    }
    JsonDocument doc;
    deserializeJson(doc, _server.arg("plain"));

    String path = doc["path"] | (doc["dir"] | "");
    if (!path.startsWith("/"))
      path = "/" + path;

    while (path.length() > 1 && path.endsWith("/")) {
      path = path.substring(0, path.length() - 1);
    }

    if (path == "/" || path == "") {
      _server.send(
          400, "application/json",
          "{\"success\":false,\"msg\":\"Não é permitido apagar a raiz (/)\"}");
      return;
    }

    if (!_sd || !_sd->isReady()) {
      _server.send(500, "application/json",
                   "{\"success\":false,\"msg\":\"Cartão SD não disponível\"}");
      return;
    }

    bool ok = _sd->deleteDir(path.c_str(), true);

    JsonDocument res;
    res["success"] = ok;
    res["msg"] = ok ? "Diretório eliminado com sucesso do cartão SD!"
                    : "Erro ao eliminar diretório do cartão SD";
    String out;
    serializeJson(res, out);
    _server.send(200, "application/json", out);
  }

  void handleApiSdMkdir() {
    if (!_server.hasArg("plain")) {
      _server.send(400, "application/json", "{\"error\":\"Missing body\"}");
      return;
    }
    JsonDocument doc;
    deserializeJson(doc, _server.arg("plain"));

    String path = doc["path"] | (doc["dir"] | "");
    if (!path.startsWith("/"))
      path = "/" + path;

    while (path.length() > 1 && path.endsWith("/")) {
      path = path.substring(0, path.length() - 1);
    }

    if (path == "/" || path == "") {
      _server.send(
          400, "application/json",
          "{\"success\":false,\"msg\":\"Nome de diretório inválido\"}");
      return;
    }

    if (!_sd || !_sd->isReady()) {
      _server.send(500, "application/json",
                   "{\"success\":false,\"msg\":\"Cartão SD não disponível\"}");
      return;
    }

    bool ok = _sd->ensureDir(path.c_str());

    JsonDocument res;
    res["success"] = ok;
    res["msg"] = ok ? "Diretório criado com sucesso no cartão SD!"
                    : "Erro ao criar diretório no cartão SD";
    String out;
    serializeJson(res, out);
    _server.send(200, "application/json", out);
  }

  void handleApiSdUploadData() {
    if (!_sd || !_sd->isReady())
      return;

    HTTPUpload &upload = _server.upload();
    if (upload.status == UPLOAD_FILE_START) {
      _server.client().setTimeout(30000);
      _uploadSuccess = false;
      _isBusy = true;
      String dir = _server.hasArg("dir") ? _server.arg("dir") : "/";
      if (!dir.startsWith("/"))
        dir = "/" + dir;
      while (dir.length() > 1 && dir.endsWith("/")) {
        dir = dir.substring(0, dir.length() - 1);
      }
      if (dir != "/" && dir.length() > 0) {
        _sd->ensureDir(dir.c_str());
      }

      String filename = upload.filename;
      if (filename.startsWith("/"))
        filename = filename.substring(1);
      String fullPath =
          (dir == "/") ? ("/" + filename) : (dir + "/" + filename);
      _uploadCurrentPath = fullPath;
      Serial.printf("[BASE SD UPLOAD] A iniciar envio de: %s\n",
                    fullPath.c_str());

      if (_sd->fileExists(fullPath.c_str())) {
        _sd->deleteFile(fullPath.c_str());
      }

      _uploadFile = _sd->openFile(fullPath.c_str(), FILE_WRITE);
    } else if (upload.status == UPLOAD_FILE_WRITE) {
      yield();
      if (_uploadFile) {
        _sd->prepareBus();
        _uploadFile.write(upload.buf, upload.currentSize);
      }
    } else if (upload.status == UPLOAD_FILE_END) {
      if (_uploadFile) {
        _uploadFile.flush();
        _uploadFile.close();
        _uploadSuccess = true;
        Serial.printf("[BASE SD UPLOAD] Concluído com sucesso: %s (%u bytes)\n",
                      upload.filename.c_str(), upload.totalSize);
      }
      _isBusy = false;
    } else if (upload.status == UPLOAD_FILE_ABORTED) {
      _uploadSuccess = false;
      if (_uploadFile) {
        _uploadFile.close();
        if (_sd->fileExists(_uploadCurrentPath.c_str())) {
          _sd->deleteFile(_uploadCurrentPath.c_str());
        }
        Serial.printf("[BASE SD UPLOAD] Envio cancelado/abortado: %s\n",
                      upload.filename.c_str());
      }
      _isBusy = false;
    }
  }

  void handleApiSdUploadFinish() {
    if (_server.hasArg("ajax")) {
      if (_uploadSuccess) {
        _server.send(200, "application/json",
                     "{\"success\":true,\"msg\":\"Upload concluído com sucesso "
                     "na Base\"}");
      } else {
        _server.send(500, "application/json",
                     "{\"success\":false,\"msg\":\"Falha ou aborto durante o "
                     "upload na Base\"}");
      }
      return;
    }
    _server.sendHeader("Location", "/sd");
    _server.send(303, "text/plain",
                 _uploadSuccess ? "Upload concluído com sucesso"
                                : "Erro no upload");
  }

  void handleOtaC6UploadData() {
    HTTPUpload &upload = _server.upload();
    if (upload.status == UPLOAD_FILE_START) {
      _server.client().setTimeout(30000);
      _uploadSuccess = false;
      _isBusy = true;
      _c6OtaProgress = 5;
      _c6OtaState = "UPLOADING";
      _c6OtaDetail = "A receber binario c6.bin no cartao SD da Base...";
      Serial.printf("[BASE OTA C6] Recebendo firmware: %s\n",
                    upload.filename.c_str());
      if (_display)
        _display->showOtaScreen("COPROCESSADOR C6",
                                "PASSO 1/2: RECEBER FICHEIRO", 5,
                                _c6OtaDetail.c_str(), UI_CYAN);

      if (_sd && _sd->isReady()) {
        if (!_sd->fileExists("/firmware")) {
          _sd->createDir("/firmware");
        }
        if (_sd->fileExists("/firmware/c6.bin")) {
          _sd->deleteFile("/firmware/c6.bin");
        }
        _uploadFile = _sd->openFile("/firmware/c6.bin", FILE_WRITE);
      }
    } else if (upload.status == UPLOAD_FILE_WRITE) {
      yield();
      if (_uploadFile && _sd) {
        _sd->prepareBus();
        _uploadFile.write(upload.buf, upload.currentSize);
      }
    } else if (upload.status == UPLOAD_FILE_END) {
      if (_uploadFile) {
        _uploadFile.flush();
        _uploadFile.close();
        _uploadSuccess = true;
        _c6OtaProgress = 15;
        _c6OtaState = "SAVED";
        _c6OtaDetail = String("Ficheiro guardado no SD (") +
                       (upload.totalSize / 1024) + " KB)";
        Serial.printf("[BASE OTA C6] Firmware gravado no SD: %u bytes\n",
                      upload.totalSize);
        if (_display)
          _display->showOtaScreen("COPROCESSADOR C6",
                                  "PASSO 1/2: FICHEIRO GUARDADO", 15,
                                  _c6OtaDetail.c_str(), UI_YELLOW);
      }
      _isBusy = false;
    } else if (upload.status == UPLOAD_FILE_ABORTED) {
      _uploadSuccess = false;
      _c6OtaState = "ERROR";
      _c6OtaDetail = "Upload abortado";
      if (_uploadFile)
        _uploadFile.close();
      _isBusy = false;
      if (_display)
        _display->showOtaScreen("COPROCESSADOR C6",
                                "PASSO 1/2: FALHA NO UPLOAD", 0,
                                "Envio do ficheiro c6.bin abortado", UI_RED);
    }
  }

  void handleOtaC6UploadFinish() {
    if (!_uploadSuccess) {
      _server.send(500, "application/json",
                   "{\"success\":false,\"error\":\"Falha ao receber c6.bin no "
                   "cartao SD\"}");
      return;
    }

    // Obter credenciais de rede
    String ssid = _wifi.getSSID();
    String pass = _wifi.getConnectedPassword();
    String ip = _wifi.getIPAddress();

    if (_wifi.isAPMode() || ip == "0.0.0.0" || ssid == "Desconectado" ||
        ssid.isEmpty()) {
      ssid = (_wifi.getSSID() != "Desconectado" && !_wifi.getSSID().isEmpty())
                 ? _wifi.getSSID()
                 : "WindDragons-Base";
      pass = _wifi.getAPPassword();
      if (pass.isEmpty())
        pass = "12345678";
      ip = "192.168.4.1";
    }

    String otaUrl = "http://" + ip + "/firmware/c6.bin";
    String cmd = "CMD:OTA:" + ssid + "|" + pass + "|" + otaUrl;

    Serial.printf("[BASE OTA C6] Disparando OTA para C6: %s\n", cmd.c_str());
    if (_commandQueueCb) {
      _commandQueueCb(cmd.c_str());
    }

    _c6OtaProgress = 20;
    _c6OtaState = "STARTING";
    _c6OtaTimestamp = millis();
    _c6OtaDetail = "A aguardar ligacao do Coprocessador C6...";
    if (_display)
      _display->showOtaScreen("COPROCESSADOR C6", "PASSO 1/2: DOWNLOAD C6", 20,
                              _c6OtaDetail.c_str(), UI_YELLOW);

    _server.send(200, "application/json",
                 "{\"success\":true,\"state\":\"STARTING\",\"url\":\"" +
                     otaUrl + "\"}");
  }

  void handleApiOtaC6Status() {
    JsonDocument doc;
    doc["state"] = _c6OtaState;
    doc["detail"] = _c6OtaDetail;
    doc["progress"] = _c6OtaProgress;
    doc["time"] = millis();
    String res;
    serializeJson(doc, res);
    _server.send(200, "application/json", res);
  }

  void handleApiOtaCancel() {
    Serial.println("[BASE OTA] Cancelamento manual de OTA solicitado via API.");
    _c6OtaState = "IDLE";
    _c6OtaDetail = "OTA cancelado";
    _c6OtaProgress = 0;
    _c6OtaTimestamp = 0;
    _otaAutoClearMs = 0;
    _isBusy = false;
    if (_display)
      _display->setOtaActive(false);
    _server.send(200, "application/json",
                 "{\"success\":true,\"msg\":\"OTA cancelado. Operação e ecrã "
                 "restaurados.\"}");
  }

  void handleApiOtaLafvinData() {
    HTTPUpload &upload = _server.upload();
    if (upload.status == UPLOAD_FILE_START) {
      _server.client().setTimeout(40000);
      _isBusy = true;
      _lafvinOtaBytes = 0;
      Serial.printf("[BASE OTA LAFVIN] A iniciar gravacao: %s\n",
                    upload.filename.c_str());
      if (_display)
        _display->showOtaScreen("MASTER LAFVIN", "PASSO 2/2: INICIO GRAVACAO",
                                0, "A preparar particao Flash OTA...",
                                UI_YELLOW);
      if (!Update.begin(UPDATE_SIZE_UNKNOWN)) {
        Update.printError(Serial);
        if (_display)
          _display->showOtaScreen("MASTER LAFVIN", "FALHA NA FLASH", 0,
                                  "Erro ao iniciar Update OTA", UI_RED);
      }
    } else if (upload.status == UPLOAD_FILE_WRITE) {
      yield();
      if (Update.write(upload.buf, upload.currentSize) != upload.currentSize) {
        Update.printError(Serial);
        if (_display)
          _display->showOtaScreen("MASTER LAFVIN", "FALHA NA FLASH", 0,
                                  "Erro ao gravar bloco Flash", UI_RED);
      } else {
        _lafvinOtaBytes += upload.currentSize;
        size_t totalExpected = _server.header("Content-Length").toInt();
        uint8_t pct = (totalExpected > 0)
                          ? (uint8_t)((_lafvinOtaBytes * 100) / totalExpected)
                          : 50;
        char d[48];
        snprintf(d, sizeof(d), "%u KB gravados na particao Flash",
                 (unsigned)(_lafvinOtaBytes / 1024));
        if (_display)
          _display->showOtaScreen("MASTER LAFVIN", "PASSO 2/2: A GRAVAR FLASH",
                                  pct, d, UI_CYAN);
      }
    } else if (upload.status == UPLOAD_FILE_END) {
      if (Update.end(true)) {
        Serial.printf("[BASE OTA LAFVIN] Gravacao concluida: %u bytes\n",
                      upload.totalSize);
        if (_display)
          _display->showOtaScreen("MASTER LAFVIN", "CONCLUIDO COM SUCESSO", 100,
                                  "100% OK! A reiniciar Base...", UI_GREEN);
      } else {
        Update.printError(Serial);
        if (_display)
          _display->showOtaScreen("MASTER LAFVIN", "FALHA NA VERIFICACAO", 0,
                                  "Erro de integridade na Flash", UI_RED);
      }
      _isBusy = false;
    } else if (upload.status == UPLOAD_FILE_ABORTED) {
      Update.end();
      _isBusy = false;
      Serial.println("[BASE OTA LAFVIN] Gravacao abortada");
      if (_display)
        _display->showOtaScreen("MASTER LAFVIN", "FALHA NA GRAVACAO", 0,
                                "Upload abortado", UI_RED);
    }
  }

  void handleApiOtaLafvinFinish() {
    _server.sendHeader("Connection", "close");
    if (Update.hasError()) {
      if (_display)
        _display->showOtaScreen("MASTER LAFVIN", "FALHA NA GRAVACAO", 0,
                                "Erro ao gravar firmware", UI_RED);
      _server.send(500, "application/json",
                   "{\"success\":false,\"error\":\"Erro ao gravar firmware do "
                   "Master Lafvin\"}");
    } else {
      if (_display)
        _display->showOtaScreen("MASTER LAFVIN", "ATUALIZACAO CONCLUIDA", 100,
                                "Master OK! A reiniciar em 2 segundos...",
                                UI_GREEN);
      _server.send(200, "application/json",
                   "{\"success\":true,\"message\":\"Master Lafvin atualizado "
                   "com sucesso! A reiniciar em 2 segundos...\"}");
      _restartScheduled = millis() + 1500;
    }
  }
};
