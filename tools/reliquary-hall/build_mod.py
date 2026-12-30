"""Makes the mod's game files: models (.glb to .fmt), props (.ao with walls, steps and lamps), what moves (.glb to .smd, .ast and .ot) and the rooms
of the hall and of the arena behind the gate.
usage: python -I build_mod.py <glb dir of models.py: the arena> <glb dir of hall.py: the hall and what moves> <work dir>     Reads the stock room from the install's game-files.zip, writes only into the mod."""
import sys, os, json, math, shutil, subprocess, zipfile, hashlib, glob, struct, zlib
from concurrent.futures import ThreadPoolExecutor
GLB, HALL, WORK = sys.argv[1:4]; HERE = os.path.dirname(os.path.abspath(__file__)); ID = "vaalforged-reliquary-hall"; MOD = os.path.join(os.path.dirname(os.path.dirname(HERE)), "mods", ID); ROOT = os.path.abspath(HERE + "/../../..")
EXE = ROOT + "/build/LocalExile-ClientExtender-1.8.1/src/LocalExile.Client.AssetPipeline/bin/Release/net10.0/LocalExile.Client.AssetPipeline.exe"
ART = f"Art/Mods/{ID}"; TER = f"Metadata/Terrain/Mods/{ID}"; J = json.load(open(HERE + "/layout.json")); CELL = 250 / 23; MID = 218.5; q2 = math.sqrt(2)
def ground(x, y): return ((x + y) / q2 * 100 / CELL, (y - x) / q2 * 100 / CELL)              # metres on the screen's axes to cells
def place(x, y): a, b = ground(x - J["middle"][0], y - J["middle"][1]); return round(MID + a), round(MID + b)
def text(rel, s, both=True):
    for side in ("client-assets", "files") if both else ("client-assets",):
        p = f"{MOD}/{side}/{rel}"; os.makedirs(os.path.dirname(p), exist_ok=True); open(p, "wb").write(b"\xff\xfe" + s.replace("\r\n", "\n").replace("\n", "\r\n").encode("utf-16le"))
# ---- models
PIECES = json.load(open(GLB + "/pieces.json")); names = sorted({m[0] for m in J["models"] + PIECES if m[0] != "ring"}); H = json.load(open(HALL + "/hall.json")); MASTERS = ["master_" + m for m in H["materials"]]; HP = [p["name"] for p in H["pieces"]]; conv = WORK + "/conv"; shutil.rmtree(conv, ignore_errors=True)
MISC = f"Metadata/MiscellaneousObjects/Mods/{ID}"; LIVE = {"altar": "HollowReliquary", "altar_light": "HollowReliquaryLight", "gate": "HollowGate", "gate_light": "HollowGateLight", "stage": "HollowStage"}
OFFERING = f"{MOD}/client-assets/{ART}/offering.bin"; offering = open(OFFERING, "rb").read() if os.path.exists(OFFERING) else None   # the window's pictures, made by pack_offering.py, lie in the same folder
for d in (f"{MOD}/client-assets/{ART}", f"{MOD}/client-assets/{TER}", f"{MOD}/files/{TER}", f"{MOD}/client-assets/{MISC}"): shutil.rmtree(d, ignore_errors=True)
def convert(n):
    o = subprocess.run([EXE, "convert-glb-smd" if n in LIVE else "convert-glb-fmt", "--in", f"{HALL if n in MASTERS + HP or n in LIVE and n != 'stage' else GLB}/{n}.glb", "--out", f"{conv}/{n}", "--name", "hall" if n in MASTERS + HP else n, "--art-base", ART, "--no-ao", "--textures"] + (["--clips", f"{GLB if n == 'stage' else HALL}/{n}_clips.json"] if n in LIVE else []), capture_output=True, text=True)
    return n, o.returncode, o.stdout + o.stderr
