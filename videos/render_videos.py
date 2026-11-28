#!/usr/bin/env python3
"""
PRIME 2.0 Vertical Explainer Video Renderer (1080x1920, 30fps, Tron HDR Bloom)
Restores full original Unity Prime visual grammar:
- Strict polar/radial direct wiring: straight cell-center-to-cell-center bridges with padded parallel lanes,
  90-degree radial turns, concentric membrane conduit tracks, private-to-public edge conduits, and recursive loops.
- 3D coin-like function invocation stacks (SmartClone stacked cylindrical discs proportional to call-stack depth).
- Smooth cinematic camera zoom into active functions as they are called and described, opening their full internal
  AST expression call trees with authentic Unity Prime functional math machinery (CompGC diamond + tilting =,
  AddGC/SubGC/MultGC/ModGC BackTwo capsules, CallGC gates, plus BitShift >>, ModInv, PointDouble/Add λ, VecDot, Xor)
  and live exploded binary DataVec trit towers executing real F# bit math.
"""

import json
import math
import multiprocessing as mp
import os
import pathlib
import subprocess
import sys
import textwrap
import time
from typing import Any, Dict, List, Optional, Tuple

import cairo
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

W, H = 1080, 1920
FPS = 30

ROOT = pathlib.Path(__file__).resolve().parent
PRIME_ROOT = ROOT.parent
TRACES_DIR = PRIME_ROOT / "visualizer" / "traces"
FONTS_DIR = PRIME_ROOT / "visualizer" / "fonts"
TIMELINES_PATH = ROOT / "scripts" / "timelines.json"
OUT_DIR = ROOT / "renders"

# Exact Unity Prime TRON Palette (Settings.cs lines 320-353)
BG_TOP = (0, 16, 56)
BG_MID = (0, 25, 84)
BG_BOT = (0, 11, 38)
CYAN = (88, 213, 255)
ICE = (170, 200, 255)
BRIGHT = (232, 245, 255)
DIM = (62, 92, 152)
CORAL = (255, 112, 128)
MINT = (107, 255, 199)
GOLD = (255, 212, 112)

# Beat choreography: which function to zoom into & open (and which trace range to play during that beat!)
# Format: mode -> (focus_fn_key_or_None, trace_start_frac, trace_end_frac, zoom_level)
BEAT_CHOREOGRAPHY: Dict[str, Tuple[Optional[str], float, float, float]] = {
    # Episode 1: RSA & Prime Factoring (70 trace events)
    "intro_rsa":       (None,                  0.00, 0.08, 1.00),
    "radial_overview": (None,                  0.05, 0.16, 1.00),
    "fsharp_rewrite":  ("UTILITY.modPow",      0.16, 0.34, 1.00),  # wide shot showing 6-coin modPow stack + padded wires!
    "miller_rabin":    ("UTILITY.millerRabin", 0.08, 0.42, 1.62),  # ZOOM & OPEN millerRabin AST + bit math!
    "rsa_trapdoor":    ("RSA.keygen",          0.42, 0.56, 1.56),  # ZOOM & OPEN keygen AST + p*q trapdoor!
    "rsa_encrypt":     ("UTILITY.modPow",      0.66, 0.84, 1.58),  # ZOOM & OPEN modPow AST + 6-coin stack + binary squaring!
    "rsa_decrypt":     (None,                  0.82, 0.89, 1.00),  # wide shot showing full radial open-channel return
    "factor_attack":   ("UTILITY.factorRho",   0.89, 0.99, 1.58),  # ZOOM & OPEN factorRho AST + Pollard Rho collapse!
    "rsa_to_ecc":      (None,                  0.92, 1.00, 1.00),

    # Episode 2: Elliptic Curve Cryptography (170 trace events)
    "ecc_intro":       (None,                  0.00, 0.08, 1.00),
    "ecc_arch":        (None,                  0.06, 0.22, 1.00),  # wide shot with padded center-to-center wires + scalarMul coins
    "ecc_tangent":     ("CURVE.pointDouble",   0.10, 0.28, 1.62),  # ZOOM & OPEN pointDouble AST (λ slope-reflector + modInv)!
    "ecc_chord":       ("CURVE.pointAdd",      0.24, 0.40, 1.62),  # ZOOM & OPEN pointAdd AST (chord λ + reflection)!
    "ecc_field":       ("FIELD.modInv",        0.34, 0.50, 1.60),  # ZOOM & OPEN FIELD.modInv Bezout reducer!
    "ecc_alice":       ("CURVE.scalarMul",     0.12, 0.32, 1.58),  # ZOOM & OPEN scalarMul AST + 6-coin stack + 10011_2 bit peeling!
    "ecc_bob":         (None,                  0.38, 0.62, 1.00),  # wide shot showing full radial network + Bob coin stacks!
    "ecc_shared":      (None,                  0.62, 0.92, 1.00),  # wide shot showing Alice & Bob sharedSecret conduits!
    "ecc_ecies":       ("ECDH.eciesSend",      0.90, 0.99, 1.58),  # ZOOM & OPEN eciesSend AST + XOR bit masking!
    "ecc_to_lattice":  (None,                  0.94, 1.00, 1.00),

    # Episode 3: Factoring vs Curves vs Vector Lattices (22 trace events)
    "lat_intro":       (None,                  0.00, 0.14, 1.00),
    "lat_compare":     ("FACTOR.factorRSA",    0.04, 0.22, 1.58),  # ZOOM & OPEN factorRSA vs ECDLP barrier
    "lat_quantum":     (None,                  0.16, 0.28, 1.00),
    "lat_grid":        (None,                  0.26, 0.45, 1.00),  # wide shot showing LATTICE cell + padded wires
    "lat_bases":       (None,                  0.32, 0.68, 1.00),  # wide shot showing 4-coin gaussReduce stack!
    "lat_gauss":       ("LATTICE.gaussReduce", 0.30, 0.78, 1.58),  # ZOOM & OPEN gaussReduce AST + VecDot <u,v> projection!
    "lat_highdim":     (None,                  0.70, 0.86, 1.00),
    "lat_lwe":         ("LATTICE.lweEncrypt",  0.78, 0.99, 1.58),  # ZOOM & OPEN lweEncrypt AST + noisy bit addition!
    "lat_outro":       (None,                  0.85, 1.00, 1.00),
}


def rgb01(c: Tuple[int, int, int]) -> Tuple[float, float, float]:
    return (c[0] / 255.0, c[1] / 255.0, c[2] / 255.0)


def clamp(v: float, lo: float = 0.0, hi: float = 1.0) -> float:
    return max(lo, min(hi, v))


def ease_in_out(t: float) -> float:
    t = clamp(t)
    return t * t * (3.0 - 2.0 * t)


def norm_angle(a: float) -> float:
    while a > math.pi:
        a -= math.tau
    while a < -math.pi:
        a += math.tau
    return a


def arc_points(cx: float, cy: float, r: float, a0: float, a1: float, steps: int = 20) -> List[Tuple[float, float]]:
    diff = norm_angle(a1 - a0)
    n = max(4, int(math.ceil((abs(diff) / math.pi) * steps)))
    return [(cx + r * math.cos(a0 + diff * i / n), cy + r * math.sin(a0 + diff * i / n)) for i in range(n + 1)]


def sample_polyline(pts: List[Tuple[float, float]], t: float) -> Tuple[float, float]:
    if not pts:
        return (0.0, 0.0)
    if len(pts) == 1:
        return pts[0]
    lens = [math.hypot(pts[i + 1][0] - pts[i][0], pts[i + 1][1] - pts[i][1]) for i in range(len(pts) - 1)]
    total = sum(lens)
    if total <= 1e-6:
        return pts[0]
    target = clamp(t) * total
    for i, l in enumerate(lens):
        if target <= l or i == len(lens) - 1:
            f = target / l if l > 1e-6 else 0.0
            return (pts[i][0] + (pts[i + 1][0] - pts[i][0]) * f, pts[i][1] + (pts[i + 1][1] - pts[i][1]) * f)
        target -= l
    return pts[-1]


def load_fonts() -> Dict[str, ImageFont.FreeTypeFont]:
    flynn = str(FONTS_DIR / "FLYNN.OTF")
    framd = str(FONTS_DIR / "FRAMD.TTF")
    roboto = str(FONTS_DIR / "ROBOTO-THIN.TTF")
    mono_candidates = [
        "/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf",
        "/usr/share/fonts/truetype/liberation/LiberationMono-Regular.ttf",
        framd,
    ]
    mono = next((p for p in mono_candidates if os.path.exists(p)), framd)
    return {
        "flynn_xl": ImageFont.truetype(flynn, 46),
        "flynn_lg": ImageFont.truetype(flynn, 30),
        "flynn_md": ImageFont.truetype(flynn, 24),
        "flynn_sm": ImageFont.truetype(flynn, 19),
        "title": ImageFont.truetype(framd, 25),
        "sub": ImageFont.truetype(framd, 19),
        "label": ImageFont.truetype(framd, 18),
        "label_sm": ImageFont.truetype(framd, 15),
        "label_xs": ImageFont.truetype(framd, 13),
        "caption": ImageFont.truetype(framd, 33),
        "mono": ImageFont.truetype(mono, 20),
        "mono_sm": ImageFont.truetype(mono, 16),
        "mono_xs": ImageFont.truetype(mono, 13),
        "mono_lg": ImageFont.truetype(mono, 24),
        "thin": ImageFont.truetype(roboto, 22),
    }


def build_background() -> np.ndarray:
    y = np.linspace(0.0, 1.0, H, dtype=np.float32)[:, None]
    bg = np.zeros((H, W, 3), dtype=np.float32)
    for ch in range(3):
        top_v, mid_v, bot_v = BG_TOP[ch], BG_MID[ch], BG_BOT[ch]
        bg[:, :, ch] = np.where(
            y < 0.45,
            top_v + (mid_v - top_v) * (y / 0.45),
            mid_v + (bot_v - mid_v) * ((y - 0.45) / 0.55),
        )
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    r1 = np.exp(-(((xx - W * 0.5) ** 2 + (yy - 520.0) ** 2) / (2.0 * 320.0 ** 2)))
    r2 = np.exp(-(((xx - W * 0.5) ** 2 + (yy - 1290.0) ** 2) / (2.0 * 340.0 ** 2)))
    bg[:, :, 0] += 8.0 * (r1 + r2)
    bg[:, :, 1] += 22.0 * (r1 + r2)
    bg[:, :, 2] += 48.0 * (r1 + r2)
    grid_step = 45
    bg[::grid_step, :, 1] += 10.0
    bg[::grid_step, :, 2] += 22.0
    bg[:, ::grid_step, 1] += 10.0
    bg[:, ::grid_step, 2] += 22.0
    return np.clip(bg, 0, 255).astype(np.uint8)


