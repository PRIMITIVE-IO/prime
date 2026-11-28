#!/usr/bin/env python3
"""Synthesize JohnV4 ElevenLabs voiceover beats and measure exact durations."""

import hashlib
import json
import os
import pathlib
import subprocess
import urllib.request

VOICE_ID = "7NoxJCAEPTXbnfIvyaF6"  # JohnV4 (cloned)
MODEL_ID = "eleven_multilingual_v2"
SECRET_PATH = pathlib.Path("/home/john/.secrets/api-keys/eleven-key.txt")

ROOT = pathlib.Path(__file__).resolve().parent
SCRIPTS_PATH = ROOT / "scripts" / "scripts.json"
AUDIO_DIR = ROOT / "audio"
TIMELINE_PATH = ROOT / "scripts" / "timelines.json"


def get_api_key() -> str:
    key = SECRET_PATH.read_text(encoding="utf-8").strip()
    if not key:
        raise RuntimeError(f"Empty ElevenLabs key at {SECRET_PATH}")
    return key


def probe_duration(mp3_path: pathlib.Path) -> float:
    out = subprocess.check_output(
        [
            "ffprobe",
            "-v",
            "error",
            "-show_entries",
            "format=duration",
            "-of",
            "default=noprint_wrappers=1:nokey=1",
            str(mp3_path),
        ],
        text=True,
    ).strip()
    return float(out)


def synth_beat(api_key: str, text: str, out_path: pathlib.Path) -> None:
    url = f"https://api.elevenlabs.io/v1/text-to-speech/{VOICE_ID}"
    payload = json.dumps(
        {
            "text": text,
            "model_id": MODEL_ID,
            "voice_settings": {
                "stability": 0.52,
                "similarity_boost": 0.80,
                "style": 0.12,
                "use_speaker_boost": True,
            },
        }
    ).encode("utf-8")
    req = urllib.request.Request(
        url,
        data=payload,
        headers={
            "xi-api-key": api_key,
            "Content-Type": "application/json",
            "Accept": "audio/mpeg",
        },
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=60) as resp:
        data = resp.read()
    out_path.write_bytes(data)


def main() -> None:
    api_key = get_api_key()
    scripts = json.loads(SCRIPTS_PATH.read_text(encoding="utf-8"))
    AUDIO_DIR.mkdir(parents=True, exist_ok=True)

    timelines = {"voice": "JohnV4", "voice_id": VOICE_ID, "model": MODEL_ID, "episodes": []}

    for ep in scripts["episodes"]:
        ep_id = ep["id"]
        ep_audio_dir = AUDIO_DIR / ep_id
        ep_audio_dir.mkdir(parents=True, exist_ok=True)
        print(f"=== Synthesizing {ep_id} ===")

        cursor = 0.35  # brief opening breath
        ep_beats = []
        for idx, beat in enumerate(ep["beats"]):
            h = hashlib.sha256(f"{VOICE_ID}:{MODEL_ID}:{beat['narration']}".encode()).hexdigest()[:12]
            mp3_path = ep_audio_dir / f"{idx:02d}_{beat['id']}_{h}.mp3"
            if not mp3_path.exists() or mp3_path.stat().st_size < 1000:
                synth_beat(api_key, beat["narration"], mp3_path)
                print(f"  [GEN] {mp3_path.name}")
            else:
                print(f"  [HIT] {mp3_path.name}")

            dur = probe_duration(mp3_path)
            pause = 0.45 if idx < len(ep["beats"]) - 1 else 0.90
            start_s = round(cursor, 3)
            end_s = round(cursor + dur, 3)
            slot_end_s = round(cursor + dur + pause, 3)

            ep_beats.append(
                {
                    **beat,
                    "audio_file": str(mp3_path.relative_to(ROOT)),
                    "start_s": start_s,
                    "end_s": end_s,
                    "slot_end_s": slot_end_s,
                    "duration_s": round(dur, 3),
                }
            )
            cursor = slot_end_s

        total_dur = round(cursor + 0.4, 3)
        print(f"  -> Total duration: {total_dur:.2f}s ({len(ep_beats)} beats)")
        timelines["episodes"].append(
            {
                "id": ep_id,
                "scene": ep["scene"],
                "title": ep["title"],
                "subtitle": ep["subtitle"],
                "duration_s": total_dur,
                "beats": ep_beats,
            }
        )

    TIMELINE_PATH.write_text(json.dumps(timelines, indent=2) + "\n", encoding="utf-8")
    print(f"Saved timelines to {TIMELINE_PATH}")


if __name__ == "__main__":
    main()
