"""Rebuild the 32 Light V7 music cues using local .osu files or untouched .osz archives."""
import argparse
import csv
import hashlib
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory
from zipfile import ZipFile


def matches(data, digest, algorithm):
    return hashlib.new(algorithm, data).hexdigest() == digest


def audio_name(chart, row):
    """The stored .osu hash identifies a difficulty within a set."""
    if not matches(chart, row["chart_md5"], "md5"):
        return None
    for line in chart.decode("utf-8-sig", errors="replace").splitlines():
        if line.strip().startswith("AudioFilename:"):
            return line.split(":", 1)[1].strip().replace("\\", "/")
    raise ValueError(f"Missing audio filename for {row['key']}")


def read_audio(row, songs, archives):
    sid = row["set_id"]
    for folder in sorted(songs.glob(sid + " *")):
        for difficulty in folder.glob("*.osu"):
            name = audio_name(difficulty.read_bytes(), row)
            if name:
                path = (folder / name).resolve()
                if path.is_relative_to(folder.resolve()) and path.is_file():
                    data = path.read_bytes()
                    if matches(data, row["audio_sha256"], "sha256"):
                        return data
    if archives:
        for archive in sorted(archives.glob(sid + "*.osz")):
            with ZipFile(archive) as z:
                files = {item.filename.replace("\\", "/").casefold(): item for item in z.infolist()}
                for label, item in files.items():
                    if not label.endswith(".osu"):
                        continue
                    name = audio_name(z.read(item), row)
                    if name:
                        audio = files.get((Path(label).parent / name).as_posix().casefold())
                        if audio:
                            data = z.read(audio)
                            if matches(data, row["audio_sha256"], "sha256"):
                                return data
    raise FileNotFoundError(f"Missing verified chart/audio for {row['key']} {row['url']}")


def export(row, data, output, ffmpeg):
    start = int(row["preview_ms"]) / 1000
    fade_out = float(row["duration_s"]) - start - 0.35
    if start < 0 or fade_out < 0:
        raise ValueError(row["key"])
    with TemporaryDirectory(dir=output) as tmp:
        source = Path(tmp) / "audio.original"
        source.write_bytes(data)
        clip = Path(tmp) / (row["key"] + ".ogg")
        subprocess.run([
            ffmpeg, "-hide_banner", "-loglevel", "error", "-nostdin", "-ss", str(start),
            "-i", str(source), "-map", "0:a:0", "-vn", "-ar", "44100", "-ac", "2",
            "-map_metadata", "-1", "-metadata", "TITLE=" + row["title"], "-metadata", "ARTIST=" + row["artist"],
            "-af", f"volume=0.91,afade=t=in:st=0:d=0.06,afade=t=out:st={fade_out:.3f}:d=0.35",
            "-c:a", "libvorbis", "-q:a", "2", "-y", str(clip),
        ], check=True)
        clip.replace(output / clip.name)


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--songs", type=Path, required=True, help="osu!stable Songs directory")
    cli.add_argument("--osz", type=Path, help="Supplementary archives, named with a leading set ID")
    cli.add_argument("--output", type=Path, help="Write OGG cues here. Omit to verify only.")
    cli.add_argument("--ffmpeg", default="ffmpeg")
    cli.add_argument("keys", nargs="*", help="Restrict processing to these V7 keys")
    args = cli.parse_args()
    with Path(__file__).with_name("light_v7.tsv").open(encoding="utf-8", newline="") as file:
        charts = {r["key"]: r for r in csv.DictReader(file, delimiter="\t") if r["group"] == "v7"}
    if set(args.keys) - charts.keys():
        cli.error("Unknown V7 key")
    if args.output:
        args.output.mkdir(parents=True, exist_ok=True)
    for key in args.keys or charts:
        row = charts[key]
        data = read_audio(row, args.songs, args.osz)
        if args.output:
            export(row, data, args.output, args.ffmpeg)
        print(key, row["beatmap_id"], "exported" if args.output else "verified")


if __name__ == "__main__":
    main()
