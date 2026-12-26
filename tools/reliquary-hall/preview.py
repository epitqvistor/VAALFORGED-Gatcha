"""The exported models put together as in the game. usage: blender -b --factory-startup -P preview.py -- <glb dir> <layout.json> <out prefix> <check 0|1>; with 1, faces seen from behind are left out, as the game does.
With a fifth argument (seconds after the gate is opened, "0,1.2,2"; -1: at rest) the camera stays on the Reliquary and one picture is made for each of them"""
import bpy, sys, json, math
from mathutils import Matrix, Vector
D, LY, OUT, CHECK = sys.argv[sys.argv.index("--") + 1:][:4]; TIMES = [float(x) for x in (sys.argv[sys.argv.index("--") + 5:] or ["-1"])[0].split(",")]; J = json.load(open(LY)); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.preferences.addon_enable(module="io_scene_gltf2"); S = bpy.context.scene; made = {}
q = 1 / math.sqrt(2) / 100; B = Matrix(((-q, q, 0, 0), (q, q, 0, 0), (0, 0, .01, 0), (0, 0, 0, 1)))
PIECES = [[p[0], p[3], p[4]] for p in json.load(open(D + "/pieces.json"))]; ARENA = len(sys.argv[sys.argv.index("--") + 5:]) > 1   # a sixth argument: the arena behind the gate
if ARENA:
    u, v = J["arena_shift"]; J["models"] = [["column_stump" if y < 16 else n, x, y] for n, x, y in J["models"] if n.startswith("column")] + [["ring", J["gate"][0] + u, J["gate"][1] + v]]; PIECES = [[n, x + u, y + v] if n.startswith("dais") else [n, x, y] for n, x, y in PIECES]; J["gate"] = [J["gate"][0] + u, J["gate"][1] + v]
for n, x, y in J["models"] + PIECES:
    if n not in made:
        old = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f"{D}/{n}.glb"); o = next(o for o in bpy.data.objects if o not in old and o.type == "MESH"); made[n] = o
        for m in o.data.materials:
            t = m.node_tree; out = next(k for k in t.nodes if k.type == "OUTPUT_MATERIAL"); src = out.inputs[0].links[0].from_socket; g = t.nodes.new("ShaderNodeNewGeometry"); mx = t.nodes.new("ShaderNodeMixShader"); e = t.nodes.new("ShaderNodeBsdfTransparent")
            if CHECK == "1": t.links.new(g.outputs["Backfacing"], mx.inputs[0]); t.links.new(src, mx.inputs[1]); t.links.new(e.outputs[0], mx.inputs[2]); t.links.new(mx.outputs[0], out.inputs[0])
        M = o.matrix_world.copy(); o["done"] = 1
    else: o = made[n].copy(); S.collection.objects.link(o)
    o.matrix_world = Matrix.Translation((x, y, 0)) @ B
# what moves: the altar and the gate, each with its clips; light that is only added is drawn as such
COL = {"swirl": (1, .12, .03, 2.6), "threads": (1, .33, .12, 1.3), "rim": (1, .24, .06, 3.), "veins": (1, .20, .035, 1.6), "core": (1, .20, .035, 2.2), "ember": (1, .24, .05, .7)}; ALIVE = {}; PLACE = {"altar": J["altar"], "altar_light": J["altar"], "gate": J["gate"], "gate_light": J["gate"]}
for n in PLACE:
    acts = set(bpy.data.actions); old = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f"{D}/{n}.glb"); new = [o for o in bpy.data.objects if o not in old]; ar = next(o for o in new if o.type == "ARMATURE"); me = max((o for o in new if o.type == "MESH" and "Ico" not in o.name), key=lambda o: len(o.data.polygons)); ar.location = (0, 0, 0); r = bpy.data.objects.new(n, None); S.collection.objects.link(r)
    for o in new:
        if o.parent is None: o.parent = r
        if o.type == "MESH" and o is not me: o.hide_render = True
    x, y = PLACE[n]; r.matrix_world = Matrix.Translation((x, y, 0)) @ B; ALIVE[n] = (ar, me, {a.name.split(".")[0].split("_")[0]: a for a in bpy.data.actions if a not in acts})
    for m in me.data.materials:
        c = next((v for k, v in COL.items() if m.name.split(".")[0] == k), None)
        if not c: continue
        t = m.node_tree; em = next(k for k in t.nodes if k.type == "BSDF_PRINCIPLED").inputs["Emission Color"]; src = em.links[0].from_socket; out = next(k for k in t.nodes if k.type == "OUTPUT_MATERIAL"); e = t.nodes.new("ShaderNodeEmission"); mu = t.nodes.new("ShaderNodeMixRGB"); mu.blend_type = "MULTIPLY"; mu.inputs[0].default_value = 1; mu.inputs[2].default_value = (*c[:3], 1); t.links.new(src, mu.inputs[1]); t.links.new(mu.outputs[0], e.inputs[0]); e.inputs[1].default_value = c[3]; a = t.nodes.new("ShaderNodeAddShader"); tr = t.nodes.new("ShaderNodeBsdfTransparent"); t.links.new(e.outputs[0], a.inputs[0]); t.links.new(tr.outputs[0], a.inputs[1]); t.links.new(a.outputs[0], out.inputs[0])
