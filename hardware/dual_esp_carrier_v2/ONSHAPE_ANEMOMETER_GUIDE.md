# Guia CAD Paramétrico (`cad.onshape.com`) — Anemómetro Magnético Coaxial IP68

Projeto mecânico, magnético e eletrónico completo para imprimir em 3D e montar o anemómetro sem contactos na **WindDragons Buoy / Rover** usando diretamente a sub-placa destacável **`ANEMO_SUB`** da PCB [`Dual_ESP_Carrier_V2`](./Dual_ESP_Carrier_V2.kicad_pcb).

> [!TIP]
> **Modelos 3D já gerados no seu projeto Onshape (`rover - 50 mm`):**
> - **Mastro isolado (`Ø16 mm`)**: separadores **`Anemometer_Generator`** ([`WindDragons_Anemometer.fs`](./WindDragons_Anemometer.fs)), **`Anemometer_3D`** (`01_Base_Mastro_Conves` .. `06_Gaiola_Guarda_Regata`) e **`Anemometer_SubBoard_3D`**.
> - **Integrado na caixa GPS (`GPS housing`) — Arquitetura Vertical em Linha**: separadores **`GPS_Anemometer_Generator`** ([`WindDragons_GPS_Anemometer.fs`](./WindDragons_GPS_Anemometer.fs)) e **`GPS_Anemometer_3D`** (`base_gps`, **`01A_Tampa_GPS_Coluna`** com **rosca original 100% intacta**, furo central reto `Ø3.8 mm` até à câmara GPS e união roscada à esquerda **`ThreadCreator` (`M7.5×1.0 LH`)** à base da cápsula, cápsula cilíndrica compacta **`Ø37.2 mm`** IP68 enroscável sem tampa lateral formada por **`01B_Capsula_Base`** + **`02_Capsula_Tampa_Torre`** com união por **`ThreadCreator` (`M33.8×1.0 mm`)** e O-ring radial **`Ø31 × 1.5 mm`** + `ANEMO_SUB` `F.Cu` para cima, rotor modular **sem suportes** em baixo (`03A..03D`) sobre **`2× 6800` (`10×19×5 mm`)**, **catavento equilibrado livre 360° no topo** (`04_Catavento_Equilibrado_Base` plano em `Z = z0 + 4.20 mm` sem suportes) sobre **`1× 6001` (`12×28×8 mm`)**, e gaiola de proteção opcional).
>
> **Refinamentos verificados em CAD (0 colisões nos 360° de rotação):**
> - **Orientação A da `ANEMO_SUB` (`F.Cu` virada para `-Z`)**: `AS5600` fica a `2.90 mm` do íman diametral `Ø6 × 2.5 mm` (`~53–58 mT`, centro exato da gama nominal `30–90 mT`) e `DRV5033` fica a `4.05 mm` dos `2×` ímanes axiais `Ø4 × 2.0 mm` (`~32–35 mT`, `>3.5×` acima do limiar `9 mT`).
> - **Escotilha estanque lateral `+Y`**: vedação com **O-ring standard `Ø22 × 2.0 mm`** + `4×` parafusos/porcas **`M3 × 12 mm` Inox A4**, com língua interna na tampa que encosta e fixa a `ANEMO_SUB` exatamente no eixo `(0, 0)`.
> - **Braço inferior em C**: suporta o catavento coaxialmente em `2×` rolamentos `685` mantendo `≥ 2.5–6.8 mm` de folga em toda a volta e equilíbrio estático afinado com `1× M5 × 12 mm` Inox A4 no nariz (`CoM_X ≈ 0.0 mm`).

---

## 1. Porquê esta Arquitetura vs. `SS4H-WG` (Células de Carga)?

