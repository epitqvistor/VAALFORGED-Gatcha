"""The hall of our own work: puts the light models and pictures of the sculpted hall (not in this repository) together into game pieces, then makes what moves (living.py).
usage: blender -b --factory-startup -P hall.py -- <reliquary.glb> <its maps dir> <bake dir> <rock pictures dir> <out dir>
The hall's origin is on the floor under the Cube, x to the right of the screen, y away from the camera, metres. Writes one .glb a piece, a master_ .glb with
the pictures of each material (all pieces share them) and hall.json: where the pieces stand, their lamps and what stops the player."""
import sys, os
HERE = os.path.dirname(os.path.abspath(__file__)); GLB, MAPS, BAKE, ROCK, OUT = sys.argv[sys.argv.index("--") + 1:][:5]
src = open(HERE + "/models.py", encoding="utf-8").read(); exec(compile(src[:src.index("T = lambda n:")], "models.py", "exec")); exec(compile(src[src.index("def mesh(name"):src.index("# ---- pieces: the game leaves out")], "models.py", "exec"))   # the helpers only
rng = np.random.default_rng(7); CELL = 2.5 / 23; HX, HY = json.load(open(HERE + "/layout.json"))["hall"]["cube"]
def metres(a, b): a -= 218.5; b -= 218.5; return HC.x + (a - b) / q2 * CELL - CX, HC.y + (a + b) / q2 * CELL - CY
def cells(x, y): x += CX - HC.x; y += CY - HC.y; return round(218.5 + (x + y) / q2 / CELL), round(218.5 + (y - x) / q2 / CELL)
q2 = math.sqrt(2); CX = CY = 0; CX, CY = metres(*cells(HX, HY))   # the Cube stands on a whole cell; everything is measured from there
half = lambda a: (a[::2, ::2] + a[1::2, ::2] + a[::2, 1::2] + a[1::2, 1::2]) / 4
def unit(n): n = n * 2 - 1; return n / np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-6) * .5 + .5
def pictured(name, c, n, rough, metal, glow=None):
    """the finished pictures of a material as they are; metal only partly, the hall has no sky to mirror"""
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; p = next(x for x in t.nodes if x.type == "BSDF_PRINCIPLED"); L = t.links.new
    if rough.shape[0] > 256: rough, metal = half(rough), half(metal)
    def tex(i): x = t.nodes.new("ShaderNodeTexImage"); x.image = i; return x.outputs[0]
    L(tex(picture(name + "_c", np.clip(c, 0, 1))), p.inputs["Base Color"]); sp = t.nodes.new("ShaderNodeSeparateColor"); L(tex(picture(name + "_mr", np.stack([np.ones_like(rough), np.clip(rough, .25, 1), (.35 if name in ("dais", "reliquary") else .18) * metal], 2), True)), sp.inputs[0]); L(sp.outputs[1], p.inputs["Roughness"]); L(sp.outputs[2], p.inputs["Metallic"])
    nm = t.nodes.new("ShaderNodeNormalMap"); L(tex(picture(name + "_n", unit(n), True)), nm.inputs["Color"]); L(nm.outputs[0], p.inputs["Normal"])
    if glow is not None: L(tex(picture(name + "_e", np.clip(glow, 0, 1))), p.inputs["Emission Color"]); p.inputs["Emission Strength"].default_value = 1
    return m
lin = lambda c: np.where(c < .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4); srgb = lambda c: np.where(c < .0031308, c * 12.92, 1.055 * np.maximum(c, 1e-6) ** (1 / 2.4) - .055)
GAIN = {"wall": 1.5, "dais": 1.45, "outer": 1.35, "fallen": 1.5, "hand": 1.0, "props": 1.25}
smooth_ = lambda x: np.clip((x - .2) / .6, 0, 1)
def filled(a, ok):   # what the bake missed, and the empty room between the pieces, takes the colour of its neighbours: from ever smaller copies of the picture
    if min(a.shape[:2]) < 4 or ok.all(): return np.where(ok[..., None], a, a.mean((0, 1)) if not ok.any() else a)
    k = ok[..., None].astype(np.float32); w = half(k); b = half(a * k) / np.maximum(w, 1e-6); b = filled(b, w[..., 0] > 0); return np.where(ok[..., None], a, b.repeat(2, 0).repeat(2, 1))
