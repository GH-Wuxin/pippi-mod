"""Prepare a disposable Pippi export copy before MegaDot --import."""
import argparse
from collections import Counter
from concurrent.futures import ThreadPoolExecutor
import csv
import json
from pathlib import Path
import re
import shutil
import struct
import subprocess

import soundfile as sf

from import_light_v7 import read_audio


ROOT = Path(__file__).resolve().parents[2]
EXCERPTS = {"save_me", "the_unforgiving"}
ROOMS = {"ancients/mani_mari_room.png", "ancients/mocha_room.png", "ancients/yuzu_terrace.png"}
EFFECTS = {"act4/performance/impacts.png", "act4/performance/instruments.png"}


def image_quality(path):
    """Only the full portraits, illustrations and large arena/enemy textures."""
    if path.startswith(("card_portraits/big/", "events/")):
        return 0.96
    if path in ROOMS:
        return 0.92
    if path in EFFECTS or path.startswith("monsters/main_menu/") or not path.startswith(("monsters/", "act4/")):
        return None
    png = ROOT / "Pippi/images" / path
    with png.open("rb") as file:
        header = file.read(24)
    if header[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError(f"Not a PNG: {path}")
    width, height = struct.unpack(">II", header[16:24])
    if width * height < 512 * 512:
        return None
    # Beats and Stack use 1254px source art, but their imported icons are only 140px.
    settings = png.with_suffix(".png.import").read_text(encoding="utf-8")
    limit = re.search(r"^process/size_limit=(\d+)$", settings, re.M)
    if limit and 0 < int(limit[1]) < 512:
        return None
    return 0.92


def staged_file(stage, relative):
    original = ROOT / relative
    copy = (stage / relative).resolve(strict=True)
    if not copy.is_relative_to(stage) or original.samefile(copy):
        raise ValueError(f"Expected an independent build copy of {relative}")
    return copy


def prepare_images(stage):
    counts = Counter()
    images = ROOT / "Pippi/images"
    for png in images.rglob("*.png"):
        quality = image_quality(png.relative_to(images).as_posix())
        if not quality:
            continue
        settings = png.with_suffix(".png.import")
        dest = staged_file(stage, settings.relative_to(ROOT))
        text = settings.read_text(encoding="utf-8")
        if 'importer="texture"' not in text or "compress/mode=0\n" not in text:
            raise ValueError(f"Expected a lossless texture import for {png.name}")
        text = text.replace("compress/mode=0\n", "compress/mode=1\n")
        text, changed = re.subn(r"^compress/lossy_quality=.*$", f"compress/lossy_quality={quality}", text, flags=re.M)
        if changed != 1:
            raise ValueError(f"Missing texture quality for {png.name}")
        dest.write_text(text, encoding="utf-8", newline="\n")
        counts[quality] += 1
    print("WebP textures", dict(counts), flush=True)


def encode(row, metadata, args):
    key = row["key"]
    if not re.fullmatch(r"[a-z0-9_]+", key):
        raise ValueError(f"Unexpected track key {key!r}")
    path = Path("Pippi/audio/beatmaps") / (key + ".ogg")
    dest = staged_file(args.stage, path)
    original = sf.info(str(ROOT / path))
    if not 0 <= metadata["preview"] < metadata["length"] or abs(original.duration * 1000 - metadata["length"]) > 1:
        raise ValueError(f"Invalid track timing for {key}")
    if key in EXCERPTS:
        if dest.read_bytes() != (ROOT / path).read_bytes():
            raise ValueError(f"Modified excerpt {key}")
        return 0
    # read_audio matches both the difficulty and the audio digest in light_v7.tsv.
    # Never transcode a previously compressed Pippi file as a fallback.
    source = read_audio(row, args.songs, args.osz)
    out = dest.with_suffix(".compact.ogg")
    subprocess.run([
        args.ffmpeg, "-nostdin", "-v", "error", "-n", "-protocol_whitelist", "pipe",
        "-i", "pipe:0", "-map", "0:a:0", "-vn", "-map_metadata", "-1",
        "-metadata", "TITLE=" + row["title"], "-metadata", "ARTIST=" + row["artist"],
        "-ar", "44100", "-ac", "2", "-af", "volume=0.91",
        "-c:a", "libvorbis", "-q:a", "0", "-threads", "1", str(out),
    ], input=source, check=True)
    info = sf.info(str(out))
    if (info.subtype, info.samplerate, info.channels, info.frames) != ("VORBIS", 44100, 2, original.frames):
        raise ValueError(f"Encoding changed the format or sample count of {key}")
    out.replace(dest)
    return 1


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--stage", type=Path, required=True, help="Separate working copy, before first import")
    cli.add_argument("--songs", type=Path, required=True, help="Local osu! Songs folder")
    cli.add_argument("--osz", type=Path, help="Supplementary local .osz files")
    cli.add_argument("--ffmpeg", help="FFmpeg executable with libvorbis")
    args = cli.parse_args()
    args.stage = args.stage.resolve(strict=True)
    if (args.stage == ROOT or (args.stage / ".git").exists()
            or not (args.stage / "project.godot").is_file()
            or not (args.stage / "Pippi.json").is_file()):
        cli.error("Use a separate staged copy of the project, never the source checkout")
    if not args.ffmpeg:
        args.ffmpeg = shutil.which("ffmpeg")
        if not args.ffmpeg:
            import imageio_ffmpeg
            args.ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
    with Path(__file__).with_name("light_v7.tsv").open(encoding="utf-8-sig", newline="") as file:
        rows = list(csv.DictReader(file, delimiter="\t"))
    tracks = json.loads((args.stage / "Pippi/audio/tracks.json").read_text(encoding="utf-8-sig"))
    if len(rows) != len(tracks) or {r["key"] for r in rows} != tracks.keys():
        raise ValueError("Track list and source manifest differ")
    prepare_images(args.stage)
    with ThreadPoolExecutor(max_workers=5) as pool:
        count = sum(pool.map(lambda r: encode(r, tracks[r["key"]], args), rows))
    print(f"Vorbis Q0: {count} songs, {len(rows) - count} unchanged excerpts", flush=True)


if __name__ == "__main__":
    main()
