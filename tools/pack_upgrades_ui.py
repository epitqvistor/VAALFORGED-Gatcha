"""The buttons, plates and the shade round the window of the upgrades. The buttons and the plate are the game's own art, so what this makes is never to be published.
usage: python tools/pack_upgrades_ui.py <folder of the extracted UI pictures> <mod dir>   (numpy and ffmpeg)"""
import os, subprocess, sys
import numpy as np
src, mod = sys.argv[1], sys.argv[2]
art = os.path.join(mod, "client-assets", "Art", "Mods", os.path.basename(os.path.normpath(mod)))
def load(name, w, h): return np.frombuffer(subprocess.run(["ffmpeg", "-v", "error", "-i", os.path.join(src, name + ".png"), "-f", "rawvideo", "-pix_fmt", "rgba", "-"], stdin=subprocess.DEVNULL, stdout=subprocess.PIPE, check=True).stdout, np.uint8).reshape(h, w, 4)
def save(name, p): subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgba", "-s", f"{p.shape[1]}x{p.shape[0]}", "-i", "-", os.path.join(art, name + ".png")], input=np.clip(p, 0, 255).astype(np.uint8).tobytes(), check=True)
# As it is above, under the mouse below: the left end 42 wide, the middle 42, the right end 41.
save("tree_button", np.concatenate([np.concatenate([load(f"ButtonGeneric{look}{part}", w, 77) for part, w in (("Left", 42), ("Middle", 42), ("Right", 41))], 1) for look in ("Normal", "Hover")]))
plate = load("tree/PointsBackground", 466, 66); save("tree_points", plate)
grey = plate[..., :3] @ np.array([.42, .46, .12]); cold = plate.astype(np.float32).copy()
cold[..., :3] = grey[..., None] * np.array([1.02, 1.28, 1.44]); save("tree_hollow", cold)
y, x = np.mgrid[:270, :480]; r = np.hypot((x - 239.5) / 480 * 1.92, (y - 148) / 270 * 1.08) / 1.92
shade = np.zeros((270, 480, 4)); shade[..., :3] = (3, 4, 5); t = np.clip((r - .17) / .45, 0, 1); shade[..., 3] = 176 * t + np.random.default_rng(1).random((270, 480)) - .5; save("tree_shade", shade)
bar = np.zeros((16, 8, 4)); f = np.linspace(0, 1, 16)[:, None]
bar[..., :3] = np.stack([np.interp(f, [0, .6, 1], c) for c in ((224, 138, 91), (165, 77, 45), (72, 22, 11))], -1); bar[..., 3] = 255; save("tree_bar", bar)
# The names of the arms, 600 x 80 units each at 1.5 pixels, with their shadow; and the same at half the size.
import re
arms = re.findall(r'^\s+\("([A-Z][\w ]+)", -?[\d.]+f, -?[\d.]+f\),', open(os.path.join(mod, "UpgradeNodes.cs"), encoding="utf-8").read(), re.M)
if len(arms) != 8: sys.exit(f"{len(arms)} arms")
draw = ",".join(f"drawtext=fontfile=Fontin-SmallCaps.ttf:text='{a}':fontsize=87:fontcolor=white:x=(w-text_w)/2:y={120 * i + 60}-34" for i, a in enumerate(arms))
ink = np.frombuffer(subprocess.run(["ffmpeg", "-v", "error", "-f", "lavfi", "-i", "color=black:s=900x960", "-vf", draw + ",format=gray", "-frames:v", "1", "-f", "rawvideo", "-pix_fmt", "gray", "-"], cwd=src, stdin=subprocess.DEVNULL, stdout=subprocess.PIPE, check=True).stdout, np.uint8).reshape(960, 900) / 255.0
def blur(a, r):
    k = np.exp(-np.linspace(-2, 2, 2 * r + 1) ** 2); k /= k.sum()
    for ax in (0, 1): a = np.apply_along_axis(lambda v: np.convolve(v, k, "same"), ax, a)
    return a
dark = np.zeros_like(ink)
for i in range(8): dark[120 * i:120 * i + 120] = np.clip(np.roll(blur(ink[120 * i:120 * i + 120], 14), 4, 0) * 1.5, 0, .92)
tint = np.repeat(np.array([[211, 185, 129]] * 7 + [[169, 196, 214]], float), 120, 0)[:, None]
alpha = ink + dark * (1 - ink); names = np.dstack([(tint * ink[..., None] + np.array([6, 4, 3]) * (dark * (1 - ink))[..., None]) / np.maximum(alpha, 1e-6)[..., None], alpha * 255])
save("tree_names", names)
p = names.copy(); p[..., :3] *= p[..., 3:] / 255; p = p.reshape(480, 2, 450, 2, 4).mean((1, 3)); p[..., :3] /= np.maximum(p[..., 3:] / 255, 1e-6); save("tree_names_half", p); print("OK")
