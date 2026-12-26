"""What moves in the hall, run by models.py with its helpers: "altar" (the Reliquary, the hands and the glow in the ring's teeth) and "gate"
(the portal inside the ring), each with a "_light" of its own: the game draws a line round everything of the object under the mouse, so what only
shines must not belong to it. Every part follows one bone; a clip is a function that gives the movement of a bone away from the model's rest."""
ease = lambda x: (lambda q: q * q * (3 - 2 * q))(min(1., max(0., x)))
span = lambda t, a, b: ease((t - a) / (b - a))
def over(x, k=1.5): x = min(1., max(0., x)) - 1; return 1 + (k + 1) * x ** 3 + k * x * x   # goes a little too far and comes back
def about(p, m): return Matrix.Translation(p) @ m.to_4x4() @ Matrix.Translation(-Vector(p))
def sized(p, k, axis=None): k = max(k, .001); return about(p, Matrix.Scale(k, 4) if axis is None else Matrix.Diagonal((*[max(v, .001) for v in axis], 1)))
I4 = Matrix.Identity(4); FPS = 30; a_ = 100 / math.sqrt(2); AX = Matrix(((-a_, a_, 0, 0), (a_, a_, 0, 0), (0, 0, 100, 0), (0, 0, 0, 1))); AXI = AX.inverted()
def out_rig(name, o, bones, clips, move):
    """bones: name -> place (metres, round the model's origin); clips: name -> seconds; move(clip, t) -> {bone: matrix in metres}"""
    backs(name, o.data); me = o.data; me.transform(AX); me.flip_normals(); b = bmesh.new(); b.from_mesh(me); bmesh.ops.triangulate(b, faces=b.faces[:]); b.to_mesh(me); b.free(); me.update(); o.name = me.name = name
    ad = bpy.data.armatures.new(name + "_rig"); ar = bpy.data.objects.new(name + "_rig", ad); S.collection.objects.link(ar); bpy.ops.object.select_all(action="DESELECT"); ar.select_set(True); bpy.context.view_layer.objects.active = ar; bpy.ops.object.mode_set(mode="EDIT")
    for n, p in {"root": (0, 0, 0), **bones}.items():
        e = ad.edit_bones.new(n); e.head = AX @ Vector(p); e.tail = e.head + Vector((0, 10, 0)); e.roll = 0
        if n != "root": e.parent = ad.edit_bones["root"]
    bpy.ops.object.mode_set(mode="OBJECT"); rest = {n: ad.bones[n].matrix_local.copy() for n in bones}; inv = {n: m.inverted() for n, m in rest.items()}; o.parent = ar; d = o.modifiers.new("rig", "ARMATURE"); d.object = ar; S.render.fps = FPS; ar.animation_data_create()
    for ac in list(bpy.data.actions): bpy.data.actions.remove(ac)   # those that came with the sources
    for pb in ar.pose.bones: pb.rotation_mode = "QUATERNION"
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4); bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
    for clip, sec in clips.items():
        n = round(sec * FPS); v = {k: np.empty((n + 1, 10), np.float32) for k in bones}
        for f in range(n + 1):
            now = move(clip, f / FPS)
            for k in bones:
                l, q, s = (inv[k] @ AX @ now.get(k, I4) @ AXI @ rest[k]).decompose()
                if f and np.dot(q, v[k][f - 1, 3:7]) < 0: q.negate()
                v[k][f] = (*l, *q, *s)
        ac = bpy.data.actions.new(clip); ac.use_fake_user = True; sl = ac.slots.new(id_type="OBJECT", name=ar.name); ar.animation_data.action = ac; ar.animation_data.action_slot = sl
        for k in bones:
            for path, at, m in (("location", 0, 3), ("rotation_quaternion", 3, 4), ("scale", 7, 3)):
                for c in range(m):
                    x = v[k][:, at + c]; still = np.ptp(x) < 1e-5; fc = ac.fcurves.new(f'pose.bones["{k}"].{path}', index=c); fc.keyframe_points.add(2 if still else n + 1); g = np.arange(n + 1, dtype=np.float32) if not still else np.array([0, n], np.float32); fc.keyframe_points.foreach_set("co", np.stack([g, x if not still else x[[0, -1]]], 1).ravel()); fc.keyframe_points.foreach_set("interpolation", [1] * len(g)); fc.update()
        ac.use_frame_range = True; ac.frame_start, ac.frame_end = 0, n
    ar.select_set(True); o.select_set(True); bpy.context.view_layer.objects.active = ar
    bpy.ops.export_scene.gltf(filepath=f"{OUT}/{name}.glb", export_format="GLB", use_selection=True, export_yup=True, export_animations=True, export_animation_mode="ACTIONS", export_force_sampling=True, export_optimize_animation_size=False, export_anim_slide_to_zero=True, export_skins=True, export_all_influences=False, export_morph=False, export_tangents=True, export_rest_position_armature=True)
    json.dump({c: {"playback": "loop" if c in ("idle", "opened") else "once"} for c in clips}, open(f"{OUT}/{name}_clips.json", "w")); print("LIVING", name, "tris", len(me.polygons), "bones", len(bones), flush=True)
    for x in (o, ar): bpy.data.objects.remove(x)
    for ac in list(bpy.data.actions): bpy.data.actions.remove(ac)
