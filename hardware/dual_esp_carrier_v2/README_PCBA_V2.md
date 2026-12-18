# WindDragons Dual ESP32-C6 Carrier PCB V2.2

Placa de suporte de **100.0 × 100.0 mm** (2 camadas, KiCad 10) com **`ESP32-C6-WROOM-1-N8` (`U_C6`)**, módulo LoRa **`Ai-Thinker Ra-02` (`U_LORA`, SX1278 433 MHz)** e joystick **`JOY1` (`RKJXV122400R`)** integrados para fabrico e montagem **Top-Side na JLCPCB PCBA** (compatível com o firmware via `-DCARRIER_PCB_V2` em [`include/config_common.h`](../../include/config_common.h)).

---

## 1. Novidades da V2 (V2.2) em relação à V1

1. **Carregamento 2S LiPo via USB-C + Painel Solar (5V–6V) + Buck 5.0V dedicado à eletrónica**
   - Entrada dual com díodos Schottky anti-retorno de alta corrente **`SS34` (3A/40V, SMA, LCSC `C8678`)** em `D_USB` e `D_SOL`, pistas largas e `R_ISET = 120k` (`C17436`, ~0.75 A na 2S / ~1.5 A na entrada USB).
   - Carregador boost **IP2326** (`U_CHG`) para bateria **LiPo 2S (7.4V / 8.4V)** com balanceamento ativo integrado ligado diretamente à ficha **JST-XH 3 pinos (`J_LIPO_2S`)** com resistência de balanceamento `R_BAL = 10R`, e LED de carga `D_CHG` em modo *active-low sink* correto no pino 6 (`LED`) do IP2326.
   - Proteção na descarga com fusível rearmável **1.5A / 16V PTC (`F1`, LCSC `C883133`)**, proteção contra inversão de polaridade com **PMOS AO3401A (`Q_PROT`)**, ficha polarizada em ângulo reto **`J_SW_EXT` (`JST S2B-XH-A`)** na borda direita para interruptor estanque externo no casco (o antigo `SW_PWR` SMD foi removido na V2.2) com divisor `R_SW_PU = 100k / R_SW_PD = 100k` (`4.20V` máx. no pino `EN` `< 6.0V` máx.), conversor buck síncrono **MT2492 (`U_BUCK`, `5.00V 2A`)** exclusivo para os ESP32 / LoRa / GPS / sensores, e díodo anti-retorno **`D_WS_5V` (`B5819W`, `C8598`)** entre `/+5V` e `J1:9` (`/+5V_WS`) para evitar conflito quando a Waveshare está ligada por USB-C.
   - Os servos e ESC continuam completamente isolados do buck da eletrónica, alimentados pelo BEC externo em **`J_PWR_SRV` (`BEC IN`)**.
2. **Sub-placa destacável compacta para encaixe diagonal sem parafusos (`54.0 × 7.2 mm`) + `J_WINCH_HUB` JST-XH 6P (`S6B-XH-A-1`)**
   - Sub-placa compacta **`54.0 × 7.2 mm`** (`X = 36.0..90.0 mm`, `Y = 92.8..100.0 mm`) destacável da placa principal (aresta inferior completa de `100.0 mm`) por ranhura de `1.20 mm` (`Y = 91.6..92.8 mm`) e 2 abas (`X = 48..52` e `78..82`) com 10 micro-furos (`STAMP1..10`) em `Y = 92.20 mm`.
   - Os furos de montagem inferiores da placa principal (**`H3 = (4.5, 87.5)`** e **`H4 = (95.5, 87.5)`**) foram puxados para cima dentro da placa principal (`Y <= 91.6 mm`), eliminando as abas nos cantos e deixando a aresta inferior contínua e limpa.
   - **Montagem 45° sem parafusos no guincho compacto (`01_Chassi_Guincho_V2`)**: a sub-placa desliza a **45°** numa calha cativa em C imprimível a **0% de suportes**, sem furo M3 nem parafusos, ficando 100% dentro da face lateral do chassi (`u_max = 160.4 mm <= 168.5 mm`) com **`U_HALL` (`DRV5033FAQDBZR`, `(72.0, 96.4)`)** alinhado ao centro do íman `Ø 11.0 × 2.5 mm` do tambor (`r = 24.0 mm, θ = -45°`).
   - Integra headers para os dois servos da assembly do guincho (**`SRV_WIN`** e **`SRV_RCK`**), condensador de desacoplamento `C_SRV` (22uF) e conector **`J_WINCH_SUB`** (1×6 pins, 2.54 mm) ligado ao **`J_WINCH_HUB` (`JST S6B-XH-A-1`, P2.50 mm a 90° voltado para sul em `X=14.5..27.0, Y=81.8`)** na placa principal por **um único cabo de 6 fios**.
   - **Correção crítica de pinagem na V2**: o footprint `U_HALL` foi corrigido para o pinout oficial Texas Instruments SOT-23 (`DBZ`) do `DRV5033FAQDBZR` (`Pin 1 = 3V3`, `Pin 2 = OUT`, `Pin 3 = GND`).
3. **Headers de Expansão para Pinos Livres (`J_EXP_WS` + `J_EXP_C6`)**
   - **`J_EXP_WS`** (PinHeader 1×6 vertical `2.54 mm` junto ao socket `J1` da Waveshare): expõe `1: GND | 2: +3V3 | 3: IO4 | 4: IO5 | 5: IO12 | 6: IO13`.
   - **`J_EXP_C6`** (PinHeader 1×5 vertical `2.54 mm` na bolsa livre inferior esquerda do `U_C6`, `X=16.00..26.16, Y=73.80`): expõe `1: GND | 2: +3V3_C6 | 3: IO8 (C6_IO8) | 4: IO2/ADC (BATT_VOLT) | 5: TXD0/IO16 (C6_TX0)`. *(Nota: o pino 22 do `ESP32-C6-WROOM-1` é `NC` físico e não foi ligado).*
