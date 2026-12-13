#include <Adafruit_NeoPixel.h>
#include <Arduino.h>
#include <Preferences.h>
#include <SPI.h>

#include "base_display.h"
#include "base_joystick.h"
#include "base_network.h"
#include "base_version.h"
#include "base_web_server.h"
#include "config_common.h"
#include "fleet_manager.h"
#include "lora_protocol.h"
#include "sd_card_manager.h"
#include "web_console.h"
#include "wifi_config_manager.h"

// =========================================================================
// WINDDRAGONS BASE STATION - LAFVIN MASTER FIRMWARE
// Placa: Lafvin ESP32-C6 LCD 1.47" (IPS ST7789 320x172)
// Arquitetura Universal Dual ESP32-C6:
//  - Master Lafvin: LCD ST7789, MicroSD TF, WiFi STA/AP, WebServer, Joystick
//  - Coprocessador C6: LoRa SX1278 (433 MHz) em barramento de hardware FSPI
//  - Inter-ESP Link: UART (Lafvin TX=GPIO 2, RX=GPIO 1 @ 115200 baud)
// =========================================================================

// Consola Web e Monitor de Logs em Tempo Real
WebConsoleClass webConsole;

// Componentes do Sistema
FleetManager fleet;
BaseJoystick joystick;
WiFiConfigManager wifiConfig;
BaseNetwork network(fleet, wifiConfig);
BaseDisplay display;
SDCardManager sdCard;
BaseWebServer webServer(wifiConfig, fleet, &sdCard, &network);
Adafruit_NeoPixel rgbLed(1, PIN_RGB_LED, NEO_GRB + NEO_KHZ800);

// UART Inter-ESP (Lafvin Master <-> C6 Coprocessor)
HardwareSerial interSerial(1);
uint32_t uartSeq = 0;
uint32_t lastUartPingTime = 0;
uint32_t lastUartRxTime = 0;
char queuedWebCommand[256] = "NONE";
bool loraReady = false;
BaseLoraDiagnostics baseLoraDiag;

// Temporizadores e controlo
uint32_t lastControlTxTime = 0;
const uint32_t CONTROL_TX_INTERVAL_MS = 100; // 10Hz stream de controlo

// Modo de navegação e controlo UI (alinhado com MotorStatus 0..5)
uint8_t currentNavMode = MOTOR_MANUAL;
uint8_t joyNeutralStopCount = 0;

// Botão BOOT
volatile bool flagPageChange = false;
volatile uint32_t lastBtnPressTime = 0;

uint32_t baseBleFlashUntilMs = 0;
uint8_t baseBleFlashR = 0, baseBleFlashG = 0, baseBleFlashB = 0;

void triggerBaseBleFlash(uint8_t r, uint8_t g, uint8_t b,
                         uint32_t durationMs = 2500) {
  baseBleFlashR = r;
  baseBleFlashG = g;
  baseBleFlashB = b;
  baseBleFlashUntilMs = millis() + durationMs;
}

