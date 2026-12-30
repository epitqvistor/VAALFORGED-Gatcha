"""Puts the road (make_road.py) into the mod: models (.glb to .fmt), props (.ao with walls and lamps), the room, the graph that leads to it, the light.
usage: python -I build_road.py <make_road's out dir> <work dir>     Writes only into the mod. The blank ground tiles and the waypoint are named, not
copied: every player's game has them."""
import sys, os, json, math, shutil, subprocess, glob, struct, zlib
from concurrent.futures import ThreadPoolExecutor
GLB, WORK = sys.argv[1:3]; HERE = os.path.dirname(os.path.abspath(__file__)); ID = "vaalforged-linear-map"; MOD = os.path.join(os.path.dirname(os.path.dirname(HERE)), "mods", ID); ROOT = os.path.abspath(HERE + "/../../..")
EXE = ROOT + "/build/LocalExile-ClientExtender-1.8.1/src/LocalExile.Client.AssetPipeline/bin/Release/net10.0/LocalExile.Client.AssetPipeline.exe"
ART = f"Art/Mods/{ID}"; TER = f"Metadata/Terrain/Mods/{ID}"; J = json.load(open(GLB + "/road.json")); CELL = 250 / 23; q2 = math.sqrt(2); W = J["tiles"]; UNITS = (W - 1) // 6; assert UNITS * 6 + 1 == W
ground = lambda x, y: ((x + y) / q2 * 100 / CELL, (y - x) / q2 * 100 / CELL)              # metres on the screen's axes to cells
def text(rel, s, both=True):      # the server reads only the walls among the props: a prop without a file has no hull
    for side in ("client-assets", "files") if both else ("client-assets",):
        p = f"{MOD}/{side}/{rel}"; os.makedirs(os.path.dirname(p), exist_ok=True); open(p, "wb").write(b"\xff\xfe" + s.replace("\n", "\r\n").encode("utf-16le"))
for d in (f"client-assets/{ART}", f"client-assets/{TER}", f"files/{TER}"): shutil.rmtree(f"{MOD}/{d}", ignore_errors=True)
# ---- models: all are converted under one name, so that they share the materials m_<name>.mat
conv = WORK + "/conv"; shutil.rmtree(conv, ignore_errors=True); out = f"{MOD}/client-assets/{ART}"; os.makedirs(out + "/textures", exist_ok=True)
def run(*a):
    o = subprocess.run([EXE, *a], capture_output=True, text=True, stdin=subprocess.DEVNULL)
    if o.returncode: raise SystemExit(" ".join(a) + "\n" + o.stdout + o.stderr)
def convert(job): run("convert-glb-fmt", "--in", f"{GLB}/{job[0]}.glb", "--out", f"{conv}/{job[0]}", "--name", "m", "--art-base", ART, "--no-ao", "--textures"); return job
def pack(f):      # relief and shine come out unpacked (4 bytes a dot): BC7 is a quarter of that
    b = open(f, "rb").read(); assert b[84:88] == b"DX10" and b[128] == 28, f; w, h = struct.unpack("<I", b[16:20])[0], struct.unpack("<I", b[12:16])[0]; row = b"".join(b"\0" + b[148 + y * w * 4:148 + (y + 1) * w * 4] for y in range(h)); ch = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    open(f + ".png", "wb").write(b"\x89PNG\r\n\x1a\n" + ch(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)) + ch(b"IDAT", zlib.compress(row, 1)) + ch(b"IEND", b"")); run("convert-dds", "--in", f + ".png", "--out", f, "--format", "bc7"); os.remove(f + ".png")
MODELS = J["models"]
with ThreadPoolExecutor(8) as ex:
    for n, mats in ex.map(convert, [(n, m["mats"]) for n, m in MODELS.items()] + [("master_" + m, [m]) for m in J["materials"]]):
        src = f"{conv}/{n}/{ART}"
        if not n.startswith("master"):
            b = open(f"{src}/m.fmt", "rb").read(); assert all(f"{ART}/textures/m_{m}.mat\0".encode("utf-16le") in b for m in mats), n
            for e in ("", ".header"): shutil.copyfile(f"{src}/m.fmt{e}", f"{out}/{n}.fmt{e}")
