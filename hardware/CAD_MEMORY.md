# WindDragons Rover — Mechanical CAD & Onshape Memory

> **READ THIS FIRST** before inspecting, editing, or generating any 3D CAD / FeatureScript / Onshape assembly for the WindDragons Rover buoy. This file records the single source of truth for Onshape IDs, coordinate frames, mating dimensions, printability rules, and engineering decisions.

---

## 1. Onshape Document & Element Registry (`rover - 50 mm`)

- **Document Name**: `rover - 50 mm` (Folder: `windDragons`)
- **Document ID**: `5f0497c7cad0d674680e78df`
- **Workspace ID (`Main`)**: `0faacbcebf03fa4baf0145a0`
- **Base URL**: `https://cad.onshape.com/documents/5f0497c7cad0d674680e78df/w/0faacbcebf03fa4baf0145a0/e/<elementId>`

### A. Active V2 Parametric Generators, Part Studios & Master Assemblies (Editable — Always Sync Local `.fs`!)

| Subsystem | Local `.fs` File | Feature Studio (`elementId`) | Part Studio / Assembly (`elementId`) | Key Parts / Notes |
| :--- | :--- | :--- | :--- | :--- |
| **Master Assembly V2** | *(assembles all V2 below)* | — | **`Assembly_Completa_V2`** (`e9bcc652eca24be2d95fd840`) | **64 core instances** (incl. `Compact_Winch_V2_3D` & `07_Oring_Poco_134x2p5`) + `01_Molde_Espuma_45deg_x8` (`Circular pattern 1`, `8×`, verified **0 interferences**) + **`Thruster_60mm_3D`** (`4×` instances `01..04` @ `[-114.0, -74.0, -37.0] mm`, verified **0 interferences**), overall buoy bbox `Ø 470.7 × 644.3 mm` (`Z = [-37.21, +605.75] mm`) |
| **Buoy Quadrants V2 + Quick-Release Rudder/Motor** | `hardware/buoy_quadrants/WindDragons_Buoy_Quadrants_V2.fs` | **`Buoy_Quadrants_V2_Generator`** (`fc47db4a1731f14c97d879d8`) | **`quadrantes boia V2`** (`16a8211977ddc1cb16351e4f`) | `01_Quadrante_Bateria` (`Q1` `-18°` electronics cradle + LoRa RP-SMA bulkhead boss `MC_Antena_LoRa`)..`04_Quadrante_Motor` (`Q2` has `useCompactWinchV2 = true` dovetail rail; `Q3` open battery bay), upgraded upper seam eyelets (`eyeletBoreDia = 8.0 mm`, `eyeletWall = 5.0 mm`, `Ø 18.0 mm` tip, `8.0 mm` mated thickness), `05_Engrenagem_26T_V2`, `06_Engrenagem_52T_Servo`, `07_Camisa_Berco_Motor`, `08_Trava_Engate_Rapido`, `09_Suporte_Servo_Ajustavel`, `10_Vedante_TPU90A` + `REF_*` (`REF_Antena_LoRa_433`). |
| **60 mm Ducted Thruster & Reinforced 4-Blade Prop** | `hardware/thruster/WindDragons_Thruster_60mm.fs` | **`Thruster_60mm_Generator`** (`e93e772ce3049ab39708c648`) | **`Thruster_60mm_3D`** (`919851c685964f14680700c1`) | `01_Ducto_Kort_74x70` (`96.11 cm³`, `OD 74→68 mm`, `ID 62 mm`, `L 70 mm`, `Ø 35 mm` motor housing, `7×` slots, `49.6 × 9.6 × 4.8 mm` pocket tenon), `02_Motor_Veio_Inox` (`3.79 cm³`, `Ø 4.0 mm` shaft), `03_Helice_4Pas_60mm` (`5.55 cm³`, exact `Ø 60 mm` lofted 4-blade Kaplan prop, reinforced `Ø 16 mm` hub, `propOnlyForExport` flat `Z=0` STL mode), `04_Cone_Spinner` (`1.55 cm³`), optional `05_Grelha_AntiAlgas`, `MC_Thruster_Base` (`0,0,+41.8 mm`). |
| **35 mm PU Foam Collar Injection Mold (`8× 45°`)** | `hardware/buoy_quadrants/foam_collar_mold/WindDragons_Foam_Collar_Mold.fs` | **`Feature Studio 1`** | **`Molde_Espuma_Boia_3D`** | `01_Molde_Espuma_45deg_x8` (`264.54 cm³`, `0%` supports flat on Side A, 2× stiffening ribs, `24×` M4 brass inserts + `24×` M4×16/20, `2× Ø 12 mm` Sika Boom P ports + `3× Ø 4 mm` vents, `MC_Molde_Centro_Boia`) + 1:1 30" vinyl cutting SVG `vinil_desmoldante_45deg_1to1.svg` (`0` interferences in `Assembly_Completa_V2`). |
| **Foam Collar Mold Seam Spacers *(Fiberglassed Hull Retrofit)*** | `hardware/buoy_quadrants/foam_collar_mold/WindDragons_Foam_Mold_Spacers.fs` | **`Foam_Mold_Spacers_Generator`** (`7bdb71850c975c8db9b38f07`) | **`Foam_Mold_Spacers_3D`** (`b8289bbec3d982188aa7053a`) | Drop-in C-channel + flange seam shims (`60.75 × 99.80 mm`, `0%` supports flat on `Z=0`); `kitMode = true` generates `2, 3, 5, 8 mm` (`2/3 mm` w/ `Ø 6.8 mm` pin pass-throughs, `5/8 mm` self-aligning w/ conical pins + sockets) on one `125 × 204 mm` plate; `kitMode = false` outputs `1–8×` custom thickness copies (`1.5–30 mm`) on one X1C plate. |
| **Motor Socket Sanding Tool Kit (`Ø 60 × 20.5 mm`)** | `hardware/buoy_quadrants/socket_sander_tool/WindDragons_Motor_Socket_Sander.fs` | — *(local FS + STL kit)* | — | `01_Bolacha_Lixa_M8.stl`, `01B_Bolacha_Lixa_M6.stl`, `01C_Bolacha_Lixa_BitHex_1_4.stl` + depth-stop rings (`02..04` `1.5/2.0/2.5 mm`) + sandpaper stencil (`05_Molde_Corte_Lixa.stl`) via `generate_socket_sander_stls.py`. |
| **Top-Adjustable Rudder Shaft Retrofit Kit *(Fiberglassed Buoy Only)*** | `hardware/buoy_quadrants/adjustable_shaft_retrofit/WindDragons_Adjustable_Rudder_Shaft.fs` | **`Adjustable_Rudder_Shaft_Generator`** (`d4dbce482e42ffc60086ac44`) | **`Adjustable_Rudder_Shaft_3D`** (`105d6eab7bf20e9c0358bb32`) & **`Assembly_Veio_Afinavel`** (`37bdddcb8300a49c372d46f5`) | Standalone drop-in retrofit kit leaving V2 untouched; compensates **`-11..+6 mm`** (`17 mm`) pocket Z error via **`01_Camisa_Roscada_Motor`** (`M22×2.5` + asymmetric double-D), **`02_Acoplador_Deslizante_26T`** (sliding hub + `05_Engrenagem_26T_V2` tangs), **`03_Porca_Afinacao_M22`** (fluted tension nut), **`04_ContraPorca_M22`** (`AF 32 mm` hex jam nut), **`05_Anilha_Encosto_Fundo`** (thrust washer), `printLayout` `Z=0` plate (`0%` supports). `Assembly_Veio_Afinavel` mounts 14 parts (`04_Quadrante_Motor`, V2 gears/servo sled, `Thruster_60mm_3D`, and all 5 retrofit parts): **`No interferences`** between retrofit/thruster/quadrant, `+31.86..38.92 mm` headroom under `04_Quadrante_Motor` ceiling. |
| **Compact Quick-Release Anchor Winch V2 (20m + MG90S)** | `hardware/compact_winch/WindDragons_Compact_Winch_V2.fs` | **`Compact_Winch_V2_Generator`** (`f3edc86d1812208c11f868b4`) | **`Compact_Winch_V2_3D`** (`64cea06cf9701ff891ce966b`) | 9 printable parts (0% supports: `01_Chassi_Guincho_V2`, `02A_Tambor_Corpo`, `02B_Engrenagem_40T`, `03_Berco_Pivot_Injora`, `03B_Espacador_Pivo`, `04_Braco_Cam_MG90S`, `05_Engrenagem_26T_Injora`, plus live-derived `06A_Chamuca_Esq` & `06B_Chamuca_Dir` from `Base plate` `34e4bc7db4efc1c7152a0196`) + `REF_INJORA_35kg`, `REF_MG90S`, `REF_Placa_Hall_V2`, `REF_Iman_Tambor` (uncheck before STL export!) |
| **Anchor Well Lid V2 + Elevated IMU + O-Ring** | `hardware/well_lid/WindDragons_Well_Lid_V2.fs` | **`Well_Lid_V2_Generator`** (`c2720da860119f423d02f9bc`) | **`Well_Lid_V2_3D`** (`c746b0374f7fbcd94b715a2f`) | `01_Well_Lid_Base` (+35 mm riser, integrated limit-switch bracket & axial O-ring gland), `02A_Torre_Poleia_IMU_Corpo` (45° chamuça bosses & 45° captive tube socket, 0% supports), `02B_Torre_Poleia_IMU_Tubo` (captive rope-guide tube w/ 45° collar, 0% supports), `03_Poleia_Guincho` (`Ø 30 × 11.7 mm`, `Ø 4.3 mm` bore), `03B/03C_Chamuca_Poleia` (`Ø 4.2 mm` bore), `04_Tampa_IMU`, `05_Batente_Ancora`, `06_Fim_Curso_Ref`, `07_Oring_Poco_134x2p5` (uncheck ref parts before STL export!) |
| **Upper Clamp Collar (Cinta) + Pin-Lock Lid + Carbon Mast** | `hardware/top_clamp_lid/WindDragons_Top_Clamp_Lid.fs` | **`Top_Clamp_Lid_Generator`** (`057af60048c6eaa1c98d9cb0`) | **`Top_Clamp_Lid_3D`** (`c0b6cf55b53af8a7e61d4573`) | 5 real parts: `01_Cinta_Superior_Quadrantes`, `02A_Tampa_Lock_Pinos`, `02B_Torre_Mastro_Carbono`, `03_Varao_Carbono_12mm`, `04_Vedante_Tampa_TPU` |
| **Threaded Beach-Sand Anchor Container** | `hardware/sand_anchor/WindDragons_Sand_Anchor.fs` | **`Sand_Anchor_Generator`** (`4d65a87345b99ea44de50293`) | **`Sand_Anchor_3D`** (`cdb06279bcfcee43851306b1`) | `01_Ancora_Corpo_Base`, `02_Ancora_Tampa_Cone`, `REF_Anilha_Inox_Base` (uncheck before STL export!) |
| **Carrier V1 Electronics Case + Boxed Assembly** | `hardware/dual_esp_carrier/WindDragons_Carrier_V1_Case.fs` | **`Carrier_V1_Case_Generator`** (`a7402790f7fe89b84231c991`) | **`Carrier_V1_Case_3D`** (`439ebf9c7a664794144cdffa`) & **`Dual_ESP_Carrier_V1_Box`** (`d82a990bfaefa79551ec2ef2`) | `01_Base_Traseira` (`42 mm` default rear cavity + widened `60 mm` `Y = [-85, -25]` slot at `zSlotMin = 16.5 mm` over LC29H GPS, `+Y` hard-stop, `-X / +Y` `R = 16 mm` cable deflector), `02_Tampa_Frente` (unchanged), `03_Tampa_Servos` (tight `0.05 mm` + ribs), `04_Placa_Joystick`, `05_Gaveta_Bateria` (`60 mm` wide drawer with `+Y` right battery pocket, separator-mounted rear stop, `18.3 mm` `-Y` left Deans channel, `zBot = 16.8 mm` clearing LC29H GPS) + `Dual_ESP_Carrier 1` PCB |
| **Integrated GPS + Coaxial Magnetic Anemometer** | `hardware/dual_esp_carrier_v2/WindDragons_GPS_Anemometer.fs` | **`GPS_Anemometer_Generator`** | **`GPS_Anemometer_3D`** (`5cb386da68270512586369f0`) | 20 parts (`rotorPrintLayout = false`); derives `base_gps` (`Ø 12.0 × 10.0 mm` rod socket) & `tampa_gps` live from `GPS housing` |
| **Standalone Mast Anemometer (legacy alt)** | `hardware/dual_esp_carrier_v2/WindDragons_Anemometer.fs` | **`Anemometer_Generator`** | **`Anemometer_3D`** | Isolated `Ø 16 mm` mast variant (superseded on buoy by `GPS_Anemometer_3D`) |

