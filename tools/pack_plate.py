"""Packs the board of the Hollow Reliquary (film.py of the mockup draws its light) for the window.
Needs Blender's own python (numpy, OpenImageIO, PyOpenColorIO), magick and ffmpeg. usage: pack_plate.py <film dir> <art dir> <icons dir> <mod dir> [board] [turn] [gold] [fits] [pour]
The overlay can only lay one picture over another, so light is a picture that is as opaque as it brightens what lies beneath."""
import json, math, os, struct, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
import numpy as np, OpenImageIO as oi, PyOpenColorIO as oc
F, ARTS, ICONS, mod = (os.path.abspath(p) for p in sys.argv[1:5]); what = sys.argv[5:] or ["board", "turn", "gold", "fits", "pour"]; art = os.path.join(mod, "client-assets", "Art", "Mods", os.path.basename(mod))
S, AMB, EMB, REST = 1150, .60, .74, .34          # the board's size in points; how much of the lamps and of the cube's ember is there during a draw; the ember at rest
cfg = oc.Config.CreateFromFile("C:/Program Files/Blender Foundation/Blender 4.5/4.5/datafiles/colormanagement/config.ocio"); view = oc.LegacyViewingPipeline(); d_ = oc.DisplayViewTransform(); d_.setSrc("Linear Rec.709"); d_.setDisplay("sRGB"); d_.setView("AgX"); view.setDisplayViewTransform(d_); view.setLooksOverrideEnabled(True); view.setLooksOverride("AgX - Medium High Contrast"); cpu = view.getProcessor(cfg, cfg.getCurrentContext()).getDefaultCPUProcessor()
def tone(x): x = np.ascontiguousarray(x, dtype=np.float32).copy(); cpu.applyRGB(x); return np.clip(x, 0, 1)
rd = lambda n: np.array(oi.ImageBuf(f"{F}/{n}.exr").get_pixels(oi.FLOAT)).astype(np.float32); half = lambda a: a.reshape(a.shape[0]//2, 2, a.shape[1]//2, 2, -1).mean((1, 3))
sm = lambda a, b, x: (lambda t: t*t*(3-2*t))(np.clip((x-a)/(b-a), 0, 1)); ez = lambda a, b, x: (lambda t: t*t*t*(t*(6*t-15)+10))(np.clip((x-a)/(b-a), 0, 1))
def png(name, a): a = (np.clip(a, 0, 1)*255+.5).astype(np.uint8); subprocess.run(["magick", "-size", f"{a.shape[1]}x{a.shape[0]}", "-depth", "8", "rgba:-", "PNG32:"+os.path.join(art, name+".png")], input=a.tobytes(), check=True); print(name, a.shape[1], a.shape[0], flush=True)
def blur(a, n):
    for _ in range(3):
        for ax in (0, 1): p = [(0, 0)]*a.ndim; p[ax] = (n+1, n); c = np.cumsum(np.pad(a, p), axis=ax, dtype=np.float64); L = a.shape[ax]; a = (np.take(c, range(2*n+1, 2*n+1+L), axis=ax)-np.take(c, range(L), axis=ax))/(2*n+1)
    return a.astype(np.float32)
def light(below, lit):      # the picture that makes one of the other when it is laid over it
    a = np.clip(((lit-below)/np.maximum(1-below, 1e-3)).max(-1, keepdims=True), 0, 1); a = np.where(a < 1.5/255, 0, a); return np.concatenate([np.clip((lit-below*(1-a))/np.maximum(a, 1e-3), 0, 1)*(a > 0), a], -1)
def write(name, w, h, pics):
    at = 16+4*(len(pics)+1); offs = [at]
    for p in pics: at += len(p); offs.append(at)
    p = os.path.join(art, name+".bin")
    with open(p+".new", "wb") as f: f.write(b"VPF1"+struct.pack(f"<3i{len(offs)}i", w, h, len(pics), *offs)); f.writelines(pics)
    os.replace(p+".new", p); print(name, len(pics), "frames", w, h, round(at/1e6, 1), "MB", flush=True)
def jpeg(a, q="2"): a = (np.clip(a, 0, 1)*255+.5).astype(np.uint8); return subprocess.run(["ffmpeg", "-v", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{a.shape[1]}x{a.shape[0]}", "-i", "-", "-vf", "scale=out_range=full:out_color_matrix=bt601", "-pix_fmt", "yuvj420p", "-c:v", "mjpeg", "-q:v", q, "-f", "mjpeg", "-"], input=a.tobytes(), capture_output=True, check=True).stdout

# where things are, as in compose.py
TILT = math.radians(13); DIST = 7.5
def px(x, y, z): d = DIST-(y*math.sin(TILT)+z*math.cos(TILT)); return (.5+x*DIST/(3*d))*S, (.5-(y*math.cos(TILT)-z*math.sin(TILT))*DIST/(3*d))*S
RAD = [.240 if k % 2 == 0 else .200 for k in range(8)]; ANG = [math.pi/2-k*math.pi/4 for k in range(8)]; CEN = [(.8*math.cos(a), .8*math.sin(a)) for a in ANG]
A = half(rd("A")); ALPHA = np.clip(A[..., 3:], 0, 1); A = A[..., :3]; G = half(rd("G"))[..., :3]; un = lambda l: tone(l/np.maximum(ALPHA, 1e-3)); DIM = A*AMB+G*EMB; dim = un(DIM)
def even(n_): a, b, c, d = json.load(open(f"{F}/{n_}.json")); q = (a+a % 2, b-b % 2, c+c % 2, d-d % 2); return [i//2 for i in q], np.s_[q[2]-c:q[3]-c, q[0]-a:q[1]-a]
pos = rd("pos")[::2, ::2]; solid = pos[..., 3] > .5; PX, PY, PZ = (np.where(solid, pos[..., i]-2, 9).astype(np.float32) for i in range(3))

def board():
    png("plate_rest", np.concatenate([un(A+G*REST), ALPHA], -1)); png("plate_dim", np.concatenate([dim, ALPHA], -1)); g = light(dim, un(A*AMB+G*(EMB+1.5))); g[..., 3:] *= ALPHA; png("plate_glow", g)
    s = blur(np.pad(ALPHA[..., 0], 162)[::4, ::4], 7); png("plate_shadow", np.stack([s*0]*3+[np.clip(s*1.15, 0, 1)*.8], -1))
    C = 420; sheet = np.zeros((2*C, 4*C, 4), np.float32); e = np.minimum(np.arange(C), np.arange(C)[::-1]); fade = sm(0, 40, np.minimum(e[None], e[:, None]))[..., None]
    for k in range(8):      # what the gold in the rim of a socket lights up
        l = light(dim, un(DIM+half(rd(f"L{k}"))[..., :3]*2.4)); l[..., 3:] *= ALPHA; x, y = (round(v)-C//2 for v in px(*CEN[k], .06)); p = np.pad(l, ((C, C), (C, C), (0, 0)))[y+C:y+2*C, x+C:x+2*C]; p[..., 3:] *= fade; sheet[k//4*C:(k//4+1)*C, k % 4*C:(k % 4+1)*C] = p
    png("plate_light", sheet)
    # one socket cut out as a medal: for the gifts of the Hollow Omen
    C = 300; x, y = (round(v)-C//2 for v in px(*CEN[0], .10)); m = np.concatenate([un(A+G*REST), ALPHA*sm(RAD[0]+.080, RAD[0]+.074, np.hypot(PX-CEN[0][0], PY-CEN[0][1]))[..., None]], -1); m = np.pad(m, ((C, C), (0, 0), (0, 0)))[y+C:y+2*C, x:x+C]; png("plate_medal", m)
    m = blur(((PZ > .215)*(PZ < 5)*(np.hypot(PX, PY) < .46)).astype(np.float32), 1)[..., None]; png("plate_cube", np.concatenate([un(A*AMB+G*1.3)*(m > 0), m], -1))      # the cube alone, for what is seen behind it
    a = half(rd("SA")); sa = np.clip(a[..., 3:], 0, 1); sh = tone(a[..., :3]/np.maximum(sa, 1e-3)); png("plate_shelf", np.concatenate([sh, sa], -1)); s = blur(np.pad(sa[..., 0], ((36, 36), (33, 33)))[::2, ::2], 9); png("plate_shelf_shadow", np.stack([s*0]*3+[np.clip(s*1.1, 0, 1)*.75], -1))
    l = light(sh, tone((a[..., :3]+half(rd("SL"))[..., :3]*2.2)/np.maximum(sa, 1e-3))); l[..., 3:] *= sa; x = round(px(-4*.297, 0, .06)[0]); h = l.shape[0]; w = 180; l = np.pad(l, ((0, 0), (w, w), (0, 0)))[:, x+w-w//2:x+w+w//2]; e = np.minimum(np.arange(w), np.arange(w)[::-1]); l[..., 3:] *= sm(0, 40, e)[None, :, None]; png("plate_shelf_light", l)

def turn():
    w, c = even("cube")
    def one(f): q = f"c{f:03d}"; return jpeg(tone(half(rd(q+"A")[..., :3][c])*AMB+half(rd(q+"G")[..., :3][c])*EMB))
    with ThreadPoolExecutor(6) as e: write("cube_turn", w[1]-w[0], w[3]-w[2], list(e.map(one, range(85))))
    print("turn at", w)

def noise(x, y, f, seed, oct=4):
    r = np.random.default_rng(seed); s = 0; amp = 1; tot = 0
    for o in range(oct):
        g = (r.random((67, 67))*2-1).astype(np.float32); u = (x*f+31.7*(o+1)) % 64; v = (y*f+17.3*(o+1)) % 64; i = np.floor(u).astype(int); j = np.floor(v).astype(int); p = u-i; q = v-j; p = p*p*(3-2*p); q = q*q*(3-2*q); s = s+amp*((g[i, j]*(1-p)+g[i+1, j]*p)*(1-q)+(g[i, j+1]*(1-p)+g[i+1, j+1]*p)*q); tot += amp; amp *= .5; f *= 2.03
    return s/tot
near = np.min(np.stack([np.hypot(PX-c[0], PY-c[1])-R for c, R in zip(CEN, RAD)]), 0); r_, th = np.hypot(PX, PY), np.arctan2(PY, PX)
def gold():
    """Where gold can run: for every point how much of it is runnel, how far across it lies (a byte each) and how far along (0..65535).
    file: "VGP1", size; 24 lists (8 ways from the cube, 8 rims by their angle, 8 ways from the socket before): count, then index (int32), along (uint16), much, across; a strip of its skin, 4096 x 32 bytes (128 = 0, 32 = 1); its colour by its heat, 256 x rgba; what that heat throws into the air, 256 bytes"""
    low = sm(.176, .163, PZ); tex, fine = noise(PX, PY, 11, 88, 4), noise(PX, PY, 26, 89, 3); out = [b"VGP1", struct.pack("<i", S)]; count = []
    def put(m, along, across):
        m = m*sm(-.75, -.25, tex*.9+fine*.5+(m-.35)*1.3)
        for ax in (0, 1): m = (np.roll(m, 1, ax)+2*m+np.roll(m, -1, ax))/4
        i = np.nonzero(m.ravel() > .012)[0]; count.append(len(i)); g = lambda a: np.broadcast_to(a, m.shape).ravel()[i]
        out.extend([struct.pack("<i", len(i)), i.astype("<i4").tobytes(), (np.clip(g(along), 0, 1)*65535+.5).astype("<u2").tobytes(), (np.clip(g(m), 0, 1)*255+.5).astype(np.uint8).tobytes(), (np.clip(g(across)/.022+.5, 0, 1)*255+.5).astype(np.uint8).tobytes()])
    for k in range(8):
        a = ANG[k]; u, v = PX*math.cos(a)+PY*math.sin(a), -PX*math.sin(a)+PY*math.cos(a); end = .8-RAD[k]-.02; bend = .012*np.sin((u-.4)/(end-.4)*2*math.pi)*(1 if k % 2 else -1); put(sm(.0145, .008, abs(v-bend))*(u > .402)*(near > .046)*(u < .64)*low, (u-.40)/(end-.40)/1.25, v-bend)
    for k in range(8): d = np.hypot(PX-CEN[k][0], PY-CEN[k][1])-RAD[k]-.049; put(sm(.0110, .0055, abs(d))*low, np.arctan2(PY-CEN[k][1], PX-CEN[k][0])/(2*math.pi)+.5, d)
    for k in range(8): da = np.angle(np.exp(1j*(th-(ANG[k]+math.pi/8)))); put(sm(.0145, .008, np.hypot(np.clip(abs(da)-.16, 0, 9)*r_, r_-.8+.028*np.cos(da*9)))*(near > .050)*low, .5-da/.10*.5, r_-.8+.028*np.cos(da*9))
    u, v = np.meshgrid(np.arange(4096)/64., np.arange(32)/31., indexing="ij"); p = u*2*math.pi/64; s = .62*noise(np.cos(p)*7+9, np.sin(p)*7+9+v*.9, 1., 90, 4)+.38*noise(np.cos(p)*16+20, np.sin(p)*16+20+v*2.2, 1., 91, 3); out.append(np.clip(s/s.std()*32+128.5, 0, 255).astype(np.uint8).tobytes())
    T = np.linspace(0, 1.05, 256)[:, None]; E = T**1.6*(np.array([.85, .16, .008])*(1-T)+np.array([1., .52, .07])*T)*3.0; under = np.array([[.05, .032, .015]]); c = light(tone(under[None])[0], tone((E+under)[None])[0]); out.append((c*255+.5).astype(np.uint8).tobytes()); out.append((np.clip(E[:, 0]*.42, 0, 1.2)/1.2*255+.5).astype(np.uint8).tobytes())
    # the patches of the pour: where each lies and how opaque it is
    for k in range(8):
        if not os.path.exists(f"{F}/q{k}.json"): print("no pour", k); continue
        w, _ = even(f"q{k}"); q = np.s_[w[2]:w[3], w[0]:w[1]]; d = np.hypot(PX-CEN[k][0], PY-CEN[k][1])[q]; a = ANG[k]; u, v = (PX*math.cos(a)+PY*math.sin(a))[q], (-PX*math.sin(a)+PY*math.cos(a))[q]; m = np.maximum(sm(RAD[k]+.082, RAD[k]+.052, d), sm(.042, .026, abs(v))*sm(.385, .41, u)*(u < .8)); h_, w_ = m.shape; y, x = np.indices(m.shape); m = m*sm(0, 6, np.minimum(np.minimum(y, h_-1-y), np.minimum(x, w_-1-x)))*solid[q]; m = blur(m, 1); out.extend([struct.pack("<4i", w[0], w[2], w_, h_), (m*255+.5).astype(np.uint8).tobytes()])
    open(os.path.join(art, "plate_gold.bin"), "wb").write(b"".join(out)); print("gold", count, round(sum(map(len, out))/1e6, 2), "MB")

def ring_of(a):
    y, x = np.nonzero(a > .35)
    if len(x) < 8: return None
    if len(x) > 6000: st = len(x)//6000+1; e = np.concatenate([np.arange(0, len(x), st), [x.argmin(), x.argmax(), y.argmin(), y.argmax(), (x+y).argmin(), (x+y).argmax(), (x-y).argmin(), (x-y).argmax()]])
    else: e = np.arange(len(x))
    p = np.stack([x, y], 1).astype(float); s = p[e]; c = (p.max(0)+p.min(0))/2
    for n_ in range(1, 900): d = s-c; f = s[np.argmax((d*d).sum(1))]; c = c+(f-c)/(n_+1)
    return c, math.sqrt(((s-c)**2).sum(1).max())+.5, p.mean(0), len(p)
def fits():
    """What of a reward's picture is seen: its middle (as part of the width and height) and the radius of a socket that it fills, in points. One line for each picture."""
    files = [(os.path.relpath(os.path.join(r, f), ICONS).replace("\\", "/")[:-4], os.path.join(r, f)) for r, _, fs in os.walk(ICONS) for f in fs if f.endswith(".png")]+[(n, os.path.join(art, n+".png")) for n in ("seal_r1", "seal_r2", "seal_r3", "seal_r4", "seal_r6", "seal_r7")]
    def one(it):
        n, p = it; b = np.array(oi.ImageBuf(p).get_pixels(oi.FLOAT)); a = b[..., 3] if b.shape[2] > 3 else np.ones(b.shape[:2]); h, w = a.shape
        if w > h and "/Flasks/" in n: w //= 3; a = np.maximum(np.maximum(a[:, :w], a[:, w:2*w]), a[:, 2*w:3*w])
        q = ring_of(a)
        if q is None: return None
        c, r0, m, area = q; c = c*.7+m*.3+.5; return f"{n}\t{c[0]/w:.4f}\t{c[1]/h:.4f}\t{r0/(.70-.12*min(1, area/(math.pi*r0*r0))):.2f}"
    with ThreadPoolExecutor(8) as e: L = [x for x in e.map(one, sorted(files)) if x]
    open(os.path.join(art, "plate_fits.bin"), "w", encoding="utf-8", newline="\n").write("\n".join(L)); print("fits", len(L), "of", len(files))

def pour():
    for k in map(int, os.environ.get("POURS", "01234567")):
        w, c = even(f"q{k}"); fs = [f for f in range(0, 210, 2) if os.path.exists(f"{F}/q{k}_{f:03d}.exr")]
        if len(fs) < 105 and not (fs and os.environ.get("DRAFT")): print("pour", k, "is not finished:", len(fs)); continue
        fs = [min(fs, key=lambda g: abs(g-f)) for f in range(0, 210, 2)]     # a draft repeats what is there
        q = np.s_[w[2]:w[3], w[0]:w[1]]; al = np.maximum(ALPHA[q], 1e-3)
        def one(f): t = 6.15+f/60; e = (EMB-(EMB-REST)*float(ez(8.3, 9.3, t))); return tone((half(rd(f"q{k}_{f:03d}")[..., :3][c])+G[q]*e)/al)
        with ThreadPoolExecutor(6) as e: P = list(e.map(one, fs)); full = [x for i in range(105) for x in (P[i], (P[i]+P[min(i+1, 104)])/2)]; write(f"plate_pour{k}", w[1]-w[0], w[3]-w[2], list(e.map(jpeg, full)))
for w_ in what: dict(board=board, turn=turn, gold=gold, fits=fits, pour=pour)[w_]()
