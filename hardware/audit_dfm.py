#!/usr/bin/env python3
"""
Standalone JLCPCB / JLCONE DFM Audit Script for KiCad 8/9/10 PCB files (.kicad_pcb).

Zero external dependencies (pure Python 3 stdlib). Parses the KiCad S-expression tree
directly and validates manufacturability rules matching JLCONE DFM checks:
  1. slot_width         - Plated/non-plated oval slot widths (JLCPCB >= 0.65 / 1.00 mm)
  2. annular_ring       - Via & THT annular rings and minimum drill diameters
  3. soldermask_bridge  - Global mask clearance & adjacent soldermask webs (>= 0.15 mm)
  4. via_to_pad         - Via copper/drill proximity to SMD/THT pads (excl. EPAD thermals)
  5. pad_spacing        - Same-layer pad-to-pad copper clearances (F.Cu / B.Cu)
  6. hole_to_hole       - Drill edge-to-edge clearances across all vias and THT/NPTH holes
  7. trace_geometry     - Minimum track widths & diff-net copper clearances (F.Cu / B.Cu)
  8. edge_clearance     - Copper (via/track) distance to Edge.Cuts outlines & cutouts
  9. tht_to_smd         - Inter-component THT-to-SMD clearances (smd-reflow vs wave mode)
 10. setup_and_format   - Native KiCad 10 layer format & via tenting configuration
"""

from __future__ import annotations

import argparse
import json
import math
import os
import sys
from collections import defaultdict
from dataclasses import dataclass, field
from typing import Any


class QStr(str):
    """Distinguishes quoted string literals from unquoted atoms in S-expressions."""


# JLCPCB / JLCONE DFM Limits (mm)
LIMITS = {
    "slot_pth_danger": 0.61,
    "slot_pth_good": 0.81,
    "slot_npth_danger": 1.00,
    "via_ar_danger": 0.10,
    "via_ar_target": 0.125,
    "via_ar_jlcone_warn": 0.15,
    "tht_ar_danger": 0.13,
    "tht_ar_good": 0.15,
    "drill_min_danger": 0.15,
    "drill_min_free": 0.30,
    "mask_bridge_danger": 0.10,
    "mask_bridge_good": 0.15,
    "via_pad_same_danger": 0.10,
    "via_pad_good": 0.15,
    "via_pad_drill_danger": 0.25,
    "pad_spacing_danger": 0.10,
    "pad_spacing_good": 0.15,
    "hole_to_hole_danger": 0.25,
    "hole_to_hole_diff_warn": 0.45,
    "trace_width_danger": 0.127,
    "trace_width_good": 0.15,
    "trace_clear_danger": 0.127,
    "trace_clear_good": 0.15,
    "edge_clear_danger": 0.30,
    "edge_clear_good": 0.35,
    "tht_smd_reflow_danger": 0.50,
    "tht_smd_reflow_warn": 1.00,
    "tht_smd_wave_danger": 2.03,
    "tht_smd_wave_warn": 3.05,
}
EPS = 1e-4


@dataclass
class Pad:
    ref: str
    num: str
    ptype: str
    shape: str
    x: float
    y: float
    sx: float
    sy: float
    angle_deg: float
    bw: float
    bh: float
    drill_x: float
    drill_y: float
    is_oval_drill: bool
    mask_margin: float
    net: str
    has_f_cu: bool
    has_b_cu: bool
    has_f_mask: bool
    has_b_mask: bool
    is_epad: bool = False


@dataclass
class Via:
    x: float
    y: float
    size: float
    drill: float
    net: str
    has_f_cu: bool
    has_b_cu: bool


@dataclass
class Segment:
    x1: float
    y1: float
    x2: float
    y2: float
    width: float
    layer: str
    net: str


@dataclass
class EdgeSeg:
    x1: float
    y1: float
    x2: float
    y2: float


@dataclass
class PCBData:
    path: str
    version: int = 0
    is_kicad10: bool = False
    pad_to_mask_clearance: float = 0.0
    tenting_front: bool = False
    tenting_back: bool = False
    footprint_count: int = 0
    pads: list[Pad] = field(default_factory=list)
    vias: list[Via] = field(default_factory=list)
    segments: list[Segment] = field(default_factory=list)
    edge_cuts: list[EdgeSeg] = field(default_factory=list)


# ---------------------------------------------------------------------------
# S-expression parser & KiCad PCB extractor
# ---------------------------------------------------------------------------

def parse_sexp(text: str) -> list[Any]:
    """Iterative stack-based S-expression parser preserving quoted strings via QStr."""
    stack: list[list[Any]] = []
    root: list[Any] = []
    i = 0
    n = len(text)
    while i < n:
        ch = text[i]
        if ch <= " ":
            i += 1
        elif ch == "(":
            lst: list[Any] = []
            if stack:
                stack[-1].append(lst)
            else:
                root = lst
            stack.append(lst)
            i += 1
        elif ch == ")":
            if stack:
                stack.pop()
            i += 1
        elif ch == '"':
            i += 1
            start = i
            buf: list[str] = []
            while i < n:
                c = text[i]
                if c == "\\":
                    if i > start:
                        buf.append(text[start:i])
                    i += 1
                    if i < n:
                        esc = text[i]
                        buf.append("\n" if esc == "n" else ("\t" if esc == "t" else esc))
                        i += 1
                        start = i
                elif c == '"':
                    if i > start:
                        buf.append(text[start:i])
                    i += 1
                    break
                else:
                    i += 1
            if stack:
                stack[-1].append(QStr("".join(buf)))
        else:
            start = i
            while i < n and text[i] > " " and text[i] not in '()"':
                i += 1
            if stack:
                stack[-1].append(text[start:i])
    return root


def _find_child(node: list[Any], tag: str) -> list[Any] | None:
    for item in node[1:]:
        if isinstance(item, list) and item and item[0] == tag:
            return item
    return None


def _parse_net_name(node: list[Any], net_map: dict[str, str]) -> str:
    net_node = _find_child(node, "net")
    if not net_node:
        return ""
    if len(net_node) >= 3:
        return str(net_node[2])
    if len(net_node) == 2:
        tok = net_node[1]
        if not isinstance(tok, QStr) and tok in net_map:
            return net_map[tok]
        return str(tok)
    return ""


def _parse_xy_opt_rot(node: list[Any] | None) -> tuple[float, float, float]:
    if not node or len(node) < 3:
        return 0.0, 0.0, 0.0
    x = float(node[1])
    y = float(node[2])
    rot = float(node[3]) if len(node) >= 4 else 0.0
    return x, y, rot


def _transform_pt(fx: float, fy: float, frot_deg: float, lx: float, ly: float) -> tuple[float, float]:
    if frot_deg == 0.0:
        return fx + lx, fy + ly
    rad = math.radians(frot_deg)
    c, s = math.cos(rad), math.sin(rad)
    return fx + lx * c + ly * s, fy - lx * s + ly * c


def _arc_to_segments(sx: float, sy: float, mx: float, my: float, ex: float, ey: float, steps: int = 12) -> list[EdgeSeg]:
    """Approximate a 3-point KiCad arc with chord segments."""
    d = 2.0 * (sx * (my - ey) + mx * (ey - sy) + ex * (sy - my))
    if abs(d) < 1e-9:
        return [EdgeSeg(sx, sy, ex, ey)]
    s2 = sx * sx + sy * sy
    m2 = mx * mx + my * my
    e2 = ex * ex + ey * ey
    cx = (s2 * (my - ey) + m2 * (ey - sy) + e2 * (sy - my)) / d
    cy = (s2 * (ex - mx) + m2 * (sx - ex) + e2 * (mx - sx)) / d
    r = math.hypot(sx - cx, sy - cy)
    a0 = math.atan2(sy - cy, sx - cx)
    am = math.atan2(my - cy, mx - cx)
    a1 = math.atan2(ey - cy, ex - cx)

    def norm_pos(a: float) -> float:
        while a < 0:
            a += 2.0 * math.pi
        while a >= 2.0 * math.pi:
            a -= 2.0 * math.pi
        return a

    span_ccw = norm_pos(a1 - a0)
    mid_ccw = norm_pos(am - a0)
    if mid_ccw <= span_ccw:
        sweep = span_ccw
    else:
        sweep = span_ccw - 2.0 * math.pi

    segs: list[EdgeSeg] = []
    px, py = sx, sy
    for k in range(1, steps + 1):
        ang = a0 + sweep * (k / steps)
        nx = cx + r * math.cos(ang)
        ny = cy + r * math.sin(ang)
        segs.append(EdgeSeg(px, py, nx, ny))
        px, py = nx, ny
    return segs


