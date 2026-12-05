"""Publish a completed ASUS Windows build to the Linux Live Share download folder."""
import argparse
import os
from pathlib import Path
import shlex
import subprocess
import sys
import tempfile
from zipfile import ZIP_DEFLATED, ZipFile


DOWNLOAD_NAME = "SnowGame-Windows-x64.zip"
REQUIRED_FILES = (
    "SnowGame.exe",
    "UnityPlayer.dll",
    "SnowGame_Data/globalgamemanagers",
    "SnowGame_Data/Managed/Assembly-CSharp.dll",
    "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll",
)


def write_archive(build_dir):
    for name in REQUIRED_FILES:
        if not (build_dir / name).is_file():
            raise FileNotFoundError(build_dir / name)

    with ZipFile(sys.stdout.buffer, "w", ZIP_DEFLATED, compresslevel=5) as archive:
        for path in sorted(build_dir.rglob("*")):
            relative = path.relative_to(build_dir)
            if not relative.parts[0].endswith("_DoNotShip") and path.is_file():
                archive.write(path, "SnowGame/" + relative.as_posix())


def publish(build_dir):
    download_dir = Path(__file__).resolve().parents[1] / "Builds" / "shared"
    download_dir.mkdir(parents=True, exist_ok=True)
    target = download_dir / DOWNLOAD_NAME
    # Download outside the served directory. Keep the previous ZIP available on failure.
    with tempfile.TemporaryDirectory(dir=download_dir.parent) as staging:
        ready = Path(staging) / DOWNLOAD_NAME
        remote = shlex.join(["python3", "-", "--pack", str(build_dir)])
        with ready.open("wb") as incoming:
            subprocess.run(
                ["ssh", "-o", "BatchMode=yes", "-o", "ConnectTimeout=8", "asus-gpu", remote],
                input=Path(__file__).read_bytes(), stdout=incoming, check=True,
            )

        with ZipFile(ready) as archive:
            for name in REQUIRED_FILES:
                archive.getinfo("SnowGame/" + name)
            damaged = archive.testzip()
            if damaged:
                raise ValueError(f"CRC mismatch in {damaged}")
        os.replace(ready, target)
    print(f"{target} ({target.stat().st_size:,} bytes)")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("build_dir", type=Path, help="WSL path of the completed Windows build")
    parser.add_argument("--pack", action="store_true", help=argparse.SUPPRESS)
    args = parser.parse_args()
    if args.pack:
        write_archive(args.build_dir)
    else:
        publish(args.build_dir)