def compute_radial_layout(scene: Dict[str, Any]) -> Dict[str, Any]:
    """Compute Eukaryotic radial layout + strict padded polar/direct wire routing."""
    cx, cy = W * 0.5, 526.0
    orbit_r = 258.0
    pub_r = 122.0
    priv_r = 62.0
    nuc_r = 15.0
    wire_pad = 6.0

    angles = [-math.pi / 2.0, 5.0 * math.pi / 6.0, math.pi / 6.0]
    node_pos: Dict[str, Dict[str, Any]] = {
        "MAIN.main": {"x": cx, "y": cy, "r": 18.0, "module": "MAIN", "fn": "main", "privacy": "public", "mem_r": 0.0, "angle": 0.0}
    }
    objs = []
    obj_map = {}

    for idx, mod in enumerate(scene["modules"]):
        ang = angles[idx % len(angles)]
        ox = cx + orbit_r * math.cos(ang)
        oy = cy + orbit_r * math.sin(ang)
        toward = math.atan2(cy - oy, cx - ox)

        pub_fns = [f for f in mod["functions"] if f["privacy"] == "public"]
        priv_fns = [f for f in mod["functions"] if f["privacy"] == "private"]

        def place_arc(fns: List[Dict[str, Any]], rad: float, spread: float, priv: str):
            out = []
            n = len(fns)
            for i, f in enumerate(fns):
                t = 0.0 if n == 1 else (i / (n - 1) - 0.5)
                a = toward + t * spread
                fx = ox + rad * math.cos(a)
                fy = oy + rad * math.sin(a)
                item = {
                    **f, "x": fx, "y": fy, "angle": a, "r": 16.0,
                    "module": mod["id"], "mem_r": rad, "ox": ox, "oy": oy, "toward": toward, "privacy": priv
                }
                node_pos[f"{mod['id']}.{f['name']}"] = item
                out.append(item)
            return out

        pub_nodes = place_arc(pub_fns, pub_r, min(1.48, 0.42 * max(1, len(pub_fns) - 1)), "public")
        priv_nodes = place_arc(priv_fns, priv_r, min(1.62, 0.54 * max(1, len(priv_fns) - 1)), "private")
        obj = {
            "mod": mod, "ox": ox, "oy": oy, "toward": toward,
            "pub_r": pub_r, "priv_r": priv_r, "nuc_r": nuc_r,
            "pub_nodes": pub_nodes, "priv_nodes": priv_nodes,
        }
        objs.append(obj)
        obj_map[mod["id"]] = obj

    # Build padded polar/radial direct routes for every call edge
    cell_lanes: Dict[str, int] = {}
    bridge_lanes: Dict[str, int] = {}

    def next_lane(k: str) -> int:
        c = cell_lanes.get(k, 0)
        cell_lanes[k] = c + 1
        return c

    def next_bridge(a: str, b: str) -> int:
        k = f"{a}|{b}" if a < b else f"{b}|{a}"
        c = bridge_lanes.get(k, 0)
        bridge_lanes[k] = c + 1
        return c

    routes = []
    for raw in scene["edges"]:
        m1, f1, m2, f2 = raw if isinstance(raw, list) else (raw["Item1"], raw["Item2"], raw["Item3"], raw["Item4"])
        a = node_pos.get(f"{m1}.{f1}")
        b = node_pos.get(f"{m2}.{f2}")
        if not a or not b:
            continue
        pts: List[Tuple[float, float]] = []

        if m1 == "MAIN":
            o2 = obj_map[m2]
            lane = next_lane(f"{m2}.pub")
            track_r = o2["pub_r"] + 20.0 + lane * wire_pad
            ray_a = o2["toward"]
            pts.append((cx, cy))
            pts.append((o2["ox"] + track_r * math.cos(ray_a), o2["oy"] + track_r * math.sin(ray_a)))
            pts.extend(arc_points(o2["ox"], o2["oy"], track_r, ray_a, b["angle"]))
            pts.append((b["x"], b["y"]))
        elif m1 == m2 and f1 == f2:
            # Recursive self-loop wrapping around function rotor
            o1 = obj_map[m1]
            lane = next_lane(f"{m1}.{a['privacy']}")
            track_r = a["mem_r"] + 24.0 + lane * wire_pad
            da = 0.16
            pts.append((a["x"] + math.cos(a["angle"] + da) * a["r"], a["y"] + math.sin(a["angle"] + da) * a["r"]))
            pts.extend(arc_points(o1["ox"], o1["oy"], track_r, a["angle"] + da, a["angle"] - da, 14))
            pts.append((a["x"] + math.cos(a["angle"] - da) * a["r"], a["y"] + math.sin(a["angle"] - da) * a["r"]))
        elif m1 == m2:
            o1 = obj_map[m1]
            if a["privacy"] == b["privacy"]:
                lane = next_lane(f"{m1}.{a['privacy']}")
                track_r = a["mem_r"] + 18.0 + lane * wire_pad
                pts.append((a["x"], a["y"]))
                pts.append((o1["ox"] + track_r * math.cos(a["angle"]), o1["oy"] + track_r * math.sin(a["angle"])))
                pts.extend(arc_points(o1["ox"], o1["oy"], track_r, a["angle"], b["angle"]))
                pts.append((b["x"], b["y"]))
            else:
                # Pub <-> Priv edge conduit radial hop
                l1 = next_lane(f"{m1}.{a['privacy']}")
                l2 = next_lane(f"{m1}.{b['privacy']}")
                r1 = a["mem_r"] + (16.0 if a["privacy"] == "private" else -18.0) + l1 * wire_pad * 0.7
                r2 = b["mem_r"] + (16.0 if b["privacy"] == "private" else -18.0) + l2 * wire_pad * 0.7
                side = 0.90 if norm_angle(a["angle"] - o1["toward"]) >= 0 else -0.90
                edge_a = o1["toward"] + side
                pts.append((a["x"], a["y"]))
                pts.append((o1["ox"] + r1 * math.cos(a["angle"]), o1["oy"] + r1 * math.sin(a["angle"])))
                pts.extend(arc_points(o1["ox"], o1["oy"], r1, a["angle"], edge_a))
                pts.append((o1["ox"] + r2 * math.cos(edge_a), o1["oy"] + r2 * math.sin(edge_a)))
                pts.extend(arc_points(o1["ox"], o1["oy"], r2, edge_a, b["angle"]))
                pts.append((b["x"], b["y"]))
        else:
            # Direct center-to-center inter-cell bridge with padded parallel bridge lanes!
            o1, o2 = obj_map[m1], obj_map[m2]
            l1 = next_lane(f"{m1}.pub")
            l2 = next_lane(f"{m2}.pub")
            blane = next_bridge(m1, m2)
            r1 = o1["pub_r"] + 20.0 + l1 * wire_pad
            r2 = o2["pub_r"] + 20.0 + l2 * wire_pad
            dx = o2["ox"] - o1["ox"]
            dy = o2["oy"] - o1["oy"]
            ang12 = math.atan2(dy, dx)
            ang21 = math.atan2(-dy, -dx)
            off = (blane - 1.0) * wire_pad
            da1 = math.atan2(off, r1)
            da2 = math.atan2(-off, r2)
            p_exit = (o1["ox"] + r1 * math.cos(ang12 + da1), o1["oy"] + r1 * math.sin(ang12 + da1))
            p_enter = (o2["ox"] + r2 * math.cos(ang21 + da2), o2["oy"] + r2 * math.sin(ang21 + da2))
            pts.append((a["x"], a["y"]))
            pts.append((o1["ox"] + r1 * math.cos(a["angle"]), o1["oy"] + r1 * math.sin(a["angle"])))
            pts.extend(arc_points(o1["ox"], o1["oy"], r1, a["angle"], ang12 + da1))
            pts.append(p_exit)
            pts.append(p_enter)
            pts.extend(arc_points(o2["ox"], o2["oy"], r2, ang21 + da2, b["angle"]))
            pts.append((b["x"], b["y"]))

        routes.append({"from_key": f"{m1}.{f1}", "to_key": f"{m2}.{f2}", "pts": pts})

    return {"cx": cx, "cy": cy, "node_pos": node_pos, "objs": objs, "routes": routes}


def world_to_screen(wx: float, wy: float, cam_x: float, cam_y: float, zoom: float, view_cx: float, view_cy: float) -> Tuple[float, float]:
    return (view_cx + (wx - cam_x) * zoom, view_cy + (wy - cam_y) * zoom)


def draw_panel_frame(ctx: cairo.Context, x: float, y: float, w: float, h: float, accent=CYAN):
    ctx.save()
    ctx.set_source_rgba(0.0, 0.06, 0.21, 0.62)
    ctx.rectangle(x, y, w, h)
    ctx.fill()
    ctx.set_source_rgba(*rgb01(accent), 0.38)
    ctx.set_line_width(1.6)
    ctx.rectangle(x, y, w, h)
    ctx.stroke()
    tl = 18.0
    ctx.set_source_rgba(*rgb01(accent), 0.92)
    ctx.set_line_width(2.6)
    for cx0, cy0, dx, dy in [(x, y, 1, 1), (x + w, y, -1, 1), (x, y + h, 1, -1), (x + w, y + h, -1, -1)]:
        ctx.move_to(cx0, cy0 + dy * tl)
        ctx.line_to(cx0, cy0)
        ctx.line_to(cx0 + dx * tl, cy0)
        ctx.stroke()
    ctx.restore()


def draw_coin_stack_rotor(
    ctx: cairo.Context,
    glow_ctx: cairo.Context,
    draw_txt: ImageDraw.ImageDraw,
    fonts: Dict[str, ImageFont.FreeTypeFont],
    sx: float,
    sy: float,
    r: float,
    coins: int,
    active: bool,
    label: str,
    angle: float,
    accent=CYAN,
):
    """Draw base function globule + 3D stacked invocation coins (SmartClone!) in screen coords."""
    coins = max(0, min(6, coins))
    dx_step = 1.6 * (r / 16.0)
    dy_step = -5.2 * (r / 16.0)

    for c in range(coins + 1):
        cx = sx + c * dx_step
        cy = sy + c * dy_step
        is_top = (c == coins)
        ry = r * (0.84 if coins > 0 else 1.0)

        for target, is_glow in ((ctx, False), (glow_ctx, True)):
            if is_glow and not (is_top and (active or coins > 0)):
                continue
            target.save()
            target.translate(cx, cy)

            # Cylindrical dark coin rim skirt beneath each stacked coin
            if c > 0 and not is_glow:
                target.save()
                target.translate(0, 2.8 * (r / 16.0))
                target.scale(1.0, ry / r)
                target.arc(0, 0, r * 1.01, 0, math.tau)
                target.set_source_rgba(0.05, 0.14, 0.36, 0.95)
                target.fill_preserve()
                target.set_source_rgba(*rgb01(ICE), 0.85)
                target.set_line_width(1.2)
                target.stroke()
                target.restore()

            # Top disc face
            target.save()
            target.scale(1.0, ry / r)
            target.arc(0, 0, r, 0, math.tau)
            if is_top and active:
                target.set_source_rgba(*rgb01(accent if is_glow else BRIGHT), 0.94 if not is_glow else 0.78)
            elif is_top and coins > 0:
                target.set_source_rgba(*rgb01(CYAN if is_glow else (140, 192, 248)), 0.90 if not is_glow else 0.50)
            elif not is_top:
                target.set_source_rgba(0.45, 0.66, 0.92, 0.88)
            else:
                target.set_source_rgba(0.24, 0.31, 0.50, 0.85)
            target.fill_preserve()
            target.set_line_width(2.6 if (is_top and active) else 1.3)
            target.set_source_rgba(*rgb01(BRIGHT if (is_top and active) else (105, 152, 222)), 0.95)
            target.stroke()

            if is_top and not is_glow:
                # 3 radial dark blades (IOGC flippers)
                for k in range(3):
                    a0 = angle + k * (math.tau / 3.0) + 0.19
                    a1 = a0 + (math.tau / 3.0) - 0.38
                    target.move_to(0, 0)
                    target.arc(0, 0, r * 0.78, a0, a1)
                    target.close_path()
                    target.set_source_rgba(0.04, 0.13, 0.36, 0.96)
                    target.fill()
            target.restore()
            target.restore()

    top_x = sx + coins * dx_step
    top_y = sy + coins * dy_step
    if coins >= 2:
        draw_txt.text((top_x, top_y - r - 8), f"x{coins}", font=fonts["mono_xs"], fill=GOLD, anchor="mm")

    off = r + 13.0
    tx = sx + math.cos(angle) * off
    ty = sy + math.sin(angle) * off
    anc = "lm" if math.cos(angle) >= -0.15 else "rm"
    draw_txt.text((tx, ty), label, font=fonts["label_sm"], fill=BRIGHT if active else (105, 198, 238), anchor=anc)


