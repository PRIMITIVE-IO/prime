# PRIME 2.0 — Functional Cryptography Visualizer (F# + TRON Radial Architecture)

[![Language: F#](https://img.shields.io/badge/Language-F%23%20(.NET%208)-378BBA?style=flat-square)](PrimeCrypto/)
[![Engine: Unity + HTML5 Canvas](https://img.shields.io/badge/Style-Unity%20Prime%20TRON-00C8FF?style=flat-square)](visualizer/)
[![Topics: RSA | ECC | Lattices](https://img.shields.io/badge/Crypto-Miller--Rabin%20%7C%20RSA%20%7C%20ECC%20%7C%20LWE-6BFFC7?style=flat-square)](PrimeCrypto/)
[![Companion Grammar](https://img.shields.io/badge/Grammar-PRIMITIVE--IO%2Fprimestar-7A9CFF?style=flat-square)](https://github.com/PRIMITIVE-IO/primestar)

**Prime** visualizes functional programs in a **TRON**-inspired radial geometry—modeling modules as **Eukaryotic cells** (central nucleus constants, inner private membrane, outer public membrane) with **3-blade `IOGC` function rotors**, **padded direct center-to-center radial wiring**, **3D coin-like invocation stacks**, and **explodable AST bit-math machinery**.

Originally built in Unity around a custom S-expression language ([`primestar`](https://github.com/PRIMITIVE-IO/primestar)), **Prime 2.0** audits the original RSA demo, rewrites the entire cryptographic stack in pure **F#**, and extends the visualization from **Miller-Rabin & RSA** to **Elliptic Curve Cryptography (ECC/ECDH)** and **Vector Lattices (Gauss Reduction & Learning With Errors)**—showing functional execution and mathematical geometry moving together as secrets cross an open channel.

---

## Live Animated Showcase

<table>
  <tr>
    <td align="center" width="33%">
      <strong>01 // Miller-Rabin, RSA &amp; Factoring</strong><br/>
      <img src="docs/media/prime_rsa_demo.gif" alt="Prime RSA & ModPow Coin Stack + Exploded AST" width="290"/><br/>
      <sub>Padded radial wires, <code>x4</code> coin stack on <code>UTILITY.modPow</code>, zoomed AST &amp; binary bit-math, and RSA modular ring.</sub>
    </td>
    <td align="center" width="33%">
      <strong>02 // Elliptic Curve Point Doubling</strong><br/>
      <img src="docs/media/prime_ecc_tangent.gif" alt="Elliptic Curve Tangent Doubling + Open AST" width="290"/><br/>
      <sub>Zooming into <code>CURVE.pointDouble</code>: <code>λ</code> slope-reflector AST paired with live tangent &amp; reflection geometry.</sub>
    </td>
    <td align="center" width="33%">
      <strong>03 // Vector Lattices &amp; Gauss Reduction</strong><br/>
      <img src="docs/media/prime_lattice_demo.gif" alt="Lattice Gauss Reduction + VecDot AST" width="290"/><br/>
      <sub>Zooming into <code>LATTICE.gaussReduce</code>: <code>VecDot &lt;u,v&gt;</code> bit math shrinking skewed basis vectors while preserving <code>det = 13</code>.</sub>
    </td>
  </tr>
</table>

<p align="center">
  <img src="docs/media/prime_ecc_ecdh.gif" alt="Elliptic Curve Double-and-Add ECDH over F_97" width="310"/>
  <br/>
  <sub><strong>Finite-Field ECDH (<code>E(F_97)</code>):</strong> Recursive <code>CURVE.scalarMul</code> peeling binary bits <code>0b10011</code> (<code>k=19</code>) across 100 discrete curve points to converge on shared secret <code>S = (87, 70)</code> in the open.</sub>
</p>

---

## Interactive Browser Visualizer

Open [`visualizer/index.html`](visualizer/index.html) directly in any browser (zero build step) to scrub execution traces, inspect live `DataVec` bit packets, and **click any function rotor** (or **Zoom & Open Fn**) to open its internal AST and binary trit towers:

<table>
  <tr>
    <td align="center" width="50%">
      <img src="docs/media/visualizer_wide.png" alt="Interactive Wide Radial View with Coin Stacks"/><br/>
      <sub><strong>Wide Radial Topology:</strong> Center-to-center padded wires, concentric membrane conduits, and 3D coin invocation stacks.</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/media/visualizer_open_ast.png" alt="Interactive Zoomed Exploded AST View"/><br/>
      <sub><strong>Zoomed Open Function AST:</strong> <code>CompGC</code> diamond with tilting <code>=</code> comparer, <code>BitShift &gt;&gt;</code>, and <code>ModGC</code> capsules.</sub>
    </td>
  </tr>
</table>

---

## Visual Architecture & Functional Bit-Math Machines

Every F# construct maps 1-to-1 onto Unity Prime's original graphical grammar (`ObjectGC`, `Membrane`, `IOGC`, `LinkGroup`, `Back`, `Comparer`, `Set`, `Carry`):

| Visual Element | Functional & Cryptographic Meaning |
| --- | --- |
| **Eukaryotic Cell `((o))`** | F# module (`CALLOBJ`, `RSA`, `UTILITY`, `FIELD`, `CURVE`, `ECDH`, `FACTOR`, `ECDLP`, `LATTICE`) with nucleus constants, inner private membrane, and outer public membrane |
| **Padded Radial Direct Wires** | Straight cell-center-to-cell-center bridges with perpendicular padded parallel lanes, 90° radial turns, concentric membrane arcs, private-to-public edge conduits, and recursive feedback loops |
| **3D Coin Invocation Stacks** | Stacked cylindrical discs (`SmartClone`) rising above each rotor proportional to live recursion/call-stack depth (up to `×6` coins on `UTILITY.modPow` & `CURVE.scalarMul`, `×4` on `LATTICE.gaussReduce`) |
| **`CompGC` Diamond `<>` + `=`** | Three-way comparison machine with twin bit-sockets `() ()`, curved wing pods, and tilting `=` bars |
| **`Add` / `Sub` / `Mult` / `Mod` Capsules** | Pointed-top / rounded-bottom `BackTwo` machines with `+` carry rings, `−` borrow bars, `•` shift-and-add sockets, and `%` modular folding rings |
| **`CallGC` Triangle `△`** | Function invocation gate with directional chevron switch routing arguments out to escape conduits |
| **Cryptographic Machines** | Prime-grammar extensions: `BitShift >>` (LSB bit-peeler), `ModInv a⁻¹` (Extended Euclid Bezout reducer), `PointDouble/Add λ` (slope diamond + mirror bar), `VecDot <u,v>` (lattice projector), `Xor ⊕` (bit-mask / LWE noise gate) |
| **Exploded `DataVec` Trit Towers** | Vertical 8-bit cylinder stacks (`1` glowing / `0` dim, LSB → MSB) scanned bit-by-bit as real F# operations execute |

---

## Verified F# Engine (`PrimeCrypto`)

All visual traces and animations are driven by real, self-verifying F# executions (`.NET 8`, arbitrary-precision `bigint`, zero external dependencies):

| Scene | F# Module | Verified Output | Trace Size |
| --- | --- | --- | --- |
| **Miller-Rabin, RSA & Factoring** | [`PrimeRsa.fs`](PrimeCrypto/PrimeRsa.fs) | `p = 61`, `q = 53`, `N = 3233`, `φ(N) = 3120`, `e = 17`, `d = 2753`; `msg = 106 → c = 1696 → 106`; Pollard's Rho splits `3233 = 53 × 61` in 7 steps | 70 events, max `×6` coins |
| **Elliptic Curves & ECDH** | [`EllipticCurve.fs`](PrimeCrypto/EllipticCurve.fs) | `y² ≡ x³ + 2x + 3 (mod 97)`, `#E = 100`, `G = (0, 10)`, `A = 19·G = (85, 26)`, `B = 27·G = (49, 63)`, shared `S = 19·B = 27·A = (87, 70)`, `msg = 106 → c = 136 → 106` | 170 events, max `×6` coins |
| **Factoring vs. Curves vs. Lattices** | [`LatticeCrypto.fs`](PrimeCrypto/LatticeCrypto.fs) | RSA factor collapse vs. ECC barrier; 2D Gauss reduction `(23,25),(18,19) → (3,1),(-1,4)` preserving `det = 13`; LWE noisy bit `1 → c = 89 → 1` | 22 events, max `×4` coins |

---

## Repository Layout

- [`docs/PRIMESTAR_REVIEW.md`](docs/PRIMESTAR_REVIEW.md) — Line-by-line mathematical audit of Liam Fox's original [`Program_RSA.txt`](Program_RSA.txt) (7 bugs documented) and corrected [`Program_RSA_Fixed.txt`](Program_RSA_Fixed.txt)
- [`PrimeCrypto/`](PrimeCrypto/) — Pure F# cryptographic implementation & JSON trace emitter
- [`visualizer/`](visualizer/) — Zero-dependency interactive HTML5 Canvas TRON visualizer + Unity Prime fonts (`FLYNN.OTF`, `FRAMD.TTF`)
- [`videos/`](videos/) — Narrative scripts ([`NARRATIVE_SCRIPTS.md`](videos/scripts/NARRATIVE_SCRIPTS.md)), ElevenLabs narration pipeline (`synthesize_voice.py`), multi-core PyCairo + NumPy HDR Bloom vertical 1080×1920 renderer (`render_videos.py`), and `.srt` subtitles
- [`Assets/`](Assets/) — Original Unity Prime C# project (`ObjectGC`, `Membrane`, `IOGC`, `LinkGroup`, `Back`, `AddGC`, `CompGC`, `MultGC`, `ModGC`, etc.)

---

## Quick Start

### 1. Run & Verify the F# Engine
```bash
cd PrimeCrypto
dotnet run -- ../visualizer/traces
```

### 2. Open the Interactive TRON Visualizer
Open [`visualizer/index.html`](visualizer/index.html) in any modern browser. Use the scene tabs or URL params (`?scene=rsa`, `?scene=ecc`, `?scene=lattice`, `?open=UTILITY.modPow`), or click any function rotor to zoom in and open its AST.

### 3. Render Vertical 1080×1920 Explainer Videos
```bash
# Requires Python 3 (pycairo, numpy, pillow), ffmpeg, and an ElevenLabs API key
python3 videos/synthesize_voice.py
python3 videos/render_videos.py
```

---

## Related Repository
- **[PRIMITIVE-IO/primestar](https://github.com/PRIMITIVE-IO/primestar)** — The original ANTLR4 grammar (`PrimeStar.g4`), C# parser library, and audited Primestar RSA reference.