def baked(name, *sets):   # one picture, or two side by side
    def one_(s):
        rm = read(f"{BAKE}/tex/{s}_rm.png"); ok = rm[..., 0] > .02; big = ok.repeat(2, 0).repeat(2, 1); return filled(read(f"{BAKE}/tex/{s}_color.png"), big), filled(read(f"{BAKE}/tex/{s}_normal.png"), big), filled(rm, ok)
    P_ = [one_(s) for s in sets]; r = lambda k: np.concatenate([p[("color", "normal", "rm").index(k)] for p in P_], 1); rm = half(r("rm")); g = next(v for k, v in GAIN.items() if name.startswith(k)); gilt = smooth_(rm[..., 1:2].repeat(4, 0).repeat(4, 1)); c = srgb(np.clip(lin(r("color")) * g * (1 + gilt * np.array([-.42, -.50, -.60] if name == "dais" else [1.5, 1.35, 1.2], np.float32)), 0, 1)); n = r("normal"); inside = n[..., 2] < .45; n[inside] = 1 - n[inside]; print("PICTURE", name, "relief turned", round(float(inside.mean()), 3), c.shape, "mean", round(float(c[c.max(2) > .02].mean()), 3), flush=True)
    return pictured(name, c, half(n), rm[..., 0], rm[..., 1])
MATS = {"walla": baked("walla", "wall0", "wall1"), "wallb": baked("wallb", "wall2", "wall3")} | {n: baked(n, n) for n in ("dais", "outer", "fallen", "props")}
# the pictures go out once, each with a scrap of a model; the pieces only name them
for n, m in MATS.items(): out("master_" + n, mesh("q", [(0, 0, 0), (1, 0, 0), (1, 1, 0), (0, 1, 0)], [(0, 1, 2, 3)], lambda i, k: ((0, 0), (1, 0), (1, 1), (0, 1))[k], m))
FULL = MATS; [setattr(m, "name", "full_" + n) for n, m in FULL.items()]; MATS = {n: bpy.data.materials.new(n) for n in FULL}
for m in MATS.values(): m.use_nodes = True
def low(name):   # a light model out of its file
    with bpy.data.libraries.load(f"{BAKE}/low/{name}.blend") as (a, b): b.objects = [o for o in a.objects]
    o = b.objects[0]; S.collection.objects.link(o); o.name = name; return o
def dress(o, mat, uv=None):
    o.data.materials.clear(); o.data.materials.append(mat); o.data.polygons.foreach_set("material_index", [0] * len(o.data.polygons)); o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons)); l = o.data.uv_layers[0]; l.name = "UVMap"
    if uv: a = np.empty(len(l.data) * 2, np.float32); l.data.foreach_get("uv", a); a = a.reshape(-1, 2); l.data.foreach_set("uv", uv(a).astype(np.float32).ravel())
    return o
def twin(o, name): n = o.copy(); n.data = o.data.copy(); S.collection.objects.link(n); n.name = name; return n
def tidy(o):
    for a in [a.name for a in o.data.attributes if a.name in ("px", "part", "k")]: o.data.attributes.remove(o.data.attributes[a])
    return o
PIECES = []; BORDER = []
def put(name, o, x, y, **more):   # o stands in the hall's metres: its origin goes to x, y, on a whole cell
    a, b = cells(x, y); x, y = metres(a, b); tidy(o); out(name, o, (x, y, 0)); PIECES.append({"name": name, "cell": [a, b], "at": [round(x, 4), round(y, 4)], "mats": sorted({m.name for m in o.data.materials}), **more})
