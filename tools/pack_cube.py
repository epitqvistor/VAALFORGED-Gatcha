"""Packs what record_cube.mjs made into the mod: the clips, the turning cube, the still parts and the sounds.
Needs numpy (Blender's own python has it). usage: pack_cube.py <work dir> <mockup dir> <mod dir> [clips] [parts] [sounds] [check]
work dir: clips/<name>/%04d.png, art/*.png, z/%04d.png (the cube, 900 x 900). Packs are "VPF1" as in pack_frames.py."""
import os, struct, subprocess, sys, tempfile, wave
from concurrent.futures import ThreadPoolExecutor
import numpy as np
work, mock, mod = (os.path.abspath(p) for p in sys.argv[1:4]); what = sys.argv[4:] or ["clips", "parts", "sounds", "check"]
name = os.path.basename(mod); art, snd = (os.path.join(mod, "client-assets", k, "Mods", name) for k in ("Art", "Audio")); [os.makedirs(d, exist_ok=True) for d in (art, snd)]
FRAMES = dict(idle=356, rift_open=60, rift=240, rift_close=44, wager=63, won=150, lost=110, doom=150, end=226, turn=144); LOOPS = ("idle", "rift"); BLEND = 45; Q = os.environ.get("Q", "3")
run = lambda *a, **k: subprocess.run(list(a), check=True, **k)

def write(clip, w, h, pics):
    at = 16 + 4 * (len(pics) + 1); offs = [at]
    for p in pics: at += len(p); offs.append(at)
    path = os.path.join(art, f"cube_{clip}.bin")
    with open(path + ".new", "wb") as f: f.write(b"VPF1" + struct.pack(f"<3i{len(offs)}i", w, h, len(pics), *offs)); f.writelines(pics)
    os.replace(path + ".new", path); return f"{clip}: {len(pics)} frames, {w} x {h}, {at / 1e6:.1f} MB"

def jpegs(pattern, t, *before, q=Q, vf="null"):
    run("ffmpeg", "-v", "error", *before, "-i", pattern, "-vf", vf + ",scale=out_range=full:out_color_matrix=bt601", "-pix_fmt", "yuvj420p", "-c:v", "mjpeg", "-q:v", q, os.path.join(t, "%04d.jpg"))
    return [open(os.path.join(t, f), "rb").read() for f in sorted(os.listdir(t)) if f.endswith(".jpg")]

def clip(c):
    d = os.path.join(work, "clips", c); n = FRAMES[c]
    with tempfile.TemporaryDirectory(dir=work) as t:
        if c in LOOPS:   # the 45 frames after the end melt into the first ones, so that the last is followed by the first
            assert len(os.listdir(d)) == n + BLEND, c
            def mix(k):
                src = os.path.join(d, f"{k:04d}.png"); out = os.path.join(t, f"{k:04d}.png")
                if k >= BLEND: os.link(src, out) if os.path.splitdrive(src)[0] == os.path.splitdrive(out)[0] else run("cp", src, out); return
                x = (k + 1) / (BLEND + 1); x = x * x * (3 - 2 * x)
                run("magick", os.path.join(d, f"{n + k:04d}.png"), src, "-define", f"compose:args={x * 100:.3f}", "-compose", "blend", "-composite", out)
            with ThreadPoolExecutor(6) as e: list(e.map(mix, range(n)))
            d = t
        else: assert len(os.listdir(d)) == n, c
        with tempfile.TemporaryDirectory(dir=work) as j: return write(c, 2560, 1440, jpegs(os.path.join(d, "%04d.png"), j, "-threads", "3"))

def turn():   # upper half the colour, lower half how opaque it is
    with tempfile.TemporaryDirectory(dir=work) as j:
        f = "crop=820:850:40:50,scale=320:332:flags=lanczos,format=rgba,split[a][b];[b]format=rgba,alphaextract,format=gray,format=rgb24[m];[a]format=rgb24[c];[c][m]vstack"
        return write("turn", 320, 664, jpegs(os.path.join(work, "z", "%04d.png"), j, q="2", vf=f))