def owned(o, bone):   # the whole object follows one bone
    o.vertex_groups.clear(); g = o.vertex_groups.new(name=bone); g.add(range(len(o.data.vertices)), 1, "REPLACE"); return o
def kept(o, mat, prefix):   # as frozen(), with the weights
    n = frozen(o, mat)
    if not n.vertex_groups:
        for g in o.vertex_groups: n.vertex_groups.new(name=g.name)
    for g in n.vertex_groups: g.name = prefix + g.name
    return n
# ---- pictures of light: soft noise that closes at its edges
def cloud(n, power, seed, low=1):
    g = np.random.default_rng(seed); k = np.hypot(np.fft.fftfreq(n)[:, None] * n, np.fft.fftfreq(n)[None] * n); k[0, 0] = 1; x = np.fft.ifft2(np.fft.fft2(g.standard_normal((n, n))) * k ** -power * (k >= low)).real; return ((x - x.mean()) / x.std()).astype(np.float32)
def pick(a, u, v):   # u, v in turns of the picture
    n = a.shape[0]; x, y = u * n, v * n; i, j = np.floor(x).astype(int), np.floor(y).astype(int); fx, fy = x - i, y - j; p = lambda i, j: a[j % n, i % n]; return (p(i, j) * (1 - fx) + p(i + 1, j) * fx) * (1 - fy) + (p(i, j + 1) * (1 - fx) + p(i + 1, j + 1) * fx) * fy
N = 1024; yy, xx = np.mgrid[0:N, 0:N]; X, Y = (xx + .5) / N * 2 - 1, 1 - (yy + .5) / N * 2; RR = np.hypot(X, Y); TH = np.arctan2(Y, X) / (2 * math.pi) + .5; LR = np.log(np.maximum(RR, .02)); smooth = lambda x, a, b: (lambda q: q * q * (3 - 2 * q))(np.clip((x - a) / (b - a), 0, 1))
def light(name, a, colour):   # what only shines: the game's own additive graph takes the brightness from this picture and its colour from build_mod.py
    a = np.clip(a, 0, 1).astype(np.float32); m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; p = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED"); im = t.nodes.new("ShaderNodeTexImage"); im.image = picture(name + "_e", a[..., None].repeat(3, 2)); t.links.new(im.outputs[0], p.inputs["Emission Color"]); p.inputs["Emission Strength"].default_value = 1; bk = t.nodes.new("ShaderNodeTexImage"); bk.image = picture(name + "_c", np.zeros((8, 8, 3), np.float32)); t.links.new(bk.outputs[0], p.inputs["Base Color"]); return m
c1, c2, c3 = cloud(N, 1.5, 3, 3), cloud(N, 1.25, 5, 4), cloud(N, 1.7, 9, 2)
def ridge(a, sharp): return np.exp(-np.abs(a) * sharp)
def stirred(seed, steps, swirl, curl):   # where the smoke at each place came from: a whirl, faster towards its middle, with eddies of its own
    f = cloud(N, 2.6, seed, 2); gy, gx = np.gradient(f); gx, gy = gx / gx.std(), gy / gy.std(); u, v = X.astype(np.float32), Y.astype(np.float32)
    for i in range(steps):
        rr = np.hypot(u, v); w = swirl / (rr + .22); a, b = u * .5 + .5, .5 - v * .5; cx, cy = pick(gy, a, b) * curl, pick(gx, a, b) * curl; u, v = u + (v * w + cx + u * .18) / steps, v + (-u * w + cy + v * .18) / steps
    return u, v
