#!/usr/bin/env python3
"""
Attach 3D STEP models to all components on hardware/dual_esp_carrier/Dual_ESP_Carrier.kicad_pcb,
generate helper 3D STEP models for the plug-in daughterboards (ESP32-C6-DevKitC-1,
SX1278 LoRa 2x4, Quectel LC29H GPS), export Dual_ESP_Carrier.step, and render
4 verification views.
"""

import os
import re
import shutil
import subprocess

KICAD_CLI = "/Applications/KiCad/KiCad.app/Contents/MacOS/kicad-cli"
KICAD_3D_DIR = "/Applications/KiCad/KiCad.app/Contents/SharedSupport/3dmodels"
KICAD_CONFIG_HOME = "/tmp/kicad_render_cfg"

BASE_DIR = os.path.dirname(os.path.abspath(__file__))
V2_3D_DIR = os.path.abspath(os.path.join(BASE_DIR, "..", "dual_esp_carrier_v2", "3dmodels"))
LOCAL_3D_DIR = os.path.join(BASE_DIR, "3dmodels")
PCB_PATH = os.path.join(BASE_DIR, "Dual_ESP_Carrier.kicad_pcb")
STEP_OUT = os.path.join(BASE_DIR, "Dual_ESP_Carrier.step")
TMP_SUB_DIR = "/tmp/dual_esp_v1_submodules"

ENV = dict(os.environ, KICAD_CONFIG_HOME=KICAD_CONFIG_HOME)


def run_kicad(args):
    cmd = [KICAD_CLI] + args
    res = subprocess.run(cmd, env=ENV, capture_output=True, text=True)
    if res.returncode != 0:
        print("STDOUT:", res.stdout)
        print("STDERR:", res.stderr)
        raise RuntimeError(f"kicad-cli failed: {' '.join(cmd)}")
    for line in (res.stdout + "\n" + res.stderr).splitlines():
        if "missing" in line.lower() or "could not" in line.lower() or "failed" in line.lower():
            if "Library/Preferences/kicad" not in line and "Error retrieving source file attributes" not in line:
                print("[kicad-cli]", line)
    return res


def make_sub_pcb(name, width, height, thickness=1.6, footprints_sexp="", chamfer=0.0):
    hw, hh = width / 2.0, height / 2.0
    if chamfer > 0:
        c = chamfer
        pts = [
            (-hw + c, -hh), (hw - c, -hh), (hw, -hh + c),
            (hw, hh - c), (hw - c, hh), (-hw + c, hh),
            (-hw, hh - c), (-hw, -hh + c),
        ]
        edges = "\n".join(
            f'\t(gr_line (start {pts[i][0]:.3f} {pts[i][1]:.3f}) '
            f'(end {pts[(i + 1) % len(pts)][0]:.3f} {pts[(i + 1) % len(pts)][1]:.3f}) '
            f'(stroke (width 0.1) (type solid)) (layer "Edge.Cuts"))'
            for i in range(len(pts))
        )
    else:
        edges = (
            f'\t(gr_rect (start {-hw:.3f} {-hh:.3f}) (end {hw:.3f} {hh:.3f}) '
            f'(stroke (width 0.1) (type solid)) (fill no) (layer "Edge.Cuts"))'
        )
    pcb_txt = f"""(kicad_pcb
\t(version 20260206)
\t(generator "pcbnew")
\t(generator_version "10.0")
\t(general
\t\t(thickness {thickness})
\t\t(legacy_teardrops no)
\t)
\t(paper "A4")
\t(layers
\t\t(0 "F.Cu" signal)
\t\t(2 "B.Cu" signal)
\t\t(25 "Edge.Cuts" user)
\t)
\t(setup
\t\t(pad_to_mask_clearance 0)
\t)
\t(net 0 "")
{edges}
{footprints_sexp}
)
"""
    pcb_file = os.path.join(TMP_SUB_DIR, f"{name}.kicad_pcb")
    step_file = os.path.join(LOCAL_3D_DIR, f"{name}.step")
    with open(pcb_file, "w") as f:
        f.write(pcb_txt)
    run_kicad([
        "pcb", "export", "step",
        "--force", "--subst-models",
        "--user-origin", "0x0mm",
        "-D", f"KICAD10_3DMODEL_DIR={KICAD_3D_DIR}",
        "-D", f"KIPRJMOD={BASE_DIR}",
        "-o", step_file,
        pcb_file,
    ])
    return step_file