3. **Ficha JST-XH dedicada ao IMU `GY-BNO055` (`J_IMU`), Ergonomia do Joystick & Botões 100% Independentes**
   - O antigo header 2×3 `J_EXP` foi substituído por uma **ficha JST-XH 4 pinos em ângulo reto lateral (`J_IMU`, `S4B-XH-A`, passo 2.50 mm, borda esquerda)** dedicada ao módulo IMU 9-DOF **GY-BNO055** (`1: GND | 2: 3V3 | 3: SDA (IO1) | 4: SCL (IO11)`), usando a mesma família JST-XH em ângulo reto lateral das portas Solar e LiPo 2S para ligação polarizada impossível de inverter.
   - O joystick PS5 (**`JOY1`**) foi deslocado **`5.50 mm` para dentro** (`X = 72.7525 mm`), aumentando a folga até à zona de carregador USB-C / LiPo 2S / switch de potência e melhorando a ergonomia frontal.
   - **Separação física do clique do Joystick (`JOY_SW` no `IO23`) e correção dos pinos do switch tátil**: os pinos do clique central do `JOY1` passaram de `IO9_BOOT` para o pino dedicado **`IO23` (`J2` Pino 5, `/JOY_SW`)**, desligando o sinal não usado `PPS` de `J6` Pino 1. Além disso, verificou-se no switch tátil `6.5 × 4.5 mm` do `RKJXV122400R` que as pistas horizontais são interligadas internamente (`Pads 7–9` e `Pads 8–10`); por isso, a V2 usa ligação diagonal segura (**`Pad 7 = GND`**, **`Pad 10 = /JOY_SW`**, **`Pads 8/9` isolados**) evitando o curto permanente de V1 (`7/8=GND` vs `9/10=sig`). Isto evita entrar acidentalmente em *Download Boot Mode* e deixa **5 entradas digitais independentes** no Master Waveshare ESP32-C6-LCD-1.47 (`JOY_SW=IO23`, `SW1=IO18`, `SW2=IO19`, `SW3=IO20`, `SW4=IO9`).
4. **Serigrafia dupla face (`F.SilkS` + `B.SilkS`) à prova de erros**
   - Todas as etiquetas dos módulos, headers, interruptores e pinouts estão impressas nas **duas faces** da PCB.
   - Todos os pinos **GND** têm uma **barra branca sólida** junto ao pad nas duas faces (incluindo `U_HALL` Pin 3 `GND`, `J_BAL_MOT`, `J_IMU`, `J_SOLAR`, `J_LIPO_2S`, `SRV_WIN`, `SRV_RCK`, `J_WINCH_HUB/SUB`, `RC SERVOS`, `BEC IN`, `LIM`, `WTR`, `SX1278` e `LC29H`).
   - **`RC SERVOS (5V BEC)` na borda esquerda em bloco `3×5` a 90° tipo recetor RC** (`ESC`, `RUD`, `WIN`, `RCK`, `STRB`): 3 filas sobrepostas na horizontal para encaixar fichas de servo diretamente pela lateral (**em baixo `-`: `GND`** na coluna exterior com barra branca, **meio `+`: `+5V BEC`**, **em cima `S`: `SIG`** na coluna interior), completamente isolado dos sensores **`WTR` / `LIM`** e da entrada **`BEC IN`**, que foram movidos para a **borda superior em fichas JST-XH brancas a 90° (`S2B-XH-A`)**.
5. **Monitorização LiPo do Motor 3S–6S por célula via `2× ADS1115` com Auto-Deteção (`J_BAL_MOT` lateral a 90°, dispensa Power Module)**
   - O antigo header `J_BATT` do Power Module foi removido; em seu lugar foi integrado o conector **`J_BAL_MOT`** (`PinHeader 1×7` a **90° lateral**, `2.54 mm`, aberto sem abas) na **borda esquerda junto aos botões `SW1..SW4`** para encaixar lateralmente através do chassis (`Pin 1: GND` em baixo com barra branca sólida e pad quadrado; `1S..6S` a subir), ligado a **dois ADCs I2C de 16 bits (`ADS1115IDGSR`, LCSC `C37593`)**.
   - Auto-deteta automaticamente baterias **2S, 3S, 4S, 5S ou 6S** (cada canal não ligado é puxado a `0.000V` pelos divisores), calcula tensão total e tensão individual por célula (`C1..C6`), e protege a massa de balanceamento localmente junto ao pino 1 com fusível rearmável **`F_BAL` (`0.5A / 30V PTC`, `BSMD1206-050-30V`, LCSC `C883126`)**.
