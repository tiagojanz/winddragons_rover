# Protocolo BLE WindDragons v1 — Boias Rover ESP32-C6 ↔ Relógios

Este documento especifica o protocolo **Bluetooth Low Energy (BLE 5.0)** implementado entre as boias autónomas (**Rover Slave ESP32-C6**) e os relógios (**Garmin Connect IQ** via `Toybox.BluetoothLowEnergy`).

---

## 1. Identificadores Canónicos
- **Manufacturer / Company ID (`AD Type 0xFF`)**: `0x5744` (`"WD"`, *little-endian* `0x44, 0x57`)
- **Versão do Protocolo**: `1`
- **Nome de Dispositivo (Scan Response)**: `WD-R01` .. `WD-R99`
- **Service UUID**: `57440001-5749-4E44-4452-4147-4F4E53303031`
- **Check-In Characteristic UUID** (`WRITE | WRITE_NR`): `57440002-5749-4E44-4452-4147-4F4E53303031`

---

## 2. Beacon Broadcast (Boia → Relógios) — `WdBleBeaconV1` (24 Bytes)

Transmitido sem ligação dentro do PDU de Advertising padrão (`3B Flags + 28B Manufacturer Data = 31B`, intervalo `320–500 ms`, atualização a cada `500 ms`):

| Offset | Tamanho | Campo | Tipo | Descrição |
| :---: | :---: | :--- | :--- | :--- |
| `0` | `1` | `version_flags` | `uint8` | `[7:4]=1` (versão), bit `3`=`gps_valid`, bit `2`=`wind_valid`, bit `1`=`race_timer_active`, bit `0`=`tx_is_base` |
| `1` | `1` | `rover_id` | `uint8` | ID do Rover (`1..254`, `0`=Base) |
| `2` | `1` | `buoy_role` | `uint8` | `BuoyLightRole`: `0=NONE`, `1=PORT_BB`, `2=STARBOARD_EB`, `3=START`, `4=FINISH`, `5=GATE` |
| `3` | `1` | `buoy_seq` | `uint8` | Índice da boia no circuito (`0..255`) |
| `4` | `4` | `lat_deg7` | `int32` | Latitude atual × `10^7` |
| `8` | `4` | `lng_deg7` | `int32` | Longitude atual × `10^7` |
| `12` | `2` | `wind_dir_deg` | `uint16` | Direção do vento (`0..359°`, `0xFFFF`=inválido) |
| `14` | `1` | `wind_kt_x2` | `uint8` | Velocidade do vento em passos de `0.5 kt` (`0xFF`=inválido) |
| `15` | `1` | `race_state` | `uint8` | `0=IDLE`, `1=COUNTDOWN`, `2=GO`, `3=AP`, `4=RECALL`, `5=ABORT`, `6=PING` |
| `16` | `2` | `race_sec` | `uint16` | Segundos restantes/decorridos (`COUNTDOWN`/`GO`), `cmd_id` (`PING`/`AP`/`RECALL`/`ABORT`/`IDLE`) ou `0xFFFF` se inativo |
| `18` | `1` | `battery_pct` | `uint8` | Bateria do Rover (`0..100%`) |
| `19` | `1` | `motor_anchor` | `uint8` | `[7:4]=MotorStatus (0..6)`, `[3:0]=AnchorStatus (0..3)` |
| `20` | `2` | `circuit_id` | `uint16` | ID do circuito ativo (`0`=sem circuito) |
| `22` | `2` | `crc16` | `uint16` | CRC-16/CCITT-FALSE (`init=0xFFFF`, `poly=0x1021`) sobre bytes `0..21` |

---

## 3. Check-In GATT Rápido (Relógio → Boia) — `WdBleCheckInV1` (16 Bytes)

Quando o relógio deteta passagem física junto à boia (`RSSI >= -72 dBm`), liga-se momentaneamente, escreve 16 bytes na característica `57440002-...` e desliga:

| Offset | Tamanho | Campo | Tipo | Descrição |
| :---: | :---: | :--- | :--- | :--- |
| `0` | `1` | `version` | `uint8` | `1` |
| `1` | `4` | `rider_id` | `uint32` | Identificador / hash estável do atleta |
| `5` | `4` | `lat_deg7` | `int32` | Latitude do relógio × `10^7` |
| `9` | `4` | `lng_deg7` | `int32` | Longitude do relógio × `10^7` |
| `13` | `2` | `speed_cm_s` | `uint16` | Velocidade do atleta em `cm/s` (ou `ping_seq` / `ack_cmd_id` nos modos `PING`/`ACK`) |
| `15` | `1` | `flags_wp` | `uint8` | `[7:4]=wp_idx` (ou `ping_seq&0x0F` / `rx_race_state`), `[3:0]=pass_type` (`0=PING, 1=START, 2=MARK, 3=FINISH, 4=ACK`) |

---

## 4. Encaminhamento no Rover & LoRa (`rover/include/lora_protocol.h`)
- **UART (C6 → Master Lafvin)**: `BLE_CHECKIN:<riderId>:<buoyRole>:<speedCms>:<wpIdx>:<passType>` e `BLE_SIGNAL:<state>:<sec>:<cmdId>`
- **UART (Master → C6)**: `CMD:BLE_RACE:<state>:<sec>:<circuitId>:<seq>`
- **LoRa 433 MHz (Base → Rover)**: `PacketActionCommand` com `action = ACTION_BLE_SIGNAL (21)`
- **LoRa 433 MHz (Rover → Base)**: `PacketRiderCheckIn` (`24 bytes`, `MSG_RIDER_CHECKIN = 0x60`) com o `magic = 0xD9`, `reserved[0]=event_seq` e checksum padrão.
- **Gestão Wi-Fi / OTA**: o Coprocessador C6 desliga o BLE (`bleBuoy.stop()`) durante OTA por Wi-Fi e reativa automaticamente em caso de falha ou após reboot.
