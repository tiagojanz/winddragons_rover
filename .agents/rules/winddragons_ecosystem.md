# WindDragons Ecosystem Memory — Cross-Project Architecture

Este repositório (`rover`) faz parte de um ecossistema integrado de 3 projetos em `/Users/tiagotorredovale/Documents/projectos/winddragon/`:

1. **Site & Backend Cloud (`winddragons`)**: `/Users/tiagotorredovale/Documents/projectos/winddragon/winddragons` — Portal Node.js/Express (`:8990`, `https://winddragons.app`) + MySQL, replay 2D/3D, rankings, eventos e comando de regatas/frota (`pm2 restart winddragons`).
2. **Relógios (`watch/winddragons`)**: `/Users/tiagotorredovale/Documents/projectos/winddragon/watch/winddragons` — Garmin Connect IQ (`winddragons-garmin/`, Monkey C v1.4.0), Apple Watch (`winddragons Watch App/`, SwiftUI/watchOS 9+) e SuuntoPlus (`winddragons-suunto/`).
3. **Rovers & Estação Base (`rover`)**: `/Users/tiagotorredovale/Documents/projectos/winddragon/rover` — Boias autónomas (Rovers 1..8) e Estação Base Gateway em Dual ESP32-C6 (PlatformIO/Arduino + LoRa SX1278 433 MHz).

## Pontes de Integração Principais
- **Estação Base ↔ Site ↔ Rovers**: a Estação Base comunica via Wi-Fi HTTPS `POST /api/circuits/station/telemetry` (`x-api-key`, 2–3s) e retransmite comandos/telemetria por LoRa 433 MHz (`0xD9`) aos Rovers 1..8; as posições reais das boias atualizam `spot_circuit_buoys` (`marker_type = 'rover'`).
- **Garmin ↔ Site**: `GET /wind/api/1.0/quiver`, `GET /wind/api/1.0/garmin/version` e ingestão `.FIT` via Garmin Cloud Webhooks (`/api/garmin/*`, Developer Fields `0..7`).
- **Apple Watch ↔ Site**: `POST /api/watch/login`, `GET /wind/api/1.0/quiver` e `POST /wind/api/1.0/activities/upload` (`.gpx`).

## Acesso SSH ao Servidor
- Sempre que for necessário aceder ao servidor de produção WindDragons (`winddragons.app`), usar o alias SSH **`ssh windragons_server`** (configurado sem password em `~/.ssh/config`).
- Nunca guardar IPs, portas ou passwords no repositório; operar apenas sobre o processo/serviço `winddragons` (ex.: `pm2 restart winddragons`), nunca interferir com serviços `nexum`.

> [!NOTE]
> Para a arquitetura completa, diagramas, tabelas MySQL, pinouts, protocolos e contratos de API entre os 3 projetos, lê `/Users/tiagotorredovale/Documents/projectos/winddragon/WINDDRAGONS_ECOSYSTEM_MEMORY.md`.
