#!/usr/bin/env python3
"""
PRIME 2.0 Vertical Explainer Video Renderer (1080x1920, 30fps, Tron HDR Bloom)
Consumes real F# execution traces (PrimeCrypto) + measured ElevenLabs JohnV4 timelines.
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
from typing import Any, Dict, List, Tuple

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


def rgb01(c: Tuple[int, int, int]) -> Tuple[float, float, float]:
    return (c[0] / 255.0, c[1] / 255.0, c[2] / 255.0)


def clamp(v: float, lo: float = 0.0, hi: float = 1.0) -> float:
    return max(lo, min(hi, v))


def ease_in_out(t: float) -> float:
    t = clamp(t)
    return t * t * (3.0 - 2.0 * t)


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
        "title": ImageFont.truetype(framd, 26),
        "sub": ImageFont.truetype(framd, 19),
        "label": ImageFont.truetype(framd, 18),
        "label_sm": ImageFont.truetype(framd, 15),
        "caption": ImageFont.truetype(framd, 34),
        "mono": ImageFont.truetype(mono, 20),
        "mono_sm": ImageFont.truetype(mono, 17),
        "mono_lg": ImageFont.truetype(mono, 24),
        "thin": ImageFont.truetype(roboto, 22),
    }


def build_background() -> np.ndarray:
    """Precompute deep Tron blue vertical gradient + subtle blueprint grid."""
    y = np.linspace(0.0, 1.0, H, dtype=np.float32)[:, None]
    bg = np.zeros((H, W, 3), dtype=np.float32)
    # 3-stop vertical gradient
    for ch in range(3):
        top_v = BG_TOP[ch]
        mid_v = BG_MID[ch]
        bot_v = BG_BOT[ch]
        col = np.where(y < 0.45, top_v + (mid_v - top_v) * (y / 0.45), mid_v + (bot_v - mid_v) * ((y - 0.45) / 0.55))
        bg[:, :, ch] = col

    # Subtle radial glow behind upper & lower stages
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    r1 = np.exp(-(((xx - W * 0.5) ** 2 + (yy - 520.0) ** 2) / (2.0 * 320.0 ** 2)))
    r2 = np.exp(-(((xx - W * 0.5) ** 2 + (yy - 1290.0) ** 2) / (2.0 * 340.0 ** 2)))
    bg[:, :, 0] += 8.0 * (r1 + r2)
    bg[:, :, 1] += 22.0 * (r1 + r2)
    bg[:, :, 2] += 48.0 * (r1 + r2)

    # Blueprint grid lines
    grid_step = 45
    bg[::grid_step, :, 1] += 10.0
    bg[::grid_step, :, 2] += 22.0
    bg[:, ::grid_step, 1] += 10.0
    bg[:, ::grid_step, 2] += 22.0

    return np.clip(bg, 0, 255).astype(np.uint8)


def compute_radial_layout(scene: Dict[str, Any]) -> Dict[str, Any]:
    """Compute Eukaryotic radial layout for upper vertical stage (1080 x 650 centered at y=505)."""
    cx, cy = W * 0.5, 505.0
    orbit_r = 282.0
    pub_r = 122.0
    priv_r = 62.0
    nuc_r = 15.0

    angles = [-math.pi / 2.0, 5.0 * math.pi / 6.0, math.pi / 6.0]
    node_pos: Dict[str, Dict[str, Any]] = {
        "MAIN.main": {"x": cx, "y": cy, "r": 20.0, "module": "MAIN", "fn": "main"}
    }
    objs = []

    for idx, mod in enumerate(scene["modules"]):
        ang = angles[idx % len(angles)]
        ox = cx + orbit_r * math.cos(ang)
        oy = cy + orbit_r * math.sin(ang)
        toward = math.atan2(cy - oy, cx - ox)

        pub_fns = [f for f in mod["functions"] if f["privacy"] == "public"]
        priv_fns = [f for f in mod["functions"] if f["privacy"] == "private"]

        def place_arc(fns: List[Dict[str, Any]], rad: float, spread: float):
            out = []
            n = len(fns)
            for i, f in enumerate(fns):
                t = 0.0 if n == 1 else (i / (n - 1) - 0.5)
                a = toward + t * spread
                fx = ox + rad * math.cos(a)
                fy = oy + rad * math.sin(a)
                item = {**f, "x": fx, "y": fy, "angle": a, "r": 16.5, "module": mod["id"]}
                node_pos[f"{mod['id']}.{f['name']}"] = item
                out.append(item)
            return out

        pub_nodes = place_arc(pub_fns, pub_r, min(1.60, 0.44 * max(1, len(pub_fns) - 1)))
        priv_nodes = place_arc(priv_fns, priv_r, min(1.75, 0.56 * max(1, len(priv_fns) - 1)))
        objs.append(
            {
                "mod": mod,
                "ox": ox,
                "oy": oy,
                "toward": toward,
                "pub_r": pub_r,
                "priv_r": priv_r,
                "nuc_r": nuc_r,
                "pub_nodes": pub_nodes,
                "priv_nodes": priv_nodes,
            }
        )

    edges = []
    for raw in scene["edges"]:
        if isinstance(raw, list):
            edges.append(tuple(raw))
        else:
            edges.append((raw["Item1"], raw["Item2"], raw["Item3"], raw["Item4"]))

    return {"cx": cx, "cy": cy, "node_pos": node_pos, "objs": objs, "edges": edges}


def draw_rotor(ctx: cairo.Context, glow_ctx: cairo.Context, x: float, y: float, r: float, active: bool, angle: float, accent=CYAN):
    """Draw the iconic Unity Prime 3-blade IOGC function disc."""
    for target, is_glow in ((ctx, False), (glow_ctx, True)):
        if is_glow and not active:
            continue
        target.save()
        target.translate(x, y)
        target.arc(0, 0, r, 0, math.tau)
        if active:
            target.set_source_rgba(*rgb01(accent if is_glow else BRIGHT), 0.92 if not is_glow else 0.78)
        else:
            target.set_source_rgba(0.24, 0.31, 0.50, 0.85)
        target.fill_preserve()
        target.set_line_width(3.0 if active else 1.4)
        target.set_source_rgba(*rgb01(BRIGHT if active else (90, 130, 195)), 0.95)
        target.stroke()

        if not is_glow:
            # 3 radial dark blades
            for k in range(3):
                a0 = angle + k * (math.tau / 3.0) + 0.19
                a1 = a0 + (math.tau / 3.0) - 0.38
                target.move_to(0, 0)
                target.arc(0, 0, r * 0.78, a0, a1)
                target.close_path()
                target.set_source_rgba(0.04, 0.13, 0.36, 0.95)
                target.fill()
        target.restore()


def draw_panel_frame(ctx: cairo.Context, x: float, y: float, w: float, h: float, accent=CYAN):
    ctx.save()
    ctx.set_source_rgba(0.0, 0.06, 0.21, 0.62)
    ctx.rectangle(x, y, w, h)
    ctx.fill()
    ctx.set_source_rgba(*rgb01(accent), 0.38)
    ctx.set_line_width(1.6)
    ctx.rectangle(x, y, w, h)
    ctx.stroke()
    # Tron corner ticks
    tl = 18.0
    ctx.set_source_rgba(*rgb01(accent), 0.92)
    ctx.set_line_width(2.6)
    for cx0, cy0, dx, dy in [
        (x, y, 1, 1),
        (x + w, y, -1, 1),
        (x, y + h, 1, -1),
        (x + w, y + h, -1, -1),
    ]:
        ctx.move_to(cx0, cy0 + dy * tl)
        ctx.line_to(cx0, cy0)
        ctx.line_to(cx0 + dx * tl, cy0)
        ctx.stroke()
    ctx.restore()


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
    alert_mode: bool = False,
):
    events = scene["events"]
    ev = events[ev_idx % len(events)]
    from_key = f"{ev['fromModule']}.{ev['fromFn']}"
    to_key = f"{ev['toModule']}.{ev['toFn']}"
    cx, cy = layout["cx"], layout["cy"]
    accent = CORAL if alert_mode else CYAN

    draw_panel_frame(ctx, 34, 170, W - 68, 750, accent=accent)

    # Static + active conduits
    for m1, f1, m2, f2 in layout["edges"]:
        a = layout["node_pos"].get(f"{m1}.{f1}")
        b = layout["node_pos"].get(f"{m2}.{f2}")
        if not a or not b:
            continue
        live = (from_key == f"{m1}.{f1}" and to_key == f"{m2}.{f2}") or (
            from_key == f"{m2}.{f2}" and to_key == f"{m1}.{f1}"
        )
        mx = (a["x"] + b["x"]) * 0.5 + (cx - (a["x"] + b["x"]) * 0.5) * 0.16
        my = (a["y"] + b["y"]) * 0.5 + (cy - (a["y"] + b["y"]) * 0.5) * 0.16

        for target, is_glow in ((ctx, False), (glow_ctx, True)):
            if is_glow and not live:
                continue
            target.save()
            target.move_to(a["x"], a["y"])
            target.curve_to(mx, my, mx, my, b["x"], b["y"])
            if live:
                target.set_source_rgba(*rgb01(CORAL if alert_mode else BRIGHT), 0.95)
                target.set_line_width(4.2 if is_glow else 2.6)
            else:
                target.set_source_rgba(0.24, 0.52, 0.85, 0.34)
                target.set_line_width(1.3)
            target.stroke()
            target.restore()

    # Eukaryotic objects
    for o in layout["objs"]:
        mod = o["mod"]
        ox, oy, toward = o["ox"], o["oy"], o["toward"]

        # Public membrane arc
        ctx.save()
        ctx.arc(ox, oy, o["pub_r"], toward - 0.92, toward + 0.92)
        ctx.set_source_rgba(0.32, 0.55, 0.88, 0.58)
        ctx.set_line_width(5.0)
        ctx.stroke()

        # Private membrane arc
        if o["priv_nodes"]:
            ctx.arc(ox, oy, o["priv_r"], toward - 0.95, toward + 0.95)
            ctx.set_source_rgba(0.22, 0.42, 0.72, 0.48)
            ctx.set_line_width(4.0)
            ctx.stroke()

        # Nucleus ring + constants
        ctx.arc(ox, oy, o["nuc_r"], 0, math.tau)
        ctx.set_source_rgba(*rgb01(CYAN), 0.9)
        ctx.set_line_width(2.0)
        ctx.stroke()

        nuc = mod["nucleus"]
        for ni, _nv in enumerate(nuc):
            na = toward + (ni - (len(nuc) - 1) / 2.0) * 0.44
            nx = ox + (o["nuc_r"] + 13.0) * math.cos(na)
            ny = oy + (o["nuc_r"] + 13.0) * math.sin(na)
            ctx.arc(nx, ny, 3.8, 0, math.tau)
            ctx.set_source_rgba(*rgb01(BRIGHT), 0.9)
            ctx.fill()
        ctx.restore()

        # FLYNN Object label behind nucleus
        lx = ox - math.cos(toward) * (o["nuc_r"] + 34.0)
        ly = oy - math.sin(toward) * (o["nuc_r"] + 34.0)
        draw_txt.text((lx, ly), mod["label"], font=fonts["flynn_md"], fill=CYAN, anchor="mm")
        glow_txt.text((lx, ly), mod["label"], font=fonts["flynn_md"], fill=CYAN, anchor="mm")

        # Function rotors + clean non-overlapping labels
        for fn in o["priv_nodes"] + o["pub_nodes"]:
            fkey = f"{mod['id']}.{fn['name']}"
            active = fkey in (from_key, to_key)
            spin = t_sec * 2.8 if active else 0.0
            draw_rotor(ctx, glow_ctx, fn["x"], fn["y"], fn["r"], active, fn["angle"] + spin, accent=accent)

            # Place label outward along radial ray with clean offset
            off = fn["r"] + 14.0
            tx = fn["x"] + math.cos(fn["angle"]) * off
            ty = fn["y"] + math.sin(fn["angle"]) * off
            anc = "lm" if math.cos(fn["angle"]) >= -0.15 else "rm"
            col = BRIGHT if active else (105, 195, 235)
            draw_txt.text((tx, ty), fn["name"], font=fonts["label_sm"], fill=col, anchor=anc)

    # Central MAIN execution clock ring (matches Unity Breadcrumbs!)
    clock_r = 48.0
    prog = (ev_idx + sub_p) / max(1, len(events))
    for target, is_glow in ((ctx, False), (glow_ctx, True)):
        target.save()
        target.translate(cx, cy)
        if not is_glow:
            target.arc(0, 0, clock_r, 0, math.tau)
            target.set_source_rgba(0.45, 0.72, 1.0, 0.35)
            target.set_line_width(2.0)
            target.stroke()
        target.arc(0, 0, clock_r, -math.pi / 2.0, -math.pi / 2.0 + prog * math.tau)
        target.set_source_rgba(*rgb01(CORAL if alert_mode else BRIGHT), 0.95)
        target.set_line_width(4.2 if is_glow else 3.0)
        target.stroke()
        # Red start tick
        target.move_to(0, -clock_r + 7)
        target.line_to(0, -clock_r - 11)
        target.set_source_rgba(1.0, 0.22, 0.30, 1.0)
        target.set_line_width(3.4)
        target.stroke()
        if not is_glow:
            target.arc(0, 0, 12.0, 0, math.tau)
            target.set_source_rgba(*rgb01(ICE), 0.85)
            target.set_line_width(1.8)
            target.stroke()
        target.restore()

    draw_txt.text((cx, cy + clock_r + 18), scene["entryLabel"], font=fonts["label_sm"], fill=ICE, anchor="mm")

    # Moving DataVec bit packet (glowing binary trits!)
    p_a = layout["node_pos"].get(from_key, layout["node_pos"]["MAIN.main"])
    p_b = layout["node_pos"].get(to_key, layout["node_pos"]["MAIN.main"])
    mx = (p_a["x"] + p_b["x"]) * 0.5 + (cx - (p_a["x"] + p_b["x"]) * 0.5) * 0.16
    my = (p_a["y"] + p_b["y"]) * 0.5 + (cy - (p_a["y"] + p_b["y"]) * 0.5) * 0.16
    t = ease_in_out(sub_p)
    qx = (1 - t) ** 2 * p_a["x"] + 2 * (1 - t) * t * mx + t ** 2 * p_b["x"]
    qy = (1 - t) ** 2 * p_a["y"] + 2 * (1 - t) * t * my + t ** 2 * p_b["y"]

    bits = "".join(ch for ch in str(ev.get("bits", "1")) if ch in "01")[-8:] or "1"
    pkt_col = CORAL if alert_mode else (MINT if ev["kind"] == "Exit" else BRIGHT)
    for bi, bch in enumerate(bits):
        bx = qx + (bi - (len(bits) - 1) / 2.0) * 8.0
        by = qy + math.sin(bi * 0.7 + t_sec * 6.0) * 2.2
        rad = 4.5 if bch == "1" else 2.8
        for target, is_glow in ((ctx, False), (glow_ctx, True)):
            if is_glow and bch != "1":
                continue
            target.arc(bx, by, rad * (1.3 if is_glow else 1.0), 0, math.tau)
            target.set_source_rgba(*rgb01(pkt_col if bch == "1" else DIM), 0.95 if bch == "1" else 0.65)
            target.fill()

    draw_txt.text((qx, qy - 17), str(ev["value"]), font=fonts["mono_sm"], fill=BRIGHT, anchor="mm")

    # Compact live F# function + DataVec strip at bottom of upper stage (y=828..912)
    ctx.save()
    ctx.set_source_rgba(0.0, 0.09, 0.28, 0.85)
    ctx.rectangle(52, 824, W - 104, 82)
    ctx.fill()
    ctx.set_source_rgba(*rgb01(accent), 0.45)
    ctx.set_line_width(1.2)
    ctx.rectangle(52, 824, W - 104, 82)
    ctx.stroke()
    ctx.restore()

    fn_line = f"{ev['kind'].upper()}  {ev['toModule']}.{ev['toFn']}  [{ev['label']}]"
    draw_txt.text((70, 845), fn_line[:58], font=fonts["mono"], fill=MINT if ev["kind"] == "Exit" else CYAN, anchor="lm")
    draw_txt.text((70, 882), f"F# DataVec bits: {bits}   |   stack depth: {ev['depth']}", font=fonts["mono_sm"], fill=ICE, anchor="lm")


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

    # Open channel wire
    wx1, wx2, wy = x0 + 205.0, x0 + w - 205.0, y0 + 46.0
    for target, lw in ((ctx, 2.4), (glow_ctx, 4.0)):
        target.move_to(wx1, wy)
        target.line_to(wx2, wy)
        target.set_source_rgba(*rgb01(col), 0.9)
        target.set_line_width(lw)
        target.stroke()

    # Moving packet along wire
    px = wx1 + (wx2 - wx1) * (p % 1.0)
    for target, rad in ((ctx, 6.5), (glow_ctx, 10.5)):
        target.arc(px, wy, rad, 0, math.tau)
        target.set_source_rgba(*rgb01(GOLD if secure else CORAL), 0.95)
        target.fill()

    # Eve tap drop line
    ex = W * 0.5
    ctx.set_dash([5, 4])
    ctx.move_to(ex, wy)
    ctx.line_to(ex, y0 + 82)
    ctx.set_source_rgba(*rgb01(CORAL), 0.8)
    ctx.set_line_width(1.8)
    ctx.stroke()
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
    """Render synchronized mathematical & open-channel visualization in lower stage (y=940..1645)."""
    alert = mode in ("factor_attack", "lat_quantum")
    draw_panel_frame(ctx, 34, 940, W - 68, 705, accent=CORAL if alert else CYAN)

    s = scene["summary"]
    panel_cx = W * 0.5
    panel_cy = 1230.0

    # ---------- EPISODE 1: RSA & PRIME FACTORING ----------
    if mode in ("intro_rsa", "radial_overview", "fsharp_rewrite", "miller_rabin", "rsa_trapdoor", "rsa_encrypt", "rsa_decrypt", "factor_attack", "rsa_to_ecc"):
        tag = {
            "intro_rsa": "CRYPTOGRAPHIC THREAT // POLYNOMIAL-TIME FACTORING?",
            "radial_overview": "PRIME ARCHITECTURE // EUKARYOTIC RADIAL CELLS",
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
            # Clean comparison card: Primestar bugs fixed -> F# guarantees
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
                ctx.rectangle(68, ry, W - 136, 88)
                ctx.fill()
                ctx.set_source_rgba(*rgb01(MINT), 0.7 * reveal)
                ctx.set_line_width(1.6)
                ctx.rectangle(68, ry, W - 136, 88)
                ctx.stroke()
                ctx.restore()
                draw_txt.text((90, ry + 26), k, font=fonts["title"], fill=MINT, anchor="lm")
                draw_txt.text((90, ry + 60), v, font=fonts["mono_sm"], fill=BRIGHT, anchor="lm")
            draw_open_wire(ctx, glow_ctx, draw_txt, fonts, 1495, "F# PrimeCrypto", "50 VERIFIED TRACE EVENTS", "ROUND-TRIP OK", "Zero math defects", beat_p, True)
            return

        if mode == "rsa_trapdoor":
            # Visual forward multiplication vs locked reverse factoring
            y_mid = 1210.0
            # Left boxes p=61, q=53 -> Right box N=3233
            for bx, by, lbl, val, col in [
                (170, y_mid - 70, "PRIME p", "61", MINT),
                (170, y_mid + 70, "PRIME q", "53", MINT),
                (850, y_mid, "MODULUS N", "3233", CYAN),
            ]:
                for target, lw in ((ctx, 2.2), (glow_ctx, 4.0)):
                    target.arc(bx, by, 68, 0, math.tau)
                    target.set_source_rgba(*rgb01(col), 0.9)
                    target.set_line_width(lw)
                    target.stroke()
                draw_txt.text((bx, by - 16), lbl, font=fonts["label_sm"], fill=ICE, anchor="mm")
                draw_txt.text((bx, by + 16), val, font=fonts["flynn_lg"], fill=BRIGHT, anchor="mm")

            # Easy forward arrow (top)
            for target, lw in ((ctx, 3.0), (glow_ctx, 5.0)):
                target.move_to(260, y_mid - 45)
                target.line_to(750, y_mid - 45)
                target.set_source_rgba(*rgb01(MINT), 0.95)
                target.set_line_width(lw)
                target.stroke()
            draw_txt.text((505, y_mid - 74), "MULTIPLY: 61 × 53 = 3233  (EASY: O(n²))", font=fonts["mono"], fill=MINT, anchor="mm")

            # Hard reverse barrier (bottom)
            ctx.save()
            ctx.set_dash([10, 8])
            ctx.move_to(750, y_mid + 55)
            ctx.line_to(260, y_mid + 55)
            ctx.set_source_rgba(*rgb01(CORAL), 0.9)
            ctx.set_line_width(3.0)
            ctx.stroke()
            ctx.set_dash([])
            ctx.restore()
            draw_txt.text((505, y_mid + 88), "FACTOR N → p, q  (THE RSA LOCK)", font=fonts["mono"], fill=CORAL, anchor="mm")
            draw_txt.text((505, 1385), "phi(N) = 60 × 52 = 3120   |   Public e = 17   |   Private d = 2753", font=fonts["mono"], fill=GOLD, anchor="mm")
            draw_open_wire(ctx, glow_ctx, draw_txt, fonts, 1495, "e=17, N=3233", "PUBLIC LOCK PUBLISHED", "Secret d=2753", "Cannot derive d without p & q", beat_p, True)
            return

        if mode == "rsa_to_ecc":
            # Fading red RSA ring left, rising bright cyan elliptic curve right
            R = 130.0
            ctx.save()
            ctx.arc(285, 1230, R, 0, math.tau)
            ctx.set_source_rgba(*rgb01(CORAL), 0.65)
            ctx.set_line_width(2.5)
            ctx.stroke()
            ctx.restore()
            draw_txt.text((285, 1218), "RSA", font=fonts["flynn_lg"], fill=CORAL, anchor="mm")
            draw_txt.text((285, 1255), "N = p × q", font=fonts["mono"], fill=CORAL, anchor="mm")

            # Rising Elliptic Curve on right half
            ox, oy, sc = 735.0, 1230.0, 62.0
            for sign in (1.0, -1.0):
                for target, lw in ((ctx, 3.0), (glow_ctx, 5.5)):
                    started = False
                    npts = int(40 + 160 * ease_in_out(beat_p))
                    for i in range(npts):
                        xr = -1.72 + (i / 199.0) * 4.2
                        rhs = xr ** 3 - 2.0 * xr + 2.0
                        if rhs >= 0:
                            yr = sign * math.sqrt(rhs)
                            sx = ox + xr * sc
                            sy = oy - yr * sc
                            if not started:
                                target.move_to(sx, sy)
                                started = True
                            else:
                                target.line_to(sx, sy)
                    target.set_source_rgba(*rgb01(CYAN), 0.95)
                    target.set_line_width(lw)
                    target.stroke()
            draw_txt.text((735, 1415), "ELLIPTIC CURVE: y² = x³ + ax + b", font=fonts["mono"], fill=CYAN, anchor="mm")
            draw_open_wire(ctx, glow_ctx, draw_txt, fonts, 1495, "RSA AT RISK", "NEXT EPISODE → CURVES", "ECDLP SAFE", "Factoring does not break ECC", beat_p, True)
            return

        # Modular Ring (intro_rsa, radial_overview, miller_rabin, rsa_encrypt, rsa_decrypt, factor_attack)
        R = 195.0
        ring_col = CORAL if mode == "factor_attack" else CYAN
        for target, lw in ((ctx, 2.4), (glow_ctx, 4.5)):
            target.arc(panel_cx, panel_cy, R, 0, math.tau)
            target.set_source_rgba(*rgb01(ring_col), 0.78)
            target.set_line_width(lw)
            target.stroke()

        N_pts = 53 if mode == "miller_rabin" else 37
        for i in range(N_pts):
            a = (i / N_pts) * math.tau - math.pi / 2.0
            ctx.arc(panel_cx + math.cos(a) * R, panel_cy + math.sin(a) * R, 2.6, 0, math.tau)
            ctx.set_source_rgba(*rgb01(ICE), 0.55)
            ctx.fill()

        # Animated chords around ring
        max_hops = max(2, int(2 + beat_p * 16))
        cur = 2
        for k in range(max_hops):
            nxt = (cur * cur + (1 if mode == "factor_attack" else 0)) % N_pts
            if nxt == cur:
                nxt = (cur + 7) % N_pts
            a1 = (cur / N_pts) * math.tau - math.pi / 2.0
            a2 = (nxt / N_pts) * math.tau - math.pi / 2.0
            x1, y1 = panel_cx + math.cos(a1) * R, panel_cy + math.sin(a1) * R
            x2, y2 = panel_cx + math.cos(a2) * R, panel_cy + math.sin(a2) * R
            is_last = k == max_hops - 1
            for target, is_glow in ((ctx, False), (glow_ctx, True)):
                if is_glow and not is_last:
                    continue
                target.move_to(x1, y1)
                target.line_to(x2, y2)
                c = CORAL if mode == "factor_attack" else (MINT if is_last else CYAN)
                target.set_source_rgba(*rgb01(c), 0.92 if is_last else 0.42)
                target.set_line_width(3.6 if is_last else 1.5)
                target.stroke()
            cur = nxt

        # Center callout inside ring
        if mode == "miller_rabin":
            big = "p = 61   q = 53"
            sub = "witnesses [2, 3, 5] → PRIME CERTIFIED"
            col = MINT
        elif mode == "rsa_encrypt":
            big = "106¹⁷ mod 3233"
            sub = "= 1696  (CIPHERTEXT)"
            col = GOLD
        elif mode == "rsa_decrypt":
            big = "1696²⁷⁵³ mod 3233"
            sub = "= 106  (RECOVERED)"
            col = MINT
        elif mode == "factor_attack":
            big = "3233 = 53 × 61"
            sub = "POLLARD RHO → d = 2753 CRACKED!"
            col = CORAL
        else:
            big = "N = 3233"
            sub = "p = 61 × q = 53   |   e = 17"
            col = CYAN

        # Subtle dark pill behind center ring readout so chords never obscure text
        ctx.save()
        ctx.set_source_rgba(0.0, 0.06, 0.22, 0.80)
        ctx.rectangle(panel_cx - 235, panel_cy - 44, 470, 92)
        ctx.fill()
        ctx.restore()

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
            "ecc_alice": "DOUBLE-AND-ADD // ALICE: 19 (10011₂) · G = A",
            "ecc_bob": "OPEN EXCHANGE // BOB: 27 (11011₂) · G = B",
            "ecc_shared": "COMMUTATIVE CONVERGENCE // a·B = b·A = S",
            "ecc_ecies": "OPEN CHANNEL ECIES // m = 106 → c = 136 → 106",
            "ecc_to_lattice": "BEYOND ECDLP // VECTOR LATTICES AHEAD",
        }[mode]
        draw_txt.text((58, 968), tag, font=fonts["sub"], fill=CYAN, anchor="lm")

        # Real continuous curve geometry for intro, arch, tangent, chord
        if mode in ("ecc_intro", "ecc_arch", "ecc_tangent", "ecc_chord"):
            ox, oy = W * 0.45, 1235.0
            sx_s, sy_s = 135.0, 95.0

            def to_scr(xr: float, yr: float) -> Tuple[float, float]:
                return (ox + xr * sx_s, oy - yr * sy_s)

            # Axes
            ctx.save()
            ctx.set_source_rgba(0.32, 0.58, 0.92, 0.35)
            ctx.set_line_width(1.4)
            ctx.move_to(75, oy); ctx.line_to(W - 75, oy); ctx.stroke()
            ctx.move_to(ox, 1005); ctx.line_to(ox, 1465); ctx.stroke()
            ctx.restore()

            # Curve y^2 = x^3 - 2x + 2
            prog_draw = ease_in_out(beat_p) if mode == "ecc_intro" else 1.0
            n_samp = max(8, int(240 * prog_draw))
            for sign in (1.0, -1.0):
                for target, lw in ((ctx, 3.2), (glow_ctx, 6.0)):
                    started = False
                    for i in range(n_samp):
                        xr = -1.769 + (i / 239.0) * 4.55
                        rhs = xr ** 3 - 2.0 * xr + 2.0
                        if rhs >= 0:
                            yr = sign * math.sqrt(rhs)
                            px, py = to_scr(xr, yr)
                            if 70 <= px <= W - 70 and 1000 <= py <= 1470:
                                if not started:
                                    target.move_to(px, py)
                                    started = True
                                else:
                                    target.line_to(px, py)
                    target.set_source_rgba(*rgb01(CYAN), 0.95)
                    target.set_line_width(lw)
                    target.stroke()

            if mode == "ecc_tangent":
                # P = (-0.7, sqrt((-0.7)^3 - 2(-0.7) + 2)) = (-0.7, 1.7484)
                x1 = -0.7
                y1 = math.sqrt(x1 ** 3 - 2 * x1 + 2)
                lam = (3 * x1 * x1 - 2) / (2 * y1)
                x3 = lam * lam - 2 * x1
                y3_top = lam * (x3 - x1) + y1
                y3 = -y3_top

                p1s = to_scr(x1, y1)
                rs = to_scr(x3, y3_top)
                p2s = to_scr(x3, y3)

                # Animate tangent line -> intersection -> reflection
                line_t = ease_in_out(clamp(beat_p * 1.8))
                ex = p1s[0] + (rs[0] - p1s[0]) * line_t
                ey = p1s[1] + (rs[1] - p1s[1]) * line_t
                for target, lw in ((ctx, 2.8), (glow_ctx, 5.0)):
                    target.move_to(p1s[0] - 80, p1s[1] - 80 * ((rs[1] - p1s[1]) / (rs[0] - p1s[0])))
                    target.line_to(ex, ey)
                    target.set_source_rgba(*rgb01(GOLD), 0.95)
                    target.set_line_width(lw)
                    target.stroke()

                # Vertical reflection line
                if beat_p > 0.45:
                    ref_t = ease_in_out((beat_p - 0.45) / 0.45)
                    ry_cur = rs[1] + (p2s[1] - rs[1]) * ref_t
                    ctx.save()
                    ctx.set_dash([8, 6])
                    ctx.move_to(rs[0], rs[1])
                    ctx.line_to(rs[0], ry_cur)
                    ctx.set_source_rgba(*rgb01(MINT), 0.95)
                    ctx.set_line_width(2.5)
                    ctx.stroke()
                    ctx.set_dash([])
                    ctx.restore()

                for pt_s, col, lbl in [(p1s, BRIGHT, "P"), (rs, GOLD, "-2P"), (p2s, MINT, "2P")]:
                    if lbl == "2P" and beat_p < 0.72:
                        continue
                    for target, rad in ((ctx, 8.0), (glow_ctx, 13.0)):
                        target.arc(pt_s[0], pt_s[1], rad, 0, math.tau)
                        target.set_source_rgba(*rgb01(col), 0.95)
                        target.fill()
                    draw_txt.text((pt_s[0] + 18, pt_s[1] - 14), lbl, font=fonts["flynn_sm"], fill=col, anchor="lm")

            elif mode == "ecc_chord":
                x1 = -1.35
                y1 = math.sqrt(x1 ** 3 - 2 * x1 + 2)
                x2 = 0.25
                y2 = math.sqrt(x2 ** 3 - 2 * x2 + 2)
                lam = (y2 - y1) / (x2 - x1)
                x3 = lam * lam - x1 - x2
                y3_top = lam * (x3 - x1) + y1
                y3 = -y3_top

                p1s, p2s, rs, p3s = to_scr(x1, y1), to_scr(x2, y2), to_scr(x3, y3_top), to_scr(x3, y3)
                line_t = ease_in_out(clamp(beat_p * 1.8))
                ex = p1s[0] + (rs[0] - p1s[0]) * line_t
                ey = p1s[1] + (rs[1] - p1s[1]) * line_t
                for target, lw in ((ctx, 2.8), (glow_ctx, 5.0)):
                    target.move_to(p1s[0], p1s[1])
                    target.line_to(ex, ey)
                    target.set_source_rgba(*rgb01(GOLD), 0.95)
                    target.set_line_width(lw)
                    target.stroke()

                if beat_p > 0.45:
                    ref_t = ease_in_out((beat_p - 0.45) / 0.45)
                    ry_cur = rs[1] + (p3s[1] - rs[1]) * ref_t
                    ctx.save()
                    ctx.set_dash([8, 6])
                    ctx.move_to(rs[0], rs[1])
                    ctx.line_to(rs[0], ry_cur)
                    ctx.set_source_rgba(*rgb01(MINT), 0.95)
                    ctx.set_line_width(2.5)
                    ctx.stroke()
                    ctx.set_dash([])
                    ctx.restore()

                for pt_s, col, lbl in [(p1s, BRIGHT, "P"), (p2s, CYAN, "Q"), (rs, GOLD, "-(P+Q)"), (p3s, MINT, "P + Q")]:
                    if lbl == "P + Q" and beat_p < 0.72:
                        continue
                    for target, rad in ((ctx, 8.0), (glow_ctx, 13.0)):
                        target.arc(pt_s[0], pt_s[1], rad, 0, math.tau)
                        target.set_source_rgba(*rgb01(col), 0.95)
                        target.fill()
                    draw_txt.text((pt_s[0] + 16, pt_s[1] - 14), lbl, font=fonts["flynn_sm"], fill=col, anchor="lm")

            draw_open_wire(ctx, glow_ctx, draw_txt, fonts, 1495, "E: y²=x³+ax+b", "GEOMETRIC GROUP LAW", "No prime factors", "Closed abelian group over curves", beat_p, True)
            return

        # Finite field E(F_97) constellation & ECDH hops!
        gx0, gy0, gw, gh = 78.0, 1005.0, W - 156.0, 465.0
        p_mod = float(s["p"])

        def fp_scr(pt: List[int]) -> Tuple[float, float]:
            return (gx0 + (pt[0] / p_mod) * gw, gy0 + gh - (pt[1] / p_mod) * gh)

        ctx.save()
        ctx.set_source_rgba(0.28, 0.56, 0.88, 0.25)
        ctx.rectangle(gx0, gy0, gw, gh)
        ctx.stroke()
        ctx.restore()

        # Plot all 99 finite affine points in E(F_97)
        pts = s["curvePoints"]
        n_vis = len(pts) if mode != "ecc_field" else max(4, int(len(pts) * ease_in_out(beat_p)))
        for pt in pts[:n_vis]:
            sx, sy = fp_scr(pt)
            ctx.arc(sx, sy, 3.6, 0, math.tau)
            ctx.set_source_rgba(0.45, 0.75, 1.0, 0.58)
            ctx.fill()

        def draw_hop_path(path_pts: List[List[int]], col: Tuple[int, int, int], prog: float):
            if len(path_pts) < 2:
                return
            segs = len(path_pts) - 1
            f_pos = prog * segs
            for i in range(segs):
                seg_t = clamp(f_pos - i)
                if seg_t <= 0:
                    break
                p1 = fp_scr(path_pts[i])
                p2 = fp_scr(path_pts[i + 1])
                ex = p1[0] + (p2[0] - p1[0]) * seg_t
                ey = p1[1] + (p2[1] - p1[1]) * seg_t
                for target, lw in ((ctx, 2.8), (glow_ctx, 5.2)):
                    target.move_to(p1[0], p1[1])
                    target.line_to(ex, ey)
                    target.set_source_rgba(*rgb01(col), 0.92)
                    target.set_line_width(lw)
                    target.stroke()

        G_pt = s["G"]
        A_pt = s["alicePub"]
        B_pt = s["bobPub"]
        S_pt = s["sharedSecret"]

        if mode in ("ecc_alice", "ecc_bob", "ecc_shared", "ecc_ecies", "ecc_to_lattice"):
            draw_hop_path([G_pt] + s["alicePath"], MINT, ease_in_out(beat_p) if mode == "ecc_alice" else 1.0)
        if mode in ("ecc_bob", "ecc_shared", "ecc_ecies", "ecc_to_lattice"):
            draw_hop_path([G_pt] + s["bobPath"], CYAN, ease_in_out(beat_p) if mode == "ecc_bob" else 1.0)
        if mode in ("ecc_shared", "ecc_ecies", "ecc_to_lattice"):
            # Converging beams from A and B to S
            prog_s = ease_in_out(beat_p) if mode == "ecc_shared" else 1.0
            for start_pt, col in [(A_pt, MINT), (B_pt, CYAN)]:
                p1, p2 = fp_scr(start_pt), fp_scr(S_pt)
                ex = p1[0] + (p2[0] - p1[0]) * prog_s
                ey = p1[1] + (p2[1] - p1[1]) * prog_s
                for target, lw in ((ctx, 3.0), (glow_ctx, 6.0)):
                    target.move_to(p1[0], p1[1])
                    target.line_to(ex, ey)
                    target.set_source_rgba(*rgb01(GOLD), 0.95)
                    target.set_line_width(lw)
                    target.stroke()

        # Key point badges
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
                target.arc(sx, sy, rad, 0, math.tau)
                target.set_source_rgba(*rgb01(col), 0.96)
                target.fill()
            anc = "rm" if sx > W * 0.68 else "lm"
            dx = -16 if anc == "rm" else 16
            dy = -24 if lbl.startswith("B=") else -12
            draw_txt.text((sx + dx, sy + dy), lbl, font=fonts["mono_sm"], fill=col, anchor=anc)

        draw_open_wire(
            ctx, glow_ctx, draw_txt, fonts, 1495,
            "a=19 → A=(85,26)",
            "OPEN: A, B + c=136 (m=106)",
            "b=27 → B=(49,63)",
            "Sees G, A, B — cannot invert k·G=A",
            beat_p, True,
        )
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
        # Three crisp Tron security cards side-by-side
        cards = [
            ("RSA", "N = p × q", "3233 → 53×61", "BREAKS IF\nFACTOR ∈ P" if mode != "lat_intro" else "PRIME\nFACTORING", CORAL if mode in ("lat_compare", "lat_quantum") else CYAN),
            ("ECC", "Q = k · G", "E(F_97) S=(87,70)", "SHOR\nQUANTUM RISK" if mode == "lat_quantum" else "IMMUNE TO\nFACTORING", CORAL if mode == "lat_quantum" else MINT),
            ("LATTICE", "b = A·s + e", "det=13 LWE c=89", "POST-QUANTUM\nRESILIENT", GOLD if mode == "lat_outro" else CYAN),
        ]
        cw = 296.0
        gap = 22.0
        sx0 = (W - (3 * cw + 2 * gap)) * 0.5
        for i, (name, eq, val, status, col) in enumerate(cards):
            cx_card = sx0 + i * (cw + gap)
            cy_card = 1040.0
            ch = 395.0
            ctx.save()
            ctx.set_source_rgba(0.0, 0.08, 0.26, 0.85)
            ctx.rectangle(cx_card, cy_card, cw, ch)
            ctx.fill()
            ctx.set_source_rgba(*rgb01(col), 0.75)
            ctx.set_line_width(2.2)
            ctx.rectangle(cx_card, cy_card, cw, ch)
            ctx.stroke()
            ctx.restore()

            mid_x = cx_card + cw * 0.5
            draw_txt.text((mid_x, cy_card + 44), name, font=fonts["flynn_lg"], fill=col, anchor="mm")
            glow_txt.text((mid_x, cy_card + 44), name, font=fonts["flynn_lg"], fill=col, anchor="mm")
            draw_txt.text((mid_x, cy_card + 96), eq, font=fonts["mono"], fill=BRIGHT, anchor="mm")

            # Mini emblem inside each card
            ey = cy_card + 205.0
            if i == 0:
                ctx.arc(mid_x, ey, 54, 0, math.tau)
                ctx.set_source_rgba(*rgb01(col), 0.85)
                ctx.set_line_width(2.5)
                ctx.stroke()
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
                    ctx.set_source_rgba(*rgb01(col), 0.9)
                    ctx.set_line_width(2.4)
                    ctx.stroke()
            else:
                for gx in range(-2, 3):
                    for gy in range(-2, 3):
                        ctx.arc(mid_x + gx * 22 + gy * 6, ey + gy * 20 - gx * 4, 3.2, 0, math.tau)
                        ctx.set_source_rgba(*rgb01(col), 0.85)
                        ctx.fill()

            draw_txt.text((mid_x, cy_card + 292), val, font=fonts["mono_sm"], fill=ICE, anchor="mm")
            draw_txt.multiline_text((mid_x, cy_card + 344), status, font=fonts["mono_sm"], fill=col, anchor="mm", align="center")

        # Quantum sine wave sweeping across RSA & ECC on lat_quantum
        if mode == "lat_quantum":
            for target, lw in ((ctx, 2.8), (glow_ctx, 5.5)):
                for k in range(180):
                    wx = 70 + (k / 179.0) * 630
                    wy = 1245 + math.sin(k * 0.22 - t_sec * 6.0) * 34 * math.sin(k * 0.04)
                    if k == 0:
                        target.move_to(wx, wy)
                    else:
                        target.line_to(wx, wy)
                target.set_source_rgba(*rgb01(CORAL), 0.9)
                target.set_line_width(lw)
                target.stroke()

        draw_open_wire(
            ctx, glow_ctx, draw_txt, fonts, 1495,
            "RSA | ECC | LWE",
            "OPEN CHANNEL CRYPTOGRAPHY",
            "Verified in F#",
            "Lattices resist both factoring & quantum",
            beat_p, True,
        )
        return

    # 2D Vector Lattice canvas (lat_grid, lat_bases, lat_gauss, lat_highdim, lat_lwe)
    ox, oy = W * 0.34, 1368.0
    unit = 12.2
    r1, r2 = s["reducedBasis"]
    b1, b2 = s["initialBasis"]

    # Draw integer lattice points
    for i in range(-11, 12):
        for j in range(-11, 12):
            lx = i * r1[0] + j * r2[0]
            ly = i * r1[1] + j * r2[1]
            sx, sy = ox + lx * unit, oy - ly * unit
            if 64 <= sx <= W - 64 and 1005 <= sy <= 1470:
                ctx.arc(sx, sy, 3.4, 0, math.tau)
                ctx.set_source_rgba(0.45, 0.78, 1.0, 0.52)
                ctx.fill()

    def draw_vec(vx: float, vy: float, col: Tuple[int, int, int], lbl: str, dashed: bool = False):
        ex, ey = ox + vx * unit, oy - vy * unit
        for target, lw in ((ctx, 3.2), (glow_ctx, 5.8)):
            target.save()
            if dashed:
                target.set_dash([9, 6])
            target.move_to(ox, oy)
            target.line_to(ex, ey)
            target.set_source_rgba(*rgb01(col), 0.95)
            target.set_line_width(lw)
            target.stroke()
            target.set_dash([])
            target.arc(ex, ey, 6.0, 0, math.tau)
            target.fill()
            target.restore()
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
        u0, v0 = hist[idx0]
        u1, v1 = hist[idx1]
        ux = u0[0] + (u1[0] - u0[0]) * frac
        uy = u0[1] + (u1[1] - u0[1]) * frac
        vx = v0[0] + (v1[0] - v0[0]) * frac
        vy = v0[1] + (v1[1] - v0[1]) * frac
        draw_vec(b1[0], b1[1], (150, 90, 120), "start b1", dashed=True)
        draw_vec(ux, uy, MINT, f"u=({ux:.1f},{uy:.1f})")
        draw_vec(vx, vy, CYAN, f"v=({vx:.1f},{vy:.1f})")
        draw_txt.text((W - 84, 1030), f"det(B) = {s['det']} (INVARIANT)", font=fonts["mono"], fill=GOLD, anchor="rm")
    elif mode in ("lat_highdim", "lat_lwe"):
        draw_vec(r1[0], r1[1], MINT, f"r1=({r1[0]},{r1[1]})")
        draw_vec(r2[0], r2[1], CYAN, f"r2=({r2[0]},{r2[1]})")
        # Nearest lattice point + noisy LWE target
        lat_pt = (r1[0] * 3 + r2[0] * 2, r1[1] * 3 + r2[1] * 2)
        noise = (1.6, -1.3)
        lsx, lsy = ox + lat_pt[0] * unit, oy - lat_pt[1] * unit
        nsx, nsy = ox + (lat_pt[0] + noise[0]) * unit, oy - (lat_pt[1] + noise[1]) * unit

        # Glowing noise radius ring
        ctx.save()
        ctx.arc(lsx, lsy, 42.0, 0, math.tau)
        ctx.set_source_rgba(*rgb01(GOLD), 0.55)
        ctx.set_line_width(2.0)
        ctx.stroke()
        ctx.restore()

        # Snap vector from noisy ciphertext back to true lattice point
        snap_t = ease_in_out(clamp((beat_p - 0.35) / 0.55)) if mode == "lat_lwe" else 0.0
        cur_x = nsx + (lsx - nsx) * snap_t
        cur_y = nsy + (lsy - nsy) * snap_t
        for target, lw in ((ctx, 2.5), (glow_ctx, 4.5)):
            target.move_to(nsx, nsy)
            target.line_to(cur_x, cur_y)
            target.set_source_rgba(*rgb01(GOLD), 0.95)
            target.set_line_width(lw)
            target.stroke()
            target.arc(cur_x, cur_y, 8.5, 0, math.tau)
            target.set_source_rgba(*rgb01(BRIGHT), 0.98)
            target.fill()
        draw_txt.text((nsx + 18, nsy - 14), "LWE: c = <a,s> + e + m·q/2 = 89", font=fonts["mono_sm"], fill=GOLD, anchor="lm")
        if mode == "lat_lwe" and snap_t > 0.7:
            draw_txt.text((lsx + 18, lsy + 18), "SNAPPED → DECODED BIT = 1", font=fonts["mono"], fill=MINT, anchor="lm")

    draw_open_wire(
        ctx, glow_ctx, draw_txt, fonts, 1495,
        "bit=1 + noise e=3",
        f"OPEN WIRE: LWE cipher = {s['lweCipher']} (mod 97)",
        f"Secret s → decoded {s['lweDecodedBit']}",
        "Noisy vector decoding is quantum-hard",
        beat_p, True,
    )


# Global worker state initialized once per process
_G_BG = None
_G_FONTS = None
_G_SCENES = None


def init_worker():
    global _G_BG, _G_FONTS, _G_SCENES
    _G_BG = build_background()
    _G_FONTS = load_fonts()
    _G_SCENES = {
        k: json.loads((TRACES_DIR / f"trace_{k}.json").read_text(encoding="utf-8"))
        for k in ("rsa", "ecc", "lattice")
    }


def render_single_frame(args: Tuple[Dict[str, Any], int, int]) -> bytes:
    ep, frame_idx, total_frames = args
    t_sec = frame_idx / float(FPS)
    scene = _G_SCENES[ep["scene"]]
    layout = compute_radial_layout(scene)
    fonts = _G_FONTS

    # Identify active beat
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

    # Map timeline smoothly across real F# trace events
    n_events = len(scene["events"])
    trace_pos = (frame_idx / max(1.0, total_frames - 1)) * (n_events - 1)
    ev_idx = int(trace_pos)
    sub_p = trace_pos - ev_idx

    # Cairo RGBA surfaces for crisp geometry + separate glow layer
    main_surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H)
    glow_surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H)
    ctx = cairo.Context(main_surf)
    glow_ctx = cairo.Context(glow_surf)

    txt_img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    glow_txt_img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    draw_txt = ImageDraw.Draw(txt_img)
    glow_txt = ImageDraw.Draw(glow_txt_img)

    alert = active_beat["mode"] in ("factor_attack", "lat_quantum")

    # ---- Top Tron Header HUD (y = 0..158) ----
    draw_txt.text((44, 52), "PRIME", font=fonts["flynn_xl"], fill=CYAN, anchor="lm")
    glow_txt.text((44, 52), "PRIME", font=fonts["flynn_xl"], fill=CYAN, anchor="lm")
    draw_txt.text((46, 108), f"Theme: TRON  |  Lang: F#  |  Beat {beat_idx + 1}/{len(beats)}", font=fonts["label"], fill=ICE, anchor="lm")

    draw_txt.text((W - 44, 50), ep["title"], font=fonts["flynn_md"], fill=BRIGHT, anchor="rm")
    draw_txt.text((W - 44, 96), f"STEP {ev_idx + 1:03d}/{n_events:03d}  |  {t_sec:05.2f}s", font=fonts["mono_sm"], fill=CYAN, anchor="rm")

    # Glowing header divider
    for target, lw in ((ctx, 2.0), (glow_ctx, 5.0)):
        target.move_to(34, 146)
        target.line_to(W - 34, 146)
        target.set_source_rgba(*rgb01(CORAL if alert else CYAN), 0.85)
        target.set_line_width(lw)
        target.stroke()

    # ---- Upper Stage: Unity Prime Radial Functional Topology ----
    draw_radial_stage(ctx, glow_ctx, draw_txt, glow_txt, fonts, scene, layout, ev_idx, sub_p, t_sec, alert_mode=alert)

    # ---- Lower Stage: Synchronized Cryptographic Geometry ----
    draw_math_stage(ctx, glow_ctx, draw_txt, glow_txt, fonts, scene, active_beat["mode"], beat_p, t_sec)

    # ---- Bottom Social Captions (y = 1670..1870) ----
    cap_lines = textwrap.wrap(active_beat["caption"], width=36)[:3]
    ctx.save()
    ctx.set_source_rgba(0.0, 0.05, 0.18, 0.84)
    ctx.rectangle(44, 1676, W - 88, 174)
    ctx.fill()
    ctx.set_source_rgba(*rgb01(CORAL if alert else CYAN), 0.55)
    ctx.set_line_width(1.6)
    ctx.rectangle(44, 1676, W - 88, 174)
    ctx.stroke()
    ctx.restore()

    draw_txt.multiline_text((W * 0.5, 1763), "\n".join(cap_lines), font=fonts["caption"], fill=BRIGHT, anchor="mm", align="center", spacing=10)

    # Timeline progress bar at very bottom
    bar_w = (W - 88) * (frame_idx / max(1.0, total_frames - 1))
    for target, h_bar in ((ctx, 5.0), (glow_ctx, 8.0)):
        target.rectangle(44, 1872, bar_w, h_bar)
        target.set_source_rgba(*rgb01(CORAL if alert else CYAN), 0.95)
        target.fill()

    # ---- Composite BG + Main Cairo + Text + HDR Multi-Pass Gaussian Bloom ----
    def cairo_to_rgba(surf: cairo.ImageSurface) -> np.ndarray:
        buf = np.frombuffer(surf.get_data(), dtype=np.uint8).reshape((H, W, 4))
        # Cairo ARGB32 on little-endian is BGRA premultiplied
        rgba = np.empty_like(buf)
        rgba[:, :, 0] = buf[:, :, 2]
        rgba[:, :, 1] = buf[:, :, 1]
        rgba[:, :, 2] = buf[:, :, 0]
        rgba[:, :, 3] = buf[:, :, 3]
        return rgba

    main_rgba = cairo_to_rgba(main_surf)
    glow_rgba = cairo_to_rgba(glow_surf)
    txt_rgba = np.array(txt_img, dtype=np.uint8)
    gtxt_rgba = np.array(glow_txt_img, dtype=np.uint8)

    # Combine glow sources & blur on 1/4 resolution for fast authentic HDR bloom
    glow_rgb = np.clip(glow_rgba[:, :, :3].astype(np.uint16) + gtxt_rgba[:, :, :3].astype(np.uint16), 0, 255).astype(np.uint8)
    small = Image.fromarray(glow_rgb, mode="RGB").resize((W // 4, H // 4), Image.BILINEAR)
    bloom_tight = small.filter(ImageFilter.GaussianBlur(radius=3.5)).resize((W, H), Image.BILINEAR)
    bloom_wide = small.filter(ImageFilter.GaussianBlur(radius=9.5)).resize((W, H), Image.BILINEAR)

    comp = _G_BG.astype(np.float32)

    # Alpha composite Cairo main layer (premultiplied)
    a_m = main_rgba[:, :, 3:4].astype(np.float32) / 255.0
    comp = comp * (1.0 - a_m) + main_rgba[:, :, :3].astype(np.float32)

    # Additive HDR bloom
    comp += np.array(bloom_tight, dtype=np.float32) * 0.62 + np.array(bloom_wide, dtype=np.float32) * 0.55

    # Alpha composite crisp Pillow text (straight alpha)
    a_t = txt_rgba[:, :, 3:4].astype(np.float32) / 255.0
    comp = comp * (1.0 - a_t) + txt_rgba[:, :, :3].astype(np.float32) * a_t

    return np.clip(comp, 0, 255).astype(np.uint8).tobytes()


def write_srt(ep: Dict[str, Any], srt_path: pathlib.Path) -> None:
    def fmt_ts(sec: float) -> str:
        ms = int(round(sec * 1000))
        hh = ms // 3600000
        mm = (ms % 3600000) // 60000
        ss = (ms % 60000) // 1000
        rem = ms % 1000
        return f"{hh:02d}:{mm:02d}:{ss:02d},{rem:03d}"

    blocks = []
    for i, b in enumerate(ep["beats"], 1):
        blocks.append(f"{i}\n{fmt_ts(b['start_s'])} --> {fmt_ts(b['end_s'])}\n{b['narration']}\n")
    srt_path.write_text("\n".join(blocks), encoding="utf-8")


def build_audio_track(ep: Dict[str, Any], out_wav: pathlib.Path) -> None:
    """Assemble per-beat ElevenLabs MP3 clips at exact start_s offsets & loudnorm to -16 LUFS."""
    cmd = ["ffmpeg", "-hide_banner", "-loglevel", "error", "-y"]
    filter_parts = []
    mix_inputs = []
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
    print(f"Starting Prime 2.0 Vertical Renderer with {workers} workers...")
    with mp.Pool(processes=workers, initializer=init_worker) as pool:
        for ep in timelines["episodes"]:
            if only and ep["id"] not in only:
                continue
            render_episode(ep, pool)


if __name__ == "__main__":
    main()