def on(a, uv, k): return pick(a, uv[0] * k + .5, .5 - uv[1] * k)
F1, F2 = stirred(31, 44, 2.6, .20), stirred(32, 60, 4.0, .30); g1, g2, g3 = cloud(N, 1.75, 41, 3), cloud(N, 2.0, 42, 3), cloud(N, 1.5, 43, 5); body, edge = smooth(RR, .10, .60), 1 - smooth(RR, .90, 1.)
smoke = smooth(on(g1, F1, .5) + .45 * on(g3, F1, .9), -1.0, 2.2)
SW1 = light("swirl", smoke ** 1.6 * (.25 + .75 * ridge(on(g2, F1, .8), 1.6)) * body * edge * (.25 + .75 * RR ** 1.5), None)
SW2 = light("threads", ridge(on(g2, F2, .55), 15) * smooth(on(g1, F2, .35), -.3, 1.5) * smooth(RR, .14, .5) * edge * (.3 + .7 * RR), None)
lick = .5 + .5 * np.tanh(1.1 * on(g1, F1, .7) + .5 * on(g3, F2, .8)); RIM = light("rim", np.exp(-np.maximum(.855 - RR, 0) / (.012 + .085 * lick ** 2)) * (1 - smooth(RR, .855, .885 + .05 * lick)) * (.30 + .70 * lick) * (.45 + .55 * ridge(on(g2, F2, .9), 4)), None)
v1, v2, v3 = cloud(N, 1.95, 3, 3), cloud(N, 1.9, 5, 5), cloud(N, 2.2, 9, 2); vein = (ridge(v1, 30) + .16 * ridge(v1, 6)) * smooth(v3, -.9, 1.) + (.55 * ridge(v2, 38) + .08 * ridge(v2, 8)) * smooth(v3, -.2, 1.4); VEIN = light("veins", vein, None); CORE = light("core", (ridge(v1, 9) * smooth(v3, -1.6, .4) + .7 * ridge(v2, 14) * smooth(v3, -.8, .9) + .10)[::2, ::2], None); GLOW = light("ember", (np.exp(-(RR * 2.6) ** 2) * (1 - smooth(RR, .8, 1)))[::8, ::8], None)
# black metal: under the gate's own lamp anything else would turn a flat brown
deep = smoke ** 1.3 * smooth(RR, .08, .95) ** 1.2; ash = smooth(on(g3, F2, .6), -.6, 2.4) * smooth(RR, .25, .9); VOID = material("void", np.stack([deep * .030 + ash * .016, deep * .010 + ash * .014, deep * .008 + ash * .014], 2).astype(np.float32), None, .95, 1., glow=np.stack([deep * .16 + ash * .030, deep * .022 + ash * .020, deep * .010 + ash * .018], 2).astype(np.float32), sat=1, size=1024)
# ---- the Reliquary
ALTAR = metres(*cells(C0.x, C0.y)); RING = metres(*cells(5.8, 5.9)); RO = Vector((RING[0] - ALTAR[0], RING[1] - ALTAR[1], 0)); C = Vector((0, 0, C0.z)); BONES = {}; PARTS, LIGHTS = [], []
def bring(path): old = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=path); return [o for o in bpy.data.objects if o not in old]
def play(ar, name):
    ac = next(a for a in bpy.data.actions if a.name.split(".")[0] == name and a not in done); ar.animation_data_create(); ar.animation_data.action = ac
    if ac.slots: ar.animation_data.action_slot = ac.slots[0]
    for t in ar.animation_data.nla_tracks: t.mute = True
    return ac
def sample(ar, names, f0, f1, n):   # the clip's movement away from its first frame, n steps round
    W = []
    for i in range(n): f = f0 + (f1 - f0) * i / n; S.frame_set(int(f), subframe=f % 1); W.append({k: ar.matrix_world @ ar.pose.bones[k].matrix for k in names})
    base = {k: W[0][k].inverted() for k in names if abs(W[0][k].determinant()) > 1e-9}; return [{k: w[k] @ base[k] for k in base} for w in W]
done = set(bpy.data.actions); ob = bring(GLB); root = bpy.data.objects.new("rel", None); S.collection.objects.link(root)
for o in ob:
    if o.parent is None: o.parent = root
arm = next(o for o in ob if o.type == "ARMATURE"); ac = play(arm, "idle"); f0, f1 = ac.frame_range; big = max((o for o in ob if o.type == "MESH"), key=lambda o: len(o.data.polygons)); root.scale = (2.6 / 160,) * 3; root.rotation_euler = (math.radians(-13), math.radians(6), math.radians(24)); S.frame_set(0); bpy.context.view_layer.update()
b = bmesh.new(); b.from_mesh(big.data); bmesh.ops.delete(b, geom=[f for f in b.faces if f.material_index != 0], context="FACES"); b.to_mesh(big.data); b.free()
names = [g.name for g in big.vertex_groups if g.name.startswith(("block", "chip"))]; inner = ["heart"]; core = arm.pose.bones["core"]; centre = arm.matrix_world @ core.matrix.translation; root.location = C - centre; bpy.context.view_layer.update()
CUBE = sample(arm, names, f0, f1, 720); S.frame_set(0); bpy.context.view_layer.update(); arm.animation_data.action = None
for k in inner: arm.pose.bones[k].scale = core.scale   # both are folded away in the clip; the rest shows them whole
gi = {g.name: g.index for g in big.vertex_groups}; b = bmesh.new(); b.from_mesh(big.data); dl = b.verts.layers.deform.active; bmesh.ops.delete(b, geom=[v for v in b.verts if v[dl].get(gi["cage"], 0) + v[dl].get(gi["heart"], 0) > .5], context="VERTS"); b.to_mesh(big.data); b.free()   # its inner cage is larger than the hall's cube, and its heart a plain box
bpy.context.view_layer.update(); R = kept(big, REL, "q_"); PARTS.append(R); grp = {g.index: g.name for g in R.vertex_groups}; sums = {}
for v in R.data.vertices:
    w = max(v.groups, key=lambda g: g.weight, default=None)
    if w: sums.setdefault(grp[w.group], []).append(v.co.copy())