def draw_ast_machine_cairo(
    ctx: cairo.Context,
    glow_ctx: cairo.Context,
    draw_txt: ImageDraw.ImageDraw,
    fonts: Dict[str, ImageFont.FreeTypeFont],
    x: float,
    y: float,
    op: str,
    label: str,
    detail: str,
    active: bool,
    t_sec: float,
    accent=CYAN,
):
    """Draw authentic Unity Prime functional math machine geometry at screen (x, y)."""
    col = BRIGHT if active else ICE
    stroke_col = accent if active else (115, 185, 245)

    for target, is_glow in ((ctx, False), (glow_ctx, True)):
        if is_glow and not active:
            continue
        target.save()
        target.translate(x, y)

        if op == "comp":
            # Unity CompGC: diamond <> + left/right wing pods + twin sockets + tilting '='
            d = 21.0
            target.move_to(0, -d); target.line_to(d, 0); target.line_to(0, d); target.line_to(-d, 0); target.close_path()
            if not is_glow:
                target.set_source_rgba(0.06, 0.18, 0.44, 0.92); target.fill_preserve()
            target.set_source_rgba(*rgb01(stroke_col), 0.95); target.set_line_width(3.4 if is_glow else 2.0); target.stroke()
            # Wing pods & twin bit-sockets
            for s in (-1.0, 1.0):
                target.new_sub_path()
                if s > 0:
                    target.arc(s * (d + 13), 0, 9.5, -math.pi * 0.55, math.pi * 0.55)
                else:
                    target.arc(s * (d + 13), 0, 9.5, math.pi * 0.45, math.pi * 1.55)
                target.set_source_rgba(*rgb01(stroke_col), 0.85); target.set_line_width(1.6); target.stroke()
                target.arc(s * (d + 13), 0, 4.0, 0, math.tau)
                target.set_source_rgba(*rgb01(GOLD), 0.95); target.set_line_width(1.6); target.stroke()
            # Tilting '=' bars inside diamond
            tilt = math.sin(t_sec * 4.5) * 0.28 if active else 0.0
            target.save(); target.rotate(tilt)
            target.move_to(-8, -3.5); target.line_to(8, -3.5)
            target.move_to(-8, 3.5); target.line_to(8, 3.5)
            target.set_source_rgba(*rgb01(MINT), 0.98); target.set_line_width(2.6); target.stroke()
            target.restore()

        elif op == "call":
            # Unity CallGC: triangle + chevron switch
            target.move_to(0, -19); target.line_to(20, 15); target.line_to(-20, 15); target.close_path()
            if not is_glow:
                target.set_source_rgba(0.05, 0.19, 0.42, 0.92); target.fill_preserve()
            target.set_source_rgba(*rgb01(MINT), 0.95); target.set_line_width(3.2 if is_glow else 2.0); target.stroke()
            target.move_to(-6, -2); target.line_to(6, 4); target.line_to(-6, 10)
            target.set_source_rgba(*rgb01(BRIGHT), 0.95); target.set_line_width(2.2); target.stroke()

        elif op in ("ecdouble", "ecadd"):
            # Prime-grammar Elliptic Slope-Reflector: diamond + dashed mirror bar + λ
            target.move_to(0, -21); target.line_to(26, 0); target.line_to(0, 21); target.line_to(-26, 0); target.close_path()
            if not is_glow:
                target.set_source_rgba(0.05, 0.20, 0.44, 0.92); target.fill_preserve()
            target.set_source_rgba(*rgb01(MINT), 0.95); target.set_line_width(3.4 if is_glow else 2.0); target.stroke()
            target.set_dash([4, 3])
            target.move_to(-22, 0); target.line_to(22, 0)
            target.set_source_rgba(*rgb01(GOLD), 0.95); target.set_line_width(1.6); target.stroke()
            target.set_dash([])

        elif op == "vecdot":
            # Prime-grammar Lattice Vector Dot Projector
            target.rectangle(-26, -16, 52, 32)
            if not is_glow:
                target.set_source_rgba(0.07, 0.18, 0.44, 0.92); target.fill_preserve()
            target.set_source_rgba(*rgb01(GOLD), 0.95); target.set_line_width(3.2 if is_glow else 2.0); target.stroke()

        else:
            # Unity BackTwo capsule <=) for add, sub, mult, mod, bitshift, modinv, xor, lit
            target.move_to(0, -21)
            target.line_to(18, -8)
            target.line_to(18, 7)
            target.arc(0, 7, 18, 0, math.pi)
            target.line_to(-18, -8)
            target.close_path()
            if not is_glow:
                target.set_source_rgba(0.06, 0.17, 0.42, 0.92); target.fill_preserve()
            target.set_source_rgba(*rgb01(stroke_col), 0.95); target.set_line_width(3.2 if is_glow else 1.9); target.stroke()

            if not is_glow:
                target.set_source_rgba(*rgb01(BRIGHT), 0.96); target.set_line_width(2.4)
                if op == "add":
                    target.move_to(-7, 1); target.line_to(7, 1); target.move_to(0, -6); target.line_to(0, 8); target.stroke()
                    # Carry ring pulsing above
                    target.arc(0, -13, 3.6, 0, math.tau); target.set_source_rgba(*rgb01(GOLD), 0.9); target.set_line_width(1.5); target.stroke()
                elif op == "sub":
                    target.move_to(-8, 1); target.line_to(8, 1); target.stroke()
                elif op == "mult":
                    target.arc(0, 0, 4.4, 0, math.tau); target.fill()
                    target.arc(0, 14, 5.2, 0, math.tau); target.set_source_rgba(*rgb01(GOLD), 0.95); target.set_line_width(1.6); target.stroke()
                elif op == "mod":
                    target.move_to(-7, 8); target.line_to(7, -6); target.stroke()
                    target.arc(-6, -4, 2.4, 0, math.tau); target.fill()
                    target.arc(6, 6, 2.4, 0, math.tau); target.fill()
                elif op == "xor":
                    target.arc(0, 1, 7.2, 0, math.tau); target.stroke()
                    target.move_to(-7, 1); target.line_to(7, 1); target.move_to(0, -6); target.line_to(0, 8); target.stroke()

        target.restore()

    # Text glyphs inside specialized machines
    if op in ("ecdouble", "ecadd"):
        draw_txt.text((x, y - 1), "λ", font=fonts["mono"], fill=BRIGHT, anchor="mm")
    elif op == "vecdot":
        draw_txt.text((x, y), "<u,v>", font=fonts["mono_xs"], fill=GOLD, anchor="mm")
    elif op == "bitshift":
        draw_txt.text((x, y + 2), ">>", font=fonts["mono_sm"], fill=MINT, anchor="mm")
    elif op == "modinv":
        draw_txt.text((x, y + 2), "a^-1", font=fonts["mono_xs"], fill=GOLD, anchor="mm")
    elif op == "lit":
        draw_txt.text((x, y + 2), label[:4], font=fonts["mono_xs"], fill=BRIGHT, anchor="mm")

    draw_txt.text((x, y + 34), label[:18], font=fonts["mono_xs"], fill=BRIGHT, anchor="mm")
    if detail:
        draw_txt.text((x, y + 48), detail[:22], font=fonts["label_xs"], fill=CYAN, anchor="mm")


def draw_exploded_ast_and_bitmath(
    ctx: cairo.Context,
    glow_ctx: cairo.Context,
    draw_txt: ImageDraw.ImageDraw,
    fonts: Dict[str, ImageFont.FreeTypeFont],
    fn_node: Dict[str, Any],
    anchor_sx: float,
    anchor_sy: float,
    explode_t: float,
    bit_op: Optional[Dict[str, Any]],
    t_sec: float,
    accent=CYAN,
):
    """Draw the opened AST expression call tree + live Exploded Binary Trit Bit-Math Chamber inside upper stage."""
    if explode_t <= 0.05 or not fn_node.get("ast"):
        return

    # Position the open AST chamber neatly inside upper stage (y = 335..812) so nothing ever clips!
    box_x, box_y, box_w, box_h = 54.0, 336.0, W - 108.0, 476.0
    ast_w = 640.0 if bit_op else (box_w - 28.0)

    # Translucent Tron chamber backdrop
    ctx.save()
    ctx.set_source_rgba(0.0, 0.05, 0.19, 0.90 * explode_t)
    ctx.rectangle(box_x, box_y, box_w, box_h)
    ctx.fill()
    ctx.set_source_rgba(*rgb01(accent), 0.72 * explode_t)
    ctx.set_line_width(2.0)
    ctx.rectangle(box_x, box_y, box_w, box_h)
    ctx.stroke()
    ctx.restore()

    # Connecting glowing tether from zoomed IOGC rotor into the opened AST chamber
    for target, lw in ((ctx, 2.4), (glow_ctx, 5.0)):
        target.move_to(anchor_sx, anchor_sy + 24)
        target.line_to(box_x + ast_w * 0.5, box_y)
        target.set_source_rgba(*rgb01(accent), 0.9 * explode_t)
        target.set_line_width(lw)
        target.stroke()

    draw_txt.text((box_x + 18, box_y + 20), f"OPEN FUNCTION AST // {fn_node['module']}.{fn_node['name']}({', '.join(fn_node.get('parameters', []))})", font=fonts["mono_sm"], fill=MINT, anchor="lm")

    # Layout AST cleanly up to 3 visible depth levels with crisp spacing
    nodes: List[Dict[str, Any]] = []
    links: List[Tuple[Dict[str, Any], Dict[str, Any]]] = []

    def layout_ast(ast: Dict[str, Any], depth: int, xc: float, span: float) -> Dict[str, Any]:
        yy = box_y + 72.0 + depth * 124.0
        item = {"ast": ast, "x": xc, "y": yy, "depth": depth}
        nodes.append(item)
        kids = ast.get("children") or []
        if kids and depth < 2:
            sub = span / len(kids)
            for i, ch in enumerate(kids):
                child_x = xc - span * 0.5 + sub * (i + 0.5)
                c_item = layout_ast(ch, depth + 1, child_x, max(120.0, sub * 0.92))
                links.append((item, c_item))
        return item

    layout_ast(fn_node["ast"], 0, box_x + ast_w * 0.5, ast_w - 40.0)

    # Orthogonal/radial AST edges routed cleanly BELOW parent labels (never crossing text!)
    for p, c in links:
        mid_y = p["y"] + 74.0
        for target, lw in ((ctx, 1.8), (glow_ctx, 3.2)):
            target.move_to(p["x"], p["y"] + 58.0)
            target.line_to(p["x"], mid_y)
            target.line_to(c["x"], mid_y)
            target.line_to(c["x"], c["y"] - 24.0)
            target.set_source_rgba(*rgb01(CYAN), 0.80 * explode_t)
            target.set_line_width(lw)
            target.stroke()

    for idx, n in enumerate(nodes):
        ast = n["ast"]
        is_hit = bool(bit_op and ast["op"] == bit_op["op"]) or (idx == 0)
        draw_ast_machine_cairo(ctx, glow_ctx, draw_txt, fonts, n["x"], n["y"], ast["op"], ast["label"], ast.get("detail", ""), is_hit, t_sec, accent=accent)

    # Right sub-chamber: Live Exploded Binary Trit Towers (DataVec bit math!)
    if bit_op:
        bx = box_x + ast_w + 14.0
        by = box_y + 14.0
        bw = box_w - ast_w - 28.0
        bh = box_h - 28.0

        ctx.save()
        ctx.set_source_rgba(0.01, 0.09, 0.28, 0.92 * explode_t)
        ctx.rectangle(bx, by, bw, bh)
        ctx.fill()
        ctx.set_source_rgba(*rgb01(MINT), 0.65 * explode_t)
        ctx.set_line_width(1.6)
        ctx.rectangle(bx, by, bw, bh)
        ctx.stroke()
        ctx.restore()

        draw_txt.text((bx + bw * 0.5, by + 22), f"BINARY BIT MATH: {bit_op['op'].upper()}", font=fonts["mono_sm"], fill=MINT, anchor="mm")

        # Animated active bit scan level rising bottom -> top (LSB -> MSB like Comparer/Adder.Rise!)
        n_bits = 8
        scan_bit = int((t_sec * 3.5) % n_bits)
        cols = [
            (bit_op["lhsLabel"], bit_op["lhsVal"], bit_op["lhsBits"], ICE),
            (bit_op["rhsLabel"], bit_op["rhsVal"], bit_op["rhsBits"], GOLD),
            (bit_op["resLabel"], bit_op["resVal"], bit_op["resBits"], MINT),
        ]
        col_xs = [bx + bw * 0.20, bx + bw * 0.50, bx + bw * 0.80]
        base_y = by + bh - 82.0
        step_y = 32.0

        # Glowing horizontal bit-scanner beam connecting all 3 stacks at active bit height!
        scan_y = base_y - scan_bit * step_y
        for target, lw in ((ctx, 1.8), (glow_ctx, 4.2)):
            target.move_to(bx + 18, scan_y)
            target.line_to(bx + bw - 18, scan_y)
            target.set_source_rgba(*rgb01(GOLD), 0.65 * explode_t)
            target.set_line_width(lw)
            target.stroke()

        for ci, (clbl, cval, cbits, ccol) in enumerate(cols):
            cx_col = col_xs[ci]
            bstr = "".join(ch for ch in str(cbits) if ch in "01")[-n_bits:].rjust(n_bits, "0")
            for bi in range(n_bits):
                bit_ch = bstr[n_bits - 1 - bi]  # LSB at bottom
                ty = base_y - bi * step_y
                is_one = (bit_ch == "1")
                is_scan = (bi == scan_bit)
                for target, is_glow in ((ctx, False), (glow_ctx, True)):
                    if is_glow and not (is_one or is_scan):
                        continue
                    target.save()
                    target.translate(cx_col, ty)
                    target.scale(1.0, 0.38)
                    target.arc(0, 0, 22.0 if is_scan else 19.0, 0, math.tau)
                    if is_one:
                        target.set_source_rgba(*rgb01(ccol), 0.94 if not is_glow else 0.55)
                    else:
                        target.set_source_rgba(0.14, 0.24, 0.46, 0.72)
                    target.fill_preserve()
                    target.set_source_rgba(*rgb01(BRIGHT if (is_one or is_scan) else DIM), 0.9)
                    target.set_line_width(2.0 if is_scan else 1.2)
                    target.stroke()
                    target.restore()
                draw_txt.text((cx_col, ty), bit_ch, font=fonts["mono_xs"], fill=(0, 20, 62) if is_one else ICE, anchor="mm")

            draw_txt.text((cx_col, base_y + 24), f"{clbl[:7]}", font=fonts["mono_xs"], fill=ccol, anchor="mm")
            draw_txt.text((cx_col, base_y + 42), f"={cval}", font=fonts["mono_xs"], fill=BRIGHT, anchor="mm")

        note_lines = textwrap.wrap(bit_op.get("note", ""), width=26)[:2]
        draw_txt.multiline_text((bx + bw * 0.5, by + bh - 18), "\n".join(note_lines), font=fonts["label_xs"], fill=BRIGHT, anchor="mm", align="center")