with ThreadPoolExecutor(10) as ex:
    for n, bad, o in ex.map(convert, names + MASTERS + HP + list(LIVE)):
        if bad: sys.exit(n + "\n" + o)
seen = {}; same = {}; keep = []   # the same picture under two names is kept once
for n in names + MASTERS + HP + list(LIVE):   # a piece of the hall gives only its model: its materials are the masters'
    for f in sorted(glob.glob(f"{conv}/{n}/**/*", recursive=True)):
        if not os.path.isfile(f): continue
        rel = os.path.relpath(f, f"{conv}/{n}").replace("\\", "/")
        if n in MASTERS + HP and (".fmt" in rel) != (n in HP): continue
        if n in HP: rel = rel.replace("/hall.fmt", f"/{n}.fmt")
        if rel.endswith(".dds"):
            h = hashlib.sha256(open(f, "rb").read()).hexdigest()
            if h in seen: same[rel] = seen[h]; continue
            seen[h] = rel
        keep.append((f, rel))
heavy = [rel for f, rel in keep if rel.endswith(".dds") and open(f, "rb").read(132)[84:88] == b"DX10" and open(f, "rb").read(132)[128] == 28]   # relief and shine come out unpacked (4 bytes a dot): BC7 is a quarter of that
SHINE = {"swirl": [1.0, .11, .028, 2.4], "threads": [1.0, .30, .10, 1.3], "rim": [1.0, .22, .055, 2.8], "veins": [1.0, .24, .05, 2.6], "core": [1.0, .22, .045, 2.6], "ember": [1.0, .26, .06, .9], "coals": [1.0, .20, .035, 3.4], "heat": [1.0, .27, .06, .9], "flame": [1.0, .62, .24, 2.4], "halo": [1.0, .42, .12, .30]}
def pack(rel):
    f = next(f for f, r in keep if r == rel); src = conv + "/png/" + os.path.basename(rel)[:-4]; b = open(f, "rb").read(); w, h = int.from_bytes(b[16:20], "little"), int.from_bytes(b[12:16], "little"); os.makedirs(conv + "/png", exist_ok=True)
    row = [b[148 + y * w * 4:148 + (y + 1) * w * 4] for y in range(h)]
    row = b"".join(b"\0" + r for r in row); ch = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    open(src + ".png", "wb").write(b"\x89PNG\r\n\x1a\n" + ch(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)) + ch(b"IDAT", zlib.compress(row, 1)) + ch(b"IEND", b""))
    o = subprocess.run([EXE, "convert-dds", "--in", src + ".png", "--out", f, "--format", "bc7"], capture_output=True, text=True)
    if o.returncode: sys.exit(o.stdout + o.stderr)