### B. Original Read-Only Reference Tabs (NEVER MODIFY!)
- **`Assembly Completa`** (`5e1614f834df3757c3ff3b1d`) — user's original reference assembly
- **`quadrantes boia`** (`a88c1a3b6d354bf07a7f8513`) — live-derived by `Buoy_Quadrants_V2_Generator`
- **`rudder gear`** (`95345844bc45dd6f1a0c4c29`) — live-derived 26T & 52T herringbone gears
- **`GPS housing`** (`45d1df85d4263d74afc6e15c`) — live-derived `base_gps` & `tampa_gps`
- **`Anchor Well Lid Large`** (`ba6c3accea2e9c341526e6c8`) — source of original `poleia guincho` (`RCBD`), axle (`J/D`), and `rope` (`RGBD`)
- **`Anchor haul cut off pivot arm`** (`b35ccee2ce1053dc6f7da932`) — original pivot arm reference
- **`well winch`** (`2cbd42cb6f33794f7433d55b`) — sub-assembly containing `injora <1>`, `MG996R <1>`, `spool <1>`, `spool gear 40T <1>`, `Part 2 <1>` yellow base, `winch release servo holder <1>`, `chamuça <1>/<2>` (derived from `Base plate` `34e4bc7db4efc1c7152a0196`, `partId: "JuD"`)