O projeto `SS4H-WG` mede a flexão de um mastro através de **8 extensómetros (`strain gauges`) + `2× HX711`**. Em terra fixa funciona bem, mas **numa boia autónoma em regata falha por duas razões físicas diretas**:
1. **Aceleração de balanço e impacto das ondas**: a `10°` de oscilação (*roll/pitch*), um conjunto no topo do mastro com `40 g` gera `~7 gf` de força lateral gravítica e mais de `25–40 gf` de força inercial nas cristas — uma ordem de grandeza acima da força do vento fraco (`~0.6 gf` a `4 kt`), afogando o sinal útil.
2. **Sem pinos livres na `Dual_ESP_Carrier_V2` para `2× HX711`**: o coprocessador `ESP32-C6` já tem todos os GPIOs atribuídos; o **barramento I2C existente (`SDA=GPIO1`, `SCL=GPIO11`)** em **`J_WIND`** suporta o anemómetro **100% passivo (sem firmware nem MCU no topo do mastro)** usando apenas 4 fios finos.

### Arquitetura Coaxial Passiva adotada (`ANEMO_SUB`)
- **Sub-placa destacável `ANEMO_SUB` (`25.20 × 9.20 × 1.60 mm`)**: já incluída no painel `100 × 100 mm` de [`Dual_ESP_Carrier_V2.kicad_pcb`](./Dual_ESP_Carrier_V2.kicad_pcb) (**\$0 extra de PCB** e montada na mesma linha Top-SMT da JLCPCB).
- **Face Inferior (`B.Cu`) 100% plana (sem pinos THT salientes)**: encosta diretamente contra a parede interna da câmara estanque.
- **Zero furos passantes de eixos para dentro da eletrónica (`IP68` real)**: tanto a leitura de direção como a leitura de velocidade atravessam **`1.10 mm` de parede plástica sólida e cega** por acoplamento magnético.
- **Cancelamento de interferência magnética cruzada**: os `2×` ímanes axiais do rotor de velocidade são montados simetricamente a `180°` em `R = 8.00 mm` **com o mesmo polo voltado para a PCB**, equilibrando as forças centrífugas e anulando o gradiente horizontal ($\partial B_z / \partial x = 0$) no centro `(0, 0)` onde lê o `AS5600`.

---

## 2. Lista de Material Completa (BOM Mecânica + Eletrónica)

### A. Eletrónica no Topo do Mastro (Sub-placa `ANEMO_SUB` incluída na V2)
| Ref. PCB | Componente | LCSC Part # | Função & Posição Coaxial |
| :--- | :--- | :---: | :--- |
| **`U_WDIR`** | `AS5600-ASOM` (SOIC-8, I2C `0x36`) | `C79815` | Ângulo de direção `0°–359.9°` (12-bit) exatamente no **centro `(0.00, 0.00)`** |
| **`U_WSPD`** | `DRV5033AJQDBZR` (SOT-23, `20 kHz` contínuo) | `C2655041` | Sensor Hall omnipolar `20 kHz` exatamente em **`R = 8.00 mm`** (`X = +8.00, Y = 0.00`) |
| **`U_WCNT`** | `PCF8583T/5,518` (SOIC-8, I2C `0x50`) | `C163722` | Contador de eventos hardware BCD (até `999,999` pulsos) em `X = -9.00 mm` |
| **`C_W1`, `C_W2`** | `2×` Condensador `100nF` 0805 | `C49678` | Desacoplamento local `+3.3V` |
| **`R_WPU`** | `1×` Resistência `10k` 0805 | `C17414` | Pull-up open-drain da saída Hall do `DRV5033` |
| **`J_WIND_SUB`** | 4× Pads SMD (`GND, 3V3, SDA, SCL`) | — | Soldadura direta dos 4 fios do cabo de mastro em `X = -13.80 mm` |

### B. Ligações à PCB Principal
- **Conector na PCB principal**: **`J_WIND`** (`JST S4B-XH-A` 4 pinos a 90° na borda esquerda, mesmo barramento I2C de `J_IMU`: `1: GND`, `2: 3V3`, `3: SDA (GPIO1)`, `4: SCL (GPIO11)`).
- **Cabo do mastro**: `~450–600 mm` de cabo flexível de silicone `4× 26 AWG` ou `28 AWG` (passa por dentro do tubo do mastro) + ficha fêmea `JST-XH 4P` na base.