with ThreadPoolExecutor(4) as ex: list(ex.map(pack, heavy))
for f, rel in keep:
    if rel.endswith(".dds.header") and rel[:-7] in same: continue
    if any(k in rel for k in ("gate_void_dxt1", "gate_void_normal", "gate_void_mr")): continue   # its material has no use for them
    p = f"{MOD}/client-assets/{rel}"; os.makedirs(os.path.dirname(p), exist_ok=True); b = open(f, "rb").read()
    if rel.endswith(".mat"):
        b = b.replace("Uncompressed".encode("utf-16le"), "BC7".encode("utf-16le"))
        for a, c in same.items(): b = b.replace(a.encode("utf-16le"), c.encode("utf-16le"))
        lift = next((v for k, v in {"altar_reliquary": .10, "altar_hand": .06}.items() if rel.endswith(k + ".mat")), 0)
        if lift:   # a little of their own colour stays visible in the shade: the game's own node for it
            m = json.loads(b.decode("utf-16le").lstrip("\ufeff")); q = lambda name, v: {"name": name, "parameters": [{"value": v}]}
            m["graphinstances"].append({"parent": "Metadata/Effects/Graphs/General/AddAlbedoToEmissive.fxgraph", "custom_parameters": [q("Emissive Strengh", 0.0), q("Amount of Flat Emissive", lift)]}); b = json.dumps(m, separators=(",", ":")).encode("utf-16le")
        if rel.endswith("gate_void.mat"):   # the depth: no lamp may light it, or it turns brown (the stone's own graph always mirrors a little). As the game's League_Betrayal spark.mat
            t = rel[:-4] + "_emissive.dds"; G = "Metadata/Effects/Graphs/General/"
            b = json.dumps({"version": 4, "textures": [{"filename": t, "format": "DXT1", "count": 1}], "defaultgraph": {"version": 3, "overriden_blend_mode": "Opaque"}, "graphinstances": [{"parent": G + "BasicColour.fxgraph", "custom_parameters": [{"name": "base_color_texture", "parameters": [{"path": t, "srgb": True}, {}]}]}, {"parent": G + "NoLighting.fxgraph"}]}, separators=(",", ":")).encode("utf-16le")
        shine = next((v for k, v in SHINE.items() if rel.endswith(f"_{k}.mat")), None)
        if shine:   # what only shines: the game's additive graphs, brightness from the picture
            q = lambda name, v: {"name": name, "parameters": [v]}; em = same.get(rel[:-4] + "_emissive.dds", rel[:-4] + "_emissive.dds"); F = "Metadata/Effects/Graphs/General/"
            b = json.dumps({"version": 4, "graphinstances": [{"parent": F + "PBR_Utility/FXLit_Init.fxgraph", "custom_parameters": [{"name": n, "parameters": [{}]} for n in ("Albedo Color Override", "Subsurface Color Override", "Subsurface RGB Translucency")]}, {"parent": F + "ForceAdditive.fxgraph"}, {"parent": F + "DisableZWrites.fxgraph"},
                {"parent": F + "ColorCorrection/EmissiveAdd_Tex.fxgraph", "custom_parameters": [q("00. Luma Tex", {"path": em, "srgb": False}), q("03. Color Multi", {"value": shine})]}, {"parent": F + "HDR.fxgraph"}]}, separators=(",", ":")).encode("utf-16le")
    open(p, "wb").write(b)
# ---- props: what stops the player, what lifts them, what gives light. Metres round the prop, on the screen's axes
def tri(kind, pts): return f'\t{kind} = "' + " ".join(f"{c:.2f}" for p in pts for c in ground(*p)) + '"'
def circle(kind, x, y, r): a, b = ground(x, y); return f'\t{kind} = "{a:.2f} {b:.2f} {r * 100 / CELL:.2f}"'
def stop(x, y, r, shots=True): return [circle(k, x, y, r) for k in ("walk_circle", "proj_circle")[:1 + shots]]
def lamp(x, y, z, colour, radius):
    a, b = ground(x, y); return f'\t\tlight = "point_light"\n\t\t\tstate = ""\n\t\t\t\tcolour = "{colour}"\n\t\t\t\tposition = "{a * CELL:.0f} {b * CELL:.0f} {-z * 100:.0f}"\n\t\t\t\tradius = {radius}\n\t\t\t\tpenumbra_dist = 0.5\n\t\t\t\tpenumbra_radius = 0.01'
MX, MY = J["middle"]
def bay(i, ox, oy):   # the ground under one of the wall's 18 parts, three slices of it, round that part's own place
    o = []; p = lambda r, t: (MX + r * math.cos(t) - ox, MY + r * math.sin(t) - oy)
    for k in range(3):
        a, b = ((i + (k + d) / 3) * math.pi / 9 for d in (0, 1))
        for t in ([p(20.2, a), p(23.4, a), p(20.2, b)], [p(20.2, b), p(23.4, a), p(23.4, b)]): o += [tri("walk_tri", t), tri("proj_tri", t)]
    return o