def sub_fp(ref, layer, x, y, rot, model_path, off=(0, 0, 0), mrot=(0, 0, 0), scale=(1, 1, 1)):
    return f"""\t(footprint "Sub:Part"
\t\t(layer "{layer}")
\t\t(at {x:.3f} {y:.3f} {rot})
\t\t(property "Reference" "{ref}" (at 0 0 0) (layer "{layer}") (hide yes))
\t\t(model "{model_path}"
\t\t\t(offset (xyz {off[0]:.3f} {off[1]:.3f} {off[2]:.3f}))
\t\t\t(scale (xyz {scale[0]:.3f} {scale[1]:.3f} {scale[2]:.3f}))
\t\t\t(rotate (xyz {mrot[0]} {mrot[1]} {mrot[2]}))
\t\t)
\t)"""


def build_daughterboard_steps():
    os.makedirs(LOCAL_3D_DIR, exist_ok=True)
    os.makedirs(TMP_SUB_DIR, exist_ok=True)
    os.makedirs(KICAD_CONFIG_HOME, exist_ok=True)

    # Copy V2 custom STEP models
    for fname in ("ESP32-C6-LCD-1.47.step", "RKJXV122400R.STEP"):
        src = os.path.join(V2_3D_DIR, fname)
        dst = os.path.join(LOCAL_3D_DIR, fname)
        if not os.path.exists(src):
            raise FileNotFoundError(f"Missing V2 model: {src}")
        shutil.copy2(src, dst)

    # 1. Helper solid blocks for ceramic GPS patch antenna & RF shield can
    patch_pcb = os.path.join(TMP_SUB_DIR, "gps_patch.kicad_pcb")
    patch_step = os.path.join(TMP_SUB_DIR, "gps_patch.step")
    make_sub_pcb("gps_patch_tmp", 25.0, 25.0, thickness=4.0, chamfer=2.0)
    shutil.move(os.path.join(LOCAL_3D_DIR, "gps_patch_tmp.step"), patch_step)

    shield_step = os.path.join(TMP_SUB_DIR, "rf_shield.step")
    make_sub_pcb("rf_shield_tmp", 12.5, 12.5, thickness=2.2, chamfer=0.4)
    shutil.move(os.path.join(LOCAL_3D_DIR, "rf_shield_tmp.step"), shield_step)

    # 2. ESP32-C6-DevKitC-1.step (25.4 x 45.0 mm, dual 1x16 headers at X=+-11.43, Y=-19.05..+19.05)
    # Note: PinHeader_1x16 spans Y=[-39.37, +1.27] around pin 1 at (0,0).
    # On B.Cu, +Y_model = +Y_pcb, so -Y_model = -Y_pcb.
    # Thus at B.Cu footprint at Y=+19.05 with mrot=(0,0,0), pins go from Y=+19.05 to Y=-19.05!
    dk_fps = "\n".join([
        sub_fp("U1", "F.Cu", 0.0, -9.8, 0,
               "${KICAD10_3DMODEL_DIR}/RF_Module.3dshapes/ESP32-S3-WROOM-1.step"),
        sub_fp("J_USB1", "F.Cu", -5.5, 19.2, 0,
               "${KICAD10_3DMODEL_DIR}/Connector_USB.3dshapes/USB_C_Receptacle_GCT_USB4105-xx-A_16P_TopMnt_Horizontal.step"),
        sub_fp("J_USB2", "F.Cu", 5.5, 19.2, 0,
               "${KICAD10_3DMODEL_DIR}/Connector_USB.3dshapes/USB_C_Receptacle_GCT_USB4105-xx-A_16P_TopMnt_Horizontal.step"),
        sub_fp("U2", "F.Cu", -4.5, 11.0, 0,
               "${KICAD10_3DMODEL_DIR}/Package_DFN_QFN.3dshapes/QFN-24-1EP_4x4mm_P0.5mm_EP2.6x2.6mm.step"),
        sub_fp("U3", "F.Cu", 5.2, 11.0, 90,
               "${KICAD10_3DMODEL_DIR}/Package_TO_SOT_SMD.3dshapes/SOT-223.step"),
        sub_fp("SW_RST", "F.Cu", -6.2, 5.5, 0,
               "${KICAD10_3DMODEL_DIR}/Button_Switch_SMD.3dshapes/SW_Push_SPST_NO_Alps_SKRK.step"),
        sub_fp("SW_BOOT", "F.Cu", 6.2, 5.5, 0,
               "${KICAD10_3DMODEL_DIR}/Button_Switch_SMD.3dshapes/SW_Push_SPST_NO_Alps_SKRK.step"),
        sub_fp("D1", "F.Cu", 0.0, 5.8, 0,
               "${KICAD10_3DMODEL_DIR}/LED_SMD.3dshapes/LED_0805_2012Metric.step"),
        sub_fp("J_HDR_L", "B.Cu", -11.43, 19.05, 0,
               "${KICAD10_3DMODEL_DIR}/Connector_PinHeader_2.54mm.3dshapes/PinHeader_1x16_P2.54mm_Vertical.step"),
        sub_fp("J_HDR_R", "B.Cu", 11.43, 19.05, 0,
               "${KICAD10_3DMODEL_DIR}/Connector_PinHeader_2.54mm.3dshapes/PinHeader_1x16_P2.54mm_Vertical.step"),
    ])
    make_sub_pcb("ESP32-C6-DevKitC-1", 25.4, 45.0, thickness=1.6, footprints_sexp=dk_fps)

    # 3. SX1278_LoRa_2x4.step (18.0 x 19.5 mm, centered at (0,0), 2x4 header at Y=-3.5)
    # PinHeader_2x04 spans X=[-1.27, +3.81], Y=[-8.89, +1.27] -> centered at X=+1.27, Y=-3.81.
    # On B.Cu with rot=-90: let's place header centered at (0, -3.5) via local offset (-1.27, +3.81, 0)
    # and rotate (0, 0, 90) so the 4x2 pins span X=[-3.81..+3.81], Y=[-4.77..-2.23]!
    lora_fps = "\n".join([
        sub_fp("SHIELD", "F.Cu", 0.0, 1.8, 0, shield_step),
        sub_fp("J_ANT", "F.Cu", 0.0, -7.2, 0,
               "${KICAD10_3DMODEL_DIR}/Connector_Coaxial.3dshapes/U.FL_Hirose_U.FL-R-SMT-1_Vertical.step"),
        sub_fp("C1", "F.Cu", -6.8, -6.5, 90,
               "${KICAD10_3DMODEL_DIR}/Capacitor_SMD.3dshapes/C_0805_2012Metric.step"),
        sub_fp("R1", "F.Cu", 6.8, -6.5, 90,
               "${KICAD10_3DMODEL_DIR}/Resistor_SMD.3dshapes/R_0805_2012Metric.step"),
        sub_fp("J_HDR", "B.Cu", 0.0, -3.5, 0,
               "${KICAD10_3DMODEL_DIR}/Connector_PinHeader_2.54mm.3dshapes/PinHeader_2x04_P2.54mm_Vertical.step",
               off=(3.81, -1.27, 0.0), mrot=(0, 0, 90)),
    ])
    make_sub_pcb("SX1278_LoRa_2x4", 18.0, 19.5, thickness=1.6, footprints_sexp=lora_fps)

    # 4. Quectel_LC29H_GPS.step (26.2 x 30.1 mm, patch antenna 25x25 at Y=+2.2, 1x07 header at Y=-10.5)
    # PinHeader_1x07 spans Y=[-16.51, +1.27]. On B.Cu with mrot=(0,0,-90), pins extend along +X.
    # With pin 1 at X=-7.62, the 7 pins cover X=[-7.62 .. +7.62] cleanly!
    gps_fps = "\n".join([
        sub_fp("ANT", "F.Cu", 0.0, 2.2, 0, patch_step),
        sub_fp("D_PPS", "F.Cu", -9.5, -12.5, 0,
               "${KICAD10_3DMODEL_DIR}/LED_SMD.3dshapes/LED_0805_2012Metric.step"),
        sub_fp("R_PPS", "F.Cu", -6.5, -12.5, 0,
               "${KICAD10_3DMODEL_DIR}/Resistor_SMD.3dshapes/R_0805_2012Metric.step"),
        sub_fp("J_ANT", "F.Cu", 10.2, -12.2, 0,
               "${KICAD10_3DMODEL_DIR}/Connector_Coaxial.3dshapes/U.FL_Hirose_U.FL-R-SMT-1_Vertical.step"),
        sub_fp("J_HDR", "B.Cu", -7.62, -10.5, 0,
               "${KICAD10_3DMODEL_DIR}/Connector_PinHeader_2.54mm.3dshapes/PinHeader_1x07_P2.54mm_Vertical.step",
               off=(0.0, 0.0, 0.0), mrot=(0, 0, -90)),
    ])
    make_sub_pcb("Quectel_LC29H_GPS", 26.2, 30.1, thickness=1.6, footprints_sexp=gps_fps)
    print("Generated daughterboard STEP models in:", LOCAL_3D_DIR)