6. **ESP32-C6 Onboard (`ESP32-C6-WROOM-1-N8`, `U_C6`) + `JOY1` (`RKJXV122400R`) montados de fábrica pela JLCPCB**
   - Os antigos headers `J_DK_L` / `J_DK_R` (DevKitC-1 externo) foram substituídos pelo módulo **`ESP32-C6-WROOM-1-N8` (`U_C6`, LCSC `C5366877`)** montado diretamente na face `Top` (`F.Cu`) com zona *keepout* limpa na antena PCB inferior.
   - Alimentação dedicada de `+3.3V` via regulador low-dropout **`LDL1117S33R` (`U_LDO`, SOT-223, LCSC `C435835`, 1.2A, 350mV dropout, estável com MLCC)** com entrada dual-OR Schottky (**`D_LDO_USB`** a partir de `/VBUS_USB` + **`D_LDO_5V`** a partir de `/+5V` do buck), `22uF` (`C_LDO_IN`, `C_LDO_OUT`, `C_C6_VDD`), `1uF` (`C_C6_EN`), pull-ups `10k` (`R_C6_EN`, `R_IO8_PU`) e botões **`SW_C6_BOOT` / `SW_C6_RST`** (`SKRKAEE020`, LCSC `C115357`). Permite gravar e depurar o `U_C6` apenas com cabo USB-C ligado, mesmo sem bateria 2S.
   - **USB-C único para carregamento e flashing**: os pinos `DM/DP` do `IP2326` ficaram flutuantes e `/USB_DP` + `/USB_DN` da `J_USBC` ligam diretamente à porta nativa *USB Serial/JTAG* do `U_C6` (`GPIO13` / `U_C6:14` e `GPIO12` / `U_C6:13`).
   - **Adaptação de firmware (`#ifdef CARRIER_PCB_V2` em `include/config_common.h`) e alvos PlatformIO (`platformio.ini`: `rover_lafvin_v2`, `rover_c6_v2`, `base_lafvin_v2`, `base_c6_v2`)**:
     - `PIN_INTER_ESP_C6_TX = 3` (`U_C6:26`, `GPIO3` em vez de `GPIO13` que passa a USB D+; `PIN_INTER_ESP_C6_RX` mantém `22`; `PIN_C6_ADC_CURR = -1` para evitar conflito com `GPIO3`).
     - `PIN_C6_WATER_SENS = 10` (`U_C6:11`, entrada **digital** alinhada com a V2 sem conflito com `SERVO_RUDDER` no `GPIO15`; no `ESP32-C6`, o `ADC1` existe apenas em `GPIO0..6`).
     - `PIN_JOYSTICK_SW = 23` (`GPIO23` dedicado ao clique central do joystick).
   - O joystick **`JOY1` (`RKJXV122400R`, LCSC `C918854`)** foi incluído diretamente na BOM e no CPL (face `Top`) para montagem de fábrica pela JLCPCB.
7. **Sub-placa Destacável do Anemómetro Magnético Coaxial (`ANEMO_SUB`, `25.20 × 9.20 mm`) + Ficha `J_WIND` (`S4B-XH-A`) + Modelo 3D `.step` para Onshape**
   - Integrada no painel superior direito (`X = 64.80..90.00 mm`, `Y = 0.00..9.20 mm`) dentro dos mesmos `100.0 × 100.0 mm` (**\$0 extra de PCB**), com ranhuras fresadas de `1.20 mm` e `2×` abas de `4.0 mm` com micro-furos (`STAMP16..STAMP25`).
   - Eletrónica **100% Top-SMT** (face inferior `B.Cu` totalmente lisa sem pinos THT, permitindo colagem ou assento a plano dentro de câmara estanque `IP68` sem furos passantes de veios):
     - **`U_WDIR`** (`AS5600-ASOM`, LCSC `C79815`, I2C `0x36`) exatamente no centro coaxial `(80.00, 4.60)` para medir direção `0°–359.9°` (12-bit).
     - **`U_WSPD`** (`DRV5033AJQDBZR`, LCSC `C2655041`, Hall contínuo `20 kHz` open-drain + pull-up `R_WPU = 10k` `C17414`) exatamente no raio de órbita **`R = 8.00 mm`** (`88.00, 4.60`).
     - **`U_WCNT`** (`PCF8583T/5,518`, LCSC `C163722`, I2C `0x50`) em modo Contador de Eventos BCD por hardware (`0..999,999` pulsos sem necessidade de MCU no topo do mastro).
     - **`J_WIND_SUB`** (4× pads SMD `GND, 3V3, SDA, SCL` em `66.20, 4.60`) ligada por 4 fios dentro do mastro à ficha dedicada **`J_WIND`** (`JST S4B-XH-A` 90° lateral na borda esquerda, partilhando o barramento I2C `IO1 = SDA / IO11 = SCL` de `J_IMU` sem cabos em Y).
   - Exporta automaticamente [`Anemometer_SubBoard_3D.step`](./Anemometer_SubBoard_3D.step) com origem exata centrada em `U_WDIR` (`80.00, 4.60`) para importação direta no `cad.onshape.com` segundo o guia completo [`ONSHAPE_ANEMOMETER_GUIDE.md`](./ONSHAPE_ANEMOMETER_GUIDE.md).

---

## 2. Arquitetura de Energia (2S LiPo + USB-C + Solar)

```text
  [USB-C 5V (J_USBC)] ──┬──► [D_USB SS34 3A] ──┐
         (DM/DP -> U_C6) │                      ├──► /VIN_CHG ──► [IP2326 Boost Charger (U_CHG)]
                         │ [SOLAR (J_SOLAR)] ──►┴─► [D_SOL SS34 3A]    │             │
                         │                              (BAT 8.4V) ◄───┘             └──► R_BAL (10R) ──► J_LIPO_2S:2 (4.2V)
                         │                                   │
                         │                         [J_LIPO_2S (S3B-XH-A)]
                         │                          1:GND | 2:4.2V | 3:8.4V
                         │                                   │
                         │                         [F1 1.5A] ──► [Q_PROT AO3401A] ──► J_SW_EXT (S2B-XH-A)
                         │                                                                │
                         │                                                                ▼
                         │                                                       [MT2492 5.0V Buck] ──► /+5V ──┬──► D_WS_5V ─► J1:9 (Waveshare)
                         │                                                                                 │
                         └──► [D_LDO_USB B5819W] ──┐                                                       │
                                                   ├──► /LDO_VIN ──► [LDL1117S33R (U_LDO)] ◄─ [D_LDO_5V] ──┘
                                                   └──────────────────► /+3V3_C6 (U_C6, ADS1115, IMU, LoRa, Hall)
```