MID = {k: sum(v, Vector()) / len(v) for k, v in sums.items()}
print("CUBE", {k: [round(c, 2) for c in m] + [round(max((p - m).length for p in sums[k]), 2)] for k, m in MID.items() if "chip" not in k}, flush=True)
for k in names + inner: BONES["q_" + k] = MID.get("q_" + k, C)
AXES = [(root.matrix_world.to_3x3() @ Vector(a)).normalized() for a in ((1, 0, 0), (0, 1, 0), (0, 0, 1))]
def insides():   # the cut faces: dark stone with glowing cracks a hair above it
    R.data.materials.append(BLACK); R.data.materials.append(VEIN); b = bmesh.new(); b.from_mesh(R.data); uv = b.loops.layers.uv.active; dl = b.verts.layers.deform.active; cut = []
    for f in b.faces:
        c = f.calc_center_median() - C; ax = max(range(3), key=lambda i: abs(f.normal.dot(AXES[i])))
        if any(grp.get(g, "").startswith("q_chip") for v in f.verts for g in v[dl].keys()): continue
        if not (abs(f.normal.dot(AXES[ax])) > .94 and abs(c.dot(AXES[ax])) < .10 and f.normal.dot(AXES[ax]) * MIDS(f, dl).dot(AXES[ax]) < 0): continue
        f.material_index = 1; cut.append(f); p, q = AXES[(ax + 1) % 3], AXES[(ax + 2) % 3]
        for l in f.loops: w = l.vert.co - C; l[uv].uv = (w.dot(p) / 1.7, w.dot(q) / 1.7)
    g = bmesh.ops.duplicate(b, geom=cut); n = 0
    for f in [x for x in g["geom"] if isinstance(x, bmesh.types.BMFace)]: f.material_index = 2; n += 1
    b.normal_update()
    for v in [x for x in g["geom"] if isinstance(x, bmesh.types.BMVert)]: v.co += v.normal * .012
    print("INSIDES", n, flush=True); b.to_mesh(R.data); b.free()
def MIDS(f, dl): k = max(f.verts[0][dl].items(), key=lambda x: x[1])[0]; return MID[grp[k]] - C
insides()
def heart(k, mat, g=cloud(256, 2.1, 77, 2)):   # a molten stone: a lumpy ball, black, with its cracks alight
    b = bmesh.new(); bmesh.ops.create_icosphere(b, subdivisions=5, radius=1)
    for v in b.verts: n = v.co.normalized(); v.co = n * (.36 * (1 + .10 * float(pick(g, n.x * .3 + n.z * .17, n.y * .3 - n.z * .21))) + k)
    P = [C + v.co for v in b.verts]; F = [[v.index for v in f.verts] for f in b.faces]; A = [max(range(3), key=lambda i: abs(f.normal[i])) for f in b.faces]; b.free()
    o = mesh("q_heart", P, F, lambda i, c: ((P[F[i][c]] - C)[(A[i] + 1) % 3] / .95 + .5, (P[F[i][c]] - C)[(A[i] + 2) % 3] / .95 + .5), mat); o.data.polygons.foreach_set("use_smooth", [True] * len(F)); return owned(o, "q_heart")
PARTS += [heart(0, BLACK), heart(.008, CORE)]
def splinters():   # the pieces that float round it were bare little boxes: now each is a piece broken out of it, one side its own carved face, the others broken stone with burning cracks
    b = bmesh.new(); b.from_mesh(R.data); uv = b.loops.layers.uv.active; dl = b.verts.layers.deform.active; chip = lambda v: any(grp.get(g, "").startswith("q_chip") for g in v[dl].keys()); face = []
    for ax in range(3):   # where a place on each of the six sides lies on its picture
        for sg in (-1, 1):
            n = AXES[ax] * sg; p, q = AXES[(ax + 1) % 3], AXES[(ax + 2) % 3]; part_ = {}
            for f in b.faces:   # each of the eight stones has its own place on the picture
                if f.material_index == 0 and f.normal.dot(n) > .97 and not chip(f.verts[0]): part_.setdefault(max(f.verts[0][dl].items(), key=lambda x: x[1])[0], []).extend([((l.vert.co - C).dot(p), (l.vert.co - C).dot(q), 1, *l[uv].uv) for l in f.loops if (l.vert.co - C).dot(n) > .9])
            for L in part_.values():
                if len(L) < 60: continue
                L = np.array(L); M, *_ = np.linalg.lstsq(L[:, :3], L[:, 3:], rcond=None)
                for _ in range(6): d = np.abs(L[:, :3] @ M - L[:, 3:]).max(1); ok = d <= max(np.median(d) * 1.5, 1e-4); M, *_ = np.linalg.lstsq(L[ok, :3], L[ok, 3:], rcond=None)
                d = np.abs(L[:, :3] @ M - L[:, 3:]).max(1); face.append((float(np.median(d)), M, L[:, :2].min(0), L[:, :2].max(0)))
    face.sort(key=lambda x: x[0]); print("SIDES", len(face), [round(x[0], 4) for x in face], flush=True); face = [x for x in face if x[0] < .004] or face[:3]
    size = {k: max((p - MID["q_" + k]).length for p in sums["q_" + k]) for k in names if k.startswith("chip") and len(sums.get("q_" + k, ())) > 3}; bmesh.ops.delete(b, geom=[v for v in b.verts if chip(v)], context="VERTS"); b.to_mesh(R.data); b.free(); g = np.random.default_rng(21); out = []
    for i, (k, r) in enumerate(size.items()):
        w = Vector((1., .72 + .2 * g.random(), .42 + .16 * g.random())) * r * 1.25; P = [Vector((math.cos(t) * (.75 + .5 * g.random()), math.sin(t) * (.75 + .5 * g.random()), .62)) for t in np.arange(7) / 7 * 6.283] + [Vector(g.normal(size=3)).normalized() for _ in range(13)]; P = [Vector((p.x * w.x, p.y * w.y, min(p.z, .62) * w.z)) for p in P]   # flat on the carved side
        h = bmesh.new(); V = [h.verts.new(p) for p in P]; res = bmesh.ops.convex_hull(h, input=V); bmesh.ops.delete(h, geom=[v for v in h.verts if not v.link_faces], context="VERTS"); bmesh.ops.dissolve_limit(h, angle_limit=.03, verts=h.verts[:], edges=h.edges[:]); bmesh.ops.bevel(h, geom=h.edges[:], offset=.045 * r, segments=1, affect="EDGES"); bmesh.ops.triangulate(h, faces=h.faces[:]); bmesh.ops.recalc_face_normals(h, faces=h.faces[:]); h.verts.index_update(); h.normal_update()
        turn = Matrix(Vector(g.normal(size=3)).normalized().to_track_quat("Z", "Y").to_matrix()); O = MID["q_" + k]; bad, M, lo_, hi_ = face[i * 5 % len(face)]; e_ = np.minimum(1.6 * r, (hi_ - lo_) * .45); mx, my = lo_ + e_ + (hi_ - lo_ - 2 * e_) * g.random(2); groups = {0: [], 1: []}
        for f in h.faces: groups[0 if f.normal.z > .55 else 1].append(f)
        for side, mats in ((0, (REL,)), (1, (BLACK, CORE))):
            for m_ in mats:
                if not groups[side]: continue
                lift = .004 if m_ is CORE else 0; Q, F, U = [], [], []
                for f in groups[side]:
                    F.append((len(Q), len(Q) + 1, len(Q) + 2)); ax = max(range(3), key=lambda j: abs(f.normal[j])); U.append([])
                    for v in f.verts:
                        c = v.co; Q.append(O + turn @ (c + f.normal * lift))
                        if side == 0: d = np.array([mx + c.x * 1.25, my + c.y * 1.25, 1]) @ M; U[-1].append((float(d[0]), float(d[1])))
                        else: U[-1].append((c[(ax + 1) % 3] / .5 + .37 * i, c[(ax + 2) % 3] / .5 + .21 * i))
                out.append(owned(mesh("q_" + k, Q, F, lambda a_, c_: U[a_][c_], m_), "q_" + k))
        h.free()
    print("SPLINTERS", len(size), [round(x, 2) for x in size.values()], flush=True); return out