def _extract_edge_cuts(node: list[Any], fx: float = 0.0, fy: float = 0.0, frot: float = 0.0) -> list[EdgeSeg]:
    tag = node[0]
    layer_node = _find_child(node, "layer")
    if not layer_node or len(layer_node) < 2 or str(layer_node[1]) != "Edge.Cuts":
        return []

    def xform(x: float, y: float) -> tuple[float, float]:
        return _transform_pt(fx, fy, frot, x, y) if (fx or fy or frot) else (x, y)

    if tag in ("gr_line", "fp_line"):
        s = _find_child(node, "start")
        e = _find_child(node, "end")
        if s and e:
            x1, y1 = xform(float(s[1]), float(s[2]))
            x2, y2 = xform(float(e[1]), float(e[2]))
            return [EdgeSeg(x1, y1, x2, y2)]
    elif tag in ("gr_rect", "fp_rect"):
        s = _find_child(node, "start")
        e = _find_child(node, "end")
        if s and e:
            c0 = xform(float(s[1]), float(s[2]))
            c1 = xform(float(e[1]), float(s[2]))
            c2 = xform(float(e[1]), float(e[2]))
            c3 = xform(float(s[1]), float(e[2]))
            return [EdgeSeg(*c0, *c1), EdgeSeg(*c1, *c2), EdgeSeg(*c2, *c3), EdgeSeg(*c3, *c0)]
    elif tag in ("gr_poly", "fp_poly"):
        pts_node = _find_child(node, "pts")
        if pts_node:
            pts = [xform(float(p[1]), float(p[2])) for p in pts_node[1:] if isinstance(p, list) and p[0] == "xy"]
            if len(pts) >= 2:
                return [EdgeSeg(*pts[i], *pts[(i + 1) % len(pts)]) for i in range(len(pts))]
    elif tag in ("gr_arc", "fp_arc"):
        s = _find_child(node, "start")
        m = _find_child(node, "mid")
        e = _find_child(node, "end")
        if s and m and e:
            x1, y1 = xform(float(s[1]), float(s[2]))
            xm, ym = xform(float(m[1]), float(m[2]))
            x2, y2 = xform(float(e[1]), float(e[2]))
            return _arc_to_segments(x1, y1, xm, ym, x2, y2)
    return []


def _expand_layers(tokens: list[Any]) -> tuple[bool, bool, bool, bool]:
    has_f_cu = has_b_cu = has_f_mask = has_b_mask = False
    for tok in tokens:
        s = str(tok)
        if s in ("*.Cu", "F&B.Cu"):
            has_f_cu = has_b_cu = True
        elif s == "F.Cu":
            has_f_cu = True
        elif s == "B.Cu":
            has_b_cu = True
        elif s == "*.Mask":
            has_f_mask = has_b_mask = True
        elif s == "F.Mask":
            has_f_mask = True
        elif s == "B.Mask":
            has_b_mask = True
    return has_f_cu, has_b_cu, has_f_mask, has_b_mask


def extract_pcb_data(pcb_path: str) -> PCBData:
    """Parse a KiCad 8/9/10 `.kicad_pcb` file into normalized DFM geometry objects."""
    with open(pcb_path, "r", encoding="utf-8") as f:
        root = parse_sexp(f.read())

    if not root or root[0] != "kicad_pcb":
        raise ValueError(f"Not a valid .kicad_pcb file: {pcb_path}")

    pcb = PCBData(path=pcb_path)
    net_map: dict[str, str] = {}

    for item in root[1:]:
        if not isinstance(item, list) or not item:
            continue
        tag = item[0]

        if tag == "version" and len(item) >= 2:
            pcb.version = int(float(item[1]))
            if pcb.version >= 20260101:
                pcb.is_kicad10 = True

        elif tag == "layers":
            for lyr in item[1:]:
                if isinstance(lyr, list) and len(lyr) >= 2 and str(lyr[1]) == "F.Cu" and str(lyr[0]) == "0":
                    pcb.is_kicad10 = True

        elif tag == "setup":
            pm = _find_child(item, "pad_to_mask_clearance")
            if pm and len(pm) >= 2:
                pcb.pad_to_mask_clearance = float(pm[1])
            tent = _find_child(item, "tenting")
            if tent:
                fr = _find_child(tent, "front")
                bk = _find_child(tent, "back")
                pcb.tenting_front = bool(fr and len(fr) >= 2 and str(fr[1]) == "yes")
                pcb.tenting_back = bool(bk and len(bk) >= 2 and str(bk[1]) == "yes")

        elif tag == "net" and len(item) >= 3:
            net_map[str(item[1])] = str(item[2])

        elif tag == "via":
            x, y, _ = _parse_xy_opt_rot(_find_child(item, "at"))
            sz = float(_find_child(item, "size")[1])
            dr = float(_find_child(item, "drill")[1])
            ly_node = _find_child(item, "layers")
            has_f_cu, has_b_cu, _, _ = _expand_layers(ly_node[1:] if ly_node else ["*.Cu"])
            pcb.vias.append(Via(x=x, y=y, size=sz, drill=dr, net=_parse_net_name(item, net_map),
                                has_f_cu=has_f_cu, has_b_cu=has_b_cu))

        elif tag == "segment":
            s = _find_child(item, "start")
            e = _find_child(item, "end")
            w = _find_child(item, "width")
            ly = _find_child(item, "layer")
            if s and e and w and ly:
                pcb.segments.append(Segment(
                    x1=float(s[1]), y1=float(s[2]),
                    x2=float(e[1]), y2=float(e[2]),
                    width=float(w[1]), layer=str(ly[1]),
                    net=_parse_net_name(item, net_map),
                ))

        elif tag in ("gr_line", "gr_rect", "gr_poly", "gr_arc"):
            pcb.edge_cuts.extend(_extract_edge_cuts(item))

        elif tag == "footprint":
            pcb.footprint_count += 1
            fx, fy, frot = _parse_xy_opt_rot(_find_child(item, "at"))
            ref = "?"
            fp_mask_margin: float | None = None
            fp_cu_pads: list[Pad] = []

            for sub in item[1:]:
                if not isinstance(sub, list) or not sub:
                    continue
                stag = sub[0]
                if stag == "property" and len(sub) >= 3 and str(sub[1]) == "Reference":
                    ref = str(sub[2])
                elif stag == "fp_text" and len(sub) >= 3 and str(sub[1]) == "reference":
                    ref = str(sub[2])
                elif stag == "solder_mask_margin" and len(sub) >= 2:
                    fp_mask_margin = float(sub[1])
                elif stag in ("fp_line", "fp_rect", "fp_poly", "fp_arc"):
                    pcb.edge_cuts.extend(_extract_edge_cuts(sub, fx, fy, frot))
                elif stag == "pad" and len(sub) >= 4:
                    pnum = str(sub[1])
                    ptype = str(sub[2])
                    pshape = str(sub[3])
                    lx, ly, pad_rot = _parse_xy_opt_rot(_find_child(sub, "at"))
                    wx, wy = _transform_pt(fx, fy, frot, lx, ly)
                    sz_node = _find_child(sub, "size")
                    sx = float(sz_node[1]) if sz_node and len(sz_node) >= 2 else 0.0
                    sy = float(sz_node[2]) if sz_node and len(sz_node) >= 3 else sx

                    ang = pad_rot % 180.0
                    if abs(ang - 90.0) < 1e-4:
                        bw, bh = sy, sx
                    else:
                        bw, bh = sx, sy

                    drill_x = drill_y = 0.0
                    is_oval_drill = False
                    dr_node = _find_child(sub, "drill")
                    if dr_node and len(dr_node) >= 2:
                        idx = 1
                        if str(dr_node[1]) == "oval":
                            is_oval_drill = True
                            idx = 2
                        if len(dr_node) > idx:
                            drill_x = float(dr_node[idx])
                            drill_y = float(dr_node[idx + 1]) if len(dr_node) > idx + 1 else drill_x
                            if abs(drill_x - drill_y) > 1e-6:
                                is_oval_drill = True

                    ly_node = _find_child(sub, "layers")
                    has_f_cu, has_b_cu, has_f_mask, has_b_mask = _expand_layers(ly_node[1:] if ly_node else [])
                    # Exclude paste-only apertures (e.g. EPAD stencil sub-pads)
                    if not has_f_cu and not has_b_cu and drill_x == 0.0 and not has_f_mask and not has_b_mask:
                        continue

                    smm_node = _find_child(sub, "solder_mask_margin")
                    if smm_node and len(smm_node) >= 2:
                        mask_margin = float(smm_node[1])
                    elif fp_mask_margin is not None:
                        mask_margin = fp_mask_margin
                    else:
                        mask_margin = pcb.pad_to_mask_clearance

                    pad = Pad(
                        ref=ref, num=pnum, ptype=ptype, shape=pshape,
                        x=wx, y=wy, sx=sx, sy=sy, angle_deg=pad_rot % 360.0,
                        bw=bw, bh=bh, drill_x=drill_x, drill_y=drill_y,
                        is_oval_drill=is_oval_drill, mask_margin=mask_margin,
                        net=_parse_net_name(sub, net_map),
                        has_f_cu=has_f_cu, has_b_cu=has_b_cu,
                        has_f_mask=has_f_mask, has_b_mask=has_b_mask,
                    )
                    fp_cu_pads.append(pad)

            if len(fp_cu_pads) >= 4:
                for p in fp_cu_pads:
                    if p.ptype == "smd" and min(p.sx, p.sy) >= 2.0:
                        p.is_epad = True
            pcb.pads.extend(fp_cu_pads)

    return pcb


