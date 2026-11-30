#pragma once

#include <Arduino.h>
#include <ArduinoJson.h>
#include <Update.h>
#include <WebServer.h>
#include <WiFi.h>
#include <esp_rom_crc.h>
#include <esp_task_wdt.h>
#include <functional>
#include <mbedtls/md5.h>
#include <mbedtls/sha256.h>
#include <miniz.h>
#include <stdarg.h>

#include "rover_display.h"
#include "sd_card_manager.h"
#include "wifi_config_manager.h"

/**
 * RoverOtaManager - Gestor autónomo de atualização OTA no Master Waveshare/Lafvin.
 *
 * Recebe um único ficheiro (.zip, c6.bin ou lafvin.bin) do navegador, guarda no MicroSD,
 * descompacta incrementalmente (STORED/DEFLATE com verificação CRC-32), valida cabeçalho ESP32-C6
 * e integridade SHA-256/MD5, coordena o OTA do Coprocessador C6 via UART+HTTP com MD5 e
 * re-tentativa limpa, e grava a Flash do Master Lafvin a partir do SD.
 */
class RoverOtaManager {
public:
  enum OtaState : uint8_t {
    OTA_IDLE = 0,
    OTA_RECEIVING,
    OTA_EXTRACTING,
    OTA_VERIFYING,
    OTA_C6_TRIGGER,
    OTA_C6_WAIT,
    OTA_C6_RETRY_WAIT,
    OTA_C6_REBOOT_WAIT,
    OTA_LAFVIN_FLASH,
    OTA_DONE,
    OTA_ERROR
  };

  enum LogLevel : uint8_t {
    LOG_INFO = 0,
    LOG_OK = 1,
    LOG_WARN = 2,
    LOG_ERR = 3
  };

  typedef std::function<void(const char *)> CommandCallback;

  RoverOtaManager(SDCardManager &sd, WiFiConfigManager &wifi,
                  RoverDisplay *display, uint8_t &roverId)
      : _sd(sd), _wifi(wifi), _display(display), _roverId(roverId) {}

  ~RoverOtaManager() { freeDecompressor(); }

  void setDisplay(RoverDisplay *display) { _display = display; }
  void setCommandCallback(CommandCallback cb) { _cmdCb = cb; }

  bool isActive() const {
    return _state != OTA_IDLE && _state != OTA_DONE && _state != OTA_ERROR;
  }

  bool isStreamingC6() const { return _streamingC6; }

  OtaState getState() const { return _state; }

  const char *getStateName() const {
    switch (_state) {
    case OTA_IDLE:
      return "IDLE";
    case OTA_RECEIVING:
      return "RECEIVING";
    case OTA_EXTRACTING:
      return "EXTRACTING";
    case OTA_VERIFYING:
      return "VERIFYING";
    case OTA_C6_TRIGGER:
      return "C6_TRIGGER";
    case OTA_C6_WAIT:
      return "C6_WAIT";
    case OTA_C6_RETRY_WAIT:
      return "C6_RETRY_WAIT";
    case OTA_C6_REBOOT_WAIT:
      return "C6_REBOOT_WAIT";
    case OTA_LAFVIN_FLASH:
      return "LAFVIN_FLASH";
    case OTA_DONE:
      return "DONE";
    case OTA_ERROR:
      return "ERROR";
    default:
      return "UNKNOWN";
    }
  }

  void loop() {
    uint32_t now = millis();

    if (_rebootPending && now >= _rebootAtMs) {
      _rebootPending = false;
      delay(200);
      ESP.restart();
      return;
    }

    switch (_state) {
    case OTA_EXTRACTING:
      stepExtracting();
      break;
    case OTA_VERIFYING:
      stepVerifying();
      break;
    case OTA_C6_TRIGGER:
      stepC6Trigger();
      break;
    case OTA_C6_WAIT:
      stepC6Wait(now);
      break;
    case OTA_C6_RETRY_WAIT:
      if (now - _stateEnteredMs >= 2500) {
        addLog(LOG_WARN, "A reiniciar tentativa limpa de OTA no Coprocessador C6...");
        _state = OTA_C6_TRIGGER;
        _stateEnteredMs = now;
      }
      break;
    case OTA_C6_REBOOT_WAIT:
      if (now - _stateEnteredMs >= 2000) {
        if (_hasLafvinBin) {
          beginLafvinFlash();
        } else {
          finishAllOta(false);
        }
      }
      break;
    case OTA_LAFVIN_FLASH:
      stepLafvinFlash();
      break;
    default:
      break;
    }
  }