---

## 2. Master Coordinate System & Mating Interfaces (`Assembly_Completa_V2` World Frame)

Origin `(0, 0, 0)` = center of buoy well at the flat outer bottom face of the buoy hull (`Z = 0.00 mm`).

### A. Buoy Hull Envelope (`quadrantes boia V2`, Enlarged Well + `+20 mm` Extended Slope)
- **Outer Hull**: `R_hull_out = 234.00 mm` (`Ø 468.0 mm`, overall with seam eyelets `Ø 470.7 mm`), wall `3.0 mm`, `R_hull_in = 231.00 mm` (`Z = 24.0..110.13 mm`).
- **Inner Flat Floor**: `Z = 3.00 mm` (`R = 70.0..210.0 mm`); bottom inner fillet torus `Z = 3.0..24.0 mm` (`R = 210 → 231 mm`).
- **Continuous Upper Hull Slope to Collar (`32.7°`, exact `halfAngle = 57.2948°`, `tan = 1.557349`)**:
  - Inner cone exact equation: `R_in(Z) = 224.1426 - 1.557349 × (Z - 122.7643)` — continues all the way to **`R = 110.0 mm` at `Z = 196.06 mm`** (`0.00 mm` flat horizontal ceiling overhang → **0% printer supports**!).
  - Outer cone exact equation: `R_out(Z) = 227.1048 - 1.557349 × (Z - 124.4276)` — continues all the way to **`R = 113.0 mm` at `Z = 197.70 mm`**.
  - **Symmetric `4.0 mm` Quadrant Bulkheads, Anti-Warp L-Flange Rib & Tongue-and-Groove Seam**: Original asymmetric `3.0 / 2.0 mm` bulkheads are thickened inward (`X = 0` and `Y = 0` mating planes preserved) to symmetric **`4.0 mm`** (`bulkheadThick = 4.0 mm`) on all 4 quadrants. The upper sloped seam band is widened to **`28.0 mm`** (`seamBandWidth = 28.0 mm`, full `32.705°` slope across `R = 110.0..215.0 mm`), stiffened by an internal **`6.0 × 9.5 mm` `45°`-chamfered anti-warp L-flange rib** (`40.1°` compound overhang, **0% supports**, `addAntiWarpRib = true`) and aligned by a continuous **`45°` trapezoidal male/female tongue-and-groove** (`R = 113.5..204.5 mm` tongue / `R = 113.0..205.0 mm` groove, `2.0 mm` depth, `0.20 mm` ABS clearance, `addSeamInterlock = true`; CW faces Male, CCW faces Female). The old inner M4 seam hole at `(156.977, 146.113)` is plugged and replaced by **`2×` concentric `Ø 4.0 mm` M4 seam bolt holes** at **`(R = 119.0, Z = 179.58 mm)`** (just below collar) and **`(R = 160.0, Z = 153.26 mm)`** across all 4 quadrants.
  - **Upgraded Upper Sloped-Wall Seam Eyelets (6 mm Rope)**: Original `Ø 4.0 mm / Ø 9.65 mm` seam eyelets are removed (`subOldEyelets` at `R_out(Z) + 0.05 mm`) and replaced on all 4 seams (`0° / 90° / 180° / 270°`, 8 identical symmetric half-eyelets) centered at **`(R = 181.57 mm, Z = 163.17 mm)`** with parametric **`eyeletBoreDia = 8.0 mm`** (`[6.5, 10.0] mm`), **`eyeletWall = 5.0 mm`** (`[3.5, 7.0] mm`), **`Ø 18.0 mm` outer tip** (`R_max = 190.57 mm`, `Z_max = 172.17 mm`), **`4.0 mm` thickness per half (`8.0 mm` mated)**, `G1`-tangent `15°` outer / `45°` inner flanks (**0% supports**), and **`0.8 mm × 45°` outer rope-entry chamfers** (mating planes `X = 0` and `Y = 0` stay completely flat). *(No second eyelet on the vertical wall `Z = 24..111.8 mm` because the 35 mm PU foam collar wraps that band.)*
- **Raised Top Buoy Collar (Zero Height Increase)**: `ID = Ø 220.0 mm` (`R = 110.0`), `OD = Ø 226.0 mm` (`R = 113.0`), **`Z = 196.06/197.70..207.0 mm`** (`wellLift = 20 mm`; total quadrant height unchanged at `Z = [-1.35, +207.00] mm` = `208.35 mm`, fits `<= 210 mm` build height!).

### B. Enlarged Central Anchor Well (`wellID = 134 mm`, Fixed Wall `Z = 85 mm` + `+35 mm` Lid Riser)
- **Fixed Quadrant Well Tube**: **`ID = Ø 134.0 mm` (`R_in = 67.0 mm`)**, **`OD = Ø 140.0 mm` (`R_out = 70.0 mm`)**, **`Z = 0.0..85.0 mm`** (`wellWallTop = 85.0 mm` — still `+47..53 mm` above static waterline at 5–6 kg; frees **`+7.4 mm`** continuous 3D extraction path for `well winch <1>` when `01_Well_Lid_Base` is removed!).
- **4× M3 Well-Rim Mounting Bosses** (`R = 74.00 mm`, `r_boss = 5.5 mm`, `Ø 3.0 × 25 mm` bore at `Z = 60..85 mm`, angles `θ_k = 6.399° + k × 90°`):
  - `Q1 (+X,+Y)`: `(+73.539, +8.247)`
  - `Q2 (+X,-Y)`: `(+8.247, -73.539)`
  - `Q3 (-X,+Y)`: `(-8.247, +73.539)`
  - `Q4 (-X,-Y)`: `(-73.539, -8.247)`