### Notas de utilização e jumpers
- **Porta `J_LIPO_2S` (`S3B-XH-A`, 90° lateral borda direita)**: ligue diretamente a ficha de balanceamento **3 pinos (2S)** da LiPo (`Pin 1: GND`, `Pin 2: 4.2V célula intermédia`, `Pin 3: 8.4V +BAT`). A carga e a alimentação da placa fazem-se por esta única ficha.
- **Solar (`J_SOLAR` `S2B-XH-A`, 90° lateral borda direita, 5V–6V)**: suporta painel solar nominal de 5V–6V (`Vin_OV / UV` configurado via `R_UV = 120k`; `D_SOL` SS34 protege contra descarga noturna; `R_NTC = 51k` para temperatura fixa segura).
- **LEDs indicadores (face Top)**:
  - **`CHG`** (`D_CHG` vermelho): estado de carregamento do `IP2326` (ligação *active-low* correta no pino 6).
  - **`5V OK`** (`D_5V` verde): confirma saída regulada de `+5.0V` após o interruptor de potência.
- **Interruptor ON/OFF no casco (`J_SW_EXT` — `JST S2B-XH-A` 90° na borda direita)**: o antigo `SW_PWR` SMD foi removido na V2.2 em favor da ficha polarizada `J_SW_EXT` ligada ao interruptor estanque no casco (fecha `/VBAT_PROT` a `/BUCK_EN_SW` para ligar o buck `MT2492`). Para ligar em bancada sem o casco, encaixar um jumper XHP-2 com os dois fios unidos na ficha `J_SW_EXT`.
- **`D_WS_5V` (Anti-retorno `B5819W` para Waveshare `J1:9`)**: impede que a linha `+5V` do cabo USB-C da Waveshare retorne para o barramento `/+5V` da carrier ou conflita com o buck `MT2492`.
- **`JP_2S_ADC` (Monitorização opcional da bateria 2S da eletrónica)**: jumper de solda aberto de fábrica abaixo do módulo `U_C6` (`2S ADC`). Como o antigo `J_BATT` foi substituído pelo monitor `2× ADS1115` na porta `J_BAL_MOT`, fechar `JP_2S_ADC` com uma gota de solda liga diretamente o divisor `R_2S_TOP (100k) / R_2S_BOT (33k)` (pós-interruptor, consumo zero em OFF) ao pino `/BATT_VOLT` do ESP32-C6 (máx. ~2.08V para 8.4V) sem conflitos.
- **`J_IMU` (`S4B-XH-A`, 90° lateral borda esquerda — GY-BNO055 9-DOF)**: ligue diretamente o módulo GY-BNO055 com cabo JST-XH 4 pinos (`1: GND | 2: 3V3 | 3: SDA (GPIO 1) | 4: SCL (GPIO 11)`).
- **`J_PWR_ESP` (`5V AUX`)**: saída auxiliar de `+5V` regulado e `GND` com fusível/proteção para uso eventual de bancada (borda inferior direita entre `R_2S_BOT` e o pigtail LoRa, bem afastada de `H4`).

---

## 3. Cabo Único de 6 Pinos para a Assembly do Guincho (`J_WINCH_HUB` ↔ `J_WINCH_SUB`)

Como o sensor Hall precisa de `3.3V` + sinal e os dois servos precisam de `5V` + sinais + `GND` comum, a ligação à sub-placa destacável faz-se num único cabo de **6 pinos** através da ficha polarizada **`J_WINCH_HUB` (`JST S6B-XH-A-1`, passo 2.50 mm a 90° na zona inferior esquerda voltada para sul, em `X=14.50..27.00, Y=81.80`)**, perfeitamente alinhada acima de `J_WINCH_SUB`:

| Pino | Etiqueta PCB | Ligação / Função | Destino na Sub-Placa |
| :---: | :---: | :--- | :--- |
| **1** | `GND` | Massa comum (barra branca) | `SRV_WIN:1`, `SRV_RCK:1`, `U_HALL:3` |
| **2** | `3V3` | `+3.3V` dos ESP32 (`/+3V3_C6`) | `U_HALL:1` (`DRV5033 VCC`), `C_HALL` (100nF) |
| **3** | `HAL` | Sinal Anchor Hall (`/ANCHOR_HALL`) | `U_HALL:2` (`DRV5033 OUT`) |
| **4** | `5V` | `+5V_SERVO` (entre `HAL` e `WIN`, vindo do `BEC IN`) | `SRV_WIN:2`, `SRV_RCK:2`, `C_SRV` (22uF) |
| **5** | `WIN` | Sinal PWM Winch (`/SERVO_WINCH`) | `SRV_WIN:3` (`WIN`) |
| **6** | `RCK` | Sinal PWM Rack (`/SERVO_RACK`) | `SRV_RCK:3` (`RCK`) |

*(Nota: o cabo `CBL_WINCH6P` passa a usar uma ficha fêmea **JST XHP-6** na ponta da placa principal `J_WINCH_HUB` e ficha DuPont 1×6 2.54 mm na ponta `J_WINCH_SUB` da sub-placa. Na sub-placa destacada pode soldar pin headers retos ou a 90° em `J_WINCH_SUB`, `SRV_WIN` e `SRV_RCK` consoante o ângulo de saída dos cabos na estrutura do guincho).*