  void handleUploadData(WebServer &server) {
    HTTPUpload &upload = server.upload();

    if (upload.status == UPLOAD_FILE_START) {
      resetSession(false);
      _state = OTA_RECEIVING;
      _stateEnteredMs = millis();
      _uploadFilename = upload.filename;
      _uploadFilename.toLowerCase();
      _rxBytes = 0;
      _uploadWriteError = false;
      _uploadOk = false;

      WiFi.setSleep(false);

      if (!_sd.isReady()) {
        _uploadWriteError = true;
        failOta("Cartao MicroSD nao disponivel no Master");
        return;
      }

      if (_uploadFilename.endsWith(".zip")) {
        _uploadMode = MODE_ZIP;
        _sd.ensureDir("/ota");
        if (_sd.fileExists("/ota/package.zip")) {
          _sd.deleteFile("/ota/package.zip", false);
        }
        _uploadFile = _sd.openFile("/ota/package.zip", FILE_WRITE);
        _stepTitle = "A receber pacote ZIP no MicroSD...";
      } else if (_uploadFilename.endsWith(".bin")) {
        _sd.ensureDir("/firmware");
        if (_uploadFilename.indexOf("c6") >= 0) {
          _uploadMode = MODE_C6_BIN;
          _hasC6Bin = true;
          if (_sd.fileExists("/firmware/c6.bin")) {
            _sd.deleteFile("/firmware/c6.bin", false);
          }
          _uploadFile = _sd.openFile("/firmware/c6.bin", FILE_WRITE);
          _stepTitle = "A receber binario c6.bin no MicroSD...";
        } else {
          _uploadMode = MODE_LAFVIN_BIN;
          _hasLafvinBin = true;
          if (_sd.fileExists("/firmware/lafvin.bin")) {
            _sd.deleteFile("/firmware/lafvin.bin", false);
          }
          _uploadFile = _sd.openFile("/firmware/lafvin.bin", FILE_WRITE);
          _stepTitle = "A receber binario lafvin.bin no MicroSD...";
        }
      } else {
        _uploadWriteError = true;
        failOta("Formato nao suportado (envie .zip ou .bin)");
        return;
      }

      if (!_uploadFile) {
        _uploadWriteError = true;
        failOta("Falha ao abrir ficheiro de destino no MicroSD");
        return;
      }

      _overallProgress = 5;
      _detailMsg = upload.filename;
      addLog(LOG_INFO, "A receber '%s' diretamente no Master Waveshare...",
             upload.filename.c_str());
      updateDisplay("PACOTE OTA", "A RECEBER NO MICROSD", 5,
                    upload.filename.c_str(), UI_CYAN);
    } else if (upload.status == UPLOAD_FILE_WRITE) {
      yield();
      esp_task_wdt_reset();
      if (!_uploadWriteError && _uploadFile && upload.currentSize > 0) {
        _sd.prepareBus();
        size_t written = _uploadFile.write(upload.buf, upload.currentSize);
        if (written != upload.currentSize) {
          _uploadWriteError = true;
          addLog(LOG_ERR, "Erro de escrita SD durante upload (%u/%u bytes)",
                 (unsigned)written, (unsigned)upload.currentSize);
        } else {
          _rxBytes += written;
        }
      }
    } else if (upload.status == UPLOAD_FILE_END) {
      if (_uploadFile) {
        _sd.prepareBus();
        _uploadFile.flush();
        _uploadFile.close();
      }
      if (!_uploadWriteError && _rxBytes > 0) {
        _uploadOk = true;
        _overallProgress = 18;
        addLog(LOG_OK, "Pacote guardado no MicroSD (%u KB).",
               (unsigned)(_rxBytes / 1024));
      } else if (!_uploadWriteError) {
        _uploadWriteError = true;
        failOta("Ficheiro recebido vazio (0 bytes)");
      }
    } else if (upload.status == UPLOAD_FILE_ABORTED) {
      if (_uploadFile) {
        _uploadFile.close();
      }
      _uploadWriteError = true;
      _uploadOk = false;
      failOta("Envio do pacote abortado pelo navegador");
    }
  }

  void handleUploadFinish(WebServer &server) {
    server.sendHeader("Connection", "close");
    if (!_uploadOk || _uploadWriteError) {
      String err = _errorMsg.length() > 0 ? _errorMsg : String("Falha ao gravar pacote no MicroSD");
      JsonDocument doc;
      doc["success"] = false;
      doc["error"] = err;
      String out;
      serializeJson(doc, out);
      server.send(500, "application/json", out);
      return;
    }

    if (_uploadMode == MODE_ZIP) {
      if (!beginExtracting()) {
        JsonDocument doc;
        doc["success"] = false;
        doc["error"] = _errorMsg;
        String out;
        serializeJson(doc, out);
        server.send(500, "application/json", out);
        return;
      }
    } else {
      _state = OTA_VERIFYING;
      _stateEnteredMs = millis();
      _overallProgress = 25;
      _stepTitle = "A validar integridade do binario...";
      _detailMsg = "A verificar cabecalho ESP32-C6 e SHA-256...";
    }

    JsonDocument doc;
    doc["success"] = true;
    doc["state"] = getStateName();
    doc["bytes"] = (uint32_t)_rxBytes;
    String out;
    serializeJson(doc, out);
    server.send(200, "application/json", out);
    server.client().flush();
  }

  void handleServeC6Binary(WebServer &server) {
    if (!_sd.isReady() || !_sd.fileExists("/firmware/c6.bin")) {
      server.send(404, "text/plain",
                  "Firmware c6.bin nao encontrado no cartao SD");
      return;
    }

    _sd.prepareBus();
    File f = _sd.openFile("/firmware/c6.bin", FILE_READ);
    if (!f) {
      server.send(500, "text/plain", "Erro ao abrir /firmware/c6.bin");
      return;
    }

    size_t fileSize = f.size();
    if (fileSize == 0) {
      f.close();
      server.send(500, "text/plain", "c6.bin vazio no SD");
      return;
    }

    _streamingC6 = true;
    WiFi.setSleep(false);

    server.sendHeader("Access-Control-Allow-Origin", "*");
    server.sendHeader("Connection", "close");
    if (_c6Md5.length() == 32) {
      server.sendHeader("x-MD5", _c6Md5);
    }
    server.setContentLength(fileSize);
    server.send(200, "application/octet-stream", "");

    WiFiClient client = server.client();
    client.setTimeout(30000);
    client.setNoDelay(true);

    uint8_t buf[2048];
    size_t totalSent = 0;
    uint32_t lastProgressMs = millis();
    bool sendFailed = false;

    while (totalSent < fileSize) {
      esp_task_wdt_reset();
      _sd.prepareBus();
      size_t toRead = fileSize - totalSent;
      if (toRead > sizeof(buf)) {
        toRead = sizeof(buf);
      }
      int n = f.read(buf, toRead);
      if (n <= 0) {
        sendFailed = true;
        break;
      }

      size_t chunkOff = 0;
      uint32_t stallStart = millis();
      while (chunkOff < (size_t)n) {
        if (!client.connected()) {
          sendFailed = true;
          break;
        }
        size_t w = client.write(buf + chunkOff, (size_t)n - chunkOff);
        if (w > 0) {
          chunkOff += w;
          lastProgressMs = millis();
          stallStart = lastProgressMs;
        } else {
          if (millis() - stallStart > 15000) {
            sendFailed = true;
            break;
          }
          delay(2);
        }
        yield();
      }
      if (sendFailed) {
        break;
      }
      totalSent += (size_t)n;
      yield();
    }

    client.flush();
    f.close();
    _streamingC6 = false;

    if (sendFailed || totalSent != fileSize) {
      addLog(LOG_WARN, "Envio HTTP c6.bin incompleto para C6 (%u/%u bytes)",
             (unsigned)totalSent, (unsigned)fileSize);
    } else {
      addLog(LOG_INFO, "Binario c6.bin entregue ao Coprocessador (%u bytes, MD5=%s)",
             (unsigned)totalSent,
             _c6Md5.length() == 32 ? _c6Md5.substring(0, 8).c_str() : "n/a");
    }
  }

