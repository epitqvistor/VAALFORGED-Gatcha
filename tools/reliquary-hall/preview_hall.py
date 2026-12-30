"""The hall as the game gets it: the exported pieces with their shared pictures, what moves, and the lamps. Faces seen from behind are left out, as in the game.
usage: blender -b --factory-startup -P preview_hall.py -- <dir of hall.py> <out prefix> <view=seconds,...> [width] [samples]
views: wide, game, near, left, right, front, fallen, gate; seconds after the gate is opened, -1: at rest"""
import bpy, sys, json, math
from mathutils import Matrix, Vector
D, OUT, WHAT, *more = sys.argv[sys.argv.index("--") + 1:]; W = int(more[0]) if more else 1280; SP = int(more[1]) if len(more) > 1 else 24; H = json.load(open(D + "/hall.json"))
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.preferences.addon_enable(module="io_scene_gltf2"); S = bpy.context.scene; S.render.fps = 30; q = 1 / math.sqrt(2) / 100; B = Matrix(((-q, q, 0, 0), (q, q, 0, 0), (0, 0, .01, 0), (0, 0, 0, 1)))
def bring(n): old = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f"{D}/{n}.glb"); return [o for o in bpy.data.objects if o not in old]
def front(m):
    t = m.node_tree; out = next(k for k in t.nodes if k.type == "OUTPUT_MATERIAL"); src = out.inputs[0].links[0].from_socket; g = t.nodes.new("ShaderNodeNewGeometry"); mx = t.nodes.new("ShaderNodeMixShader"); e = t.nodes.new("ShaderNodeBsdfTransparent"); t.links.new(g.outputs["Backfacing"], mx.inputs[0]); t.links.new(src, mx.inputs[1]); t.links.new(e.outputs[0], mx.inputs[2]); t.links.new(mx.outputs[0], out.inputs[0])
MAT = {}
for n in H["materials"]: o = next(o for o in bring("master_" + n) if o.type == "MESH"); MAT[n] = o.data.materials[0]; front(MAT[n]); bpy.data.objects.remove(o)
tris = 0
for p in H["pieces"]:
    o = next(o for o in bring(p["name"]) if o.type == "MESH"); me = o.data; tris += len(me.polygons)
    for i, m in enumerate(me.materials): me.materials[i] = MAT[m.name.split(".")[0]]
    o.matrix_world = Matrix.Translation((*p["at"], 0)) @ B
print("EYE triangles of the hall", tris)
SHINE = {"swirl": (1, .11, .028, 2.4), "threads": (1, .30, .10, 1.3), "rim": (1, .22, .055, 2.8), "veins": (1, .24, .05, 2.6), "core": (1, .22, .045, 2.6), "ember": (1, .26, .06, .9), "coals": (1, .20, .035, 3.4), "heat": (1, .27, .06, .9), "flame": (1, .62, .24, 2.4), "halo": (1, .42, .12, .30)}; ALIVE = {}; gp = next(p for p in H["pieces"] if p["name"] == "ring")["at"]
for n in ("altar", "altar_light", "gate", "gate_light"):
    acts = set(bpy.data.actions); new = bring(n); ar = next(o for o in new if o.type == "ARMATURE"); me = max((o for o in new if o.type == "MESH" and "Ico" not in o.name), key=lambda o: len(o.data.polygons)); r = bpy.data.objects.new("r", None); S.collection.objects.link(r); print("EYE", n, len(me.data.polygons), "triangles", len(ar.data.bones), "bones")
    for o in new:
        if o.parent is None: o.parent = r
        if o.type == "MESH" and o is not me: o.hide_render = True
    r.matrix_world = Matrix.Translation((*(gp if n.startswith("gate") else (0, 0)), 0)) @ B; ALIVE[n] = (ar, me, {a.name.split(".")[0].split("_")[0]: a for a in bpy.data.actions if a not in acts})
    for m in me.data.materials:
        c = SHINE.get(m.name.split(".")[0])
        if c:
            t = m.node_tree; em = next(k for k in t.nodes if k.type == "BSDF_PRINCIPLED").inputs["Emission Color"]; src = em.links[0].from_socket; out = next(k for k in t.nodes if k.type == "OUTPUT_MATERIAL"); e = t.nodes.new("ShaderNodeEmission"); mu = t.nodes.new("ShaderNodeMixRGB"); mu.blend_type = "MULTIPLY"; mu.inputs[0].default_value = 1; mu.inputs[2].default_value = (*c[:3], 1); t.links.new(src, mu.inputs[1]); t.links.new(mu.outputs[0], e.inputs[0]); e.inputs[1].default_value = c[3]
            tr = t.nodes.new("ShaderNodeBsdfTransparent"); ad = t.nodes.new("ShaderNodeAddShader"); t.links.new(e.outputs[0], ad.inputs[0]); t.links.new(tr.outputs[0], ad.inputs[1]); t.links.new(ad.outputs[0], out.inputs[0])
        front(m)
