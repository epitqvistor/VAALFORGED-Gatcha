"""Makes the sounds of the Reliquary and its gate from nothing, in time with the clips of living.py. usage: make_sounds.py <work dir> <out dir> <ffmpeg>
reliquary_open: stone shakes and turns, the halves break apart (1.65 s), the heart swells and flies into the ring (2.45 to 3.25 s)
gate_open: the ring tears open; gate_close: the gate falls shut (.98 s), then the halves meet (3.10 s), the layers turn back and lock (4.20 s); reliquary_hum, gate_hum: loops of 8 s
offering_set, offering_fit, offering_wrong, offering_join, offering_press: the window in which the four fragments are laid"""
import sys, wave, subprocess, os, numpy as np
WORK, OUT, FF = sys.argv[1:4]; R = 44100; TAU = 2 * np.pi
sm = lambda a, b, x: (lambda k: k * k * (3 - 2 * k))(np.clip((x - a) / (b - a), 0, 1))
class Sound:
    def __init__(s, sec, seed, loop=False): s.N = int(R * sec); s.t = np.arange(s.N) / R; s.q = np.random.default_rng(seed); s.out = np.zeros((s.N, 2)); s.sec = sec; s.loop = loop
    def band(s, x, lo, hi): f = np.fft.rfftfreq(len(x), 1 / R); return np.fft.irfft(np.fft.rfft(x) * np.exp(-(np.log(np.maximum(f, 1) / np.sqrt(lo * hi)) / np.log(hi / lo) * 1.7) ** 4), len(x))   # goes round the end, so noise of a loop has no seam
    def noise(s, lo, hi): x = s.band(s.q.normal(0, 1, s.N), lo, hi); return x / x.std()
    def put(s, x, pan=0., g=1.): s.out[:, 0] += x * g * np.sqrt(.5 - .5 * pan); s.out[:, 1] += x * g * np.sqrt(.5 + .5 * pan)
    def stone(s, at, g, pan=0., size=1.):   # a block struck: dull modes that do not ring, and grit
        k = np.maximum(s.t - at, 0); on = (s.t >= at) * (1 - np.exp(-k / .0011)); x = np.zeros(s.N)
        for f, a, d in ((168, .9, .085), (271, .6, .060), (433, .42, .042), (702, .28, .028), (1180, .16, .017), (2050, .08, .010)): x += a * np.sin(TAU * f / size * s.q.uniform(.94, 1.06) * k + s.q.uniform(0, 6)) * np.exp(-k / (d * size))
        s.put((x + .64 * s.noise(350, 2600) * .3 * np.exp(-k / (.018 * size))) * on, pan, g)
    def boom(s, at, g, f0, f1, d):
        k = np.maximum(s.t - at, 0); on = s.t >= at; s.put(np.sin(TAU * (f1 * k + (f0 - f1) * .06 * (1 - np.exp(-k / .06)))) * np.exp(-k / d) * on * (1 - np.exp(-k / .004)), 0, g); s.put(s.noise(45, 260) * np.exp(-k / (d * .7)) * on * (1 - np.exp(-k / .006)), 0, g * .35)
    def grind(s, a, b, g, turns):   # stone dragged over stone: noise in uneven bites
        e = sm(a, a + .12, s.t) * sm(b, b - .10, s.t); bite = np.clip(s.band(s.q.normal(0, 1, s.N), 9, 34), 0, None); bite /= bite.max(); s.put(s.noise(90, 420) * e * (.35 + bite), -.15, g); s.put(s.noise(420, 1900) * e * bite ** 1.5, .2, g * .6); s.put(np.sin(TAU * turns * s.t + 3 * s.band(s.q.normal(0, 1, s.N), 2, 9)) * e, 0, g * .25)
    def save(s, name, peak, wet=.30, tail=.42):
        M = int(1.9 * R); k = np.arange(M) / R; L = s.N if s.loop else 1 << int(np.ceil(np.log2(s.N + M))); o = s.out
        for ch in (0, 1):   # a wide place of stone
            ir = s.band(s.q.normal(0, 1, M), 110, 2400) * np.exp(-k / tail) * (k > .018); ir /= np.sqrt((ir ** 2).sum()); o[:, ch] += wet * np.fft.irfft(np.fft.rfft(o[:, ch], L) * np.fft.rfft(ir, L), L)[:s.N]
        o = np.tanh(o / np.abs(o).max() * 1.4) / np.tanh(1.4) * peak
        if not s.loop: o *= sm(s.sec, s.sec - .9, s.t)[:, None]
        p = f"{WORK}/{name}.wav"; w = wave.open(p, "wb"); w.setnchannels(2); w.setsampwidth(2); w.setframerate(R); w.writeframes((o * 32767).astype("<i2").tobytes()); w.close(); os.makedirs(OUT, exist_ok=True)
        subprocess.run([FF, "-y", "-v", "error", "-i", p, "-c:a", "libvorbis", "-q:a", "5", "-map_metadata", "-1", f"{OUT}/{name}.ogg"], check=True)
        e = [np.sqrt((o[int(i * R / 4):int((i + 1) * R / 4)] ** 2).mean()) for i in range(int(s.sec * 4))]; print(name, f"{s.sec} s peak {np.abs(o).max():.2f}", "loudness each 1/4 s:", " ".join(f"{x * 100:.0f}" for x in e), "" if not s.loop else f"seam {np.abs(o[0] - o[-1]).max():.4f}")