### C. Quadrant-by-Quadrant Layout & Transforms in `Assembly_Completa_V2`
1. **`Q1` (`01_Quadrante_Bateria`, `+X/+Y`) — Boxed Electronics (`Dual_ESP_Carrier_V1_Box`) + LoRa RP-SMA Antenna Boss (`ANT-433-CW-QW`)**:
   - Cradle center at `rCenter = 146.0 mm`, `45°` → `(+103.24, +103.24)` mm, `zBedCenter = 56.00 mm`, tilted `-18°` around local `+Y` (`+X` outer rear raised for hatch access).
   - Inner pocket `108.40 × 108.40 mm` (`+0.40 mm`/side clearance to `107.60 × 107.60 mm` case) with **`80.0 mm` wide flush-to-bed openings on all 4 walls** (`±40.0 mm`, `z = 0..18 mm`, `R = 2.0 mm` base fillet) so `05_Gaveta_Bateria` opens unobstructed in any of the 4 case orientations; Velcro strap tunnels + `45°` arch tunnel (`0%` supports).
   - **LoRa RP-SMA Bulkhead Antenna Boss (`addLoraAntennaBoss`, `AntennaMountQuad.Q1_ELECTRONICS`)**: centered at `R = 148.0 mm, θ = 45°` (`(+104.65, +104.65)` mm) on the `32.7°` upper hull slope directly above the electronics cradle (`150 mm` pigtail reaches inside `Q1` without crossing bulkheads); `Ø 23.0 mm` boss → `1.0 mm` `45°` bevel → `Ø 21.0 mm` flat deck at **`Z_top = 184.61 mm`** (`+10.9 mm` radial clear of `Ø 251.2 mm` lid skirt `R = 125.6 mm`, `9.89 mm` below `Z_lid_bot = 194.5 mm`); `4.0 mm` clamping diaphragm (`Z_seat = 180.61 mm`) with `Ø 6.50 / 5.85 mm` D-flat bore + `Ø 14.5 mm` internal nut counterbore + 2-step sequential bridge (`0.25 + 0.25 mm`, **0% supports**); `MC_Antena_LoRa` Mate Connector + `REF_Antena_LoRa_433` (`173.0 mm` straight fixed `ANT-433-CW-QW`, apex at `Z = 357.61 mm`).
2. **`Q2` (`02_Quadrante_Ancora`, `+X/-Y`) — Compact Quick-Release Anchor Winch V2 (`20 m` Rope + `INJORA INJS035-360` 35 kg + `MG90S` Free-Fall)**:
   - Cloned from clean `Q1` rotated `-90°` + integrated captive **22.6° dovetail base rail** (`useCompactWinchV2 = true`, aligned along exact **`-35.0°`** pulley azimuth; toggle `false` for legacy `(+10, -10)` pads).
   - **Rail interface**: plinth `u = 79..181.5, v = ±41.5, Z = 2..14 mm`, rear `45.5 mm` captive dovetail curbs (`u = 132..178, Z = 14..21.5`) + rear stop (`u = 177.2..181.5`), **2× front top-accessible M3 self-tapping bores at `(u = 85.0, v = ±20.0)` (`R = 87.3 mm`, `+17.7 mm` inside `Ø 210 mm` top hatch — ZERO hidden outer screws!)**.
   - **`Compact_Winch_V2_3D`** (`e/64cea06cf9701ff891ce966b`, inserted at **Identity `I`** in `Assembly_Completa_V2`):
     - Envelope **`102.6 × 75.2 × 92.0 mm`** (`Z = 14..106 mm`, `-51%` volume vs legacy winch, **`+11.0 mm`** continuous 3D extraction clearance with `Well_Lid_V2` removed!).
     - **20 m Spool (`02A_Tambor_Corpo` + `02B_Engrenagem_40T`)**: 2-piece spool (`02A_Tambor_Corpo`: 1-piece `Ø 64 × 4.0 mm` right flange at `v = +26.0..+30.0 mm` + `Ø 18 × 44.2 mm` drum + `Ø 13.0 mm` left tenon; `02B_Engrenagem_40T`: live-derived `40T m = 1.50` gear at `v = -30..-18 mm` with `Ø 13.4 mm` glue bore), center `(u = 114, Z = 74)`, `+6.3 mm` rope clearance over lid rim; **1× axial magnet pocket (`magDia = 11.2 mm`, `magDepth = 2.5 mm` parametric for `Ø 11.0 × 2.5 mm` magnet)** at `r = 24.0 mm, θ = -45°` (`u = 130.97, Z = 57.03`, `v = 27.35..30.0 mm`, `1.35 mm` solid backing wall) on `02A_Tambor_Corpo` right flange + **V2.2 compact screwless `WINCH+HALL SUB` (`54.0 × 7.2 × 1.6 mm`, `REF_Placa_Hall_V2`) mount** in **0%-support 45° diagonal slide-in C-channel rail** on `01_Chassi_Guincho_V2` outer `+v` cheek (`pHall0 = (130.97, 35.0, 57.03)`, `s = [-18..+36]`, `U_HALL` dead-center at `s = 0`, 45° blind `hallSlotCut` `v = 32.5..35.2` keeping solid `1.9 mm` inner wall, `u_max = 160.4 mm <= 168.5 mm`, `min_piv = 14.0 mm`). `06A_Chamuca_Esq` & `06B_Chamuca_Dir` mount with `Ø 9.0 × 2.2 mm` flange recessed **inside** at `v = ±30.2..±32.4 mm` and `Ø 6.0 × 6.0 mm` barrel pointing **outward** to `v = ±38.4 mm`.
     - **Self-Locking Pivoting `INJORA` Cradle (`03_Berco_Pivot_Injora` + `03B_Espacador_Pivo` + live-derived `05_Engrenagem_26T_Injora`)**: pivots around `(u = 158, Z = 88)` on M4×80 stainless bolt; `INJORA` mounted low (`Z = 24..82 mm`, `-58 mm` lower CG, `65°`); exact `49.50 mm` mesh C-to-C; hauling reaction torque (`Mz = -9.6·Ft`) self-locks against vertical `+v` hard-stop buttress (`Z = 81.5 mm`) → **0.00 kg load on `MG90S` during hauling!**
     - **`MG90S` Positive-Drive Free-Fall Release (`04_Braco_Cam_MG90S`)**: `MG90S` tucked under spool at `(u = 125.5, Z = 27.0)` driving `Ø 5.0 mm` pin inside cradle radial slot (`+60°` Engaged → `0°` Free-Fall = `+13.5°` swing → **`+8.5 mm` gear gap** for instant 2 kg anchor drop!).
     - Clearances verified: **`+9.0 mm`** to well (`R = 70`), **`+12.6 mm`** to `Y = -4` bulkhead, **`+40.6 mm`** to `X = +4` bulkhead, **`+52.9 mm` normal (`+62.9 mm` vertical)** to inner sloped hull cone!
