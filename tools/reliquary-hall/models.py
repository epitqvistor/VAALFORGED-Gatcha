"""Light models of the hall for the game, from the scene of the login screen (hall.py).
usage: blender -b --factory-startup -P models.py -- <reliquary.glb> <maps dir> <hand dir> <texture dir> <out dir>
One .glb for each model. Units: 100 to a metre. The game's ground axes run up-right (x) and up-left (y) on the screen, and its
heights grow downwards, so every model is turned by 45 degrees and mirrored on the way out (see out())."""
import bpy, bmesh, sys, os, math, json, numpy as np   # living.py, run at the end, makes what moves
from mathutils import Vector, Matrix, noise as mn
from mathutils.bvhtree import BVHTree
GLB, MAPS, HAND, TX, OUT = sys.argv[sys.argv.index("--") + 1:][:5]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.preferences.addon_enable(module="io_scene_gltf2"); S = bpy.context.scene
C0 = Vector((5.6, 3.0, 3.4)); HC = Vector((2., 5., 0.)); R0 = 18.; NC = 18; H = 11.; rng = np.random.default_rng(4)
TMP = OUT + "/tex"; os.makedirs(TMP, exist_ok=True)
def picture(name, a, data=False):   # rows from the top, 0..1
    h, w = a.shape[:2]; i = bpy.data.images.new(name, w, h, alpha=False, is_data=data); q = np.ones((h, w, 4), np.float32); q[..., :3] = a[::-1] if a.ndim == 3 else a[::-1, :, None]
    i.pixels.foreach_set(q.ravel()); i.filepath_raw = f"{TMP}/{name}.png"; i.file_format = "PNG"; i.save(); return i
def read(path):
    i = bpy.data.images.load(path); i.colorspace_settings.name = "Non-Color"; w, h = i.size; a = np.empty(w * h * 4, np.float32); i.pixels.foreach_get(a); return a.reshape(h, w, 4)[::-1, :, :3].copy()
def shrink(a, n):
    while a.shape[0] > n: a = (a[::2, ::2] + a[1::2, ::2] + a[::2, 1::2] + a[1::2, 1::2]) / 4
    return a