s = Sound(5.8, 41); t = s.t   # the Reliquary opens
s.put(s.noise(40, 150) * sm(.0, 1.4, t) * sm(1.7, 1.62, t), 0, .15); s.grind(.22, 1.60, .17, 41)
for i in range(12): a = .30 + 1.22 * (i / 12) ** .85 + s.q.uniform(-.02, .02); s.stone(a, .05 + .10 * i / 12, s.q.uniform(-.6, .6), s.q.uniform(.6, 1.))
s.stone(1.62, .50, -.1, 1.7); s.boom(1.70, .75, 135, 44, .50); s.stone(1.71, .50, -.55, 1.5); s.stone(1.74, .50, .55, 1.4)
for i in range(22): a = 1.72 + s.q.exponential(.22); s.stone(a, .12 * np.exp(-(a - 1.72) * 2) * s.q.uniform(.4, 1), s.q.uniform(-.9, .9), s.q.uniform(.42, .8))
s.grind(1.74, 3.10, .12, 33); s.stone(3.14, .18, -.6, 1.6); s.stone(3.20, .18, .6, 1.6)   # the halves glide apart and settle over the hands
heart = sm(1.65, 2.4, t) * sm(3.32, 3.20, t); fly = sm(2.45, 3.25, t)
for f, p in ((98., -.3), (147., .3), (196.5, 0), (294., -.5), (392.5, .5)): s.put(np.sin(TAU * (f * t + f * .42 * np.maximum(t - 2.45, 0) ** 2) + 1.4 * np.sin(TAU * .9 * t + f)) * heart * (.6 + .6 * fly), p, .045)   # its heart: a low chord that rises in the flight
s.put(s.noise(180, 1100) * sm(2.45, 3.18, t) ** 2 * sm(3.32, 3.22, t), -.1, .15); s.put(s.noise(900, 3600) * sm(2.6, 3.2, t) ** 3 * sm(3.30, 3.22, t), .2, .07)
for k in np.arange(1.9, 3.1, .42): s.boom(k, .20, 74, 47, .16); s.boom(k + .13, .13, 68, 45, .14)   # and it beats
s.save("reliquary_open", .84)

s = Sound(4.4, 42); t = s.t   # the ring tears open
s.boom(.02, .95, 120, 34, .85); s.stone(.03, .35, 0, 1.8); a = np.exp(-t / .42) * (1 - np.exp(-t / .01)); crack = np.clip(s.band(s.q.normal(0, 1, s.N), 18, 70), 0, None); crack /= crack.max()
s.put(s.noise(300, 2100) * a * (.3 + crack), -.35, .22); s.put(s.noise(700, 4200) * a * crack, .35, .15)   # torn open, in fits
turn = .6 + .4 * np.sin(TAU * (.5 * t + 1.1 * np.exp(-t) * t)); e = sm(.05, .6, t) * sm(4.4, 1.8, t); s.put(s.noise(110, 620) * e * turn, -.4, .17); s.put(s.noise(110, 620) * e * (1.2 - turn), .4, .17); s.put(s.noise(620, 2300) * e * turn ** 2, .1, .05)
for f, p in ((55., 0), (82.5, -.3), (110.6, .3), (164.8, 0)): s.put(np.sin(TAU * f * t + 1.8 * np.sin(TAU * .37 * t + f)) * e, p, .075)
for i in range(18): b = .10 + 1.5 * (i / 18); s.stone(b, .05 + .05 * (i % 3 == 0), .75 * np.sin(i * .7), .62 + .02 * i)   # the teeth take fire one after another
s.save("gate_open", .88, .34, .55)

s = Sound(6.0, 43); t = s.t   # the gate falls shut, its heart comes back, the halves meet, the layers turn and lock
s.put(s.noise(200, 1700) * sm(0, .92, t) ** 2 * sm(1.04, .96, t), 0, .20); s.put(s.noise(90, 420) * sm(0, .8, t) * sm(1.04, .96, t), 0, .15); s.boom(.97, .55, 150, 48, .34)
e = sm(1.0, 1.35, t) * sm(3.05, 2.55, t)
for f, p in ((98., -.3), (147., .3), (196.5, 0)): s.put(np.sin(TAU * f * (t - .035 * (t - 1) ** 2) + 1.4 * np.sin(TAU * .9 * t + f)) * e, p, .045)
s.grind(1.55, 3.08, .13, 36); s.boom(3.10, .80, 118, 40, .50); s.stone(3.10, .55, -.2, 1.6); s.stone(3.115, .50, .25, 1.45); s.grind(3.24, 4.14, .15, 44)
for i in range(7): s.stone(3.36 + .115 * i, .07, (-.5, .4, -.2, .5, 0, -.3, .3)[i], .8 + .05 * i)
s.stone(4.20, .62, 0, 1.5); s.boom(4.20, .45, 104, 46, .30); s.stone(4.27, .20, .3, 1.)
s.save("gate_close", .82)