PARTS += splinters()
UP = (root.matrix_world.to_3x3() @ Vector((0, 0, 1))).normalized(); DIR = {k: (MID["q_" + k] - C).normalized() for k in names if k.startswith("block")}
for o in ob + [root]: bpy.data.objects.remove(o)
# ---- the hands
HANDS = []
for s, rz in ((-1, -120), (1, 120)):
    done = set(bpy.data.actions); ob = bring(HAND + "/hand.glb"); r = bpy.data.objects.new("handroot", None); S.collection.objects.link(r); ms = [o for o in ob if o.type == "MESH" and "Ico" not in o.name]
    for o in ob:
        if o.parent is None: o.parent = r
    ha = next(o for o in ob if o.type == "ARMATURE"); ac = play(ha, "idle"); f0, f1 = ac.frame_range
    for o in ms:   # the hand has a second skin on the same places, turned inside out: one skin, its faces outwards
        b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.remove_doubles(b, verts=b.verts[:], dist=.005); bmesh.ops.recalc_face_normals(b, faces=b.faces[:]); b.to_mesh(o.data); b.free()
        if "custom_normal" in o.data.attributes: o.data.attributes.remove(o.data.attributes["custom_normal"])
    S.frame_set(0); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); v = np.concatenate([[(o.evaluated_get(dg).matrix_world @ x.co)[:] for x in o.evaluated_get(dg).to_mesh().vertices] for o in ms])
    b = bmesh.new(); b.from_mesh(ms[0].data); b.verts.ensure_lookup_table(); bmesh.ops.delete(b, geom=[b.verts[i] for i in np.nonzero(v[:, 2] > 150)[0]], context="VERTS"); b.to_mesh(ms[0].data); b.free(); v = v[v[:, 2] < 150]; lo, hi = v.min(0), v.max(0)
    for o in ms: d_ = o.modifiers.new("round", "SUBSURF"); d_.levels = d_.render_levels = 1; d_ = o.modifiers.new("fewer", "DECIMATE"); d_.ratio = .6
    k = 4.3 / (hi - lo).max(); r.scale = (k * -s, k, k); r.rotation_mode = "QUATERNION"; r.rotation_quaternion = (Matrix.Rotation(math.radians(-34), 3, "X") @ Matrix.Rotation(math.radians(s * 8), 3, "Y") @ Matrix.Rotation(math.radians(rz), 3, "Z")).to_quaternion()   # leaning back: the camera looks down on them
    bpy.context.view_layer.update(); mid = r.matrix_world @ Vector((lo + hi) / 2); r.location = Vector((s * 1.95, -.45, 2.05)) - mid; bpy.context.view_layer.update(); p = "lr"[s > 0] + "_"; use = [g.name for g in ms[0].vertex_groups if g.name in ha.pose.bones]
    place = {j: (ha.matrix_world @ ha.pose.bones[j].matrix).translation.copy() for j in [x.name for x in ha.pose.bones]}; HM = sample(ha, use, f0, f1, 90); S.frame_set(0); bpy.context.view_layer.update(); P2 = [kept(o, FLESH, p) for o in ms]
    for o in P2:   # only bones that carry skin
        PARTS.append(o)
    ch = {"joint8": ["joint8", "joint15", "joint16"], "joint9": ["joint9", "joint14", "joint17"], "joint10": ["joint10", "joint13", "joint18"], "joint11": ["joint11", "joint12", "joint19"], "joint4": ["joint4", "joint5", "joint6"]}; fing = {}
    for i, (b0, js) in enumerate(ch.items()):   # a finger opens: its tip goes away from the Reliquary
        tip = place[js[-1]] - place[b0]; ax = tip.cross(place[js[-1]] - C)
        for j in js: fing[j] = (place[b0], ax.normalized(), i)
    HANDS.append((s, p, use, HM, fing, place["joint2"].copy()))
    for j in use: BONES[p + j] = place[j]
    for o in ob + [r]: bpy.data.objects.remove(o)
