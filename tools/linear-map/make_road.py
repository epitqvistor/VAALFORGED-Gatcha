"""The Road of Seven Faces: the road's shape, all its models (.glb) and what the room file needs (road.json). Forms are made of numbers, pictures come from
make_textures.py; nothing is read from any game.  usage: python make_road.py <textures dir> <out dir>
Screen axes in metres: x to the right, y away from the camera, z up. The camera never turns, so rock on the near side stays low."""
import sys, os, json, math, struct
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from stone import *
TEX, OUT = sys.argv[1:3]; os.makedirs(OUT, exist_ok=True); q2 = math.sqrt(2); CELL = 2.5 / 23; MATS = ("rock", "slab", "ash", "face", "root", "iron", "bone", "wax", "flame", "ember", "stone", "seal", "grass"); GLOW = ("wax", "flame", "ember", "seal")
# ---- the shape: the user's drawing. A line walked one way, five bends, pockets beside it, the round court at its end
LINE = [(0, 0), (31, 0), (34, -21), (55, -21), (58, 14), (79, 14), (82, -13), (103, -13), (106, 3), (137, 3)]; RW, RS, RC = 5.0, 6.2, 15.; COURT = (134., 3.)
POCKETS = [((14, 0), (12.5, -9.5), 3.3), ((44, -21), (44, -31), 3.6), ((57, -5), (67.5, -6.5), 3.3), ((69, 14), (70, 24), 3.6), ((93, -13), (92, -23), 3.5), ((104.5, -6), (114, -10.5), 3.2)]; STEP = .2; TR, TA = 6.4, 5.      # metres one picture of rock or slabs covers, and one of ash
l = np.array(LINE, float); dd = np.r_[0, np.cumsum(np.hypot(*np.diff(l, axis=0).T))]; tt = np.arange(0, dd[-1], .1); path = np.stack([np.interp(tt, dd, l[:, i]) for i in (0, 1)], 1); g = np.exp(-(np.arange(-100, 101) * .1 / 3.) ** 2 / 2); g /= g.sum(); path = np.stack([np.convolve(np.pad(path[:, i], 100, mode="edge"), g, "valid") for i in (0, 1)], 1).astype(F)
gx = np.arange(-20, 164, STEP, F); gy = np.arange(-50, 44, STEP, F); X, Y = np.meshgrid(gx, gy)
def near(P, Q):
    r = np.full(len(P), 1e9, F)
    for k in range(0, len(Q), 64): q = Q[k:k + 64]; np.minimum(r, ((P[:, None, 0] - q[None, :, 0]) ** 2 + (P[:, None, 1] - q[None, :, 1]) ** 2).min(1), out=r)
    return np.sqrt(r)
G_ = np.stack([X.ravel(), Y.ravel()], 1).astype(F); f = near(G_, path[::5]).reshape(X.shape) - RW - .75 * vn(X * .13, Y * .13, 1) - .30 * vn(X * .5, Y * .5, 2); smin = lambda a, b, k: np.minimum(a, b) - np.clip(k - np.abs(a - b), 0, None) ** 2 / k / 4
f = smin(f, np.hypot(X, Y) - RS, 3); f = smin(f, np.hypot(X - COURT[0], Y - COURT[1]) - RC - .4 * vn(X * .2, Y * .2, 3), 4)
for a, b, r in POCKETS: a, b = np.array(a, float), np.array(b, float); e = b - a; t = np.clip(((X - a[0]) * e[0] + (Y - a[1]) * e[1]) / (e @ e), 0, 1); f = smin(f, np.hypot(X - a[0] - t * e[0], Y - a[1] - t * e[1]) - r + .9 * (1 - t) - .35 * vn(X * .4, Y * .4, 4), 3.)
def samp(A, x, y): i = np.clip((np.asarray(x) - gx[0]) / STEP, 0, len(gx) - 1.01); j = np.clip((np.asarray(y) - gy[0]) / STEP, 0, len(gy) - 1.01); a, b = i.astype(int), j.astype(int); u, v = i - a, j - b; return (A[b, a] * (1 - u) + A[b, a + 1] * u) * (1 - v) + (A[b + 1, a] * (1 - u) + A[b + 1, a + 1] * u) * v
def outline(f):      # marching squares, the longest closed line, clockwise: far side to the right
    s = f < 0; E = {}; c = lambda j, i, k: ((j, i, 0) if k == 0 else (j, i + 1, 1) if k == 1 else (j + 1, i, 0) if k == 2 else (j, i, 1)); T_ = {1: [(3, 0)], 2: [(0, 1)], 3: [(3, 1)], 4: [(1, 2)], 5: [(3, 2), (1, 0)], 6: [(0, 2)], 7: [(3, 2)], 8: [(2, 3)], 9: [(2, 0)], 10: [(0, 3), (2, 1)], 11: [(2, 1)], 12: [(1, 3)], 13: [(1, 0)], 14: [(0, 3)]}
    code = s[:-1, :-1] * 1 + s[:-1, 1:] * 2 + s[1:, 1:] * 4 + s[1:, :-1] * 8
    for j, i in zip(*np.nonzero((code > 0) & (code < 15))):
        for a, b in T_[int(code[j, i])]: E[c(j, i, a)] = c(j, i, b)
    best = []
    while E:
        k0 = next(iter(E)); L = []; k = k0
        while k in E: L.append(k); k = E.pop(k)
        if len(L) > len(best): best = L
    P = []
    for j, i, h in best: a = f[j, i]; b = f[j, i + 1] if h == 0 else f[j + 1, i]; t = a / (a - b); P.append((gx[i] + t * STEP * (h == 0), gy[j] + t * STEP * (h == 1)))
    P = np.array(P); A = np.sum(P[:, 0] * np.roll(P[:, 1], -1) - np.roll(P[:, 0], -1) * P[:, 1]); return P[::-1] if A > 0 else P