void IRAM_ATTR isrBootButton() {
  uint32_t now = millis();
  if (now - lastBtnPressTime > 200) {
    lastBtnPressTime = now;
    flagPageChange = true;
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

void printLog(const char *format, ...) {
  char buf[256];
  va_list args;
  va_start(args, format);
  vsnprintf(buf, sizeof(buf), format, args);
  va_end(args);
  Serial.print(buf);
  webConsole.log(buf);
}

void setup() {
  Serial.begin(115200);
  Serial.setTxTimeoutMs(0); // Não-bloqueante USB CDC
  delay(200);

  printLog("\n=======================================================\n");
  printLog("  WINDDRAGONS BASE STATION: LAFVIN MASTER (LCD+SD+WIFI)\n");
  printLog("  Firmware: Master Lafvin %s (%s)\n", BASE_LAFVIN_VERSION,
           BASE_BUILD_DATE);
  printLog("=======================================================\n");

  // Desativar CS de periféricos SPI antes do arranque
  pinMode(PIN_LCD_CS, OUTPUT);
  digitalWrite(PIN_LCD_CS, HIGH);
  pinMode(PIN_SD_CS, OUTPUT);
  digitalWrite(PIN_SD_CS, HIGH);

  // 1. Inicializar Display ST7789
  display.begin();
  display.showBootScreen();
  display.bootLogf(UI_CYAN, 10, "[BOOT] WindDragons Base %s",
                   BASE_LAFVIN_VERSION);

  // 2. LED RGB NeoPixel
  rgbLed.begin();
  setRgbColor(20, 20, 0); // Amarelo: arranque
  display.bootLogf(UI_LIGHTGREY, 20, "[LED ] NeoPixel RGB ativo");

  // 3. Inicializar MicroSD Card
  printLog("[BASE] A inicializar cartao MicroSD... ");
  if (sdCard.begin()) {
    printLog("OK (%llu MB)!\n", sdCard.getCardSizeMB());
    display.bootLogf(UI_GREEN, 35, "[SD  ] MicroSD FAT32 pronto");
  } else {
    printLog("Sem cartao presente.\n");
    display.bootLogf(UI_YELLOW, 35, "[SD  ] Sem cartao presente");
  }

  // 3.1 Inicializar Frota & Missão (SD / NVS)
  fleet.begin(&sdCard);
  {
    uint8_t r = 0, g = 0, b = 0;
    fleet.getScaledModeColorRgb(static_cast<uint8_t>(fleet.getOperationState()),
                                r, g, b);
    setRgbColor(r, g, b);
  }
  display.bootLogf(UI_GREEN, 48, "[FROTA] %u rovers | %s",
                   (uint32_t)fleet.getRovers().size(),
                   fleet.getOperationStateBadge());

  // 4. Inicializar Joystick
  joystick.begin();
  printLog(
      "[JOY ] Auto-calibracao concluida: Y(IO0)=%d [%s] | X(IO3)=%d [%s]\n",
      joystick.getCenterY(),
      joystick.isAxisYConnected() ? "CONECTADO" : "FLUTUANTE/ABERTO",
      joystick.getCenterX(),
      joystick.isAxisXConnected() ? "CONECTADO" : "FLUTUANTE/ABERTO");
  display.bootLogf(UI_LIGHTGREY, 55, "[JOY ] IO0:%d IO3:%d",
                   joystick.getCenterY(), joystick.getCenterX());

  // 5. Configurar UART Inter-ESP (TX=GPIO 2, RX=GPIO 1) com o Coprocessador C6
  interSerial.setRxBufferSize(512);
  interSerial.begin(INTER_ESP_BAUDRATE, SERIAL_8N1, PIN_INTER_ESP_LAFVIN_RX,
                    PIN_INTER_ESP_LAFVIN_TX);
  display.bootLogf(UI_GREEN, 65, "[UART] Inter-ESP C6 115200");
  printLog("[BASE] UART com Coprocessador C6 iniciada (TX=GPIO%d, RX=GPIO%d @ "
           "%d baud)\n",
           PIN_INTER_ESP_LAFVIN_TX, PIN_INTER_ESP_LAFVIN_RX,
           INTER_ESP_BAUDRATE);

  // Consulta imediata de versão e sincronização de LED ao Coprocessador C6
  interSerial.println("CMD:GET_VER");
  interSerial.println(fleet.buildC6LedCfgCommand());
  interSerial.flush();

  // 6. Configurar WiFi e Gestor de Redes
  display.bootLogf(UI_YELLOW, 75, "[NET ] A ligar WiFi (STA)...");
  wifiConfig.begin(&sdCard);
  bool wifiOk = wifiConfig.autoConnect(8000, [](const char *ssid) {
    display.bootLogf(UI_YELLOW, 80, "[NET ] A testar '%s'...", ssid);
  });

  if (!wifiOk) {
    printLog("[BASE] Sem rede STA -> A ativar Modo AP (WindDragons-Base)\n");
    wifiConfig.startAccessPoint("WindDragons-Base", "12345678");
    display.bootLogf(UI_YELLOW, 85, "[NET ] Falha STA -> Modo AP");
    display.bootLogf(UI_CYAN, 88, "[NET ] AP: WindDragons-Base");
    display.bootLogf(UI_WHITE, 90, "[NET ] IP: 192.168.4.1");
  } else {
    printLog("[BASE] WiFi Conectado! SSID: %s | IP: %s\n",
             wifiConfig.getSSID().c_str(), wifiConfig.getIPAddress().c_str());
    display.bootLogf(UI_GREEN, 90, "[NET ] IP: %s",
                     wifiConfig.getIPAddress().c_str());
  }

  // 7. Configurar Callback de Comandos Web e Iniciar Servidor Web
  webServer.setLoraReadyPtr(&loraReady);
  webServer.setLoraDiagnosticsPtr(&baseLoraDiag);
  webServer.setCommandQueueCallback([](const char *cmd) {
    if (cmd && strlen(cmd) > 0) {
      if (strncmp(cmd, "CMD:OTA:", 8) == 0) {
        // Envio imediato repetido (x3) para garantir receção do comando de OTA
        // pelo C6
        for (int i = 0; i < 3; i++) {
          interSerial.println(cmd);
          interSerial.flush();
          delay(25);
        }
        printLog("[BASE LAFVIN] >>> DISPARO OTA DIRETO UART C6 (x3): %s\n",
                 cmd);
      } else {
        interSerial.println(cmd);
        interSerial.flush();
        printLog("[BASE LAFVIN] >>> COMANDO UART DIRETO: %s\n", cmd);
      }
      strncpy(queuedWebCommand, cmd, sizeof(queuedWebCommand) - 1);
      queuedWebCommand[sizeof(queuedWebCommand) - 1] = '\0';
    }
  });
  webServer.begin();
  display.bootLogf(UI_GREEN, 95, "[HTTP] Servidor Web OK");

  // 8. Iniciar sincronização Cloud
  network.begin();
  display.bootLogf(UI_CYAN, 98, "[SYNC] Sincronizacao Cloud");

  // 9. Configurações de display
  Preferences dispPrefs;
  if (dispPrefs.begin("base_display", true)) {
    bool joyScr = dispPrefs.getBool("joy_scr", true);
    display.setJoystickScreenEnabled(joyScr);
    uint8_t bright = dispPrefs.getUChar("brightness", display.getBrightness());
    display.setBrightness(bright);
    dispPrefs.end();
  } else {
    display.setJoystickScreenEnabled(true);
  }
  webServer.setDisplay(&display);
  webServer.setCurrentNavModePtr(&currentNavMode);
  display.setWiFiConfigManager(&wifiConfig);

  // Finalizar ecrã de arranque -> vai para o Home Menu
  display.endBootScreen(1200);
  display.setPage(BASE_PAGE_HOME);

  // Botão BOOT / Clique Joystick (GPIO 9) gerido com debounce curto/longo em
  // BaseJoystick
  pinMode(PIN_BTN_BOOT, INPUT_PULLUP);
  flagPageChange = false;
}

static void dispatchActionOverUart(const QueuedCommand &qCmd, uint8_t targetId,
                                   bool isRetry = false) {
  // Encaminhar para o Coprocessador C6 via UART:
  // CMD:ACTION:<target_id>:<action>:<cmd_id>:<depth>:<dur>:<lat7>:<lng7>
  char cmdBuf[128];
  snprintf(cmdBuf, sizeof(cmdBuf), "CMD:ACTION:%u:%u:%u:%u:%u:%ld:%ld\n",
           targetId, qCmd.action, qCmd.command_id, qCmd.depth_cm,
           qCmd.duration_s, (long)qCmd.target_lat, (long)qCmd.target_lng);
  interSerial.print(cmdBuf);
  interSerial.flush();
  if (isRetry) {
    printLog("[BASE LAFVIN] >>> Reenvio Comando #%u (%s) -> Rover #%u "
             "(aguarda ACK)\n",
             qCmd.command_id, get_action_str(qCmd.action), targetId);
  } else {
    printLog("[BASE LAFVIN] >>> Disparado Comando de Acao #%u (%s) -> Rover "
             "#%u via UART C6\n",
             qCmd.command_id, get_action_str(qCmd.action), targetId);
  }
}

void transmitControlOrCommand() {
  uint8_t targetRoverId = fleet.getSelectedRoverId();
  if (targetRoverId == 0)
    targetRoverId = 1;

  bool inManualControlPage =
      (display.getCurrentPage() == BASE_PAGE_ROVER_CONTROL &&
       !display.isControlExitPromptActive());
  int8_t joyThr = inManualControlPage ? joystick.getThrottle() : 0;
  int8_t joyRud = inManualControlPage ? joystick.getRudder() : 0;
  int8_t joyJog = inManualControlPage ? joystick.getAnchorJog() : 0;
  bool joyDeflected = (joyThr != 0 || joyRud != 0 || joyJog != 0);

  // Prioridade 1: Paragem de Emergência imediata (nunca bloqueada pelo joystick)
  if (fleet.hasImmediateStopPending()) {
    QueuedCommand qCmd = fleet.popPendingCommand();
    uint8_t targetId =
        (qCmd.target_rover_id > 0) ? qCmd.target_rover_id : targetRoverId;
    joyNeutralStopCount = 0;
    webServer.clearWebControl();
    currentNavMode = MOTOR_IDLE;
    fleet.trackDispatchedCommand(qCmd, millis());
    dispatchActionOverUart(qCmd, targetId, false);
    return;
  }

  // Prioridade 2: Comandos de Ação pendentes (exceto modos autónomos se o
  // joystick físico estiver ativamente defletido em override manual)
  if (fleet.hasPendingCommand()) {
    if (joyDeflected) {
      fleet.cancelPendingForRover(targetRoverId, true);
    }
    if (fleet.hasPendingCommand()) {
      QueuedCommand qCmd = fleet.popPendingCommand();
      uint8_t targetId =
          (qCmd.target_rover_id > 0) ? qCmd.target_rover_id : targetRoverId;
      fleet.trackDispatchedCommand(qCmd, millis());
      dispatchActionOverUart(qCmd, targetId, false);
      return;
    }
  }

  // Prioridade 3: Transmissão de controlo manual ao rover alvo (override
  // imediato sobre qualquer modo autónomo pendente ou em retry)
  uint8_t ctrlTargetId = targetRoverId;
  int8_t thr = 0;
  int8_t rud = 0;
  int8_t jog = 0;

  if (joyDeflected) {
    webServer.clearWebControl();
    fleet.cancelPendingForRover(ctrlTargetId, true);
    currentNavMode = MOTOR_MANUAL;
    joyNeutralStopCount =
        3; // Garante envio de 3 pacotes neutros ao largar o joystick físico
    thr = joyThr;
    rud = joyRud;
    jog = joyJog;
  } else if (joyNeutralStopCount > 0) {
    joyNeutralStopCount--;
    thr = 0;
    rud = 0;
    jog = 0;
  } else if (webServer.consumeWebControlBurst()) {
    uint8_t webTargetId = webServer.getWebTargetRoverId();
    if (webTargetId != 0)
      ctrlTargetId = webTargetId;
    fleet.cancelPendingForRover(ctrlTargetId, true);
    currentNavMode = MOTOR_MANUAL;
    thr = webServer.getWebThrottle();
    rud = webServer.getWebRudder();
    jog = webServer.getWebAnchorJog();
  } else {
    // Prioridade 4: Reenvio periódico de comandos de modo/ação não confirmados
    QueuedCommand retryCmd;
    if (fleet.popDueRetryCommand(millis(), retryCmd, 450)) {
      uint8_t targetId =
          (retryCmd.target_rover_id > 0) ? retryCmd.target_rover_id
                                         : targetRoverId;
      dispatchActionOverUart(retryCmd, targetId, true);
    }
    return;
  }

  // Encaminhar para o Coprocessador C6 via UART:
  // CMD:CTRL:<target_id>:<thr>:<rud>:<jog>:<mode>
  char ctrlBuf[64];
  snprintf(ctrlBuf, sizeof(ctrlBuf), "CMD:CTRL:%u:%d:%d:%d:%d\n", ctrlTargetId,
           thr, rud, jog, MOTOR_MANUAL);
  interSerial.print(ctrlBuf);
}

void handleUartFromC6() {
  uint32_t now = millis();
  while (interSerial.available()) {
    char c = (char)interSerial.read();
    static char rxBuf[320];
    static size_t rxIdx = 0;

    if (c == '\n' || c == '\r') {
      if (rxIdx > 0) {
        rxBuf[rxIdx] = '\0';
        lastUartRxTime = now;

        if (strncmp(rxBuf, "TELEM:", 6) == 0) {
          // Formato:
          // TELEM:<id>:<voltMv>:<pct>:<lat7>:<lng7>:<spdCmS>:<head10>:<sats>:<fix>:<motSt>:<ancSt>:<depthCm>:<cmdId>:<rssi>:<snr>[:<roll10>:<pitch10>:<cmpFlags>[:<wSpd10>:<wGust10>:<wDir10>:<wFlags>[:<driftDm>:<driftBrg10>:<driftFlags>:<watchRadM>]]]
          uint32_t roverId = 0, batMv = 0, batPct = 0, spdCmS = 0, head10 = 0;
          uint32_t sats = 0, fix = 0, motSt = 0, ancSt = 0, depthCm = 0,
                   cmdId = 0, cmpFlags = 0;
          uint32_t wSpd10 = 0, wGust10 = 0, wDir10 = 0, wFlags = 0;
          uint32_t driftDm = 0, driftBrg10 = 0, driftFlags = 0, watchRadM = 0;
          long lat7 = 0, lng7 = 0;
          float rssi = 0.0f, snr = 0.0f;
          int roll10 = 0, pitch10 = 0;

          int parsed = sscanf(
              rxBuf + 6,
              "%u:%u:%u:%ld:%ld:%u:%u:%u:%u:%u:%u:%u:%u:%f:%f:%d:%d:%u:%u:%u:"
              "%u:%u:%u:%u:%u:%u",
              &roverId, &batMv, &batPct, &lat7, &lng7, &spdCmS, &head10, &sats,
              &fix, &motSt, &ancSt, &depthCm, &cmdId, &rssi, &snr, &roll10,
              &pitch10, &cmpFlags, &wSpd10, &wGust10, &wDir10, &wFlags,
              &driftDm, &driftBrg10, &driftFlags, &watchRadM);
          if (parsed >= 12 && roverId > 0) {
            PacketTelemetry pkt;
            memset(&pkt, 0, sizeof(pkt));
            pkt.magic = LORA_MAGIC_BYTE;
            pkt.msg_type = MSG_TELEMETRY;
            pkt.rover_id = (uint8_t)roverId;
            pkt.battery_mv = (uint16_t)batMv;
            pkt.battery_pct = (uint8_t)batPct;
            pkt.lat_deg7 = lat7;
            pkt.lng_deg7 = lng7;
            pkt.speed_cm_s = (uint16_t)spdCmS;
            pkt.heading_deg10 = (uint16_t)head10;
            pkt.satellites = (uint8_t)sats;
            pkt.fix_quality = (uint8_t)fix;
            pkt.motor_status = (uint8_t)motSt;
            pkt.anchor_status = (uint8_t)ancSt;
            pkt.anchor_depth_cm = (uint16_t)depthCm;
            pkt.last_cmd_id = (uint16_t)cmdId;
            pkt.roll_deg10 = (int16_t)roll10;
            pkt.pitch_deg10 = (int16_t)pitch10;
            pkt.compass_flags = (uint8_t)cmpFlags;
            if (parsed >= 22) {
              pkt.wind_speed_kn10 = (uint16_t)wSpd10;
              pkt.wind_gust_kn10 = (uint16_t)wGust10;
              pkt.wind_dir_deg10 = (uint16_t)wDir10;
              pkt.wind_flags = (uint8_t)wFlags;
            }
            if (parsed >= 26) {
              pkt.drift_dist_dm = (uint16_t)driftDm;
              pkt.drift_bearing_deg10 = (uint16_t)driftBrg10;
              pkt.drift_flags = (uint8_t)driftFlags;
              pkt.watch_radius_m = (uint8_t)watchRadM;
            }

            loraReady = true;
            fleet.updateTelemetry(pkt, (int16_t)rssi);
            printLog(
                "[BASE LAFVIN] <<< Telemetria Rover #%u (Bat: %.2fV %u%% "
                "| Proa: %.1f° [%s] Vento: %.1fkn @ %.0f° [%s] | RSSI: %.1f "
                "dBm)\n",
                roverId, batMv / 1000.0f, batPct, head10 / 10.0f,
                unpack_compass_active((uint8_t)cmpFlags) ? "BNO055" : "GPS",
                pkt.wind_speed_kn10 / 10.0f, pkt.wind_dir_deg10 / 10.0f,
                unpack_wind_active(pkt.wind_flags)
                    ? (unpack_wind_true(pkt.wind_flags) ? "REAL" : "APAR")
                    : "OFF",
                rssi);
          }
        } else if (strncmp(rxBuf, "PONG:OTA:", 9) == 0) {
          printLog("[BASE LAFVIN] ★ C6 OTA: %s\n", rxBuf + 9);
          webServer.setC6OtaStatus(rxBuf + 9);
        } else if (strncmp(rxBuf, "PONG:VER:", 9) == 0) {
          bool firstHandshake = (webServer.getC6Version().isEmpty() ||
                                 webServer.getC6Version() == "Desconhecido" ||
                                 webServer.getC6Version() != (rxBuf + 9));
          if (firstHandshake) {
            printLog("[BASE LAFVIN] ★ Versao Coprocessador C6: %s\n",
                     rxBuf + 9);
            webServer.setC6Version(rxBuf + 9);
            display.setC6Version(rxBuf + 9);
            String ledCfgCmd = fleet.buildC6LedCfgCommand();
            interSerial.println(ledCfgCmd);
            interSerial.flush();
          }
        } else if (strncmp(rxBuf, "LORA_STAT:", 10) == 0) {
          char st[16] = "OK";
          uint32_t txP = 0, rxT = 0, ago = 999999;
          float rssi = 0.0f, snr = 0.0f;
          int isPoll = 1;
          if (sscanf(rxBuf + 10, "%15[^:]:%u:%u:%lu:%f:%f:%d", st, &txP, &rxT,
                     &ago, &rssi, &snr, &isPoll) >= 5) {
            baseLoraDiag.hwReady = (strcmp(st, "OK") == 0);
            baseLoraDiag.txPolls = txP;
            baseLoraDiag.rxTelems = rxT;
            baseLoraDiag.lastRxSecAgo = ago;
            baseLoraDiag.rssi = rssi;
            baseLoraDiag.snr = snr;
            baseLoraDiag.isPolling = (isPoll != 0);
            loraReady = baseLoraDiag.hwReady;
          }
        } else if (strncmp(rxBuf, "CHECKIN:", 8) == 0) {
          unsigned int rvId = 0, bRole = 0, spdCms = 0, flagsWp = 0, evtSeq = 0;
          unsigned long rdrId = 0;
          long lat7 = 0, lng7 = 0;
          int rssi = 0;
          if (sscanf(rxBuf + 8, "%u:%u:%lu:%ld:%ld:%u:%u:%u:%d", &rvId, &bRole,
                     &rdrId, &lat7, &lng7, &spdCms, &flagsWp, &evtSeq,
                     &rssi) >= 7) {
            FleetManager::PendingWatchCheckIn ci;
            ci.rover_id = static_cast<uint8_t>(rvId);
            ci.buoy_role = static_cast<uint8_t>(bRole);
            ci.rider_id = static_cast<uint32_t>(rdrId);
            ci.lat_deg7 = static_cast<int32_t>(lat7);
            ci.lng_deg7 = static_cast<int32_t>(lng7);
            ci.speed_cm_s = static_cast<uint16_t>(spdCms);
            ci.wp_idx = static_cast<uint8_t>((flagsWp >> 4) & 0x0F);
            ci.pass_type = static_cast<uint8_t>(flagsWp & 0x0F);
            ci.event_seq = static_cast<uint8_t>(evtSeq);
            ci.rssi = static_cast<int16_t>(rssi);
            ci.rx_ms = now;
            fleet.pushWatchCheckIn(ci);
            network.triggerImmediateSync();

            char title[36], l1[44], l2[44];
            if (ci.pass_type == WD_PASS_ACK) {
              snprintf(title, sizeof(title), "ACK RELOGIO -> BASE -> SITE");
              snprintf(l1, sizeof(l1), "Rover #%u | Cmd #%u (%s)", rvId,
                       ci.speed_cm_s, wd_ble_race_state_label(ci.wp_idx));
              snprintf(l2, sizeof(l2), "A enviar confirmacao ao Site...");
              display.showBleBanner(title, l1, l2, UI_GREEN, 4000);
              triggerBaseBleFlash(0, 120, 40, 2500);
            } else {
              snprintf(title, sizeof(title), "RELOGIO -> ROVER #%u -> SITE",
                       rvId);
              snprintf(l1, sizeof(l1), "%s #%u | Rider %04lX",
                       wd_ble_pass_type_label(ci.pass_type), ci.speed_cm_s,
                       rdrId & 0xFFFFUL);
              snprintf(l2, sizeof(l2), "A enviar p/ Site (HTTPS)...");
              display.showBleBanner(title, l1, l2, UI_CYAN, 4000);
              triggerBaseBleFlash(0, 90, 120, 2500);
            }
            printLog("[BASE LAFVIN] ★ Check-In BLE -> Site: Rover #%u %s val=%u\n",
                     rvId, wd_ble_pass_type_label(ci.pass_type), spdCms);
          }
        } else if (strncmp(rxBuf, "PONG:", 5) == 0) {
          loraReady = true;
          webConsole.logf("[C6] %s", rxBuf);
        } else {
          webConsole.logf("[C6] %s", rxBuf);
        }
        rxIdx = 0;
      }
    } else {
      if (rxIdx < sizeof(rxBuf) - 1) {
        rxBuf[rxIdx++] = c;
      }
    }
  }
}

void handleInputsAndMenu(uint32_t now, bool &forceDisplay) {
  (void)now;
  joystick.update();
  static bool lastModeRaw = false;
  bool curModeRaw = (digitalRead(PIN_BTN_MODE) == LOW);
  bool btnModeEdge = (curModeRaw && !lastModeRaw);
  lastModeRaw = curModeRaw;

  BaseScreenPage page = display.getCurrentPage();

  // Páginas interativas de Joystick (Teste de Joystick e Comando Manual
  // Direto): Para sair: manter BOOT premido durante 3 segundos -> abre modal
  // "SAIR | CONTINUAR"
  if (page == BASE_PAGE_CONFIG_JOY || page == BASE_PAGE_ROVER_CONTROL) {
    BaseScreenPage parentPage = (page == BASE_PAGE_CONFIG_JOY)
                                    ? BASE_PAGE_CONFIG_MENU
                                    : BASE_PAGE_ROVER_MENU;
    if (!display.isControlExitPromptActive()) {
      // Atualizar barra visual de hold BOOT (3 segundos)
      display.setBootHoldProgressPct(joystick.getBootHoldProgressPct(3000));
      // Consumir cliques curtos/longos normais para não sair acidentalmente
      joystick.wasShortClicked();
      joystick.wasLongClicked();

      if (joystick.wasBootHeld3s()) {
        display.setBootHoldProgressPct(0);
        display.setControlExitPromptActive(true);
        joystick.disarmNavX();
        forceDisplay = true;
        printLog("[UI] Hold BOOT 3s -> Mostrar opcao SAIR | CONTINUAR\n");
      }
    } else {
      // Prompt "SAIR | CONTINUAR" ativo:
      // Y ou X alterna entre SAIR (0) e CONTINUAR (1); Clique BOOT confirma
      int8_t navY = joystick.getNavY();
      int8_t navX = joystick.getNavX();
      bool bootClick = joystick.wasShortClicked() || joystick.wasLongClicked();
      joystick.wasBootHeld3s();

      if (bootClick) {
        if (display.getControlExitCursorIdx() == 0) {
          // SAIR selecionado -> Volta para o menu pai
          display.setControlExitPromptActive(false);
          joystick.disarmNav();
          display.setPage(parentPage);
          forceDisplay = true;
          printLog("[UI] Confirmou SAIR -> Menu Pai\n");
        } else {
          // CONTINUAR selecionado -> Fecha o popup e permanece na página
          display.setControlExitPromptActive(false);
          joystick.disarmNav();
          forceDisplay = true;
          printLog("[UI] Confirmou CONTINUAR\n");
        }
      } else if (navY != 0 || navX != 0) {
        display.setControlExitCursorIdx(
            (display.getControlExitCursorIdx() + 1) % 2);
        forceDisplay = true;
      }
    }
    return;
  }

  // Ecrã de inserção de texto com teclado QWERTY (Password WiFi ou Nome da
  // Estação Base):
  if (page == BASE_PAGE_CONFIG_WIFI_PASS || page == BASE_PAGE_CONFIG_NAME) {
    bool isNamePage = (page == BASE_PAGE_CONFIG_NAME);
    BaseScreenPage backPage =
        isNamePage ? BASE_PAGE_CONFIG_MENU
                   : (wifiConfig.hasSavedNetwork(display.getWifiTargetSsid())
                          ? BASE_PAGE_CONFIG_WIFI_NET_OPTS
                          : BASE_PAGE_CONFIG_WIFI_SCAN);
    int8_t dx = joystick.getNavXRepeat();
    int8_t dy = joystick.getNavY();
    bool keyClick = joystick.wasShortClicked();
    bool longCancel = joystick.wasLongClicked();
    joystick.wasBootHeld3s();

    if (dx != 0 || dy != 0) {
      display.moveWifiKbCursor(dx, dy);
      forceDisplay = true;
    }
    if (btnModeEdge) {
      display.backspaceWifiPass();
      forceDisplay = true;
    } else if (longCancel) {
      display.setPage(backPage);
      joystick.disarmNavX();
      forceDisplay = true;
      printLog("[UI] Teclado QWERTY cancelado -> Voltar\n");
    } else if (keyClick) {
      uint8_t act = display.pressWifiKbKey();
      forceDisplay = true;
      if (act == 1) {
        // SAIR
        display.setPage(backPage);
        joystick.disarmNavX();
        printLog("[UI] Teclado QWERTY: SAIR -> Voltar\n");
      } else if (act == 2) {
        if (isNamePage) {
          // GUARDAR Nome da Estação Base
          String newName = display.getWifiPassBuf();
          newName.trim();
          joystick.disarmNavX();
          if (newName.length() > 0) {
            fleet.setStationName(newName.c_str(), true);
            display.showFeedback("NOME DA BASE GUARDADO!", 2000);
            printLog("[UI] Nome da Estacao Base alterado para: %s\n",
                     fleet.getStationName());
          } else {
            display.showFeedback("NOME INVALIDO (VAZIO)", 2000);
          }
          display.setPage(BASE_PAGE_CONFIG_MENU);
          forceDisplay = true;
        } else {
          // LIGAR: guardar credenciais e conectar
          String targetSsid = display.getWifiTargetSsid();
          String targetPass = display.getWifiPassBuf();
          bool alreadySaved = wifiConfig.hasSavedNetwork(targetSsid);
          printLog("[UI] A guardar e ligar a rede WiFi: %s\n",
                   targetSsid.c_str());
          display.showWifiConnectingScreen(targetSsid.c_str());
          wifiConfig.addOrUpdateNetwork(targetSsid, targetPass, !alreadySaved);
          bool ok = wifiConfig.connectTo(targetSsid, 8000);
          joystick.disarmNavX();
          if (ok) {
            display.showFeedback("WIFI GUARDADO E LIGADO!", 2000);
            printLog("[UI] Conectado a nova rede WiFi: %s (%s)\n",
                     targetSsid.c_str(), wifiConfig.getIPAddress().c_str());
          } else {
            wifiConfig.startAccessPoint("WindDragons-Base", "12345678");
            display.showFeedback("FALHA! MODO AP ATIVO", 2000);
            printLog("[UI] Falha ao ligar a %s -> Fallback Modo AP\n",
                     targetSsid.c_str());
          }
          display.setPage(BASE_PAGE_CONFIG_WIFI);
          forceDisplay = true;
        }
      }
    }
    return;
  }

  // Navegação padrão por Joystick:
  // Eixo Y: itera por cada menu (-1 = Cima, +1 = Baixo)
  // Eixo X Esquerda (-1): sai da página para o menu/página pai
  // Eixo X Direita (+1): entra na página ou confirma seleção
  int8_t navY = joystick.getNavY();
  int8_t navX = joystick.getNavX();
  bool bootShort = joystick.wasShortClicked();
  bool bootLong = joystick.wasLongClicked();
  bool clickEnter = bootShort;
  bool clickBack = btnModeEdge || bootLong;

  switch (page) {
  case BASE_PAGE_HOME:
    if (navY != 0) {
      display.setHomeMenuIdx((display.getHomeMenuIdx() + 2 + navY) % 2);
      forceDisplay = true;
    }
    if (navX == 1 || clickEnter) {
      if (display.getHomeMenuIdx() == 0) {
        display.setPage(BASE_PAGE_MISSION_MENU);
        printLog("[UI] Home -> Missao\n");
      } else {
        display.setPage(BASE_PAGE_CONFIG_MENU);
        printLog("[UI] Home -> Configuracoes\n");
      }
      forceDisplay = true;
    }
    break;

  case BASE_PAGE_MISSION_MENU:
    if (navY != 0) {
      display.setMissionMenuIdx((display.getMissionMenuIdx() + 3 + navY) % 3);
      forceDisplay = true;
    }
    if (navX == -1 || clickBack) {
      display.setPage(BASE_PAGE_HOME);
      forceDisplay = true;
      printLog("[UI] Missao -> Home\n");
    } else if (navX == 1 || clickEnter) {
      if (display.getMissionMenuIdx() == 0) {
        display.setStateCursorIdx((uint8_t)fleet.getOperationState());
        display.setPage(BASE_PAGE_MISSION_STATE);
        printLog("[UI] Missao -> Estado\n");
      } else if (display.getMissionMenuIdx() == 1) {
        const auto &rovers = fleet.getRovers();
        uint8_t selId = fleet.getSelectedRoverId();
        for (size_t i = 0; i < rovers.size(); ++i) {
          if (rovers[i].id == selId) {
            display.setRoverListIdx((uint8_t)i, rovers.size());
            break;
          }
        }
        display.setPage(BASE_PAGE_ROVER_LIST);
        printLog("[UI] Missao -> Lista de Rovers\n");
      } else {
        joystick.disarmNav();
        joystick.wasShortClicked();
        joystick.wasLongClicked();
        display.setRtlConfirmIdx(0);
        display.setPage(BASE_PAGE_MISSION_SET_ALL_RTL);
        printLog("[UI] Missao -> Confirmar SET ALL RTL\n");
      }
      forceDisplay = true;
    }
    break;

  case BASE_PAGE_MISSION_SET_ALL_RTL:
    if (bootShort || bootLong) {
      if (display.getRtlConfirmIdx() == 0) {
        fleet.recordRoverHome(BROADCAST_ROVER_ID, 0, 0);
        fleet.queueCommand(BROADCAST_ROVER_ID, fleet.nextCommandId(),
                           ACTION_SET_HOME);
        for (const auto &rv : fleet.getRovers()) {
          fleet.queueCommand(rv.id, fleet.nextCommandId(), ACTION_SET_HOME);
        }
        display.showFeedback("SET ALL RTL ENVIADO!", 1500);
        printLog("[UI] ★ Missao -> SET ALL RTL confirmado e enviado (%u rovers "
                 "+ broadcast)\n",
                 (unsigned)fleet.getRovers().size());
      } else {
        printLog("[UI] SET ALL RTL: Cancelar -> Menu Missao\n");
      }
      joystick.disarmNav();
      display.setPage(BASE_PAGE_MISSION_MENU);
      forceDisplay = true;
    } else if (navY != 0 || navX != 0) {
      display.setRtlConfirmIdx((display.getRtlConfirmIdx() + 1) % 2);
      forceDisplay = true;
    } else if (btnModeEdge) {
      joystick.disarmNav();
      display.setPage(BASE_PAGE_MISSION_MENU);
      forceDisplay = true;
      printLog("[UI] SET ALL RTL cancelado -> Menu Missao\n");
    }
    break;

  case BASE_PAGE_MISSION_STATE:
    if (navY != 0) {
      display.setStateCursorIdx((display.getStateCursorIdx() + 5 + navY) % 5);
      forceDisplay = true;
    }
    if (navX == -1 || clickBack) {
      display.setPage(BASE_PAGE_MISSION_MENU);
      forceDisplay = true;
      printLog("[UI] Estado -> Missao\n");
    } else if (navX == 1 || clickEnter) {
      uint8_t stIdx = display.getStateCursorIdx();
      if (stIdx < 4) {
        BaseOperationState newSt = static_cast<BaseOperationState>(stIdx);
        fleet.setOperationState(newSt);
        char fb[40];
        snprintf(fb, sizeof(fb), "ESTADO: %s", fleet.getOperationStateStr());
        display.showFeedback(fb, 1500);
        forceDisplay = true;
        printLog("[UI] Estado da Missao alterado para: %s\n",
                 fleet.getOperationStateStr());
      } else {
        joystick.disarmNav();
        joystick.wasShortClicked();
        joystick.wasLongClicked();
        display.setRtlConfirmIdx(0);
        display.setPage(BASE_PAGE_MISSION_RTL_ALL);
        forceDisplay = true;
        printLog("[UI] Estado -> Confirmar RETURN HOME TODAS AS BOIAS\n");
      }
    }
    break;

  case BASE_PAGE_MISSION_RTL_ALL:
    if (bootShort || bootLong) {
      if (display.getRtlConfirmIdx() == 0) {
        webServer.clearWebControl();
        joyNeutralStopCount = 0;
        currentNavMode = MOTOR_RTL;
        bool hasZones = (fleet.getActiveNoGoZoneCount() > 0);
        if (!hasZones) {
          fleet.queueCommand(BROADCAST_ROVER_ID, fleet.nextCommandId(),
                             ACTION_RTL);
        }
        bool anyMissingHome = false;
        uint8_t detourCnt = 0;
        for (const auto &rv : fleet.getRovers()) {
          SafeRoutePlan rtlPlan;
          fleet.queueSafeRtl(rv.id, fleet.nextCommandId(), 0, 0, rtlPlan);
          if (rtlPlan.detour)
            detourCnt++;
          if (rv.is_online && !rv.home_set) {
            anyMissingHome = true;
          }
        }
        if (detourCnt > 0) {
          display.showFeedback("RTL C/ DESVIO!", 1800);
        } else {
          display.showFeedback(
              anyMissingHome ? "RTL TODAS (VER HOME!)" : "RTL TODAS ENVIADO!",
              1800);
        }
        printLog("[UI] ★ Estado -> RETURN HOME TODAS confirmado e enviado (%u "
                 "rovers | desvios=%u)\n",
                 (unsigned)fleet.getRovers().size(), (unsigned)detourCnt);
      } else {
        printLog("[UI] RETURN HOME TODAS: Cancelar -> Estado\n");
      }
      joystick.disarmNav();
      display.setPage(BASE_PAGE_MISSION_STATE);
      forceDisplay = true;
    } else if (navY != 0 || navX != 0) {
      display.setRtlConfirmIdx((display.getRtlConfirmIdx() + 1) % 2);
      forceDisplay = true;
    } else if (btnModeEdge) {
      joystick.disarmNav();
      display.setPage(BASE_PAGE_MISSION_STATE);
      forceDisplay = true;
      printLog("[UI] RETURN HOME TODAS cancelado -> Estado\n");
    }
    break;

  case BASE_PAGE_ROVER_LIST: {
    const auto &rovers = fleet.getRovers();
    size_t total = rovers.size();
    if (navY != 0 && total > 0) {
      uint8_t nextIdx = (display.getRoverListIdx() + total + navY) % total;
      display.setRoverListIdx(nextIdx, total);
      fleet.selectRoverById(rovers[nextIdx].id);
      forceDisplay = true;
    }
    if (navX == -1 || clickBack) {
      display.setPage(BASE_PAGE_MISSION_MENU);
      forceDisplay = true;
      printLog("[UI] Lista de Rovers -> Missao\n");
    } else if ((navX == 1 || clickEnter) && total > 0) {
      uint8_t idx = display.getRoverListIdx();
      if (idx < total) {
        fleet.selectRoverById(rovers[idx].id);
      }
      display.setRoverMenuIdx(0);
      display.setPage(BASE_PAGE_ROVER_MENU);
      forceDisplay = true;
      printLog("[UI] Lista de Rovers -> Rover #%u\n",
               fleet.getSelectedRoverId());
    }
    break;
  }

  case BASE_PAGE_ROVER_MENU:
    if (navY != 0) {
      display.setRoverMenuIdx((display.getRoverMenuIdx() + 6 + navY) % 6);
      forceDisplay = true;
    }
    if (navX == -1 || clickBack) {
      display.setPage(BASE_PAGE_ROVER_LIST);
      forceDisplay = true;
      printLog("[UI] Rover Menu -> Lista de Rovers\n");
    } else if (navX == 1 || clickEnter) {
      uint8_t mMenuIdx = display.getRoverMenuIdx();
      if (mMenuIdx == 0) {
        uint8_t rId = fleet.getSelectedRoverId();
        if (rId == 0 && !fleet.getRovers().empty()) {
          uint8_t idx = display.getRoverListIdx();
          rId = (idx < fleet.getRovers().size()) ? fleet.getRovers()[idx].id
                                                 : fleet.getRovers()[0].id;
        }
        if (rId != 0) {
          webServer.clearWebControl();
          joyNeutralStopCount = 0;
          currentNavMode = MOTOR_IDLE;
          fleet.queueEmergencyStop(rId, fleet.nextCommandId());
          display.showFeedback("PARAGEM EMERG. ENVIADA!", 1800);
          printLog("[UI] ★ Rover Menu -> PARAGEM DE EMERGENCIA enviada ao Rover "
                   "#%u\n",
                   rId);
        }
      } else if (mMenuIdx == 1) {
        FleetRover *selR = fleet.getSelectedRover();
        uint8_t initMode =
            (selR && selR->motor_status < 6)
                ? selR->motor_status
                : (currentNavMode < 6 ? currentNavMode : MOTOR_MANUAL);
        display.setRoverModeIdx(initMode);
        display.setPage(BASE_PAGE_ROVER_MODE);
        printLog("[UI] Rover Menu -> Modo\n");
      } else if (mMenuIdx == 2) {
        joystick.wasBootHeld3s();
        display.setControlExitPromptActive(false);
        display.setBootHoldProgressPct(0);
        uint8_t rId = fleet.getSelectedRoverId();
        if (rId != 0) {
          webServer.clearWebControl();
          joyNeutralStopCount = 0;
          currentNavMode = MOTOR_MANUAL;
          fleet.queueCommand(rId, fleet.nextCommandId(), ACTION_MANUAL);
        }
        display.setPage(BASE_PAGE_ROVER_CONTROL);
        printLog("[UI] Rover Menu -> Comando\n");
      } else if (mMenuIdx == 3) {
        display.setRoverAnchorIdx(0);
        display.setPage(BASE_PAGE_ROVER_ANCHOR);
        printLog("[UI] Rover Menu -> Ancora\n");
      } else if (mMenuIdx == 4) {
        joystick.disarmNav();
        joystick.wasShortClicked();
        joystick.wasLongClicked();
        display.setRtlConfirmIdx(0);
        display.setPage(BASE_PAGE_ROVER_SET_RTL);
        printLog("[UI] Rover Menu -> Confirmar SET RTL\n");
      } else {
        joystick.disarmNav();
        joystick.wasShortClicked();
        joystick.wasLongClicked();
        display.setRoverRemoveIdx(0);
        display.setPage(BASE_PAGE_ROVER_REMOVE);
        printLog("[UI] Rover Menu -> Confirmar Remocao\n");
      }
      forceDisplay = true;
    }
    break;

  case BASE_PAGE_ROVER_ANCHOR:
    if (navY != 0) {
      display.setRoverAnchorIdx((display.getRoverAnchorIdx() + 5 + navY) % 5);
      forceDisplay = true;
    }
    if (navX == -1 || clickBack) {
      display.setPage(BASE_PAGE_ROVER_MENU);
      forceDisplay = true;
      printLog("[UI] Ancora -> Rover Menu\n");
    } else if (navX == 1 || clickEnter) {
      uint8_t rId = fleet.getSelectedRoverId();
      if (rId == 0 && !fleet.getRovers().empty()) {
        uint8_t idx = display.getRoverListIdx();
        rId = (idx < fleet.getRovers().size()) ? fleet.getRovers()[idx].id
                                               : fleet.getRovers()[0].id;
      }
      uint8_t aIdx = display.getRoverAnchorIdx();
      if (rId != 0) {
        if (aIdx == 0) {
          fleet.queueCommand(rId, fleet.nextCommandId(), ACTION_DROP_ANCHOR);
          display.showFeedback("LANCAR ANCORA ENVIADO!", 1500);
          printLog("[UI] ★ Ancora -> LANCAR (auto-lock) enviado ao Rover #%u\n",
                   rId);
        } else if (aIdx == 1) {
          fleet.queueCommand(rId, fleet.nextCommandId(), ACTION_RELEASE_ANCHOR);
          display.showFeedback("LIBERTAR ENVIADO!", 1500);
          printLog(
              "[UI] ★ Ancora -> LIBERTAR (sem sensor) enviado ao Rover #%u\n",
              rId);
        } else if (aIdx == 2) {
          fleet.queueCommand(rId, fleet.nextCommandId(), ACTION_ENGAGE_RACK);
          display.showFeedback("TRANCAR ENVIADO!", 1500);
          printLog("[UI] ★ Ancora -> TRANCAR enviado ao Rover #%u\n", rId);
        } else if (aIdx == 3) {
          fleet.queueCommand(rId, fleet.nextCommandId(),
                             ACTION_RETRIEVE_ANCHOR);
          display.showFeedback("RECOLHER ENVIADO!", 1500);
          printLog("[UI] ★ Ancora -> RECOLHER enviado ao Rover #%u\n", rId);
        } else {
          fleet.queueCommand(rId, fleet.nextCommandId(), ACTION_STOP_ANCHOR);
          display.showFeedback("PARAR GUINCHO ENVIADO!", 1500);
          printLog("[UI] ★ Ancora -> PARAR GUINCHO enviado ao Rover #%u\n",
                   rId);
        }
      }
      forceDisplay = true;
    }
    break;

  case BASE_PAGE_ROVER_SET_RTL:
    if (bootShort || bootLong) {
      if (display.getRtlConfirmIdx() == 0) {
        uint8_t rId = fleet.getSelectedRoverId();
        if (rId == 0 && !fleet.getRovers().empty()) {
          uint8_t idx = display.getRoverListIdx();
          rId = (idx < fleet.getRovers().size()) ? fleet.getRovers()[idx].id
                                                 : fleet.getRovers()[0].id;
        }
        if (rId != 0) {
          fleet.recordRoverHome(rId, 0, 0);
          fleet.queueCommand(rId, fleet.nextCommandId(), ACTION_SET_HOME);
          display.showFeedback("SET RTL ENVIADO!", 1500);
          printLog("[UI] ★ Rover Menu -> SET RTL confirmado e enviado ao Rover "
                   "#%u\n",
                   rId);
        }
      } else {
        printLog("[UI] SET RTL Rover: Cancelar -> Rover Menu\n");
      }
      joystick.disarmNav();
      display.setPage(BASE_PAGE_ROVER_MENU);
      forceDisplay = true;
    } else if (navY != 0 || navX != 0) {
      display.setRtlConfirmIdx((display.getRtlConfirmIdx() + 1) % 2);
      forceDisplay = true;
    } else if (btnModeEdge) {
      joystick.disarmNav();
      display.setPage(BASE_PAGE_ROVER_MENU);
      forceDisplay = true;
      printLog("[UI] SET RTL Rover cancelado -> Rover Menu\n");
    }
    break;

  case BASE_PAGE_ROVER_REMOVE:
    if (bootShort || bootLong) {
      if (display.getRoverRemoveIdx() == 0) {
        uint8_t rId = fleet.getSelectedRoverId();
        if (rId == 0 && !fleet.getRovers().empty()) {
          uint8_t idx = display.getRoverListIdx();
          rId = (idx < fleet.getRovers().size()) ? fleet.getRovers()[idx].id
                                                 : fleet.getRovers()[0].id;
        }
        if (rId != 0 && fleet.removeRoverById(rId, true)) {
          size_t remTotal = fleet.getRovers().size();
          uint8_t nextIdx = display.getRoverListIdx();
          if (nextIdx >= remTotal && remTotal > 0) {
            nextIdx = (uint8_t)(remTotal - 1);
          }
          display.setRoverListIdx(nextIdx, remTotal);
          if (remTotal > 0) {
            fleet.selectRoverById(fleet.getRovers()[nextIdx].id);
          }
          display.showFeedback("ROVER REMOVIDO!", 2000);
          printLog("[UI] Rover #%u removido da frota -> Lista de Rovers\n",
                   rId);
        }
        joystick.disarmNav();
        display.setPage(BASE_PAGE_ROVER_LIST);
      } else {
        joystick.disarmNav();
        display.setPage(BASE_PAGE_ROVER_MENU);
        printLog("[UI] Remover Rover: Cancelar -> Rover Menu\n");
      }
      forceDisplay = true;
    } else if (navY != 0 || navX != 0) {
      display.setRoverRemoveIdx((display.getRoverRemoveIdx() + 1) % 2);
      forceDisplay = true;
    } else if (btnModeEdge) {
      joystick.disarmNav();
      display.setPage(BASE_PAGE_ROVER_MENU);
      forceDisplay = true;
      printLog("[UI] Remover Rover cancelado -> Rover Menu\n");
    }
    break;

  case BASE_PAGE_ROVER_MODE:
    if (navY != 0) {
      display.setRoverModeIdx((display.getRoverModeIdx() + 6 + navY) % 6);
      forceDisplay = true;
    }
    if (navX == -1 || clickBack) {
      display.setPage(BASE_PAGE_ROVER_MENU);
      forceDisplay = true;
      printLog("[UI] Modo -> Rover Menu\n");
    } else if (navX == 1 || clickEnter) {
      uint8_t rId = fleet.getSelectedRoverId();
      uint8_t mIdx = display.getRoverModeIdx();
      if (mIdx == MOTOR_IDLE) {
        webServer.clearWebControl();
        joyNeutralStopCount = 0;
        currentNavMode = MOTOR_IDLE;
        fleet.queueEmergencyStop(rId, fleet.nextCommandId());
        display.showFeedback("MODO IDLE ENVIADO!", 1500);
        printLog("[UI] Modo #0 (IDLE / STOP) enviado ao Rover #%u\n", rId);
      } else if (mIdx == MOTOR_MANUAL) {
        currentNavMode = MOTOR_MANUAL;
        fleet.queueCommand(rId, fleet.nextCommandId(), ACTION_MANUAL);
        display.showFeedback("MODO MANUAL ENVIADO!", 1500);
        printLog("[UI] Modo #1 (MANUAL) enviado ao Rover #%u\n", rId);
      } else if (mIdx == MOTOR_HOLDING_STATION) {
        currentNavMode = MOTOR_HOLDING_STATION;
        fleet.queueCommand(rId, fleet.nextCommandId(), ACTION_HOLD_STATION);
        display.showFeedback("MODO HOLD ENVIADO!", 1500);
        printLog("[UI] Modo #2 (HOLD) enviado ao Rover #%u\n", rId);
      } else if (mIdx == MOTOR_ANCHORED) {
        currentNavMode = MOTOR_ANCHORED;
        fleet.queueCommand(rId, fleet.nextCommandId(), ACTION_DROP_ANCHOR);
        display.showFeedback("MODO ANCHOR ENVIADO!", 1500);
        printLog("[UI] Modo #3 (ANCHORED) enviado ao Rover #%u\n", rId);
      } else if (mIdx == MOTOR_MOVING_TO_TARGET) {
        FleetRover *r = fleet.getSelectedRover();
        if (r && (r->target_lat != 0.0 || r->target_lng != 0.0)) {
          SafeRoutePlan navPlan;
          bool ok = fleet.queueSafeNavigate(rId, fleet.nextCommandId(),
                                            r->target_lat, r->target_lng, false,
                                            navPlan);
          if (!ok && navPlan.target_blocked) {
            display.showFeedback("ALVO INTERDITO!", 1800);
            printLog("[UI] Modo #4 (GOTO) bloqueado por zona interdita: %s\n",
                     navPlan.blocked_zone_name);
          } else {
            currentNavMode = MOTOR_MOVING_TO_TARGET;
            if (navPlan.detour) {
              display.showFeedback("DESVIO SEGURO!", 1600);
            } else {
              display.showFeedback("MODO GOTO ENVIADO!", 1500);
            }
            printLog("[UI] Modo #4 (GOTO) enviado ao Rover #%u (%.6f, %.6f | "
                     "detour=%d)\n",
                     rId, r->target_lat, r->target_lng, navPlan.detour ? 1 : 0);
          }
        } else {
          display.showFeedback("SEM ALVO GPS!", 1500);
          printLog("[UI] Modo #4 (GOTO) ignorado: Rover #%u sem alvo GPS\n",
                   rId);
        }
      } else {
        joystick.disarmNav();
        joystick.wasShortClicked();
        joystick.wasLongClicked();
        display.setRtlConfirmIdx(0);
        display.setPage(BASE_PAGE_ROVER_RTL_CONFIRM);
        printLog("[UI] Modo -> Confirmar RETURN HOME (RTL) p/ Rover #%u\n",
                 rId);
      }
      forceDisplay = true;
    }
    break;

  case BASE_PAGE_ROVER_RTL_CONFIRM:
    if (bootShort || bootLong) {
      if (display.getRtlConfirmIdx() == 0) {
        uint8_t rId = fleet.getSelectedRoverId();
        webServer.clearWebControl();
        joyNeutralStopCount = 0;
        currentNavMode = MOTOR_RTL;
        SafeRoutePlan rtlPlan;
        fleet.queueSafeRtl(rId, fleet.nextCommandId(), 0, 0, rtlPlan);
        FleetRover *r = fleet.getSelectedRover();
        if (rtlPlan.detour) {
          display.showFeedback("RTL DESVIO SEGURO!", 1800);
        } else {
          display.showFeedback(
              (r && !r->home_set) ? "RTL ENVIADO (SEM HOME!)" : "RETURN HOME ENVIADO!",
              1800);
        }
        printLog(
            "[UI] ★ Modo RETURN HOME (RTL) confirmado e enviado ao Rover #%u "
            "(home_set=%d | detour=%d)\n",
            rId, (r && r->home_set) ? 1 : 0, rtlPlan.detour ? 1 : 0);
      } else {
        printLog("[UI] RETURN HOME (RTL): Cancelar -> Modo\n");
      }
      joystick.disarmNav();
      display.setPage(BASE_PAGE_ROVER_MODE);
      forceDisplay = true;
    } else if (navY != 0 || navX != 0) {
      display.setRtlConfirmIdx((display.getRtlConfirmIdx() + 1) % 2);
      forceDisplay = true;
    } else if (btnModeEdge) {
      joystick.disarmNav();
      display.setPage(BASE_PAGE_ROVER_MODE);
      forceDisplay = true;
      printLog("[UI] RETURN HOME (RTL) cancelado -> Modo\n");
    }
    break;

  case BASE_PAGE_CONFIG_MENU:
    if (navY != 0) {
      display.setConfigMenuIdx((display.getConfigMenuIdx() + 6 + navY) % 6);
      forceDisplay = true;
    }
    if (navX == -1 || clickBack) {
      display.setPage(BASE_PAGE_HOME);
      forceDisplay = true;
      printLog("[UI] Configuracoes -> Home\n");
    } else if (navX == 1 || clickEnter) {
      uint8_t cIdx = display.getConfigMenuIdx();
      if (cIdx == 0) {
        display.setPage(BASE_PAGE_CONFIG_WIFI);
        printLog("[UI] Configuracoes -> WiFi\n");
      } else if (cIdx == 1) {
        joystick.wasBootHeld3s();
        display.setControlExitPromptActive(false);
        display.setBootHoldProgressPct(0);
        display.setPage(BASE_PAGE_CONFIG_JOY);
        printLog("[UI] Configuracoes -> Joystick\n");
      } else if (cIdx == 2) {
        display.setPage(BASE_PAGE_CONFIG_ID);
        printLog("[UI] Configuracoes -> ID\n");
      } else if (cIdx == 3) {
        display.beginStationNameEntry(fleet.getStationName());
        joystick.disarmNavX();
        display.setPage(BASE_PAGE_CONFIG_NAME);
        printLog("[UI] Configuracoes -> Alterar Nome (%s)\n",
                 fleet.getStationName());
      } else if (cIdx == 4) {
        display.setPage(BASE_PAGE_CONFIG_FW);
        printLog("[UI] Configuracoes -> Firmware\n");
      } else {
        display.setPage(BASE_PAGE_CONFIG_PORTAL);
        printLog("[UI] Configuracoes -> Portal\n");
      }
      forceDisplay = true;
    }
    break;

  case BASE_PAGE_CONFIG_WIFI:
    if (navX == -1 || clickBack) {
      display.setPage(BASE_PAGE_CONFIG_MENU);
      forceDisplay = true;
      printLog("[UI] WiFi -> Configuracoes\n");
    } else if (navX == 1 || clickEnter) {
      const auto &nets = wifiConfig.getNetworks();
      size_t totalItems = 1 + nets.size(); // 0 = Scan, 1..N = Redes Guardadas
      display.setWifiListIdx(0, totalItems);
      display.setPage(BASE_PAGE_CONFIG_WIFI_LIST);
      forceDisplay = true;
      printLog("[UI] WiFi -> Lista (Scan + %u redes guardadas)\n",
               (unsigned)nets.size());
    }
    break;

  case BASE_PAGE_CONFIG_WIFI_LIST: {
    const auto &nets = wifiConfig.getNetworks();
    size_t total = 1 + nets.size(); // 0 = Scan, 1..N = Redes Guardadas
    if (navY != 0 && total > 0) {
      uint8_t nextIdx = (display.getWifiListIdx() + total + navY) % total;
      display.setWifiListIdx(nextIdx, total);
      forceDisplay = true;
    }
    if (navX == -1 || clickBack) {
      display.setPage(BASE_PAGE_CONFIG_WIFI);
      forceDisplay = true;
      printLog("[UI] Lista -> WiFi\n");
    } else if (navX == 1 || clickEnter) {
      uint8_t idx = display.getWifiListIdx();
      if (idx == 0) {
        // Item 0: "Scan" -> Varrimento de redes WiFi disponíveis
        printLog("[UI] A iniciar varrimento de redes WiFi (Scan)...\n");
        display.showWifiScanningScreen();
        const auto &scanned = wifiConfig.scanNetworks();
        joystick.disarmNavX();
        display.setWifiScanIdx(0, scanned.size());
        display.setPage(BASE_PAGE_CONFIG_WIFI_SCAN);
        forceDisplay = true;
        printLog("[UI] Scan concluido: %u redes encontradas\n",
                 (unsigned)scanned.size());
      } else if ((idx - 1) < nets.size()) {
        String targetSsid = nets[idx - 1].ssid;
        joystick.disarmNavX();
        display.beginWifiNetOptions(targetSsid.c_str(), false);
        display.setPage(BASE_PAGE_CONFIG_WIFI_NET_OPTS);
        forceDisplay = true;
        printLog("[UI] WiFi Lista -> Opcoes da Rede '%s'\n",
                 targetSsid.c_str());
      }
    }
    break;
  }

  case BASE_PAGE_CONFIG_WIFI_SCAN: {
    const auto &scanned = wifiConfig.getScannedNetworks();
    size_t total = scanned.size();
    if (navY != 0 && total > 0) {
      uint8_t nextIdx = (display.getWifiScanIdx() + total + navY) % total;
      display.setWifiScanIdx(nextIdx, total);
      forceDisplay = true;
    }
    if (navX == -1 || clickBack) {
      display.setPage(BASE_PAGE_CONFIG_WIFI_LIST);
      forceDisplay = true;
      printLog("[UI] Scan -> Lista\n");
    } else if ((navX == 1 || clickEnter) && total > 0) {
      uint8_t idx = display.getWifiScanIdx();
      if (idx < total) {
        const auto &sn = scanned[idx];
        if (wifiConfig.hasSavedNetwork(sn.ssid)) {
          // Rede conhecida -> Abrir Opções da Rede (Ligar, Ordenar, Mudar Pass,
          // Esquecer)
          joystick.disarmNavX();
          display.beginWifiNetOptions(sn.ssid.c_str(), true);
          display.setPage(BASE_PAGE_CONFIG_WIFI_NET_OPTS);
          forceDisplay = true;
          printLog("[UI] WiFi Scan -> Opcoes da Rede Guardada '%s'\n",
                   sn.ssid.c_str());
        } else if (sn.open) {
          // Rede aberta sem password -> Guardar e ligar diretamente
          printLog("[UI] Rede aberta selecionada no Scan: %s -> A ligar...\n",
                   sn.ssid.c_str());
          display.showWifiConnectingScreen(sn.ssid.c_str());
          wifiConfig.addOrUpdateNetwork(sn.ssid, "", true);
          bool ok = wifiConfig.connectTo(sn.ssid, 8000);
          joystick.disarmNavX();
          if (ok) {
            display.showFeedback("WIFI CONECTADO!", 2000);
          } else {
            wifiConfig.startAccessPoint("WindDragons-Base", "12345678");
            display.showFeedback("FALHA! MODO AP ATIVO", 2000);
          }
          display.setPage(BASE_PAGE_CONFIG_WIFI);
          forceDisplay = true;
        } else {
          // Rede desconhecida protegida -> Abrir ecrã QWERTY para inserir
          // password
          printLog(
              "[UI] Rede desconhecida selecionada: %s -> Inserir Password\n",
              sn.ssid.c_str());
          display.beginWifiPasswordEntry(sn.ssid.c_str());
          joystick.disarmNavX();
          display.setPage(BASE_PAGE_CONFIG_WIFI_PASS);
          forceDisplay = true;
        }
      }
    }
    break;
  }

  case BASE_PAGE_CONFIG_WIFI_NET_OPTS: {
    if (navY != 0) {
      display.setWifiNetOptsIdx((display.getWifiNetOptsIdx() + 4 + navY) % 4);
      forceDisplay = true;
    }
    if (navX == -1 || clickBack) {
      joystick.disarmNavX();
      if (display.isWifiNetOptsFromScan()) {
        display.setPage(BASE_PAGE_CONFIG_WIFI_SCAN);
      } else {
        display.setPage(BASE_PAGE_CONFIG_WIFI_LIST);
      }
      forceDisplay = true;
    } else if (navX == 1 || clickEnter) {
      joystick.disarmNavX();
      String targetSsid = display.getWifiTargetSsid();
      uint8_t opt = display.getWifiNetOptsIdx();
      if (opt == 0) {
        // 1. Ligar à rede (preserva a ordem de prioridade configurada)
        printLog("[UI] A ligar a rede WiFi guardada: %s\n", targetSsid.c_str());
        display.showWifiConnectingScreen(targetSsid.c_str());
        bool ok = wifiConfig.connectTo(targetSsid, 8000);
        joystick.disarmNavX();
        if (ok) {
          display.showFeedback("WIFI CONECTADO!", 2000);
          printLog("[UI] WiFi conectado com sucesso a: %s (%s)\n",
                   targetSsid.c_str(), wifiConfig.getIPAddress().c_str());
        } else {
          wifiConfig.startAccessPoint("WindDragons-Base", "12345678");
          display.showFeedback("FALHA! MODO AP ATIVO", 2000);
          printLog("[UI] Falha ao ligar a %s -> Fallback Modo AP\n",
                   targetSsid.c_str());
        }
        display.setPage(BASE_PAGE_CONFIG_WIFI);
        forceDisplay = true;
      } else if (opt == 1) {
        // 2. Ordenar prioridade da rede
        if (display.beginWifiOrder(targetSsid.c_str())) {
          display.setPage(BASE_PAGE_CONFIG_WIFI_ORDER);
          printLog("[UI] WiFi Opcoes -> Ordenar Rede '%s'\n",
                   targetSsid.c_str());
        } else {
          display.showFeedback("SO EXISTE 1 REDE!", 1600);
        }
        forceDisplay = true;
      } else if (opt == 2) {
        // 3. Mudar Password (abre teclado já com a password guardada)
        String curPass = wifiConfig.getPasswordFor(targetSsid);
        display.beginWifiPasswordEntry(targetSsid.c_str(), curPass.c_str());
        display.setPage(BASE_PAGE_CONFIG_WIFI_PASS);
        forceDisplay = true;
        printLog("[UI] WiFi Opcoes -> Editar Password de '%s'\n",
                 targetSsid.c_str());
      } else {
        // 4. Esquecer / Apagar Rede
        wifiConfig.removeNetwork(targetSsid);
        size_t totalItems = 1 + wifiConfig.getNetworks().size();
        display.setWifiListIdx(0, totalItems);
        display.showFeedback("REDE ESQUECIDA!", 1800);
        printLog("[UI] ★ Rede WiFi '%s' removida da NVS e do SD!\n",
                 targetSsid.c_str());
        if (display.isWifiNetOptsFromScan()) {
          display.setPage(BASE_PAGE_CONFIG_WIFI_SCAN);
        } else {
          display.setPage(BASE_PAGE_CONFIG_WIFI_LIST);
        }
        forceDisplay = true;
      }
    }
    break;
  }

  case BASE_PAGE_CONFIG_WIFI_ORDER: {
    if (display.isWifiOrderSavedActive()) {
      if (display.isWifiOrderSavedExpired() || navX == -1 || clickBack ||
          clickEnter) {
        display.clearWifiOrderSavedFeedback();
        joystick.disarmNavX();
        display.setPage(BASE_PAGE_CONFIG_WIFI_NET_OPTS);
        forceDisplay = true;
      }
      break;
    }
    if (navY != 0) {
      if (display.moveWifiOrder(navY)) {
        forceDisplay = true;
      }
    }
    if (navX == -1 || clickBack) {
      joystick.disarmNavX();
      display.showFeedback("ORDENACAO CANCELADA", 1500);
      display.setPage(BASE_PAGE_CONFIG_WIFI_NET_OPTS);
      forceDisplay = true;
      printLog("[UI] WiFi Ordenar cancelado -> Opcoes da Rede\n");
    } else if (navX == 1 || clickEnter) {
      joystick.disarmNavX();
      String targetSsid = display.getWifiTargetSsid();
      uint8_t newIdx = display.getWifiOrderCurIdx();
      wifiConfig.setNetworkOrder(targetSsid, newIdx);
      display.setWifiListIdx((uint8_t)(1 + newIdx),
                             1 + wifiConfig.getNetworks().size());
      setRgbColor(0, 60, 0);
      char fb[32];
      snprintf(fb, sizeof(fb), "ORDEM #%u GUARDADA!", (unsigned)(newIdx + 1));
      display.showFeedback(fb, 2500);
      display.setWifiOrderSavedFeedback(sdCard.isReady(), 1200);
      forceDisplay = true;
      printLog("[UI] ★ Ordem WiFi de '%s' definida para #%u\n",
               targetSsid.c_str(), (unsigned)(newIdx + 1));
    }
    break;
  }

  case BASE_PAGE_CONFIG_ID:
  case BASE_PAGE_CONFIG_FW:
  case BASE_PAGE_CONFIG_PORTAL:
    if (navX == -1 || clickBack || clickEnter) {
      display.setPage(BASE_PAGE_CONFIG_MENU);
      forceDisplay = true;
      printLog("[UI] Voltou para Configuracoes\n");
    }
    break;

  default:
    display.setPage(BASE_PAGE_HOME);
    forceDisplay = true;
    break;
  }
}

void loop() {
  uint32_t now = millis();
  bool forceDisplay = false;

  // 1. Processar entradas locais (Joystick, Clique Curto = Próx. Página,
  // Longo/MODE = Menu)
  handleInputsAndMenu(now, forceDisplay);

  // 3. Processar clientes HTTP Web
  webServer.handleClient();

  // 4. Receber telemetria e respostas do Coprocessador C6 via UART
  handleUartFromC6();

  // Consulta periódica da versão do Coprocessador C6 se ainda desconhecida
  static uint32_t lastVerCheck = 0;
  if (strcmp(queuedWebCommand, "NONE") == 0 &&
      strcmp(display.getC6Version(), "Desconhecido") == 0) {
    if (now - lastVerCheck >= 3000) {
      lastVerCheck = now;
      interSerial.println("CMD:GET_VER");
    }
  }

  // Ping periódico de heartbeat ao C6 a cada 200ms
  bool hasPendingCmd = (strcmp(queuedWebCommand, "NONE") != 0);
  if ((now - lastUartPingTime >= 200) ||
      (hasPendingCmd && (now - lastUartPingTime >= 50))) {
    lastUartPingTime = now;
    uartSeq++;

    if (hasPendingCmd) {
      interSerial.println(queuedWebCommand);
      interSerial.flush();
      printLog("[BASE LAFVIN] >>> COMANDO PENDENTE UART: %s\n",
               queuedWebCommand);
      strncpy(queuedWebCommand, "NONE", sizeof(queuedWebCommand) - 1);
    }

    char pingMsg[48];
    snprintf(pingMsg, sizeof(pingMsg), "PING:%u:%u\n", uartSeq,
             static_cast<unsigned>(fleet.getOperationState()));
    interSerial.print(pingMsg);
  }

  // 5. Transmitir comandos de controlo ao C6 via UART (10Hz)
  if (now - lastControlTxTime >= CONTROL_TX_INTERVAL_MS) {
    lastControlTxTime = now;
    transmitControlOrCommand();
  }

  // 6. Atualizar WiFi & Sincronização Cloud
  network.update();

  if (network.consumeDeliveredCheckInCount() > 0) {
    display.showBleBanner("SITE CONFIRMOU (HTTP 200)",
                          "Relogio -> Rover -> Base -> Site",
                          "Evento entregue no Portal!", UI_GREEN, 3800);
    triggerBaseBleFlash(0, 130, 40, 2000);
    forceDisplay = true;
  }

  FleetManager::BleSignalNotice sigNotice;
  if (fleet.consumeBleSignalNotice(sigNotice)) {
    char l1[44], l2[44];
    const char *lbl = wd_ble_race_state_label(sigNotice.race_state);
    if (sigNotice.race_state == WD_RACE_COUNTDOWN ||
        sigNotice.race_state == WD_RACE_GO) {
      snprintf(l1, sizeof(l1), "SINAL: %s (%us) -> R#%u", lbl,
               sigNotice.race_sec, sigNotice.rover_id);
    } else {
      snprintf(l1, sizeof(l1), "SINAL: %s (#%u) -> R#%u", lbl, sigNotice.cmd_id,
               sigNotice.rover_id);
    }
    snprintf(l2, sizeof(l2), "A transmitir LoRa -> BLE Relogio");
    uint16_t col = UI_MAGENTA;
    uint8_t lr = 120, lg = 0, lb = 100;
    if (sigNotice.race_state == WD_RACE_GO) {
      col = UI_GREEN;
      lr = 0;
      lg = 120;
      lb = 30;
    } else if (sigNotice.race_state == WD_RACE_COUNTDOWN) {
      col = UI_YELLOW;
      lr = 120;
      lg = 80;
      lb = 0;
    } else if (sigNotice.race_state == WD_RACE_AP) {
      col = UI_ORANGE;
      lr = 120;
      lg = 50;
      lb = 0;
    } else if (sigNotice.race_state == WD_RACE_ABORT ||
               sigNotice.race_state == WD_RACE_RECALL) {
      col = UI_RED;
      lr = 130;
      lg = 0;
      lb = 0;
    }
    display.showBleBanner("SITE -> BASE -> ROVER", l1, l2, col, 4500);
    triggerBaseBleFlash(lr, lg, lb, 2500);
    forceDisplay = true;
  }

  // 7. Atualizar estado online/offline dos rovers
  fleet.checkOnlineStatus();

  // 8. Atualizar ecrã LCD ST7789
  display.update(
      fleet, network.isConnected(), network.isSyncSuccess(),
      joystick.getThrottle(), joystick.getRudder(), currentNavMode,
      sdCard.isReady(), wifiConfig.isAPMode(),
      wifiConfig.getIPAddress().c_str(), wifiConfig.getSSID().c_str(),
      wifiConfig.getRSSI(), wifiConfig.getAPStationCount(),
      wifiConfig.getAPPassword().c_str(), forceDisplay,
      network.getLastHttpStatus(), network.getSuccessCount(),
      network.getFailCount(), network.getLastSyncTime(),
      webServer.getMacAddress().c_str(), joystick.getRawX(), joystick.getRawY(),
      joystick.getDeadband(), joystick.isBootPressed(),
      joystick.isModePressed(), joystick.isAnchorUpPressed(),
      joystick.isAnchorDownPressed(), joystick.getJoyClickCount());

  // 9. Atualizar LED NeoPixel conforme o estado operacional da Base e
  // configuração C6 LED
  static uint32_t lastLedSyncHash = 0xFFFFFFFF;
  static uint32_t lastLedPushMs = 0;
  if (baseBleFlashUntilMs > now) {
    static bool lastBaseBleBlink = false;
    bool blinkOn = ((now / 125) % 2) == 0;
    if (blinkOn != lastBaseBleBlink || lastLedSyncHash != 0xEEEEEEEEUL) {
      lastBaseBleBlink = blinkOn;
      lastLedSyncHash = 0xEEEEEEEEUL;
      setRgbColor(blinkOn ? baseBleFlashR : 0, blinkOn ? baseBleFlashG : 0,
                  blinkOn ? baseBleFlashB : 0);
    }
  } else {
    BaseOperationState curOp = fleet.getOperationState();
    uint8_t brt = fleet.getC6LedBrightness();
    String curHex = fleet.getC6ModeColor(static_cast<uint8_t>(curOp));
    uint32_t hexNum = (curHex.length() >= 7)
                          ? (uint32_t)strtoul(curHex.c_str() + 1, nullptr, 16)
                          : 0;
    uint32_t curHash = (static_cast<uint32_t>(curOp) << 28) ^
                       (static_cast<uint32_t>(brt) << 20) ^ hexNum;
    if (curHash != lastLedSyncHash || (now - lastLedPushMs >= 500)) {
      lastLedSyncHash = curHash;
      lastLedPushMs = now;
      uint8_t r = 0, g = 0, b = 0;
      fleet.getScaledModeColorRgb(static_cast<uint8_t>(curOp), r, g, b);
      setRgbColor(r, g, b);
    }
  }

  // 10. Diagnóstico em Tempo Real do Pinout do Joystick via USB Serial
  static uint32_t lastPinDiagMs = 0;
  if (now - lastPinDiagMs >= 500) {
    lastPinDiagMs = now;
    int adc0 = joystick.getRawY();
    int adc3 = joystick.getRawX();
    printLog("[JOY PINOUT] Pad6(IO0)=%4d | Pad3(IO3)=%4d | Thr=%+4d%% "
             "Rud=%+4d%% | BTN[IO9=%d IO18=%d IO19=%d IO20=%d]\n",
             adc0, adc3, joystick.getThrottle(), joystick.getRudder(),
             digitalRead(9), digitalRead(18), digitalRead(19), digitalRead(20));
  }
}