def fmt_model(path, offset=(0, 0, 0), scale=(1, 1, 1), rotate=(0, 0, 0)):
    ox, oy, oz = offset
    sx, sy, sz = scale
    rx, ry, rz = rotate
    return (
        f'\t\t(model "{path}"\n'
        f'\t\t\t(offset (xyz {ox:.4f} {oy:.4f} {oz:.4f}))\n'
        f'\t\t\t(scale (xyz {sx:.4f} {sy:.4f} {sz:.4f}))\n'
        f'\t\t\t(rotate (xyz {rx} {ry} {rz}))\n'
        f'\t\t)\n'
    )


def get_models_for_ref(ref):
    K3D = "${KICAD10_3DMODEL_DIR}"
    KMOD = "${KIPRJMOD}/3dmodels"

    if ref == "J1":
        return (
            fmt_model(f"{K3D}/Connector_PinSocket_2.54mm.3dshapes/PinSocket_1x09_P2.54mm_Vertical.step",
                      offset=(0, 0, 0), rotate=(0, 0, -90))
            + fmt_model(f"{K3D}/Connector_PinHeader_2.54mm.3dshapes/PinHeader_1x09_P2.54mm_Vertical.step",
                        offset=(0, 0, 9.90), scale=(1, 1, 0.55), rotate=(180, 0, 90))
            + fmt_model(f"{KMOD}/ESP32-C6-LCD-1.47.step",
                        offset=(12.45, -8.89, 13.55), rotate=(0, 0, -90))
        )
    if ref == "J2":
        return (
            fmt_model(f"{K3D}/Connector_PinSocket_2.54mm.3dshapes/PinSocket_1x09_P2.54mm_Vertical.step",
                      offset=(0, 0, 0), rotate=(0, 0, -90))
            + fmt_model(f"{K3D}/Connector_PinHeader_2.54mm.3dshapes/PinHeader_1x09_P2.54mm_Vertical.step",
                        offset=(0, 0, 9.90), scale=(1, 1, 0.55), rotate=(180, 0, 90))
        )
    if ref == "JOY1":
        return fmt_model(f"{KMOD}/RKJXV122400R.STEP", offset=(0, 0, 0), rotate=(0, 0, 180))
    if ref in {"SW1", "SW2", "SW3", "SW4"}:
        return fmt_model(f"{K3D}/Button_Switch_SMD.3dshapes/SW_Push_SPST_NO_Alps_SKRK.step")
    if ref in {"ESC", "RUD", "WIN", "RCK", "STRB", "J_BATT", "HALL"}:
        return fmt_model(f"{K3D}/Connector_PinHeader_2.54mm.3dshapes/PinHeader_1x03_P2.54mm_Vertical.step")
    if ref in {"J_WATER", "J_LIMIT", "J_PWR_ESP", "J_PWR_SRV"}:
        return fmt_model(f"{K3D}/Connector_PinHeader_2.54mm.3dshapes/PinHeader_1x02_P2.54mm_Vertical.step")
    if ref == "J_EXP":
        return fmt_model(f"{K3D}/Connector_PinHeader_2.54mm.3dshapes/PinHeader_2x03_P2.54mm_Vertical.step")
    if ref == "J_HALL":
        return fmt_model(f"{K3D}/Connector_PinHeader_2.54mm.3dshapes/PinHeader_1x03_P2.54mm_Vertical.step",
                         offset=(-2.54, 0, 0), rotate=(0, 0, -90))
    if ref == "U_HALL":
        return fmt_model(f"{K3D}/Package_TO_SOT_SMD.3dshapes/SOT-23.step")
    if ref == "C_HALL":
        return fmt_model(f"{K3D}/Capacitor_SMD.3dshapes/C_0805_2012Metric.step")

    # Back-side daughterboard sockets & plug-in modules
    if ref == "J_DK_L":
        return fmt_model(f"{K3D}/Connector_PinSocket_2.54mm.3dshapes/PinSocket_1x16_P2.54mm_Vertical.step",
                         offset=(0, 0, 0), rotate=(0, 0, 180))
    if ref == "J_DK_R":
        # J_DK_R at (35.5, 52.25), J_DK_L at (58.36, 52.25).
        # On B.Cu, +Y_model = +Y_pcb, so PinSocket_1x16 (-Y_model) needs rotate=(0, 0, 180) to run downward Y=52.25..90.35.
        # ESP32-C6-DevKitC-1.step is rotated (0, 0, 180) so USB-C ports face the USB-UART bottom edge (Y~89)
        # and the WROOM-1 antenna faces the top edge (Y~50).
        return (
            fmt_model(f"{K3D}/Connector_PinSocket_2.54mm.3dshapes/PinSocket_1x16_P2.54mm_Vertical.step",
                      offset=(0, 0, 0), rotate=(0, 0, 180))
            + fmt_model(f"{KMOD}/ESP32-C6-DevKitC-1.step",
                        offset=(11.43, 19.05, 8.50), rotate=(0, 0, 180))
        )
    if ref == "J3":
        # J3 at (86.0, 71.96, -90) on B.Cu: pad center is (+1.27, +3.81) in J3 local coords.
        # SX1278_LoRa_2x4.step has J_HDR at Y_step=+3.50; rotating (0, 0, -90) maps +Y_step to -X_loc,
        # placing J_HDR at X_loc = 4.77 - 3.50 = +1.27 and centering the module in the B.SilkS box (73.5,66.96)-(91.5,86.5).
        return (
            fmt_model(f"{K3D}/Connector_PinSocket_2.54mm.3dshapes/PinSocket_2x04_P2.54mm_Vertical.step",
                      offset=(0, 0, 0), rotate=(0, 0, 180))
            + fmt_model(f"{KMOD}/SX1278_LoRa_2x4.step",
                        offset=(4.77, 3.81, 8.50), rotate=(0, 0, -90))
        )
    if ref == "J6":
        # J6 at (11.88, 12.5, 0) on B.Cu: pads span X_loc=[0..+15.24] (center +7.62, 0).
        # Quectel_LC29H_GPS.step has J_HDR at Y_step=+10.50; rotating (0, 0, 180) maps +Y_step to -Y_loc,
        # placing J_HDR at Y_loc = 10.50 - 10.50 = 0.00 (Y_pcb=12.50) and body over Y_pcb=[7.95..38.05].
        return (
            fmt_model(f"{K3D}/Connector_PinSocket_2.54mm.3dshapes/PinSocket_1x07_P2.54mm_Vertical.step",
                      offset=(0, 0, 0), rotate=(0, 0, -90))
            + fmt_model(f"{KMOD}/Quectel_LC29H_GPS.step",
                        offset=(7.62, 10.50, 8.50), rotate=(0, 0, 180))
        )
    return ""