def metres(p): a, c = place(*p); a, c = (a - MID) * CELL / 100, (c - MID) * CELL / 100; return MX + (a - c) / q2, MY + (a + c) / q2   # where a thing really stands: on a whole cell
HULL = {"column": stop(0, 0, 1.2), "column_broken": stop(0, 0, 1.2), "column_stump": stop(0, 0, 1.2, False)} | {n: bay(int(n[5:]), x, y) for n, _, _, x, y in PIECES if n.startswith("wall_")}
WARM, EMBER, COLD = "2.4 1.15 0.42", "1.9 0.62 0.18", "0.42 0.56 0.78"
LAMP = {}
# the arena's own light hangs over the slabs nearest to these places (metres round its middle)
model = {n: n for n in names}; stand = [list(p[:3]) for p in PIECES]
def hang(stand, name, lamps):
    for k, (x, y, h, c, rad) in enumerate(lamps):
        i = min((i for i, p in enumerate(PIECES) if stand[i][0] == "floor"), key=lambda i: math.hypot(PIECES[i][3] - MX - x, PIECES[i][4] - MY - y)); n = f"{name}{k}"; stand[i][0] = n; model[n] = "floor"; LAMP[n] = [lamp(MX + x - PIECES[i][3], MY + y - PIECES[i][4], h, c, rad)]
stand2 = stand; RED = "1.15 0.36 0.16"; hang(stand2, "floor_ember", ((-11, 3, 7, RED, 1500), (11, 3, 7, RED, 1500), (0, -3, 9, "0.62 0.60 0.66", 1700), (-7, -11, 7, COLD, 1300), (7, -11, 7, COLD, 1300)))
# the hall (hall.py): each piece with what stops the player there, the steps under the Cube, and its lamps
LIT = {"niche": ("2.6 0.62 0.15", 300), "behind": ("1.5 0.42 0.13", 520), "candle": ("2.0 1.02 0.42", 620), "key": ("1.75 1.45 1.18", 1150), "cold": (COLD, 1250), "near": ("1.55 1.28 1.02", 820), "under": ("1.8 0.72 0.24", 420)}
for p in H["pieces"]:
    n, (ox, oy) = p["name"], p["at"]; at = lambda q: (q[0] - ox, q[1] - oy); model[n] = n; hull = []
    for t in p.get("tris", []): hull += [tri(k, [at(q) for q in t]) for k in ("walk_tri", "proj_tri")[:1 if n.startswith("floor") else 2]]
    for x, y, r, shots in p.get("circles", []): hull += stop(*at((x, y)), r, bool(shots))
    if p.get("steps"): hull += ["\theight_circle = \"{:.2f} {:.2f} {} {:.2f}\"".format(*ground(-ox, -oy), h, r * 100 / CELL) for h, r in ((3, 4.02), (6, 3.22), (9, 2.62))]
    if hull: HULL[n] = hull
    if p.get("lamps"): LAMP[n] = [lamp(*at((x, y)), z_, *LIT[k]) for x, y, z_, k in p["lamps"]]
for n in model:
    hull = "Hull\n{\n" + "\n".join(HULL[n]) + "\n}\n\n" if n in HULL else ""; lights = "\n\tLights\n\t{\n" + ("\t\tdisable_mesh_lights = true\n" + "\n".join(LAMP[n]) + "\n" if n in LAMP else "") + "\t}\n"
    text(f"{TER}/Objects/{n}.ao", f'version 3\nextends "Metadata/FmtParent"\n\n{hull}client\n{{\n\tFixedMesh\n\t{{\n\t\tfixed_mesh = "{ART}/{model[n]}.fmt"\n\t}}\n{lights}}}\n')