masters = [f"{conv}/master_{m}/{ART}/textures" for m in J["materials"]]
with ThreadPoolExecutor(6) as ex: list(ex.map(pack, [f for s in masters for f in glob.glob(s + "/*.dds") if open(f, "rb").read(132)[84:88] == b"DX10" and open(f, "rb").read(132)[128] == 28]))
for s in masters:
    for f in glob.glob(s + "/*"): b = open(f, "rb").read(); open(f"{out}/textures/{os.path.basename(f)}", "wb").write(b.replace("Uncompressed".encode("utf-16le"), "BC7".encode("utf-16le")) if f.endswith(".mat") else b)
# ---- props
tri = lambda k, pts: f'\t{k} = "' + " ".join(f"{c:.2f}" for p in pts for c in ground(*p)) + '"'
def lamp(x, y, z, colour, radius): a, b = ground(x, y); return f'\t\tlight = "point_light"\n\t\t\tstate = ""\n\t\t\t\tcolour = "{colour}"\n\t\t\t\tposition = "{a * CELL:.0f} {b * CELL:.0f} {-z * 100:.0f}"\n\t\t\t\tradius = {radius}\n\t\t\t\tpenumbra_dist = 0.5\n\t\t\t\tpenumbra_radius = 0.01'
LIGHT = {"candle": ("2.0 1.02 0.42", 620), "lantern": ("2.1 1.05 0.42", 720), "ember": ("2.3 0.55 0.13", 760), "court": ("1.25 0.66 0.40", 1700), "cold": ("0.42 0.56 0.80", 1500)}; HANG = {}      # every lamp hangs on the plate of slabs under it
plates = [i for i, p in enumerate(J["stand"]) if "slab" in MODELS[p["model"]]["mats"]]
for x, y, z, kind in J["lamps"]: i = min(plates, key=lambda i: math.hypot(J["stand"][i]["at"][0] - x, J["stand"][i]["at"][1] - y)); q = J["stand"][i]["at"]; HANG.setdefault(J["stand"][i]["model"], []).append(lamp(x - q[0], y - q[1], z, *LIGHT[kind]))
TRIS = {p["model"]: p["tris"] for p in J["stand"] if "tris" in p}
for n in MODELS:
    hull = "Hull\n{\n" + "\n".join(tri(k, t) for t in TRIS[n] for k in ("walk_tri", "proj_tri")) + "\n}\n\n" if n in TRIS else ""; L = HANG.get(n); lights = "\n\tLights\n\t{\n" + ("\t\tdisable_mesh_lights = true\n" + "\n".join(L) + "\n" if L else "") + "\t}\n"
    text(f"{TER}/Objects/{n}.ao", f'version 3\nextends "Metadata/FmtParent"\n\n{hull}client\n{{\n\tFixedMesh\n\t{{\n\t\tfixed_mesh = "{ART}/{n}.fmt"\n\t}}\n{lights}}}\n', n in TRIS)
