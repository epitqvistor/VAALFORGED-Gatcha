"""Packs the pictures of the Reliquary's upgrades (own renders) into atlases the client reads (FramePack: colour above, how opaque it is below),
and writes where each one lies as Client/UpgradeArt.cs. The overlay can neither turn a picture nor add light, so each link has its rails turned
already, and what glows is laid over with as little cover as gives the same light.
usage: python tools/pack_upgrades.py <folder of the renders> <mod dir>   (numpy and ffmpeg)"""
import math, os, re, struct, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
import numpy as np
src, mod = sys.argv[1], sys.argv[2]
PX, SIZE, GAP, WIDE, HIGH, U = 1.5, {"s": 70, "N": 116, "K": 204}, 4, 4096, 1024, 170 # pixels for a unit of the tree; all corners are even, so that a half size keeps them
art = os.path.join(mod, "client-assets", "Art", "Mods", os.path.basename(os.path.normpath(mod)))

def ffmpeg(args, data=None):
    return subprocess.run(["ffmpeg", "-v", "error", "-threads", "2", *args], input=data, stdin=None if data is not None else subprocess.DEVNULL, stdout=subprocess.PIPE, check=True).stdout

def load(name):
    """A picture as floats, its colour times its opacity."""
    path = os.path.join(src, name + ".webp")
    head = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "stream=width,height", "-of", "csv=p=0", path], stdin=subprocess.DEVNULL, stdout=subprocess.PIPE, check=True).stdout.decode()
    w, h = map(int, head.strip().strip(",").split(",")[:2])
    p = np.frombuffer(ffmpeg(["-i", path, "-f", "rawvideo", "-pix_fmt", "rgba", "-"]), np.uint8).reshape(h, w, 4).astype(np.float32) / 255
    p = p.copy(); p[..., :3] *= p[..., 3:]
    return p

def weights(a, b):
    """Lanczos from a to b pixels."""
    s = max(1, a / b); c = (np.arange(b) + .5) * a / b - .5; x = (np.arange(a)[None] - c[:, None]) / s
    w = np.where(np.abs(x) < 3, np.sinc(x) * np.sinc(x / 3), 0); return (w / w.sum(1, keepdims=True)).astype(np.float32)

def scale(p, w, h):
    p = np.tensordot(weights(p.shape[0], h), p, (1, 0)); p = np.tensordot(weights(p.shape[1], w), p, (1, 1)).transpose(1, 0, 2)
    p = np.clip(p, 0, 1); p[..., :3] = np.minimum(p[..., :3], p[..., 3:]); return p

def light(rgb):
    """Light that would be added, as a picture to lay over."""
    a = rgb.max(-1, keepdims=True); return np.concatenate([rgb, a], -1)

def sample(p, x, y):
    """The picture at these places, nothing outside of it."""
    h, w = p.shape[:2]; x, y = x - .5, y - .5; x0, y0 = np.floor(x).astype(int), np.floor(y).astype(int); fx, fy = (x - x0)[..., None], (y - y0)[..., None]
    def at(i, j): return p[np.clip(j, 0, h - 1), np.clip(i, 0, w - 1)] * ((i >= 0) & (i < w) & (j >= 0) & (j < h))[..., None]
    return (at(x0, y0) * (1 - fx) + at(x0 + 1, y0) * fx) * (1 - fy) + (at(x0, y0 + 1) * (1 - fx) + at(x0 + 1, y0 + 1) * fx) * fy

def rail(tile, dx, dy, band):
    """A whole link, turned: pieces of about U units, 52 across; behind a lit one a band of light, 120 across."""
    long, n = math.hypot(dx, dy), max(1, round(math.hypot(dx, dy) / U)); cos, sin = dx / long, dy / long; half = 62 if band is not None else 28
    w, h = (2 * math.ceil((abs(a) + 2 * half * abs(b) + 4) * PX / 2) for a, b in ((dx, sin), (dy, cos))); out = np.zeros((h, w, 4), np.float32); fine = 3
    for sy in range(fine):
        for sx in range(fine):
            gx, gy = np.meshgrid((np.arange(w) + (sx + .5) / fine - w / 2) / PX, (np.arange(h) + (sy + .5) / fine - h / 2) / PX)
            along, over = gx * cos + gy * sin + long / 2, gy * cos - gx * sin; inside = ((along >= 0) & (along < long))[..., None]
            piece = np.zeros_like(out)
            if band is not None:
                x = np.clip(1 - np.abs(over) / 60, 0, 1); piece = light((.42 * x * x * (3 - 2 * x))[..., None] * band)
            t = sample(tile, np.clip((along % (long / n)) / (long / n) * tile.shape[1], .5, tile.shape[1] - .5), (over + 26) / 52 * tile.shape[0])
            out += (t + piece * (1 - t[..., 3:])) * inside / fine ** 2
    return out