# ---- the glow in the ring's teeth, one bone each, and the light in the Reliquary's middle
TEETH = {}; tm = Matrix.Translation(RO + Vector((0, 0, 3.55))) @ Matrix.Scale(.585, 4)
for i in range(28):
    if i in (4, 5, 17): continue
    a = i / 28 * 6.283; u, t, n = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a))), Vector((0, -1, 0)); b = u * (ri + .02); e = u * (ri - 1.74 - .3 * (i % 2)); w = .50; nm = f"tooth{i:02d}"
    o = mesh(nm, [tm @ x for x in (b + t * w + n * .13, b + n * .375, b - t * w + n * .13, e + n * .08)], [(0, 1, 3), (1, 2, 3)], lambda i_, k_: ((0, 0), (.35, 0), (.17, .9))[k_] if i_ == 0 else ((.35, 0), (.7, 0), (.53, .9))[k_], CORE)
    for q in o.data.polygons:
        if q.normal.y > 0: q.flip()
    LIGHTS.append(owned(o, nm)); BONES[nm] = tm @ (b + n * .1); TEETH[nm] = min(i - 21 if i >= 21 else i + 7, 28 - (i - 21 if i >= 21 else i + 7)) / 14   # 0 at the bottom, 1 at the top
EYE = Vector((0, -math.cos(.84), math.sin(.84)))
def card(name, at, size, mat, face=EYE):
    x = Vector((1, 0, 0)); y = face.cross(x).normalized(); return owned(mesh(name, [at + x * (i * size) + y * (j * size) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(0, 1, 2, 3)], lambda i, k: UV4[k], mat), name)
LIGHTS.append(card("glow", C, 1.5, GLOW)); BONES["glow"] = C
for o in LIGHTS:
    if o.name.startswith("glow") and o.data.polygons[0].normal.dot(EYE) < 0: o.data.flip_normals()