### C. Mecânica, Ímanes, Rolamentos e Vedação
| Qtd | Componente | Especificação Exata | Nota Crítica |
| :---: | :--- | :--- | :--- |
| **1×** | **Íman Diametral** (Direção) | Disco **Magnetizado Diametralmente** **`Ø6.0 × 2.5 mm` N42** | **OBRIGATÓRIO ser diametral** (polo N numa metade do círculo, S na outra). Ímanes axiais normais **não funcionam** no `AS5600`. |
| **2×** | **Ímanes Axiais** (Velocidade) | Disco **`Ø4.0 × 2.0 mm` N42/N52** axial | Montar a `180°` em `R = 8.00 mm` com **ambos o mesmo polo** virado para a PCB (`N-para-baixo` nos dois). |
| **4×** | **Rolamentos Full-Ceramic Secos** | **`685` (`5×11×5 mm`)** ou **`608` (`8×22×7 mm`)** em **`ZrO2` (Zircónia) sem massa nem vedantes de borracha** | Nunca usar rolamentos de aço inox comum nem massa lubrificante em água salgada: aço trava por corrosão/binário e `ZrO2` seco arranca abaixo de `0.3 m/s`. |
| **1×** | Tubo do Mastro | Tubo carbono ou fibra de vidro **`Ø16.0 mm` OD × `Ø14.0 mm` ID** (`350–450 mm`) | Leve, rígido e imune à corrosão marinha; isola `>350 mm` do convés para reduzir efeito solo e turbulência dos atuadores. |
| **1×** | O-Ring de Vedação | Borracha Nitrílica (NBR) ou Silicone **`Ø32.0 × 2.0 mm`** (ou `Ø28 × 2.0 mm`) | Sela a tampa traseira da câmara central da PCB. |
| **2× / 1×** | Veios & Parafusos | **`2×` Veio/Parafuso `M5 × 20 mm` (para `685`)** ou `M8` + `4× M3×8 mm` + porcas em **Inox A4 (316)** | Aço Inox **A4 (316)** é quase não-magnético; evita atração espúria nos sensores Hall. Nunca usar parafusos de ferro zincado! |
| — | Filamento de Impressão 3D | **ASA Branco** (ideal UV/sol) ou **PETG Branco** | Branco reduz aquecimento solar no interior da câmara fechada. |

---

## 3. Fluxo Passo-a-Passo no `cad.onshape.com`

Todo o conjunto deve ser desenhado num único **Part Studio Multi-Corpo (Coaxial no eixo `Z`)** no Onshape.

### Passo 1 — Importar o Modelo 3D Exato da PCB
1. Crie um Documento no Onshape e importe [`Anemometer_SubBoard_3D.step`](./Anemometer_SubBoard_3D.step) com a opção **"Import into single document / Flatten"** (ou peça composta colocada na origem).
2. Este ficheiro `.step` já foi exportado com `--user-origin 80.00x4.60mm`:
   - A origem global `(X = 0, Y = 0)` do seu Part Studio coincide **exatamente com o centro do sensor de direção `AS5600` (`U_WDIR`)**.
   - O sensor Hall de velocidade `DRV5033` (`U_WSPD`) está **exatamente em `(X = +8.00 mm, Y = 0.00 mm)`**.
   - Os limites da PCB vão de **`X = -15.20 mm` até `X = +10.00 mm`** (`25.20 mm` total) e de **`Y = -4.60 mm` até `Y = +4.60 mm`** (`9.20 mm` total), com espessura de FR4 = `1.60 mm` (`Z = 0..1.60 mm`) e altura máxima de componentes SMD `~1.80 mm` acima da face Top.
   - *(Opcional)* Coloque a PCB de cabeça para cima (`Top` em `+Z`, `Bottom` plano em `Z = 0`) ou simetricamente: **o importante é manter uma parede sólida de `1.10 mm` sem furos entre o chip `AS5600` / `DRV5033` e os respetivos ímanes**, garantindo uma folga mecânica (*air gap* plástico + ar) entre **`1.8 mm` e `2.5 mm`** entre a face superior do chip e a face do íman!

