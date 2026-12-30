"""Packs the pictures of the offering window into one file: colours as a JPEG, transparency as deflate, so that all of them take about 0.7 MB.
Run with Blender's Python: pack_offering.py <folder with q0..q3, whole, fire .png, plate1440.png and boxes.json> <offering.bin>
The renders are not in this repository."""
import json, os, struct, sys, zlib, OpenImageIO as oi, numpy as np
src, out = sys.argv[1:3]; box = json.load(open(src + "/boxes.json")); parts = []
def size(a, w, h):
    f = a.copy(); f[..., :3] *= f[..., 3:]; b = oi.ImageBuf(oi.ImageSpec(a.shape[1], a.shape[0], 4, oi.FLOAT)); b.set_pixels(oi.ROI(), np.ascontiguousarray(f))
    p = np.clip(oi.ImageBufAlgo.resize(b, "lanczos3", 0, oi.ROI(0, w, 0, h, 0, 1, 0, 4)).get_pixels(oi.FLOAT), 0, 1); p[..., :3] = np.where(p[..., 3:] > .004, p[..., :3] / np.maximum(p[..., 3:], .004), 0); return np.clip(p, 0, 1)
def add(name, a, where, w, h):   # where: its place in the common 1000 px picture
    p = size(a, w, h); c, al = p[..., :3].copy(), p[..., 3]; full = al > .5
    for _ in range(24):   # the colour runs on beyond the edge, or the JPEG would darken it
        s, n = np.zeros_like(c), np.zeros(al.shape, np.float32)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)): r = np.roll(full, (dy, dx), (0, 1)); s += np.roll(c, (dy, dx), (0, 1)) * r[..., None]; n += r
        new = ~full & (n > 0); c[new] = s[new] / n[new][:, None]; full |= new
    b = oi.ImageBuf(oi.ImageSpec(w, h, 3, oi.UINT8)); b.set_pixels(oi.ROI(), np.ascontiguousarray(c)); b.specmod().attribute("Compression", "jpeg:82"); b.specmod().attribute("jpeg:subsampling", "4:2:0"); t = out + ".tmp.jpg"; b.write(t); j = open(t, "rb").read(); os.remove(t)
    z = zlib.compress((al * 255 + .5).astype(np.uint8).tobytes(), 9)[2:-4]   # raw deflate
    n = name.encode(); parts.append(struct.pack("<B", len(n)) + n + struct.pack("<4fHHII", *where, w, h, len(j), len(z)) + j + z); print(name, w, h, len(j) >> 10, "KB +", len(z) >> 10, "KB")
read = lambda n: oi.ImageBuf(f"{src}/{n}.png").get_pixels(oi.FLOAT); S = .86
for i, (x0, y0, x1, y1) in enumerate(box):
    a = read(f"q{i}")[y0:y1, x0:x1]; w, h = x1 - x0, y1 - y0; add(f"q{i}", a, (x0, y0, x1, y1), round(w * S), round(h * S)); k = 128 / max(w, h); add(f"i{i}", a, (x0, y0, x1, y1), round(w * k), round(h * k))
X = [min(b[0] for b in box), min(b[1] for b in box), max(b[2] for b in box), max(b[3] for b in box)]
for n in ("whole", "fire"): add(n, read(n)[X[1]:X[3], X[0]:X[2]], X, round((X[2] - X[0]) * S), round((X[3] - X[1]) * S))
add("plate", read("plate1440"), (0, 0, 1000, 1000), 1440, 1440)
os.makedirs(os.path.dirname(out), exist_ok=True); open(out, "wb").write(struct.pack("<I", len(parts)) + b"".join(parts)); print(os.path.getsize(out) >> 10, "KB")