GATE = 3.2
def moment(T):   # every one has its own clip at its own second: each is posed alone and its pose kept
    q = ("idle", 0) if T < 0 else ("open", T) if T < 5 else ("opened", (T - 5) % 12) if T < 20 else ("close", min(3.6, T - 20.9)) if T > 20.9 else ("opened", 0); g = (None, 0) if T < GATE or T > 21.1 else ("open", T - GATE) if T < GATE + 2.2 else ("idle", (T - GATE - 2.2) % 12) if T < 20 else ("close", min(1.1, T - 20)); pose = {}
    for n, (ar, me, A) in ALIVE.items():
        clip, sec = q if n.startswith("altar") else g; me.hide_render = clip is None
        if clip is None: continue
        a = A[clip]; ar.animation_data_create(); ar.animation_data.action = a; ar.animation_data.action_slot = a.slots[0]
        for t in ar.animation_data.nla_tracks: t.mute = True
        f = a.frame_range[0] + sec * S.render.fps; S.frame_set(int(f), subframe=f % 1); pose[n] = {b.name: b.matrix_basis.copy() for b in ar.pose.bones}; ar.animation_data.action = None
    for n in pose:
        for b in ALIVE[n][0].pose.bones: b.matrix_basis = pose[n][b.name]
    bpy.context.view_layer.update(); GL.data.energy = 0 if g[0] is None else 700 * min(1, sec) if g[0] == "open" else 700 * (1 - sec / 1.1) if g[0] == "close" else 700
def lamp(p, e, c, r): d = bpy.data.lights.new("l", "POINT"); d.energy = e; d.color = c; d.shadow_soft_size = r; o = bpy.data.objects.new("l", d); o.location = p; S.collection.objects.link(o); return o
lamp((6.4, -.6, 4.6), 420, (1, .77, .56), .4); lamp((5.6, 1.5, 1.7), 130, (1, .45, .14), .3); lamp((5.6, 5.1, 4.4), 260, (1, .4, .12), .4); lamp((1.1, 1.5, 7.5), 600, (.62, .78, 1), .6); lamp((-7, 3, 8), 900, (.6, .76, 1), 1); lamp((13, 12, 8), 900, (.6, .76, 1), 1); lamp((-5, 16, 7), 700, (1, .7, .42), 1); lamp((2, -7, 6), 600, (1, .78, .55), 1); lamp((14, -3, 7), 700, (.6, .76, 1), 1)
GL = lamp((5.8, 4.6, 3.3), 0, (1, .20, .07), .8)
w = bpy.data.worlds.new("w"); S.world = w; w.use_nodes = True; next(n for n in w.node_tree.nodes if n.type == "BACKGROUND").inputs[0].default_value = (.02, .025, .03, 1)
cam = bpy.data.cameras.new("c"); co = bpy.data.objects.new("c", cam); S.collection.objects.link(co); S.camera = co; cam.sensor_fit = "VERTICAL"; cam.sensor_height = 24
S.render.engine = "CYCLES"; S.cycles.samples = 24; S.cycles.transparent_max_bounces = 32; S.cycles.use_denoising = True; S.render.threads_mode = "FIXED"; S.render.threads = 6; S.render.resolution_x, S.render.resolution_y = 1120, 630
VIEWS = {"wide": (2.6, 3.5, 42, 50, 40), "near": (4.2, 2.2, 15.5, 48, 38), "wall": (-8, 17, 15.5, 48, 38)}
if TIMES != [-1.]: VIEWS = {f"t{T:g}": (5.6, 5.2, 16.5, 48, 38) for T in TIMES}; S.render.resolution_x, S.render.resolution_y = 800, 520
if OUT.endswith("close"): VIEWS = {f"t{T:g}": (J["altar"][0], J["altar"][1] + 3.0, 7.2, 40, 38) for T in TIMES}   # CLOSE: the Reliquary alone
if ARENA: g = J["gate"]; ALIVE["altar"][1].scale = ALIVE["altar_light"][1].scale = (0, 0, 0); GL.location = (g[0], g[1] - 1.3, 3.3); VIEWS = {"t9": (g[0], g[1] - 6, 30, 48, 40)}
for nm, (cx, cy, dist, pit, fv) in VIEWS.items():
    moment(float(nm[1:]) if TIMES != [-1.] else -1); p = math.radians(pit); co.location = (cx, cy - dist * math.cos(p), dist * math.sin(p)); co.rotation_euler = (math.pi / 2 - p, 0, 0); cam.lens = 12 / math.tan(math.radians(fv / 2)); S.render.filepath = f"{OUT}_{nm}.png"; bpy.ops.render.render(write_still=True)