# ---- the room and what leads to it
z = zipfile.ZipFile(json.load(open(ROOT + "/vaalytics.config.json"))["localExileInstall"] + "/Data/game-files.zip"); low = {n.lower(): n for n in z.namelist()}
arm = z.read(low["metadata/terrain/missions/hideouts/blankblack/rooms/hideout.arm"]).decode("utf-16").splitlines()
at = next(i for i, l in enumerate(arm) if l.endswith('"default"')); first = next(i for i, l in enumerate(arm) if '.ao"' in l); last = max(i for i, l in enumerate(arm) if '.ao"' in l)
# the arena: the same floor and wall. Its dais with the ring is one moving thing (arena_stage.py), which the server places and sinks for the fight
SHX, SHY = J["arena_shift"]; obj = lambda x, y, turn, ao, kind, height="0": f'{x} {y} {turn:g} 0 0 {math.sin(turn / 2):.6g} {math.cos(turn / 2):.6g} 0 0 {height} 1 "{ao}" "Metadata/MiscellaneousObjects/{kind}"'   # "1 0": our own models stand at height 0. Without it the game puts a model on the ground under its origin, which the dais has raised
def room(name, spawn, lines):
    a = list(arm); a[at] = "{} {} 2.18166 \"default\"".format(*place(*spawn)); text(f"{TER}/Rooms/{name}.arm", "\n".join(a[:first] + lines + a[last + 1:]) + "\n"); return a[at]
prop = lambda n, x, y, k=0: obj(x, y, k * 1.7 % 6.28 if n.startswith("column") else 0, f"{TER}/Objects/{n}.ao", "Doodad", "1 0")
lines = [obj(*place(*J["hall"]["waypoint"]), 0, "Metadata/Terrain/Missions/Hideouts/Objects/WaypointVariants/waypointcore_reliquary.ao", "Waypoint")] + [prop(p["name"], *p["cell"]) for p in H["pieces"]]
arrive = room("hall", J["hall"]["spawn"], lines); ga, gb = place(*J["gate"]); sa, sb = round((SHX + SHY) / q2 * 100 / CELL), round((SHY - SHX) / q2 * 100 / CELL); LOW = [m for m in J["models"] if m[0].startswith("column")]
lines2 = [prop("column_stump" if y < 16 else n, *place(x, y), k + 3) for k, (n, x, y) in enumerate(LOW)] + [prop(n, a, c) for n, a, c in stand2 if not n.startswith("dais")]; room("arena", J["arena_spawn"], lines2)
for d, name, dgr in (("", "hall", "AllBlack/Graphs/black_test.dgr"), ("Arena/", "arena", "ParticleShower/Graphs/particleshower.dgr")):
    text(f"{TER}/{d}generate.rs", f'version 2\n\n"{TER}/Rooms/{name}.arm"\n')
    text(f"{TER}/{d}master.tsi", f'version 3\nStoreyHeight\t16\nRoomUnitSize\t7\nOuterBufferSize 6\nOuterGroundType "Metadata/Terrain/impassable_ground.gt"\nRoomSet\t\t\t"generate.rs"\nFillTiles\t\t"random_fill_tiles.gft"\nTileSet\t\t\t"tiles.tst"\nMaterialsList\t"materials.mtd"\n')
    text(f"Metadata/Terrain/TestAreas/{dgr}", f'version 19\nSize: 3 3\nMasterFile: "{TER}/{d}master.tsi"\nNodes: 1\nEdges: 0\n""\n""\n""\nDefault%: 0 0 0\n12 10 0 "hideout" I 1 "default" 100 0 N\n')
for n in ("random_fill_tiles.gft", "tiles.tst", "materials.mtd"):
    q = low.get("metadata/terrain/missions/hideouts/blankblack/" + n); b = z.read(q) if q else open(f"{WORK}/stock/Metadata_Terrain_Missions_Hideouts_BlankBlack_{n}", "rb").read(); [text(f"{TER}/{d}{n}", b.decode("utf-16")) for d in ("", "Arena/")]