  void onC6Status(const char *status) {
    if (!status || !isActive())
      return;

    uint32_t now = millis();
    _lastC6StatusMs = now;
    _c6StatusReceived = true;

    if (strncmp(status, "PROGRESS:", 9) == 0) {
      int pct = atoi(status + 9);
      if (pct < 0) pct = 0;
      if (pct > 100) pct = 100;
      _c6State = "FLASHING";
      _c6Progress = (uint8_t)pct;
      _overallProgress = (uint8_t)(42 + (pct * 20) / 100);
      char msg[64];
      snprintf(msg, sizeof(msg), "C6 a gravar Flash (%d%%)...", pct);
      _stepTitle = "A gravar Coprocessador C6...";
      _detailMsg = msg;
      if (pct % 20 == 0 || pct == 100) {
        addLog(LOG_INFO, "C6 Flash: %d%%", pct);
        if (!_streamingC6) {
          updateDisplay("COPROCESSADOR C6", "A GRAVAR FLASH", (uint8_t)pct, msg,
                        UI_BLUE);
        }
      }
    } else if (strcmp(status, "STARTING") == 0) {
      _c6State = "STARTING";
      _c6Progress = 5;
      _overallProgress = 36;
      _stepTitle = "C6 a preparar modo OTA...";
      _detailMsg = "A libertar LoRa e atuadores no C6...";
      addLog(LOG_INFO, "C6 iniciou modo OTA.");
      if (!_streamingC6) {
        updateDisplay("COPROCESSADOR C6", "PREPARACAO C6", 10,
                      _detailMsg.c_str(), UI_MAGENTA);
      }
    } else if (strcmp(status, "WIFI_CONNECTING") == 0) {
      _c6State = "WIFI_CONNECTING";
      _c6Progress = 10;
      _overallProgress = 38;
      _stepTitle = "C6 a ligar ao WiFi...";
      _detailMsg = "Coprocessador C6 a associar a rede...";
      addLog(LOG_INFO, "C6 a ligar ao WiFi do Master...");
      if (!_streamingC6) {
        updateDisplay("COPROCESSADOR C6", "LIGAR AO WIFI", 20,
                      _detailMsg.c_str(), UI_ORANGE);
      }
    } else if (strcmp(status, "DOWNLOADING") == 0 ||
               strcmp(status, "FLASH_START") == 0) {
      _c6State = status;
      _c6Progress = 15;
      _overallProgress = 40;
      _stepTitle = "C6 a descarregar firmware...";
      _detailMsg = "A transferir c6.bin via HTTP local...";
      addLog(LOG_INFO, "C6 conectado (%s).", status);
      if (!_streamingC6) {
        updateDisplay("COPROCESSADOR C6", "A DESCARREGAR", 25,
                      _detailMsg.c_str(), UI_CYAN);
      }
    } else if (strcmp(status, "SUCCESS") == 0) {
      _c6State = "SUCCESS";
      _c6Progress = 100;
      _overallProgress = _hasLafvinBin ? 65 : 100;
      _stepTitle = "Coprocessador C6 atualizado!";
      _detailMsg = "C6 gravado e verificado. A reiniciar C6...";
      addLog(LOG_OK, "Coprocessador C6 atualizado com 100%% de sucesso!");
      if (!_streamingC6) {
        updateDisplay("COPROCESSADOR C6", "C6 ATUALIZADO!", 100,
                      "C6 OK! A continuar...", UI_GREEN);
      }
      _state = OTA_C6_REBOOT_WAIT;
      _stateEnteredMs = now;
    } else if (strncmp(status, "FAIL", 4) == 0) {
      _c6State = String(status);
      if (_c6RetryCount < 1 && _state == OTA_C6_WAIT) {
        _c6RetryCount++;
        addLog(LOG_WARN, "C6 reportou '%s'. A agendar nova tentativa limpa...",
               status);
        if (!_streamingC6) {
          updateDisplay("COPROCESSADOR C6", "NOVA TENTATIVA", 30, status,
                        UI_ORANGE);
        }
        _state = OTA_C6_RETRY_WAIT;
        _stateEnteredMs = now;
      } else {
        failOta(String("Falha no Coprocessador C6: ") + status);
      }
    }
  }

  void cancel() {
    if (_uploadFile) {
      _uploadFile.close();
    }
    if (_zipFile) {
      _zipFile.close();
    }
    if (_outFile) {
      _outFile.close();
    }
    freeDecompressor();
    if (Update.isRunning()) {
      Update.abort();
    }
    _streamingC6 = false;
    _rebootPending = false;
    _state = OTA_IDLE;
    _overallProgress = 0;
    _stepTitle = "OTA cancelado";
    _detailMsg = "";
    _errorMsg = "";
    addLog(LOG_WARN, "Processo OTA cancelado pelo utilizador.");
    if (_display) {
      _display->setOtaActive(false);
    }
  }

  String buildStatusJson(uint32_t sinceLogId) const {
    JsonDocument doc;
    doc["active"] = isActive();
    doc["state"] = getStateName();
    doc["step"] = _stepTitle;
    doc["detail"] = _detailMsg;
    doc["progress"] = _overallProgress;
    doc["rebooting"] = _rebootPending;
    doc["has_c6"] = _hasC6Bin;
    doc["has_lafvin"] = _hasLafvinBin;
    doc["web_count"] = _webCount;
    doc["c6_state"] = _c6State;
    doc["c6_progress"] = _c6Progress;
    doc["error"] = _errorMsg;
    doc["last_log_id"] = (_nextLogId > 0) ? (_nextLogId - 1) : 0;

    JsonArray logs = doc["logs"].to<JsonArray>();
    for (size_t i = 0; i < LOG_CAPACITY; i++) {
      size_t idx = (_logHead + i) % LOG_CAPACITY;
      if (_logs[idx].id > 0 && _logs[idx].id > sinceLogId) {
        JsonObject item = logs.add<JsonObject>();
        item["id"] = _logs[idx].id;
        item["level"] = _logs[idx].level;
        item["msg"] = _logs[idx].msg;
      }
    }

    String out;
    serializeJson(doc, out);
    return out;
  }

private:
  enum UploadMode : uint8_t {
    MODE_NONE = 0,
    MODE_ZIP,
    MODE_C6_BIN,
    MODE_LAFVIN_BIN
  };

  struct LogEntry {
    uint32_t id = 0;
    uint8_t level = 0;
    char msg[128] = {0};
  };