def draw_radial_stage(
    ctx: cairo.Context,
    glow_ctx: cairo.Context,
    draw_txt: ImageDraw.ImageDraw,
    glow_txt: ImageDraw.ImageDraw,
    fonts: Dict[str, ImageFont.FreeTypeFont],
    scene: Dict[str, Any],
    layout: Dict[str, Any],
    ev_idx: int,
    sub_p: float,
    t_sec: float,
    focus_fn_key: Optional[str],
    zoom_level: float,
    beat_p: float,
    alert_mode: bool = False,
):
    events = scene["events"]
    ev = events[ev_idx % len(events)]
    from_key = f"{ev['fromModule']}.{ev['fromFn']}"
    to_key = f"{ev['toModule']}.{ev['toFn']}"
    stacks = ev.get("stackCounts") or {}
    accent = CORAL if alert_mode else CYAN

    # Upper panel bounds & clip
    px0, py0, pw, ph = 34.0, 170.0, W - 68.0, 750.0
    view_cx, view_cy = W * 0.5, 498.0
    draw_panel_frame(ctx, px0, py0, pw, ph, accent=accent)

    # Smooth camera zoom-in at start of beat, hold while open, smooth zoom-out near end
    focus_node = layout["node_pos"].get(focus_fn_key) if focus_fn_key else None
    if focus_node and zoom_level > 1.05:
        z_in = ease_in_out(clamp(beat_p / 0.16))
        z_out = ease_in_out(clamp((1.0 - beat_p) / 0.12))
        z_env = min(z_in, z_out)
        cam_zoom = 1.0 + (zoom_level - 1.0) * z_env
        # Place zoomed function rotor nicely at upper-center (y ~ 275) so opened AST fits below it!
        target_wx = focus_node["x"]
        target_wy = focus_node["y"] + 135.0
        cam_x = view_cx + (target_wx - view_cx) * z_env
        cam_y = view_cy + (target_wy - view_cy) * z_env
        explode_t = ease_in_out(clamp((beat_p - 0.12) / 0.14)) * ease_in_out(clamp((0.92 - beat_p) / 0.12))
    else:
        cam_zoom = 1.0
        cam_x, cam_y = view_cx, view_cy
        explode_t = 0.0

    def to_scr(wx: float, wy: float) -> Tuple[float, float]:
        return world_to_screen(wx, wy, cam_x, cam_y, cam_zoom, view_cx, view_cy)

    # Clip Cairo drawing to upper panel interior
    for target in (ctx, glow_ctx):
        target.save()
        target.rectangle(px0 + 2, py0 + 2, pw - 4, ph - 98)
        target.clip()

    # 1. Draw ALL padded radial/concentric wires!
    active_route = None
    for rt in layout["routes"]:
        live = (rt["from_key"] == from_key and rt["to_key"] == to_key) or (
            rt["from_key"] == to_key and rt["to_key"] == from_key
        )
        if live:
            active_route = rt
        s_pts = [to_scr(x, y) for x, y in rt["pts"]]
        for target, is_glow in ((ctx, False), (glow_ctx, True)):
            if is_glow and not live:
                continue
            target.save()
            for idx, (sx, sy) in enumerate(s_pts):
                if idx == 0:
                    target.move_to(sx, sy)
                else:
                    target.line_to(sx, sy)
            if live:
                target.set_source_rgba(*rgb01(CORAL if alert_mode else BRIGHT), 0.96)
                target.set_line_width((4.0 if is_glow else 2.5) * min(1.3, cam_zoom))
            else:
                target.set_source_rgba(0.28, 0.58, 0.90, 0.42)
                target.set_line_width(1.35 * min(1.3, cam_zoom))
            target.stroke()
            target.restore()

    # 2. Draw Eukaryotic Object Cells (membranes + nucleus + 3D coin-stacked function rotors!)
    for o in layout["objs"]:
        mod = o["mod"]
        ox, oy = to_scr(o["ox"], o["oy"])
        toward = o["toward"]
        pr = o["pub_r"] * cam_zoom
        pvr = o["priv_r"] * cam_zoom
        nr = o["nuc_r"] * cam_zoom

        ctx.save()
        ctx.arc(ox, oy, pr, toward - 0.92, toward + 0.92)
        ctx.set_source_rgba(0.34, 0.58, 0.90, 0.62)
        ctx.set_line_width(5.0 * cam_zoom)
        ctx.stroke()

        if o["priv_nodes"]:
            ctx.arc(ox, oy, pvr, toward - 0.95, toward + 0.95)
            ctx.set_source_rgba(0.24, 0.44, 0.76, 0.50)
            ctx.set_line_width(4.0 * cam_zoom)
            ctx.stroke()

        ctx.arc(ox, oy, nr, 0, math.tau)
        ctx.set_source_rgba(*rgb01(CYAN), 0.9)
        ctx.set_line_width(2.0)
        ctx.stroke()

        nuc = mod["nucleus"]
        for ni, _nv in enumerate(nuc):
            na = toward + (ni - (len(nuc) - 1) / 2.0) * 0.44
            nx = ox + (nr + 13.0 * cam_zoom) * math.cos(na)
            ny = oy + (nr + 13.0 * cam_zoom) * math.sin(na)
            ctx.arc(nx, ny, 3.6 * cam_zoom, 0, math.tau)
            ctx.set_source_rgba(*rgb01(BRIGHT), 0.9)
            ctx.fill()
        ctx.restore()

        lx = ox - math.cos(toward) * (nr + 34.0 * cam_zoom)
        ly = oy - math.sin(toward) * (nr + 34.0 * cam_zoom)
        in_ast_zone = (explode_t > 0.15 and ly > 316.0)
        if not in_ast_zone and px0 + 20 < lx < px0 + pw - 20 and py0 + 14 < ly < py0 + ph - 110:
            draw_txt.text((lx, ly), mod["label"], font=fonts["flynn_md"], fill=CYAN, anchor="mm")
            glow_txt.text((lx, ly), mod["label"], font=fonts["flynn_md"], fill=CYAN, anchor="mm")

        for fn in o["priv_nodes"] + o["pub_nodes"]:
            fkey = f"{mod['id']}.{fn['name']}"
            active = fkey in (from_key, to_key) or (fkey == focus_fn_key and explode_t > 0.2)
            coins = stacks.get(fkey, 0)
            if fkey == focus_fn_key and coins == 0:
                coins = 1
            fx, fy = to_scr(fn["x"], fn["y"])
            if px0 - 30 < fx < px0 + pw + 30 and py0 - 30 < fy < py0 + ph - 90:
                spin = t_sec * 2.8 if active else 0.0
                # Suppress background rotor labels inside opened AST chamber so text never bleeds through
                lbl_to_draw = "" if (explode_t > 0.15 and fy > 308.0 and fkey != focus_fn_key) else fn["name"]
                draw_coin_stack_rotor(ctx, glow_ctx, draw_txt, fonts, fx, fy, fn["r"] * cam_zoom, coins, active, lbl_to_draw, fn["angle"] + spin, accent=accent)

    # 3. Central MAIN execution clock ring
    mcx, mcy = to_scr(layout["cx"], layout["cy"])
    clock_r = 46.0 * cam_zoom
    prog = (ev_idx + sub_p) / max(1, len(events))
    for target, is_glow in ((ctx, False), (glow_ctx, True)):
        target.save()
        target.translate(mcx, mcy)
        if not is_glow:
            target.arc(0, 0, clock_r, 0, math.tau)
            target.set_source_rgba(0.45, 0.72, 1.0, 0.35)
            target.set_line_width(2.0)
            target.stroke()
        target.arc(0, 0, clock_r, -math.pi / 2.0, -math.pi / 2.0 + prog * math.tau)
        target.set_source_rgba(*rgb01(CORAL if alert_mode else BRIGHT), 0.95)
        target.set_line_width(4.2 if is_glow else 3.0)
        target.stroke()
        target.move_to(0, -clock_r + 7); target.line_to(0, -clock_r - 11)
        target.set_source_rgba(1.0, 0.22, 0.30, 1.0); target.set_line_width(3.4); target.stroke()
        if not is_glow:
            target.arc(0, 0, 11.0 * cam_zoom, 0, math.tau)
            target.set_source_rgba(*rgb01(ICE), 0.85); target.set_line_width(1.8); target.stroke()
        target.restore()
    if not (explode_t > 0.15 and (mcy + clock_r + 18) > 316.0) and py0 + 30 < mcy + clock_r + 18 < py0 + ph - 110:
        draw_txt.text((mcx, mcy + clock_r + 18), scene["entryLabel"], font=fonts["label_sm"], fill=ICE, anchor="mm")

    # 4. Moving DataVec bit packet riding the exact padded radial wire!
    if active_route:
        fwd = active_route["from_key"] == from_key
        t_pos = ease_in_out(sub_p) if fwd else (1.0 - ease_in_out(sub_p))
        pwx, pwy = sample_polyline(active_route["pts"], t_pos)
        qx, qy = to_scr(pwx, pwy)
        bits = "".join(ch for ch in str(ev.get("bits", "1")) if ch in "01")[-8:] or "1"
        pkt_col = CORAL if alert_mode else (MINT if ev["kind"] == "Exit" else BRIGHT)
        for bi, bch in enumerate(bits):
            bx = qx + (bi - (len(bits) - 1) / 2.0) * 8.0
            by = qy + math.sin(bi * 0.7 + t_sec * 6.0) * 2.2
            rad = 4.6 if bch == "1" else 2.8
            for target, is_glow in ((ctx, False), (glow_ctx, True)):
                if is_glow and bch != "1":
                    continue
                target.arc(bx, by, rad * (1.3 if is_glow else 1.0), 0, math.tau)
                target.set_source_rgba(*rgb01(pkt_col if bch == "1" else DIM), 0.95 if bch == "1" else 0.65)
                target.fill()
        if not (explode_t > 0.15 and qy > 316.0) and py0 + 25 < qy - 16 < py0 + ph - 115:
            draw_txt.text((qx, qy - 16), str(ev["value"]), font=fonts["mono_sm"], fill=BRIGHT, anchor="mm")

    # Release clip before drawing opened AST overlay & bottom code strip
    for target in (ctx, glow_ctx):
        target.restore()

    # 5. If zoomed into an active function, draw its opened AST call tree + live binary trit math!
    if focus_node and explode_t > 0.05:
        fsx, fsy = to_scr(focus_node["x"], focus_node["y"])
        # Pick the nearest relevant bitOp in the scene if current event doesn't carry one
        bit_op = ev.get("bitOp")
        if not bit_op:
            for k_off in range(1, 10):
                cand = events[(ev_idx + k_off) % len(events)].get("bitOp")
                if cand:
                    bit_op = cand
                    break
        draw_exploded_ast_and_bitmath(ctx, glow_ctx, draw_txt, fonts, focus_node, fsx, fsy, explode_t, bit_op, t_sec, accent=accent)

    # 6. Compact live F# function + stack depth strip (y=824..906)
    ctx.save()
    ctx.set_source_rgba(0.0, 0.09, 0.28, 0.90)
    ctx.rectangle(52, 824, W - 104, 82)
    ctx.fill()
    ctx.set_source_rgba(*rgb01(accent), 0.48)
    ctx.set_line_width(1.3)
    ctx.rectangle(52, 824, W - 104, 82)
    ctx.stroke()
    ctx.restore()

    bits_bar = "".join(ch for ch in str(ev.get("bits", "1")) if ch in "01")[-10:] or "1"
    top_stack = max(stacks.values(), default=0)
    fn_line = f"{ev['kind'].upper()}  {ev['toModule']}.{ev['toFn']}  [{ev['label']}]"
    draw_txt.text((70, 845), fn_line[:58], font=fonts["mono"], fill=MINT if ev["kind"] == "Exit" else CYAN, anchor="lm")
    status_tag = f"ZOOM {cam_zoom:.2f}x  |  " if cam_zoom > 1.05 else ""
    draw_txt.text((70, 882), f"{status_tag}DataVec: {bits_bar}  |  coins: x{top_stack}  |  depth: {ev['depth']}", font=fonts["mono_sm"], fill=ICE, anchor="lm")