def material(name, colour, normal=None, rough=.8, metal=0., glow=None, gain=1., sat=.3, tint=(1, 1, 1), size=1024):
    """colour, normal, metal and glow are pictures (arrays or files); what the login scene did with nodes is baked into them. The hall has no sky
    to mirror, where pure metal turns black, so the metal parts are only partly metal"""
    g = lambda x: shrink(read(x) if isinstance(x, str) else x, size)
    c = g(colour); lum = c.mean(2, keepdims=True); c = np.clip((lum + (c - lum) * sat) * gain ** (1 / 2.2) * np.array(tint), 0, 1)
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; p = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED"); L = t.links.new
    def tex(i): n = t.nodes.new("ShaderNodeTexImage"); n.image = i; return n.outputs[0]
    L(tex(picture(name + "_c", c)), p.inputs["Base Color"])
    n_ = c.shape[0]; mt = .35 * shrink(read(metal), size)[..., 0] if isinstance(metal, str) else np.full(c.shape[:2], metal); lv = c.mean(2); rg = np.clip(rough + (lv.mean() - lv) * .5, .2, 1)
    mr = picture(name + "_mr", shrink(np.stack([np.ones_like(rg), rg, mt], 2), max(8, n_ // 2)), True); sp = t.nodes.new("ShaderNodeSeparateColor"); L(tex(mr), sp.inputs[0]); L(sp.outputs[1], p.inputs["Roughness"]); L(sp.outputs[2], p.inputs["Metallic"])
    if normal is not None: nm = t.nodes.new("ShaderNodeNormalMap"); L(tex(picture(name + "_n", g(normal), True)), nm.inputs["Color"]); L(nm.outputs[0], p.inputs["Normal"])
    if glow is not None: L(tex(picture(name + "_e", g(glow))), p.inputs["Emission Color"]); p.inputs["Emission Strength"].default_value = 1
    return m
T = lambda n: f"{TX}/{n}.png"
FLOOR = material("floor", T("floor"), T("floor_n"), .75, gain=.95); STONE = material("stone", T("stone"), T("stone_n"), .85, gain=1.8); BLACK = material("black", T("stone"), T("stone_n"), .72, gain=.6)
BRICK = material("brick", T("brick"), T("brick_n"), .9, gain=.95); SKULL = material("skull", T("skull"), T("skull_n"), .8, gain=3.2)
BRONZE = material("bronze", T("stone"), T("stone_n"), .45, .4, gain=2.6, sat=.2, tint=(1, .72, .40)); IRON = material("iron", T("stone"), T("stone_n"), .55, .3, gain=1.1, tint=(1, .88, .76))
hot = np.zeros((8, 8, 3)); hot[:] = (1, .42, .10); RUNE = material("rune", hot, None, .6, glow=hot, sat=1, size=8)
em = read(MAPS + "/ember.png")[..., :1] * np.array([1, .40, .10]); REL = material("reliquary", MAPS + "/albedo.png", MAPS + "/normal.png", .42, MAPS + "/metal.png", glow=shrink(em, 1024), gain=1.7, sat=1, size=2048)
def skin():
    """the hand's two pictures are 512 dots wide: four times larger, made sharp again, with pores and creases of their own on top"""
    c = read(HAND + "/hd_hand_chopped_colour.png"); i = bpy.data.images.load(HAND + "/hd_hand_choppedns.png"); i.colorspace_settings.name = "Non-Color"; a = np.empty(512 * 512 * 4, np.float32); i.pixels.foreach_get(a); a = a.reshape(512, 512, 4)[::-1]
    def blur(x, n):
        for ax in (0, 1):
            for _ in range(n): x = (np.roll(x, 1, ax) + 2 * x + np.roll(x, -1, ax)) / 4
        return x
    big = lambda x: blur(x.repeat(4, 0).repeat(4, 1), 5); g = np.random.default_rng(11)
    def grain(n): x = blur(g.random((n, n)).astype(np.float32), 2); x = (x - x.mean()) / x.std(); return blur(x.repeat(2048 // n, 0).repeat(2048 // n, 1), max(1, 1024 // n))
    C = big(c); C = np.clip(C + 1.1 * (C - blur(C, 10)), 0, 1); lines = np.abs(grain(256)); lines = np.minimum(lines, 1); pore = grain(1024); h = .55 * lines + .16 * pore + .25 * grain(512)
    C = np.clip(C * (.86 + .16 * lines + .035 * pore)[..., None], 0, 1); x, y = big(a[..., 3]) * 2 - 1, big(a[..., 1]) * 2 - 1; d = .22
    x = 1.25 * (x - x.mean()) - d * (np.roll(h, -1, 1) - np.roll(h, 1, 1)); y = 1.25 * (y - y.mean()) + d * (np.roll(h, -1, 0) - np.roll(h, 1, 0)); l = np.sqrt(x * x + y * y + 1); return C, np.stack([x / l, y / l, 1 / l], 2) * .5 + .5
sc, sn = skin(); FLESH = material("hand", sc, sn, .58, gain=3., sat=.62, tint=(1, .95, .88), size=2048)
def mesh(name, v, f, uv, mat, smooth=False):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(x) for x in v], [], f); l = me.uv_layers.new(name="UVMap"); l.data.foreach_set("uv", np.array([uv(i, k) for i, q in enumerate(f) for k in range(len(q))], np.float32).ravel())
    me.materials.append(mat); me.polygons.foreach_set("use_smooth", [smooth] * len(f)); o = bpy.data.objects.new(name, me); S.collection.objects.link(o); return o
def lathe(name, prof, mat, n, size, a0=0., a1=2 * math.pi, at=(0, 0), fl=None, top=None, smooth=True, flat=False):
    """a turned profile (radius, height), listed so that the surface faces away from the solid; size: metres to one picture"""
    full = a1 - a0 > 6.28; k = n if full else n + 1; m = len(prof); v = []
    for i in range(k):
        a = a0 + (a1 - a0) * i / n
        for j, (r, z) in enumerate(prof):
            if fl: r = r - fl(a, z)
            if top and j >= m - top[0]: z = z + top[1](a, r, j)
            v.append((at[0] + r * math.cos(a), at[1] + r * math.sin(a), z))
    ln = np.concatenate([[0], np.cumsum([max(1e-4, math.dist(prof[j], prof[j + 1])) for j in range(m - 1)])]); R = max(r for r, _ in prof); rep = max(1, round((a1 - a0) * R / size)); f = [(i * m + j, ((i + 1) % k) * m + j, ((i + 1) % k) * m + j + 1, i * m + j + 1) for i in range(n) for j in range(m - 1)]
    def uv(q, c):
        i, j = divmod(q, m - 1)
        if flat or abs(prof[j][1] - prof[j + 1][1]) < .02: x = v[f[q][c]]; return x[0] / size, x[1] / size
        return (i + (c in (1, 2))) / n * rep, ln[j + (c in (2, 3))] / size
    return mesh(name, v, f, uv, mat, smooth)
def join(name, os_):
    bpy.ops.object.select_all(action="DESELECT")
    for o in os_: o.select_set(True)
    bpy.context.view_layer.objects.active = os_[0]; bpy.ops.object.join(); o = bpy.context.object; o.name = name; return o
def frozen(o, mat):   # an object as it stands now, its pose and place put into the points
    dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg); me = bpy.data.meshes.new_from_object(e, preserve_all_data_layers=True, depsgraph=dg); me.transform(e.matrix_world)
    if e.matrix_world.determinant() < 0: me.flip_normals()
    for x in list(me.attributes):
        if x.name in ("custom_normal",): me.attributes.remove(x)
    me.materials.clear(); me.materials.append(mat); me.polygons.foreach_set("material_index", [0] * len(me.polygons)); me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); n = bpy.data.objects.new(o.name + "_now", me); S.collection.objects.link(n); return n
def backs(name, me):
    """The game draws a face from its front only and its camera never turns: every face that this camera would see from behind gets a twin."""
    b = bmesh.new(); b.from_mesh(me); bmesh.ops.triangulate(b, faces=b.faces[:]); b.normal_update(); b.faces.ensure_lookup_table(); tree = BVHTree.FromBMesh(b); eyes = [Vector((x, -math.cos(p), math.sin(p))).normalized() for x, p in ((0, .87), (-.45, .8), (.45, .8), (0, .65))]; front = 0; back = set()
    for f in b.faces:
        c = f.calc_center_median()
        for e in eyes:
            d = f.normal.dot(e)
            if abs(d) < .03 or tree.ray_cast(c + e * .004, e)[0] is not None: continue
            if d > 0: front += 1
            else: back.add(f.index)
    print("BACKS", name, "faces", len(b.faces), "front", front, "back", len(back), flush=True)
    if back:
        g = bmesh.ops.duplicate(b, geom=[b.faces[i] for i in back]); bmesh.ops.reverse_faces(b, faces=[x for x in g["geom"] if isinstance(x, bmesh.types.BMFace)])
    b.to_mesh(me); b.free(); me.update()
def out(name, o, origin=(0, 0, 0)):
    backs(name, o.data)
    bpy.ops.object.select_all(action="DESELECT"); s = 100 / math.sqrt(2); me = o.data; me.transform(Matrix.Translation(-Vector(origin))); lo = [min(v.co[i] for v in me.vertices) for i in range(3)]; hi = [max(v.co[i] for v in me.vertices) for i in range(3)]
    me.transform(Matrix(((-s, s, 0, 0), (s, s, 0, 0), (0, 0, 100, 0), (0, 0, 0, 1)))); me.flip_normals(); b = bmesh.new(); b.from_mesh(me); bmesh.ops.triangulate(b, faces=b.faces[:]); b.to_mesh(me); b.free(); me.update(); o.select_set(True); bpy.context.view_layer.objects.active = o; o.name = me.name = name
    bpy.ops.export_scene.gltf(filepath=f"{OUT}/{name}.glb", export_format="GLB", use_selection=True, export_yup=True, export_animations=False, export_skins=False, export_morph=False, export_tangents=True)
    print("MODEL", name, "tris", sum(len(p.vertices) - 2 for p in me.polygons), "metres", [round(x, 2) for x in lo], [round(x, 2) for x in hi], flush=True)
# ---- pieces: the game leaves out a model whose origin is far off the screen, so everything large is cut up and every piece has its origin in its
# own middle. A piece stands on a whole cell of the room (250/23 units), which its points make up for: joints stay closed
CELL = 2.5 / 23; q2 = math.sqrt(2); PIECES = []
def cells(x, y): x -= HC.x; y -= HC.y; return round(218.5 + (x + y) / q2 / CELL), round(218.5 + (y - x) / q2 / CELL)
def metres(a, b): a -= 218.5; b -= 218.5; return HC.x + (a - b) / q2 * CELL, HC.y + (a + b) / q2 * CELL
def piece(name, o, x, y):   # o in the hall's own metres
    a, b = cells(x, y); x, y = metres(a, b); out(name, o, (x, y, 0)); PIECES.append([name, a, b, round(x, 4), round(y, 4)])
def moved(o, x, y): o.data.transform(Matrix.Translation((x, y, 0))); return o
# ---- floor: slabs of 32 cells each way on the screen's axes; those at the edge are cut round behind the wall
SL = 32 * q2 * CELL; RF = 22.3
def slab():
    n = 4; v = [((i / n - .5) * SL, (j / n - .5) * SL, .02) for j in range(n + 1) for i in range(n + 1)]; f = [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(n) for i in range(n)]
    return mesh("slab", v, f, lambda i, k: (v[f[i][k]][0] / SL + .5, v[f[i][k]][1] / SL + .5), FLOOR)
whole = []
for i in range(-5, 6):
    for j in range(-5, 6):
        a, b = 218 + 32 * (i + j), 218 + 32 * (j - i); x, y = metres(a, b); far = [math.hypot(x + u * SL / 2 - HC.x, y + w * SL / 2 - HC.y) for u in (-1, 1) for w in (-1, 1)]
        if max(far) <= RF: whole.append([a, b, x, y]); continue
        o = moved(slab(), x, y); m = bmesh.new(); m.from_mesh(o.data)
        for k in range(72):
            t = k / 72 * 2 * math.pi; n = Vector((math.cos(t), math.sin(t), 0)); bmesh.ops.bisect_plane(m, geom=m.verts[:] + m.edges[:] + m.faces[:], plane_co=HC + n * RF, plane_no=n, clear_outer=True)
        left = sum(q.calc_area() for q in m.faces); m.to_mesh(o.data); m.free()
        if left < .05: bpy.data.objects.remove(o); continue
        piece(f"floor_{len(PIECES):02d}", o, x, y)
out("floor", slab()); PIECES += [["floor", a, b, round(x, 4), round(y, 4)] for a, b, x, y in whole]
# ---- dais with its three steps, bronze edges and runes; origin on the ground under the Reliquary
U = .078125   # one height step of the game, in metres: the walking surface moves in these
rq = [[] for _ in range(8)]
for i in range(120):
    a = i / 120 * 6.283
    if rng.random() < .12: continue
    for _ in range(rng.integers(1, 4)):
        q = 5.2 + (rng.random() - .5) * .22; w, h = (.025, .13) if rng.random() < .6 else (.08, .022); c = Vector((q * math.cos(a), q * math.sin(a), 9 * U + .012)); t, u = Vector((-math.sin(a), math.cos(a), 0)) * w, Vector((math.cos(a), math.sin(a), 0)) * h; rq[int(a / 6.2832 * 8)] += [c - t - u, c + t - u, c + t + u, c - t + u]
UV4 = ((0, 0), (1, 0), (1, 1), (0, 1))
for k in range(8):   # eight sectors
    a0, a1 = k * math.pi / 4, (k + 1) * math.pi / 4; P = []
    for i, (r, z) in enumerate(((6.4, 4 * U), (5.6, 9 * U), (4.8, 13 * U))):
        i_ = (5.6, 4.8, .01)[i]; P.append(lathe("step", [(r + .02, z - .35), (r, z - .06), (r - .06, z), (i_, z)], BLACK, 9, 2.2, a0, a1, smooth=False)); P.append(lathe("trim", [(r + .02, z - .16), (r + .05, z - .13), (r + .05, z - .08), (r + .02, z - .05)], BRONZE, 9, 1.5, a0, a1, smooth=False))
    r_ = mesh("runes", rq[k], [(n, n + 1, n + 2, n + 3) for n in range(0, len(rq[k]), 4)], lambda i, k_: UV4[k_], RUNE); r_.data.update()
    if r_.data.polygons[0].normal.z < 0: r_.data.flip_normals()
    m = (a0 + a1) / 2; piece(f"dais_{k}", moved(join("dais", P + [r_]), C0.x, C0.y), C0.x + 4 * math.cos(m), C0.y + 4 * math.sin(m))
# ---- the toothed ring behind the Reliquary, with its posts; origin on the ground under its middle
ro, ri = 5.3, 4.55; up = Matrix.Rotation(math.pi / 2, 4, "X"); P = []   # made at the size of the login screen, then made smaller
o = lathe("ring", [(ri, -.35), (ro, -.35), (ro, .3), (ro - .06, .42), (ro - .2, .40), (ro - .3, .30), (ri + .3, .30), (ri + .22, .36), (ri + .1, .42), (ri, .3), (ri, -.35)], BRONZE, 72, 1.5, smooth=False); o.data.transform(up); P.append(o)
for i in range(28):
    if i in (4, 5, 17): continue
    a = i / 28 * 6.283; u, t, n = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a))), Vector((0, -1, 0)); z = Vector((0, 0, 0)); b = z + u * (ri + .05); e = z + u * (ri - 1.7 - .3 * (i % 2)); w = .47
    P.append(mesh("tooth", [b + t * w + n * .1, b + n * .34, b - t * w + n * .1, b - t * w - n * .2, b + t * w - n * .2, e + n * .05], [(0, 1, 5), (1, 2, 5), (2, 3, 5), (3, 4, 5), (4, 0, 5)], lambda i, k: ((0, 0), (.4, 0), (.2, 1))[k], IRON))