  static constexpr size_t LOG_CAPACITY = 40;
  static constexpr size_t IN_BUF_SIZE = 2048;

  SDCardManager &_sd;
  WiFiConfigManager &_wifi;
  RoverDisplay *_display;
  uint8_t &_roverId;
  CommandCallback _cmdCb = nullptr;

  OtaState _state = OTA_IDLE;
  uint32_t _stateEnteredMs = 0;
  UploadMode _uploadMode = MODE_NONE;
  String _uploadFilename;
  File _uploadFile;
  size_t _rxBytes = 0;
  bool _uploadWriteError = false;
  bool _uploadOk = false;

  bool _hasC6Bin = false;
  bool _hasLafvinBin = false;
  uint16_t _webCount = 0;
  size_t _c6Size = 0;
  size_t _lafvinSize = 0;
  String _c6Md5;
  String _lafvinMd5;

  String _stepTitle = "Aguardando pacote...";
  String _detailMsg;
  String _errorMsg;
  uint8_t _overallProgress = 0;

  String _c6State = "IDLE";
  uint8_t _c6Progress = 0;
  uint8_t _c6RetryCount = 0;
  bool _c6StatusReceived = false;
  bool _c6SilenceRetried = false;
  uint32_t _lastC6StatusMs = 0;
  volatile bool _streamingC6 = false;

  bool _rebootPending = false;
  uint32_t _rebootAtMs = 0;

  // ZIP Central Directory incremental cursor
  File _zipFile;
  File _outFile;
  uint32_t _cdOffset = 0;
  uint32_t _cdCursor = 0;
  uint16_t _cdTotalEntries = 0;
  uint16_t _cdCurrentIdx = 0;

  // Current ZIP entry extraction state
  bool _entryOpen = false;
  uint16_t _entryMethod = 0;
  uint32_t _entryExpectedCrc = 0;
  uint32_t _entryCrc = 0;
  uint32_t _entryCompSize = 0;
  uint32_t _entryCompRemaining = 0;
  uint32_t _entryUncompSize = 0;
  uint32_t _entryWritten = 0;
  String _entryTargetPath;

  // ROM miniz decompressor buffers (allocated only while extracting DEFLATE)
  tinfl_decompressor *_tinfl = nullptr;
  uint8_t *_dictBuf = nullptr;
  uint8_t *_inBuf = nullptr;
  size_t _dictOfs = 0;
  size_t _inPos = 0;
  size_t _inAvail = 0;

  // Lafvin Flash streaming state
  size_t _lafvinFlashed = 0;
  uint8_t _lastLcdPctBucket = 255;

  // Log ring buffer
  LogEntry _logs[LOG_CAPACITY];
  size_t _logHead = 0;
  uint32_t _nextLogId = 1;

  static uint16_t rd16(const uint8_t *p) {
    return (uint16_t)p[0] | ((uint16_t)p[1] << 8);
  }

  static uint32_t rd32(const uint8_t *p) {
    return (uint32_t)p[0] | ((uint32_t)p[1] << 8) |
           ((uint32_t)p[2] << 16) | ((uint32_t)p[3] << 24);
  }

  void addLog(LogLevel level, const char *fmt, ...) {
    LogEntry &slot = _logs[_logHead];
    slot.id = _nextLogId++;
    slot.level = static_cast<uint8_t>(level);
    va_list args;
    va_start(args, fmt);
    vsnprintf(slot.msg, sizeof(slot.msg), fmt, args);
    va_end(args);
    _logHead = (_logHead + 1) % LOG_CAPACITY;
    Serial.printf("[OTA MGR] %s\n", slot.msg);
  }

  void updateDisplay(const char *target, const char *step, uint8_t pct,
                     const char *detail, uint16_t color) {
    if (_display && !_streamingC6) {
      _display->showOtaScreen(target, step, pct, detail, color);
    }
  }

  void resetSession(bool clearLogs) {
    if (_uploadFile) _uploadFile.close();
    if (_zipFile) _zipFile.close();
    if (_outFile) _outFile.close();
    freeDecompressor();
    if (Update.isRunning()) {
      Update.abort();
    }
    _uploadMode = MODE_NONE;
    _uploadFilename = "";
    _rxBytes = 0;
    _uploadWriteError = false;
    _uploadOk = false;
    _hasC6Bin = false;
    _hasLafvinBin = false;
    _webCount = 0;
    _c6Size = 0;
    _lafvinSize = 0;
    _c6Md5 = "";
    _lafvinMd5 = "";
    _errorMsg = "";
    _c6State = "IDLE";
    _c6Progress = 0;
    _c6RetryCount = 0;
    _c6StatusReceived = false;
    _c6SilenceRetried = false;
    _streamingC6 = false;
    _rebootPending = false;
    _entryOpen = false;
    _lafvinFlashed = 0;
    _lastLcdPctBucket = 255;
    if (clearLogs) {
      for (size_t i = 0; i < LOG_CAPACITY; i++) {
        _logs[i].id = 0;
      }
      _logHead = 0;
    }
  }

  void failOta(const String &reason) {
    if (_zipFile) _zipFile.close();
    if (_outFile) _outFile.close();
    freeDecompressor();
    if (Update.isRunning()) {
      Update.abort();
    }
    _streamingC6 = false;
    _rebootPending = false;
    _state = OTA_ERROR;
    _stateEnteredMs = millis();
    _errorMsg = reason;
    _stepTitle = "Falha na atualizacao OTA";
    _detailMsg = reason;
    addLog(LOG_ERR, "%s", reason.c_str());
    updateDisplay("ERRO NO OTA", "PROCESSO INTERROMPIDO", 0, reason.c_str(),
                  UI_RED);
  }

  void freeDecompressor() {
    if (_tinfl) {
      free(_tinfl);
      _tinfl = nullptr;
    }
    if (_dictBuf) {
      free(_dictBuf);
      _dictBuf = nullptr;
    }
    if (_inBuf) {
      free(_inBuf);
      _inBuf = nullptr;
    }
  }

  bool ensureDecompressorAllocated() {
    if (!_tinfl) {
      _tinfl = (tinfl_decompressor *)malloc(sizeof(tinfl_decompressor));
    }
    if (!_dictBuf) {
      _dictBuf = (uint8_t *)malloc(TINFL_LZ_DICT_SIZE);
    }
    if (!_inBuf) {
      _inBuf = (uint8_t *)malloc(IN_BUF_SIZE);
    }
    if (!_tinfl || !_dictBuf || !_inBuf) {
      freeDecompressor();
      return false;
    }
    return true;
  }

