"""Import the audio from each beatmap's highlight onward and its original background."""
import argparse
import csv
from pathlib import Path
from tempfile import NamedTemporaryFile

import numpy as np
import soundfile as sf
from PIL import Image, ImageOps


MAPS = {
    "the_big_black": (41823, "WHO'S AFRAID OF THE BIG BLACK"),
    "freedom_dive": (39804, "FOUR DIMENSIONS"),
    "blue_zenith": (292301, "FOUR DIMENSIONS"),
    "harumachi_clover": (842412, "Oh no!"),
    "tsukinami": (896080, "Nostalgia"),
    "the_unforgiving": (29157, "Marathon"),
    "yomi_yori": (461744, "Kyouaku"),
    "galaxy_collapse": (396221, "Galactic"),
    "ooparts": (1312143, "Zenith"),
    "disco_prince": (1, "Normal"),
    "sidetracked_day": (838182, "Infinity Inside"),
    "my_love": (163112, "Insane"),
    "daidai_genome": (221954, "Insane"),
    "cycle_hit": (636839, "Home Run"),
    "save_me": (594170, "Tragedy"),
    "ai_no_sukima": (952409, "Radiance"),
    "furioso_melodia": (280107, "Wrath"),
}
POWERS = {"freedom_dive", "blue_zenith", "galaxy_collapse", "harumachi_clover", "ai_no_sukima"}
HIGHLIGHT_WINDOW = 6
UNFORGIVING_SECONDS = 60


def read_difficulty(path):
    groups = {}
    section = None
    for line in path.read_text(encoding="utf-8-sig", errors="replace").splitlines():
        line = line.strip()
        if line.startswith("[") and line.endswith("]"):
            section = groups.setdefault(line[1:-1], [])
        elif section is not None and line and not line.startswith("//"):
            section.append(line)
    return groups


def preview_start(groups, duration):
    general = dict(line.split(":", 1) for line in groups["General"] if ":" in line)
    at = int(general.get("PreviewTime", "-1"))
    if 0 <= at / 1000 < duration:
        return at / 1000, "PreviewTime"
    for point in csv.reader(groups.get("TimingPoints", [])):
        if len(point) >= 8 and int(point[7]) & 1 and 0 <= float(point[0]) / 1000 < duration:
            return float(point[0]) / 1000, "Kiai"
    # Old formats can have neither a preview nor Kiai. Use a full phrase in the busiest part.
    hits = [int(row[2]) / 1000 for row in csv.reader(groups["HitObjects"])]
    choices = [t for t in hits if 0 <= t <= duration - HIGHLIGHT_WINDOW]
    if not choices:
        return max(0, duration - HIGHLIGHT_WINDOW) / 2, "midpoint"
    times = np.asarray(hits)
    counts = np.searchsorted(times, np.asarray(choices) + HIGHLIGHT_WINDOW) - np.searchsorted(times, choices)
    return choices[int(np.argmax(counts))], "hit density"


def import_map(songs, resources, key, set_id, difficulty, audio_only=False):
    matches = sorted(songs.glob(f"{set_id} *"), key=lambda path: (len(path.name), path.name))
    chart = next(path for directory in matches for path in directory.glob("*.osu")
                 if path.stem.endswith(f"[{difficulty}]"))
    groups = read_difficulty(chart)
    general = dict(line.split(":", 1) for line in groups["General"] if ":" in line)
    audio = chart.parent / general["AudioFilename"].strip()
    with sf.SoundFile(audio) as source:
        start, reason = preview_start(groups, len(source) / source.samplerate)
        rate = source.samplerate
        start_frame = min(round(start * rate), source.frames - 1)
        source.seek(start_frame)
        frames = source.frames - start_frame
        if key == "the_unforgiving":
            frames = min(frames, UNFORGIVING_SECONDS * rate)
        clip = source.read(frames, dtype="float32", always_2d=True)
    peak = max(abs(float(clip.min())), abs(float(clip.max())))
    if peak <= 0.001:
        raise ValueError(f"Silent audio: {chart}")
    clip *= min(1, 0.92 / peak)
    for seconds, fade_in in [(0.06, True), (0.35, False)]:
        n = min(round(seconds * rate), len(clip))
        ramp = np.linspace(0, 1, n, dtype="float32")[:, None]
        if fade_in:
            clip[:n] *= ramp
        else:
            clip[-n:] *= ramp[::-1]
    dest = resources / "audio/beatmaps"
    dest.mkdir(parents=True, exist_ok=True)
    with NamedTemporaryFile(dir=dest, prefix=f".{key}-", suffix=".tmp", delete=False) as temp:
        pending = Path(temp.name)
    try:
        with sf.SoundFile(pending, mode="w", samplerate=rate, channels=clip.shape[1],
                          format="OGG", subtype="VORBIS") as output:
            for offset in range(0, len(clip), 65536):
                output.write(clip[offset:offset + 65536])
        pending.replace(dest / f"{key}.ogg")
    finally:
        pending.unlink(missing_ok=True)
    print(f"{key:20} start {start_frame / rate:9.3f}s  length {len(clip) / rate:8.3f}s  {reason:12}  {set_id} [{difficulty}]", flush=True)
    if audio_only:
        return

    background = next(row[2] for row in csv.reader(groups["Events"]) if len(row) >= 3 and row[0] in ("0", "Background"))
    with Image.open(chart.parent / background) as image:
        image = image.convert("RGB")
        portraits = resources / "images/card_portraits"
        large = ImageOps.fit(image, (1000, 760), method=Image.Resampling.LANCZOS)
        large.save(portraits / "big" / f"{key}.png")
        large.resize((250, 190), Image.Resampling.LANCZOS).save(portraits / f"{key}.png")
        if key in POWERS:
            powers = resources / "images/powers"
            icon = ImageOps.fit(image, (256, 256), method=Image.Resampling.LANCZOS)
            icon.save(powers / "big" / f"{key}_power.png")
            icon.resize((64, 64), Image.Resampling.LANCZOS).save(powers / f"{key}_power.png")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("songs", type=Path)
    parser.add_argument("--audio-only", action="store_true", help="Update only the beatmap audio files")
    args = parser.parse_args()
    resources = Path(__file__).resolve().parents[2] / "Pippi"
    for key, (set_id, difficulty) in MAPS.items():
        import_map(args.songs, resources, key, set_id, difficulty, args.audio_only)