P = outline(f); w = np.exp(-(np.arange(-6, 7) / 2.5) ** 2 / 2); w /= w.sum(); P = np.stack([np.convolve(np.r_[P[-6:, i], P[:, i], P[:6, i]], w, "valid") for i in (0, 1)], 1); d = np.r_[0, np.cumsum(np.hypot(*(np.roll(P, -1, 0) - P).T))]; S = d[-1]; COLS = 33; NP = round(S / 6.6); n = NP * COLS; t = np.arange(n) * S / n; Pc = np.r_[P, P[:1]]; C = np.stack([np.interp(t, d, Pc[:, i]) for i in (0, 1)], 1)
T = np.roll(C, -4, 0) - np.roll(C, 4, 0); T /= np.linalg.norm(T, axis=1)[:, None]; nor = np.stack([-T[:, 1], T[:, 0]], 1)      # outward
sd = near(G_, C[::2].astype(F)).reshape(X.shape) * np.where(f < 0, -1, 1); up = np.zeros_like(sd); up[-1] = 99
for j in range(len(gy) - 2, -1, -1): up[j] = np.where(f[j] < 0, 0, np.minimum(up[j + 1] + STEP, 99))
TOP = np.clip(.75 + .5 * up, .75, 5.7); TOP = blur(blur(TOP.astype(F), 4), 4); H = samp(TOP, C[:, 0] + nor[:, 0] * .9, C[:, 1] + nor[:, 1] * .9); H = np.convolve(np.r_[H[-8:], H, H[:8]], np.ones(17) / 17, "valid")
best = np.full(len(G_), 1e9, F); HN = np.zeros(len(G_), F); Q = C[::2].astype(F); HQ = H[::2].astype(F)      # for every place the height of the nearest cliff
for k in range(0, len(Q), 64): q = Q[k:k + 64]; e = (G_[:, None, 0] - q[None, :, 0]) ** 2 + (G_[:, None, 1] - q[None, :, 1]) ** 2; i = e.argmin(1); e = e[np.arange(len(i)), i]; m = e < best; best[m] = e[m]; HN[m] = HQ[k:k + 64][i[m]]
HN = blur(HN.reshape(X.shape), 2)
ext = np.array([[(x + y) / q2 / CELL, (y - x) / q2 / CELL] for x, y in C + nor * 2]); CU, CV = (lambda m: ((m[0] - m[1]) / q2 * CELL, (m[0] + m[1]) / q2 * CELL))((ext.min(0) + ext.max(0)) / 2); TILES = int(math.ceil(((ext.max(0) - ext.min(0)).max() / 23 + 4 - 1) / 6)) * 6 + 1; MID = TILES * 23 / 2
def cells(u, v): u -= CU; v -= CV; return round(MID + (u + v) / q2 / CELL), round(MID + (v - u) / q2 / CELL)
def metres(a, b): a -= MID; b -= MID; return CU + (a - b) / q2 * CELL, CV + (a + b) / q2 * CELL
# ---- a .glb by hand: the client's axes (cells run up-right and up-left on the screen, heights grow downwards), which mirrors everything
import zlib; s_ = 100 / q2; R = np.array([[-s_, s_, 0], [s_, s_, 0], [0, 0, 100.]])
def flat(c): h = 8; a = np.full((h, 8, 3), c, np.uint8); ch = lambda k, b: struct.pack(">I", len(b)) + k + b + struct.pack(">I", zlib.crc32(k + b)); return b"\x89PNG\r\n\x1a\n" + ch(b"IHDR", struct.pack(">IIBBBBB", 8, h, 8, 2, 0, 0, 0)) + ch(b"IDAT", zlib.compress(b"".join(b"\0" + r.tobytes() for r in a), 4)) + ch(b"IEND", b"")
SMALL = [flat(c) for c in ((128, 128, 128), (128, 128, 255), (255, 200, 0))]
def glb(name, parts, pics=SMALL):      # parts: (material, points, normals, uv, faces, tangents); every material is one shape of the model
    bl, ac, views, pr, ms, b = [], [], [], [], [], b""
    def put(x, target=None):
        nonlocal b
        b += b"\0" * (-len(b) % 4); views.append({"buffer": 0, "byteOffset": len(b), "byteLength": len(x)} | ({"target": target} if target else {})); b += x; return len(views) - 1
    y = lambda a: np.stack([a[:, 0], a[:, 2], -a[:, 1]], 1).astype("<f4")
    for mat, P, N_, UV, F_, tan in parts:
        P = P @ R.T; N_ = N_ @ R.T; N_ /= np.linalg.norm(N_, axis=1)[:, None] + 1e-9; tan = tan @ R.T; tan -= N_ * (tan * N_).sum(1)[:, None]; tan /= np.linalg.norm(tan, axis=1)[:, None] + 1e-9; F_ = F_[:, ::-1]; UV = UV - np.floor(UV.min(0)); uv = np.stack([UV[:, 0], 1 - UV[:, 1]], 1).astype("<f4"); assert len(P) < 65535, name
        a = len(ac); p = y(P); arr = (p, y(N_), np.c_[y(tan), -np.ones(len(P), "<f4")].astype("<f4"), uv); ac += [{"bufferView": put(x.tobytes(), 34962), "componentType": 5126, "count": len(P), "type": k} for x, k in zip(arr, ("VEC3", "VEC3", "VEC4", "VEC2"))]; ac[a] |= {"min": p.min(0).tolist(), "max": p.max(0).tolist()}
        ac.append({"bufferView": put(F_.astype("<u2").ravel().tobytes(), 34963), "componentType": 5123, "count": F_.size, "type": "SCALAR"}); pr.append({"attributes": {"POSITION": a, "NORMAL": a + 1, "TANGENT": a + 2, "TEXCOORD_0": a + 3}, "indices": a + 4, "material": len(ms)})
        ms.append({"name": mat, "pbrMetallicRoughness": {"baseColorTexture": {"index": 0}, "metallicRoughnessTexture": {"index": 2}}, "normalTexture": {"index": 1}} | ({"emissiveTexture": {"index": 3}, "emissiveFactor": [1, 1, 1]} if len(pics) > 3 else {}))
    im = [put(x) for x in pics]; b += b"\0" * (-len(b) % 4)
    j = {"asset": {"version": "2.0"}, "scene": 0, "scenes": [{"nodes": [0]}], "nodes": [{"mesh": 0, "name": name}], "meshes": [{"name": name, "primitives": pr}], "materials": ms,
         "textures": [{"source": i, "sampler": 0} for i in range(len(pics))], "samplers": [{"wrapS": 10497, "wrapT": 10497}], "images": [{"bufferView": v, "mimeType": "image/png"} for v in im], "accessors": ac, "bufferViews": views, "buffers": [{"byteLength": len(b)}]}
    j = json.dumps(j).encode(); j += b" " * (-len(j) % 4); open(f"{OUT}/{name}.glb", "wb").write(b"glTF" + struct.pack("<II", 2, 28 + len(j) + len(b)) + struct.pack("<I", len(j)) + b"JSON" + j + struct.pack("<I", len(b)) + b"BIN\0" + b)