  bool beginExtracting() {
    _sd.prepareBus();
    _zipFile = _sd.openFile("/ota/package.zip", FILE_READ);
    if (!_zipFile) {
      failOta("Nao foi possivel abrir /ota/package.zip");
      return false;
    }

    size_t zipSize = _zipFile.size();
    if (zipSize < 22) {
      failOta("Ficheiro ZIP invalido (muito pequeno)");
      return false;
    }

    size_t tailLen = (zipSize > 2048) ? 2048 : zipSize;
    uint8_t *tail = (uint8_t *)malloc(tailLen);
    if (!tail) {
      failOta("Memoria insuficiente para ler cabecalho ZIP");
      return false;
    }

    size_t tailStart = zipSize - tailLen;
    _zipFile.seek(tailStart);
    if (_zipFile.read(tail, tailLen) != tailLen) {
      free(tail);
      failOta("Erro de leitura no fim do ZIP");
      return false;
    }

    bool foundEocd = false;
    uint16_t cdTotal = 0;
    uint32_t cdSize = 0;
    uint32_t cdOff = 0;

    for (int i = (int)tailLen - 22; i >= 0; i--) {
      if (tail[i] == 0x50 && tail[i + 1] == 0x4B && tail[i + 2] == 0x05 &&
          tail[i + 3] == 0x06) {
        uint16_t commentLen = rd16(tail + i + 20);
        if ((size_t)(tailStart + i + 22 + commentLen) == zipSize) {
          cdTotal = rd16(tail + i + 10);
          cdSize = rd32(tail + i + 12);
          cdOff = rd32(tail + i + 16);
          foundEocd = true;
          break;
        }
      }
    }
    free(tail);

    if (!foundEocd || cdTotal == 0 || (uint64_t)cdOff + cdSize > zipSize) {
      failOta("Diretorio Central ZIP invalido ou corrompido");
      return false;
    }

    _cdOffset = cdOff;
    _cdCursor = cdOff;
    _cdTotalEntries = cdTotal;
    _cdCurrentIdx = 0;
    _entryOpen = false;
    _state = OTA_EXTRACTING;
    _stateEnteredMs = millis();
    _overallProgress = 20;
    _stepTitle = "A descompactar pacote no Master...";
    _detailMsg = "A extrair ficheiros para o MicroSD...";
    addLog(LOG_INFO, "A extrair %u entradas do ZIP no Master...", cdTotal);
    updateDisplay("PACOTE OTA", "A EXTRAIR NO MICROSD", 20,
                  "A descompactar no Waveshare...", UI_CYAN);
    return true;
  }

  bool openNextZipEntry() {
    while (_cdCurrentIdx < _cdTotalEntries) {
      esp_task_wdt_reset();
      _sd.prepareBus();
      if (!_zipFile.seek(_cdCursor)) {
        failOta("Erro de posicionamento no Diretorio Central ZIP");
        return false;
      }

      uint8_t cd[46];
      if (_zipFile.read(cd, 46) != 46 || rd32(cd) != 0x02014B50UL) {
        failOta("Registo do Diretorio Central ZIP corrompido");
        return false;
      }

      uint16_t method = rd16(cd + 10);
      uint32_t crc32 = rd32(cd + 16);
      uint32_t compSize = rd32(cd + 20);
      uint32_t uncompSize = rd32(cd + 24);
      uint16_t nameLen = rd16(cd + 28);
      uint16_t extraLen = rd16(cd + 30);
      uint16_t commentLen = rd16(cd + 32);
      uint32_t localOff = rd32(cd + 42);

      char nameBuf[192];
      size_t toReadName = (nameLen < sizeof(nameBuf) - 1) ? nameLen : (sizeof(nameBuf) - 1);
      if (_zipFile.read((uint8_t *)nameBuf, toReadName) != toReadName) {
        failOta("Erro ao ler nome de ficheiro no ZIP");
        return false;
      }
      nameBuf[toReadName] = '\0';

      _cdCursor += 46 + nameLen + extraLen + commentLen;
      _cdCurrentIdx++;

      String rawName(nameBuf);
      rawName.replace("\\", "/");
      while (rawName.startsWith("/")) {
        rawName.remove(0, 1);
      }

      if (rawName.length() == 0 || rawName.endsWith("/") ||
          rawName.startsWith("__MACOSX/") || rawName.indexOf("..") >= 0) {
        continue;
      }

      int lastSlash = rawName.lastIndexOf('/');
      String baseName = (lastSlash >= 0) ? rawName.substring(lastSlash + 1) : rawName;
      if (baseName.startsWith("._")) {
        continue;
      }

      String lower = rawName;
      lower.toLowerCase();

      String targetPath = "";
      bool isC6 = false;
      bool isLafvin = false;
      bool isWeb = false;

      if (lower.endsWith("c6.bin") ||
          (lower.indexOf("c6") >= 0 && lower.endsWith(".bin"))) {
        targetPath = "/firmware/c6.bin";
        isC6 = true;
      } else if (lower.endsWith("lafvin.bin") ||
                 ((lower.indexOf("lafvin") >= 0 || lower.indexOf("master") >= 0) &&
                  lower.endsWith(".bin"))) {
        targetPath = "/firmware/lafvin.bin";
        isLafvin = true;
      } else if (lower.startsWith("www/") || lower.startsWith("system/")) {
        targetPath = "/" + rawName;
        isWeb = true;
      } else {
        continue;
      }

      if (method != 0 && method != 8) {
        failOta(String("Metodo de compressao nao suportado (") + method + ") em " + rawName);
        return false;
      }

      // Ler Local File Header para encontrar o inicio exato dos dados
      _sd.prepareBus();
      if (!_zipFile.seek(localOff)) {
        failOta("Erro ao ler cabecalho local ZIP");
        return false;
      }
      uint8_t lfh[30];
      if (_zipFile.read(lfh, 30) != 30 || rd32(lfh) != 0x04034B50UL) {
        failOta("Cabecalho local ZIP invalido em " + rawName);
        return false;
      }
      uint16_t lfhNameLen = rd16(lfh + 26);
      uint16_t lfhExtraLen = rd16(lfh + 28);
      uint32_t dataOff = localOff + 30 + lfhNameLen + lfhExtraLen;

      if (method == 8 && !ensureDecompressorAllocated()) {
        failOta("RAM insuficiente para descompressor DEFLATE");
        return false;
      }

      // Garantir pasta pai no SD e apagar ficheiro anterior
      int slashPos = targetPath.lastIndexOf('/');
      if (slashPos > 0) {
        _sd.ensureDir(targetPath.substring(0, slashPos).c_str());
      }
      if (_sd.fileExists(targetPath.c_str())) {
        _sd.deleteFile(targetPath.c_str(), false);
      }

      _outFile = _sd.openFile(targetPath.c_str(), FILE_WRITE);
      if (!_outFile) {
        failOta("Falha ao criar ficheiro no SD: " + targetPath);
        return false;
      }

      if (isC6) _hasC6Bin = true;
      if (isLafvin) _hasLafvinBin = true;
      if (isWeb) _webCount++;

      _entryTargetPath = targetPath;
      _entryMethod = method;
      _entryExpectedCrc = crc32;
      _entryCrc = 0;
      _entryCompSize = compSize;
      _entryCompRemaining = compSize;
      _entryUncompSize = uncompSize;
      _entryWritten = 0;
      _dictOfs = 0;
      _inPos = 0;
      _inAvail = 0;
      if (_tinfl && method == 8) {
        tinfl_init(_tinfl);
      }

      _sd.prepareBus();
      if (!_zipFile.seek(dataOff)) {
        _outFile.close();
        failOta("Erro ao posicionar dados ZIP em " + rawName);
        return false;
      }

      _entryOpen = true;
      _detailMsg = targetPath;
      if (isC6 || isLafvin) {
        addLog(LOG_INFO, "A extrair binario %s (%u KB)...",
               targetPath.c_str(), (unsigned)(uncompSize / 1024));
      }
      return true;
    }

    // Todas as entradas processadas
    _zipFile.close();
    freeDecompressor();
    _sd.deleteFile("/ota/package.zip", false);

    addLog(LOG_OK, "Extracao concluida: %u ficheiros web%s%s", _webCount,
           _hasC6Bin ? ", c6.bin" : "", _hasLafvinBin ? ", lafvin.bin" : "");

    if (!_hasC6Bin && !_hasLafvinBin && _webCount == 0) {
      failOta("Nenhum firmware ou ficheiro web compativel encontrado no ZIP");
      return false;
    }

    _state = OTA_VERIFYING;
    _stateEnteredMs = millis();
    _overallProgress = 32;
    _stepTitle = "A validar integridade dos binarios...";
    _detailMsg = "A calcular SHA-256 e MD5...";
    updateDisplay("PACOTE OTA", "A VALIDAR SHA-256", 32,
                  "A verificar integridade no SD...", UI_CYAN);
    return false;
  }