# ---- the wall: four bays made, seven stand. The right side is the left one mirrored, in another order
deg = math.radians; ANG = [-102, -68, -34, 0, 34, 68, 102]; FROM = [(0, 0), (1, 0), (2, 0), (3, 0), (1, 1), (0, 1), (2, 1)]; BAYS = [dress(low(f"wall{k}"), MATS["walla" if k < 2 else "wallb"], lambda a, k=k: np.stack([a[:, 0] / 2 + .5 * (k % 2), a[:, 1]], 1)) for k in range(4)]; STAND = {}
for j, (k, flip) in enumerate(FROM):
    o = twin(BAYS[k], f"bay_{j}"); a = deg(ANG[k])
    if flip: o.data.transform(Matrix.Diagonal((-1, 1, 1, 1))); o.data.flip_normals(); a = -a
    o.data.transform(Matrix.Rotation(a - deg(ANG[j]), 4, "Z")); STAND[j] = o   # angles run clockwise from straight up
# ---- the fire in the hollows: the light the sculpture gave, on a skin of its own a little above the stone. It goes to what moves
COALS = []; ATLAS = np.zeros((1024, 1024), np.float32); SPOT = {}
def coal_picture(i, name):   # cuts what glows out of a picture and gives its place
    g = lin(read(f"{BAKE}/tex/{name}_glow.png")).max(2) ** .55; h, w = g.shape; y, x = np.nonzero(g > .02); y0, y1, x0, x1 = max(0, y.min() - 6), min(h, y.max() + 6), max(0, x.min() - 6), min(w, x.max() + 6); a = g[y0:y1, x0:x1]; n = 508
    ix = np.linspace(0, a.shape[1] - 1.001, n); iy = np.linspace(0, a.shape[0] - 1.001, n); u, v = ix.astype(int), iy.astype(int); fx, fy = (ix - u)[None], (iy - v)[:, None]; a = (a[v][:, u] * (1 - fx) + a[v][:, u + 1] * fx) * (1 - fy) + (a[v + 1][:, u] * (1 - fx) + a[v + 1][:, u + 1] * fx) * fy
    ed = np.minimum(np.arange(n), np.arange(n)[::-1]); fade = np.clip(np.minimum(ed[None], ed[:, None]) / 10, 0, 1); r, c = divmod(i, 2); ATLAS[r * 512 + 2:r * 512 + 510, c * 512 + 2:c * 512 + 510] = a * fade; SPOT[name] = (x0 / w, 1 - y1 / h, x1 / w, 1 - y0 / h, c * .5 + 2 / 1024, .5 - r * .5 + 2 / 1024, n / 1024); print("COALS", name, a.max().round(2), flush=True)
for i, n in enumerate(("wall0", "wall1", "wall2", "fallen")): coal_picture(i, n)
def coal(o, name, un):   # the faces of a model that glow; un: from the model's picture back to the baked one
    x0, y0, x1, y1, ox, oy, sc = SPOT[name]; n = twin(o, "coal"); b = bmesh.new(); b.from_mesh(n.data); uv = b.loops.layers.uv.active; bad = []
    for f in b.faces:
        q = [un(l[uv].uv) for l in f.loops]
        if not all(x0 <= u <= x1 and y0 <= v <= y1 for u, v in q): bad.append(f); continue
        for l, (u, v) in zip(f.loops, q): l[uv].uv = (ox + (u - x0) / (x1 - x0) * sc, oy + (v - y0) / (y1 - y0) * sc)
    bmesh.ops.delete(b, geom=bad, context="FACES"); b.normal_update()
    for v in b.verts: v.co += v.normal * .015
    b.to_mesh(n.data); b.free(); COALS.append(n); return n
for j, (k, flip) in enumerate(FROM):
    if k < 3: coal(STAND[j], f"wall{k}", lambda q, k=k: ((q[0] - .5 * (k % 2)) * 2, q[1]))