def parts():
    for f in os.listdir(os.path.join(work, "art")):
        if f.endswith(".png") and f != "cube_letter.png": run("magick", os.path.join(work, "art", f), "PNG32:" + os.path.join(art, f))
    # one more letter in the picture of the game's font
    text = os.path.join(art, "plan_text.png"); keep = os.path.join(work, "plan_text_before.png")
    if not os.path.exists(keep): open(keep, "wb").write(open(text, "rb").read())
    letter = os.path.join(work, "art", "cube_letter.png"); size = subprocess.run(["magick", "identify", "-format", "%wx%h", keep], capture_output=True, text=True, check=True).stdout
    run("magick", keep, "(", letter, "-crop", size + "+0+0", "+repage", "-background", "none", "-extent", size, ")", "-compose", "over", "-composite", "PNG32:" + text)
    return "parts"

# Each sound is one track with everything the mockup plays at its moment: (file, start, volume, speed). "whoosh" is its filtered noise: (start, length, volume, rising)
B, C1, C2, C3, S, R, E, O = "UI_BarrierShield_Block_01", "Close_1", "Close_2", "Close_3", "Slam_01", "RunnerShatter_1", "EntranceCrystalOpenC", "Open_1"
def turning(k): return [(C1, 0, .7, 1.1), (C2, .36 * k, .6, 1.02), (C3, .72 * k, .7, .92), ("whoosh", 0, 1.25 * k, .32, 1)]
SOUNDS = dict(turning=turning(1), turning_fast=turning(.72), hit=[(B, 0, .55, 1)], hit_rare=[(B, 0, .55, 1), (E, 0, .75, 1)], land=[(B, 0, .2, 1.35)], land_rare=[(B, 0, .5, 1.35)],
    rift=[("Low_01", 0, .8, 1), (O, 0, 1, 1), ("whoosh", 0, 1.4, .5, 1), ("whoosh", 1.6, .42, .6, 0), (R, 2.03, 1, 1), (S, 2.03, .8, .85)], rift_hit=[(B, 0, .55, 1), (E, 0, .9, .9)], rift_close=[(C3, 0, .9, .8), ("whoosh", 0, .7, .4, 0)],
    wager=[(C1, 0, .9, 1.2), (C2, .3, .9, 1.1), (C3, .6, 1, 1), ("whoosh", 0, 1.1, .5, 1)], won=[(R, 0, 1, 1), ("Open_3", 0, 1, 1), (E, .1, .9, .9), (B, 1.95, .8, 1)], lost=[(S, 0, 1, .7), (R, .05, .8, .7)], doom=[("RedSkull", 0, 1, 1)],
    end=[("Low_01", 0, 1, 1), (C1, 0, .9, 1), (C2, .42, .8, 1), (C3, .84, .9, .95), ("whoosh", 0, 2.6, .55, 1), (R, 2.65, 1, 1), (O, 2.65, 1, 1), (S, 2.65, .9, .9), (E, 4.03, 1, .8)])