# ---- what is on the tree
text = open(os.path.join(mod, "UpgradeNodes.cs"), encoding="utf-8").read()
nodes = [(k, b == "true", a, float(x), float(y), [int(v) for v in l.split(",")]) for k, b, a, x, y, l in re.findall(r"""new\("[\w-]+", ".*?", '(\w)', ".*?", (true|false), "(\w+)", (-?[\d.]+)f, (-?[\d.]+)f, \[([-\d, ]*)\]""", text)]
links = [(a, b) for b, n in enumerate(nodes) for a in n[5] if a < b]
def vector(a, b): return tuple(math.floor(nodes[b][3 + i] - (nodes[a][3 + i] if a >= 0 else 0) + .5) for i in (0, 1))
ways = sorted({(nodes[b][1], *vector(a, b)) for a, b in links})

def glow(tint, stops):
    y, x = np.mgrid[:192, :192]; r = np.hypot(x - 95.5, y - 95.5) / 95.5
    return light(np.stack([np.interp(r, [s[0] for s in stops], [s[1][i] * s[1][3] / 255 / 255 for s in stops]) for i in range(3)], -1).astype(np.float32) * np.array(tint, np.float32))
def cold(rgb): # the same light as moonlight
    v = rgb @ np.array([.3, .5, .2], np.float32); return np.stack([v * .86, v * 1.12, v * 1.3], -1)
WARM = np.array([214, 112, 30], np.float32) / 255; COLD = cold(WARM[None])[0] * 1.15
WARMLIGHT = [(0, (255, 185, 90, 160)), (.12, (255, 185, 90, 160)), (.5, (216, 118, 30, 80)), (1, (160, 64, 0, 0))]

jobs = {}
for k, _, a, *_ in nodes:
    px = 2 * round(SIZE[k] * PX / 2)
    for st in range(3): jobs[f"{a}_{st}"] = lambda a=a, st=st, px=px: scale(load(f"{a}_{st}"), px, px)
tiles = {f"{h}rail{i}": load(f"{h}rail{i}") for h in ("", "h") for i in range(3)}
tiles = {n: scale(t, 340, 104) for n, t in tiles.items()}
for beneath, dx, dy in ways:
    h = "h" if beneath else ""
    for st in range(3): jobs[f"{h}rail_{dx}_{dy}_{st}"] = lambda h=h, dx=dx, dy=dy, st=st: rail(tiles[f"{h}rail{st}"], dx, dy, (COLD if h else WARM) if st == 2 else None)
jobs["start"] = lambda: scale(load("start"), 856, 856)
jobs["seal"] = lambda: scale(load("V_seal_g_0"), 198, 198)
jobs["ring"] = lambda: light(scale(load("ring"), 300, 300)[..., :3])
jobs["glow"] = lambda: glow((1, 1, 1), WARMLIGHT)
jobs["hglow"] = lambda: light(cold(glow((1, 1, 1), WARMLIGHT)[..., :3]))
def wave():
    y, x = np.mgrid[:512, :512]; r = np.hypot(x - 255.5, y - 255.5) / 256; v = .5 * np.exp(-((r - .8) / .07) ** 2) + .22 * np.exp(-((r - .62) / .16) ** 2)
    return light((np.clip(v * np.clip((1 - r) * 12, 0, 1), 0, 1)[..., None] * np.array([.62, .82, 1])).astype(np.float32))
jobs["wave"] = wave
with ThreadPoolExecutor(6) as pool: made = dict(zip(jobs, pool.map(lambda f: f(), jobs.values())))

# ---- in rows, the tallest first
def even(v): return v + v % 2
spots, x, y, row, sheet = {}, GAP, GAP, 0, 0
for name in sorted(made, key=lambda n: (-made[n].shape[0], n)):
    h, w = made[name].shape[:2]
    if x + w + GAP > WIDE: x, y, row = GAP, y + row + GAP, 0
    if y + h + GAP > HIGH: x, y, row, sheet = GAP, GAP, 0, sheet + 1
    spots[name] = (sheet, x, y, w, h); x += even(w) + GAP; row = max(row, even(h))
