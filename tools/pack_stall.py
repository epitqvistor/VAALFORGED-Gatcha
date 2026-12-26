"""Packs the breathing Reliquary of the talk (cube_talk.py's pictures) as stall_cube.bin: colour above, how opaque it is below, one JPEG a frame.
usage: pack_stall.py <folder with 0000.png ...> <mod dir> [size]"""
import os, struct, subprocess, sys, tempfile
src, mod, size = sys.argv[1], sys.argv[2], int(sys.argv[3]) if len(sys.argv) > 3 else 980
out = os.path.join(mod, "client-assets", "Art", "Mods", os.path.basename(os.path.normpath(mod)), "stall_cube.bin")
with tempfile.TemporaryDirectory() as t:
    subprocess.run(["ffmpeg", "-v", "error", "-threads", "6", "-i", os.path.join(src, "%04d.png"), "-filter_complex",
        f"[0:v]format=rgba,scale={size}:{size}:flags=lanczos,split[a][b];[b]format=rgba,alphaextract,format=gbrp[m];[a]format=gbrp[c];[c][m]vstack,scale=out_range=full:out_color_matrix=bt601",
        "-pix_fmt", "yuvj420p", "-c:v", "mjpeg", "-q:v", "3", os.path.join(t, "%04d.jpg")], check=True)
    pics = [open(os.path.join(t, f), "rb").read() for f in sorted(os.listdir(t))]
at = 16 + 4 * (len(pics) + 1); offs = [at]
for p in pics: at += len(p); offs.append(at)
with open(out + ".new", "wb") as f:
    f.write(b"VPF1" + struct.pack(f"<3i{len(offs)}i", size, size * 2, len(pics), *offs)); f.writelines(pics)
os.replace(out + ".new", out); print(len(pics), "frames,", round(at / 1e6, 1), "MB")