rg = np.random.default_rng(8); SH = {k: rg.random(3) * 6.28 for k in DIR}
# The game fades from any moment of one clip into the start of the next (build_mod.py), so no part ever strays far from its place in the loops: no full turns.
SEC = {"idle": 12., "open": 5., "opened": 12., "close": 3.6}; BREAK, FLY, THERE = 1.65, 2.45, 3.25   # open: the halves part, the heart leaves, it is in the ring
MEET, LOCK = 2.10, 3.20                                                                              # close: the halves meet, the layers have turned back
soft = lambda x: (lambda q: q * q * q * (q * (6 * q - 15) + 10))(min(1., max(0., x))); part = lambda t, a, b: soft((t - a) / (b - a))
def cube(clip, t):
    m = {}; rz = lambda d, ax: Matrix.Rotation(math.radians(d), 4, ax); Z = Vector((0, 0, 1)); w = 2 * math.pi * t / 12 if clip in ("idle", "opened") else 0.; sway = lambda k, q=0.: math.sin(k * w + q) - math.sin(q)
    e = {"idle": 0., "opened": 1., "open": part(t, BREAK, 3.3) if clip == "open" else 0, "close": 1 - part(t, .35, MEET)}[clip]; tw = {"idle": 0., "opened": 1., "open": part(t, .25, BREAK - .05), "close": 1 - part(t, MEET + .10, LOCK)}[clip]
    press = part(t, .2, 1.3) * (1 - part(t, BREAK - .1, BREAK + .25)) if clip == "open" else math.exp(-((t - MEET - .02) / .10) ** 2) * .6 if clip == "close" else 0; rum = .010 * press if clip == "open" else 0; I = float(clip == "idle")
    whole = Matrix.Translation((0, 0, .05 * sway(2) * I)) @ about(C, rz(11 * sway(1) * I, Z) @ rz(2.5 * sway(2) * I, Vector((1, 0, 0)))); gap = .028 * (1 - math.cos(2 * w)) / 2 * I - .018 * press
    for k, d in DIR.items():
        u = 1 if d.dot(UP) > 0 else -1; p = rz(90 * u, UP) @ d; s = 1 if p.x > 0 else -1; j = Vector([math.sin(t * f + q) for f, q in zip((17, 21, 19), SH[k])]) * rum; hc = C + Vector((s * .6, 0, 0)); O = float(clip == "opened")
        m["q_" + k] = whole @ Matrix.Translation(Vector((s * 1.5 * e, 0, -.12 * e + .05 * sway(1, .5 * s) * O)) + Vector((0, p.y, p.z)) * .13 * e + d * gap + j) @ about(hc, rz(s * (16 * e + 4 * sway(1) * O), Z)) @ about(C, rz(90 * u * tw + 8 * u * sway(1) * I, UP))
    for i, k in enumerate(q for q in names if q.startswith("chip")):   # splinters: near the stone at rest; as it opens they are drawn out and crumble away
        o = MID["q_" + k] - C; d = Vector((o.x, o.y, .4 * o.z)).normalized(); f = 1 + i % 3; out = part(t, BREAK, 3.6) if clip == "open" else e; m["q_" + k] = whole @ about(C, rz((14 + 3 * i) * out + 9 * sway(1, i) * float(clip == "opened"), Z)) @ Matrix.Translation(d * (.85 * out + .07 * (1 - math.cos(f * w)) / 2) + Vector((0, 0, .10 * sway(f, i * 1.3) * float(clip == "opened")))) @ about(MID["q_" + k], rz(40 * out + 25 * sway(1, i) * (I * .4 + float(clip == "opened")), d)) @ sized(MID["q_" + k], 1 - out)
    ring = RO + Vector((0, 0, 3.55)) - C
    if clip == "open": g = part(t, FLY, THERE) ** 1.25; grow = part(t, BREAK - .05, BREAK + .75) * (1 - .5 * g) * (1 - part(t, THERE - .08, THERE + .12)); turn = 200 * part(t, BREAK, THERE + .2)
    elif clip == "close": g = 1 - part(t, .0, .95) ** .9; grow = part(t, 0., .25) * (1 - .5 * g) * (1 - part(t, MEET - .45, MEET)); turn = 200 * (1 - part(t, 0, MEET))
    else: g, grow, turn = 1., 0., 0.
    at = ring * g + Vector((0, 0, .9 * math.sin(math.pi * g))); beat = 1 + .05 * math.sin(t * 9) * grow; m["q_heart"] = Matrix.Translation(at) @ about(C, rz(turn, UP)) @ sized(C, grow * beat)
    m["glow"] = Matrix.Translation(at) @ sized(C, .95 * grow * beat + (.30 * math.exp(-((t - BREAK - .35) / .30) ** 2) if clip == "open" else 0)); return m
def between(W, x): x = x % 1 * len(W); i = int(x); f = x - i; a, b = W[i % len(W)], W[(i + 1) % len(W)]; return {k: a[k].lerp(b[k], f) for k in a}
def altar(clip, t):
    m = cube(clip, t); e = {"idle": 0., "opened": 1., "open": -.22 * part(t, .1, 1.3) * (1 - part(t, 1.35, 1.9)) + part(t, BREAK - .15, 3.1), "close": 1 - part(t, .25, MEET + .35)}[clip]
    for s, p, use, HM, fing, wrist in HANDS:
        w = between(HM, t / SEC[clip] * {"idle": 3, "open": 1, "opened": 3, "close": 1}[clip]); X = Matrix.Translation((s * .42 * e, 0, 0)) @ about(wrist, Matrix.Rotation(math.radians(s * 5 * e), 4, "Y"))
        for j in use:
            q = w.get(j, I4)
            if j in fing: b0, ax, i = fing[j]; q = q @ about(b0, Matrix.Rotation(math.radians((7 + 2 * i) * e), 4, ax))
            m[p + j] = X @ q
    for k, h in TEETH.items():
        g = {"idle": 0., "opened": 1., "open": part(t, .9 + 1.6 * h, 1.5 + 1.6 * h), "close": 1 - part(t, .1 + .5 * (1 - h), .8 + .5 * (1 - h))}[clip]; m[k] = sized(BONES[k], g)
    return m
# a clip's end must be the next one's start
def rigged(name, parts, clips, move):
    o = join(name, [o for o in parts if len(o.data.polygons)]); used = {g.group for v in o.data.vertices for g in v.groups if g.weight > .001}; live = {o.vertex_groups[i].name for i in used}; own = {k: v for k, v in BONES.items() if k in live}
    for g in [g for g in o.vertex_groups if g.name not in own]: o.vertex_groups.remove(g)
    out_rig(name, o, own, clips, move)