MODELS = {}; STAND = []; TRIS = 0
def lean(mat, P, N_, UV, F_, tan): used = np.unique(F_); m = np.full(len(P), -1); m[used] = np.arange(len(used)); return mat, P[used], N_[used], UV[used], m[F_], tan[used]
def model(name, mat, P, N_, UV, F_, tan): glb(name, [lean(mat, P, N_, UV, F_, tan)]); MODELS[name] = {"mats": [mat], "tris": len(F_)}
def stand(name, x, y, turn=0., **k): global TRIS; c = cells(x, y); TRIS += MODELS[name]["tris"]; STAND.append({"model": name, "cell": c, "at": metres(*c), "turn": turn} | k); return STAND[-1]
def quads(ny, nx, keep=None): I = np.arange(ny * nx).reshape(ny, nx); a, b, c, e = I[:-1, :-1].ravel(), I[:-1, 1:].ravel(), I[1:, 1:].ravel(), I[1:, :-1].ravel(); k = np.ones(len(a), bool) if keep is None else keep.ravel(); return np.r_[np.stack([a, b, c], 1)[k], np.stack([a, c, e], 1)[k]]
def sheet(name, mat, P, UV, keep=None, NT=None, into=None, **k):      # a grid of points in the road's metres, its origin its own middle on a whole cell
    fa = quads(*P.shape[:2], keep)
    if not len(fa): return
    if NT is None: a, b = np.gradient(P, axis=1), np.gradient(P, axis=0); m = np.cross(a, b); NT = m / (np.linalg.norm(m, axis=-1)[..., None] + 1e-9), a
    if into is not None: into.append((mat, P.reshape(-1, 3), NT[0].reshape(-1, 3).copy(), UV.reshape(-1, 2), fa, NT[1].reshape(-1, 3).copy())); return
    p = P.reshape(-1, 3)[np.unique(fa)]; mid = (p.min(0) + p.max(0)) / 2; o = metres(*cells(mid[0], mid[1])); model(name, mat, P.reshape(-1, 3) - [o[0], o[1], 0], NT[0].reshape(-1, 3).copy(), UV.reshape(-1, 2), fa, NT[1].reshape(-1, 3).copy()); return stand(name, *o, **k)
# ---- the faces' places: on far walls that look at the camera
SZ, ZC, LEAN = 1.98, 2.42, .40; WHERE = [(13., 8), (26., 8), (45., -10), (69., 0), (93., -1), (124., 20), (142., 20)]; FACES = []
for fx, fy in WHERE:
    k = np.nonzero(nor[:, 1] > .9)[0]
    if fx == 69.: k = k[(C[k, 1] > 14)]; fx = 61.
    FACES.append(int(k[np.argmin(np.abs(C[k, 0] - fx) + .15 * np.abs(C[k, 1] - fy))]))
NICHE8 = int(np.nonzero(nor[:, 1] > .9)[0][np.argmin(np.abs(C[np.nonzero(nor[:, 1] > .9)[0], 0] - 133) + .2 * np.abs(C[np.nonzero(nor[:, 1] > .9)[0], 1] - 18))]); print("EYE faces", [C[i].round(1).tolist() for i in FACES], "empty niche", C[NICHE8].round(1))
# ---- the cliff: one sheet along the whole edge, cut into pieces that meet without a seam
rh = np.load(TEX + "/rock_h.npy"); rh = rh - rh.mean(); rh = blur(np.pad(rh, 2, mode="wrap"), 1)[2:-2, 2:-2]
def rockh(u, v): u = (u % 1) * 256 - .5; v = (v % 1) * 256 - .5; i, j = np.floor(u).astype(int), np.floor(v).astype(int); a, b = u - i, v - j; q = lambda p, r: rh[(j + r) % 256, (i + p) % 256]; return (q(0, 0) * (1 - a) + q(1, 0) * a) * (1 - b) + (q(0, 1) * (1 - a) + q(1, 1) * a) * b
ts = np.r_[-.04, np.linspace(0, 1, 21)]; os_ = np.linspace(.08, 1, 8); rows = len(ts) + len(os_); idx = np.arange(-1, n + 2); ss = idx * S / n; idx %= n; hh = H[idx][None]; tv = np.r_[ts, np.ones(len(os_))][:, None]; ov = np.r_[np.zeros(len(ts)), os_][:, None]; z = tv * hh; REP = round(S / TR)
U_ = np.broadcast_to(ss[None] / S * REP, (rows, len(idx))); V_ = (z + ov * 3) / TR; soft = np.clip(hh / 2.5, .3, 1); disp = rockh(U_, V_) * 1.05 * soft * (.35 + .65 * st(0, .16, tv)) * (1 - .6 * ov); out_ = LEAN * z + .35
for k, i in enumerate(FACES + [NICHE8]):      # niches cut round the faces, with a worn frame; the eighth stays empty
    x = (ss - i * S / n + S / 2) % S - S / 2; dn = np.hypot(x[None] / 1.24 / SZ, (z - ZC) / 1.36 / SZ) + .05 * vn(x[None] * .8 + k * 9, z * .8, 71); cut = st(1.04, .93, dn) * (1 - ov); disp = disp * (1 - cut) + (-.62 - .5 * (k == 7) + .05 * vn(x[None] * 2, z * 2, 72)) * cut + .26 * np.exp(-((dn - 1.09) / .06) ** 2) * st(-.4, .1, vn(x[None] * .7 + k, z * .7, 77)) * (1 - ov)
