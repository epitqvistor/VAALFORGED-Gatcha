"""Makes exported .glb files smaller for the game, without touching their models.
thin(path): leaves out animation keys that lie on the straight line between their neighbours (closer than 1.5 mm or .1 degree).
usage as a script: blender -b --factory-startup -P glbtool.py -- <dir>     halves the 1024 pictures of every .glb there (shine to a quarter), once"""
import json, struct, sys, os, glob, hashlib, numpy as np
def read_glb(p): b = open(p, "rb").read(); n = struct.unpack("<I", b[12:16])[0]; return json.loads(b[20:20 + n]), bytearray(b[28 + n:28 + n + struct.unpack("<I", b[20 + n:24 + n])[0]])
def write_glb(p, j, bin_):   # only what is still used goes back in
    new = bytearray()
    for v in j["bufferViews"]: d = bin_[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]]; v["byteOffset"] = len(new); new += d; new += b"\0" * (-len(new) % 4)
    j["buffers"][0]["byteLength"] = len(new); s = json.dumps(j, separators=(",", ":")).encode(); s += b" " * (-len(s) % 4); open(p, "wb").write(b"glTF" + struct.pack("<II", 2, 28 + len(s) + len(new)) + struct.pack("<I", len(s)) + b"JSON" + s + struct.pack("<I", len(new)) + b"BIN\0" + new)
def thin(p):
    j, b = read_glb(p); before = after = 0; used = {}
    def data(i): a = j["accessors"][i]; v = j["bufferViews"][a["bufferView"]]; k = {"SCALAR": 1, "VEC3": 3, "VEC4": 4}[a["type"]]; assert a["componentType"] == 5126; return np.frombuffer(bytes(b), np.float32, a["count"] * k, v.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, k).copy()
    def add(x, kind):
        nonlocal b
        x = x.astype(np.float32); b += b"\0" * (-len(b) % 4); j["bufferViews"].append({"buffer": 0, "byteOffset": len(b), "byteLength": x.nbytes}); b += x.tobytes(); a = {"bufferView": len(j["bufferViews"]) - 1, "componentType": 5126, "count": len(x), "type": kind}
        if kind == "SCALAR": a["min"], a["max"] = [float(x.min())], [float(x.max())]
        j["accessors"].append(a); return len(j["accessors"]) - 1
    for an in j["animations"]:
        for ch in an["channels"]:
            s = an["samplers"][ch["sampler"]]; path = ch["target"]["path"]; t, x = data(s["input"])[:, 0], data(s["output"]); tol = {"translation": .15, "rotation": .0009, "scale": .003}[path]; n = len(t); before += n
            if path == "translation" and np.abs(x).max() < 30: tol = .0015   # metres or hundredths, as the file has them
            if path == "rotation":
                for i in range(1, n):
                    if x[i] @ x[i - 1] < 0: x[i] = -x[i]
            keep = {0, n - 1}; st = [(0, n - 1)]
            while st:
                a, c = st.pop()
                if c - a < 2: continue
                w = ((t[a + 1:c] - t[a]) / (t[c] - t[a]))[:, None]; e = np.abs(x[a + 1:c] - (x[a] * (1 - w) + x[c] * w)).max(1); m = int(e.argmax())
                if e[m] > tol: m += a + 1; keep.add(m); st += [(a, m), (m, c)]
            k = sorted(keep); after += len(k); an["samplers"].append({"input": add(t[k, None], "SCALAR"), "output": add(x[k], j["accessors"][s["output"]]["type"]), "interpolation": "LINEAR"}); ch["sampler"] = len(an["samplers"]) - 1
        old = sorted({c["sampler"] for c in an["channels"]}); an["samplers"] = [an["samplers"][i] for i in old]
        for c in an["channels"]: c["sampler"] = old.index(c["sampler"])
    use = set()   # what nothing names any more is dropped
    for m in j["meshes"]:
        for q in m["primitives"]: use |= {q["indices"], *q["attributes"].values()}
    use |= {s["inverseBindMatrices"] for s in j.get("skins", [])} | {i for a in j["animations"] for s in a["samplers"] for i in (s["input"], s["output"])}
    ua = sorted(use); ai = {o: i for i, o in enumerate(ua)}; j["accessors"] = [j["accessors"][i] for i in ua]
    for m in j["meshes"]:
        for q in m["primitives"]: q["indices"] = ai[q["indices"]]; q["attributes"] = {k: ai[v] for k, v in q["attributes"].items()}
    for s in j.get("skins", []): s["inverseBindMatrices"] = ai[s["inverseBindMatrices"]]
    for a in j["animations"]:
        for s in a["samplers"]: s["input"], s["output"] = ai[s["input"]], ai[s["output"]]
    uv = sorted({a["bufferView"] for a in j["accessors"]} | {i["bufferView"] for i in j.get("images", [])}); vi = {o: i for i, o in enumerate(uv)}; j["bufferViews"] = [j["bufferViews"][i] for i in uv]
    for a in j["accessors"] + j.get("images", []): a["bufferView"] = vi[a["bufferView"]]
    write_glb(p, j, b); print("THIN", os.path.basename(p), before, "keys ->", after, flush=True)
if __name__ == "__main__" and "--" in sys.argv and "glbtool.py" in " ".join(sys.argv[:sys.argv.index("--")]):
    import bpy
    D = sys.argv[sys.argv.index("--") + 1]; done = {}; tmp = D + "/tmp.png"
    if os.path.exists(D + "/halved"): sys.exit()
    for p in sorted(glob.glob(D + "/*.glb")):
        j, b = read_glb(p); hit = False
        for i in j.get("images", []):
            v = j["bufferViews"][i["bufferView"]]; d = bytes(b[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]]); h = hashlib.sha256(d).digest(); w = struct.unpack(">I", d[16:20])[0]
            if h not in done:
                open(tmp, "wb").write(d); im = bpy.data.images.load(tmp, check_existing=False); im.colorspace_settings.name = "Non-Color"; k = (4 if i["name"].endswith("_mr") else 2) if w == 1024 else 1
                if k > 1: im.scale(w // k, im.size[1] // k); im.filepath_raw = tmp; im.file_format = "PNG"; im.save()
                done[h] = open(tmp, "rb").read() if k > 1 else d; bpy.data.images.remove(im)
            if done[h] != d: b += b"\0" * (-len(b) % 4); v["byteOffset"], v["byteLength"] = len(b), len(done[h]); b += done[h]; hit = True
        if hit: write_glb(p, j, b)
    os.path.exists(tmp) and os.remove(tmp); open(D + "/halved", "w").write("yes"); print("HALVED", len(done), "pictures")