def gap(fn, a, ta, b, tb): x, y = fn(a, ta), fn(b, tb); return max((x[k] - y.get(k, I4)).to_4x4().median_scale if 0 else max(abs(x[k][i][j] - y.get(k, I4)[i][j]) for i in range(3) for j in range(4)) for k in x)
print("JOINTS altar", [round(gap(altar, *q), 3) for q in (("idle", 0, "idle", 12), ("idle", 0, "open", 0), ("open", 5, "opened", 0), ("opened", 0, "opened", 12), ("opened", 0, "close", 0), ("close", 3.6, "idle", 0))], flush=True)
rigged("altar", PARTS, SEC, altar); rigged("altar_light", LIGHTS, SEC, altar)
# ---- the gate: an opening in the ring, round its middle; origin on the ground under it
G = Vector((0, .07, 3.55)); GR = 2.62; NY = Vector((0, -1, 0)); PARTS, LIGHTS = [], []; BONES = {}
def funnel(name, r, y, mat, into, deep=1.25, n=64, rings=12):   # a mouth that goes in behind the ring: its middle lies deeper, which gives the whirl real depth
    P = [G + Vector((0, y + deep, 0))]; K = [0.]
    for j in range(1, rings + 1):
        k = j / rings; P += [G + Vector((r * k * math.cos(i / n * 6.28319), y + deep * (1 - k) ** 1.7, r * k * math.sin(i / n * 6.28319))) for i in range(n)]; K += [k] * n
    F = [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)] + [(1 + (j - 1) * n + i, 1 + j * n + i, 1 + j * n + (i + 1) % n, 1 + (j - 1) * n + (i + 1) % n) for j in range(1, rings) for i in range(n)]
    uv = lambda q, k: (.5 + .5 * (P[F[q][k]] - G).x / r, .5 + .5 * (P[F[q][k]] - G).z / r); o = mesh(name, P, F, uv, mat); o.data.polygons.foreach_set("use_smooth", [True] * len(F))
    if o.data.polygons[0].normal.y > 0: o.data.flip_normals()
    into.append(owned(o, name)); BONES[name] = G + Vector((0, y, 0))
funnel("void", GR, .05, VOID, PARTS); funnel("swirl", GR, 0, SW1, LIGHTS, 1.0); funnel("threads", GR, -.03, SW2, LIGHTS, .65); funnel("rim", GR * 1.17, -.06, RIM, LIGHTS, .10); LIGHTS.append(card("tear", G + Vector((0, -.09, 0)), 1., GLOW, NY)); BONES["tear"] = G + Vector((0, -.09, 0))
SP = {}
for i in range(22):
    a, r, k, q = rg.random() * 6.283, GR * (.72 + .3 * rg.random()), int(rg.integers(3, 6)), rg.random(); nm = f"spark{i:02d}"; p = G + Vector((0, -.12 - .25 * rg.random(), 0)); LIGHTS.append(card(nm, p, .05 + .05 * rg.random(), GLOW, NY)); BONES[nm] = p; SP[nm] = (a, r, k, q)
for o in LIGHTS:
    if o.data.polygons[0].normal.y > 0: o.data.flip_normals()
GS = {"open": 2.2, "idle": 12., "close": 1.1}
def gate(clip, t):   # every whirl makes whole turns in the loop. It opens round, out of the point where the heart went in, and is swallowed by it again; the whirl slows down into the loop's own pace
    L = GS[clip]; ry = lambda d, p: about(p, Matrix.Rotation(math.radians(d), 4, "Y")); m = {}; run = (1 - t / L) ** 3 if clip == "open" else (t / L) ** 3 if clip == "close" else 0.; since = t - L if clip == "open" else t; way = 1 if clip == "open" else -1
    k = .002 + .998 * over(t / 1.35, .55) if clip == "open" else 1 - .998 * min(1., t / 1.0) ** 2.4 if clip == "close" else 1.; F = sized(G, k); turn = lambda n, pace, more: ry(pace * since + way * more * run, BONES[n])
    m["void"] = F @ turn("void", -30, 160); m["swirl"] = F @ turn("swirl", -60, 260); m["threads"] = F @ turn("threads", -90, 420); fl = 1 + .010 * math.sin(2 * math.pi * 5 * t / 12) if clip == "idle" else 1 + .07 * math.exp(-((t - 1.) / .28) ** 2) * (1 - part(t, 1.8, 2.2)) if clip == "open" else 1.; m["rim"] = F @ sized(BONES["rim"], fl) @ turn("rim", 30, -200)
    b = {"open": 1.9 * math.exp(-((t - .16) / .20) ** 2) + .5 * math.exp(-((t - .5) / .4) ** 2) * (1 - part(t, 1., 1.6)), "idle": 0., "close": 1.1 * math.exp(-((t - .96) / .09) ** 2) * part(t, .3, .7)}[clip]; m["tear"] = sized(BONES["tear"], b)
    for k, (a, r, n, q) in SP.items():   # sparks drawn into the opening, n times round in the loop
        x = (t / 12 * n + q if clip == "idle" else q) % 1; rr = r * (1 - x) ** .7; an = a - 2.4 * x; sz = math.sin(math.pi * x) ** .6 * (1 if clip == "idle" else part(t, 1., 2.2) if clip == "open" else 1 - ease(t / .3)); m[k] = Matrix.Translation(Vector((rr * math.cos(an), 0, rr * math.sin(an)))) @ sized(BONES[k], sz)
    return m
print("JOINTS gate", [round(gap(gate, *q), 3) for q in (("open", 2.2, "idle", 0), ("idle", 0, "idle", 12), ("idle", 0, "close", 0))], flush=True)
rigged("gate", PARTS, GS, gate); rigged("gate_light", LIGHTS, GS, gate)