> [!IMPORTANT]
> **Alinhamento Z Coaxial dos Sensores vs. Ímanes:**
> Como o **`AS5600` tem as células Hall na face superior (Top `F.Cu`)** em `Z_pcb_top ≈ +1.60 + 1.50 = +3.10 mm` e o **`DRV5033` está na mesma face Top**, se o íman de direção do catavento ficar **abaixo** da face `B.Cu` (fundo liso) ou **acima** da face `F.Cu`:
> - **Montagem recomendada (Mínimo Air-Gap Dual)**:
>   - **Superior (Rotor 3 Conchas -> `DRV5033`)**: face `F.Cu` virada para **cima** (lado do rotor), com parede plástica cega de **`1.10 mm`** logo acima dos chips (`0.60 mm` de ar acima do encapsulamento do `DRV5033` -> distância total silício-íman `≈ 2.1 mm`).
>   - **Inferior (Catavento -> `AS5600`)**: através da espessura FR4 de `1.60 mm` + parede inferior cega de `1.00 mm` + `0.50 mm` folga rotativa -> distância total do plano ativo do `AS5600` ao íman `≈ 3.3 mm`, **100% dentro do alcance nominal de `0.5–4.0 mm` de um disco `Ø6 × 2.5 mm N42` diametral**! (Verifique no diagnóstico `WIND_DIAG` que o estado retorna `Iman=OK`, `MD=1, ML=0, MH=0`).

### Passo 2 — Tabela de Variáveis (`Variable Table` `#`)
No painel de variáveis do Onshape (topo da *Feature List*), crie estas variáveis antes de desenhar o primeiro sketch:

| Nome da Variável | Valor | Descrição |
| :--- | :--- | :--- |
| `#pcb_len` | `25.20 mm` | Comprimento nominal da `ANEMO_SUB` |
| `#pcb_wid` | `9.20 mm` | Largura nominal da `ANEMO_SUB` |
| `#pcb_clear` | `0.25 mm` | Folga de encaixe por lado para impressão FDM (`25.70 × 9.70 mm` cavidade) |
| `#pcb_slot_xmin` | `-15.45 mm` | Limite `-X` da cavidade da PCB relativamente à origem coaxial |
| `#pcb_slot_xmax` | `+10.25 mm` | Limite `+X` da cavidade da PCB relativamente à origem coaxial |
| `#mag_wall` | `1.10 mm` | Espessura da parede plástica **cega e estanque** entre PCB e ímanes |
| `#hall_r` | `8.00 mm` | Raio da órbita dos `2×` ímanes de velocidade (coincide com `U_WSPD`) |
| `#mag_spd_d` | `4.20 mm` | Diâmetro dos 2 bolsos para ímanes axiais `Ø4 × 2 mm` (folga `+0.2 mm`) |
| `#mag_dir_d` | `6.20 mm` | Diâmetro do bolso central para íman diametral `Ø6 × 2.5 mm` |
| `#brg_od` | `11.15 mm` | Alojamento *press-fit* para rolamento cerâmico `685` (`11.0 mm` nominal + `0.15 mm`) |
| `#brg_id` | `5.00 mm` | Furo interno do rolamento `685` (veio `M5` Inox A4) |
| `#brg_h` | `5.00 mm` | Altura do rolamento `685` |
| `#mast_od` | `16.20 mm` | Encaixe do tubo de carbono `Ø16 mm` OD |
| `#pod_od` | `38.0 mm` | Diâmetro exterior do corpo estanque central |
| `#cup_d` | `36.0 mm` | Diâmetro de cada concha hemisférica |
| `#cup_arm_r` | `45.0 mm` | Braço do centro do rotor ao centro de cada concha (`Swept Ø ≈ 126 mm`) |

---

## 4. Geometria das 6 Peças Imprimíveis

### Peça 1 — `Base_Mastro_Conves` (Base de Convés com Chaveta `0°` Proa)
- **Função**: fixa o tubo `Ø16 mm` ao convés do Rover sempre com a **mesma referência de `0°` (Proa)**.
- **Dimensões**:
  - Flange circular `Ø52 × 4.0 mm` com `4× Ø3.4 mm` furos em círculo de furação `Ø42 mm`.
  - Colarinho vertical de aperto (`h = 24 mm`, parede `3.5 mm`, rasgo lateral de compressão + parafuso `M3` transversal).
  - **Ranhura chaveta longitudinal** (`2.2 × 1.2 mm`) na parede interna do tubo ou pino `M3` passante transversal de referência à Proa para que o mastro não rode após calibrar o `0°`.
  - Passa-cabos central `Ø8 mm` para baixo com encaixe para silicone neutro marinho (`Sikaflex` / RTV) à volta do cabo de 4 fios antes da ficha `JST-XH 4P`.