---

## 4. Monitorização Motor LiPo 3S–6S com Auto-Deteção (`2× ADS1115` via `J_BAL_MOT`)

Para dispensar o Power Module externo e monitorizar **célula a célula** baterias entre **3S e 6S** (ou 2S), a V2 integra dois ADCs **`ADS1115IDGSR`** (`16-bit`, partilhando o barramento I2C `IO1 = SDA` / `IO11 = SCL` do `GY-BNO055` e `ANEMO_SUB` com pull-ups dedicados `R_I2C_SDA = 4.7k` e `R_I2C_SCL = 4.7k` (`C17673`) para sinal limpo no mastro e placa principal mesmo sem IMU ligado):

- **Ficha universal `J_BAL_MOT` lateral na borda esquerda** (`PinHeader 1×7` em **ângulo reto 90°**, `2.54 mm`, aberta sem abas): posicionada verticalmente ao lado dos botões (`SW1..SW4`) para saída direta pelo chassis; aceita fichas JST-XH **3S (4 pinos), 4S (5 pinos), 5S (6 pinos) e 6S (7 pinos)** sem cortar plástico. **Alinhar sempre o fio preto (`GND`) com o pino inferior `Pin 1 (GND)`** (pad quadrado + barra branca sólida em baixo: de baixo para cima `1: GND | 2: 1S | 3: 2S | 4: 3S | 5: 4S | 6: 5S | 7: 6S`).
- **Proteção `F_BAL`**: colocada logo junto ao `Pin 1 (GND)` (`0.5A / 30V PTC`, `BSMD1206-050-30V`, LCSC `C883126`, queda `< 0.7 mV` com `< 0.8 mA` de consumo nos divisores) para suportar Packs até **6S (`25.2V`)** com margem e impedir correntes destrutivas caso a massa principal do ESC falhe.

### Mapeamento I2C, Divisores (1% / 0805) e Filtros Anti-Aliasing (`100nF`)

| Tap | Chip & Endereço I2C | Canal ADC | `R_top` | `R_bot` | Filtro | Rácio Firmware `(R_top + R_bot) / R_bot` | `V_ADC @ 4.20V/cél` |
| :---: | :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| **1S** | `U_ADS1` (`0x48`, `ADDR→GND`) | `AIN3` | `51k` (`R_C1T`) | `100k` (`R_C1B`) | `100nF` (`C_F1`) | **`1.5100`** | `2.781 V` (`4.2 V`) |
| **2S** | `U_ADS1` (`0x48`, `ADDR→GND`) | `AIN2` | `100k` (`R_C2T`) | `51k` (`R_C2B`) | `100nF` (`C_F2`) | **`2.9608`** | `2.837 V` (`8.4 V`) |
| **3S** | `U_ADS1` (`0x48`, `ADDR→GND`) | `AIN1` | `120k` (`R_C3T`) | `33k` (`R_C3B`) | `100nF` (`C_F3`) | **`4.6364`** | `2.718 V` (`12.6 V`) |
| **4S** | `U_ADS1` (`0x48`, `ADDR→GND`) | `AIN0` | `100k` (`R_C4T`) | `15k` (`R_C4B`) | `100nF` (`C_F4`) | **`7.6667`** | `2.191 V` (`16.8 V`) |
| **5S** | `U_ADS2` (`0x49`, `ADDR→3V3`) | `AIN1` | `110k` (`R_C5T`) | `15k` (`R_C5B`) | `100nF` (`C_F5`) | **`8.3333`** | `2.520 V` (`21.0 V`) |
| **6S** | `U_ADS2` (`0x49`, `ADDR→3V3`) | `AIN0` | `100k` (`R_C6T`) | `10k` (`R_C6B`) | `100nF` (`C_F6`) | **`11.0000`** | `2.291 V` (`25.2 V`) |

*(Nota: em `U_ADS2`, os canais não usados `AIN2` e `AIN3` estão ligados a `GND`. Todos os divisores garantem `V_ADC < 3.0 V` mesmo em células LiHV `4.35 V`, dentro do intervalo seguro de `GAIN_ONE` = `±4.096 V` a `0.125 mV/LSB`).*

### Como funciona a Auto-Deteção (2S–6S) no Firmware
1. Como todos os taps têm uma resistência inferior para massa (`R_C1B..R_C6B`), qualquer pino livre da ficha `J_BAL_MOT` lê limpo **`0.000 V`** sem ruído flutuante.
2. Ao inicializar (ou periodicamente), o firmware multiplica cada leitura `V_adc[k]` pelo rácio da tabela acima para obter `V_tap[k]` e percorre **`k = 6 → 1`**: o primeiro tap com `V_tap[k] > 2.0 V` define automaticamente o número exato de células `N` (`3S..6S`, ou `2S`).
3. A tensão total do pack é **`V_tap[N]`**, e cada célula individual calcula-se por **`V_cell[1] = V_tap[1]`** e **`V_cell[k] = V_tap[k] - V_tap[k-1]`** para `k = 2..N`.

---

## 5. Verificação & Ficheiros Gerados

- **ERC Esquemático (`kicad-cli sch erc --severity-all`)**:
  - **`0 errors`** (todas as **122 instâncias, 416 pinos e 96 nets** mapeados com paridade total em [`Dual_ESP_Carrier_V2.kicad_sch`](./Dual_ESP_Carrier_V2.kicad_sch)).