# the arena's light: the hall's, with an ember haze for the cold one. It takes the place of the file of the stock test area which the arena copies; no
# other area uses that one, and the area's row may not name another (LocalExile compares the rows of both sides, and sets no references in them)
e = json.loads(open(f"{WORK}/stock/Metadata_EnvironmentSettings_Labyrinth_Crypt.env", "rb").read().decode("utf-16")); f = e["fog"]; f["linear_fog_colour"] = [.0125, .0060, .0042]; f["exp_fog_colour"] = [.0185, .0086, .0060]; e["player_light"]["colour"] = [1.0, .74, .47]
os.makedirs(f"{MOD}/client-assets/Metadata/EnvironmentSettings", exist_ok=True); open(f"{MOD}/client-assets/Metadata/EnvironmentSettings/ParticleShower.env", "wb").write(b"\xff\xfe" + json.dumps(e, indent=2).encode("utf-16le"))
# ---- what moves: the object types the server makes. Its states are the clips; the client plays the next one when a state changes
def living(name, states, size, box, label, ao_lights, more=""):   # without a label: only seen (the game draws nothing without Render). The mouse finds nothing there and the game draws no line round it
    n = next(k for k, v in LIVE.items() if v == name)
    text(f"{MISC}/{name}.ao", f'version 3\nextends "Metadata/Parent"\n\nAnimationController\n{{\n\tmetadata = "{ART}/{n}.amd"\n\tdefault_animation = "{states[0]}"\n}}\n\nclient\n{{\n\tClientAnimationController\n\t{{\n\t\tskeleton = "{ART}/{n}.ast"\n\t}}\n\n\tSkinMesh\n\t{{\n\t\tskin = "{ART}/{n}.sm"\n\t}}\n' + ("\n\tLights\n\t{\n" + "\n".join(ao_lights) + "\n\t}\n" if ao_lights else "") + more + "}\n", False)
    text(f"{MISC}/{name}.ot", f'version 3\nextends "nothing"\n\nPositioned\n{{\n\tobject_size = {size}\n\tblocking = false\n\tserialise_position = true\n}}\n\nBaseEvents\n{{\n\tserver_only = true\n}}\n\nAnimated\n{{\n\tanimated_object = "{MISC}/{name}.ao"\n\tturn_duration = 0.001\n}}\n\nStateMachine\n{{\n\tdefine_shared_state = "{states[1]};"\n}}\n\n' + (f'InteractionAction\n{{\n}}\n\nclient\n{{\n{states[2]}\tRender\n\t{{\n\t\tdisplay_text = "{label}"\n\t\tselection_size_override = "{box}"\n\t}}\n\n\tTargetable\n\t{{\n\t}}\n}}\n' if label else f'client\n{{\n{states[2].rstrip()}\n\n\tRender {{}}\n}}\n'), False)
