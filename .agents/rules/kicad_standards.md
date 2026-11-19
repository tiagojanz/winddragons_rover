# KiCad Standards & Versioning Rules

- **KiCad Version**: The environment is running **KiCad 10.0.6** located at `/Applications/KiCad/KiCad.app/Contents/MacOS/kicad-cli`.
- **File Format Requirements**:
  - KiCad 10 uses internal layer structure and IDs that differ from KiCad 8/9 (`(0 "F.Cu" signal)`, `(2 "B.Cu" signal)`, `(5 "F.SilkS" user "F.Silkscreen")`).
  - Generating raw text files with legacy layer IDs causes KiCad 10 to display the yellow warning:
    *"Este ficheiro foi criado com uma versão anterior do KiCad. Será convertido para o novo formato quando for guardado."*
- **Mandatory Upgrade Workflow**:
  - Whenever generating, updating, or script-generating KiCad PCB (`.kicad_pcb`) or Schematic (`.kicad_sch`) files, ALWAYS run the native KiCad 10 upgrade tool immediately after:
    ```bash
    /Applications/KiCad/KiCad.app/Contents/MacOS/kicad-cli pcb upgrade --force <path_to_pcb>
    /Applications/KiCad/KiCad.app/Contents/MacOS/kicad-cli sch upgrade --force <path_to_sch>
    ```
  - This guarantees the file is converted cleanly into native KiCad 10 format with complete, modern layer maps and avoids the legacy version warning banner.
- **Projects**:
  - `hardware/universal_pcb/`: Original single ESP32-C6 LCD carrier (100 x 85 mm). Must remain untouched.
  - `hardware/dual_esp_carrier/`: Dual ESP32-C6 carrier (LAFVIN Master + DevKitC Slave, 100 x 100 mm). Native KiCad 10.
  - `hardware/dual_esp_carrier_v2/`: Dual ESP32-C6 Carrier V2 (Onboard ESP32-C6-WROOM-1, JOY1 RKJXV122400R, 2S LiPo IP2326 USB-C/Solar, MT2492 5V Buck, 2x ADS1115 3S–6S cell monitor, breakaway winch/Hall sub-board; 100 x 100 mm, native KiCad 10).

## Mandatory PCB Routing & Layout Guidelines

1. **Sem pistas a 90° (No 90° Trace Bends — Mandatory 45° Miters, Incluindo em Vias):**
   - É má prática usar curvas de pistas a 90° (ou ângulos agudos `< 90°`).
   - Todas as mudanças de direção numa mesma camada devem ser chanfradas a **45°** (`135°` interno), tanto no desenho manual como em scripts geradores (`make_route` deve chanfrar automaticamente vértices ortogonais a 45°).
   - Evitar junções em T a meio de pistas sem pad ou via.
   - **Transições em vias de 2 ramos (`F.Cu` <-> `B.Cu`)**: toda a transição em via entre uma pista horizontal em `F.Cu` e vertical em `B.Cu` deve incluir um segmento chanfrado a 45° de modo a que o ângulo 2D projetado na via seja `>= 135°` (nunca `90°`), e derivações em T de 3 ramos sobre barramentos retos nunca devem formar ângulos agudos (`< 90°`).

2. **Sem circuitos de sinal fechados em loop (No Closed Signal Loops):**
   - Nunca fechar anéis/loops em pistas de sinal (nem criar caminhos paralelos redundantes entre `F.Cu` e `B.Cu` ou segmentos duplicados sobrepostos).
   - Cada net de sinal deve seguir uma topologia estritamente acíclica (árvore / *daisy-chain*, `arestas = nós - 1`) para evitar antenas de loop EMI e acoplamento indutivo.

3. **Pistas Top (`F.Cu`) Horizontais:**
   - Na camada superior (`F.Cu`), encaminhar os barramentos e pistas principais na direção **horizontal (eixo X)** com inflexões a 45°, reservando apenas pequenos *fanouts* locais curtos para saída de pads SMD até à via.

4. **Pistas Bottom (`B.Cu`) Verticais:**
   - Na camada inferior (`B.Cu`), encaminhar os barramentos e pistas principais na direção **vertical (eixo Y)** com inflexões a 45°.
   - Mudanças de eixo longo (X ↔ Y) devem ser feitas através de vias entre `F.Cu` (horizontal) e `B.Cu` (vertical) para evitar bloqueio de canais e cortes extensos nos planos de massa (`GND`).

## Mandatory JLCPCB / JLCONE DFM Guidelines

Para que qualquer PCB saia logo aprovada na análise DFM da **JLCONE / JLCPCB** sem alertas `Danger`:

1. **Máscara de Solda (`Soldermask bridge`):**
   - Configurar `(pad_to_mask_clearance 0)` no `(setup ...)` da PCB para que o KiCad não alargue as aberturas de máscara antes da compensação de fábrica.
   - Em ICs e conectores com passo fino de `0.50 mm` (MSOP-10, QFN, USB-C), usar pads com largura `<= 0.30 mm` (`0.25–0.30 mm`) para garantir uma ponte de cobre e de máscara de solda **`>= 0.20 mm`** (piso `Danger <= 0.10 mm`; alvo bom `>= 0.15 mm`).

2. **Vias, Pads THT & Anel Anelar (`Annular ring`):**
   - Manter `drill >= 0.30 mm` em todas as vias (tier standard JLCPCB sem custo extra; mínimo fabril absoluto `0.15 mm`).
   - Impor **`size >= drill + 0.25 mm`** em todas as vias (anel anelar mínimo **`0.125 mm`**, ex. via mínima `0.55 / 0.30 mm`; evitar `0.50 / 0.30 mm`, que tem `0.10 mm` e dispara `Danger` na JLCONE). Reforçar isto diretamente no helper `make_via()`.
   - Ativar *via tenting* nos dois lados: `(tenting (front yes) (back yes))`.
   - Em pads THT (`thru_hole`), garantir anel anelar `>= 0.15 mm` no eixo menor (mínimo absoluto `0.13 mm`).

3. **Proibição de Via-in-Pad & Folga Via-a-Pad / Via-a-Via / Pad-a-Pad (`Via to pad`, `Pad spacing`):**
   - Nunca colocar vias dentro ou coladas a pads SMD/THT (única exceção: vias térmicas `GND` centradas dentro de EPADs expostos `>= 2.0 × 2.0 mm` de ICs QFN/WROOM).
   - No encaminhamento manual, nos scripts e no chanfrador (`_candidate_via_ok`), garantir folga mínima **`>= 0.16 mm`** cobre-a-cobre entre qualquer via e todos os pads SMD e THT **e entre duas vias (incluindo da mesma net**, em `F.Cu` e `B.Cu`, evitando falsos `Danger/Warning` de `Pad spacing` na JLCDFM) e **`>= 0.25 mm`** furo-a-furo. Verificado automaticamente pelo `audit_dfm.py`.
   - Entre pads adjacentes de nets diferentes (ou de componentes diferentes), manter folga de cobre `>= 0.15 mm` (nunca `<= 0.10 mm`).

4. **Rasgos Ovalados Metalizados (`Slot width check`):**
   - Todos os furos ovalados/rasgos metalizados (ex. blindagem `J_USBC:SH`) devem ter largura mínima **`>= 0.65 mm`** (nunca `0.60 mm`, que dispara `Danger < 0.61 mm` na JLCONE), com pad envolvente que preserve anel anelar `>= 0.20 mm` em ambas as direções.
   - Rasgos não metalizados (`np_thru_hole`) devem ter largura `>= 1.00 mm`.

5. **Furo-a-Furo, Pistas e Borda (`Edge.Cuts`):**
   - Distância furo-a-furo (entre bordos dos furos): `>= 0.25 mm` na mesma net / entre furos NPTH, e idealmente `>= 0.45 mm` entre nets elétricas diferentes (`>= 0.25 mm` mínimo absoluto).
   - Largura recomendada de pistas de sinal `>= 0.20 mm` (`>= 0.15 mm` alvo de projeto, `0.127 mm` mínimo fabril) e folga cobre-a-cobre entre nets diferentes `>= 0.15 mm` (`0.127 mm` mínimo fabril).
   - Manter pistas e vias afastadas de `Edge.Cuts` em pelo menos `>= 0.35 mm` (`0.30 mm` mínimo fabril absoluto).

6. **Espaçamento THT ↔ SMD (`tht to smd`):**
   - Para montagem **Top-Side SMD reflow + headers THT soldados manualmente/à parte**, manter `>= 1.00 mm` entre pads THT e SMD de componentes distintos (`< 0.50 mm` é perigo de solda); o limite `2.03 mm` da JLCONE aplica-se apenas a paletes de *wave soldering*.
   - Se a placa for desenhada para **wave soldering**, manter `>= 2.03 mm` (ideal `>= 3.05 mm`) entre qualquer pad THT e SMD.

7. **Auditoria DFM Obrigatória (`audit_dfm.py`):**
   - Correr sempre o script de auditoria DFM após `kicad-cli pcb upgrade` e DRC (e manter a chamada `audit_dfm.audit_pcb_dfm(...)` integrada nos geradores de PCB):
     ```bash
     python3 hardware/audit_dfm.py <path_to_pcb>
     ```
   - Exigir **`0` DANGER** antes de gerar ou entregar Gerbers / pacotes JLCPCB One (usar `--assembly wave` se a placa levar soldadura por onda).