def attach_models_to_pcb():
    with open(PCB_PATH, "r") as f:
        txt = f.read()

    # Split into header + top-level blocks starting with '\n\t(footprint '
    parts = txt.split("\n\t(footprint ")
    out_parts = [parts[0]]
    attached = 0

    for blk in parts[1:]:
        # Remove any existing (model ...) blocks inside this footprint cleanly
        blk_clean = re.sub(r'\n?\t\t\(model\s+"[^"]+".*?\n\t\t\)', "", blk, flags=re.S)
        ref_m = re.search(r'\(property "Reference" "([^"]*)"', blk_clean)
        ref = ref_m.group(1) if ref_m else ""
        models_str = get_models_for_ref(ref)
        if models_str:
            # Find the closing '\t)' of this footprint block (may be followed by other non-footprint blocks at EOF)
            idx = blk_clean.find("\n\t)\n")
            if idx == -1:
                idx = blk_clean.rfind("\n\t)")
            if idx == -1:
                raise RuntimeError(f"Could not find closing paren for footprint {ref}")
            blk_clean = blk_clean[:idx] + "\n" + models_str.rstrip("\n") + blk_clean[idx:]
            attached += 1
        out_parts.append(blk_clean)

    new_txt = "\n\t(footprint ".join(out_parts)
    with open(PCB_PATH, "w") as f:
        f.write(new_txt)
    print(f"Attached 3D models to {attached} footprints in {PCB_PATH}")


