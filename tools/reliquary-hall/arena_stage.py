"""The arena's dais and ring as one thing that moves: it sinks into the floor when the fight begins and comes up again when the boss is dead.
usage: blender -b --factory-startup -P arena_stage.py -- <glb dir of models.py, with arena_ring.glb of hall.py beside its files>      writes stage.glb and stage_clips.json there; build_mod.py takes them
The game cannot change the height of the floor, so in the arena the dais is pressed flat: its steps are two centimetres high, its bronze and runes stay. The ring's
posts are drawn down to the floor for that. Points are in the game's axes already (a hundred to a metre), as models.py left them."""
import bpy, sys, json, math, numpy as np
from mathutils import Vector, Matrix
D = sys.argv[sys.argv.index("--") + 1]; HERE = __file__.replace("\\", "/").rsplit("/", 1)[0]; J = json.load(open(HERE + "/layout.json")); PIECES = json.load(open(D + "/pieces.json"))
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.preferences.addon_enable(module="io_scene_gltf2"); S = bpy.context.scene; S.render.fps = 30
CELL = 250 / 23; MID = 218.5; q2 = math.sqrt(2); gx, gy = (u - v for u, v in zip(J["gate"], J["middle"])); GA, GB = round(MID + (gx + gy) / q2 * 100 / CELL), round(MID + (gy - gx) / q2 * 100 / CELL)
FLAT = .06
def bring(n, bone, at):
    old = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f"{D}/{n}.glb"); o = next(o for o in bpy.data.objects if o not in old and o.type == "MESH"); me = o.data; me.transform(o.matrix_world); o.parent = None; o.matrix_world = Matrix(); me.transform(Matrix.Translation(at)); g = o.vertex_groups.new(name=bone); g.add(range(len(me.vertices)), 1, "REPLACE"); return o
os_ = [bring(n, "dais", ((b - GB) * CELL, (a - GA) * CELL, 0)) for n, a, b, *_ in PIECES if n.startswith("dais")]; r = bring("arena_ring", "ring", (0, 0, 0)); os_.append(r)
low = min(v.co.z for v in r.data.vertices); posts = 0; print("EYE ring from", round(low, 1), "to", round(max(v.co.z for v in r.data.vertices), 1), "dais", [round(f(v.co.z for o in os_[:-1] for v in o.data.vertices), 1) for f in (min, max)])
for o in os_[:-1]:
    for v in o.data.vertices: v.co.z = v.co.z * FLAT + 2 if v.co.z > 1 else -12
for v in r.data.vertices:
    x, y = (v.co.y - v.co.x) / q2 / 100, (v.co.x + v.co.y) / q2 / 100    # metres on the screen's axes
    if abs(abs(x) - 2.22) < .7 and abs(y) < .8 and v.co.z < 9: v.co.z = -12; posts += 1
print("EYE feet drawn down", posts); assert posts
for o in bpy.data.objects: o.select_set(o in os_)
bpy.context.view_layer.objects.active = os_[0]; bpy.ops.object.join(); o = bpy.context.object; o.name = o.data.name = "stage"
for x in [x for x in bpy.data.objects if x is not o]: bpy.data.objects.remove(x)
first = {}; kind = [first.setdefault(m.name.split(".")[0], i) for i, m in enumerate(o.data.materials)]; keep = sorted(first.values()); ix = [keep.index(kind[p.material_index]) for p in o.data.polygons]; mats = [o.data.materials[i] for i in keep]   # nine times the same three materials
o.data.materials.clear(); [o.data.materials.append(m) for m in mats]; o.data.polygons.foreach_set("material_index", ix)
ad = bpy.data.armatures.new("stage_rig"); ar = bpy.data.objects.new("stage_rig", ad); S.collection.objects.link(ar); bpy.context.view_layer.objects.active = ar; bpy.ops.object.mode_set(mode="EDIT")
ax, ay = (u - v for u, v in zip(J["altar"], J["gate"])); DUST = {f"d{i}": ((ay + y - ax - x) / q2 * 100, (ax + x + ay + y) / q2 * 100, 6) for i in range(8) for x, y in [(5.6 * math.cos(i * math.pi / 4), 5.6 * math.sin(i * math.pi / 4))]}   # where dust comes up
for n in ("root", "dais", "ring", *DUST):
    e = ad.edit_bones.new(n); e.head = DUST.get(n, (0, 0, 0)); e.tail = e.head + Vector((0, 10, 0)); e.roll = 0
    if n != "root": e.parent = ad.edit_bones["root"]
bpy.ops.object.mode_set(mode="OBJECT"); o.parent = ar; m = o.modifiers.new("rig", "ARMATURE"); m.object = ar; ar.animation_data_create()
sm = lambda x: (lambda q: q * q * (3 - 2 * q))(min(1., max(0., x))); DEEP = {"ring": 720., "dais": 80.}; rest = {n: ad.bones[n].matrix_local.copy() for n in DEEP}
def down(clip, t, n):   # 0 stands, 1 is gone
    if clip in ("stand", "sunk"): return float(clip == "sunk")
    if clip == "sink": return sm((t - .35) / 2.1) ** 1.5 if n == "ring" else sm((t - 1.9) / 1.1)
    return 1 - (sm((t - .1) / .9) if n == "dais" else 1 - (1 - sm((t - .7) / 2.6)) ** 1.3)
CLIPS = {"stand": 1., "sink": 3.2, "sunk": 1., "rise": 3.6}
for clip, sec in CLIPS.items():
    N = round(sec * 30); ac = bpy.data.actions.new(clip); ac.use_fake_user = True; sl = ac.slots.new(id_type="OBJECT", name=ar.name); ar.animation_data.action = ac; ar.animation_data.action_slot = sl
    for n in DEEP:
        pb = ar.pose.bones[n]; pb.rotation_mode = "QUATERNION"
        for f in range(N + 1):
            t = f / 30; k = down(clip, t, n); moving = 0 < k < 1; shake = (1.6 * math.sin(f * 2.7) if moving else 0); tilt = math.radians(.35 * math.sin(f * 1.9)) if moving and n == "ring" else 0
            w = Matrix.Translation((shake, -shake * .6, -DEEP[n] * k)) @ Matrix.Rotation(tilt, 4, (1, 1, 0)); pb.matrix_basis = rest[n].inverted() @ w @ rest[n]
            for p in ("location", "rotation_quaternion", "scale"): pb.keyframe_insert(p, frame=f)
bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); ar.select_set(True)
bpy.ops.export_scene.gltf(filepath=f"{D}/stage.glb", export_format="GLB", use_selection=True, export_yup=True, export_animations=True, export_animation_mode="ACTIONS", export_force_sampling=True, export_optimize_animation_size=False, export_anim_slide_to_zero=True, export_skins=True, export_all_influences=False, export_morph=False, export_tangents=True, export_rest_position_armature=True)
json.dump({c: {"playback": "loop" if c in ("stand", "sunk") else "once"} for c in CLIPS}, open(f"{D}/stage_clips.json", "w")); print("EYE stage points", len(o.data.vertices), "materials", [m.name for m in o.data.materials])
