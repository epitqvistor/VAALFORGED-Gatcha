"""The sounds of the board: stone turning and molten gold running from socket to socket (run, run_again, run_fast), and the pour (pour, pour_fast).
The times are those of CubeScene.Run and Poured. usage: pack_plate_sound.py <folder with cube_turning(_fast).ogg> <mod dir>"""
import os, subprocess, sys, numpy as np
SRC, mod = sys.argv[1:3]; OUT = os.path.join(mod, "client-assets", "Audio", "Mods", os.path.basename(os.path.abspath(mod))); R = 48000; WAY = .20
def make(name, T, body):
    n = int(R*T); t = np.arange(n)/R; rg = np.random.default_rng(4); mix = np.zeros((n, 2))
    def band(lo, hi, seed): x = np.fft.rfft(np.random.default_rng(seed).normal(0, 1, n)); f = np.fft.rfftfreq(n, 1/R); x *= np.exp(-np.maximum(0, np.log2(lo/np.maximum(f, 1)))**2*3)*np.exp(-np.maximum(0, np.log2(np.maximum(f, 1)/hi))**2*3); y = np.fft.irfft(x, n); return y/np.abs(y).std()/4
    env = lambda a, b, c, d: np.clip((t-a)/(b-a), 0, 1)*np.clip((d-t)/(d-c), 0, 1)
    def add(x, pan=0.): mix[:, 0] += x*(1-max(0, pan)); mix[:, 1] += x*(1+min(0, pan))
    def clip(f, at, vol): d = np.frombuffer(subprocess.run(["ffmpeg", "-v", "error", "-i", f"{SRC}/{f}.ogg", "-f", "f32le", "-ac", "2", "-ar", str(R), "-"], capture_output=True, check=True).stdout, np.float32).reshape(-1, 2); i = int(at*R); m = min(len(d), n-i); mix[i:i+m] += d[:m]*vol
    wob = 1+.35*np.interp(t, np.arange(0, T+.05, .05), rg.normal(0, 1, len(np.arange(0, T+.05, .05)))); body(t, T, rg, mix, band, env, add, clip, wob)
    x = np.tanh(mix*1.15)*np.minimum(1, (T-t)/min(.5, T/3))[:, None]*.92; subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ac", "2", "-ar", str(R), "-i", "-", "-c:a", "libvorbis", "-q:a", "5", f"{OUT}/cube_{name}.ogg"], input=x.astype("<f4").tobytes(), check=True); print(name, T, "s, peak", round(float(abs(x).max()), 2))
def run(turn, spill, dur, rings, stone, soft):
    def f(t, T, rg, mix, band, env, add, clip, wob):
        clip(stone, max(0, turn-.02), .85); tau = np.clip((t-spill-WAY)/dur, 0, 1); going = (t > spill)*(t < spill+WAY+dur+.3); speed = (1-tau)**1.4*going; pos = rings*(1-(1-tau)**2.4); r = env(spill, spill+min(.25, dur/4), spill+dur, spill+dur+.6)*soft
        add(band(60, 260, 1)*r*(.16+.20*speed)*wob); add(band(500, 1500, 2)*r*(.03+.09*speed)*wob); add(band(4000, 9000, 3)*r*(.015+.045*speed)*wob**2)
        for s in range(1, rings+1):     # a soft ring of the metal at every socket it reaches
            a = t-t[min(np.searchsorted(pos, min(s-.4, rings-.02)), len(t)-1)]; f0 = 310*(1+.03*((s*5) % 4)); x = sum(np.sin(2*np.pi*f0*q*np.maximum(a, 0))*np.exp(-np.maximum(a, 0)*d)*g for q, d, g in ((1, 5, 1), (2.76, 8, .5), (5.4, 13, .25), (.5, 6, .7)))*(a > 0)*np.clip(a/.006, 0, 1); add(x*(.035+.055*(s/rings)**2), .5*np.sin((s % 8)*np.pi/4))
    return f
def pour(k):
    def f(t, T, rg, mix, band, env, add, clip, wob):
        p = env(.1/k, .6/k, 1.2/k, 2.6/k); add(band(45, 190, 5)*p*.42*wob); add(band(300, 1100, 6)*p*.15*wob); add(band(5000, 11000, 7)*p**2*.07*wob**2)
        for _ in range(int(120/k)):     # it ticks as it cools
            i = int((.5/k+rg.exponential(.9/k))*R); m = int(R*.012)
            if i+m < len(t): mix[i:i+m] += (rg.normal(0, 1, m)*np.exp(-np.arange(m)/R*600)*rg.uniform(.01, .05))[:, None]
        add(band(350, 1300, 8)*env(1.6/k, 1.6/k+.2, 1.6/k+.4, 1.6/k+.6)*.18/k**.5)
    return f
make("run", 3.3, run(.06, .58, 1.9, 9, "cube_turning_fast", 1)); make("run_again", 2.9, run(.06, .58, 1.5, 9, "cube_turning_fast", 1)); make("run_fast", 1.6, run(.04, .20, .72, 5, "cube_turning_fast", .8)); make("pour", 2.6, pour(2)); make("pour_fast", 1.6, pour(3))