# ---------------------------------------------------------------------------
# 2D Geometry primitives
# ---------------------------------------------------------------------------

def _to_local(px: float, py: float, cx: float, cy: float, angle_deg: float) -> tuple[float, float]:
    dx, dy = px - cx, py - cy
    a = angle_deg % 360.0
    if abs(a) < 1e-6:
        return dx, dy
    if abs(a - 90.0) < 1e-6:
        return -dy, dx
    if abs(a - 180.0) < 1e-6:
        return -dx, -dy
    if abs(a - 270.0) < 1e-6:
        return dy, -dx
    rad = math.radians(a)
    c, s = math.cos(rad), math.sin(rad)
    return dx * c - dy * s, dx * s + dy * c


def _is_orthogonal(angle_deg: float) -> bool:
    a = angle_deg % 90.0
    return a < 1e-4 or abs(a - 90.0) < 1e-4


def point_to_segment_dist(px: float, py: float, x1: float, y1: float, x2: float, y2: float) -> float:
    dx, dy = x2 - x1, y2 - y1
    l2 = dx * dx + dy * dy
    if l2 <= 1e-18:
        return math.hypot(px - x1, py - y1)
    t = max(0.0, min(1.0, ((px - x1) * dx + (py - y1) * dy) / l2))
    return math.hypot(px - (x1 + t * dx), py - (y1 + t * dy))


def _segments_intersect(a1: tuple[float, float], a2: tuple[float, float],
                        b1: tuple[float, float], b2: tuple[float, float]) -> bool:
    def ccw(p: tuple[float, float], q: tuple[float, float], r: tuple[float, float]) -> float:
        return (q[0] - p[0]) * (r[1] - p[1]) - (q[1] - p[1]) * (r[0] - p[0])

    if max(a1[0], a2[0]) < min(b1[0], b2[0]) or max(b1[0], b2[0]) < min(a1[0], a2[0]):
        return False
    if max(a1[1], a2[1]) < min(b1[1], b2[1]) or max(b1[1], b2[1]) < min(a1[1], a2[1]):
        return False
    d1, d2 = ccw(b1, b2, a1), ccw(b1, b2, a2)
    d3, d4 = ccw(a1, a2, b1), ccw(a1, a2, b2)
    if ((d1 > 0 and d2 < 0) or (d1 < 0 and d2 > 0)) and ((d3 > 0 and d4 < 0) or (d3 < 0 and d4 > 0)):
        return True
    if d1 == 0 and min(b1[0], b2[0]) <= a1[0] <= max(b1[0], b2[0]) and min(b1[1], b2[1]) <= a1[1] <= max(b1[1], b2[1]):
        return True
    if d2 == 0 and min(b1[0], b2[0]) <= a2[0] <= max(b1[0], b2[0]) and min(b1[1], b2[1]) <= a2[1] <= max(b1[1], b2[1]):
        return True
    if d3 == 0 and min(a1[0], a2[0]) <= b1[0] <= max(a1[0], a2[0]) and min(a1[1], a2[1]) <= b1[1] <= max(a1[1], a2[1]):
        return True
    if d4 == 0 and min(a1[0], a2[0]) <= b2[0] <= max(a1[0], a2[0]) and min(a1[1], a2[1]) <= b2[1] <= max(a1[1], a2[1]):
        return True
    return False


def segment_to_segment_dist(a1: tuple[float, float], a2: tuple[float, float],
                            b1: tuple[float, float], b2: tuple[float, float]) -> float:
    if _segments_intersect(a1, a2, b1, b2):
        return 0.0
    return min(
        point_to_segment_dist(a1[0], a1[1], b1[0], b1[1], b2[0], b2[1]),
        point_to_segment_dist(a2[0], a2[1], b1[0], b1[1], b2[0], b2[1]),
        point_to_segment_dist(b1[0], b1[1], a1[0], a1[1], a2[0], a2[1]),
        point_to_segment_dist(b2[0], b2[1], a1[0], a1[1], a2[0], a2[1]),
    )


def _capsule_endpoints(cx: float, cy: float, w: float, h: float, angle_deg: float) -> tuple[tuple[float, float], tuple[float, float], float]:
    """Return centerline segment endpoints (world coords) and radius for an oval/capsule."""
    r = min(w, h) / 2.0
    if abs(w - h) <= 1e-6:
        return (cx, cy), (cx, cy), r
    if w > h:
        half = (w - h) / 2.0
        p1 = _transform_pt(cx, cy, angle_deg, -half, 0.0)
        p2 = _transform_pt(cx, cy, angle_deg, half, 0.0)
    else:
        half = (h - w) / 2.0
        p1 = _transform_pt(cx, cy, angle_deg, 0.0, -half)
        p2 = _transform_pt(cx, cy, angle_deg, 0.0, half)
    return p1, p2, r


def point_to_shape_dist(px: float, py: float, cx: float, cy: float,
                        w: float, h: float, angle_deg: float, shape: str) -> float:
    lx, ly = _to_local(px, py, cx, cy, angle_deg)
    if shape == "circle" and abs(w - h) <= 1e-6:
        return max(0.0, math.hypot(lx, ly) - w / 2.0)
    if shape == "oval":
        r = min(w, h) / 2.0
        if w >= h:
            clx = max(-(w - h) / 2.0, min((w - h) / 2.0, lx))
            return max(0.0, math.hypot(lx - clx, ly) - r)
        cly = max(-(h - w) / 2.0, min((h - w) / 2.0, ly))
        return max(0.0, math.hypot(lx, ly - cly) - r)
    dx = max(0.0, abs(lx) - w / 2.0)
    dy = max(0.0, abs(ly) - h / 2.0)
    return math.hypot(dx, dy)


def _shape_dims(pad: Pad, mask_expand: bool = False) -> tuple[float, float]:
    if not mask_expand:
        return pad.sx, pad.sy
    exp = 2.0 * pad.mask_margin
    return max(0.01, pad.sx + exp), max(0.01, pad.sy + exp)


def _pad_corners(cx: float, cy: float, w: float, h: float, angle_deg: float) -> list[tuple[float, float]]:
    hw, hh = w / 2.0, h / 2.0
    return [_transform_pt(cx, cy, angle_deg, sx, sy)
            for sx, sy in ((-hw, -hh), (hw, -hh), (hw, hh), (-hw, hh))]


def _point_in_poly(px: float, py: float, poly: list[tuple[float, float]]) -> bool:
    inside = False
    j = len(poly) - 1
    for i in range(len(poly)):
        xi, yi = poly[i]
        xj, yj = poly[j]
        if ((yi > py) != (yj > py)) and (px < (xj - xi) * (py - yi) / ((yj - yi) or 1e-18) + xi):
            inside = not inside
        j = i
    return inside