### Peça 2 — `Corpo_Estanque_Central` (`IP68` Blind-Wall Sensor Pod)
Esta é a peça principal à volta da origem coaxial `(0, 0, Z)`:
1. **Corpo cilíndrico principal (`Revolve` à volta do eixo `Z`)**:
   - Diâmetro exterior `#pod_od = 38.0 mm`, altura total `≈ 30 mm`.
   - **Caixa interna da PCB (aberta para o lado `-X` ou fundo lateral para inserir a placa horizontalmente)**: rasgo interno com `X = #pcb_slot_xmin .. #pcb_slot_xmax` (`-15.45 .. +10.25 mm`), `Y = -4.85 .. +4.85 mm` (`9.70 mm` largura), `Z` desde a parede cega inferior (`1.00 mm`) até `5.5 mm` de altura (dá folga ampla sobre o `AS5600`/`PCF8583` e saída dos 4 fios para `-X`).
   - **Região Inferior do Mastro (`-X` ou pescoço lateral)**: como o rotor fica **em cima** (`+Z`) e o catavento fica **em baixo** (`-Z`) coaxialmente no mesmo eixo, o encaixe para o tubo do mastro `Ø16 mm` sai **horizontalmente da traseira/lado (`-X`, na continuação de `X = -19..-45 mm`) através de um pescoço em `L` suave até descer para o mastro `Ø16 mm`**.
     > *Vantagem enorme*: assim o catavento gira livremente `360°` por baixo do módulo numa haste curta livre (desde que o pescoço em `L` recue `R ≈ 55–65 mm` ou tenha raio maior que o raio varrido pelo catavento!).
     > **Alternativa ainda mais compacta (Mastro Inline Clássico)**: colocar o **Catavento imediatamente acima do mastro** (anel oco com `2×` rolamentos `6804` `20×32×7 mm` à volta do próprio tubo `Ø16 mm`), o **Corpo Central Selado no meio** acima do catavento, e o **Rotor de 3 Conchas no topo** — mas o rotor + catavento cobertos por `1.1 mm` cegos com veios `685` funcionam mais leves! Escolha consoante prefere tubo reto sem pescoço (`Anel Ø20 mm`) ou pescoço em `L` (`685` miniatura). Vamos detalhar no Onshape o método **Inline Direto no Eixo `Z` com 2× `685` (Topo) + Pescoço `L` recuado a `65 mm`** porque usa rolamentos miniatura muito baratos e tem inércia mínima de catavento!
2. **Alojamentos externos dos rolamentos `ZrO2 685` (Totalmente FORA da câmara estanque!)**:
   - **Sede Superior (`+Z`)**: bolso cilíndrico coaxial em `(0, 0)` aberto para cima (`Ø11.15 mm` × `5.2 mm` de fundo) com **pino central fixo impresso ou parafuso `M5` com cabeça sextavada selado por cima** e **fundo sólido cego de `#mag_wall = 1.10 mm` antes de chegar à PCB**. *(Ou mais limpo: um pino/veio estacionário no centro com anel escalonado de `#mag_wall` ao redor em `R = 5.5..10.5 mm`, onde o bolso da base tem a parede sólida `1.10 mm` mesmo por cima de `R = 8.00 mm`!)*.
   - **Sede Inferior (`-Z`)**: espelho perfeito centrado em `(0, 0)`, parede cega contínua de `1.00 mm` abaixo da face `B.Cu` da PCB e bolso externo inferior `Ø11.15 mm` para o rolamento inferior do catavento.

### Peça 3 — `Tampa_Estanque_ORing` (Porta Traseira da Câmara da PCB)
- Fecha o lado `-X` do `Corpo_Estanque_Central` por onde entra a sub-placa `ANEMO_SUB` e o cabo I2C em direção ao pescoço do mastro.
- Rasgo retangular/oval com **secção para O-ring `Ø32 × 2.0 mm`** (compressão de `25%`, isto é, profundidade do canal = `1.50 mm`, largura = `2.60 mm`) apertada por `4×` parafusos **`M3 × 10 mm` Inox A4**.