def lfo(s, n, ph): return .5 + .5 * np.sin(TAU * n / 8 * s.t + ph)   # a whole number of turns in the loop
s = Sound(8, 44, True); t = s.t   # near the Reliquary: a stone that breathes
for f, p, n in ((55.125, 0, 1), (82.5, -.4, 2), (110.25, .4, 1), (165.125, .1, 3)): s.put(np.sin(TAU * f * t + 1.2 * np.sin(TAU * t / 4 + f)) * (.35 + .65 * lfo(s, n, f)), p, .10 if f < 100 else .05)
s.put(s.noise(60, 260) * (.4 + .6 * lfo(s, 1, 0)), 0, .05); s.put(s.noise(300, 900) * lfo(s, 2, 1) ** 2, .2, .012)
for i, k in enumerate((1.3, 3.1, 5.2, 6.6)): s.stone(k, .035, (-.5, .4, -.2, .6)[i], .9 + .15 * i)
s.save("reliquary_hum", .60, .25)
s = Sound(8, 45, True); t = s.t   # the open gate: a whirl that goes round
for d in (0, np.pi): s.put(s.noise(90, 480) * (.35 + .65 * lfo(s, 4, d)), -.55 if d else .55, .12); s.put(s.noise(480, 1700) * lfo(s, 4, d + .8) ** 2, .55 if d else -.55, .035)
for f, p, n in ((41.25, 0, 2), (61.875, -.3, 3), (82.625, .3, 2), (123.75, 0, 5)): s.put(np.sin(TAU * f * t + 1.6 * np.sin(TAU * t / 2 + f)) * (.4 + .6 * lfo(s, n, f)), p, .09)
s.save("gate_hum", .66, .30)

# ---- the window: near and dry, for these are in the player's hands
s = Sound(.9, 51); s.stone(.012, .55, -.05, 1.0); s.stone(.055, .16, .15, .7); s.grind(.03, .20, .05, 60); s.save("offering_set", .50, .12, .16)
s = Sound(1.6, 52); t = s.t; s.stone(.012, .60, 0, 1.15); s.stone(.060, .22, .1, .8); s.boom(.015, .22, 110, 58, .16); e = sm(.05, .35, t) * np.exp(-np.maximum(t - .3, 0) / .42)   # it fits: the stone warms
for f, p in ((147., -.2), (220.5, .2), (294., 0)): s.put(np.sin(TAU * f * t + 1.1 * np.sin(TAU * 1.3 * t + f)) * e, p, .045)
s.put(s.noise(900, 3200) * e * .5, .1, .030); s.save("offering_fit", .56, .16, .26)
s = Sound(1.3, 53)   # it does not fit: four stones jar against each other
for i in range(9): s.stone(.012 + .046 * i + s.q.uniform(-.008, .008), .34 * np.exp(-i * .22), (-.5, .5)[i % 2], .9 + .4 * (i % 3) / 2)
s.boom(.02, .35, 88, 46, .20); s.grind(.03, .46, .16, 28); s.save("offering_wrong", .58, .14, .20)
s = Sound(2.8, 54); t = s.t   # the four slide together (.10 to .90 s), meet and burn
s.grind(.06, .92, .16, 40); s.put(s.noise(160, 900) * sm(.1, .88, t) ** 2 * sm(.95, .90, t), 0, .10); s.stone(.900, .60, -.3, 1.6); s.stone(.912, .55, .3, 1.45); s.boom(.905, .70, 118, 42, .42); s.stone(.99, .16, .1, .8)
fire = sm(.90, 1.02, t) * np.exp(-np.maximum(t - 1.02, 0) / .70); crack = np.clip(s.band(s.q.normal(0, 1, s.N), 14, 60), 0, None); crack /= crack.max(); s.put(s.noise(140, 760) * fire, -.2, .16); s.put(s.noise(800, 3600) * fire * (.2 + crack), .2, .10)
for f, p in ((98., -.3), (147., .3), (196.5, 0), (294., 0)): s.put(np.sin(TAU * f * t + 1.3 * np.sin(TAU * .9 * t + f)) * fire, p, .055)
s.save("offering_join", .74, .24, .36)
s = Sound(1.2, 55); s.stone(.012, .45, 0, 1.5); s.boom(.015, .60, 96, 40, .34); s.stone(.10, .14, .2, .8); s.save("offering_press", .60, .20, .30)