def shape_to_shape_dist(p1: Pad, p2: Pad, mask_expand: bool = False) -> float:
    """Exact minimum edge-to-edge distance between two pads (copper or soldermask)."""
    w1, h1 = _shape_dims(p1, mask_expand)
    w2, h2 = _shape_dims(p2, mask_expand)
    s1 = "circle" if (p1.shape == "circle" and abs(w1 - h1) <= 1e-6) else p1.shape
    s2 = "circle" if (p2.shape == "circle" and abs(w2 - h2) <= 1e-6) else p2.shape

    if s1 == "circle" and s2 == "circle":
        return max(0.0, math.hypot(p1.x - p2.x, p1.y - p2.y) - (w1 + w2) / 2.0)
    if s1 == "circle":
        return max(0.0, point_to_shape_dist(p1.x, p1.y, p2.x, p2.y, w2, h2, p2.angle_deg, s2) - w1 / 2.0)
    if s2 == "circle":
        return max(0.0, point_to_shape_dist(p2.x, p2.y, p1.x, p1.y, w1, h1, p1.angle_deg, s1) - w2 / 2.0)
    if s1 == "oval" and s2 == "oval":
        a1, a2, r1 = _capsule_endpoints(p1.x, p1.y, w1, h1, p1.angle_deg)
        b1, b2, r2 = _capsule_endpoints(p2.x, p2.y, w2, h2, p2.angle_deg)
        return max(0.0, segment_to_segment_dist(a1, a2, b1, b2) - r1 - r2)

    if _is_orthogonal(p1.angle_deg) and _is_orthogonal(p2.angle_deg) and s1 != "oval" and s2 != "oval":
        bw1, bh1 = (h1, w1) if abs((p1.angle_deg % 180.0) - 90.0) < 1e-4 else (w1, h1)
        bw2, bh2 = (h2, w2) if abs((p2.angle_deg % 180.0) - 90.0) < 1e-4 else (w2, h2)
        dx = max(0.0, abs(p1.x - p2.x) - (bw1 + bw2) / 2.0)
        dy = max(0.0, abs(p1.y - p2.y) - (bh1 + bh2) / 2.0)
        return math.hypot(dx, dy)

    # Capsule-vs-box or arbitrarily rotated polygon-vs-polygon fallback
    if s1 == "oval":
        a1, a2, r1 = _capsule_endpoints(p1.x, p1.y, w1, h1, p1.angle_deg)
        c2 = _pad_corners(p2.x, p2.y, w2, h2, p2.angle_deg)
        if _point_in_poly(a1[0], a1[1], c2) or _point_in_poly(a2[0], a2[1], c2):
            return 0.0
        d = min(segment_to_segment_dist(a1, a2, c2[i], c2[(i + 1) % 4]) for i in range(4))
        return max(0.0, d - r1)
    if s2 == "oval":
        b1, b2, r2 = _capsule_endpoints(p2.x, p2.y, w2, h2, p2.angle_deg)
        c1 = _pad_corners(p1.x, p1.y, w1, h1, p1.angle_deg)
        if _point_in_poly(b1[0], b1[1], c1) or _point_in_poly(b2[0], b2[1], c1):
            return 0.0
        d = min(segment_to_segment_dist(b1, b2, c1[i], c1[(i + 1) % 4]) for i in range(4))
        return max(0.0, d - r2)

    c1 = _pad_corners(p1.x, p1.y, w1, h1, p1.angle_deg)
    c2 = _pad_corners(p2.x, p2.y, w2, h2, p2.angle_deg)
    if any(_point_in_poly(px, py, c2) for px, py in c1) or any(_point_in_poly(px, py, c1) for px, py in c2):
        return 0.0
    best = float("inf")
    for i in range(4):
        for j in range(4):
            d = segment_to_segment_dist(c1[i], c1[(i + 1) % 4], c2[j], c2[(j + 1) % 4])
            if d == 0.0:
                return 0.0
            if d < best:
                best = d
    return best


def segment_to_pad_dist(seg: Segment, pad: Pad) -> float:
    """Exact minimum distance from trace centerline to pad copper edge."""
    s = "circle" if (pad.shape == "circle" and abs(pad.sx - pad.sy) <= 1e-6) else pad.shape
    a, b = (seg.x1, seg.y1), (seg.x2, seg.y2)
    if s == "circle":
        return max(0.0, point_to_segment_dist(pad.x, pad.y, seg.x1, seg.y1, seg.x2, seg.y2) - pad.sx / 2.0)
    if s == "oval":
        c1, c2, r = _capsule_endpoints(pad.x, pad.y, pad.sx, pad.sy, pad.angle_deg)
        return max(0.0, segment_to_segment_dist(a, b, c1, c2) - r)
    corners = _pad_corners(pad.x, pad.y, pad.sx, pad.sy, pad.angle_deg)
    if _point_in_poly(seg.x1, seg.y1, corners) or _point_in_poly(seg.x2, seg.y2, corners):
        return 0.0
    return min(segment_to_segment_dist(a, b, corners[i], corners[(i + 1) % 4]) for i in range(4))


# ---------------------------------------------------------------------------
# DFM Audit Checks
# ---------------------------------------------------------------------------

def _make_result(name: str, summary_limit: str) -> dict[str, Any]:
    return {
        "name": name,
        "status": "PASS",
        "limit": summary_limit,
        "worst": None,
        "danger": [],
        "warning": [],
        "info": [],
        "stats": {},
    }


def _finalize_status(res: dict[str, Any]) -> dict[str, Any]:
    if res["danger"]:
        res["status"] = "DANGER"
    elif res["warning"]:
        res["status"] = "WARNING"
    elif res["info"]:
        res["status"] = "INFO"
    else:
        res["status"] = "PASS"
    return res


def check_slot_width(pcb: PCBData) -> dict[str, Any]:
    res = _make_result("slot_width", ">=0.65mm PTH (>=0.81mm good)")
    slots = [p for p in pcb.pads if p.drill_x > 0 and p.drill_y > 0 and (p.is_oval_drill or abs(p.drill_x - p.drill_y) > 1e-4)]
    res["stats"]["slot_count"] = len(slots)
    min_w = float("inf")
    for p in slots:
        w = min(p.drill_x, p.drill_y)
        l_dim = max(p.drill_x, p.drill_y)
        min_w = min(min_w, w)
        desc = f"{p.ref}:{p.num} ({p.ptype}) oval {w:.3f}x{l_dim:.3f}mm @ ({p.x:.2f},{p.y:.2f})"
        if p.ptype == "np_thru_hole":
            if w < LIMITS["slot_npth_danger"] - EPS:
                res["danger"].append({"value_mm": round(w, 4), "detail": f"{desc} < {LIMITS['slot_npth_danger']:.2f}mm NPTH min"})
        else:
            if w < LIMITS["slot_pth_danger"] - EPS:
                res["danger"].append({"value_mm": round(w, 4), "detail": f"{desc} < {LIMITS['slot_pth_danger']:.2f}mm JLCONE Danger"})
            elif w < LIMITS["slot_pth_good"] - EPS:
                res["warning"].append({"value_mm": round(w, 4), "detail": f"{desc} (JLCONE Warning <0.81mm; JLCPCB min 0.65mm ok)"})
    if min_w < float("inf"):
        res["worst"] = round(min_w, 4)
    return _finalize_status(res)