for o in P: o.data.transform(Matrix.Translation((0, 0, 3.55)) @ Matrix.Scale(.585, 4))
for s in (-1, 1): P.append(lathe("post", [(.42, .6), (.42, 1.3), (.30, 1.36), (.26, 2.0), (.36, 2.1), (.36, 2.36), (.01, 2.36)], BLACK, 6, 1.6, at=(s * 2.55, 0), smooth=False))
for o in P:   # faces look outwards, whatever order they were listed in
    if o.name.startswith("tooth"):
        b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.holes_fill(b, edges=b.edges[:]); bmesh.ops.recalc_face_normals(b, faces=b.faces[:]); b.to_mesh(o.data); b.free()
out("ring", join("ring", P))
# ---- columns: whole, broken, stump
def column(name, r, h, cut=None):
    top = cut or h; zs = np.linspace(1.05, top - (0 if cut else 1.5), 9); prof = [(r * 1.5, 0), (r * 1.5, .35), (r * 1.38, .4), (r * 1.42, .62), (r * 1.2, .78), (r * 1.05, .95)] + [(r * (1 - .13 * z / h), z) for z in zs]
    if cut: prof += [(r * .55, top - .25), (.01, top - .5)]
    else: prof += [(r * .98, h - 1.45), (r * .9, h - 1.3), (r * 1.1, h - .9), (r * 1.4, h - .55), (r * 1.55, h - .5), (r * 1.55, h), (.01, h)]
    fl = lambda a, z: .075 * r * (1 - abs(math.sin(a * 11)) ** .6) if 1.05 < z < h - 1.5 else 0
    tear = (3, lambda a, r_, j: (mn.noise(Vector((math.cos(a) * 1.3, math.sin(a) * 1.3, h + r_))) * 1.6 - .2) * (1 if r_ > .1 else 0)) if cut else None
    out(name, lathe(name, prof, STONE, 66, 3.2, fl=fl, top=tear))