- **DRC PCB + Paridade com Esquemático (`kicad-cli pcb drc --schematic-parity --refill-zones`)**:
  - **`0 errors`**
  - **`0 unconnected pads`**
  - **`0 Footprint errors`** (paridade 100% entre PCB e esquemático, incluindo os pinos `<NC>` com `no_connect` — entre eles `~RESET` e `DIO1..DIO5` do `U_LORA`, `OUT` do `U_WDIR`, `OSCO`/`~INT` do `U_WCNT`, `IO14` pino 22 do `U_C6` — e furos `H1..H4`, `STAMP1..STAMP20`; `0 silk_edge_clearance` com o logótipo `B.SilkS` relocalizado)
  - Sem trilhos soltos (`0 track_dangling`), sem vias soltas (`0 via_dangling`), sem sobreposição de courtyards (`0 courtyards_overlap`) e sem pontes de máscara de solda (`0 solder_mask_bridge`).
- **Auditoria DFM (`hardware/audit_dfm.py --assembly smd-reflow`)**:
  - **`0 DANGER`**, `4 WARNING` (apenas ranhuras `J_USBC:SH` `0.65mm` aceites na JLCPCB), `10 INFO` (`hole_to_hole` e `trace_geometry` = **PASS**).
- **Esquemático & Biblioteca Local (`A1`, 9 blocos funcionais)**:
  - [`Dual_ESP_Carrier_V2.kicad_sch`](./Dual_ESP_Carrier_V2.kicad_sch) ([`Dual_ESP_Carrier_V2.kicad_sym`](./Dual_ESP_Carrier_V2.kicad_sym) + [`sym-lib-table`](./sym-lib-table))
  - [`Dual_ESP_Carrier_V2_schematic.pdf`](./Dual_ESP_Carrier_V2_schematic.pdf) | [`Dual_ESP_Carrier_V2_schematic.svg`](./Dual_ESP_Carrier_V2_schematic.svg) | [`Dual_ESP_Carrier_V2_schematic.png`](./Dual_ESP_Carrier_V2_schematic.png)
  - Script gerador: [`generate_v2_schematic.py`](./generate_v2_schematic.py)
- **Renders 3D & CAD Onshape**:
  - [Dual_ESP_Carrier_V2_3d_iso.png](./Dual_ESP_Carrier_V2_3d_iso.png)
  - [Dual_ESP_Carrier_V2_3d_top.png](./Dual_ESP_Carrier_V2_3d_top.png)
  - [Dual_ESP_Carrier_V2_3d_bottom.png](./Dual_ESP_Carrier_V2_3d_bottom.png)
  - [Anemometer_SubBoard_3D.step](./Anemometer_SubBoard_3D.step) (`25.20 × 9.20 mm` centrado em `AS5600` `(0,0)`, para importar no `cad.onshape.com`)
  - [ONSHAPE_ANEMOMETER_GUIDE.md](./ONSHAPE_ANEMOMETER_GUIDE.md) (Guia CAD paramétrico completo + BOM mecânica/magnética)
- **PCB KiCad 10**:
  - [Dual_ESP_Carrier_V2.kicad_pcb](./Dual_ESP_Carrier_V2.kicad_pcb)
  - Script gerador: [build_v2_pcb.py](./build_v2_pcb.py)

---

## 6. Checklist de Encomenda JLCPCB (PCB + PCBA Top-Side Only)

Todos os ficheiros prontos para upload encontram-se em [`jlcpcb_pcba/`](./jlcpcb_pcba/):

- **Pacote Único JLCONE / JLCDFM**: [`Dual_ESP_Carrier_V2.2_JLCPCB_One.zip`](./jlcpcb_pcba/Dual_ESP_Carrier_V2.2_JLCPCB_One.zip) — contém na raiz os **9 Gerbers de fabrico + 2 ficheiros de furação Excellon (`PTH.drl`, `NPTH.drl`) + `BOM.csv` + `CPL.csv`**.
- **Ficheiros individuais (Checkout Web em 2 passos)**: [`Dual_ESP_Carrier_V2.2_Gerber.zip`](./jlcpcb_pcba/Dual_ESP_Carrier_V2.2_Gerber.zip) (Gerbers/Drill limpos), [`Dual_ESP_Carrier_V2.2_BOM.csv`](./jlcpcb_pcba/Dual_ESP_Carrier_V2.2_BOM.csv), [`Dual_ESP_Carrier_V2.2_CPL.csv`](./jlcpcb_pcba/Dual_ESP_Carrier_V2.2_CPL.csv) e RFQ completo em [`Dual_ESP_Carrier_V2.2_RFQ_BOM.xlsx`](./jlcpcb_pcba/Dual_ESP_Carrier_V2.2_RFQ_BOM.xlsx).