GATE = 3.2
def moment(T):
    c = ("idle", 0) if T < 0 else ("open", T) if T < 5 else ("opened", (T - 5) % 12) if T < 20.9 else ("close", min(3.6, T - 20.9)); g = (None, 0) if T < GATE or T > 21.1 else ("open", T - GATE) if T < GATE + 2.2 else ("idle", (T - GATE - 2.2) % 12) if T < 20 else ("close", min(1.1, T - 20)); pose = {}
    for n, (ar, me, A) in ALIVE.items():
        clip, sec = c if n.startswith("altar") else g; me.hide_render = clip is None
        if clip is None: continue
        a = A[clip]; ar.animation_data_create(); ar.animation_data.action = a; ar.animation_data.action_slot = a.slots[0]
        for t in ar.animation_data.nla_tracks: t.mute = True
        f = a.frame_range[0] + sec * 30; S.frame_set(int(f), subframe=f % 1); pose[n] = {b.name: b.matrix_basis.copy() for b in ar.pose.bones}; ar.animation_data.action = None
    for n in pose:
        for b in ALIVE[n][0].pose.bones: b.matrix_basis = pose[n][b.name]
    GL.data.energy = 0 if g[0] is None else 260
def lamp(p, e, c, r): d = bpy.data.lights.new("l", "POINT"); d.energy = e; d.color = c; d.shadow_soft_size = r; o = bpy.data.objects.new("l", d); o.location = p; S.collection.objects.link(o); return o
WATT = {"niche": ((1, .25, .065), 45), "behind": ((1, .28, .09), 70), "candle": ((1, .5, .2), 60), "key": ((1, .82, .66), 420), "cold": ((.55, .72, 1), 420), "near": ((1, .82, .65), 150), "under": ((1, .4, .13), 60)}
for p in H["pieces"]:
    for x, y, z, k in p.get("lamps") or []: lamp((x, y, z), WATT[k][1], WATT[k][0], .25)
GL = lamp((gp[0], gp[1] - 1, 2.4), 0, (1, .22, .08), .6); w = bpy.data.worlds.new("w"); S.world = w; w.use_nodes = True; next(n for n in w.node_tree.nodes if n.type == "BACKGROUND").inputs[0].default_value = (.012, .014, .018, 1)
cam = bpy.data.cameras.new("c"); co = bpy.data.objects.new("c", cam); S.collection.objects.link(co); S.camera = co; cam.sensor_fit = "VERTICAL"; cam.sensor_height = 24
S.render.engine = "CYCLES"; S.cycles.device = "CPU"; S.cycles.samples = SP; S.cycles.transparent_max_bounces = 24; S.cycles.max_bounces = 3; S.cycles.use_denoising = True; S.render.threads_mode = "FIXED"; S.render.threads = 8; S.render.use_persistent_data = True; S.render.resolution_x, S.render.resolution_y = W, W * 9 // 16; S.view_settings.view_transform = "AgX"; S.view_settings.exposure = .6
V = {"wide": (0, .8, 23, 48, 40), "game": (0, 0, 15.5, 48, 38), "near": (0, 1.6, 9.5, 44, 38), "left": (-5.2, 2.2, 9.5, 40, 38), "right": (5.2, 2.2, 9.5, 40, 38), "front": (0, -5.6, 12, 48, 38), "fallen": (-3.4, -4.6, 8, 48, 38), "gate": (0, 4.2, 8.5, 36, 38), "hands": (0, .2, 5.6, 42, 38)}
for one in WHAT.split(","):
    nm, T = (one.split("=") + ["-1"])[:2]; cx, cy, dist, pit, fv = V[nm]; moment(float(T)); p = math.radians(pit); co.location = (cx, cy - dist * math.cos(p), 1 + dist * math.sin(p)); co.rotation_euler = (math.pi / 2 - p, 0, 0); cam.lens = 12 / math.tan(math.radians(fv / 2)); S.render.filepath = f"{OUT}_{nm}{'' if float(T) < 0 else '_' + T}.png"; bpy.ops.render.render(write_still=True); print("EYE", nm, T, flush=True)