def check_annular_ring(pcb: PCBData) -> dict[str, Any]:
    res = _make_result("annular_ring", "via >=0.125mm (>0.10mm), THT >=0.15mm, drill >=0.30mm")
    min_via_ar = float("inf")
    min_tht_ar = float("inf")
    min_drill = float("inf")

    for v in pcb.vias:
        ar = (v.size - v.drill) / 2.0
        min_via_ar = min(min_via_ar, ar)
        min_drill = min(min_drill, v.drill)
        if ar <= LIMITS["via_ar_danger"] + EPS:
            res["danger"].append({"value_mm": round(ar, 4), "detail": f"Via {v.net} ({v.x:.2f},{v.y:.2f}) {v.size:.2f}/{v.drill:.2f} AR={ar:.3f}mm <= 0.10mm"})
        elif ar < LIMITS["via_ar_target"] - EPS:
            res["warning"].append({"value_mm": round(ar, 4), "detail": f"Via {v.net} ({v.x:.2f},{v.y:.2f}) {v.size:.2f}/{v.drill:.2f} AR={ar:.3f}mm < 0.125mm target"})
        if v.drill < LIMITS["drill_min_danger"] - EPS:
            res["danger"].append({"value_mm": round(v.drill, 4), "detail": f"Via drill {v.drill:.3f}mm @ ({v.x:.2f},{v.y:.2f}) < 0.15mm floor"})
        elif v.drill < LIMITS["drill_min_free"] - EPS:
            res["warning"].append({"value_mm": round(v.drill, 4), "detail": f"Via drill {v.drill:.3f}mm @ ({v.x:.2f},{v.y:.2f}) < 0.30mm free tier"})

    tht_count = 0
    for p in pcb.pads:
        if p.ptype == "thru_hole" and p.drill_x > 0:
            tht_count += 1
            dx, dy = p.drill_x, (p.drill_y or p.drill_x)
            ar = min((p.sx - dx) / 2.0, (p.sy - dy) / 2.0)
            min_tht_ar = min(min_tht_ar, ar)
            min_drill = min(min_drill, min(dx, dy))
            if ar < LIMITS["tht_ar_danger"] - EPS:
                res["danger"].append({"value_mm": round(ar, 4), "detail": f"THT {p.ref}:{p.num} AR={ar:.3f}mm < 0.13mm"})
            elif ar < LIMITS["tht_ar_good"] - EPS:
                res["warning"].append({"value_mm": round(ar, 4), "detail": f"THT {p.ref}:{p.num} AR={ar:.3f}mm < 0.15mm"})

    if 0.1249 <= min_via_ar < LIMITS["via_ar_jlcone_warn"]:
        res["info"].append({
            "value_mm": round(min_via_ar, 4),
            "detail": f"Min via AR={min_via_ar:.3f}mm clears JLCONE Danger (<=0.10mm) and JLCPCB spec; JLCONE may still flag vias as THT <0.15mm Warnings.",
        })

    res["stats"] = {
        "vias": len(pcb.vias),
        "tht_pads": tht_count,
        "min_via_ar_mm": None if min_via_ar == float("inf") else round(min_via_ar, 4),
        "min_tht_ar_mm": None if min_tht_ar == float("inf") else round(min_tht_ar, 4),
        "min_drill_mm": None if min_drill == float("inf") else round(min_drill, 4),
    }
    vals = [x for x in (min_via_ar, min_tht_ar) if x < float("inf")]
    if vals:
        res["worst"] = round(min(vals), 4)
    return _finalize_status(res)


def check_soldermask_bridge(pcb: PCBData) -> dict[str, Any]:
    res = _make_result("soldermask_bridge", "web >0.10mm (>=0.15mm good), mask_clr=0")
    if pcb.pad_to_mask_clearance > 0.001:
        res["warning"].append({
            "value_mm": round(pcb.pad_to_mask_clearance, 4),
            "detail": f"Board (pad_to_mask_clearance {pcb.pad_to_mask_clearance}) should be 0 so KiCad preserves fine-pitch mask webs.",
        })

    min_bridge = float("inf")
    checked = 0
    for layer_name, attr in (("F.Mask", "has_f_mask"), ("B.Mask", "has_b_mask")):
        mpads = [p for p in pcb.pads if getattr(p, attr) and (p.has_f_cu or p.has_b_cu)]
        for i in range(len(mpads)):
            p1 = mpads[i]
            r1 = max(p1.sx, p1.sy) / 2.0 + p1.mask_margin
            for j in range(i + 1, len(mpads)):
                p2 = mpads[j]
                if p1.ref == p2.ref and ((p1.net and p1.net == p2.net) or p1.num == p2.num):
                    continue
                r2 = max(p2.sx, p2.sy) / 2.0 + p2.mask_margin
                if abs(p1.x - p2.x) > r1 + r2 + 0.25 or abs(p1.y - p2.y) > r1 + r2 + 0.25:
                    continue
                checked += 1
                bridge = shape_to_shape_dist(p1, p2, mask_expand=True)
                min_bridge = min(min_bridge, bridge)
                if bridge <= LIMITS["mask_bridge_danger"] + EPS:
                    res["danger"].append({"value_mm": round(bridge, 4), "detail": f"{layer_name} {p1.ref}:{p1.num} <-> {p2.ref}:{p2.num} bridge={bridge:.3f}mm <= 0.10mm"})
                elif bridge < LIMITS["mask_bridge_good"] - EPS:
                    res["warning"].append({"value_mm": round(bridge, 4), "detail": f"{layer_name} {p1.ref}:{p1.num} <-> {p2.ref}:{p2.num} bridge={bridge:.3f}mm < 0.15mm"})

    res["stats"] = {"checked_pairs": checked, "pad_to_mask_clearance": pcb.pad_to_mask_clearance}
    if min_bridge < float("inf"):
        res["worst"] = round(min_bridge, 4)
    return _finalize_status(res)


def check_via_to_pad(pcb: PCBData) -> dict[str, Any]:
    res = _make_result("via_to_pad", "cu_gap >0.10mm (>=0.15mm good), drl_gap >=0.25mm")
    min_cu = float("inf")
    min_drl = float("inf")
    epad_thermals = 0

    for v in pcb.vias:
        vr = v.size / 2.0
        vdr = v.drill / 2.0
        for p in pcb.pads:
            if not ((v.has_f_cu and p.has_f_cu) or (v.has_b_cu and p.has_b_cu)):
                continue
            max_half = max(p.sx, p.sy) / 2.0
            if abs(v.x - p.x) > max_half + vr + 0.35 or abs(v.y - p.y) > max_half + vr + 0.35:
                continue

            d_cu = point_to_shape_dist(v.x, v.y, p.x, p.y, p.sx, p.sy, p.angle_deg, p.shape)
            if p.is_epad and v.net == p.net and d_cu <= 1e-6:
                epad_thermals += 1
                continue

            cu_gap = d_cu - vr
            min_cu = min(min_cu, cu_gap)
            same_net = (v.net != "" and v.net == p.net)
            tag = "same-net" if same_net else "diff-net"
            if not same_net and cu_gap < LIMITS["via_pad_good"] - EPS:
                res["danger"].append({"value_mm": round(cu_gap, 4), "detail": f"Via({v.net})@({v.x:.2f},{v.y:.2f}) <-> {p.ref}:{p.num}({p.net}) [{tag}] cu_gap={cu_gap:.3f}mm < 0.15mm"})
            elif same_net and cu_gap <= LIMITS["via_pad_same_danger"] + EPS:
                res["danger"].append({"value_mm": round(cu_gap, 4), "detail": f"Via({v.net})@({v.x:.2f},{v.y:.2f}) <-> {p.ref}:{p.num}({p.net}) [same-net] cu_gap={cu_gap:.3f}mm <= 0.10mm"})
            elif same_net and cu_gap < LIMITS["via_pad_good"] - EPS:
                res["warning"].append({"value_mm": round(cu_gap, 4), "detail": f"Via({v.net})@({v.x:.2f},{v.y:.2f}) <-> {p.ref}:{p.num}({p.net}) [same-net] cu_gap={cu_gap:.3f}mm < 0.15mm"})

            if p.drill_x > 0:
                dy = p.drill_y or p.drill_x
                dr_shape = "oval" if (p.is_oval_drill or abs(p.drill_x - dy) > 1e-4) else "circle"
                drl_gap = point_to_shape_dist(v.x, v.y, p.x, p.y, p.drill_x, dy, p.angle_deg, dr_shape) - vdr
                min_drl = min(min_drl, drl_gap)
                if drl_gap < LIMITS["via_pad_drill_danger"] - EPS:
                    res["danger"].append({"value_mm": round(drl_gap, 4), "detail": f"Via drill @({v.x:.2f},{v.y:.2f}) <-> {p.ref}:{p.num} drill drl_gap={drl_gap:.3f}mm < 0.25mm"})

    if epad_thermals:
        res["info"].append({"value_mm": 0.0, "detail": f"{epad_thermals} intentional thermal via(s) inside exposed QFN/WROOM GND EPADs (excluded from danger)."})
    res["stats"] = {
        "epad_thermal_vias": epad_thermals,
        "min_non_epad_cu_gap_mm": None if min_cu == float("inf") else round(min_cu, 4),
        "min_drill_gap_mm": None if min_drl == float("inf") else round(min_drl, 4),
    }
    if min_cu < float("inf"):
        res["worst"] = round(min_cu, 4)
    return _finalize_status(res)


