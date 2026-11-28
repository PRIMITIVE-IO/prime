# PRIME 2.0 — Functional Cryptography Visualizer (F# + Tron Radial Architecture)

Modernization of the **Prime** functional code visualization project: auditing the original Primestar RSA demo (`Program_RSA.txt`), rewriting the full cryptographic stack in pure **F#**, extending it from **Miller-Rabin & RSA** to **Elliptic Curve Cryptography (ECC/ECDH)** and **Vector Lattices (Gauss Reduction & LWE)**, and visualizing both the radial functional code topology and the underlying mathematical geometry side by side in the signature Unity Prime **TRON** aesthetic.

---

## Repository Structure

| Path | Description |
| --- | --- |
| [`docs/PRIMESTAR_REVIEW.md`](docs/PRIMESTAR_REVIEW.md) | Line-by-line audit of `Program_RSA.txt` (7 mathematical/runtime defects identified) and rationale for migrating from Primestar to F#. |
| [`Program_RSA_Fixed.txt`](Program_RSA_Fixed.txt) | Corrected Primestar reference implementation preserving compatibility with `PrimeStar.g4`. |
| [`PrimeCrypto/`](PrimeCrypto/) | Pure functional **F#** (.NET 8) implementation of Miller-Rabin primality, Pollard's Rho factoring, RSA, finite-field Elliptic Curve arithmetic + ECDH/ECIES, 2D Gauss lattice basis reduction, and LWE, with structured JSON trace emission and self-verifying assertions. |
| [`visualizer/`](visualizer/) | Interactive zero-dependency HTML5 Canvas **TRON** visualizer reproducing Prime's Eukaryotic radial membranes, 3-blade IOGC rotors, `FLYNN.OTF` / `FRAMD.TTF` typography, central execution clock ring, and glowing `DataVec` bit packets synchronized with live cryptographic geometry. |
| [`videos/scripts/`](videos/scripts/) | Narrative scripts (`NARRATIVE_SCRIPTS.md`, `scripts.json`) and measured ElevenLabs `JohnV4` beat timelines (`timelines.json`). |
| [`videos/synthesize_voice.py`](videos/synthesize_voice.py) | ElevenLabs TTS pipeline using `JohnV4` (`7NoxJCAEPTXbnfIvyaF6`) and `/home/john/.secrets/api-keys/eleven-key.txt`. |
| [`videos/render_videos.py`](videos/render_videos.py) | Multi-core PyCairo + NumPy HDR Bloom + FFmpeg renderer producing 1080×1920 vertical (9:16), 30fps, H.264/AAC (-16 LUFS loudnorm) explainer videos and `.srt` captions. |
| [`videos/renders/`](videos/renders/) | Final rendered 1080×1920 vertical explainer `.mp4` videos and `.srt` subtitle files. |

---

## Quick Start

### 1. Run & Verify the F# Cryptography Engine
```bash
cd PrimeCrypto
dotnet run -- ../visualizer/traces
```

### 2. Launch the Interactive Tron Visualizer
Open `visualizer/index.html` directly in a browser (supports `?scene=rsa`, `?scene=ecc`, `?scene=lattice` or switching via the top tabs).

### 3. Regenerate Voiceover & Vertical Explainer Videos
```bash
python3 videos/synthesize_voice.py
python3 videos/render_videos.py
```