### Peça 4 — `Rotor_3_Conchas_Topo` (Rotor de Velocidade)
1. **Cubo central coaxial em `(0, 0)`**:
   - Colar para encaixar sobre os `2×` rolamentos cerâmicos `685` (espaçados de `4 mm` com anilha plástica impressa `1.5 mm` entre anéis interiores para zero atrito axial).
   - **2× Bolsos Inferiores para Ímanes Axiais `Ø4 × 2 mm`**: exatamente em **`(X = +8.00, Y = 0)`** e **`(X = -8.00, Y = 0)`** (diâmetro `4.20 mm`, profundidade `2.15 mm`).
     > Colar com gota de cianoacrilato ou epóxi **ambos com o mesmo polo voltado para baixo**.
   - **Saia labirinto anti-salpicos**: anel exterior (`ID = #pod_od + 1.6 mm`, desce `4.0 mm` à volta do topo do corpo sem tocar) que impede salpicos diretos de entrarem nos rolamentos cerâmicos e permite drenagem por gravidade.
2. **3 Conchas Hemisféricas (`Circular Pattern 3×` a `120°`)**:
   - Braços aerodinâmicos elípticos `Ø4.5 mm` até ao centro das conchas em `#cup_arm_r = 45.0 mm`.
   - Conchas hemisféricas `#cup_d = 36.0 mm`, espessura de parede `1.6 mm`, lábio arredondado `0.8 mm` na boca para reduzir ruído/arrasto turbulento (todas orientadas a empurrar no **sentido horário** vistas de cima).

### Peça 5 — `Catavento_Equilibrado_Base` (Direção `0–360°`)
1. **Cubo coaxial inferior em `(0, 0)`**:
   - **Bolso superior central para o íman diametral `Ø6 × 2.5 mm`**: centrado em `(0, 0)`, diâmetro `6.20 mm`, profundidade `2.65 mm`.
   - Marque uma pequena ranhura de referência no plástico alinhada com a cauda/proa para alinhar aproximadamente o eixo N-S do íman diametral com a direção do catavento antes de aplicar a calibração `WIND_ZERO` no firmware.
2. **Barbatana traseira & Contrapeso frontal (Balanceamento Estático Anti-Ondas!)**:
   - **Cauda traseira (`-X` quando `0°` Proa, atenção à convenção náutica)**: o catavento aponta **PARA ONDE o vento vem** (ponta/nariz estreito virado **para o vento**, barbatana larga atrás!). Quando o vento sopra da proa (`0°`), a ponta estreita aponta para `+X` (Proa) e a barbatana traseira abre para `-X` (`35 mm` de altura × `48 mm` comprimento × `2.0 mm` perfil NACA fino).
   - **Nariz contrapeso dianteiro (`+X`)**: corpo cónico mais curto (`~24 mm`) com furo frontal para roscar **`1×` ou `2×` porcas/parafuso `M5` Inox A4** para ajuste fino do peso.
   - **Validação obrigatória no Onshape antes de imprimir**:
     1. Selecione apenas a peça `Catavento_Equilibrado_Base` (e o(s) íman/parafusos de contrapeso no Assembly/Part Studio) e abra **`Mass Properties` (ícone da balança em baixo à direita)**.
     2. Ajuste o comprimento do nariz contrapeso (ou o diâmetro do cilindro frontal) até o Centro de Massa (**`Center of Mass`**) ler **`X = 0.00 ± 0.3 mm`**, **`Y = 0.00 mm`** exatamente sobre o eixo `Z` de rotação!
     3. Se `CoM X = 0`, mesmo que o Rover aderne **`25°`** numa onda, o torque gravítico sobre o catavento é **zero** — ele só roda com o vento!