def draw_open_wire(
    ctx: cairo.Context,
    glow_ctx: cairo.Context,
    draw_txt: ImageDraw.ImageDraw,
    fonts: Dict[str, ImageFont.FreeTypeFont],
    y0: float,
    alice_sub: str,
    wire_label: str,
    bob_sub: str,
    eve_msg: str,
    p: float,
    secure: bool = True,
):
    x0, w, h = 58.0, W - 116.0, 126.0
    col = CYAN if secure else CORAL

    ctx.save()
    ctx.set_source_rgba(0.0, 0.07, 0.24, 0.86)
    ctx.rectangle(x0, y0, w, h)
    ctx.fill()
    ctx.set_source_rgba(*rgb01(col), 0.62)
    ctx.set_line_width(1.8)
    ctx.rectangle(x0, y0, w, h)
    ctx.stroke()

    wx1, wx2, wy = x0 + 205.0, x0 + w - 205.0, y0 + 46.0
    for target, lw in ((ctx, 2.4), (glow_ctx, 4.0)):
        target.move_to(wx1, wy); target.line_to(wx2, wy)
        target.set_source_rgba(*rgb01(col), 0.9); target.set_line_width(lw); target.stroke()

    px = wx1 + (wx2 - wx1) * (p % 1.0)
    for target, rad in ((ctx, 6.5), (glow_ctx, 10.5)):
        target.arc(px, wy, rad, 0, math.tau)
        target.set_source_rgba(*rgb01(GOLD if secure else CORAL), 0.95); target.fill()

    ex = W * 0.5
    ctx.set_dash([5, 4])
    ctx.move_to(ex, wy); ctx.line_to(ex, y0 + 82)
    ctx.set_source_rgba(*rgb01(CORAL), 0.8); ctx.set_line_width(1.8); ctx.stroke()
    ctx.set_dash([])
    ctx.restore()

    draw_txt.text((x0 + 18, y0 + 24), "ALICE", font=fonts["flynn_sm"], fill=MINT, anchor="lm")
    draw_txt.text((x0 + 18, y0 + 54), alice_sub, font=fonts["mono_sm"], fill=BRIGHT, anchor="lm")
    draw_txt.text((x0 + w - 18, y0 + 24), "BOB", font=fonts["flynn_sm"], fill=CYAN, anchor="rm")
    draw_txt.text((x0 + w - 18, y0 + 54), bob_sub, font=fonts["mono_sm"], fill=BRIGHT, anchor="rm")
    draw_txt.text((W * 0.5, wy - 18), wire_label, font=fonts["mono_sm"], fill=GOLD, anchor="mm")
    draw_txt.text((W * 0.5, y0 + 102), f"EVE (OPEN CHANNEL): {eve_msg}", font=fonts["mono_sm"], fill=CORAL if not secure else (255, 165, 175), anchor="mm")