disp = np.minimum(disp, .55); out_ = out_ - disp + ov * 3.; lift = ov * (-.45 + .8 * fbm(ss[None] * .3, ov * 1.5, 25, 3) * soft); cx, cy = C[idx, 0][None], C[idx, 1][None]; P = np.stack([cx + nor[idx, 0][None] * out_, cy + nor[idx, 1][None] * out_, z + lift], -1)
a, b = np.gradient(P, axis=1), np.gradient(P, axis=0); m = np.cross(a, b); m /= np.linalg.norm(m, axis=-1)[..., None] + 1e-9; UVW = np.stack([U_, V_], -1); K = len(ts); dup = np.r_[0:K, K - 1:rows]; P, a, m, UVW = P[dup], a[dup], m[dup], UVW[dup]; UVW = np.concatenate([UVW[:K], P[K:, :, :2] / TR]); whole = np.arange(rows) != K - 1      # and a seam along the edge
deep = np.zeros(n)
for q in np.arange(1, 12.1, .5): e = C + nor * q; deep = np.where((deep == q - .5) | (q == 1), np.where(samp(sd, e[:, 0], e[:, 1]) > .8 * q - .3, q, deep), deep)
deep = np.maximum(deep, 1.)
for i in range(NP):
    q = slice(i * COLS + 1, i * COLS + COLS + 2); e = sheet(f"wall_{i}", "rock", P[:, q], UVW[:, q], np.repeat(whole[:, None], COLS, 1), NT=(m[:, q], a[:, q])); o = np.array(e["at"]); j = [(i * COLS + k) % n for k in (0, 5, 11, 16, 22, 28, 33)]; p = [C[x] - o for x in j]; r = [C[x] + nor[x] * deep[x] - o for x in j]; e["tris"] = [np.array(x).round(3).tolist() for b in range(6) for x in ((p[b], r[b], p[b + 1]), (p[b + 1], r[b], r[b + 1]))]
# ---- the ground, in plates of 32 cells on the screen's axes: slabs, ash blown over them, and the rock's top behind the cliff
SL = 32 * q2 * CELL; c0 = metres(round(MID), round(MID))
slab_z = lambda x, y: .055 + .018 * vn(x * .4, y * .4, 41)
def ash_z(x, y): e = samp(sd, x, y); return -.035 + .20 * st(-2.5, .1, e) + .10 * st(-.9, .3, e) + .17 * fbm(x * .33, y * .33, 43, 4) + .035 * fbm(x * 1.4, y * 1.4, 46, 3) + .05 - .10 * st(7.4, 6.2, np.hypot(x - COURT[0], y - COURT[1]))
def top_z(x, y):      # begins under the crest of the nearest cliff, whatever the land behind it does
    e = samp(sd, x, y); hn = samp(HN, x, y); h = hn + (samp(TOP, x, y) - hn) * st(.4 * hn + 2.2, .4 * hn + 6., e); s = st(.4 * hn + .8, .4 * hn + 3.2, e); return h - .3 - 1.2 * (1 - s) * np.clip(hn / 1.2, .5, 1) + s * (.9 * fbm(x * .22, y * .22, 47, 4) * np.clip(h / 3, .25, 1) + .25 * rockh(x / TR, y / TR) * np.clip(h / 3, .3, 1))
def nt(fn, x, y): e = .06; q = np.stack([-(fn(x + e, y) - fn(x - e, y)) / 2 / e, -(fn(x, y + e) - fn(x, y - e)) / 2 / e, np.ones_like(x)], -1); return q / np.linalg.norm(q, axis=-1)[..., None], np.broadcast_to(np.array([1., 0, 0]), q.shape)
askew = lambda x, y, a: np.stack([x * math.cos(a) + y * math.sin(a), y * math.cos(a) - x * math.sin(a)], -1)      # laid at an angle, so that what repeats never stands in a row on the screen
corner = lambda A, fn: fn(fn(A[:-1, :-1], A[1:, 1:]), fn(A[1:, :-1], A[:-1, 1:])); num = 0
for iu in range(-24, 25):
    for iv in range(-14, 15):      # one model a plate: slabs, ash and rock are three shapes of it (Waypoint takes at most 2000 files in a mod, and models over 5 m vanish)
        x0, y0 = c0[0] + iu * SL, c0[1] + iv * SL; grid = lambda k: np.meshgrid(np.linspace(x0, x0 + SL, k), np.linspace(y0, y0 + SL, k)); x, y = grid(9); e = samp(sd, x, y); g = []
        if x0 + SL < gx[0] + 1 or x0 > gx[-1] - 1 or y0 + SL < gy[0] + 1 or y0 > gy[-1] - 1: continue
        if e.min() < 1.4: x, y = grid(7); sheet("", "slab", np.stack([x, y, slab_z(x, y)], -1), askew(x, y, .30) / TR, corner(samp(sd, x, y), np.minimum) < 1.4, nt(slab_z, x, y), g); x, y = grid(25); z = ash_z(x, y); sheet("", "ash", np.stack([x, y, z], -1), askew(x, y, -.5) / TA, (corner(z, np.maximum) > .03) & (corner(samp(sd, x, y), np.minimum) < 1.2), nt(ash_z, x, y), g)
        if e.max() > .7 and e.min() < 10.5: x, y = grid(17); q = samp(sd, x, y); h = samp(HN, x, y); sheet("", "rock", np.stack([x, y, top_z(x, y)], -1), np.stack([x, y], -1) / TR, corner(q - .4 * h, np.minimum) > .45, nt(top_z, x, y), g)
        if g: name = f"ground_{num}"; num += 1; o = metres(*cells(x0 + SL / 2, y0 + SL / 2)); glb(name, [lean(m_, P_ - [o[0], o[1], 0], *rest) for m_, P_, *rest in g]); MODELS[name] = {"mats": [q[0] for q in g], "tris": sum(len(q[4]) for q in g)}; stand(name, *o)