FALL = dress(low("fallen"), MATS["fallen"]); b = bmesh.new(); b.from_mesh(FALL.data)
for v in b.verts:   # its hollow lies deeper than the floor around: lifted just over it, or the floor would cover the fire
    if not v.is_boundary: v.co.z = max(v.co.z, .045)
b.to_mesh(FALL.data); b.free(); coal(FALL, "fallen", lambda q: q)
def ember_(k, flip, a):   # a light just over the fire of a hollow; the wall leans back, so its place follows from where the fire is in the picture
    x0, y0, x1, y1 = SPOT[f"wall{k}"][:4]; u = (x0 + x1) / 2 - .5; Z = (y0 + y1) / 2 * 5.5 - .1; t = a + (-u if flip else u) * deg(34); L = deg(27); h = .95; d = 7.7 + Z * math.sin(L) - h * math.cos(L); return [d * math.sin(t), d * math.cos(t), Z * math.cos(L) + h * math.sin(L), "niche"]
for j, o in STAND.items():
    a = deg(ANG[j]); r = lambda d, t: [d * math.sin(t), d * math.cos(t)]; tris = []
    for i in range(4):
        p, q = (a + deg(17) * (i / 2 - 1), a + deg(17) * ((i + 1) / 2 - 1)); tris += [[r(6.95, p), r(9.6, p), r(6.95, q)], [r(6.95, q), r(9.6, p), r(9.6, q)]]
    s = 1 if ANG[j] > 0 else -1; put(f"bay_{j}", o, 8.3 * math.sin(a), 8.3 * math.cos(a), tris=tris, lamps=[ember_(k, flip, a)] if ANG[j] else [[0, 7.4, 2.6, "behind"]])
put("fallen", FALL, -3.75, -5.35, circles=[[-3.75, -5.35, 1.75, 0]], lamps=[[-3.6, -4.2, .85, "niche"]])
# ---- the floor
D = dress(low("dais"), MATS["dais"]); D.data.update(); at_ = D.data.attributes.new("nrm", "FLOAT_VECTOR", "POINT"); at_.data.foreach_set("vector", np.array([v.normal[:] for v in D.data.vertices], np.float32).ravel())
for i, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):   # in four, each with its middle near: a model whose origin is far off the screen is not drawn
    o = twin(D, f"dais_{i}"); b = bmesh.new(); b.from_mesh(o.data)
    for n in ((sx, 0, 0), (0, sy, 0)): bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=(0, 0, 0), plane_no=n, clear_inner=True)
    b.to_mesh(o.data); b.free(); N = np.empty(len(o.data.vertices) * 3, np.float32); o.data.attributes["nrm"].data.foreach_get("vector", N); o.data.normals_split_custom_set_from_vertices(N.reshape(-1, 3)); o.data.attributes.remove(o.data.attributes["nrm"]); put(f"dais_{i}", o, sx * 1.9, sy * 1.9)
bpy.data.objects.remove(D); RQ = 9.3
def rim(t):   # how far the floor goes: behind it runs under the wall, towards the camera it has broken off
    x, y = 8.75 * math.sin(t), 8.75 * math.cos(t); n = mn.noise(Vector((x * .55, y * .55, 3))) * .75 + mn.noise(Vector((x * 1.9, y * 1.9, 5))) * .30 + .10 * round(mn.noise(Vector((x * 2.6, y * 2.6, 7))) * 4)
    return 9.25 if math.cos(t) > -.25 else min(9.25, max(8.05, 8.65 + n))