def sound(item):
    c, L = item; a = ["ffmpeg", "-v", "error", "-y"]; f = []; tmp = []
    for i, s in enumerate(L):
        if s[0] == "whoosh":
            _, at, sec, vol, up = s; n = int(sec * 48000); r = np.random.default_rng(5 + i).uniform(-1, 1, n); t = np.arange(n) / n; hz = (260 * (1100 / 260) ** t) if up else (900 * (240 / 900) ** t)
            y = np.zeros(n); lo = bd = l = 0.
            for k in range(n):       # brown noise through a band-pass that moves
                l = l * .93 + r[k] * .07; g = 2 * np.sin(np.pi * hz[k] / 48000); lo += g * bd; hi = l * 4 - lo - bd / 1.1; bd += g * hi; y[k] = bd / 1.1
            y *= vol * np.interp(t, [0, .6, 1], [0, 1, 0]); p = tempfile.mktemp(".wav", dir=work); tmp.append(p); w = wave.open(p, "wb"); w.setnchannels(1); w.setsampwidth(2); w.setframerate(48000); w.writeframes((np.clip(y, -1, 1) * 32767).astype("<i2").tobytes()); w.close()
            src, vol, speed = p, 1, 1
        else: (n_, at, vol, speed) = s; src = os.path.join(mock, "snd", n_ + ".ogg")
        a += ["-i", src]; f.append(f"[{i}]aresample=48000,asetrate={int(48000 * speed)},aresample=48000,aformat=channel_layouts=stereo,volume={vol},adelay={int(at * 1000)}:all=1[a{i}]")
    f.append("".join(f"[a{i}]" for i in range(len(L))) + f"amix={len(L)}:normalize=0:duration=longest,alimiter=limit=.95[o]")
    run(*a, "-filter_complex", ";".join(f), "-map", "[o]", "-c:a", "libvorbis", "-q:a", "5", os.path.join(snd, f"cube_{c}.ogg")); [os.remove(p) for p in tmp]; return "sound " + c

def frame(c, k):   # a small grey-free copy of one packed picture
    d = open(os.path.join(art, f"cube_{c}.bin"), "rb").read() if c not in frame.kept else frame.kept[c]; frame.kept[c] = d; o = struct.unpack_from("<2i", d, 16 + 4 * k)
    return np.frombuffer(subprocess.run(["ffmpeg", "-v", "error", "-f", "mjpeg", "-i", "-", "-vf", "scale=640:360", "-f", "rawvideo", "-pix_fmt", "rgb24", "-"], input=d[o[0]:o[1]], capture_output=True, check=True).stdout, np.uint8).astype(float)
frame.kept = {}
def check():
    bad = []; total = 0
    for c, n in FRAMES.items():
        p = os.path.join(art, f"cube_{c}.bin"); h = struct.unpack("<3i", open(p, "rb").read(16)[4:]); total += os.path.getsize(p); want = (320, 664, n) if c == "turn" else (2560, 1440, n)
        if h != want: bad.append(f"{c}: {h}, not {want}")
    for c in LOOPS:
        n = FRAMES[c]; ks = [0, 1, 2, 3, n // 3, n // 3 + 1, n // 2, n // 2 + 1, n - 3, n - 2, n - 1]
        with ThreadPoolExecutor(4) as e: F = dict(zip(ks, e.map(lambda k: frame(c, k), ks)))
        near = np.median([abs(F[a] - F[a + 1]).mean() for a in ks if a + 1 in F]); seam = abs(F[n - 1] - F[0]).mean(); print(f"{c}: seam {seam:.3f}, neighbours {near:.3f}")
        if seam > 1.5 * near: bad.append(f"{c}: the seam shows")
    white = (frame("end", FRAMES["end"] - 1).reshape(-1, 3).min(1) > 200).mean(); print(f"end: {white:.1%} white; all clips {total / 1e6:.0f} MB")
    if white < .95: bad.append("the end is not white")
    if total > 400e6: bad.append("over 400 MB")
    print("CLIPS OK" if not bad else "\n".join(bad)); return not bad

jobs = []
if "clips" in what: jobs += [(clip, c) for c in FRAMES if c != "turn" and os.path.isdir(os.path.join(work, "clips", c))]
for w in what: jobs += [(clip, w)] if w in FRAMES and w != "turn" else []
if "parts" in what: jobs += [(lambda _: turn(), 0), (lambda _: parts(), 0)]
if "sounds" in what: jobs += [(sound, i) for i in SOUNDS.items()]
with ThreadPoolExecutor(4) as e:
    for line in e.map(lambda j: j[0](j[1]), jobs): print(line)
if "check" in what: sys.exit(0 if check() else 1)