1. **Upload Gerber (ou Pacote Único)**: carregar [`Dual_ESP_Carrier_V2.2_JLCPCB_One.zip`](./jlcpcb_pcba/Dual_ESP_Carrier_V2.2_JLCPCB_One.zip) na app **JLCONE** / **JLCDFM**, ou carregar [`Dual_ESP_Carrier_V2.2_Gerber.zip`](./jlcpcb_pcba/Dual_ESP_Carrier_V2.2_Gerber.zip) na etapa inicial da encomenda web JLCPCB (2 camadas, `100.0 × 100.0 mm`, `1.6 mm` FR4, cor à escolha — verde ou preto mate ficam excelentes com a serigrafia branca dupla face).
2. **Ativar "PCB Assembly"**:
   - **Assembly Side**: **Top Side** *(todos os **92 componentes** estão exclusivamente na layer `Top` / `F.Cu`: 90 SMD incluindo **`U_LORA` Ra-02** e **`ANEMO_SUB`** + soldadura THT de `J_USBC` e `JOY1`)*.
   - **PCBA Type**: **Economic / Standard PCBA** conforme indicado na cotação JLCPCB para os módulos `ESP32-C6-WROOM-1-N8` e `Ra-02` e soldadura THT mista de `JOY1` e das patilhas de `J_USBC`.
   - **Já incluídos de fábrica na montagem JLCPCB (`BOM.csv` + `CPL.csv`)**:
     - **`U_C6`** (`ESP32-C6-WROOM-1-N8`, **LCSC `C5366877`**): MCU escravo onboard montado na face Top (com zona *keepout* livre sob a antena PCB).
     - **`U_LORA`** (`Ai-Thinker Ra-02`, SX1278 433 MHz, **LCSC `C90039`**) + **`C_LORA`** (`100nF`, **LCSC `C49678`**): rádio LoRa onboard com conector coaxial **IPEX / U.FL** integrado na face Top *(usar pigtail IPEX1→RP-SMA fêmea + antena 433 MHz reta fixa RP-SMA macho — distinto do SMA do GPS para evitar troca na montagem; **nunca alimentar ou transmitir sem antena 433 MHz ligada ao U.FL**)*.
     - **`U_LDO`** (`LDL1117S33R`, SOT-223, **LCSC `C435835`**) + **`D_LDO_USB` / `D_LDO_5V` / `D_WS_5V`** (`B5819W`, **LCSC `C8598`**), `22uF` (`C_LDO_IN`, `C_LDO_OUT`, `C_C6_VDD`), `1uF` (`C_C6_EN`, `C28323`), `R_C6_EN` / `R_IO8_PU` (`10k`).
     - **`D_USB` / `D_SOL`** (`SS34` 3A/40V SMA, **LCSC `C8678`**) + **`R_ISET`** (`120k`, **LCSC `C17436`**).
     - **`JOY1`** (`RKJXV122400R`, Alps THT na face Top, **LCSC `C918854`**): joystick PS5 completo montado de fábrica.
     - **`U_ADS1` / `U_ADS2`** (`ADS1115IDGSR`, MSOP-10, **LCSC `C37593`**): os dois ADCs I2C de 16 bits (`0x48` e `0x49`) + divisores/filtros/`F_BAL` (`0.5A/30V`, **LCSC `C883126`**) + pull-ups I2C **`4.7k`** (`R_I2C_SDA`, `R_I2C_SCL`, **LCSC `C17673`**).
     - **`F1`** (`1.5A/16V`, **LCSC `C883133`**) e **`R_SW_PU`** (`100k`, **LCSC `C17407`**): proteção da 2S e divisor seguro (`4.20V` máx.) no pino `EN` do buck `MT2492`.
     - **`J_USBC`** (`TYPE-C-31-M-12`, **LCSC `C165948`**): conector USB-C com 16 pinos SMD + 4 patilhas mecânicas THT de blindagem.
     - **`SW1..SW4`, `SW_C6_BOOT`, `SW_C6_RST`** (`6× SKRKAEE020`, **LCSC `C115357`**): os 4 botões frontais + 2 botões dedicados de `BOOT`/`RST` do `U_C6`.
     - **`U_HALL`** (`DRV5033FAQDBZR`, **LCSC `C2869057`**) + sub-placa **`ANEMO_SUB`** (`U_WDIR` `AS5600-ASOM` **LCSC `C79815`**, `U_WCNT` `PCF8583T` **LCSC `C163722`**, `U_WSPD` `DRV5033AJQDBZR` **LCSC `C2655041`**, `R_WPU` `10k`, `C_W1`/`C_W2` `100nF`) + todos os restantes passivos, buck e carregador.
