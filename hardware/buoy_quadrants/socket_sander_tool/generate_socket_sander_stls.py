#!/usr/bin/env python3
"""
Generator for WindDragons Rover Motor Socket Sanding Tool Kit.
Calibrated to 04_Quadrante_Motor in WindDragons_Buoy_Quadrants_V2.fs:
  - Socket bore (botSeat): Ø 60.00 mm x 20.50 mm deep (Z = 0.00..20.50 mm)
  - Standpipe bore (pipeBore): Ø 23.60 mm (Z = 20.50..82.00 mm)
  - Mating cartridge (07_Camisa_Berco_Motor): Ø 58.00 x 20.00 mm base, Ø 23.00 mm sleeve
"""

import math
import os
import struct
import numpy as np

N_SEG = 120  # 20 segments per hexagon flat face (exact multiple of 6)


def make_hex_and_angles(af_mm: float):
    """Return (xh, yh, phi) for a regular hexagon of across-flats width af_mm."""
    r_corner = af_mm / math.sqrt(3.0)
    verts = [
        (r_corner * math.cos(m * math.pi / 3.0), r_corner * math.sin(m * math.pi / 3.0))
        for m in range(6)
    ]
    per_face = N_SEG // 6
    xh = np.empty(N_SEG, dtype=np.float64)
    yh = np.empty(N_SEG, dtype=np.float64)
    phi = np.empty(N_SEG, dtype=np.float64)
    for i in range(N_SEG):
        face = i // per_face
        t = (i % per_face) / float(per_face)
        x0, y0 = verts[face]
        x1, y1 = verts[(face + 1) % 6]
        x = (1.0 - t) * x0 + t * x1
        y = (1.0 - t) * y0 + t * y1
        xh[i] = x
        yh[i] = y
        phi[i] = math.atan2(y, x)
    return xh, yh, phi


def build_closed_loop_tris(rings: np.ndarray) -> np.ndarray:
    """
    Build watertight triangle mesh from a closed loop of M rings, each (N_SEG, 3).
    Returns (T, 3, 3) float32 array.
    """
    M = rings.shape[0]
    tris = np.empty((M * N_SEG * 2, 3, 3), dtype=np.float32)
    idx = 0
    for k in range(M):
        kn = (k + 1) % M
        for i in range(N_SEG):
            in_ = (i + 1) % N_SEG
            p00 = rings[k, i]
            p01 = rings[k, in_]
            p11 = rings[kn, in_]
            p10 = rings[kn, i]
            tris[idx, 0] = p00
            tris[idx, 1] = p01
            tris[idx, 2] = p11
            idx += 1
            tris[idx, 0] = p00
            tris[idx, 1] = p11
            tris[idx, 2] = p10
            idx += 1
    return tris


def make_puck_tris(bore_r: float, hex_af: float) -> np.ndarray:
    """Build sanding puck + pilot guide + flange + captive hex pocket."""
    xh, yh, phi = make_hex_and_angles(hex_af)
    cos_p = np.cos(phi)
    sin_p = np.sin(phi)

    def circle_ring(r: float, z: float) -> np.ndarray:
        ring = np.empty((N_SEG, 3), dtype=np.float64)
        ring[:, 0] = r * cos_p
        ring[:, 1] = r * sin_p
        ring[:, 2] = z
        return ring

    def hex_ring(z: float) -> np.ndarray:
        ring = np.empty((N_SEG, 3), dtype=np.float64)
        ring[:, 0] = xh
        ring[:, 1] = yh
        ring[:, 2] = z
        return ring

    rings = np.stack([
        circle_ring(38.40, 0.00),          # 0: flange bottom chamfer start
        circle_ring(39.00, 0.60),          # 1: flange OD (Ø 78.00 mm)
        circle_ring(39.00, 5.40),          # 2: flange top chamfer start
        circle_ring(38.40, 6.00),          # 3: flange top seat (Z = 6.00 mm)
        circle_ring(29.50, 6.00),          # 4: puck root (Ø 59.00 mm)
        circle_ring(29.50, 27.40),         # 5: puck cylindrical wall
        circle_ring(29.20, 27.70),         # 6: flat sanding face outer edge (Ø 58.40 mm)
        circle_ring(11.50, 27.70),         # 7: pilot guide root (Ø 23.00 mm)
        circle_ring(11.50, 43.70),         # 8: pilot guide cylindrical wall
        circle_ring(9.50, 45.70),          # 9: pilot tip (Ø 19.00 mm, 2 mm x 45 deg chamfer)
        hex_ring(45.70),                   # 10: captive hex pocket opening
        hex_ring(30.00),                   # 11: captive hex pocket floor (15.70 mm deep)
        circle_ring(bore_r, 30.00),        # 12: bolt bore top
        circle_ring(bore_r, 0.50),         # 13: bolt bore bottom chamfer start
        circle_ring(bore_r + 0.50, 0.00),  # 14: elephant's-foot relief chamfer at Z = 0
    ], axis=0)

    return build_closed_loop_tris(rings)