### Peça 6 — `Gaiola_Guarda_Regata` (Opcional Recomendado para Boias)
- Em manobras de recolha ou passagem de cabos de amarração/reboque na regata, um cabo pode enganchar nas conchas do rotor.
- Desenhe **3 hastes cilíndricas finas `Ø3.5 mm` espaçadas a `120°`** em `R = 72 mm` (`> #cup_arm_r + #cup_d/2 + 8 mm`), unindo um anel inferior preso ao pescoço do corpo a um anel fino superior (`Ø144 mm` exterior, secção `3.5 × 3.5 mm`, acima do topo das conchas `Z_top + 10 mm`).
- **Atenção**: posicione as 3 hastes a `±60°` / `180°` relativamente ao eixo `0°` para minimizar sombra aerodinâmica direta na proa e dê secção tipo gota/circular mínima (`3.5 mm`) — perda aerodinâmica `< 3%` mas salva as conchas em tombos ou cabos!

---

## 5. Definições de Impressão 3D & Montagem Estanque

- **Material**: **ASA Branco** (recomendado para sol contínuo no mar) ou **PETG Branco**.
- **Altura de camada**: `0.16 mm` (melhora encaixe dos rolamentos `685` e canais de O-ring).
- **Perímetros & Enchimento**: **`4 perímetros`** e **`100% infill` na zona central (`Corpo_Estanque_Central`)**; nas conchas/barbatana usar `3 perímetros` e `15% gyroid` para manter a inércia rotacional baixíssima.
- **Montagem final à prova de água (`IP68`)**:
  1. Destaque a sub-placa **`ANEMO_SUB`** da `Dual_ESP_Carrier_V2` e lixe ligeiramente as pequenas rebarbas dos *mouse-bites* nos `4.0 mm` das abas (`Y = 9.2 mm`) para ficar exatamente `25.20 × 9.20 mm`.
  2. Solde o cabo silicone `4 fios` aos pads SMD `J_WIND_SUB` (`GND, 3V3, SDA, SCL`), passe o cabo pelo tubo `Ø16 mm`, faça **nó/alívio de tração** interno ou aplique silicone RTV na saída traseira, e aplique uma demão ligeira de **verniz tropicalizante (*conformal coating*)** na face Top da sub-placa.
  3. Encaixe `ANEMO_SUB` com a face `B.Cu` lisa encostada no fundo da câmara, feche a `Tampa_Estanque_ORing` com o O-ring levemente lubrificado com **massa de silicone** (nunca vaselina nem óleo mineral sobre NBR/silicone se incompatível; usar silicone dielétrico).
  4. Monte os rolamentos cerâmicos `ZrO2` secos (lave-os primeiro com álcool isopropílico para garantir que não trazem resíduos de fabrico), encaixe rotor e catavento e teste a rotação livre (um sopro suave deve rodar o rotor e alinhar o catavento instantaneamente).
  5. Ligue a ficha **`J_WIND`** da placa principal. No Boot o firmware C6 deteta automaticamente `AS5600 (0x36)` e `PCF8583 (0x50)`.

---

## 6. Calibração de Zero & Validação no Firmware

1. Ligue o Rover e ligue-se à Web UI do Rover (`http://192.168.4.1` ou IP STA) ou ligue a consola USB Serial.
2. Aponte fisicamente a ponta do catavento diretamente para a **Proa do Rover (`0°`)** e envie:
   - Via API REST: `POST /api/wind/calibrate` com JSON `{"zero":true}`
   - Ou via Consola Web / Serial C6: `CMD:WIND_ZERO` (ou `WIND_ZERO` na USB do C6).
3. O firmware grava o ângulo zero exato (`wnd_off`) na NVS da C6 e sincroniza com a NVS + `/config.json` do MicroSD no Master Lafvin.
4. Para verificar o alinhamento magnético em tempo real (confirmar que o íman diametral é detetado com `Iman=OK` e sem saturação `FRACO`/`FORTE`):
   - Envie `POST /api/wind/calibrate` com `{"diag":true}` ou digite **`WIND`** na consola Serial do C6 / `/api/console/send`.
5. Para afinação em túnel de vento ou comparação com anemómetro de referência portáteis (`0.10..5.00`):
   - Envie `POST /api/wind/calibrate` com `{"factor":1.05}` (ou comando `CMD:WIND_CFG:<offset>:<factor>`).