  void finalizeCurrentZipEntry() {
    _sd.prepareBus();
    _outFile.flush();
    _outFile.close();
    _entryOpen = false;

    if (_entryWritten != _entryUncompSize) {
      failOta(String("Tamanho incorreto em ") + _entryTargetPath + " (" +
              _entryWritten + "/" + _entryUncompSize + ")");
      return;
    }
    if (_entryCrc != _entryExpectedCrc) {
      failOta(String("CRC-32 invalido ao extrair ") + _entryTargetPath);
      return;
    }

    uint8_t pct = 20 + (uint8_t)((_cdCurrentIdx * 12) / _cdTotalEntries);
    if (pct > 32) pct = 32;
    _overallProgress = pct;
  }

  void stepExtracting() {
    if (!_entryOpen) {
      if (!openNextZipEntry()) {
        return;
      }
    }

    if (_entryUncompSize == 0 && _entryCompRemaining == 0) {
      finalizeCurrentZipEntry();
      return;
    }

    size_t outBudget = 16384;
    size_t producedThisTick = 0;

    if (_entryMethod == 0) {
      uint8_t buf[2048];
      while (_entryCompRemaining > 0 && producedThisTick < outBudget) {
        esp_task_wdt_reset();
        size_t chunk = _entryCompRemaining;
        if (chunk > sizeof(buf)) chunk = sizeof(buf);
        _sd.prepareBus();
        int n = _zipFile.read(buf, chunk);
        if (n <= 0) {
          failOta("Erro de leitura ZIP (STORED) em " + _entryTargetPath);
          return;
        }
        size_t w = _outFile.write(buf, (size_t)n);
        if (w != (size_t)n) {
          failOta("Erro de escrita SD em " + _entryTargetPath);
          return;
        }
        _entryCrc = esp_rom_crc32_le(_entryCrc, buf, (uint32_t)n);
        _entryCompRemaining -= (uint32_t)n;
        _entryWritten += (uint32_t)n;
        producedThisTick += (size_t)n;
        yield();
      }
      if (_entryCompRemaining == 0) {
        finalizeCurrentZipEntry();
      }
      return;
    }

    // DEFLATE via ESP32-C6 ROM tinfl_decompress()
    while (producedThisTick < outBudget) {
      esp_task_wdt_reset();
      if (_inAvail == 0 && _entryCompRemaining > 0) {
        size_t toRead = _entryCompRemaining;
        if (toRead > IN_BUF_SIZE) toRead = IN_BUF_SIZE;
        _sd.prepareBus();
        int n = _zipFile.read(_inBuf, toRead);
        if (n <= 0) {
          failOta("Erro de leitura ZIP (DEFLATE) em " + _entryTargetPath);
          return;
        }
        _inPos = 0;
        _inAvail = (size_t)n;
        _entryCompRemaining -= (uint32_t)n;
      }

      size_t inBytes = _inAvail;
      size_t outBytes = TINFL_LZ_DICT_SIZE - _dictOfs;
      uint32_t flags = (_entryCompRemaining > 0) ? TINFL_FLAG_HAS_MORE_INPUT : 0;

      tinfl_status st = tinfl_decompress(
          _tinfl, _inBuf + _inPos, &inBytes, _dictBuf, _dictBuf + _dictOfs,
          &outBytes, flags);

      _inPos += inBytes;
      _inAvail -= inBytes;
      if (_inAvail == 0) {
        _inPos = 0;
      }

      if (outBytes > 0) {
        _sd.prepareBus();
        size_t w = _outFile.write(_dictBuf + _dictOfs, outBytes);
        if (w != outBytes) {
          failOta("Erro de escrita SD (DEFLATE) em " + _entryTargetPath);
          return;
        }
        _entryCrc = esp_rom_crc32_le(_entryCrc, _dictBuf + _dictOfs, (uint32_t)outBytes);
        _entryWritten += (uint32_t)outBytes;
        producedThisTick += outBytes;
        _dictOfs = (_dictOfs + outBytes) & (TINFL_LZ_DICT_SIZE - 1);
      }

      if (st < 0) {
        failOta(String("Erro DEFLATE (") + (int)st + ") em " + _entryTargetPath);
        return;
      }
      if (st == TINFL_STATUS_DONE) {
        finalizeCurrentZipEntry();
        return;
      }
      if (st == TINFL_STATUS_NEEDS_MORE_INPUT && _inAvail == 0 &&
          _entryCompRemaining == 0) {
        failOta("Fluxo DEFLATE truncado em " + _entryTargetPath);
        return;
      }
      yield();
    }
  }

