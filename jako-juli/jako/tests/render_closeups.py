"""Encode real WPF preview frames. Usage: render_closeups.py <test directory> <project> <ffmpeg>."""
from pathlib import Path
import subprocess
import sys

from PIL import Image

def encode(ffmpeg, dest, files):
    width, height = 1040, 760
    command = [str(ffmpeg), "-hide_banner", "-loglevel", "error", "-y", "-f", "rawvideo",
               "-pix_fmt", "rgb24", "-s", f"{width}x{height}", "-r", "25", "-i", "pipe:0",
               "-an", "-c:v", "libx264", "-preset", "medium", "-crf", "16",
               "-pix_fmt", "yuv420p", "-movflags", "+faststart", str(dest)]
    with subprocess.Popen(command, stdin=subprocess.PIPE) as encoder:
        for path in files:
            with Image.open(path) as source:
                frame = source.convert("RGBA")
            if frame.size != (width, height):
                raise ValueError(f"Unexpected image size in {path}")
            matte = Image.new("RGB", frame.size, (231, 229, 224))
            matte.paste(frame, mask=frame.getchannel("A"))
            encoder.stdin.write(matte.tobytes())
        encoder.stdin.close()
        if encoder.wait():
            raise RuntimeError(f"Video encoding failed for {dest}")
    subprocess.run([str(ffmpeg), "-v", "error", "-i", str(dest), "-f", "null", "-"], check=True)

def sequence(root, name, count):
    frames = [root / name / f"{index:03d}.png" for index in range(count)]
    if not all(path.is_file() for path in frames):
        raise ValueError(f"Incomplete {name} preview")
    return frames

if __name__ == "__main__":
    test_dir, project, ffmpeg = map(Path, sys.argv[1:])
    flight = sequence(test_dir, "flight", 62)
    landing = sequence(test_dir, "landing", 66)
    encode(ffmpeg, project / "yakin-plan-ucus.mp4", flight + landing)
    encode(ffmpeg, project / "yakin-plan-telek.mp4", sequence(test_dir, "moult", 78))
    encode(ffmpeg, project / "yakin-plan-bakis.mp4", sequence(test_dir, "look", 110))
    meals = sequence(test_dir, "eating", 80) + sequence(test_dir, "drinking", 80)
    encode(ffmpeg, project / "yakin-plan-beslenme.mp4", meals)