def check_pad_spacing(pcb: PCBData) -> dict[str, Any]:
    res = _make_result("pad_spacing", "cu_gap >0.10mm (>=0.15mm good)")
    min_gap = float("inf")
    checked = 0
    checked_vias = 0
    for layer_name, attr in (("F.Cu", "has_f_cu"), ("B.Cu", "has_b_cu")):
        cpads = [p for p in pcb.pads if getattr(p, attr)]
        for i in range(len(cpads)):
            p1 = cpads[i]
            r1 = max(p1.sx, p1.sy) / 2.0
            for j in range(i + 1, len(cpads)):
                p2 = cpads[j]
                if p1.ref == p2.ref and ((p1.net and p1.net == p2.net) or p1.num == p2.num):
                    continue
                if p1.ref == p2.ref and abs(p1.x - p2.x) < 1e-4 and abs(p1.y - p2.y) < 1e-4:
                    continue
                r2 = max(p2.sx, p2.sy) / 2.0
                if abs(p1.x - p2.x) > r1 + r2 + 0.25 or abs(p1.y - p2.y) > r1 + r2 + 0.25:
                    continue
                checked += 1
                gap = shape_to_shape_dist(p1, p2, mask_expand=False)
                min_gap = min(min_gap, gap)
                if gap <= LIMITS["pad_spacing_danger"] + EPS:
                    res["danger"].append({"value_mm": round(gap, 4), "detail": f"{layer_name} {p1.ref}:{p1.num}({p1.net}) <-> {p2.ref}:{p2.num}({p2.net}) gap={gap:.3f}mm <= 0.10mm"})
                elif gap < LIMITS["pad_spacing_good"] - EPS:
                    res["warning"].append({"value_mm": round(gap, 4), "detail": f"{layer_name} {p1.ref}:{p1.num}({p1.net}) <-> {p2.ref}:{p2.num}({p2.net}) gap={gap:.3f}mm < 0.15mm"})

    for i in range(len(pcb.vias)):
        v1 = pcb.vias[i]
        r1 = v1.size / 2.0
        for j in range(i + 1, len(pcb.vias)):
            v2 = pcb.vias[j]
            if not ((v1.has_f_cu and v2.has_f_cu) or (v1.has_b_cu and v2.has_b_cu)):
                continue
            r2 = v2.size / 2.0
            if abs(v1.x - v2.x) > r1 + r2 + 0.25 or abs(v1.y - v2.y) > r1 + r2 + 0.25:
                continue
            checked_vias += 1
            cu_gap = math.hypot(v1.x - v2.x, v1.y - v2.y) - (r1 + r2)
            min_gap = min(min_gap, cu_gap)
            same_net = (v1.net != "" and v1.net == v2.net)
            tag = "same-net via-via" if same_net else "diff-net via-via"
            if not same_net and cu_gap < LIMITS["pad_spacing_good"] - EPS:
                res["danger"].append({"value_mm": round(cu_gap, 4), "detail": f"[{tag}] Via({v1.net})@({v1.x:.2f},{v1.y:.2f}) <-> Via({v2.net})@({v2.x:.2f},{v2.y:.2f}) cu_gap={cu_gap:.3f}mm < 0.15mm"})
            elif same_net and cu_gap <= LIMITS["pad_spacing_danger"] + EPS:
                res["danger"].append({"value_mm": round(cu_gap, 4), "detail": f"[{tag}] Via({v1.net})@({v1.x:.2f},{v1.y:.2f}) <-> Via({v2.x:.2f},{v2.y:.2f}) cu_gap={cu_gap:.3f}mm <= 0.10mm"})
            elif same_net and cu_gap < LIMITS["pad_spacing_good"] - EPS:
                res["warning"].append({"value_mm": round(cu_gap, 4), "detail": f"[{tag}] Via({v1.net})@({v1.x:.2f},{v1.y:.2f}) <-> Via({v2.x:.2f},{v2.y:.2f}) cu_gap={cu_gap:.3f}mm < 0.15mm"})

    res["stats"] = {"checked_pairs": checked, "checked_via_pairs": checked_vias}
    if min_gap < float("inf"):
        res["worst"] = round(min_gap, 4)
    return _finalize_status(res)


def check_hole_to_hole(pcb: PCBData) -> dict[str, Any]:
    res = _make_result("hole_to_hole", ">=0.25mm same-net/NPTH, >=0.45mm diff-net")
    # Collect all holes as capsules: (a, b, radius, label, net, is_npth)
    holes: list[tuple[tuple[float, float], tuple[float, float], float, str, str, bool]] = []
    for v in pcb.vias:
        holes.append(((v.x, v.y), (v.x, v.y), v.drill / 2.0, f"Via({v.x:.2f},{v.y:.2f})", v.net, False))
    for p in pcb.pads:
        if p.drill_x > 0:
            dy = p.drill_y or p.drill_x
            if p.is_oval_drill or abs(p.drill_x - dy) > 1e-4:
                a, b, r = _capsule_endpoints(p.x, p.y, p.drill_x, dy, p.angle_deg)
            else:
                a, b, r = (p.x, p.y), (p.x, p.y), p.drill_x / 2.0
            holes.append((a, b, r, f"{p.ref}:{p.num}", p.net, p.ptype == "np_thru_hole"))

    min_same = float("inf")
    min_diff = float("inf")
    for i in range(len(holes)):
        a1, a2, r1, lbl1, n1, npth1 = holes[i]
        mx1 = (a1[0] + a2[0]) / 2.0
        my1 = (a1[1] + a2[1]) / 2.0
        hl1 = math.hypot(a2[0] - a1[0], a2[1] - a1[1]) / 2.0 + r1
        for j in range(i + 1, len(holes)):
            b1, b2, r2, lbl2, n2, npth2 = holes[j]
            mx2 = (b1[0] + b2[0]) / 2.0
            my2 = (b1[1] + b2[1]) / 2.0
            hl2 = math.hypot(b2[0] - b1[0], b2[1] - b1[1]) / 2.0 + r2
            if abs(mx1 - mx2) > hl1 + hl2 + 0.55 or abs(my1 - my2) > hl1 + hl2 + 0.55:
                continue
            if abs(mx1 - mx2) < 1e-4 and abs(my1 - my2) < 1e-4:
                continue
            gap = segment_to_segment_dist(a1, a2, b1, b2) - r1 - r2
            same_or_npth = (n1 != "" and n1 == n2) or (npth1 and npth2 and n1 == "" and n2 == "")
            if same_or_npth:
                min_same = min(min_same, gap)
                if gap < LIMITS["hole_to_hole_danger"] - EPS:
                    kind = "NPTH" if (npth1 and npth2) else n1
                    res["danger"].append({"value_mm": round(gap, 4), "detail": f"Hole {lbl1} <-> {lbl2} ({kind}) gap={gap:.3f}mm < 0.25mm"})
            else:
                min_diff = min(min_diff, gap)
                if gap < LIMITS["hole_to_hole_danger"] - EPS:
                    res["danger"].append({"value_mm": round(gap, 4), "detail": f"Hole {lbl1}({n1}) <-> {lbl2}({n2}) gap={gap:.3f}mm < 0.25mm"})
                elif gap < LIMITS["hole_to_hole_diff_warn"] - EPS:
                    res["warning"].append({"value_mm": round(gap, 4), "detail": f"Diff-net holes {lbl1}({n1}) <-> {lbl2}({n2}) gap={gap:.3f}mm < 0.45mm"})

    res["stats"] = {
        "total_holes": len(holes),
        "min_same_net_mm": None if min_same == float("inf") else round(min_same, 4),
        "min_diff_net_mm": None if min_diff == float("inf") else round(min_diff, 4),
    }
    vals = [x for x in (min_same, min_diff) if x < float("inf")]
    if vals:
        res["worst"] = round(min(vals), 4)
    return _finalize_status(res)