# ---- the great ring in the court
x, y = np.meshgrid(np.linspace(-6.5, 6.5, 53), np.linspace(-6.5, 6.5, 53)); keep = corner(np.hypot(x, y), np.maximum) < 6.5; seal_z = lambda x, y: slab_z(x, y) + .035 - .05 * st(6.25, 6.5, np.hypot(x - COURT[0], y - COURT[1]))
for k, (a, b) in enumerate(((0, 0), (0, 1), (1, 0), (1, 1))): q = (slice(a * 26, a * 26 + 27), slice(b * 26, b * 26 + 27)); X_, Y_ = x[q] + COURT[0], y[q] + COURT[1]; sheet(f"seal_{k}", "seal", np.stack([X_, Y_, seal_z(X_, Y_)], -1), np.stack([x[q], y[q]], -1) / 13 + .5, corner(np.hypot(x[q], y[q]), np.maximum) < 6.5, nt(seal_z, X_, Y_))
# ---- the seven faces, each broken in another way; in five of them the fire has not gone out
G0 = np.array([(-.10, 1.02), (.06, .82), (-.03, .62), (.12, .47), (.04, .32), (.115, .17), (.075, .02), (.17, -.09), (.15, -.28), (.27, -.33), (.24, -.50), (.42, -.60), (.60, -.52), (.80, -.32), (.88, .02), (.90, .34), (.82, .62), (.64, .90), (.30, 1.10)], F)
G1 = np.array([(-.95, .30), (-.55, .16), (-.30, .28), (-.05, .12), (.20, .25), (.50, .10), (.95, .22), (1.0, 1.2), (-1., 1.2)], F); G2 = np.array([(-.75, -.05), (-.35, -.22), (.02, -.14), (.30, -.30), (.70, -.18), (.9, -.9), (.3, -1.3), (-.5, -1.25)], F); G3 = np.array([(.10, .30), (.42, .34), (.55, .05), (.38, -.12), (.12, -.02)], F); mir = lambda q: q * np.array([-1, 1], F)
BREAK = [(G0, 1), (mir(G3), 1), (G2, 0), (mir(G0), 1), (G1, 1), (G3 * 1.35 + np.array([.0, -.05], F), 1), (mir(G2) * .9, 0)]; EMBERS = []
x = np.linspace(-1.2, 1.2, 116, dtype=F); y = np.linspace(-1.24, 1.26, 122, dtype=F); FX, FZ = np.meshgrid(x, y); R0 = relief(FX, FZ); print("EYE holes in the face", int(np.isnan(R0).sum())); R0 = np.where(np.isfinite(R0), R0, -.35)
for k, i in enumerate(FACES):
    o, nn = C[i], nor[i]; tg = np.array([nn[1], -nn[0]]); r = R0 * SZ * .80; Gk, hot = BREAK[k]; jx = FX + .03 * vn(FX * 4 + k, FZ * 4, 90) + .012 * vn(FX * 13, FZ * 13, 91); pd = poly_d(jx, FZ + .03 * vn(FX * 4, FZ * 4 + k, 92), Gk); ins = st(.0, -.03, pd) * (R0 > -.3); r = r - ins * (.20 + .85 * st(-.02, -.22, pd)) - .09 * fbm(FX * 5, FZ * 5, 93, 3) * (pd < -.05); zz = FZ * SZ + ZC; dist = LEAN * zz + .72 - r
    PT = lambda dd_: np.stack([o[0] + tg[0] * FX * SZ + nn[0] * dd_, o[1] + tg[1] * FX * SZ + nn[1] * dd_, zz], -1); UVF = np.stack([(FX + 1.2) / 2.4, (FZ + 1.28) / 2.58], -1); sheet(f"face_{k}", "face", PT(dist), UVF, corner(R0, np.maximum) > -.3)
    if hot: sheet(f"ember_{k}", "ember", PT(dist - .03 - .05 * st(-.05, -.2, pd)), np.stack([FX, FZ], -1) * .8 + k * .31, (corner(pd, np.maximum) < -.055) & (corner(R0, np.minimum) > -.3)); m_ = pd < -.06; EMBERS.append([float(o[0] + tg[0] * FX[m_].mean() * SZ - nn[0] * .9), float(o[1] + tg[1] * FX[m_].mean() * SZ - nn[1] * .9), float(max(1.2, FZ[m_].mean() * SZ + ZC))])
# ---- small things. A bag of points; every bag becomes one model
class Bag:
    def __init__(s): s.P, s.N, s.U, s.F, s.T, s.n = [], [], [], [], [], 0
    def add(s, P, UV, f, N_=None, T_=None):
        P = np.asarray(P, float)
        if N_ is None: a, b, c = (P[f[:, i]] for i in range(3)); m = np.cross(b - a, c - a); N_ = np.zeros_like(P); [np.add.at(N_, f[:, i], m) for i in range(3)]; N_ /= np.linalg.norm(N_, axis=1)[:, None] + 1e-12
        if T_ is None: T_ = np.cross(np.array([.13, .21, .97]), N_)
        s.P.append(P); s.N.append(N_); s.U.append(UV); s.F.append(f + s.n); s.T.append(T_); s.n += len(P)
    def make(s, name, mat, at=(0, 0)): P = np.concatenate(s.P); model(name, mat, P - [at[0], at[1], 0], np.concatenate(s.N), np.concatenate(s.U), np.concatenate(s.F), np.concatenate(s.T))
def ico(k):
    t = (1 + 5 ** .5) / 2; v = [(-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0), (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t), (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1)]; v = [np.array(p) / np.linalg.norm(p) for p in v]; fs = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
    for _ in range(k):
        c = {}; nf = []
        def md(a, b):
            q = (min(a, b), max(a, b))
            if q not in c: p = v[a] + v[b]; c[q] = len(v); v.append(p / np.linalg.norm(p))
            return c[q]
        for a, b, d in fs: x, y, z = md(a, b), md(b, d), md(d, a); nf += [(a, x, z), (b, y, x), (d, z, y), (x, y, z)]
        fs = nf
    return np.array(v), np.array(fs)