def draw_math_stage(
    ctx: cairo.Context,
    glow_ctx: cairo.Context,
    draw_txt: ImageDraw.ImageDraw,
    glow_txt: ImageDraw.ImageDraw,
    fonts: Dict[str, ImageFont.FreeTypeFont],
    scene: Dict[str, Any],
    mode: str,
    beat_p: float,
    t_sec: float,
):
    alert = mode in ("factor_attack", "lat_quantum")
    draw_panel_frame(ctx, 34, 940, W - 68, 705, accent=CORAL if alert else CYAN)

    s = scene["summary"]
    panel_cx, panel_cy = W * 0.5, 1230.0

    # ---------- EPISODE 1: RSA & PRIME FACTORING ----------
    if mode in ("intro_rsa", "radial_overview", "fsharp_rewrite", "miller_rabin", "rsa_trapdoor", "rsa_encrypt", "rsa_decrypt", "factor_attack", "rsa_to_ecc"):
        tag = {
            "intro_rsa": "CRYPTOGRAPHIC THREAT // POLYNOMIAL-TIME FACTORING?",
            "radial_overview": "PRIME ARCHITECTURE // RADIAL CONDUITS & COIN STACKS",
            "fsharp_rewrite": "PRIMESTAR AUDIT → PURE F# REWRITE",
            "miller_rabin": "MILLER-RABIN PRIMALITY // WITNESS RING MOD p",
            "rsa_trapdoor": "RSA ONE-WAY TRAPDOOR // EASY × vs. HARD FACTOR",
            "rsa_encrypt": "RSA OPEN ENCRYPTION // c = m^e mod N",
            "rsa_decrypt": "RSA PRIVATE DECRYPTION // m = c^d mod N",
            "factor_attack": "FACTORIZATION COLLAPSE // POLLARD'S RHO CYCLE",
            "rsa_to_ecc": "BEYOND FACTORING // ENTER ELLIPTIC CURVES",
        }[mode]
        draw_txt.text((58, 968), tag, font=fonts["sub"], fill=CORAL if alert else CYAN, anchor="lm")

        if mode == "fsharp_rewrite":
            rows = [
                ("1. Modulus vs Totient", "Fixed pubkeyGen -> N = p*q & phi = (p-1)*(q-1)"),
                ("2. Prime Generation", "Returns prime candidate (61, 53), not flag 1"),
                ("3. Miller-Rabin Loop", "Multi-base witnesses [2, 3, 5] & n-1 check"),
                ("4. Arbitrary BigInt", "F# bigint + ADTs unlock ECC & Lattice vectors"),
            ]
            for i, (k, v) in enumerate(rows):
                reveal = clamp((beat_p * 4.2) - i * 0.65)
                if reveal <= 0:
                    continue
                ry = 1030 + i * 112
                ctx.save()
                ctx.set_source_rgba(0.02, 0.14, 0.38, 0.85 * reveal)
                ctx.rectangle(68, ry, W - 136, 88); ctx.fill()
                ctx.set_source_rgba(*rgb01(MINT), 0.7 * reveal); ctx.set_line_width(1.6)
                ctx.rectangle(68, ry, W - 136, 88); ctx.stroke()
                ctx.restore()
                draw_txt.text((90, ry + 26), k, font=fonts["title"], fill=MINT, anchor="lm")
                draw_txt.text((90, ry + 60), v, font=fonts["mono_sm"], fill=BRIGHT, anchor="lm")
            draw_open_wire(ctx, glow_ctx, draw_txt, fonts, 1495, "F# PrimeCrypto", "70 VERIFIED TRACE EVENTS", "ROUND-TRIP OK", "Zero math defects", beat_p, True)
            return

        if mode == "rsa_trapdoor":
            y_mid = 1210.0
            for bx, by, lbl, val, col in [(170, y_mid - 70, "PRIME p", "61", MINT), (170, y_mid + 70, "PRIME q", "53", MINT), (850, y_mid, "MODULUS N", "3233", CYAN)]:
                for target, lw in ((ctx, 2.2), (glow_ctx, 4.0)):
                    target.arc(bx, by, 68, 0, math.tau); target.set_source_rgba(*rgb01(col), 0.9); target.set_line_width(lw); target.stroke()
                draw_txt.text((bx, by - 16), lbl, font=fonts["label_sm"], fill=ICE, anchor="mm")
                draw_txt.text((bx, by + 16), val, font=fonts["flynn_lg"], fill=BRIGHT, anchor="mm")
            for target, lw in ((ctx, 3.0), (glow_ctx, 5.0)):
                target.move_to(260, y_mid - 45); target.line_to(750, y_mid - 45); target.set_source_rgba(*rgb01(MINT), 0.95); target.set_line_width(lw); target.stroke()
            draw_txt.text((505, y_mid - 74), "MULTIPLY: 61 × 53 = 3233  (EASY: O(n²))", font=fonts["mono"], fill=MINT, anchor="mm")
            ctx.save(); ctx.set_dash([10, 8]); ctx.move_to(750, y_mid + 55); ctx.line_to(260, y_mid + 55); ctx.set_source_rgba(*rgb01(CORAL), 0.9); ctx.set_line_width(3.0); ctx.stroke(); ctx.set_dash([]); ctx.restore()
            draw_txt.text((505, y_mid + 88), "FACTOR N → p, q  (THE RSA LOCK)", font=fonts["mono"], fill=CORAL, anchor="mm")
            draw_txt.text((505, 1385), "phi(N) = 60 × 52 = 3120   |   Public e = 17   |   Private d = 2753", font=fonts["mono"], fill=GOLD, anchor="mm")
            draw_open_wire(ctx, glow_ctx, draw_txt, fonts, 1495, "e=17, N=3233", "PUBLIC LOCK PUBLISHED", "Secret d=2753", "Cannot derive d without p & q", beat_p, True)
            return

        if mode == "rsa_to_ecc":
            ctx.save(); ctx.arc(285, 1230, 130.0, 0, math.tau); ctx.set_source_rgba(*rgb01(CORAL), 0.65); ctx.set_line_width(2.5); ctx.stroke(); ctx.restore()
            draw_txt.text((285, 1218), "RSA", font=fonts["flynn_lg"], fill=CORAL, anchor="mm")
            draw_txt.text((285, 1255), "N = p × q", font=fonts["mono"], fill=CORAL, anchor="mm")
            ox, oy, sc = 735.0, 1230.0, 62.0
            for sign in (1.0, -1.0):
                for target, lw in ((ctx, 3.0), (glow_ctx, 5.5)):
                    started = False
                    for i in range(int(40 + 160 * ease_in_out(beat_p))):
                        xr = -1.769 + (i / 199.0) * 4.25
                        rhs = xr ** 3 - 2.0 * xr + 2.0
                        if rhs >= 0:
                            sx, sy = ox + xr * sc, oy - sign * math.sqrt(rhs) * sc
                            if not started:
                                target.move_to(sx, sy); started = True
                            else:
                                target.line_to(sx, sy)
                    target.set_source_rgba(*rgb01(CYAN), 0.95); target.set_line_width(lw); target.stroke()
            draw_txt.text((735, 1415), "ELLIPTIC CURVE: y² = x³ + ax + b", font=fonts["mono"], fill=CYAN, anchor="mm")
            draw_open_wire(ctx, glow_ctx, draw_txt, fonts, 1495, "RSA AT RISK", "NEXT EPISODE → CURVES", "ECDLP SAFE", "Factoring does not break ECC", beat_p, True)
            return

        R = 195.0
        ring_col = CORAL if mode == "factor_attack" else CYAN
        for target, lw in ((ctx, 2.4), (glow_ctx, 4.5)):
            target.arc(panel_cx, panel_cy, R, 0, math.tau); target.set_source_rgba(*rgb01(ring_col), 0.78); target.set_line_width(lw); target.stroke()
        N_pts = 53 if mode == "miller_rabin" else 37
        for i in range(N_pts):
            a = (i / N_pts) * math.tau - math.pi / 2.0
            ctx.arc(panel_cx + math.cos(a) * R, panel_cy + math.sin(a) * R, 2.6, 0, math.tau); ctx.set_source_rgba(*rgb01(ICE), 0.55); ctx.fill()
        max_hops = max(2, int(2 + beat_p * 16))
        cur = 2
        for k in range(max_hops):
            nxt = (cur * cur + (1 if mode == "factor_attack" else 0)) % N_pts
            if nxt == cur:
                nxt = (cur + 7) % N_pts
            a1, a2 = (cur / N_pts) * math.tau - math.pi / 2.0, (nxt / N_pts) * math.tau - math.pi / 2.0
            is_last = k == max_hops - 1
            for target, is_glow in ((ctx, False), (glow_ctx, True)):
                if is_glow and not is_last:
                    continue
                target.move_to(panel_cx + math.cos(a1) * R, panel_cy + math.sin(a1) * R)
                target.line_to(panel_cx + math.cos(a2) * R, panel_cy + math.sin(a2) * R)
                c = CORAL if mode == "factor_attack" else (MINT if is_last else CYAN)
                target.set_source_rgba(*rgb01(c), 0.92 if is_last else 0.42); target.set_line_width(3.6 if is_last else 1.5); target.stroke()
            cur = nxt

        if mode == "miller_rabin":
            big, sub, col = "p = 61   q = 53", "witnesses [2, 3, 5] → PRIME CERTIFIED", MINT
        elif mode == "rsa_encrypt":
            big, sub, col = "106^17 mod 3233", "= 1696  (CIPHERTEXT)", GOLD
        elif mode == "rsa_decrypt":
            big, sub, col = "1696^2753 mod 3233", "= 106  (RECOVERED)", MINT
        elif mode == "factor_attack":
            big, sub, col = "3233 = 53 × 61", "POLLARD RHO → d = 2753 CRACKED!", CORAL
        else:
            big, sub, col = "N = 3233", "p = 61 × q = 53   |   e = 17", CYAN

        ctx.save(); ctx.set_source_rgba(0.0, 0.06, 0.22, 0.80); ctx.rectangle(panel_cx - 235, panel_cy - 44, 470, 92); ctx.fill(); ctx.restore()
        draw_txt.text((panel_cx, panel_cy - 14), big, font=fonts["flynn_lg"], fill=col, anchor="mm")
        glow_txt.text((panel_cx, panel_cy - 14), big, font=fonts["flynn_lg"], fill=col, anchor="mm")
        draw_txt.text((panel_cx, panel_cy + 26), sub, font=fonts["mono"], fill=BRIGHT, anchor="mm")
        if mode == "factor_attack":
            draw_open_wire(ctx, glow_ctx, draw_txt, fonts, 1495, "m=106 → c=1696", "PUBLIC N=3233, e=17", "d=2753", "FACTORED N → d=2753 → m=106!", beat_p, False)
        else:
            draw_open_wire(ctx, glow_ctx, draw_txt, fonts, 1495, "m=106 → c=1696", "PUBLIC (N=3233, e=17) | c=1696", "c^d mod N = 106", "Sees N, e, c — locked without p & q", beat_p, True)
        return

    # ---------- EPISODE 2: ELLIPTIC CURVE CRYPTOGRAPHY ----------
    if mode.startswith("ecc_"):
        tag = {
            "ecc_intro": "ELLIPTIC CURVE // y² = x³ + ax + b",
            "ecc_arch": "F# MODULES // FIELD + CURVE + ECDH",
            "ecc_tangent": "GEOMETRIC GROUP LAW // POINT DOUBLING (2P)",
            "ecc_chord": "GEOMETRIC GROUP LAW // POINT ADDITION (P + Q)",
            "ecc_field": "FINITE FIELD E(F_97) // y² ≡ x³ + 2x + 3 (mod 97)",
            "ecc_alice": "DOUBLE-AND-ADD // ALICE: 19 (0b10011) · G = A",
            "ecc_bob": "OPEN EXCHANGE // BOB: 27 (0b11011) · G = B",
            "ecc_shared": "COMMUTATIVE CONVERGENCE // a·B = b·A = S",
            "ecc_ecies": "OPEN CHANNEL ECIES // m = 106 → c = 136 → 106",
            "ecc_to_lattice": "BEYOND ECDLP // VECTOR LATTICES AHEAD",
        }[mode]
        draw_txt.text((58, 968), tag, font=fonts["sub"], fill=CYAN, anchor="lm")

        if mode in ("ecc_intro", "ecc_arch", "ecc_tangent", "ecc_chord"):
            ox, oy, sx_s, sy_s = W * 0.45, 1235.0, 135.0, 95.0
            to_scr_c = lambda xr, yr: (ox + xr * sx_s, oy - yr * sy_s)
            ctx.save(); ctx.set_source_rgba(0.32, 0.58, 0.92, 0.35); ctx.set_line_width(1.4)
            ctx.move_to(75, oy); ctx.line_to(W - 75, oy); ctx.stroke()
            ctx.move_to(ox, 1005); ctx.line_to(ox, 1465); ctx.stroke(); ctx.restore()

            n_samp = max(8, int(240 * (ease_in_out(beat_p) if mode == "ecc_intro" else 1.0)))
            for sign in (1.0, -1.0):
                for target, lw in ((ctx, 3.2), (glow_ctx, 6.0)):
                    started = False
                    for i in range(n_samp):
                        xr = -1.769 + (i / 239.0) * 4.55
                        rhs = xr ** 3 - 2.0 * xr + 2.0
                        if rhs >= 0:
                            px, py = to_scr_c(xr, sign * math.sqrt(rhs))
                            if 70 <= px <= W - 70 and 1000 <= py <= 1470:
                                if not started:
                                    target.move_to(px, py); started = True
                                else:
                                    target.line_to(px, py)
                    target.set_source_rgba(*rgb01(CYAN), 0.95); target.set_line_width(lw); target.stroke()

            if mode == "ecc_tangent":
                x1 = -0.7; y1 = math.sqrt(x1 ** 3 - 2 * x1 + 2); lam = (3 * x1 * x1 - 2) / (2 * y1)
                x3 = lam * lam - 2 * x1; y3_top = lam * (x3 - x1) + y1; y3 = -y3_top
                p1s, rs, p2s = to_scr_c(x1, y1), to_scr_c(x3, y3_top), to_scr_c(x3, y3)
                lt = ease_in_out(clamp(beat_p * 1.8))
                ex, ey = p1s[0] + (rs[0] - p1s[0]) * lt, p1s[1] + (rs[1] - p1s[1]) * lt
                for target, lw in ((ctx, 2.8), (glow_ctx, 5.0)):
                    target.move_to(p1s[0] - 80, p1s[1] - 80 * ((rs[1] - p1s[1]) / (rs[0] - p1s[0])))
                    target.line_to(ex, ey); target.set_source_rgba(*rgb01(GOLD), 0.95); target.set_line_width(lw); target.stroke()
                if beat_p > 0.45:
                    rt = ease_in_out((beat_p - 0.45) / 0.45)
                    ctx.save(); ctx.set_dash([8, 6]); ctx.move_to(rs[0], rs[1]); ctx.line_to(rs[0], rs[1] + (p2s[1] - rs[1]) * rt)
                    ctx.set_source_rgba(*rgb01(MINT), 0.95); ctx.set_line_width(2.5); ctx.stroke(); ctx.set_dash([]); ctx.restore()
                for pt_s, col, lbl in [(p1s, BRIGHT, "P"), (rs, GOLD, "-2P"), (p2s, MINT, "2P")]:
                    if lbl == "2P" and beat_p < 0.72:
                        continue
                    for target, rad in ((ctx, 8.0), (glow_ctx, 13.0)):
                        target.arc(pt_s[0], pt_s[1], rad, 0, math.tau); target.set_source_rgba(*rgb01(col), 0.95); target.fill()
                    draw_txt.text((pt_s[0] + 18, pt_s[1] - 14), lbl, font=fonts["flynn_sm"], fill=col, anchor="lm")

            elif mode == "ecc_chord":
                x1, x2 = -1.35, 0.25
                y1, y2 = math.sqrt(x1 ** 3 - 2 * x1 + 2), math.sqrt(x2 ** 3 - 2 * x2 + 2)
                lam = (y2 - y1) / (x2 - x1); x3 = lam * lam - x1 - x2; y3_top = lam * (x3 - x1) + y1; y3 = -y3_top
                p1s, p2s, rs, p3s = to_scr_c(x1, y1), to_scr_c(x2, y2), to_scr_c(x3, y3_top), to_scr_c(x3, y3)
                lt = ease_in_out(clamp(beat_p * 1.8))
                ex, ey = p1s[0] + (rs[0] - p1s[0]) * lt, p1s[1] + (rs[1] - p1s[1]) * lt
                for target, lw in ((ctx, 2.8), (glow_ctx, 5.0)):
                    target.move_to(p1s[0], p1s[1]); target.line_to(ex, ey); target.set_source_rgba(*rgb01(GOLD), 0.95); target.set_line_width(lw); target.stroke()
                if beat_p > 0.45:
                    rt = ease_in_out((beat_p - 0.45) / 0.45)
                    ctx.save(); ctx.set_dash([8, 6]); ctx.move_to(rs[0], rs[1]); ctx.line_to(rs[0], rs[1] + (p3s[1] - rs[1]) * rt)
                    ctx.set_source_rgba(*rgb01(MINT), 0.95); ctx.set_line_width(2.5); ctx.stroke(); ctx.set_dash([]); ctx.restore()
                for pt_s, col, lbl in [(p1s, BRIGHT, "P"), (p2s, CYAN, "Q"), (rs, GOLD, "-(P+Q)"), (p3s, MINT, "P + Q")]:
                    if lbl == "P + Q" and beat_p < 0.72:
                        continue
                    for target, rad in ((ctx, 8.0), (glow_ctx, 13.0)):
                        target.arc(pt_s[0], pt_s[1], rad, 0, math.tau); target.set_source_rgba(*rgb01(col), 0.95); target.fill()
                    draw_txt.text((pt_s[0] + 16, pt_s[1] - 14), lbl, font=fonts["flynn_sm"], fill=col, anchor="lm")

            draw_open_wire(ctx, glow_ctx, draw_txt, fonts, 1495, "E: y²=x³+ax+b", "GEOMETRIC GROUP LAW", "No prime factors", "Closed abelian group over curves", beat_p, True)
            return

        gx0, gy0, gw, gh, p_mod = 78.0, 1005.0, W - 156.0, 465.0, float(s["p"])
        fp_scr = lambda pt: (gx0 + (pt[0] / p_mod) * gw, gy0 + gh - (pt[1] / p_mod) * gh)
        ctx.save(); ctx.set_source_rgba(0.28, 0.56, 0.88, 0.25); ctx.rectangle(gx0, gy0, gw, gh); ctx.stroke(); ctx.restore()

        pts = s["curvePoints"]
        n_vis = len(pts) if mode != "ecc_field" else max(4, int(len(pts) * ease_in_out(beat_p)))
        for pt in pts[:n_vis]:
            sx, sy = fp_scr(pt); ctx.arc(sx, sy, 3.6, 0, math.tau); ctx.set_source_rgba(0.45, 0.75, 1.0, 0.58); ctx.fill()

        def draw_hop_path(path_pts, col, prog):
            if len(path_pts) < 2:
                return
            segs = len(path_pts) - 1
            f_pos = prog * segs
            for i in range(segs):
                seg_t = clamp(f_pos - i)
                if seg_t <= 0:
                    break
                p1, p2 = fp_scr(path_pts[i]), fp_scr(path_pts[i + 1])
                ex, ey = p1[0] + (p2[0] - p1[0]) * seg_t, p1[1] + (p2[1] - p1[1]) * seg_t
                for target, lw in ((ctx, 2.8), (glow_ctx, 5.2)):
                    target.move_to(p1[0], p1[1]); target.line_to(ex, ey); target.set_source_rgba(*rgb01(col), 0.92); target.set_line_width(lw); target.stroke()

        G_pt, A_pt, B_pt, S_pt = s["G"], s["alicePub"], s["bobPub"], s["sharedSecret"]
        if mode in ("ecc_alice", "ecc_bob", "ecc_shared", "ecc_ecies", "ecc_to_lattice"):
            draw_hop_path([G_pt] + s["alicePath"], MINT, ease_in_out(beat_p) if mode == "ecc_alice" else 1.0)
        if mode in ("ecc_bob", "ecc_shared", "ecc_ecies", "ecc_to_lattice"):
            draw_hop_path([G_pt] + s["bobPath"], CYAN, ease_in_out(beat_p) if mode == "ecc_bob" else 1.0)
        if mode in ("ecc_shared", "ecc_ecies", "ecc_to_lattice"):
            prog_s = ease_in_out(beat_p) if mode == "ecc_shared" else 1.0
            for start_pt in (A_pt, B_pt):
                p1, p2 = fp_scr(start_pt), fp_scr(S_pt)
                ex, ey = p1[0] + (p2[0] - p1[0]) * prog_s, p1[1] + (p2[1] - p1[1]) * prog_s
                for target, lw in ((ctx, 3.0), (glow_ctx, 6.0)):
                    target.move_to(p1[0], p1[1]); target.line_to(ex, ey); target.set_source_rgba(*rgb01(GOLD), 0.95); target.set_line_width(lw); target.stroke()

        badges = [(G_pt, "G(0,10)", BRIGHT)]
        if mode in ("ecc_alice", "ecc_bob", "ecc_shared", "ecc_ecies", "ecc_to_lattice"):
            badges.append((A_pt, f"A=19G ({A_pt[0]},{A_pt[1]})", MINT))
        if mode in ("ecc_bob", "ecc_shared", "ecc_ecies", "ecc_to_lattice"):
            badges.append((B_pt, f"B=27G ({B_pt[0]},{B_pt[1]})", CYAN))
        if mode in ("ecc_shared", "ecc_ecies", "ecc_to_lattice"):
            badges.append((S_pt, f"S=aB=bA ({S_pt[0]},{S_pt[1]})", GOLD))
        for pt, lbl, col in badges:
            sx, sy = fp_scr(pt)
            for target, rad in ((ctx, 8.5), (glow_ctx, 15.0)):
                target.arc(sx, sy, rad, 0, math.tau); target.set_source_rgba(*rgb01(col), 0.96); target.fill()
            anc = "rm" if sx > W * 0.68 else "lm"
            dx = -16 if anc == "rm" else 16
            dy = -24 if lbl.startswith("B=") else -12
            draw_txt.text((sx + dx, sy + dy), lbl, font=fonts["mono_sm"], fill=col, anchor=anc)

        draw_open_wire(ctx, glow_ctx, draw_txt, fonts, 1495, "a=19 → A=(85,26)", "OPEN: A, B + c=136 (m=106)", "b=27 → B=(49,63)", "Sees G, A, B — cannot invert k·G=A", beat_p, True)
        return

    # ---------- EPISODE 3: FACTORING vs CURVES vs LATTICES ----------
    tag = {
        "lat_intro": "THREE WORLDS // FACTORS vs. CURVES vs. LATTICES",
        "lat_compare": "CLASSICAL FACTORING THREAT // RSA vs. ECC",
        "lat_quantum": "QUANTUM HORIZON // SHOR'S PERIOD-FINDING WAVE",
        "lat_grid": "VECTOR LATTICE // INTEGER BASIS GRID (det = 13)",
        "lat_bases": "PUBLIC vs. PRIVATE BASIS // SKEWED vs. ORTHOGONAL",
        "lat_gauss": "F# GAUSS REDUCTION // SHRINKING BASIS VECTORS",
        "lat_highdim": "HIGH-DIMENSIONAL SVP & LWE // POST-QUANTUM WALL",
        "lat_lwe": "LEARNING WITH ERRORS // NOISY VECTOR OPEN CHANNEL",
        "lat_outro": "PRIME 2.0 // FUNCTIONAL CODE & CRYPTO GEOMETRY",
    }[mode]
    draw_txt.text((58, 968), tag, font=fonts["sub"], fill=CORAL if alert else CYAN, anchor="lm")

    if mode in ("lat_intro", "lat_compare", "lat_quantum", "lat_outro"):
        cards = [
            ("RSA", "N = p × q", "3233 → 53×61", "BREAKS IF\nFACTOR ∈ P" if mode != "lat_intro" else "PRIME\nFACTORING", CORAL if mode in ("lat_compare", "lat_quantum") else CYAN),
            ("ECC", "Q = k · G", "E(F_97) S=(87,70)", "SHOR\nQUANTUM RISK" if mode == "lat_quantum" else "IMMUNE TO\nFACTORING", CORAL if mode == "lat_quantum" else MINT),
            ("LATTICE", "b = A·s + e", "det=13 LWE c=89", "POST-QUANTUM\nRESILIENT", GOLD if mode == "lat_outro" else CYAN),
        ]
        cw, gap = 296.0, 22.0
        sx0 = (W - (3 * cw + 2 * gap)) * 0.5
        for i, (name, eq, val, status, col) in enumerate(cards):
            cx_card, cy_card, ch = sx0 + i * (cw + gap), 1040.0, 395.0
            ctx.save(); ctx.set_source_rgba(0.0, 0.08, 0.26, 0.85); ctx.rectangle(cx_card, cy_card, cw, ch); ctx.fill()
            ctx.set_source_rgba(*rgb01(col), 0.75); ctx.set_line_width(2.2); ctx.rectangle(cx_card, cy_card, cw, ch); ctx.stroke(); ctx.restore()
            mid_x = cx_card + cw * 0.5
            draw_txt.text((mid_x, cy_card + 44), name, font=fonts["flynn_lg"], fill=col, anchor="mm")
            glow_txt.text((mid_x, cy_card + 44), name, font=fonts["flynn_lg"], fill=col, anchor="mm")
            draw_txt.text((mid_x, cy_card + 96), eq, font=fonts["mono"], fill=BRIGHT, anchor="mm")
            ey = cy_card + 205.0
            if i == 0:
                ctx.arc(mid_x, ey, 54, 0, math.tau); ctx.set_source_rgba(*rgb01(col), 0.85); ctx.set_line_width(2.5); ctx.stroke()
            elif i == 1:
                for sign in (1.0, -1.0):
                    started = False
                    for k in range(120):
                        xr = -1.769 + (k / 119.0) * 3.55
                        rhs = xr ** 3 - 2 * xr + 2
                        if rhs >= 0:
                            px, py = mid_x + xr * 30, ey - sign * math.sqrt(rhs) * 24
                            if not started:
                                ctx.move_to(px, py); started = True
                            else:
                                ctx.line_to(px, py)
                    ctx.set_source_rgba(*rgb01(col), 0.9); ctx.set_line_width(2.4); ctx.stroke()
            else:
                for gx in range(-2, 3):
                    for gy in range(-2, 3):
                        ctx.arc(mid_x + gx * 22 + gy * 6, ey + gy * 20 - gx * 4, 3.2, 0, math.tau); ctx.set_source_rgba(*rgb01(col), 0.85); ctx.fill()
            draw_txt.text((mid_x, cy_card + 292), val, font=fonts["mono_sm"], fill=ICE, anchor="mm")
            draw_txt.multiline_text((mid_x, cy_card + 344), status, font=fonts["mono_sm"], fill=col, anchor="mm", align="center")

        if mode == "lat_quantum":
            for target, lw in ((ctx, 2.8), (glow_ctx, 5.5)):
                for k in range(180):
                    wx = 70 + (k / 179.0) * 630
                    wy = 1245 + math.sin(k * 0.22 - t_sec * 6.0) * 34 * math.sin(k * 0.04)
                    if k == 0:
                        target.move_to(wx, wy)
                    else:
                        target.line_to(wx, wy)
                target.set_source_rgba(*rgb01(CORAL), 0.9); target.set_line_width(lw); target.stroke()
        draw_open_wire(ctx, glow_ctx, draw_txt, fonts, 1495, "RSA | ECC | LWE", "OPEN CHANNEL CRYPTOGRAPHY", "Verified in F#", "Lattices resist both factoring & quantum", beat_p, True)
        return

    ox, oy, unit = W * 0.34, 1368.0, 12.2
    r1, r2 = s["reducedBasis"]
    b1, b2 = s["initialBasis"]
    for i in range(-11, 12):
        for j in range(-11, 12):
            sx, sy = ox + (i * r1[0] + j * r2[0]) * unit, oy - (i * r1[1] + j * r2[1]) * unit
            if 64 <= sx <= W - 64 and 1005 <= sy <= 1470:
                ctx.arc(sx, sy, 3.4, 0, math.tau); ctx.set_source_rgba(0.45, 0.78, 1.0, 0.52); ctx.fill()

    def draw_vec(vx, vy, col, lbl, dashed=False):
        ex, ey = ox + vx * unit, oy - vy * unit
        for target, lw in ((ctx, 3.2), (glow_ctx, 5.8)):
            target.save()
            if dashed:
                target.set_dash([9, 6])
            target.move_to(ox, oy); target.line_to(ex, ey); target.set_source_rgba(*rgb01(col), 0.95); target.set_line_width(lw); target.stroke()
            target.set_dash([]); target.arc(ex, ey, 6.0, 0, math.tau); target.fill(); target.restore()
        draw_txt.text((ex + 14, ey - 10), lbl, font=fonts["mono_sm"], fill=col, anchor="lm")

    if mode == "lat_grid":
        draw_vec(r1[0], r1[1], MINT, f"r1=({r1[0]},{r1[1]})")
        draw_vec(r2[0], r2[1], CYAN, f"r2=({r2[0]},{r2[1]})")
    elif mode == "lat_bases":
        draw_vec(b1[0], b1[1], CORAL, f"public b1=({b1[0]},{b1[1]})", dashed=True)
        draw_vec(b2[0], b2[1], GOLD, f"public b2=({b2[0]},{b2[1]})", dashed=True)
        draw_vec(r1[0], r1[1], MINT, f"secret r1=({r1[0]},{r1[1]})")
        draw_vec(r2[0], r2[1], CYAN, f"secret r2=({r2[0]},{r2[1]})")
    elif mode == "lat_gauss":
        hist = s["basisHistory"]
        pos = ease_in_out(beat_p) * max(1, len(hist) - 1)
        idx0 = min(len(hist) - 1, int(pos))
        idx1 = min(len(hist) - 1, idx0 + 1)
        frac = pos - idx0
        u0, v0 = hist[idx0]; u1, v1 = hist[idx1]
        ux, uy = u0[0] + (u1[0] - u0[0]) * frac, u0[1] + (u1[1] - u0[1]) * frac
        vx, vy = v0[0] + (v1[0] - v0[0]) * frac, v0[1] + (v1[1] - v0[1]) * frac
        draw_vec(b1[0], b1[1], (150, 90, 120), "start b1", dashed=True)
        draw_vec(ux, uy, MINT, f"u=({ux:.1f},{uy:.1f})")
        draw_vec(vx, vy, CYAN, f"v=({vx:.1f},{vy:.1f})")
        draw_txt.text((W - 84, 1030), f"det(B) = {s['det']} (INVARIANT)", font=fonts["mono"], fill=GOLD, anchor="rm")
    elif mode in ("lat_highdim", "lat_lwe"):
        draw_vec(r1[0], r1[1], MINT, f"r1=({r1[0]},{r1[1]})")
        draw_vec(r2[0], r2[1], CYAN, f"r2=({r2[0]},{r2[1]})")
        lat_pt = (r1[0] * 3 + r2[0] * 2, r1[1] * 3 + r2[1] * 2)
        noise = (1.6, -1.3)
        lsx, lsy = ox + lat_pt[0] * unit, oy - lat_pt[1] * unit
        nsx, nsy = ox + (lat_pt[0] + noise[0]) * unit, oy - (lat_pt[1] + noise[1]) * unit
        ctx.save(); ctx.arc(lsx, lsy, 42.0, 0, math.tau); ctx.set_source_rgba(*rgb01(GOLD), 0.55); ctx.set_line_width(2.0); ctx.stroke(); ctx.restore()
        snap_t = ease_in_out(clamp((beat_p - 0.35) / 0.55)) if mode == "lat_lwe" else 0.0
        cur_x, cur_y = nsx + (lsx - nsx) * snap_t, nsy + (lsy - nsy) * snap_t
        for target, lw in ((ctx, 2.5), (glow_ctx, 4.5)):
            target.move_to(nsx, nsy); target.line_to(cur_x, cur_y); target.set_source_rgba(*rgb01(GOLD), 0.95); target.set_line_width(lw); target.stroke()
            target.arc(cur_x, cur_y, 8.5, 0, math.tau); target.set_source_rgba(*rgb01(BRIGHT), 0.98); target.fill()
        draw_txt.text((nsx + 18, nsy - 14), "LWE: c = <a,s> + e + m·q/2 = 89", font=fonts["mono_sm"], fill=GOLD, anchor="lm")
        if mode == "lat_lwe" and snap_t > 0.7:
            draw_txt.text((lsx + 18, lsy + 18), "SNAPPED → DECODED BIT = 1", font=fonts["mono"], fill=MINT, anchor="lm")

    draw_open_wire(ctx, glow_ctx, draw_txt, fonts, 1495, "bit=1 + noise e=3", f"OPEN WIRE: LWE cipher = {s['lweCipher']} (mod 97)", f"Secret s → decoded {s['lweDecodedBit']}", "Noisy vector decoding is quantum-hard", beat_p, True)