sheets = []
for i in range(sheet + 1):
    high = 16 * math.ceil(max(s[2] + s[4] + GAP for s in spots.values() if s[0] == i) / 16); page = np.zeros((high, WIDE, 4), np.float32)
    for name, (at, x, y, w, h) in spots.items():
        if at == i: page[y:y + h, x:x + w] = made[name]
    # Where nothing is, the colour of what is next to it, else its edge would be dark.
    solid, alpha = page[..., :3].copy(), page[..., 3:].copy(); fill, cover = solid, alpha; colour = solid / np.maximum(alpha, 1e-4); done = alpha > .02
    for _ in range(4):
        for axis in (0, 1):
            fill, cover = (sum(np.roll(v, s, axis) for s in (-2, -1, 0, 1, 2)) / 5 for v in (fill, cover))
        new = (cover > 1e-3) & ~done; colour = np.where(new, fill / np.maximum(cover, 1e-4), colour); done |= new
    colour = np.where(done, colour, 0); sheets.append(np.concatenate([colour, np.repeat(alpha, 3, -1)]).clip(0, 1))

def pack(name, jpg, w, h):
    with open(os.path.join(art, name + ".new"), "wb") as f: f.write(b"VPF1" + struct.pack("<5i", w, h, 1, 24, 24 + len(jpg)) + jpg)
    os.replace(os.path.join(art, name + ".new"), os.path.join(art, name)); return 24 + len(jpg)
JPEG = ["-pix_fmt", "yuvj420p", "-c:v", "mjpeg", "-q:v", "2", "-f", "image2", "-"]
total = 0
for i, page in enumerate(sheets):
    h, w = page.shape[:2]
    total += pack(f"tree_{i}.bin", ffmpeg(["-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{w}x{h}", "-i", "-", "-vf", "scale=out_range=full:out_color_matrix=bt601", *JPEG], (page * 255 + .5).astype(np.uint8).tobytes()), w, h)
total += pack("tree_wall.bin", ffmpeg(["-i", os.path.join(src, "wall3.jpg"), "-vf", "scale=2048:1182:flags=lanczos:out_range=full:out_color_matrix=bt601", *JPEG]), 2048, 1182)

with open(os.path.join(mod, "Client", "UpgradeArt.cs"), "w", encoding="utf-8", newline="\n") as f:
    f.write(f"""// Made by tools/pack_upgrades.py. Do not edit.
namespace Vaalytics.Mods.PetShopTest.Client;

/// <summary>Where the pictures of the upgrades lie in tree_0.bin and the next, in pixels, of which {PX} are a unit of the tree.</summary>
static class UpgradeArt
{{
    internal const float Pixels = {PX}f;
    internal const int Atlases = {len(sheets)};

    /// <summary>The rail of a link, from the node nearer the middle (-1 is the Reliquary); its picture lies with its middle on that of the link.</summary>
    internal static string RailOf(int from, int to)
    {{
        UpgradeNode end = Upgrades.All[to];
        var (x, y) = from < 0 ? (0f, 0f) : (Upgrades.All[from].X, Upgrades.All[from].Y);
        return $"{{(end.Beneath ? "hrail" : "rail")}}_{{(int)MathF.Floor(end.X - x + 0.5f)}}_{{(int)MathF.Floor(end.Y - y + 0.5f)}}";
    }}

    internal static readonly Dictionary<string, (int Atlas, int X, int Y, int W, int H)> Sprites = new()
    {{
""" + "".join(f'        ["{n}"] = ({", ".join(map(str, spots[n]))}),\n' for n in sorted(spots)) + "    };\n}\n")

# ---- the check
bad = [f"no picture {n}" for n in [f"{a}_{s}" for _, _, a, *_ in nodes for s in range(3)] + [f"{'h' if nodes[b][1] else ''}rail_{vector(a, b)[0]}_{vector(a, b)[1]}_{s}" for a, b in links for s in range(3)] if n not in spots]
if not nodes or len(nodes) != text.count("        new("): bad.append("not all nodes were read")
bad += [f"{n} is empty" for n, p in made.items() if p[..., 3].max() < .1]
all_ = list(spots.items())
for i, (n, (a, x, y, w, h)) in enumerate(all_):
    if x < 2 or y < 2 or x + w > WIDE - 2 or y + h > sheets[a].shape[0] // 2 - 2 or x % 2 or y % 2: bad.append(f"{n} is outside")
    bad += [f"{n} and {m} touch" for m, (b, u, v, p, q) in all_[i + 1:] if a == b and x < u + p + 2 and u < x + w + 2 and y < v + q + 2 and v < y + h + 2]
bad += [f"atlas {i} is too large" for i, p in enumerate(sheets) if max(p.shape[:2]) > 4096]
if total > 40e6: bad.append("over 40 MB")
print(f"{len(nodes)} nodes, {len(links)} links in {len(ways)} directions,", "; ".join(bad) or "OK"); print(len(spots), "pictures on", [f"{p.shape[1]}x{p.shape[0]}" for p in sheets], round(total / 1e6, 1), "MB")
sys.exit(bool(bad))