# a clip taken up in the middle of a loop fades in, instead of jumping there (the game's own files name the argument so)
play = lambda *q, fade=0: "{ %s %s}" % (f"PlayAnimationEx( '{q[0]}', blend_time_override:{fade} );" if fade else f"PlayAnimationByName( {q[0]} );", "".join(f"QueueAnimation( {x} ); " for x in q[1:]))
turns = ("idle", "open", f"\tStateMachine\n\t{{\n\t\ton_state_open_1 = {play('open', 'opened', fade=.45)}\n\t\tcreate_state_open_1 = {play('opened')}\n\t\ton_state_open_0 = {play('close', 'idle', fade=.45)}\n\t\tcreate_state_open_0 = {play('idle')}\n\t}}\n\n")
gates = ("open", "closing", f"\tAnimated\n\t{{\n\t\ton_end_open = {play('idle')}\n\t}}\n\n\tStateMachine\n\t{{\n\t\ton_state_closing_1 = {play('close', fade=.3)}\n\t}}\n\n")
living("HollowReliquary", turns, 8, "190,190,340", "VaalforgedHallReliquary", None); living("HollowReliquaryLight", turns, 1, None, None, None)
living("HollowGate", gates, 6, "220,220,480", "VaalforgedHallGate", [lamp(0, -1.0, 2.4, "1.5 0.40 0.14", 700)]); living("HollowGateLight", gates, 1, None, None, None)
stage = ("stand", "sunk", f"\tStateMachine\n\t{{\n\t\ton_state_sunk_1 = {play('sink', 'sunk', fade=.1)}\n\t\tcreate_state_sunk_1 = {play('sunk')}\n\t\ton_state_sunk_0 = {play('rise', 'stand', fade=.1)}\n\t\tcreate_state_sunk_0 = {play('stand')}\n\t}}\n\n")
SK = "Audio/Sound Effects/Skills/"; RIM = [f"d{i}" for i in range(8)]; ev = lambda name, *a: json.dumps([{"name": c, "events": e} for c, e in a], indent=1).replace("\n", "\n\t\t").join((f"\t{name}\n\t{{\n\t\tanimations = '", "'\n\t}\n"))
shake = lambda t, a, s: {"type": "ScreenShakeEventType", "time": t, "frequency": 30., "amplitude": a, "duration": s, "damp": "LinearDown"}; snd = lambda t, n: {"type": "SoundEventType", "time": t, "filename": SK + n, "bone_name": "dais"}; pet = lambda t, i: {"type": "ParticleEffectEventType", "time": round(t + .03 * (i * 3 % 8), 2), "filename": f"{MISC}/stage_dust.pet", "bone_group": f"d{i}"}
living("HollowStage", stage, 1, None, None, [lamp(0, -3, 4.5, EMBER, 1000)], "\tBoneGroups\n\t{\n" + "".join(f'\t\tbone_group = "{b} false {b}"\n' for b in RIM) + "\t}\n"
    + ev("ParticleEffects", ("sink", [pet(t, i) for t in (.35, 2.0) for i in range(8)]), ("rise", [pet(t, i) for t in (.1, 1.2) for i in range(8)]))
    + ev("ScreenShake", ("sink", [shake(.3, 2.5, 2.2), shake(2.9, 4., .4)]), ("rise", [shake(.1, 2.5, 2.6), shake(3.2, 3., .4)]))
    + ev("SoundEvents", ("sink", [snd(.3, "TectonicSlam/EdgeCrack"), snd(1.6, "TectonicSlam/EdgeCrack"), snd(2.95, "LeapSlamRework/HitDebris")]), ("rise", [snd(.1, "TectonicSlam/EdgeCrack"), snd(1.4, "TectonicSlam/EdgeCrack"), snd(3.2, "LeapSlamRework/HitDebris")])))
text(f"{MISC}/stage_dust.pet", open(HERE + "/stage_dust.pet", encoding="utf-8").read(), False)
# ---- where these stand, for the server half: cells of the area, whose level generator puts the room's first cell at 138,138
cell = lambda n, a, c: f"    public static readonly (int X, int Y) {n} = ({a + 138}, {c + 138});\n"
open(f"{MOD}/Server/Places.cs", "w", encoding="utf-8", newline="\n").write("/// <summary>Made by art-src/build_mod.py: places in the hall and in the arena, in cells of the area.</summary>\nstatic class Places\n{\n" + cell("Altar", *H["cube"]) + cell("Gate", *H["gate"]) + cell("BeforeAltar", *place(*J["hall"]["back"])) + cell("ArenaGate", ga + sa, gb + sb) + cell("ArenaSpawn", *place(*J["arena_spawn"])) + cell("ArenaBoss", *place(2.03, -1.61)) + "}\n")
if offering: os.makedirs(os.path.dirname(OFFERING), exist_ok=True); open(OFFERING, "wb").write(offering)
n = [os.path.join(d, f) for d, _, fs in os.walk(MOD + "/client-assets") for f in fs]; print(len(n), "client files,", sum(map(os.path.getsize, n)) >> 20, "MB; pictures kept once:", len(same), "; arrival", arrive, "; waypoint", lines[0][:8])