3. **`Q3` (`03_Quadrante_Placa`, `-X/+Y`)**: Open battery bay (`R = 70..210 mm` flat floor, `140 mm` radial span for 6S LiPo; also selectable via `AntennaMountQuad.Q3_ORANGE` if moving the antenna boss to `135°`).
4. **`Q4` (`04_Quadrante_Motor`, `-X/-Y`) — Quick-Release Rudder/Thruster (1:2 Overdrive 52T→26T)**:
   - Rudder shaft axis: `(xs, ys) = (-114.0, -74.0)` mm (`R = 135.9 mm`), standpipe bore `Ø 23.6 mm` (passes Amass MR60-M).
   - Servo gear angle rotated from `-25°` to **`gearAng = -45.0°`**: servo center at `(-72.63, -115.37)` (`R = 136.33 mm`); `06_Engrenagem_52T_Servo` `R_min = 81.44 mm` (`+11.44 mm` clear of `R_out = 70 mm`!).
5. **Anchor Well Lid V2 + Integrated `+35 mm` Riser + Elevated GY-BNO055 IMU (`Well_Lid_V2_3D`)**:
   - World transform in `Assembly_Completa_V2`: **`Rz(+145.25°) + [0, 0, +40.00 mm]`** (`Z_world = Z_local + 40.00 mm`; same `+20 mm` lift applied to `poleia guincho`, pulley axle, and `rope`).
   - Local constants (`riserHeight = 35.0 mm`): `zSpigotBot = 32.0 mm` (`Z_world = 72.0 mm`), `zRimSeat = 45.0 mm` (`Z_world = 85.0 mm`), `zFrustumBot = 85.0 mm` (`Z_world = 125.0 mm`), `zTopDeck = 100.0 mm` (`Z_world = 140.0 mm`), `rTubeID = 67.0 mm` (`Ø 134 mm`), `rSpigotIn = 64.25 mm` (`Ø 128.5 mm`), `rRimOut = 70.0 mm`, `lugPts` at `R = 74.00 mm` with 45° self-supporting upside-down ramps fused into `rimCyl` (0% supports!), `hingeX = 69.0 mm`, `hingeZ = 91.0 mm`.
   - `pivSlot` & `brkKeyway` bottom at `Z_local = 80.0 mm` (`Z_world = 120.0 mm`), keeping the `Z_world = 85..120 mm` cylindrical riser 100% solid & watertight.
   - **Axial Face-Seal O-Ring (`07_Oring_Poco_134x2p5`)**: recessed upward into `Z_local = 45.00..46.90 mm` (`R = [66.75, 70.15] mm`, `W = 3.40 mm`, `depth = 1.90 mm`, `0.35 mm` entry chamfer, `rFlangeOut = 71.75 mm` retaining lip + 45° flare — **0% supports** when printed upside-down!). Fits standard **Metric `Ø 134 × 2.5 mm`** (`24%` / `+0.60 mm` squeeze, `76%` gland fill; also accepts `135×2.5`, `133×2.5`, `AS568-159 133.02×2.62`, or printed TPU 90A). In `Assembly_Completa_V2`: `Z_world = [84.40, 86.90] mm` compressing cleanly onto `Z = 85.00 mm` fixed well rim.
   - Limit switch (`V-15 / KW3 / G5W11` `32.5 × 16.0 × 10.3 mm`): mounts on `+Y` face (`Y = -5.25 mm`) of `03_Suporte_Fim_Curso`, holes at local `(83.0, 70.0)` and `(109.0, 80.0)`; `05_Batente_Ancora` prints upside-down on flat `Z_local = 94.5 mm` with integrated downward nose (`Z_local = 84.0 mm` at `0°` → `2.0 mm` plunger depression past `84.5 mm` click point; `+3.4 mm` clear at `-18°` rest).
   - Anchor stop underside in world at `0°`: **`Z_world = 129.50 mm`**.
   - **GY-BNO055 IMU (`04_Tampa_IMU`)**: elevated at `Z_local = 152..161.5 mm` → **`Z_world = 192.0..201.50 mm`** (`+40.00 mm` clear below closed top lid interior ceiling `Z = 241.50 mm`; `Z+` up, `-Y_local` cable notch pointing toward `Dual_ESP_Carrier`).
6. **Top Clamp Collar + Pin-Lock Waterproof Lid + Carbon Mast (`Top_Clamp_Lid_3D`)**:
   - Placed at **Identity `I`** (`collarLift = 20.0 mm`, `lidExtraH = 30.0 mm`):
     - `01_Cinta_Superior_Quadrantes`: `Z = [195.7/196.5, 211.5] mm` (32.7° beveled outer seat matching continuous hull cone, `10.75 mm` inner vertical grip), `Ø 240.4 mm` over 4 helical bayonet hooks (`zHookFlat = 201.2 mm`) + detent + end-stop (`Z = 195.5..211.5 mm`); inverted U-channel with 2× 45° internal V glue-lock grooves for **permanent epoxy bonding** to the 4 quadrants (zero radial holes, 0% supports upside-down!).
     - `04_Vedante_Tampa_TPU`: flat-base trapezoidal TPU 90A/95A seal (`Ø 227.2 mm`, `Z = [209.40, 212.15] mm`, `2.90 mm` flat base → `0.90 mm` crown, `+0.65 mm` preload, 95% gland fill).
     - `02A_Tampa_Lock_Pinos`: `Z = [194.5, 246.5] mm` (`lidExtraH = 30.0 mm`, total height `52.0 mm`, `+1.68..4.89 mm` clear above continuous 32.7° cone!), `Ø 251.2 mm` (fits Bambu X1C!), 100% hole-free exterior skirt with **4× integrated inward radial bayonet pins (`zPinLocked = 198.5 mm`) + lower `-Z` gussets** (28° twist-to-lock), flat TPU sealing ledge at `Z = 211.5 mm` across `R = 108.0..119.8 mm` with 45° self-supporting internal ramp to `Z = 224.1 mm`, interior ceiling at `Z = 241.50 mm` (`+40.00 mm` above `04_Tampa_IMU`), central through-threaded **`M30.5 × 2.5 mm` internal boss** (`Ø 44 mm` OD, `Z = 231.5..246.5 mm`, `+30.00 mm` clear above `04_Tampa_IMU`, zero M3 bolt holes).
     - `02B_Torre_Mastro_Carbono`: screw-in **`M30 × 2.5 mm` male threaded shank** (`Z = 232.0..246.5 mm`, `4.6` turns) + 45° conical base (`Ø 54 mm` → `Ø 24 mm`, `Z = 246.5..278.5 mm`, prints upside-down on `Z = 278.5 mm` with **0% supports**), unchanged `35.0 mm` total epoxy bonding depth (`Z = 243.5..278.5 mm`) for `Ø 12 mm` carbon tube.
     - `03_Varao_Carbono_12mm`: `Ø 12 × 10 mm` hollow tube (`L = 250 mm` unchanged, `Z = [243.5, 493.5] mm`).