3. **Carregar BOM & CPL**:
   - BOM: [`Dual_ESP_Carrier_V2.2_BOM.csv`](./jlcpcb_pcba/Dual_ESP_Carrier_V2.2_BOM.csv) (**38 linhas agrupadas / 92 peças** com códigos **LCSC Part #**).
   - CPL: [`Dual_ESP_Carrier_V2.2_CPL.csv`](./jlcpcb_pcba/Dual_ESP_Carrier_V2.2_CPL.csv) (**92 linhas**, correspondência 1-para-1 exata com a BOM, todas na layer `Top`).
4. **Conferir visualmente no JLCPCB Component Placement Viewer** antes de finalizar:
   - **`U_C6` (`C5366877`, ESP32-C6-WROOM-1-N8)**: confirmar a antena PCB voltada **para baixo (sul)** sobre a zona `ANTENNA KEEPOUT` e Pino 1 (`GND`) no canto superior direito (`180°` no CPL).
   - **`U_LORA` (`C90039`, Ai-Thinker Ra-02)**: confirmar Pino 1 (`GND`) e ficha IPEX/U.FL na zona **inferior (sul)** do módulo (`180°` no CPL), alinhados sobre os 16 pads castelados sem tocar no `C_BIN` à direita.
   - **`JOY1` (`C918854`, RKJXV122400R)**: confirmar orientação (potenciómetros em cima e à direita, botão pulsador em baixo — todas as dimensões, furações `6×ø1.0 / 4×ø1.2 / 4×ø1.5 / 2×ø1.6 NPTH`, polaridade dos potenciómetros e terminais diagonais do switch tátil validados contra a especificação oficial Alps Alpine e modelo `RKJXV122400R.STEP`; verificar `0°` vs `180°` no 3D Viewer da JLCPCB conforme a referência de origem do fornecedor LCSC para que os 3 pinos laterais encaixem nos furos da direita).
   - **`U_LDO` (`C435835`, LDL1117S33R)**: patilha larga `Tab` voltada para cima / norte (`90°` no CPL).
   - **`U_ADS1` / `U_ADS2` (ADS1115, MSOP-10)**: marca do Pino 1 voltada para cima/direita conforme orientação `270°` no CPL.
   - **`U_CHG` (IP2326, QFN-24)**: ponto do Pino 1 voltado para cima/esquerda conforme orientação `90°` no CPL.
   - **`U_BUCK` (MT2492, SOT-23-6)**: Pino 1 no canto direito/baixo conforme `180°`.
   - **`Q_PROT` (AO3401A, SOT-23)** e **`U_HALL` (DRV5033FAQDBZR, SOT-23)**: 3 terminais alinhados corretamente sobre os pads.
   - **`D_SOL` / `D_USB` (`SS34` SMA)**, **`D_LDO_USB` / `D_LDO_5V` / `D_WS_5V` (`B5819W` SOD-123)** e **`D_CHG` / `D_5V` (LEDs)**: confirmar marca de cátodo com os pads nos renders JLCPCB (notar que `D_CHG` está invertido para condução *active-low* até ao pino 6 do `IP2326`).
   - **`J_USBC` (`C165948`)**: confirmar boca do conector saliente **`1.40 mm` para fora da borda direita** (`Mid X = 97.75 mm`, boca em `X = 101.40 mm`, mantendo folga de cobre `>= 0.325 mm` nas patilhas `SH`).

### Componentes Through-Hole (THT) e Módulos a soldar manualmente após receção
- **`J_SOLAR`, `J_SW_EXT`** (`2× JST S2B-XH-A` 2 pinos, 2.50 mm, **90° lateral** na borda direita) — Entrada solar 5V–6V e interruptor estanque externo no casco (`ON/OFF`)
- **`J_PWR_SRV` (`BEC IN`), `J_LIMIT` (`LIM`), `J_WATER` (`WTR`)** (`3× JST S2B-XH-A` 2 pinos, 2.50 mm, **90° lateral** na borda superior) — Entrada BEC 5V para servos, fim-de-curso da âncora e sensor de água (mesmo tipo branco polarizado da entrada solar)
- **`J_LIPO_2S`** (`JST S3B-XH-A` 3 pinos, 2.50 mm, **90° lateral** na borda direita) — Ficha de balanceamento LiPo 2S
- **`J_IMU`** (`JST S4B-XH-A` 4 pinos, 2.50 mm, **90° lateral** na borda esquerda) — Ficha dedicada ao IMU GY-BNO055 (`GND, 3V3, SDA, SCL`)
- **`J_WIND`** (`JST S4B-XH-A` 4 pinos, 2.50 mm, **90° lateral** na borda esquerda) — Ficha dedicada ao Anemómetro Magnético Coaxial (`GND, 3V3, SDA, SCL`, partilha I2C `GPIO1/GPIO11` com `J_IMU` e `ADS1115`)
- **`J_WINCH_HUB`** (`JST S6B-XH-A-1` 6 pinos, 2.50 mm, **90° lateral** na zona inferior esquerda voltada para sul) — Hub polarizado de 6 pinos para o cabo da sub-placa `WINCH+HALL SUB`
- **`J_BAL_MOT`** (`PinHeader 1×7` em ângulo reto **90° lateral**, 2.54 mm) — Balanceamento LiPo Motor 3S–6S na borda esquerda junto aos botões (`GND` em baixo, `1S..6S` a subir)
- **`J1` / `J2`** (1×9, 2.54 mm) — Waveshare ESP32-C6-LCD-1.47 (Master, Front side em 2× sockets fêmea 1×9, `36.37 × 20.32 mm` — 100% compatível pino-a-pino; nota: a Waveshare recomenda brilho contínuo do backlight <= 50%)
- **`J6`** (1×7, 2.54 mm) — GPS Quectel LC29H (Back side)
- **Antena LoRa (cadeia RF completa em 2 troços no Rover)**:
  1. **Pigtail interno na caixa**: coaxial **IPEX1 (U.FL) → RP-SMA fêmea bulkhead (pino central)** ligado à ficha U.FL do `U_LORA` (`Ra-02`) até ao furo `LORA 433` da caixa `C.A.T.A.P.U.L.T.`.
  2. **Cabo extensão Caixa ↔ Casco (Rover)**: coaxial **RG316 ~200 mm RP-SMA macho (90° ou reto, furo central) → RP-SMA fêmea bulkhead com O-ring (pino central)** montado no apoio estanque do casco (`Q1`).
  3. **Antena 433 MHz**: **TE `ANT-433-CW-QW` reta fixa (~173 mm, sem dobradiça) RP-SMA macho (furo central)** no topo do casco *(ou direta na caixa na Base; RP-SMA propositado para não trocar com o SMA do GPS)*.
- **Headers 2.54 mm** — Bloco **`3×5` em ângulo reto 90° (3 filas sobrepostas `- / + / S`)** na borda esquerda para `ESC`, `RUD`, `WIN`, `RCK`, `STRB` (ex.: strip `3×40` a 90° cortado a 5 colunas), **`J_EXP_WS`** (`1×6` vertical expansão Waveshare), **`J_EXP_C6`** (`1×5` vertical expansão C6), `J_PWR_ESP` (`1×2` vertical `5V AUX`) e na sub-placa `J_WINCH_SUB` (`1×6`), `SRV_WIN` (`1×3`), `SRV_RCK` (`1×3`).