_G_BG = None
_G_FONTS = None
_G_SCENES = None
_G_LAYOUTS = None


def init_worker():
    global _G_BG, _G_FONTS, _G_SCENES, _G_LAYOUTS
    _G_BG = build_background()
    _G_FONTS = load_fonts()
    _G_SCENES = {k: json.loads((TRACES_DIR / f"trace_{k}.json").read_text(encoding="utf-8")) for k in ("rsa", "ecc", "lattice")}
    _G_LAYOUTS = {k: compute_radial_layout(v) for k, v in _G_SCENES.items()}


def render_single_frame(args: Tuple[Dict[str, Any], int, int]) -> bytes:
    ep, frame_idx, total_frames = args
    t_sec = frame_idx / float(FPS)
    scene = _G_SCENES[ep["scene"]]
    layout = _G_LAYOUTS[ep["scene"]]
    fonts = _G_FONTS

    beats = ep["beats"]
    active_beat = beats[-1]
    beat_idx = len(beats) - 1
    for i, b in enumerate(beats):
        if t_sec < b["slot_end_s"]:
            active_beat = b
            beat_idx = i
            break

    beat_dur = max(0.2, active_beat["slot_end_s"] - active_beat["start_s"])
    beat_p = clamp((t_sec - active_beat["start_s"]) / beat_dur)

    mode = active_beat["mode"]
    focus_fn_key, tr_a, tr_b, zoom_level = BEAT_CHOREOGRAPHY.get(mode, (None, 0.0, 1.0, 1.0))

    n_events = len(scene["events"])
    trace_pos = (tr_a + (tr_b - tr_a) * beat_p) * (n_events - 1)
    ev_idx = min(n_events - 1, max(0, int(trace_pos)))
    sub_p = trace_pos - ev_idx

    main_surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H)
    glow_surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H)
    ctx = cairo.Context(main_surf)
    glow_ctx = cairo.Context(glow_surf)

    txt_img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    glow_txt_img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    draw_txt = ImageDraw.Draw(txt_img)
    glow_txt = ImageDraw.Draw(glow_txt_img)

    alert = mode in ("factor_attack", "lat_quantum")

    # Top Tron Header HUD
    draw_txt.text((44, 52), "PRIME", font=fonts["flynn_xl"], fill=CYAN, anchor="lm")
    glow_txt.text((44, 52), "PRIME", font=fonts["flynn_xl"], fill=CYAN, anchor="lm")
    draw_txt.text((46, 108), f"Theme: TRON  |  Lang: F#  |  Beat {beat_idx + 1}/{len(beats)}", font=fonts["label"], fill=ICE, anchor="lm")
    draw_txt.text((W - 44, 50), ep["title"], font=fonts["flynn_md"], fill=BRIGHT, anchor="rm")
    draw_txt.text((W - 44, 96), f"STEP {ev_idx + 1:03d}/{n_events:03d}  |  {t_sec:05.2f}s", font=fonts["mono_sm"], fill=CYAN, anchor="rm")

    for target, lw in ((ctx, 2.0), (glow_ctx, 5.0)):
        target.move_to(34, 146); target.line_to(W - 34, 146)
        target.set_source_rgba(*rgb01(CORAL if alert else CYAN), 0.85); target.set_line_width(lw); target.stroke()

    # Upper Stage: Padded Radial Wires + 3D Coin Stacks + Dynamic Camera Zoom & Opened AST Bit-Math!
    draw_radial_stage(ctx, glow_ctx, draw_txt, glow_txt, fonts, scene, layout, ev_idx, sub_p, t_sec, focus_fn_key, zoom_level, beat_p, alert_mode=alert)

    # Lower Stage: Synchronized Cryptographic Geometry
    draw_math_stage(ctx, glow_ctx, draw_txt, glow_txt, fonts, scene, mode, beat_p, t_sec)

    # Bottom Social Captions
    cap_lines = textwrap.wrap(active_beat["caption"], width=36)[:3]
    ctx.save(); ctx.set_source_rgba(0.0, 0.05, 0.18, 0.84); ctx.rectangle(44, 1676, W - 88, 174); ctx.fill()
    ctx.set_source_rgba(*rgb01(CORAL if alert else CYAN), 0.55); ctx.set_line_width(1.6); ctx.rectangle(44, 1676, W - 88, 174); ctx.stroke(); ctx.restore()
    draw_txt.multiline_text((W * 0.5, 1763), "\n".join(cap_lines), font=fonts["caption"], fill=BRIGHT, anchor="mm", align="center", spacing=10)

    bar_w = (W - 88) * (frame_idx / max(1.0, total_frames - 1))
    for target, h_bar in ((ctx, 5.0), (glow_ctx, 8.0)):
        target.rectangle(44, 1872, bar_w, h_bar); target.set_source_rgba(*rgb01(CORAL if alert else CYAN), 0.95); target.fill()

    def cairo_to_rgba(surf: cairo.ImageSurface) -> np.ndarray:
        buf = np.frombuffer(surf.get_data(), dtype=np.uint8).reshape((H, W, 4))
        rgba = np.empty_like(buf)
        rgba[:, :, 0] = buf[:, :, 2]; rgba[:, :, 1] = buf[:, :, 1]; rgba[:, :, 2] = buf[:, :, 0]; rgba[:, :, 3] = buf[:, :, 3]
        return rgba

    main_rgba = cairo_to_rgba(main_surf)
    glow_rgba = cairo_to_rgba(glow_surf)
    txt_rgba = np.array(txt_img, dtype=np.uint8)
    gtxt_rgba = np.array(glow_txt_img, dtype=np.uint8)

    glow_rgb = np.clip(glow_rgba[:, :, :3].astype(np.uint16) + gtxt_rgba[:, :, :3].astype(np.uint16), 0, 255).astype(np.uint8)
    small = Image.fromarray(glow_rgb, mode="RGB").resize((W // 4, H // 4), Image.BILINEAR)
    bloom_tight = small.filter(ImageFilter.GaussianBlur(radius=3.5)).resize((W, H), Image.BILINEAR)
    bloom_wide = small.filter(ImageFilter.GaussianBlur(radius=9.5)).resize((W, H), Image.BILINEAR)

    comp = _G_BG.astype(np.float32)
    a_m = main_rgba[:, :, 3:4].astype(np.float32) / 255.0
    comp = comp * (1.0 - a_m) + main_rgba[:, :, :3].astype(np.float32)
    comp += np.array(bloom_tight, dtype=np.float32) * 0.62 + np.array(bloom_wide, dtype=np.float32) * 0.55
    a_t = txt_rgba[:, :, 3:4].astype(np.float32) / 255.0
    comp = comp * (1.0 - a_t) + txt_rgba[:, :, :3].astype(np.float32) * a_t
    return np.clip(comp, 0, 255).astype(np.uint8).tobytes()


def write_srt(ep: Dict[str, Any], srt_path: pathlib.Path) -> None:
    def fmt_ts(sec: float) -> str:
        ms = int(round(sec * 1000))
        return f"{ms // 3600000:02d}:{(ms % 3600000) // 60000:02d}:{(ms % 60000) // 1000:02d},{ms % 1000:03d}"

    blocks = [f"{i}\n{fmt_ts(b['start_s'])} --> {fmt_ts(b['end_s'])}\n{b['narration']}\n" for i, b in enumerate(ep["beats"], 1)]
    srt_path.write_text("\n".join(blocks), encoding="utf-8")


def build_audio_track(ep: Dict[str, Any], out_wav: pathlib.Path) -> None:
    cmd = ["ffmpeg", "-hide_banner", "-loglevel", "error", "-y"]
    filter_parts, mix_inputs = [], []
    for i, b in enumerate(ep["beats"]):
        cmd += ["-i", str(ROOT / b["audio_file"])]
        delay_ms = int(round(b["start_s"] * 1000))
        filter_parts.append(f"[{i}:a]aformat=sample_rates=48000:channel_layouts=stereo,adelay={delay_ms}|{delay_ms}[a{i}]")
        mix_inputs.append(f"[a{i}]")
    total_s = ep["duration_s"]
    fc = (
        ";".join(filter_parts)
        + f";{''.join(mix_inputs)}amix=inputs={len(ep['beats'])}:normalize=0,"
        + f"apad=whole_dur={total_s:.3f},atrim=0:{total_s:.3f},"
        + "loudnorm=I=-16.0:TP=-1.5:LRA=11.0[aout]"
    )
    cmd += ["-filter_complex", fc, "-map", "[aout]", "-c:a", "pcm_s16le", "-ar", "48000", str(out_wav)]
    subprocess.run(cmd, check=True)


def render_episode(ep: Dict[str, Any], pool: mp.Pool) -> pathlib.Path:
    ep_id = ep["id"]
    total_frames = int(round(ep["duration_s"] * FPS))
    out_mp4 = OUT_DIR / f"{ep_id}_1080x1920.mp4"
    out_srt = OUT_DIR / f"{ep_id}.srt"
    tmp_audio = OUT_DIR / f"{ep_id}_audio.wav"

    t0 = time.time()
    print(f"=== Rendering {ep_id}: {total_frames} frames ({ep['duration_s']:.2f}s @ {FPS}fps) ===")
    write_srt(ep, out_srt)
    build_audio_track(ep, tmp_audio)

    ffmpeg_cmd = [
        "ffmpeg", "-hide_banner", "-loglevel", "error", "-y",
        "-f", "rawvideo", "-pix_fmt", "rgb24", "-s:v", f"{W}x{H}", "-r", str(FPS), "-i", "pipe:0",
        "-i", str(tmp_audio),
        "-map", "0:v:0", "-map", "1:a:0",
        "-vf", "scale=out_color_matrix=bt709:out_range=tv,format=yuv420p",
        "-c:v", "libx264", "-preset", "medium", "-crf", "19",
        "-profile:v", "high", "-level:v", "4.1", "-g", str(FPS * 2), "-bf", "2",
        "-color_primaries", "bt709", "-color_trc", "bt709", "-colorspace", "bt709",
        "-c:a", "aac", "-b:a", "192k", "-ar", "48000",
        "-movflags", "+faststart", "-shortest",
        str(out_mp4),
    ]
    proc = subprocess.Popen(ffmpeg_cmd, stdin=subprocess.PIPE)
    assert proc.stdin is not None
    tasks = [(ep, f, total_frames) for f in range(total_frames)]
    for idx, frame_bytes in enumerate(pool.imap(render_single_frame, tasks, chunksize=8)):
        proc.stdin.write(frame_bytes)
        if (idx + 1) % 300 == 0 or (idx + 1) == total_frames:
            print(f"  [{ep_id}] {idx + 1}/{total_frames} frames ({time.time() - t0:.1f}s)")
    proc.stdin.close()
    rc = proc.wait()
    tmp_audio.unlink(missing_ok=True)
    if rc != 0:
        raise RuntimeError(f"ffmpeg failed for {ep_id} with exit code {rc}")
    mb = out_mp4.stat().st_size / (1024 * 1024)
    print(f"  [DONE] {out_mp4.name} ({mb:.2f} MB) in {time.time() - t0:.1f}s")
    return out_mp4


def main() -> None:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    timelines = json.loads(TIMELINES_PATH.read_text(encoding="utf-8"))
    only = set(sys.argv[1:])
    workers = min(24, max(4, os.cpu_count() or 8))
    print(f"Starting Prime 2.0 Vertical Renderer (v2: Radial Wires + Coin Stacks + Zoomed AST) with {workers} workers...")
    with mp.Pool(processes=workers, initializer=init_worker) as pool:
        for ep in timelines["episodes"]:
            if only and ep["id"] not in only:
                continue
            render_episode(ep, pool)


if __name__ == "__main__":
    main()