7. **GPS + Coaxial Anemometer (`GPS_Anemometer_3D`)**:
   - Placed at **`(0, 0, +483.50) mm`** (`base_gps` `Ø 12.0 × 10.0 mm` socket seats over `03_Varao_Carbono_12mm` top `Z = 483.5..493.5 mm`; wind vane apex at **`Z = 605.75 mm`**).
8. **Threaded Beach-Sand Anchor Container (`Sand_Anchor_3D`)**:
   - Placed at **`(0, 0, +1.50) mm`** → **`Z_world = [+1.50, +129.50] mm`** (**100% flush inside buoy well, ZERO protrusion below `Z = 0`**, top `Ø 62 mm` flush against `05_Batente_Ancora` at `129.50 mm`!).
   - **`Ø 126.0 × 128.0 mm`** (`+4.0 mm`/side clearance to `Ø 134 mm` well; 45° top cone clears `Ø 128.5 mm` well-lid spigot).
   - Coarse sand-tolerant thread **`M119 × 4.0 mm` / `M119.7 × 4.0 mm`** (`+0.35 mm` radial clearance, `Ø 109.4 mm` filling mouth).
   - **Load path**: Rope runs down sealed central tube (`Ø 8 mm` bore / `Ø 14 mm` OD) to base and ties beneath **`DIN 9021 M12` A4 stainless fender washer (`Ø 37 × 13 × 3.0 mm`)** in recessed pocket (`Z = 0..12 mm`) — **zero tensile load on printed thread**, fill/empty sand without untying rope!
   - **Exact CAD volumes & mass**: `01_Ancora_Corpo_Base` = `330.33 cm³`, `02_Ancora_Tampa_Cone` = `82.35 cm³` (total plastic `412.7 cm³` → `~0.37 kg` @ 30% infill / `~0.55 kg` @ 100% PETG incl. `22 g` stainless washer). Useful sand volume **`~0.99 L`** (`0.78 L` below threads) → **`1.58–2.08 kg` dry beach sand** / **`1.95–2.56 kg` wet beach sand** (`~0.92–1.12 kg` submerged; well within `INJORA 35 kg` winch `~10 kg` pull capacity).

---

## 3. Manufacturing & FeatureScript Engineering Rules

1. **Printer Envelope**: **Bambu Lab X1 Carbon (`256 × 256 × 256 mm`)** — every single printable part must fit inside `Ø 252 mm` / `256 × 256 mm`.
2. **Support-Free by Default**: Design all parts for **0% supports** (flat build-plate faces, 45° cones/chamfers, sequential bridging for counterbores). Only approved exception: `02A_Tampa_Lock_Pinos` prints upside-down on `Z = 246.5 mm` with tiny local tree supports under its 4 integrated inward locking pins.
3. **Standard `Ø 4.2 mm` Shaft & Bushing Fit Rules (MANDATORY across all mechanisms)**:
   - **Standard Shaft**: `Ø 4.2 mm` rod everywhere (`Compact_Winch_V2` spool & INJORA servo rack pivot, `Well_Lid_V2` pulley axle & limit-switch stop-arm pivot).
   - **WITH `chamuças` (bushings)** (e.g. winch spool `02A_Tambor_Corpo` + `06A/06B_Chamuca`, and well-lid pulley `03_Poleia_Guincho` + `03B/03C_Chamuca_Poleia` inside `02A_Torre_Poleia_IMU_Corpo`):
     - `chamuça` bore = **`Ø 4.20 mm`** (exact press-fit *à cota* on the `4.2 mm` shaft; outer `Ø 6.0 mm` barrel rotates freely in `Ø 6.2 mm` housing bore).
     - Inner rotating part bore = **`Ø 4.30 mm`** (easier press-fit so shaft + inner part + bushings rotate together).
   - **WITHOUT `chamuças` (bushings)** (e.g. INJORA servo rack pivot `03_Berco_Pivot_Injora` + `03B_Espacador_Pivo`, and limit-switch pivot `01_Well_Lid_Base` + `05_Batente_Ancora`):
     - Outer stationary support bore = **`Ø 4.30 mm`** (holds `4.2 mm` shaft snugly).
     - Inner pivoting/rotating part bore = **`Ø 5.00 mm`** (free-running clearance on `4.2 mm` shaft).
4. **Onshape FeatureScript Rules**:
   - **ASCII-only annotations**: `annotation { "Name" : "..." }` MUST contain strictly printable ASCII (NEVER `Ø`, `±`, `°`, `—`, or accented characters inside `Name` strings, or Onshape rejects compilation!).
   - **Sketch plane right-hand rule**: `plane(origin, normal, x)` defines `y = normal × x`. For vertical radial planes where `(u, v) = (R, +Z)` and `x = rad = (cos θ, sin θ, 0)`, ALWAYS set **`normal = (sin θ, -cos θ, 0)`** so `normal × x = (0, 0, +1)`!
   - **`ThreadCreator` import**: `TC::import(path : "6b640a407d78066bd5e41c7a/845d049782179b9faee8b6e6/c953720c264ce001f1a82dc1", version : "b3ae84cf8f7b4c6a59cdc7d5");` — use `TC::ThreadProfile.ANSI_STD`, `TC::DiameterType.MAJOR`, and `findCylFace()` helper to locate exact cylinder face before applying threads.
   - **Assembly `partId` Hygiene**: Whenever a FeatureScript update adds/removes `opBoolean` / `opPattern` operations in a Part Studio, ALWAYS verify every instance's `partId` in `Assembly_Completa_V2` against live Part Studio `parts` and delete/re-insert any changed or removed `partId` so `Assembly_Completa_V2` stays at **0 broken links**.
   - **STL Export Checklist**: Uncheck reference-only checkboxes before exporting STLs (`Show Limit Switch Mockup (06_Fim_Curso_Ref)` in `Well_Lid_V2_3D`, `Include Reference Hardware` in `quadrantes boia V2` and `GPS_Anemometer_3D`, `Include Reference Stainless Washer` in `Sand_Anchor_3D`).
   - **Local Repo Sync**: Every Onshape Feature Studio edit MUST be mirrored verbatim into its matching `.fs` file in `hardware/`.