def check_trace_geometry(pcb: PCBData) -> dict[str, Any]:
    res = _make_result("trace_geometry", "width >=0.15mm (>=0.127mm), diff clear >=0.15mm (>=0.127mm)")
    min_w = float("inf")
    min_clr = float("inf")
    margin = LIMITS["trace_width_good"] + 0.20

    for seg in pcb.segments:
        min_w = min(min_w, seg.width)
        if seg.width < LIMITS["trace_width_danger"] - EPS:
            res["danger"].append({"value_mm": round(seg.width, 4), "detail": f"{seg.layer} {seg.net} width={seg.width:.3f}mm < 0.127mm"})
        elif seg.width < LIMITS["trace_width_good"] - EPS:
            res["warning"].append({"value_mm": round(seg.width, 4), "detail": f"{seg.layer} {seg.net} width={seg.width:.3f}mm < 0.15mm"})

    for layer_name in ("F.Cu", "B.Cu"):
        lsegs = [s for s in pcb.segments if s.layer == layer_name]
        # Grid spatial index (cell = 2.0 mm) for fast segment-segment queries
        cell = 2.0
        grid: dict[tuple[int, int], list[int]] = defaultdict(list)
        sboxes: list[tuple[float, float, float, float]] = []
        for idx, s in enumerate(lsegs):
            hw = s.width / 2.0 + margin
            x0, x1 = min(s.x1, s.x2) - hw, max(s.x1, s.x2) + hw
            y0, y1 = min(s.y1, s.y2) - hw, max(s.y1, s.y2) + hw
            sboxes.append((x0, y0, x1, y1))
            for gx in range(int(math.floor(x0 / cell)), int(math.floor(x1 / cell)) + 1):
                for gy in range(int(math.floor(y0 / cell)), int(math.floor(y1 / cell)) + 1):
                    grid[(gx, gy)].append(idx)

        seen_pairs: set[tuple[int, int]] = set()
        for i, s1 in enumerate(lsegs):
            x0, y0, x1, y1 = sboxes[i]
            cand_indices: set[int] = set()
            for gx in range(int(math.floor(x0 / cell)), int(math.floor(x1 / cell)) + 1):
                for gy in range(int(math.floor(y0 / cell)), int(math.floor(y1 / cell)) + 1):
                    cand_indices.update(grid[(gx, gy)])
            for j in cand_indices:
                if j <= i or (i, j) in seen_pairs:
                    continue
                seen_pairs.add((i, j))
                s2 = lsegs[j]
                if s1.net == s2.net and s1.net != "":
                    continue
                bx0, by0, bx1, by1 = sboxes[j]
                if x1 < bx0 or bx1 < x0 or y1 < by0 or by1 < y0:
                    continue
                gap = segment_to_segment_dist((s1.x1, s1.y1), (s1.x2, s1.y2), (s2.x1, s2.y1), (s2.x2, s2.y2)) - (s1.width + s2.width) / 2.0
                min_clr = min(min_clr, gap)
                if gap < LIMITS["trace_clear_danger"] - EPS:
                    res["danger"].append({"value_mm": round(gap, 4), "detail": f"{layer_name} seg {s1.net} <-> {s2.net} gap={gap:.3f}mm < 0.127mm"})
                elif gap < LIMITS["trace_clear_good"] - EPS:
                    res["warning"].append({"value_mm": round(gap, 4), "detail": f"{layer_name} seg {s1.net} <-> {s2.net} gap={gap:.3f}mm < 0.15mm"})

        # Segment vs diff-net vias
        vattr = "has_f_cu" if layer_name == "F.Cu" else "has_b_cu"
        lvias = [v for v in pcb.vias if getattr(v, vattr)]
        for s1 in lsegs:
            sx0 = min(s1.x1, s1.x2) - s1.width / 2.0 - 0.8
            sx1 = max(s1.x1, s1.x2) + s1.width / 2.0 + 0.8
            sy0 = min(s1.y1, s1.y2) - s1.width / 2.0 - 0.8
            sy1 = max(s1.y1, s1.y2) + s1.width / 2.0 + 0.8
            for v in lvias:
                if s1.net == v.net and s1.net != "":
                    continue
                if v.x < sx0 or v.x > sx1 or v.y < sy0 or v.y > sy1:
                    continue
                gap = point_to_segment_dist(v.x, v.y, s1.x1, s1.y1, s1.x2, s1.y2) - (s1.width + v.size) / 2.0
                min_clr = min(min_clr, gap)
                if gap < LIMITS["trace_clear_danger"] - EPS:
                    res["danger"].append({"value_mm": round(gap, 4), "detail": f"{layer_name} seg {s1.net} <-> via {v.net}@({v.x:.2f},{v.y:.2f}) gap={gap:.3f}mm < 0.127mm"})
                elif gap < LIMITS["trace_clear_good"] - EPS:
                    res["warning"].append({"value_mm": round(gap, 4), "detail": f"{layer_name} seg {s1.net} <-> via {v.net}@({v.x:.2f},{v.y:.2f}) gap={gap:.3f}mm < 0.15mm"})

        # Segment vs diff-net pads
        pattr = "has_f_cu" if layer_name == "F.Cu" else "has_b_cu"
        lpads = [p for p in pcb.pads if getattr(p, pattr)]
        for s1 in lsegs:
            pad_reach = s1.width / 2.0 + 0.4
            sx0 = min(s1.x1, s1.x2) - pad_reach
            sx1 = max(s1.x1, s1.x2) + pad_reach
            sy0 = min(s1.y1, s1.y2) - pad_reach
            sy1 = max(s1.y1, s1.y2) + pad_reach
            for p in lpads:
                if s1.net == p.net and s1.net != "":
                    continue
                pr = max(p.sx, p.sy) / 2.0
                if p.x + pr < sx0 or p.x - pr > sx1 or p.y + pr < sy0 or p.y - pr > sy1:
                    continue
                gap = segment_to_pad_dist(s1, p) - s1.width / 2.0
                min_clr = min(min_clr, gap)
                if gap < LIMITS["trace_clear_danger"] - EPS:
                    res["danger"].append({"value_mm": round(gap, 4), "detail": f"{layer_name} seg {s1.net} <-> {p.ref}:{p.num}({p.net}) gap={gap:.3f}mm < 0.127mm"})
                elif gap < LIMITS["trace_clear_good"] - EPS:
                    res["warning"].append({"value_mm": round(gap, 4), "detail": f"{layer_name} seg {s1.net} <-> {p.ref}:{p.num}({p.net}) gap={gap:.3f}mm < 0.15mm"})

    res["stats"] = {
        "segments": len(pcb.segments),
        "min_width_mm": None if min_w == float("inf") else round(min_w, 4),
        "min_diff_clearance_mm": None if min_clr == float("inf") else round(min_clr, 4),
    }
    vals = [x for x in (min_w, min_clr) if x < float("inf")]
    if vals:
        res["worst"] = round(min(vals), 4)
    return _finalize_status(res)


def check_edge_clearance(pcb: PCBData) -> dict[str, Any]:
    res = _make_result("edge_clearance", "cu_to_edge >=0.30mm (>=0.35mm good)")
    if not pcb.edge_cuts:
        res["warning"].append({"value_mm": 0.0, "detail": "No Edge.Cuts segments found in PCB."})
        return _finalize_status(res)

    min_via_edge = float("inf")
    min_seg_edge = float("inf")
    edges = [((e.x1, e.y1), (e.x2, e.y2)) for e in pcb.edge_cuts]

    for v in pcb.vias:
        d = min(point_to_segment_dist(v.x, v.y, a[0], a[1], b[0], b[1]) for a, b in edges) - v.size / 2.0
        min_via_edge = min(min_via_edge, d)
        if d < LIMITS["edge_clear_danger"] - EPS:
            res["danger"].append({"value_mm": round(d, 4), "detail": f"Via {v.net}@({v.x:.2f},{v.y:.2f}) edge_gap={d:.3f}mm < 0.30mm"})
        elif d < LIMITS["edge_clear_good"] - EPS:
            res["warning"].append({"value_mm": round(d, 4), "detail": f"Via {v.net}@({v.x:.2f},{v.y:.2f}) edge_gap={d:.3f}mm < 0.35mm"})

    for s in pcb.segments:
        a, b = (s.x1, s.y1), (s.x2, s.y2)
        d = min(segment_to_segment_dist(a, b, ea, eb) for ea, eb in edges) - s.width / 2.0
        min_seg_edge = min(min_seg_edge, d)
        if d < LIMITS["edge_clear_danger"] - EPS:
            res["danger"].append({"value_mm": round(d, 4), "detail": f"{s.layer} seg {s.net} edge_gap={d:.3f}mm < 0.30mm"})
        elif d < LIMITS["edge_clear_good"] - EPS:
            res["warning"].append({"value_mm": round(d, 4), "detail": f"{s.layer} seg {s.net} edge_gap={d:.3f}mm < 0.35mm"})

    res["stats"] = {
        "edge_segments": len(pcb.edge_cuts),
        "min_via_to_edge_mm": None if min_via_edge == float("inf") else round(min_via_edge, 4),
        "min_seg_to_edge_mm": None if min_seg_edge == float("inf") else round(min_seg_edge, 4),
    }
    vals = [x for x in (min_via_edge, min_seg_edge) if x < float("inf")]
    if vals:
        res["worst"] = round(min(vals), 4)
    return _finalize_status(res)