def export_step_and_renders():
    run_kicad([
        "pcb", "export", "step",
        "--force", "--subst-models",
        "-D", f"KICAD10_3DMODEL_DIR={KICAD_3D_DIR}",
        "-D", f"KIPRJMOD={BASE_DIR}",
        "-o", STEP_OUT,
        PCB_PATH,
    ])
    size_mb = os.path.getsize(STEP_OUT) / (1024 * 1024)
    print(f"Exported STEP: {STEP_OUT} ({size_mb:.2f} MB)")

    renders = [
        ("Dual_ESP_Carrier_3d_top.png", ["--side", "top", "--width", "2000", "--height", "2000", "--zoom", "0.95"]),
        ("Dual_ESP_Carrier_3d_bottom.png", ["--side", "bottom", "--width", "2000", "--height", "2000", "--zoom", "0.95"]),
        ("Dual_ESP_Carrier_3d_iso_top.png", ["--perspective", "--rotate", "-50,0,25", "--width", "2000", "--height", "1600", "--zoom", "0.80"]),
        ("Dual_ESP_Carrier_3d_iso_bottom.png", ["--perspective", "--side", "bottom", "--rotate", "-50,0,25", "--width", "2000", "--height", "1600", "--zoom", "0.80"]),
    ]
    for fname, extra in renders:
        out_png = os.path.join(BASE_DIR, fname)
        run_kicad([
            "pcb", "render", PCB_PATH,
            "-o", out_png,
            "--quality", "high", "--preset", "follow_pcb_editor",
            "-D", f"KICAD10_3DMODEL_DIR={KICAD_3D_DIR}",
            "-D", f"KIPRJMOD={BASE_DIR}",
        ] + extra)
        print(f"Rendered: {out_png}")


def main():
    build_daughterboard_steps()
    attach_models_to_pcb()
    export_step_and_renders()


if __name__ == "__main__":
    main()