ICO = [ico(1), ico(2), ico(3)]
def rock_(bag, at, size, q, lod):      # a ball cut by planes
    v, fa = ICO[lod]; pn = q.normal(0, 1, (13, 3)); pn /= np.linalg.norm(pn, axis=1)[:, None]; pd_ = q.uniform(.55, .95, 13); r = np.min(np.where(v @ pn.T > .05, pd_ / np.maximum(v @ pn.T, .05), 9), 1); r = np.minimum(r, 1.25); p = v * r[:, None] * q.uniform(.7, 1.25, 3) * size; a = q.uniform(0, 6.28); c, s = math.cos(a), math.sin(a); p = p @ np.array([[c, s, 0], [-s, c, 0], [0, 0, 1]]) + at; bag.add(p, np.stack([p[:, 0] + .4 * p[:, 2], p[:, 1] + .6 * p[:, 2]], 1) / 1.6 + q.random(2), fa)
def tube(bag, pts, rad, sides=8, rep=(1, 1.), rough=0., seed=0):
    pts = np.asarray(pts, float); rad = np.asarray(rad, float); k = len(pts); t = np.gradient(pts, axis=0); t /= np.linalg.norm(t, axis=1)[:, None] + 1e-9; up_ = np.array([.31, .17, .93]); a = np.cross(t, up_); a /= np.linalg.norm(a, axis=1)[:, None] + 1e-9; b = np.cross(t, a); an = np.linspace(0, 2 * np.pi, sides + 1); ln = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]
    rr = rad[:, None] * (1 + rough * vn(np.cos(an)[None] * 1.7 + ln[:, None] * 2.1 + seed, np.sin(an)[None] * 1.7 + seed, 88)); d_ = np.cos(an)[None, :, None] * a[:, None] + np.sin(an)[None, :, None] * b[:, None]; P_ = pts[:, None] + d_ * rr[..., None]; UV = np.stack(np.broadcast_arrays(an[None] / 2 / np.pi * rep[0], ln[:, None] * rep[1]), -1); f_ = quads(k, sides + 1); N_ = d_.reshape(-1, 3)
    A_ = P_.reshape(-1, 3); m_ = np.cross(A_[f_[:, 1]] - A_[f_[:, 0]], A_[f_[:, 2]] - A_[f_[:, 0]]); f_ = f_[:, ::-1] if (m_ * N_[f_[:, 0]]).sum() < 0 else f_; bag.add(A_, UV.reshape(-1, 2), f_, N_, np.repeat(t, sides + 1, 0))
rng = np.random.default_rng(7)
for k in range(7):
    b = Bag(); q = np.random.default_rng(100 + k)
    for j in range(24): a = q.uniform(0, 6.28); r = 1.25 * q.random() ** .7; z = .05 + .40 * q.random() ** (3.2 if j else .3); rock_(b, (r * math.cos(a), r * math.sin(a), z * .30 + .06), z, q, 2 if z > .28 else 1 if z > .11 else 0)
    b.make(f"rubble_{k}", "stone")
for k in range(4):      # candles: wax and flames
    w_, f_ = Bag(), Bag(); q = np.random.default_rng(200 + k)
    for j in range(6 + k): a = q.uniform(0, 6.28); r = .55 * q.random() ** .6; h = q.uniform(.10, .42); c = np.array([r * math.cos(a), r * math.sin(a)]); R_ = q.uniform(.045, .075); ln_ = q.uniform(-.03, .03, 2); lv = np.array([0, .03, .06, h * .5, h * .9, h, h - .015]); tube(w_, [(c[0] + ln_[0] * v / h, c[1] + ln_[1] * v / h, v + .05) for v in np.maximum.accumulate(lv + np.arange(7) * 1e-4)], R_ * np.array([2.1, 1.5, 1.1, 1, .98, .9, .1]), 9, (1, 1 / (h + .02) * .97)); p0 = np.array([c[0] + ln_[0], c[1] + ln_[1], h + .06]); (tube(f_, [p0 + (0, 0, v) for v in (0, .025, .055, .10, .16)], [.004, .020, .024, .013, .001], 7, (1, 6.)) if q.random() < .85 else None)
    w_.make(f"candle_{k}", "wax"); f_.make(f"flame_{k}", "flame")
b, f_ = Bag(), Bag(); arc = [(0, 0, 0), (.03, .02, .8), (-.02, 0, 1.6), (.02, 0, 2.15), (.16, 0, 2.42), (.38, 0, 2.46), (.52, 0, 2.34)]; tube(b, arc, [.05, .042, .036, .032, .028, .024, .018], 7, (1, 1), .3); tube(b, [(.52, 0, 2.34), (.52, 0, 2.08)], [.010, .010], 5)      # a lantern: a crooked iron with a small cage
for a in np.linspace(0, 6.28, 7)[:-1]: c, s = math.cos(a), math.sin(a); tube(b, [(.52 + .03 * c, .03 * s, 2.10), (.52 + .15 * c, .15 * s, 2.0), (.52 + .16 * c, .16 * s, 1.72), (.52 + .06 * c, .06 * s, 1.60)], [.012] * 4, 5)
tube(b, [(.52, 0, 2.12), (.52, 0, 2.02), (.52, 0, 2.0)], [.02, .17, .02], 9); tube(b, [(.52, 0, 1.58), (.52, 0, 1.62), (.52, 0, 1.64)], [.05, .13, .02], 9); tube(f_, [(.52, 0, v) for v in (1.66, 1.71, 1.78, 1.86, 1.97)], [.01, .055, .065, .035, .002], 8, (1, 3.2)); b.make("lantern", "iron"); f_.make("lantern_fire", "flame")
def wander(p, d_, k, step, q, pull=(0, 0, 0), jit=.35):
    o = [np.array(p, float)]; d_ = np.array(d_, float)
    for _ in range(k): d_ = d_ + q.normal(0, jit, 3) + np.array(pull); d_ /= np.linalg.norm(d_); o.append(o[-1] + d_ * step)
    return np.array(o)