---

## 4. Hydrostatics, 35 mm PU Foam Collar Buoyancy & Rough-Weather Seakeeping / Mooring Study (`20–30 kt`, `50 cm` Chop, `10 m` Depth)

> All displacement, stability (`GZ`), and hydrodynamic values below are computed directly from the exact `quadrantes boia V2` + `Top_Clamp_Lid_3D` + `WindDragons_Foam_Collar_Mold` geometry in seawater (`ρ = 1025 kg/m³`), subtracting the free-flooding central anchor well (`Ø 134 × 129.5 mm` = `1.83 L`).

### A. Displaced Volume & Buoyancy (`Ø 468 mm` Hull vs `+35 mm` PU Foam Collar → `Ø 538 mm`)

| Configuration / Height Slice | Original Hull | With `35 mm` PU Foam Collar | Delta / Notes |
| :--- | :---: | :---: | :--- |
| **Open Anchor Well (subtracted, `Z = 0..129.5 mm`)** | `1.83 L` | `1.83 L` | Flooded up to `05_Batente_Ancora` |
| **PU Foam Collar Alone (`Z = 24.0..111.8 mm`, `10×10 mm` 45° bevels)** | — | **`+4.69 L`** | **`+4.81 kg`** gross seawater lift (`+4.64 kg` net @ `35–40 kg/m³` PU) |
| **Hull Only (without lid, `Z = 0..197.7 mm`)** | `26.29 L` (`26.95 kg`) | **`30.98 L` (`31.76 kg`)** | `+4.69 L` (`+17.8%`) |
| **Total Watertight Buoy (`Z = 0..246.5 mm` incl. `Top_Clamp_Lid_3D`)** | `28.71 L` (`29.43 kg`) | **`33.40 L` (`34.24 kg`)** | **`+16.3%`** total displacement |

#### Cumulative Submerged Volume at Key Hull Levels

| Hull Elevation (`Z_world`) | Original Hull | With `35 mm` Foam Collar |
| :--- | :---: | :---: |
| `Z = 24.0 mm` (end of `R24` bottom fillet / foam lower lip) | `3.61 L` (`3.70 kg`) | `3.61 L` (`3.70 kg`) |
| `Z = 85.0 mm` (top of fixed quadrant well wall) | `13.25 L` (`13.58 kg`) | `16.54 L` (`16.95 kg`) |
| `Z = 111.8 mm` (top of cylindrical belt & foam collar) | `17.48 L` (`17.91 kg`) | `22.17 L` (`22.72 kg`) |
| `Z = 129.5 mm` (watertight well-lid riser ceiling) | `20.16 L` (`20.66 kg`) | `24.85 L` (`25.47 kg`) |
| `Z = 194.5 mm` (top lid skirt lower edge) | `26.13 L` (`26.79 kg`) | `30.82 L` (`31.59 kg`) |
| `Z = 211.5 mm` (`04_Vedante_Tampa_TPU` seal plane) | `26.98 L` (`27.65 kg`) | `31.67 L` (`32.46 kg`) |

### B. Static Draft, Freeboard, Immersion Stiffness (`TPC`) & Metacentric Stability (`Seawater 1025 kg/m³`, `KG = 75 mm`)

| Total Buoy Mass | Original Draft / Well Margin (`85 mm`) / `GM` / Reserve | **With `35 mm` Foam: Draft / Well Margin / `A_wp` / `TPC` / `GM` / Reserve** |
| :--- | :--- | :--- |
| `5.0 kg` *(anchored light)* | `32.0 mm` / `+53.0 mm` / `GM = 421 mm` / `24.43 kg` | **`30.3 mm`** / `+54.7 mm` / `2069 cm²` / `2.12 kg/cm` / `GM = 734 mm` / **`29.24 kg`** |
| `6.0 kg` *(anchored nominal)* | `38.1 mm` / `+46.9 mm` / `1.62 kg/cm` / `GM = 345 mm` / `23.43 kg` | **`35.0 mm`** / **`+50.0 mm`** / `2132 cm²` / **`2.19 kg/cm` (`+35%`)** / **`GM = 641 mm` (`+86%`)** / **`28.24 kg`** |
| `8.0 kg` *(wet sand anchor stowed)* | `50.5 mm` / `+34.5 mm` / `GM = 251 mm` / `21.43 kg` | **`44.1 mm`** / `+40.9 mm` / `2132 cm²` / `2.19 kg/cm` / `GM = 473 mm` / **`26.24 kg`** |
| `10.0 kg` *(heavy payload)* | `62.9 mm` / `+22.1 mm` / `GM = 197 mm` / `19.43 kg` | **`53.3 mm`** / `+31.7 mm` / `2132 cm²` / `2.19 kg/cm` / `GM = 373 mm` / **`24.24 kg`** |

- At nominal `6.0 kg` anchored displacement, freeboard to the top lid skirt (`Z = 194.5 mm`) increases to **`159.5 mm`**, and the static waterline sits **`+50.0 mm`** below the fixed well rim (`Z = 85 mm`) and **`+94.5 mm`** below the sealed `Well_Lid_V2` ceiling (`Z = 129.5 mm`).

### C. Large-Angle Righting Moment `GZ(θ)` (`m = 6.0 kg`, `KG = 75 mm`)

