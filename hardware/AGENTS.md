# Hardware & KiCad Routing Rules

Consult `../.agents/rules/kicad_standards.md`, `../HARDWARE_PINOUT_MEMORY.md`, and `./CAD_MEMORY.md` before modifying any PCB, schematic, Onshape model, or hardware generator script in `hardware/`.

## Mandatory PCB Routing & Layout Guidelines

1. **Sem pistas a 90° (No 90° Trace Bends — Mandatory 45° Miters, Including Across Vias):**
   - Never route PCB trace corners at 90° (or acute angles `< 90°`).
   - All directional changes on the same copper layer must use **45° chamfered/mitered bends** (`135°` interior angle), both in manual KiCad edits and automated generator scripts (`make_route` must automatically chamfer orthogonal corners at 45°). Avoid mid-trace T-junctions without a pad or via.
   - **Across 2-way via transitions (`F.Cu` <-> `B.Cu`)**: every 2-branch via transition between horizontal `F.Cu` and vertical `B.Cu` must include a 45° chamfered segment so the 2D projected interior angle across the via is `>= 135°` (never `90°`), and 3-branch T-tap vias on straight buses must never form acute angles (`< 90°`).

2. **Sem circuitos de sinal fechados em loop (No Closed Signal Loops):**
   - Never create closed loops/rings in signal nets (no redundant parallel paths across `F.Cu`/`B.Cu` and no duplicate overlapping trace segments).
   - Every signal net must form a strict acyclic tree / daisy-chain (`edges = nodes - 1`) to avoid EMI loop antennas and inductive coupling.

3. **Pistas Top (`F.Cu`) Horizontais:**
   - Route main traces and buses on the **Top (`F.Cu`)** layer **horizontally (X-axis)** with 45° miters; allow only short local fanouts from SMD pads to their via or adjacent pad.

4. **Pistas Bottom (`B.Cu`) Verticais:**
   - Route main traces and buses on the **Bottom (`B.Cu`)** layer **vertically (Y-axis)** with 45° miters.
   - Use vias between `F.Cu` (horizontal) and `B.Cu` (vertical) for long X ↔ Y direction transitions so perpendicular buses do not block channels or split the `GND` pours.

## Mandatory JLCPCB / JLCONE DFM Guidelines

Design every PCB so it passes JLCONE / JLCPCB DFM on the first export with `0` DANGER items:

1. **Soldermask Bridge (`pad_to_mask_clearance` & Fine-Pitch Pads):**
   - Set `(pad_to_mask_clearance 0)` in board `(setup ...)` so KiCad does not erode fine-pitch solder mask webs.
   - On `0.50 mm` pitch packages (MSOP-10, QFN, USB-C), keep pad width `<= 0.30 mm` (`0.25–0.30 mm`) to preserve a `>= 0.20 mm` copper gap and solder mask web (`> 0.10 mm` Danger, `>= 0.15 mm` Good).

2. **Via / THT Annular Ring & Drill Floors:**
   - Use `drill >= 0.30 mm` on all vias (JLCPCB free standard tier; `0.15 mm` hard floor).
   - Enforce **`size >= drill + 0.25 mm`** on every via (minimum **`0.125 mm`** annular ring, e.g., `0.55 / 0.30 mm` minimum via; never `0.50 / 0.30 mm`, which flags `0.10 mm` Danger in JLCONE). Enforce this inside `make_via()`.
   - Enable via tenting on both sides: `(tenting (front yes) (back yes))`.
   - Maintain `>= 0.15 mm` minor-axis annular ring on THT pads (`0.13 mm` hard minimum).

3. **No Via-in-Pad & Via/Pad Clearances:**
   - Keep vias clear of all SMD and THT pads **and other vias** by **`>= 0.16 mm`** copper-to-copper (including same-net pads and same-net vias on both `F.Cu` and `B.Cu`, preventing JLCDFM `Pad spacing` slivers) and **`>= 0.25 mm`** drill-to-drill, both in manual routing and in via chamferers (`_candidate_via_ok`, checked automatically by `audit_dfm.py`). The sole allowed exception for via-in-pad is intentional thermal `GND` vias centered inside exposed QFN/WROOM EPADs (`>= 2.0 x 2.0 mm`).
   - Maintain `>= 0.15 mm` copper spacing between diff-net or adjacent component pads (`<= 0.10 mm` triggers JLCONE Danger).

4. **Plated / Non-Plated Slots (`Slot width check`):**
   - Size all plated oval slots (e.g., `J_USBC:SH`) to **`>= 0.65 mm`** width (never `0.60 mm`, which fails JLCONE `< 0.61 mm` Danger), with pad dimensions preserving `>= 0.20 mm` annular ring.
   - Non-plated slots must be `>= 1.00 mm` wide.

5. **Hole-to-Hole, Trace Geometry & Board Edge:**
   - Hole-to-hole edge gap: `>= 0.25 mm` same-net / NPTH-to-NPTH, `>= 0.45 mm` recommended across different electrical nets (`>= 0.25 mm` hard floor).
   - Signal traces: `>= 0.20 mm` preferred (`>= 0.15 mm` design min, `0.127 mm` fab floor) with `>= 0.15 mm` diff-net clearance (`0.127 mm` fab floor).
   - Keep vias and tracks `>= 0.35 mm` from `Edge.Cuts` (`0.30 mm` fab floor).

6. **THT-to-SMD Spacing (`tht to smd`):**
   - For **Top-Side SMD reflow + manual/separate THT headers**, keep inter-component THT-to-SMD copper spacing `>= 1.00 mm` (`< 0.50 mm` Danger); JLCONE's `2.03 mm` limit applies only to wave-soldering fixtures.
   - For wave-soldered assemblies, enforce `>= 2.03 mm` (`>= 3.05 mm` Good).

## Mandatory KiCad 10 Upgrade & Audit Workflow

After generating or modifying any `.kicad_pcb` or `.kicad_sch` file, always run KiCad 10 CLI upgrade, DRC with zone refill, and the standalone DFM audit (requiring `0` DANGER items before exporting Gerbers / JLCPCB One packages):
```bash
/Applications/KiCad/KiCad.app/Contents/MacOS/kicad-cli pcb upgrade --force <path_to_pcb>
/Applications/KiCad/KiCad.app/Contents/MacOS/kicad-cli pcb drc --refill-zones --save-board -o drc_report.txt <path_to_pcb>
python3 hardware/audit_dfm.py <path_to_pcb>
```