def smooth(p, r=3): x = np.linspace(0, len(p) - 1, (len(p) - 1) * r + 1); p = np.stack([np.interp(x, np.arange(len(p)), p[:, i]) for i in range(3)], 1); return np.stack([np.convolve(np.pad(p[:, i], 2, mode="edge"), np.ones(5) / 5, "valid") for i in range(3)], 1)
def roots(name, i, q, reach=2.4):      # dead roots over the edge of the cliff, down its front and out over the ground
    b = Bag(); o, nn = C[i], nor[i]; tg = np.array([nn[1], -nn[0]]); h = H[i]; put = lambda p: np.stack([o[0] + tg[0] * p[:, 0] + nn[0] * p[:, 1], o[1] + tg[1] * p[:, 0] + nn[1] * p[:, 1], p[:, 2]], 1)
    for j in range(q.integers(3, 6)):
        x = q.uniform(-1.3, 1.3); p = [(x + q.normal(0, .3), LEAN * h + 1.6, h + .1), (x, LEAN * h + .1, h + .05)]
        for v in np.linspace(.86, .06, 7): x += q.normal(0, .28); p.append((x, LEAN * h * v - .15 + q.uniform(-.22, .06), h * v))
        dx = q.normal(0, .5)
        for v in range(1, 6): x += dx * .4 + q.normal(0, .15); p.append((x, -.15 - reach * v / 5 * q.uniform(.7, 1.1), .10 + .05 * q.random()))
        p = smooth(np.array(p, float), 4); r0 = q.uniform(.07, .17); rad = r0 * np.linspace(1.15, .14, len(p)); tube(b, put(p), rad, 7, (2, 1.1), .5, j * 3.)
        for _ in range(4): s0 = q.integers(len(p) // 3, len(p) - 3); t_ = smooth(wander(p[s0], (q.normal(), -.5, -.2), 7, .17, q, (0, 0, -.12)), 2); t_[:, 2] = np.maximum(t_[:, 2], .08); tube(b, put(t_), rad[s0] * np.linspace(.6, .08, len(t_)), 5, (1, 1.4), .3, s0)
    c = cells(*(o - nn * .3)); at = metres(*c); b.make(name, "root", at); stand(name, *at)
def tree(name, x, y, h, q):      # a dead tree
    b = Bag(); at = metres(*cells(x, y)); z0 = max(float(top_z(np.array([at[0]]), np.array([at[1]]))[0]) if samp(sd, *at) > 1 else .05, .05) - .2
    def limb(p, d_, ln, r, lv):
        a = smooth(wander(p, d_, 7, ln / 7, q, (0, 0, .04), .24), 2); tube(b, a, r * np.linspace(1, .45 if lv else .1, len(a)), 7 if r > .05 else 5, (2, 1.1), .45, r * 90)
        if lv:
            for _ in range(q.integers(2, 5)): s0 = q.integers(len(a) // 2, len(a)); limb(a[s0], (a[-1] - a[0]) / ln + q.normal(0, .75, 3), ln * q.uniform(.45, .75), r * .55, lv - 1)
    limb((at[0], at[1], z0), (q.normal(0, .15), q.normal(0, .1), 1), h * .5, .05 * h, 3); b.make(name, "root", at); stand(name, *at)
def ribs(name, i, q, inn, size):      # what is left of something large
    b = Bag(); at = metres(*cells(*(C[i] - nor[i] * inn))); a = math.atan2(T[i][1], T[i][0]) + q.normal(0, .35); ax, sx = np.array([math.cos(a), math.sin(a), 0]), np.array([-math.sin(a), math.cos(a), 0]); sp = [np.array([at[0], at[1], 0]) + ax * v * size * .30 + sx * .06 * size * math.sin(v) + np.array([0, 0, .10 + .05 * math.cos(v * 1.3)]) for v in range(-4, 5)]; tube(b, smooth(np.array(sp), 3), .10 * size * np.interp(np.linspace(0, 1, 25), [0, .5, 1], [.5, 1, .4]), 8, (1, 1.2), .6, 3)
    for v in range(-3, 4):
        for sg in (-1, 1):
            if q.random() < .22: continue
            e = size * (1 - .07 * abs(v)) * q.uniform(.85, 1.05); brk = 1. if q.random() < .6 else q.uniform(.45, .8); th = np.linspace(-.15, 2.25 * brk, 13); p = np.stack([sp[v + 4] + sx * sg * (.62 * e * np.sin(u_)) + ax * (.12 * u_ * size) + np.array([0, 0, .55 * e * (1 - math.cos(u_)) * .95]) for u_ in th]); tube(b, p, .052 * size * np.linspace(1, .45, 13), 7, (1, 1.2), .35, v * 5 + sg)
    b.make(name, "bone", at); stand(name, *at)
where = lambda x, y: int(np.argmin(np.hypot(C[:, 0] - x, C[:, 1] - y))); LAMPS = []
def candles(x, y, k, light=True): stand(f"candle_{k}", x, y, rng.uniform(0, 6.28)); s = STAND[-1]; stand(f"flame_{k}", *s["at"], s["turn"]); (LAMPS.append([*s["at"], .95, "candle"]) if light else None)
def inn(i, a, b=0.): return C[i] - nor[i] * a + T[i] * b
for k, i in enumerate(FACES): candles(*inn(i, 1.0, -1.3), k % 4); candles(*inn(i, 1.35, 1.1), (k + 1) % 4, False); candles(*inn(i, .9, .1), (k + 2) % 4, False)
candles(*inn(NICHE8, 1.2, .2), 3); candles(*inn(NICHE8, 1.0, -1.5), 1, False)
for k, (a, b_, r) in enumerate(POCKETS): i = where(*(np.array(b_, float) + (np.array(b_, float) - a) * .3)); candles(*inn(i, 1.5, .5), k % 4); ribs(f"ribs_{k}", i, np.random.default_rng(300 + k), 1.7 if k % 2 else 2.2, (1.5, 2.0, 1.4, 2.2, 1.7, 1.5)[k])
for k, a in enumerate(np.arange(.35, 6.28, 6.28 / 8)): candles(COURT[0] + 11.6 * math.cos(a), COURT[1] + 11.6 * math.sin(a), k % 4, k % 2 == 0)
for k, p in enumerate(range(45, len(path) - 260, 185)):
    e = path[p]; tq = path[p + 5] - path[p - 5]; tq = tq / np.linalg.norm(tq); s = 1 if k % 2 else -1; i = where(*(e + s * 7 * np.array([-tq[1], tq[0]]))); x, y = inn(i, .85)
    stand("lantern", x, y); at = STAND[-1]["at"]; stand("lantern_fire", *at); LAMPS.append([at[0] + .5, at[1], 1.8, "lantern"])
taken = [np.array(s["at"]) for s in STAND if s["model"][:6] in ("candle", "lanter")] + [C[i] - nor[i] * .3 for i in FACES]
for k, s in enumerate(np.arange(0, S, 2.6)): i = int(s / S * n) % n; x, y = inn(i, rng.uniform(-.1, .75)); (stand(f"rubble_{k % 7}", x, y, rng.uniform(0, 6.28)) if min(np.hypot(*(q - (x, y))) for q in taken) > 1.7 else None)
for k in range(3):      # dry grass: bent blades, seen from both sides
    b = Bag(); q = np.random.default_rng(600 + k)
    for _ in range(46 + 8 * k): a, r0, ln_, w_ = q.uniform(0, 6.28), .22 * q.random() ** .7, q.uniform(.14, .42), q.uniform(.008, .016); d_ = np.array([math.cos(a), math.sin(a), 0]); o_ = np.array([-d_[1], d_[0], 0]); b0 = d_ * r0 + (0, 0, .03); bend = q.uniform(.3, 1.); mid = b0 + d_ * ln_ * .30 * bend + (0, 0, ln_ * .68); tip = b0 + d_ * ln_ * .85 * bend + (0, 0, ln_ * (1 - .42 * bend)); pts = np.array([b0 - o_ * w_, b0 + o_ * w_, mid - o_ * w_ * .8, mid + o_ * w_ * .8, tip]); f_ = np.array([(0, 1, 3), (0, 3, 2), (2, 3, 4)]); u_ = q.random(); uv = np.array([(u_, .02), (u_ + .06, .02), (u_, .6), (u_ + .06, .6), (u_ + .03, .98)]); up_ = np.tile(d_ * .35 + (0, 0, .94), (5, 1)); b.add(pts, uv, f_, up_, np.tile(o_, (5, 1))); b.add(pts, uv, f_[:, ::-1], up_, np.tile(o_, (5, 1)))
    b.make(f"grass_{k}", "grass")
q = np.random.default_rng(77); left = 330
while left:
    x, y = q.uniform(-8, 152), q.uniform(-36, 30); e = float(samp(sd, x, y))
    if e > -.1 or e < -14 or q.random() > (.9 if e > -2.2 else .10) * float(st(-.15, .3, vn(np.array([x * .35]), np.array([y * .35]), 78))[0]) or math.hypot(x - COURT[0], y - COURT[1]) < 7: continue
    stand(f"grass_{q.integers(3)}", x, y, q.uniform(0, 6.28)); left -= 1
k = 0
for s in np.arange(4, S, 7.5):
    i = int((s + rng.uniform(-2, 2)) / S * n) % n
    if H[i] > 3.2 and min(np.hypot(*(C[i] - C[j])) for j in FACES + [NICHE8]) > 3.6: roots(f"roots_{k}", i, np.random.default_rng(400 + k)); k += 1
for j, i in enumerate((FACES[0], FACES[3], FACES[5])): roots(f"roots_f{j}", (i + 14) % n, np.random.default_rng(450 + j), 3.)
for k, (x, y, h) in enumerate(((46, -32.2, 4.2), (72, 25., 4.6), (20.5, 7.8, 4.4), (90, -24.6, 3.8), (116, -11.8, 3.6), (68.5, -8.2, 3.8), (119, 17.5, 4.6), (149.5, 14, 4.6), (-5.5, 5.5, 4.2))): tree(f"tree_{k}", x, y, h, np.random.default_rng(500 + k))
for i, (x, y, z) in enumerate(EMBERS): LAMPS.append([x, y, z, "ember"])
LAMPS.append([*COURT, 7.5, "court"]); LAMPS.append([COURT[0], COURT[1], .8, "ember"]); [LAMPS.append([float(path[p][0]), float(path[p][1]) - 1, 8., "cold"]) for p in range(40, len(path) - 200, 170)]
for m_ in MATS: x, y = np.meshgrid([0., 1], [0., 1]); P_ = np.stack([x, y, 0 * x], -1); rd = lambda e: open(f"{TEX}/{m_}_{e}.png", "rb").read(); glb("master_" + m_, [(m_, P_.reshape(-1, 3), np.tile([0, 0, 1.], (4, 1)), np.stack([x, y], -1).reshape(-1, 2), np.array([[0, 1, 3], [0, 3, 2]]), np.tile([1., 0, 0], (4, 1)))], [rd("c"), rd("n"), rd("mr")] + ([rd("e")] if m_ in GLOW else []))
json.dump({"tiles": TILES, "materials": MATS, "models": MODELS, "stand": STAND, "start": cells(0, 0), "waypoint": cells(-2.6, 2.4), "boss": cells(*COURT), "court": COURT, "centre": path[::10].round(2).tolist(), "lamps": LAMPS, "ring": C.round(3).tolist(), "origin": [CU, CV], "faces": [C[i].tolist() for i in FACES]}, open(OUT + "/road.json", "w"))
kinds = {}; [kinds.__setitem__(s["model"].split("_")[0], kinds.get(s["model"].split("_")[0], 0) + 1) for s in STAND]; print("EYE models", len(MODELS), "standing", len(STAND), kinds, "triangles", TRIS, "lamps", len(LAMPS), "edge", round(S), "m, tiles", TILES, flush=True)