# ---- the room: a rim of border tiles, free ground inside; then everything that stands in it. "1 0" near a line's end: at height 0
obj = lambda c, turn, ao, kind, height="1 0": f'{c[0]} {c[1]} {turn:g} 0 0 {math.sin(turn / 2):.6g} {math.cos(turn / 2):.6g} 0 0 {height} 1 "{ao}" "Metadata/MiscellaneousObjects/{kind}"'
# the rim's numbers: which side of the tile is the border, as every blank room of the game has them
RIM = ['0 2 2 0 3 3 1 3 1 3 3 3 1 1 0 1 0 0 0 0 0 0', '0 2 0 2 3 3 1 3 3 3 1 3 1 1 0 0 0 0 0 0 0 0', '0 0 2 2 3 3 3 3 1 3 1 3 1 1 1 0 0 0 0 0 0 0', '2 0 2 0 1 3 3 3 1 3 3 3 1 0 0 1 0 0 0 0 0 0', '2 0 2 0 1 3 3 3 1 3 3 3 0 1 1 0 0 0 0 0 0 0', '2 2 0 0 1 3 1 3 3 3 3 3 1 0 1 1 0 0 0 0 0 0', '0 2 0 2 3 3 1 3 3 3 1 3 0 0 1 1 0 0 0 0 0 0', '2 0 0 2 1 3 3 3 3 3 1 3 0 1 1 1 0 0 0 0 0 0']
k = lambda i: "k 1 1 " + RIM[i] + " "; I = W - 2
grid = [k(0) + k(1) * I + k(2)] + [k(3) + "s " * I + k(4)] * I + [k(5) + k(6) * I + k(7)]
e3 = str(W * 3); points = [f'{J["start"][0]} {J["start"][1]} 2.18166 "default"', f'{J["boss"][0]} {J["boss"][1]} 0 "mapboss"']
props = [obj(J["waypoint"], 0, "Metadata/Terrain/Missions/Hideouts/Objects/WaypointVariants/waypointcore_reliquary.ao", "Waypoint", "0")] + [obj(p["cell"], p["turn"], f'{TER}/Objects/{p["model"]}.ao', "Doodad") for p in J["stand"]]
text(f"{TER}/Rooms/road.arm", "\n".join(["version 32", "2", '"Metadata/Terrain/impassable_ground.gt"', '"Metadata/Terrain/Tools/blank_border.et"', "7 1", f"{UNITS} {UNITS}", '"road"', "1 0", f"k {W} {W} 0 0 0 0 " + f"{e3} " * 8 + "1 1 1 1 0 0 0 0 0 0"] + ["0 0 0"] * (4 * UNITS) + ["-1"] * 4 + points + ["-1", "-1"] + grid + [] + props + ['-1', '-1', '-1', '0', '0', '0']) + "\n")
text(f"{TER}/generate.rs", f'version 2\n\n"{TER}/Rooms/road.arm"\n')
text(f"{TER}/master.tsi", f'version 3\nStoreyHeight\t16\nRoomUnitSize\t7\nOuterBufferSize 6\nOuterGroundType "Metadata/Terrain/impassable_ground.gt"\nRoomSet\t\t\t"generate.rs"\nFillTiles\t\t"random_fill_tiles.gft"\nTileSet\t\t\t"tiles.tst"\nMaterialsList\t"materials.mtd"\n')
text(f"{TER}/random_fill_tiles.gft", 'version 2\n"default"\n1 "Metadata/Terrain/Blank.tdt"\n\n"ImpassableGround"\n1 "Metadata/Terrain/Blank_impassable.tdt"')
text(f"{TER}/tiles.tst", '"Metadata/Terrain/Tools/blank_border_concave.tdt"\n"Metadata/Terrain/Tools/blank_border_straight.tdt"'); text(f"{TER}/materials.mtd", 'version 5\n1 0 "Art/Textures/Environment/beach/ocean/deep_black.mat"')
text("Metadata/Terrain/TestAreas/AncestralTrialTest/Graphs/programming.dgr", f'version 19\nSize: {UNITS} {UNITS}\nMasterFile: "{TER}/master.tsi"\nNodes: 1\nEdges: 0\n""\n""\n""\nDefault%: 0 0 0\n12 12 0 "road" I 1 "default" 100 0 N\n')
# ---- the light: our own numbers in the game's form. A low cold moon with long shadows; the warmth comes from the lamps
E = {"directional_light": {"shadows_enabled": True, "colour": [.70, .82, 1.0], "cam_extra_z": 2800.0, "cam_far_percent": .85, "cam_near_percent": .3, "cam_min_offset": -600.0, "cam_max_offset": 100.0, "multiplier": 1.35, "phi": 2.42, "theta": -.72},
     "player_light": {"colour": [1.0, .76, .50], "intensity": .28, "penumbra": 0.0}, "environment_mapping": {"diffuse_cube": "Art/2DArt/Cubemaps/001MiddayBright_diffuse.dds", "specular_cube": "Art/2DArt/Cubemaps/001MiddayBright_specular.dds", "env_brightness": .15, "gi_additional_env_light": .1, "hor_angle": .5, "vert_angle": -1.57, "solid_specular_attenuation": .12, "water_specular_attenuation": .02},
     "fog": {"linear_fog_is_enabled": True, "linear_fog_colour": [.0085, .0115, .0150], "linear_fog_height": 210.0, "linear_fog_length": 1300.0, "exp_fog_is_enabled": True, "exp_fog_colour": [.012, .016, .021], "exp_fog_height": 800.0, "exp_fog_length": 1700.0, "exp_fog_post_cam": .008, "exp_fog_exponent": 1.0}, "area": {"ground_scale": .004}, "camera": {"far_plane": 2800.0, "near_plane": 143.125, "exposure": .8}, "audio": {"footstep_materials": []}}
text("Metadata/EnvironmentSettings/ancestraltest.env", json.dumps(E, indent=2), False)
n = [os.path.join(d, f) for d, _, fs in os.walk(MOD + "/client-assets") for f in fs]; print(len(n), "client files,", round(sum(map(os.path.getsize, n)) / 1e6, 1), "MB; room", W, "tiles; pieces", len(J["stand"]), "; lamps", len(J["lamps"]))