def make_hex_bit_puck_tris(hex_af: float = 6.60, socket_depth: float = 14.00) -> np.ndarray:
    """Build sanding puck driven by a standard 1/4-inch (6.35 mm) hex screwdriver bit."""
    xh, yh, phi = make_hex_and_angles(hex_af)
    cos_p = np.cos(phi)
    sin_p = np.sin(phi)
    entry_scale = (hex_af + 1.20) / hex_af

    def circle_ring(r: float, z: float) -> np.ndarray:
        ring = np.empty((N_SEG, 3), dtype=np.float64)
        ring[:, 0] = r * cos_p
        ring[:, 1] = r * sin_p
        ring[:, 2] = z
        return ring

    def hex_ring(z: float, scale: float = 1.0) -> np.ndarray:
        ring = np.empty((N_SEG, 3), dtype=np.float64)
        ring[:, 0] = xh * scale
        ring[:, 1] = yh * scale
        ring[:, 2] = z
        return ring

    rings = np.stack([
        circle_ring(38.40, 0.00),                     # 0: flange bottom chamfer start
        circle_ring(39.00, 0.60),                     # 1: flange OD (Ø 78.00 mm)
        circle_ring(39.00, 5.40),                     # 2: flange top chamfer start
        circle_ring(38.40, 6.00),                     # 3: flange top seat (Z = 6.00 mm)
        circle_ring(29.50, 6.00),                     # 4: puck root (Ø 59.00 mm)
        circle_ring(29.50, 27.40),                    # 5: puck cylindrical wall
        circle_ring(29.20, 27.70),                    # 6: flat sanding face outer edge (Ø 58.40 mm)
        circle_ring(11.50, 27.70),                    # 7: pilot guide root (Ø 23.00 mm)
        circle_ring(11.50, 43.70),                    # 8: pilot guide cylindrical wall
        circle_ring(9.50, 45.70),                     # 9: pilot tip (Ø 19.00 mm, 2 mm x 45 deg chamfer)
        circle_ring(1.60, 45.70),                     # 10: top vent chamfer outer
        circle_ring(1.20, 45.30),                     # 11: top Ø 2.40 mm air-vent / bit-knockout bore
        circle_ring(1.20, socket_depth + 2.65),       # 12: 45-deg self-supporting roof apex above hex socket
        hex_ring(socket_depth, 1.0),                  # 13: top of 1/4" hex bit socket
        hex_ring(0.60, 1.0),                          # 14: hex socket wall
        hex_ring(0.00, entry_scale),                  # 15: 0.60 mm x 45 deg lead-in / elephant's-foot chamfer
    ], axis=0)

    return build_closed_loop_tris(rings)


def make_annulus_tris(r_out: float, r_in: float, height: float, chamfer: float) -> np.ndarray:
    """Build chamfered flat ring / stencil from 8-ring closed loop."""
    _, _, phi = make_hex_and_angles(10.0)
    cos_p = np.cos(phi)
    sin_p = np.sin(phi)

    def circle_ring(r: float, z: float) -> np.ndarray:
        ring = np.empty((N_SEG, 3), dtype=np.float64)
        ring[:, 0] = r * cos_p
        ring[:, 1] = r * sin_p
        ring[:, 2] = z
        return ring

    profile = [
        (r_out - chamfer, 0.0),
        (r_out, chamfer),
        (r_out, height - chamfer),
        (r_out - chamfer, height),
        (r_in + chamfer, height),
        (r_in, height - chamfer),
        (r_in, chamfer),
        (r_in + chamfer, 0.0),
    ]
    rings = np.stack([circle_ring(r, z) for (r, z) in profile], axis=0)
    return build_closed_loop_tris(rings)


