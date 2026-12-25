"""Packs what gaze.py, crown.py and omen.py of the mockup made for the Reliquary's window: her smoke, and sheets of small flames and bursts (light on black; the
client half makes the opacity from the brightness), the head, the petals and the signs. Needs numpy, ffmpeg, magick, Chrome.
usage: pack_gaze.py <folder of the pictures> <mockup's cube folder> <mod folder>"""
import os, struct, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
src, mock, mod = (os.path.abspath(p) for p in sys.argv[1:4]); art = os.path.join(mod, "client-assets", "Art", "Mods", os.path.basename(mod)); run = lambda *a: subprocess.run(list(a), check=True, stdin=subprocess.DEVNULL)
PACKS = dict(gaze=(1200, 340, 246, 2), eyes=(400, 200, 48, 2), flame=(250, 300, 48, 2), hit=(360, 360, 36, 2), hitr=(360, 360, 36, 2), surge=(400, 400, 48, 2), wisps=(760, 150, 48, 2), slit=(1300, 320, 108, 2))
def pack(k):
    w, h, n, q = PACKS[k]
    with tempfile.TemporaryDirectory() as t:
        run("ffmpeg", "-v", "error", "-threads", "2", "-i", f"{src}/{k}/%04d.png", "-vf", f"scale={w}:{h}:flags=lanczos:out_range=full:out_color_matrix=bt601", "-pix_fmt", "yuvj420p", "-c:v", "mjpeg", "-q:v", str(q), t + "/%04d.jpg")
        pics = [open(f"{t}/{f}", "rb").read() for f in sorted(os.listdir(t))]
    assert len(pics) == n, (k, len(pics)); at = 16 + 4 * (n + 1); offs = [at]
    for p in pics: at += len(p); offs.append(at)
    with open(f"{art}/cube_{k}.bin.new", "wb") as f: f.write(b"VPF1" + struct.pack(f"<3i{n + 1}i", w, h, n, *offs)); f.writelines(pics)
    os.replace(f"{art}/cube_{k}.bin.new", f"{art}/cube_{k}.bin"); return f"{k}: {n} x {w} x {h}, {at / 1e6:.1f} MB"
def stills(_):
    run("magick", f"{src}/crown.png", "-resize", "1178x", "-depth", "8", f"PNG32:{art}/cube_crown.png"); run("magick", f"{src}/petals.png", "-depth", "8", f"PNG32:{art}/cube_petals.png"); run("magick", f"{src}/omen_cool.png", f"{src}/omen_hot.png", "-resize", "400x400", "+append", "-depth", "8", f"PNG32:{art}/cube_omen.png")
    page = os.path.join(mock, "_times.html"); shot = os.path.join(src, "times.png")
    row = lambda i, t: f'<div style="position:absolute;left:0;top:{i * 120}px;width:160px;height:120px;line-height:112px;text-align:center;font:italic 84px SC;transform:skewX(-9deg);color:#ffe9bd;background:linear-gradient(#fffaf0 22%,#ffdf9a 50%,#d08a34 78%);-webkit-background-clip:text;-webkit-text-fill-color:transparent;filter:drop-shadow(0 0 1.5px #1c0d02) drop-shadow(0 0 1.5px #1c0d02) drop-shadow(0 3px 3px #0a0501) drop-shadow(0 0 8px #b8691ecc)">x{t}</div>'
    open(page, "w", encoding="utf8").write('<style>@font-face{font-family:SC;src:url(../src/img/Fontin-SmallCaps.ttf)}body{margin:0}</style>' + row(0, 2) + row(1, 3))
    try: run("C:/Program Files/Google/Chrome/Application/chrome.exe", "--headless=new", "--disable-gpu", "--hide-scrollbars", "--allow-file-access-from-files", "--user-data-dir=" + os.path.join(src, "chrome"), "--window-size=160,240", "--force-device-scale-factor=1", "--default-background-color=00000000", "--virtual-time-budget=3000", "--screenshot=" + shot, "file:///" + page.replace("\\", "/"))
    finally: os.remove(page)
    run("magick", shot, "-crop", "160x240+0+0", "+repage", f"PNG32:{art}/cube_times.png"); return "stills"
with ThreadPoolExecutor(3) as e:
    for line in e.map(lambda j: j[0](j[1]), [(pack, k) for k in PACKS] + [(stills, 0)]): print(line)