  bool verifyEsp32C6Image(const char *path, size_t &outSize, String &outMd5Hex,
                          String &outErr) {
    _sd.prepareBus();
    File f = _sd.openFile(path, FILE_READ);
    if (!f) {
      outErr = String("Ficheiro nao encontrado: ") + path;
      return false;
    }

    size_t sz = f.size();
    if (sz < 64 || sz > 0x1E0000UL) {
      f.close();
      outErr = String("Tamanho invalido em ") + path + " (" + sz + " bytes)";
      return false;
    }

    uint8_t hdr[24];
    if (f.read(hdr, sizeof(hdr)) != sizeof(hdr)) {
      f.close();
      outErr = String("Erro ao ler cabecalho de ") + path;
      return false;
    }

    uint16_t chipId = (uint16_t)hdr[12] | ((uint16_t)hdr[13] << 8);
    uint8_t hashAppended = hdr[23];
    if (hdr[0] != 0xE9 || chipId != 13) {
      f.close();
      outErr = String("Binario nao compativel com ESP32-C6 em ") + path;
      return false;
    }

    mbedtls_md5_context md5Ctx;
    mbedtls_md5_init(&md5Ctx);
    mbedtls_md5_starts(&md5Ctx);

    mbedtls_sha256_context shaCtx;
    mbedtls_sha256_init(&shaCtx);
    mbedtls_sha256_starts(&shaCtx, 0);

    size_t shaLimit = (hashAppended == 1 && sz > 32) ? (sz - 32) : sz;
    uint8_t embeddedSha[32];
    uint8_t buf[2048];

    f.seek(0);
    size_t offset = 0;
    while (offset < sz) {
      esp_task_wdt_reset();
      _sd.prepareBus();
      size_t toRead = sz - offset;
      if (toRead > sizeof(buf)) toRead = sizeof(buf);
      int n = f.read(buf, toRead);
      if (n <= 0) {
        mbedtls_md5_free(&md5Ctx);
        mbedtls_sha256_free(&shaCtx);
        f.close();
        outErr = String("Erro de leitura ao validar ") + path;
        return false;
      }

      mbedtls_md5_update(&md5Ctx, buf, (size_t)n);

      if (offset < shaLimit) {
        size_t shaBytes = shaLimit - offset;
        if (shaBytes > (size_t)n) shaBytes = (size_t)n;
        mbedtls_sha256_update(&shaCtx, buf, shaBytes);
      }

      if (hashAppended == 1 && offset + (size_t)n > shaLimit) {
        size_t startInBuf = (offset >= shaLimit) ? 0 : (shaLimit - offset);
        size_t dstOff = (offset + startInBuf) - shaLimit;
        size_t copyLen = (size_t)n - startInBuf;
        if (dstOff + copyLen <= 32) {
          memcpy(embeddedSha + dstOff, buf + startInBuf, copyLen);
        }
      }

      offset += (size_t)n;
      yield();
    }
    f.close();

    uint8_t md5Digest[16];
    mbedtls_md5_finish(&md5Ctx, md5Digest);
    mbedtls_md5_free(&md5Ctx);

    uint8_t shaDigest[32];
    mbedtls_sha256_finish(&shaCtx, shaDigest);
    mbedtls_sha256_free(&shaCtx);

    if (hashAppended == 1 && memcmp(shaDigest, embeddedSha, 32) != 0) {
      outErr = String("SHA-256 invalido (ficheiro corrompido): ") + path;
      return false;
    }

    char hexBuf[33];
    for (int i = 0; i < 16; i++) {
      snprintf(hexBuf + i * 2, 3, "%02x", md5Digest[i]);
    }
    hexBuf[32] = '\0';

    outSize = sz;
    outMd5Hex = String(hexBuf);
    return true;
  }

  void stepVerifying() {
    String err;
    if (_hasC6Bin) {
      if (!verifyEsp32C6Image("/firmware/c6.bin", _c6Size, _c6Md5, err)) {
        failOta(err);
        return;
      }
      addLog(LOG_OK, "c6.bin validado (SHA-256 OK, %u KB, MD5=%s)",
             (unsigned)(_c6Size / 1024), _c6Md5.substring(0, 8).c_str());
    }

    if (_hasLafvinBin) {
      if (!verifyEsp32C6Image("/firmware/lafvin.bin", _lafvinSize, _lafvinMd5, err)) {
        failOta(err);
        return;
      }
      addLog(LOG_OK, "lafvin.bin validado (SHA-256 OK, %u KB, MD5=%s)",
             (unsigned)(_lafvinSize / 1024), _lafvinMd5.substring(0, 8).c_str());
    }

    _overallProgress = 35;
    if (_hasC6Bin) {
      _c6RetryCount = 0;
      _state = OTA_C6_TRIGGER;
      _stateEnteredMs = millis();
    } else if (_hasLafvinBin) {
      beginLafvinFlash();
    } else {
      finishAllOta(false);
    }
  }

  void sendC6OtaCommand() {
    String ssid = _wifi.getSSID();
    String pass = _wifi.getConnectedPassword();
    String ip = _wifi.getIPAddress();

    if (_wifi.isAPMode() || ip == "0.0.0.0" || ssid == "Desconectado" ||
        ssid.isEmpty()) {
      char apName[32];
      snprintf(apName, sizeof(apName), "WINDDRAGONS-ROVER-%02d", _roverId);
      ssid = (_wifi.getSSID() != "Desconectado" && !_wifi.getSSID().isEmpty())
                 ? _wifi.getSSID()
                 : String(apName);
      pass = _wifi.getAPPassword();
      if (pass.isEmpty()) pass = "winddragon";
      ip = "192.168.4.1";
    }

    String otaUrl = "http://" + ip + "/firmware/c6.bin";
    String cmd = "CMD:OTA:" + ssid + "|" + pass + "|" + otaUrl;
    if (_cmdCb) {
      _cmdCb(cmd.c_str());
    }
  }