def verify_and_write_stl(filepath: str, tris: np.ndarray, header_text: str):
    """Verify watertightness, outward winding, positive volume, and write binary STL."""
    # Quantize exact float32 coordinates for edge pairing check
    t64 = tris.astype(np.float64)
    v0 = t64[:, 0, :]
    v1 = t64[:, 1, :]
    v2 = t64[:, 2, :]

    # Areas & signed volume
    cross = np.cross(v1 - v0, v2 - v0)
    areas = 0.5 * np.linalg.norm(cross, axis=1)
    min_area = float(np.min(areas))
    signed_vol_mm3 = float(np.sum(np.einsum("ij,ij->i", v0, np.cross(v1, v2))) / 6.0)
    volume_cm3 = signed_vol_mm3 / 1000.0

    # Directed edge manifold check
    edge_counts = {}
    for tri in tris:
        pts = [tuple(tri[0].tolist()), tuple(tri[1].tolist()), tuple(tri[2].tolist())]
        for a, b in ((pts[0], pts[1]), (pts[1], pts[2]), (pts[2], pts[0])):
            edge_counts[(a, b)] = edge_counts.get((a, b), 0) + 1

    open_edges = 0
    non_manifold = 0
    for (a, b), cnt in edge_counts.items():
        if cnt != 1:
            non_manifold += 1
        if edge_counts.get((b, a), 0) != 1:
            open_edges += 1

    flat_pts = tris.reshape(-1, 3)
    bmin = flat_pts.min(axis=0)
    bmax = flat_pts.max(axis=0)
    dims = bmax - bmin

    assert min_area > 0.0, f"{filepath}: degenerate triangle detected (min_area={min_area})"
    assert open_edges == 0, f"{filepath}: open edges detected ({open_edges})"
    assert non_manifold == 0, f"{filepath}: non-manifold edges detected ({non_manifold})"
    assert volume_cm3 > 0.0, f"{filepath}: non-positive volume ({volume_cm3})"

    # Write binary STL
    header_bytes = header_text.encode("ascii", errors="ignore")[:80].ljust(80, b"\x00")
    normals = cross / (2.0 * areas[:, None])
    normals = normals.astype(np.float32)

    with open(filepath, "wb") as f:
        f.write(header_bytes)
        f.write(struct.pack("<I", len(tris)))
        for idx in range(len(tris)):
            f.write(struct.pack("<3f", *normals[idx]))
            f.write(struct.pack("<3f", *tris[idx, 0]))
            f.write(struct.pack("<3f", *tris[idx, 1]))
            f.write(struct.pack("<3f", *tris[idx, 2]))
            f.write(struct.pack("<H", 0))

    print(
        f"OK  {os.path.basename(filepath):28s} | "
        f"tris={len(tris):5d} | "
        f"bbox={dims[0]:6.3f} x {dims[1]:6.3f} x {dims[2]:6.3f} mm | "
        f"vol={volume_cm3:6.2f} cm3 | "
        f"open={open_edges} nonman={non_manifold} min_area={min_area:.4f}"
    )


def main():
    out_dir = os.path.dirname(os.path.abspath(__file__))

    specs = [
        (
            "01_Bolacha_Lixa_M8.stl",
            make_puck_tris(bore_r=4.20, hex_af=13.30),
            "WindDragons Motor Socket Sander Puck M8 (OD58.4 Pilot23.0)",
            (78.000, 78.000, 45.700),
        ),
        (
            "01B_Bolacha_Lixa_M6.stl",
            make_puck_tris(bore_r=3.20, hex_af=10.30),
            "WindDragons Motor Socket Sander Puck M6 (OD58.4 Pilot23.0)",
            (78.000, 78.000, 45.700),
        ),
        (
            "01C_Bolacha_Lixa_BitHex_1_4.stl",
            make_hex_bit_puck_tris(hex_af=6.60, socket_depth=14.00),
            "WindDragons Motor Socket Sander Puck 1/4in Hex Bit (AF6.60)",
            (78.000, 78.000, 45.700),
        ),
        (
            "02_Anel_Batente_2p0mm.stl",
            make_annulus_tris(r_out=42.00, r_in=30.20, height=2.00, chamfer=0.40),
            "WindDragons Socket Sander Stop Ring 2.0mm",
            (84.000, 84.000, 2.000),
        ),
        (
            "03_Anel_Batente_2p5mm.stl",
            make_annulus_tris(r_out=42.00, r_in=30.20, height=2.50, chamfer=0.40),
            "WindDragons Socket Sander Stop Ring 2.5mm",
            (84.000, 84.000, 2.500),
        ),
        (
            "04_Anel_Batente_1p5mm.stl",
            make_annulus_tris(r_out=42.00, r_in=30.20, height=1.50, chamfer=0.40),
            "WindDragons Socket Sander Stop Ring 1.5mm",
            (84.000, 84.000, 1.500),
        ),
        (
            "05_Molde_Corte_Lixa.stl",
            make_annulus_tris(r_out=29.20, r_in=11.90, height=1.60, chamfer=0.20),
            "WindDragons Sandpaper Cutting Template OD58.4 ID23.8",
            (58.400, 58.400, 1.600),
        ),
    ]

    for fname, tris, hdr, exp_dims in specs:
        fpath = os.path.join(out_dir, fname)
        verify_and_write_stl(fpath, tris, hdr)
        pts = tris.reshape(-1, 3)
        dims = pts.max(axis=0) - pts.min(axis=0)
        for ax in range(3):
            assert abs(float(dims[ax]) - exp_dims[ax]) <= 0.001, (
                f"{fname}: axis {ax} expected {exp_dims[ax]:.3f}, got {dims[ax]:.3f}"
            )


if __name__ == "__main__":
    main()
