"""Packs rendered PNG frames into the test mod's frame packs, and its plaques and sounds.
usage: pack_frames.py <render dir> <mod dir> <clip>...      clips: deal0-2, p0-p11, table
Pack: "VPF1", width, height, count, count + 1 offsets (int32 LE), then baseline JPEGs."""
import os, struct, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
src, mod, clips = sys.argv[1], sys.argv[2], sys.argv[3:]
out = os.path.join(mod, "client-assets", "Art", "Mods", os.path.basename(os.path.normpath(mod))); os.makedirs(out, exist_ok=True)
def pack(clip):
    d = os.path.join(src, clip); first = min(int(f[:4]) for f in os.listdir(d) if f.endswith(".png"))
    with tempfile.TemporaryDirectory() as t:
        subprocess.run(["ffmpeg", "-v", "error", "-threads", "2", "-start_number", str(first), "-i", os.path.join(d, "%04d.png"), "-vf", "scale=out_range=full:out_color_matrix=bt601",
                        "-pix_fmt", "yuvj444p" if clip.startswith("shop") else "yuvj420p", "-c:v", "mjpeg", "-q:v", "2" if clip.startswith("shop") else "4", os.path.join(t, "%04d.jpg")], check=True)
        pics = [open(os.path.join(t, f), "rb").read() for f in sorted(os.listdir(t))]
    assert len(pics) == len(os.listdir(d)), clip
    w, h = struct.unpack(">II", open(os.path.join(d, f"{first:04d}.png"), "rb").read(24)[16:24])
    at = 16 + 4 * (len(pics) + 1); offs = [at]
    for p in pics: at += len(p); offs.append(at)
    path = os.path.join(out, clip + ".bin")
    with open(path + ".new", "wb") as f:
        f.write(b"VPF1" + struct.pack(f"<3i{len(offs)}i", w, h, len(pics), *offs)); f.writelines(pics)
    os.replace(path + ".new", path)
    return f"{clip}: {len(pics)} frames, {at / 1e6:.1f} MB"
with ThreadPoolExecutor(3) as ex:
    for line in ex.map(pack, clips): print(line)