column("column", .82, H); column("column_broken", .82, H, 6.2); column("column_stump", .82, H, 1.9)
# ---- the wall: high and torn at the back, a low stump on the camera's side; every second bay is a niche of skulls
P = []; RW = R0 + 2.4
def high(a): q = min(1, max(0, (.05 - math.sin(a)) / .55)); return 8.6 - 7.7 * q * q * (3 - 2 * q)   # falls towards the camera
for i in range(NC):
    P = []; a0, a1 = i / NC * 2 * math.pi, (i + 1) / NC * 2 * math.pi; am = (a0 + a1) / 2; base = high(am)
    def hgt(a): return max(.6, high(a) + (.3 + .14 * high(a)) * (mn.noise(Vector((math.cos(a) * 9, math.sin(a) * 9, 2))) + .5 * mn.noise(Vector((math.cos(a) * 31, math.sin(a) * 31, 7)))))
    n = 8
    def bay(rad, mat, size, b0, b1, low, high):
        v = []; f = []; w = []
        for k in range(n + 1):
            a = b0 + (b1 - b0) * k / n; t = high(a)
            for z in (low, low + (t - low) * .5, t): v.append((rad * math.cos(a), rad * math.sin(a), z)); w.append((a * rad / size, z / size))
        for k in range(n):
            for q in range(2): f.append((k * 3 + q, k * 3 + q + 1, k * 3 + q + 4, k * 3 + q + 3))
        P.append(mesh("bay", v, f, lambda i_, k_: w[f[i_][k_]], mat, True))
    # one height for both sides of a joint: the height follows the angle only
    HH = hgt
    if base > 7.9:
        m0, m1 = am - .55 * (a1 - a0) / 2, am + .55 * (a1 - a0) / 2; top = lambda a: min(HH(a), 6.8)
        bay(RW, BRICK, 4.2, a0, m0, 0, HH); bay(RW, BRICK, 4.2, m1, a1, 0, HH); bay(RW, BRICK, 4.2, m0, m1, 0, lambda a: 1.); bay(RW, BRICK, 4.2, m0, m1, 6.7, lambda a: max(6.75, HH(a))); bay(RW + 1.2, SKULL, 4.6, m0, m1, 1., lambda a: 6.7)
        for b, s in ((m0, 1), (m1, -1)):   # the niche's cheeks
            c, d = Vector((math.cos(b), math.sin(b), 0)), 0; v = [c * RW + Vector((0, 0, 1)), c * (RW + 1.2) + Vector((0, 0, 1)), c * (RW + 1.2) + Vector((0, 0, 6.7)), c * RW + Vector((0, 0, 6.7))]; P.append(mesh("cheek", v, [(0, 1, 2, 3)[::-s]], lambda i_, k_: ((0, 0), (.3, 0), (.3, 1.4), (0, 1.4))[::-s][k_], BRICK))
        v = [Vector((r * math.cos(b), r * math.sin(b), 1.)) for b in (m0, m1) for r in (RW, RW + 1.2)]; P.append(mesh("sill", v, [(0, 1, 3, 2)], lambda i_, k_: ((0, 0), (.3, 0), (.3, 1), (0, 1))[k_], STONE))
        if P[-1].data.polygons[0].normal.z < 0: P[-1].data.flip_normals()
    else:
        bay(RW, BRICK, 4.2, a0, a1, 0, HH)
    # its thickness, seen from above
    v = []; f = []
    for k in range(n + 1): a = a0 + (a1 - a0) * k / n; t = HH(a); v += [(RW * math.cos(a), RW * math.sin(a), t), ((RW + 1.3) * math.cos(a), (RW + 1.3) * math.sin(a), t + .1), ((RW + 1.35) * math.cos(a), (RW + 1.35) * math.sin(a), 0)]
    for k in range(n): f += [(k * 3, k * 3 + 1, k * 3 + 4, k * 3 + 3), (k * 3 + 1, k * 3 + 2, k * 3 + 5, k * 3 + 4)]
    o = mesh("crown", v, f, lambda i_, k_: (v[f[i_][k_]][0] / 3.2, (v[f[i_][k_]][1] + v[f[i_][k_]][2]) / 3.2), STONE)
    if o.data.polygons[0].normal.z < 0: o.data.flip_normals()
    P.append(o); piece(f"wall_{i:02d}", moved(join("wall", P), HC.x, HC.y), HC.x + RW * math.cos(am), HC.y + RW * math.sin(am))
json.dump(PIECES, open(OUT + "/pieces.json", "w")); print("PIECES", len(PIECES))
exec(compile(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "living.py"), encoding="utf-8").read(), "living.py", "exec")); print("DONE")