  void stepC6Trigger() {
    _c6State = "STARTING";
    _c6Progress = 0;
    _c6StatusReceived = false;
    _c6SilenceRetried = false;
    _lastC6StatusMs = millis();
    _overallProgress = 36;
    _stepTitle = "A iniciar OTA no Coprocessador C6...";
    _detailMsg = "Comando enviado por UART ao C6...";

    addLog(LOG_INFO, "A enviar comando OTA ao Coprocessador C6 (tentativa %u/2)...",
           (unsigned)(_c6RetryCount + 1));
    updateDisplay("COPROCESSADOR C6", "A INICIAR OTA C6", 5,
                  "A contactar C6 via UART...", UI_YELLOW);

    sendC6OtaCommand();
    _state = OTA_C6_WAIT;
    _stateEnteredMs = millis();
  }

  void stepC6Wait(uint32_t now) {
    if (!_c6StatusReceived && !_c6SilenceRetried &&
        (now - _stateEnteredMs >= 4000)) {
      _c6SilenceRetried = true;
      addLog(LOG_WARN, "Sem resposta do C6 apos 4s — a reenviar comando OTA...");
      sendC6OtaCommand();
    }

    uint32_t silenceMs = now - _lastC6StatusMs;
    if (silenceMs >= 35000) {
      if (_c6RetryCount < 1) {
        _c6RetryCount++;
        addLog(LOG_WARN, "Timeout do Coprocessador C6. A tentar novamente...");
        _state = OTA_C6_RETRY_WAIT;
        _stateEnteredMs = now;
      } else {
        failOta("Timeout sem resposta do Coprocessador C6");
      }
    }
  }

  void beginLafvinFlash() {
    _sd.prepareBus();
    _outFile = _sd.openFile("/firmware/lafvin.bin", FILE_READ);
    if (!_outFile) {
      failOta("Nao foi possivel abrir /firmware/lafvin.bin no SD");
      return;
    }

    if (!Update.begin(_lafvinSize, U_FLASH)) {
      _outFile.close();
      failOta(String("Erro ao iniciar Update Flash Master: ") + Update.errorString());
      return;
    }
    if (_lafvinMd5.length() == 32) {
      Update.setMD5(_lafvinMd5.c_str());
    }

    _lafvinFlashed = 0;
    _lastLcdPctBucket = 255;
    _state = OTA_LAFVIN_FLASH;
    _stateEnteredMs = millis();
    _overallProgress = 65;
    _stepTitle = "A gravar Master Lafvin (Waveshare)...";
    _detailMsg = "A escrever particao Flash OTA a partir do SD...";
    addLog(LOG_INFO, "A gravar Master Lafvin (%u KB) a partir do MicroSD...",
           (unsigned)(_lafvinSize / 1024));
    updateDisplay("MASTER LAFVIN", "A GRAVAR FLASH", 0,
                  "A escrever Flash OTA...", UI_CYAN);
  }

  void stepLafvinFlash() {
    uint8_t buf[2048];
    size_t chunkBudget = 16384;
    size_t doneThisTick = 0;

    while (_lafvinFlashed < _lafvinSize && doneThisTick < chunkBudget) {
      esp_task_wdt_reset();
      _sd.prepareBus();
      size_t toRead = _lafvinSize - _lafvinFlashed;
      if (toRead > sizeof(buf)) toRead = sizeof(buf);
      int n = _outFile.read(buf, toRead);
      if (n <= 0) {
        _outFile.close();
        failOta("Erro de leitura do SD durante gravacao do Master");
        return;
      }

      size_t written = Update.write(buf, (size_t)n);
      if (written != (size_t)n) {
        _outFile.close();
        failOta(String("Erro de escrita na Flash Master: ") + Update.errorString());
        return;
      }

      _lafvinFlashed += (size_t)n;
      doneThisTick += (size_t)n;
      yield();
    }

    uint8_t lafPct = (_lafvinSize > 0)
                         ? (uint8_t)((_lafvinFlashed * 100ULL) / _lafvinSize)
                         : 100;
    _overallProgress = 65 + (uint8_t)((lafPct * 33) / 100);
    char msg[64];
    snprintf(msg, sizeof(msg), "Master Lafvin: %u/%u KB (%u%%)",
             (unsigned)(_lafvinFlashed / 1024), (unsigned)(_lafvinSize / 1024),
             (unsigned)lafPct);
    _detailMsg = msg;

    uint8_t bucket = lafPct / 25;
    if (bucket != _lastLcdPctBucket) {
      _lastLcdPctBucket = bucket;
      updateDisplay("MASTER LAFVIN", "A GRAVAR FLASH", lafPct, msg, UI_CYAN);
    }

    if (_lafvinFlashed >= _lafvinSize) {
      _outFile.close();
      if (!Update.end(true)) {
        failOta(String("Falha na verificacao final da Flash Master: ") +
                Update.errorString());
        return;
      }
      _sd.deleteFile("/firmware/c6.bin", false);
      _sd.deleteFile("/firmware/lafvin.bin", false);
      finishAllOta(true);
    }
  }

  void finishAllOta(bool shouldReboot) {
    _state = OTA_DONE;
    _stateEnteredMs = millis();
    _overallProgress = 100;
    _stepTitle = shouldReboot
                     ? "Atualizacao concluida! A reiniciar Rover..."
                     : "Atualizacao concluida com sucesso!";
    _detailMsg = "100% verificado e gravado!";
    addLog(LOG_OK, shouldReboot
                       ? "OTA completo com 100%% de sucesso! O Rover vai reiniciar..."
                       : "OTA completo com 100%% de sucesso!");
    updateDisplay("SISTEMA ROVER", "ATUALIZACAO CONCLUIDA", 100,
                  shouldReboot ? "100% OK! A reiniciar..." : "100% Concluido!",
                  UI_GREEN);
    if (shouldReboot) {
      _rebootPending = true;
      _rebootAtMs = millis() + 2500;
    } else if (_display) {
      _display->setOtaActive(false);
    }
  }
};