| Heel Angle (`θ`) | `GZ` Orig (`mm`) | Righting Moment Orig (`N·m`) | `GZ` + Foam (`mm`) | **Righting Moment + Foam (`N·m`)** | Gain |
| :---: | :---: | :---: | :---: | :---: | :---: |
| `5°` | `30.1` | `1.77` | `48.4` | **`2.85`** | `+60.9%` |
| `10°` | `59.3` | `3.49` | `86.8` | **`5.11`** | `+46.3%` |
| `15°` | `80.8` | `4.76` | `109.8` | **`6.46`** | `+35.8%` |
| `20°` | `92.6` | `5.45` | `120.4` | **`7.08`** | `+30.0%` |
| `25–30°` *(Peak)* | `98.5 @ 30°` | `5.80 @ 30°` | `123.2 @ 25°` | **`7.25 @ 25°`** | **`+25.0%`** |
| `45°` | `86.8` | `5.11` | `103.8` | **`6.11`** | `+19.6%` |
| `60°` | `63.5` | `3.74` | `74.0` | **`4.35`** | `+16.5%` |

- **Angle of Vanishing Stability (AVS @ `m = 6.0 kg`)**: `95.5°` (`KG = 60 mm` with submerged thruster ballast), `89.3°` (`KG = 75 mm`), `83.6°` (`KG = 90 mm`). Keep the 6S LiPo battery flat on the `Q3` floor (`Z = 3 mm`) and thruster pod submerged below `Q4` (`Z <= 0`) to maximize righting energy and avoid bi-stability past `~90°`.

### D. Rough-Weather Behavior & Mooring Study (`20–30 kt` Wind, `50 cm` Chop, `10 m` Depth)

1. **Aerodynamic Wind Load** (`Cd·A = 0.0754 m²`, `z_CE = 195 mm`, incl. exposed hull+foam, `32.7°` cone, lid, LoRa antenna, `Ø 12 mm` carbon mast, GPS + coaxial anemometer + guard cage):
   - **`20 kt` (`10.3 m/s`)**: `F_wind = 4.9 N` (`0.50 kgf`), `M_wind = 0.88 N·m` → static heel **`~1.5°`**
   - **`25 kt` (`12.9 m/s`)**: `F_wind = 7.6 N` (`0.78 kgf`), `M_wind = 1.37 N·m` → static heel **`~2.4°`**
   - **`30 kt` (`15.4 m/s`)**: `F_wind = 11.0 N` (`1.12 kgf`), `M_wind = 1.97 N·m` → static heel **`~3.5°`**
   - **`35 kt` gust (`18.0 m/s`)**: `F_wind = 15.0 N` (`1.53 kgf`), `M_wind = 2.69 N·m` → static heel **`~4.7°`** (only `37%` of `7.25 N·m` peak righting moment → **zero wind-capsize risk**).
2. **`50 cm` Wind Chop Seakeeping (`H_s = 0.50 m`, `T_w ≈ 2.2–3.0 s`, `λ ≈ 7.5–14 m`, max slope `~9°`, orbital velocity `u_orb ≈ 0.63 m/s`)**:
   - **Natural periods (`m = 6.0 kg` + foam)**: `T_heave ≈ 0.77 s` (`m_added ≈ 26 kg`), `T_roll ≈ 0.99 s` — both well below `T_w` → **non-resonant surface-follower** (rides crests smoothly; foam lower `10 × 10 mm` 45° bevel acts as a spray deflector).
   - **Dynamic roll/pitch**: `±10°–15°` typical (`±18°–22°` on breaking steep crests). Coaxial anemometer (`Z = 605 mm`) sees `~2–3%` cosine attenuation and `±0.35 m/s` (`±0.7 kt`) lateral swing noise, smoothed cleanly by a `3–5 s` rolling average.
3. **Total Horizontal Mooring Demand `F_H` (Wind + Viscous/Chop Wave Drift `~6.8 N` + Current on Hull/Thruster/Line)**:
   - **Weak wind-driven drift (`0.35 m/s ≈ 0.7 kt`)**: `20 kt` → **`13.7 N` (`1.4 kgf`) mean / `24.4 N` (`2.5 kgf`) crest+gust peak**; `30 kt` → **`19.8 N` (`2.0 kgf`) mean / `33.2 N` (`3.4 kgf`) peak**.
   - **Strong estuary/tidal current (`0.75 m/s ≈ 1.5 kt`)**: `20 kt` → **`20.9 N` (`2.1 kgf`) mean / `36.8 N` (`3.8 kgf`) peak**; `30 kt` → **`27.0 N` (`2.8 kgf`) mean / `45.6 N` (`4.6 kgf`) peak**.
   - **Central fairlead `(0, 0, 0)` effect**: Zero bow-diving pitch moment; peak vertical pull `F_V = 1.0–2.1 kgf` adds only `+5..10 mm` dynamic draft (`T ≈ 40–45 mm`, still `+40–45 mm` below the `85 mm` well rim).
4. **CRITICAL MOORING FINDING AT `10 m` DEPTH (`d_crest = 10.25 m`) — Bottleneck is Anchor Holding + Scope**:
   - With `20 m` of `Ø 2.0 mm` line: **Scope = `2.0:1`**, line angle **`β = 30.8°`**, upward pull on anchor **`F_V = 0.60 × F_H`**, watch radius `17.3 m`.
   - The smooth cylindrical `Sand_Anchor_3D` (`~1.0 kg` / `10 N` submerged deadweight, `μ ≈ 0.65`) holds only **`4.7 N` (`0.48 kgf`) at 2:1** and **`5.4 N` (`0.55 kgf`) at 3.5:1** — **`3×–8×` below `20–30 kt` demand and WILL DRAG**.
   - **Recommended Mooring Upgrade for `10 m` Depth @ `20–30 kt`** *(within `Compact_Winch_V2` `~10 kg` haul capacity)*:
     1. **Line**: Spool **`30–35 m` of `Ø 1.5 mm` Dyneema** (`3.0–3.5:1` scope, `β = 16.6°–19.5°`, halves upward anchor lift to `0.30–0.36 × F_H`, watch radius `28.3–33.5 m`).
     2. **Anchor**: Use a **`1.0–1.5 kg` fluked/folding-grapnel steel anchor + `1.0–1.5 m` of `5–6 mm` stainless chain (`~1 kg`)** (`60–100+ N` = `6–10 kgf` holding power in sand, `> 2×` safety margin at `30 kt + 1.5 kt` current, total `~2.0–2.3 kg` submerged haul load).
     3. **Snubber**: Fit a **`1.0–1.5 m` marine elastic bungee snubber** in parallel with a slack Dyneema safety loop to damp wave-crest snap loads.
     4. **Foam Sealing**: Seal cured 1K `Sika Boom P` collar with epoxy + marine topcoat/PU paint to prevent UV degradation and saltwater ingress into open-cut skin pores.