def mound(r, t): q = min(1, max(0, (r + .5 * mn.noise(Vector((r * math.sin(t) * .6, r * math.cos(t) * .6, 9))) - 6.7) / 1.7)); return .02 + .42 * q * q * (3 - 2 * q) * min(1, max(0, (math.cos(t) + .62) / .3))
NS = 10
for k in range(8):   # eight parts; the picture is a quarter of the floor and joins itself
    v, f = [], []; RS = [3.95, 4.8, 5.8, 6.7, 7.1, 7.5, 7.9, 8.3, 99]
    for i in range(NS + 1):
        t = (k + i / NS) * math.pi / 4
        for r in RS: r = min(r, rim(t)) if r != 99 else rim(t); v.append((r * math.sin(t), r * math.cos(t), mound(r, t)))
    m = len(RS); f = [(i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j) for i in range(NS) for j in range(m - 1) if min(math.dist(v[i * m + j][:2], v[i * m + j + 1][:2]), 1) + min(math.dist(v[(i + 1) * m + j][:2], v[(i + 1) * m + j + 1][:2]), 1) > .001]; quarter = (k // 2) * math.pi / 2; c, s = math.cos(quarter), math.sin(quarter)
    o = mesh("floor", v, f, lambda i, q: ((v[f[i][q]][0] * c - v[f[i][q]][1] * s) / RQ, (v[f[i][q]][0] * s + v[f[i][q]][1] * c) / RQ), MATS["outer"], True)
    b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.dissolve_degenerate(b, edges=b.edges[:], dist=.002); b.normal_update()
    if sum(x.normal.z for x in b.faces) < 0: bmesh.ops.reverse_faces(b, faces=b.faces[:])
    b.to_mesh(o.data); b.free(); a = (k + .5) * math.pi / 4; stop = []; pt = lambda r, t: [r * math.sin(t), r * math.cos(t)]
    for i in range(0, NS, 2):   # the player stops a step before the broken edge
        t, u = (k + i / NS) * math.pi / 4, (k + (i + 2) / NS) * math.pi / 4; e_ = min(rim(t + (u - t) * w) for w in (0, .5, 1)) - .45
        if math.cos((t + u) / 2) < -.40: stop += [[pt(e_, t), pt(11, t), pt(e_, u)], [pt(e_, u), pt(11, t), pt(11, u)]]
    put(f"floor_{k}", o, 6.2 * math.sin(a), 6.2 * math.cos(a), tris=stop, lamps={4: [[2.9, -3.1, 1.0, "candle"], [-1.0, -4.2, 5.4, "key"]], 1: [[7.0, 1.5, 6.5, "cold"]], 6: [[-7.0, 1.0, 6.5, "cold"]]}.get(k, []))
# ---- everything else shares one picture: the library is taken apart by its parts
LIB = {}; L_ = low("props"); names = [n.split(".")[0] for n in json.load(open(BAKE + "/low/props.json"))]; part = np.empty(len(L_.data.polygons), np.int32); L_.data.attributes["part"].data.foreach_get("value", part); dress(L_, MATS["props"])
HOME = {**{f"rock{n}": (20 + n, 0, 0) for n in range(7)}, **{f"mask{n}": (20 + n, 2, 0) for n in range(5)}, **{f"candle{n}": (20 + n, 4, 0) for n in range(4)}, "link": (20, 6, 0), "bead": (20, 8, 0), "cliff": (20, 10, 0)}
for j, n in enumerate(names):
    o = twin(L_, n); b = bmesh.new(); b.from_mesh(o.data); b.faces.ensure_lookup_table(); bmesh.ops.delete(b, geom=[b.faces[i] for i in np.nonzero(part != j)[0]], context="FACES"); b.to_mesh(o.data); b.free(); o.data.transform(Matrix.Translation(-Vector(HOME.get(n, (0, 0, 0))))); LIB[n] = tidy(o)
bpy.data.objects.remove(L_); print("LIBRARY", {n: len(o.data.polygons) for n, o in LIB.items()}, flush=True)
def one(n, M): o = twin(LIB[n], n + "_i"); o.data.transform(M); (o.data.flip_normals() if M.determinant() < 0 else None); return o
TM = lambda *p: Matrix.Translation(p)
UV4 = ((0, 0), (1, 0), (1, 1), (0, 1))
# the ring on its two posts, and the chains from it to the hands
TL = deg(-9); RC = Vector((0, 4.75, 2.45)); onring = lambda t, r, y: RC + Matrix.Rotation(TL, 3, "X") @ Vector((r * math.sin(t), y, r * math.cos(t))); GX, GY = metres(*cells(0, 4.75)); shift = TM(GX, GY - 4.75, 0)
from mathutils import Euler
BEADS = [one("bead", shift @ TM(*onring(2 * math.pi * a / 76, 1.905, -.185))) for a in range(76) if a % 19 != 7] + [one("bead", shift @ TM(*onring(2 * math.pi * a / 24 + .05, 2.20, -.15)) @ Matrix.Scale(.9, 4)) for a in range(24)]
gate_ = BEADS + [one("ring", shift), one("post", shift), one("post", shift @ Matrix.Diagonal((-1, 1, 1, 1)))]; keepring = join("ring", gate_); own = twin(keepring, "arena_ring"); own.data.transform(TM(-GX, -GY, 0)); own.data.materials[0] = FULL["props"]; chain = []
def bez(P, n):   # a smooth line through the points
    P = [Vector(p) for p in P]; P = [2 * P[0] - P[1]] + P + [2 * P[-1] - P[-2]]; o = []
    for i in range(1, len(P) - 2):
        for k in range(n): t = k / n; a, b, c, d = P[i - 1:i + 3]; o.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return o + [P[-2]]
for sx in (-1, 1):
    for t, ex in ((sx * .95, 1.72), (sx * 1.75, 2.12)):
        a, b = onring(t, 2.2, -.18), Vector((sx * (ex + .45), .60, 1.02)); mid = (a + b) / 2 + Vector((0, 0, -.42)); C = bez([a, (a + mid) / 2 + Vector((0, 0, -.10)), mid, (mid + b) / 2 + Vector((0, 0, -.10)), b], 40); d = np.r_[0, np.cumsum([(C[i + 1] - C[i]).length for i in range(len(C) - 1)])]; step = .128
        for i in range(int(d[-1] / step)):
            j = min(len(C) - 2, int(np.searchsorted(d, (i + .5) * step))); T_ = (C[j + 1] - C[j]).normalized(); R_ = T_.to_track_quat("Y", "Z").to_matrix().to_4x4(); chain.append(one("link", TM(*C[j]) @ R_ @ Matrix.Rotation(math.pi / 2 * (i % 2) + rng.uniform(-.25, .25), 4, "Y") @ Matrix.Scale(1.12, 4) @ TM(0, -.059, 0)))
frame = [[[-2.75, 4.35], [2.75, 4.35], [2.75, 5.35]], [[-2.75, 4.35], [2.75, 5.35], [-2.75, 5.35]]]
put("ring", keepring, 0, 4.75, tris=frame, circles=[[0, 0, 1.05, 1], [-1.75, .1, .75, 1], [1.75, .1, .75, 1], [-2.6, .5, .45, 1], [2.6, .5, .45, 1]], steps=True, lamps=[[.5, -3.0, 4.2, "near"], [0, -1.0, 1.3, "under"]]); put("chains", join("chains", chain), 0, 2.6)
# roots by side; the broken edge
R_ = LIB["roots"]; b = bmesh.new(); b.from_mesh(R_.data); b.faces.ensure_lookup_table(); seen, isl = set(), []
for f in b.faces:
    if f.index in seen: continue
    st_, g = [f], []; seen.add(f.index)
    while st_:
        x = st_.pop(); g.append(x.index)
        for e in x.edges:
            for y in e.link_faces:
                if y.index not in seen: seen.add(y.index); st_.append(y)
    isl.append((g, sum((b.faces[i].calc_center_median() for i in g), Vector()) / len(g)))
side = {}; [side.setdefault(min(3, max(0, int((c.x + 8) / 4))), []).extend(g) for g, c in isl]; b.free()
for i, g in side.items():
    o = twin(R_, f"roots_{i}"); b = bmesh.new(); b.from_mesh(o.data); b.faces.ensure_lookup_table(); g = set(g); bmesh.ops.delete(b, geom=[f for f in b.faces if f.index not in g], context="FACES"); b.to_mesh(o.data); b.free(); c = np.mean([v.co[:2] for v in o.data.vertices], 0); put(f"roots_{i}", o, float(c[0]), float(c[1]))
edge = [t for t in np.linspace(deg(98), deg(262), 700)]; line = [Vector((rim(t) * math.sin(t), rim(t) * math.cos(t), 0)) for t in edge]; line = [sum(line[max(0, i - 9):i + 10], Vector()) / len(line[max(0, i - 9):i + 10]) for i in range(len(line))]; d = np.r_[0, np.cumsum([(line[i + 1] - line[i]).length for i in range(len(line) - 1)])]; n = round(d[-1] / 3.2)
for i in range(n):
    o = one("cliff", Matrix.Identity(4)); w = d[-1] / n
    for v in o.data.vertices: j = min(len(line) - 2, max(0, int(np.searchsorted(d, (i + min(1, max(0, v.co.x / 3.2))) * w)))); T_ = (line[j + 1] - line[j]).normalized(); q = Vector((T_.y, -T_.x, 0)); q = q if q.dot(line[j]) > 0 else -q; v.co = line[j] + q * (-v.co.y - .10) + Vector((0, 0, v.co.z))
    o.data.update(); m_ = line[min(len(line) - 1, int(np.searchsorted(d, (i + .5) * w)))]
    if np.mean([f.normal.dot(m_.normalized()) for f in o.data.polygons]) < 0: o.data.flip_normals()
    put(f"cliff_{i}", o, m_.x, m_.y)
# ---- what the pilgrims left: masks, candles and stones, in heaps of a few metres
g = np.random.default_rng(77); FA = (-3.75, -5.35); HEAP = [[] for _ in range(14)]; SPOTS = [(6 * math.sin(k * math.pi / 6 - 2.09), 6 * math.cos(k * math.pi / 6 - 2.09)) for k in range(9)] + [(0, 3.2), (-2.6, -2.6), (2.7, -2.5), (2.8, -6.6), (-3.75, -5.35)]; FLAMES = []
def heap(o, x, y): HEAP[min(range(14), key=lambda i: math.hypot(SPOTS[i][0] - x, SPOTS[i][1] - y))].append(o)
def ground_(x, y): r = math.hypot(x, y); return .703 if r < 2.6 else .469 if r < 3.2 else .234 if r < 4. else mound(r, math.atan2(x, y))
CL = [(3.6 * math.sin(a), 3.6 * math.cos(a), n, .20, .10) for a, n in ((-2.25, 6), (2.35, 7), (-1.0, 4), (1.15, 4))] + [(6.1 * math.sin(a), 6.1 * math.cos(a), n, .42, .20) for a, n in ((-1.78, 8), (-1.18, 9), (-.62, 9), (.60, 9), (1.2, 9), (1.8, 8))] + [(FA[0] + .45, FA[1] + 1.35, 7, .40, .18), (FA[0] + 2.75, FA[1] - .4, 7, .25, .3), (FA[0] - 2.2, FA[1] + 2.0, 6, .25, .3)]
for ci, (cx, cy, n, sx, sy) in enumerate(CL):
    for _ in range(n):
        x, y = cx + g.normal(0, sx), cy + g.normal(0, sy); k = int(g.integers(0, 4)); s = g.uniform(.85, 1.2); h = (.30, .20, .12, .07)[k] * s; z = ground_(x, y) - .015 + (-.10 if ci == 10 else 0); heap(one(f"candle{k}", TM(x, y, z) @ Matrix.Rotation(g.uniform(0, 6.3), 4, "Z") @ Matrix.Scale(s, 4)), x, y)
        if g.random() < .76: FLAMES.append((ci, x, y, z + h + .005))
def mask(x, y, e): k = int(g.integers(0, 5)); heap(one(f"mask{k}", TM(x, y, ground_(x, y) + .035) @ e.to_matrix().to_4x4() @ Matrix.Scale(g.uniform(.8, 1.2), 4)), x, y)
for a in ANG:
    for _ in range(6 if a else 0): t = deg(a) + g.normal(0, .17); d_ = 6.5 - abs(g.normal(0, .28)); mask(d_ * math.sin(t), d_ * math.cos(t), Euler((g.uniform(.1, .8), g.uniform(-.4, .4), -t + g.normal(0, .5))))
for _ in range(9): t = g.uniform(-.6, 2.4); mask(FA[0] + 2.55 * math.cos(t), FA[1] + 2.75 * math.sin(t), Euler((g.uniform(-.2, .5), g.uniform(-.4, .4), g.uniform(0, 6.3))))
for i in range(820):
    if g.random() < .66: t = g.uniform(-2.05, 2.05); d_ = 7.3 - abs(g.normal(0, .6))
    else: t = g.uniform(2.0, 4.3); d_ = 7.9 - abs(g.normal(0, 1.2))
    x, y = d_ * math.sin(t), d_ * math.cos(t); z = min(.05 + .40 * g.random() ** 5, .36)
    if d_ < 5.2 or math.hypot(x - FA[0], y - FA[1]) < 2.6 or (abs(x - 1.5) < 1.5 and -7.6 < y < -4.6 and z > .10): continue
    heap(one(f"rock{int(g.integers(0, 7))}", TM(x, y, ground_(x, y) + z * .18) @ Euler(tuple(g.uniform(0, 6.3, 3))).to_matrix().to_4x4() @ Matrix.Scale(z / .30, 4)), x, y)
for i, h in enumerate(HEAP):
    if h: put(f"heap_{i}", join("heap", h), *SPOTS[i])
json.dump({"middle": [CX, CY], "cube": list(cells(0, 0)), "gate": list(cells(0, 4.75)), "materials": [m for m in MATS], "pieces": PIECES}, open(OUT + "/hall.json", "w"), indent=0)
print("PIECES", len(PIECES), flush=True)
# ---- the Cube's own pictures: its relief at half the size, which is still finer than the screen shows it
rc, rn = read(ROCK + "/rock_c.png"), read(ROCK + "/rock_n.png"); rc, rn = shrink(rc, 512), shrink(rn, 512); lv = rc.mean(2); BLACK = pictured("black", rc * .75, rn, half(np.clip(.72 + (lv.mean() - lv) * .5, .2, 1)), np.zeros((256, 256), np.float32))
c = read(MAPS + "/albedo.png"); g_ = lin(rc).mean(2); g_ = np.tile((g_ - g_.mean()) / g_.std(), (2, 2)).repeat(2, 0).repeat(2, 1); g_ = sum(np.roll(g_, (i, j), (0, 1)) for i in (0, 1) for j in (0, 1)) / 4   # centuries of grime over it, as in the sculpture
c = srgb(lin(c) * np.clip(.50 + .17 * g_, .16, .95)[..., None] * np.array([1, .97, .92], np.float32)); lv = half(half(c)).mean(2); em = read(MAPS + "/ember.png")[..., :1] * np.array([1, .40, .10], np.float32); REL = pictured("reliquary", c, half(read(MAPS + "/normal.png")), np.clip(.42 + (lv.mean() - lv) * .5, .2, 1), half(half(read(MAPS + "/metal.png")))[..., 0], half(em)); HAND_ = baked("hand", "hand")
sys.path.insert(0, HERE); from glbtool import thin
exec(compile(open(HERE + "/living.py", encoding="utf-8").read(), "living.py", "exec")); print("DONE")