def check_tht_to_smd(pcb: PCBData, assembly: str) -> dict[str, Any]:
    limit_desc = ">=1.00mm reflow (>=0.50mm danger)" if assembly == "smd-reflow" else ">=2.03mm wave (>=3.05mm good)"
    res = _make_result("tht_to_smd", limit_desc)
    tht = [p for p in pcb.pads if p.ptype == "thru_hole"]
    smd = [p for p in pcb.pads if p.ptype == "smd" and (p.has_f_cu or p.has_b_cu)]
    min_gap = float("inf")
    jlcone_wave_count = 0

    for p1 in tht:
        r1 = max(p1.sx, p1.sy) / 2.0
        for p2 in smd:
            if p1.ref == p2.ref:
                continue
            r2 = max(p2.sx, p2.sy) / 2.0
            if abs(p1.x - p2.x) > r1 + r2 + 3.10 or abs(p1.y - p2.y) > r1 + r2 + 3.10:
                continue
            gap = shape_to_shape_dist(p1, p2, mask_expand=False)
            min_gap = min(min_gap, gap)
            detail = f"{p1.ref}:{p1.num} (THT) <-> {p2.ref}:{p2.num} (SMD) gap={gap:.3f}mm"
            if gap < LIMITS["tht_smd_wave_danger"] - EPS:
                jlcone_wave_count += 1
            if assembly == "wave":
                if gap < LIMITS["tht_smd_wave_danger"] - EPS:
                    res["danger"].append({"value_mm": round(gap, 4), "detail": f"{detail} < 2.03mm wave limit"})
                elif gap < LIMITS["tht_smd_wave_warn"] - EPS:
                    res["warning"].append({"value_mm": round(gap, 4), "detail": f"{detail} < 3.05mm wave warning"})
            else:
                if gap < LIMITS["tht_smd_reflow_danger"] - EPS:
                    res["danger"].append({"value_mm": round(gap, 4), "detail": f"{detail} < 0.50mm reflow danger"})
                elif gap < LIMITS["tht_smd_reflow_warn"] - EPS:
                    res["warning"].append({"value_mm": round(gap, 4), "detail": f"{detail} < 1.00mm reflow caution"})
                elif gap < LIMITS["tht_smd_wave_danger"] - EPS:
                    res["info"].append({"value_mm": round(gap, 4), "detail": f"{detail} (triggers JLCONE wave <2.03mm; safe for SMD reflow + manual THT)"})

    res["stats"] = {
        "assembly_mode": assembly,
        "inter_component_below_2_03mm": jlcone_wave_count,
        "min_inter_component_mm": None if min_gap == float("inf") else round(min_gap, 4),
    }
    if min_gap < float("inf"):
        res["worst"] = round(min_gap, 4)
    return _finalize_status(res)


def check_setup_and_format(pcb: PCBData) -> dict[str, Any]:
    res = _make_result("setup_and_format", "KiCad 10 native + tented vias")
    if not pcb.is_kicad10:
        res["warning"].append({"value_mm": pcb.version, "detail": f"Legacy KiCad PCB format (version={pcb.version}); run `kicad-cli pcb upgrade --force`."})
    if not (pcb.tenting_front and pcb.tenting_back):
        res["info"].append({"value_mm": 0.0, "detail": f"Via tenting is not enabled on both sides (front={pcb.tenting_front}, back={pcb.tenting_back})."})
    res["stats"] = {
        "kicad_version": pcb.version,
        "kicad10_native": pcb.is_kicad10,
        "tenting_front": pcb.tenting_front,
        "tenting_back": pcb.tenting_back,
    }
    return _finalize_status(res)


def audit_pcb_dfm(pcb_path: str, assembly: str = "smd-reflow") -> dict[str, Any]:
    """Run all 10 JLCPCB/JLCONE DFM checks on a KiCad `.kicad_pcb` file."""
    pcb = extract_pcb_data(pcb_path)
    checks = [
        check_slot_width(pcb),
        check_annular_ring(pcb),
        check_soldermask_bridge(pcb),
        check_via_to_pad(pcb),
        check_pad_spacing(pcb),
        check_hole_to_hole(pcb),
        check_trace_geometry(pcb),
        check_edge_clearance(pcb),
        check_tht_to_smd(pcb, assembly),
        check_setup_and_format(pcb),
    ]
    for chk in checks:
        chk["danger"].sort(key=lambda x: x["value_mm"])
        chk["warning"].sort(key=lambda x: x["value_mm"])
        chk["info"].sort(key=lambda x: x["value_mm"])

    summary = {
        "danger": sum(len(c["danger"]) for c in checks),
        "warning": sum(len(c["warning"]) for c in checks),
        "info": sum(len(c["info"]) for c in checks),
        "checks_passed": sum(1 for c in checks if c["status"] in ("PASS", "INFO")),
        "checks_total": len(checks),
    }
    return {
        "pcb": os.path.abspath(pcb_path),
        "assembly": assembly,
        "board_stats": {
            "footprints": pcb.footprint_count,
            "pads": len(pcb.pads),
            "vias": len(pcb.vias),
            "segments": len(pcb.segments),
            "edge_segments": len(pcb.edge_cuts),
            "pad_to_mask_clearance": pcb.pad_to_mask_clearance,
            "kicad_version": pcb.version,
        },
        "summary": summary,
        "checks": checks,
    }


def print_report(report: dict[str, Any], max_details: int = 10) -> None:
    bs = report["board_stats"]
    sm = report["summary"]
    print("=== DFM AUDIT SUMMARY ===")
    print(
        f"PCB: {report['pcb']} | Mode: {report['assembly']} | "
        f"Footprints: {bs['footprints']}, Pads: {bs['pads']}, Vias: {bs['vias']}, "
        f"Segs: {bs['segments']}, MaskClr: {bs['pad_to_mask_clearance']}mm"
    )
    print(f"{'Check':<20} {'Status':<8} {'Dng':>4} {'Wrn':>4} {'Inf':>4} {'Worst':>9}  Rule")
    print("-" * 92)
    for c in report["checks"]:
        worst_s = "-" if c["worst"] is None else f"{c['worst']:.3f}mm"
        print(
            f"{c['name']:<20} {c['status']:<8} "
            f"{len(c['danger']):>4} {len(c['warning']):>4} {len(c['info']):>4} "
            f"{worst_s:>9}  {c['limit']}"
        )
    print("-" * 92)
    print(f"Total DFM findings: {sm['danger']} DANGER, {sm['warning']} WARNING, {sm['info']} INFO")

    if max_details > 0:
        for severity, key in (("DANGER", "danger"), ("WARNING", "warning"), ("INFO", "info")):
            items = [(c["name"], it["detail"]) for c in report["checks"] for it in c[key]]
            if not items:
                continue
            print(f"\n[{severity}] ({len(items)}):")
            for cname, detail in items[:max_details]:
                print(f"  - [{cname}] {detail}")
            if len(items) > max_details:
                print(f"  ... ({len(items) - max_details} more {severity} items)")


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Standalone JLCPCB / JLCONE DFM Audit for KiCad PCBs")
    parser.add_argument("pcb", help="Path to .kicad_pcb file")
    parser.add_argument("--assembly", choices=("smd-reflow", "wave"), default="smd-reflow",
                        help="Assembly mode for tht_to_smd clearance thresholds (default: smd-reflow)")
    parser.add_argument("--max-details", type=int, default=10,
                        help="Max findings printed per severity (0 = summary table only)")
    parser.add_argument("--json", dest="json_out", default="", help="Optional path to write full JSON report")
    parser.add_argument("--fail-on-warning", action="store_true", help="Exit 1 on WARNINGs as well as DANGERs")
    args = parser.parse_args(argv)

    report = audit_pcb_dfm(args.pcb, assembly=args.assembly)
    print_report(report, max_details=args.max_details)

    if args.json_out:
        with open(args.json_out, "w", encoding="utf-8") as f:
            json.dump(report, f, indent=2)

    if report["summary"]["danger"] > 0:
        return 1
    if args.fail_on_warning and report["summary"]["warning"] > 0:
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
