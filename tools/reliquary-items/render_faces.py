"""The Faces as buff icons: a sign cut into the Reliquary's dark stone and lit by its ember from within. Rendered on the processor.
Run: blender -b --factory-startup -P tools/reliquary-items/render_faces.py -- <folder with the Reliquary's maps> <out folder> [size] [samples] [only these, by comma]"""
import bpy, math, os, sys
from mathutils import Vector

src, out, *more = sys.argv[sys.argv.index("--") + 1:]
size, samples = int(more[0]) if more else 512, int(more[1]) if len(more) > 1 else 48
only = more[2].split(",") if len(more) > 2 else None
EMBER, GOLD, RED, PALE = (1, 0.2, 0.02), (1, 0.36, 0.06), (1, 0.03, 0.01), (1, 0.5, 0.18)
BONE = (0.34, 0.5, 0.66)  # the cold light of the Hollow Faces


def circle(x, y, r, n=40, a=0, b=360): return [(x + r * math.cos(math.radians(a + (b - a) * i / n)), y + r * math.sin(math.radians(a + (b - a) * i / n))) for i in range(n if b - a == 360 else n + 1)]
def turned(shape, degrees, x=0, y=0, s=1):
    c, d = math.cos(math.radians(degrees)), math.sin(math.radians(degrees)); return [(x + s * (px * c - py * d), y + s * (px * d + py * c)) for px, py in shape]
def mirrored(shape): return [(-x, y) for x, y in reversed(shape)]
def crescent(r, inner, shift, a, b, n=28):
    return circle(0, 0, r, n, a, b) + list(reversed([(x + shift[0], y + shift[1]) for x, y in circle(0, 0, inner, n, a, b)]))
def drop(x, y, r, tall, n=30):
    pts = []
    for i in range(n):
        t = math.tau * i / n; pts.append((x + r * math.sin(t) * math.sin(t / 2) ** 1.15 * 1.18, y + tall * math.cos(t)))
    return pts


def smooth(shape, times=2, closed=True):
    for _ in range(times):
        new = []
        for i in range(len(shape) if closed else len(shape) - 1):
            (ax, ay), (bx, by) = shape[i], shape[(i + 1) % len(shape)]
            new += [(ax * .75 + bx * .25, ay * .75 + by * .25), (ax * .25 + bx * .75, ay * .25 + by * .75)]
        shape = new if closed else [shape[0]] + new + [shape[-1]]
    return shape
def feather(base, tip, bend, wide, n=22):
    """A blade that sweeps from base to tip."""
    (ax, ay), (bx, by) = base, tip; dx, dy = bx - ax, by - ay; length = math.hypot(dx, dy); nx, ny = -dy / length, dx / length
    middle = []
    for i in range(n + 1):
        t = i / n; k = bend * 4 * t * (1 - t); middle.append((ax + dx * t + nx * k, ay + dy * t + ny * k, wide * math.sin(math.pi * t ** 0.75) ** 0.8))
    return [(x + nx * w, y + ny * w) for x, y, w in middle] + [(x - nx * w * .55, y - ny * w * .55) for x, y, w in reversed(middle)][1:-1]


SKULL = [(0, .76), (.3, .74), (.5, .58), (.6, .32), (.56, .06), (.46, -.1), (.5, -.26), (.34, -.34), (.28, -.44), (.27, -.68), (.12, -.76), (0, -.76)]
SKULL = smooth(SKULL + mirrored(SKULL[1:-1]))
EYE = smooth([(.09, .1), (.2, .25), (.42, .24), (.45, .02), (.3, -.12), (.14, -.08)])
NOSE = [(0, -.1), (.08, -.28), (0, -.24), (-.08, -.28)]
FLAME = smooth([(-.02, -.74), (.3, -.68), (.52, -.4), (.5, -.06), (.38, .2), (.36, .38), (.22, .14), (.2, .5), (.0, .86), (-.02, .46), (-.2, .22), (-.27, .46), (-.4, .12), (-.52, -.14), (-.5, -.46), (-.3, -.68)], 2)
BLADE = [(0, -.84), (.12, -.62), (.1, .24), (.34, .29), (.36, .4), (.085, .38), (.075, .62), (.13, .72), (0, .83)]
BLADE = BLADE + mirrored(BLADE[1:-1])
CLAW = smooth([(-.36, .76), (-.1, .42), (.07, .04), (.12, -.36), (.04, -.78), (-.1, -.36), (-.2, .04), (-.3, .4)], 1)
SHIELD = [(0, .8), (.24, .68), (.58, .62), (.6, .1), (.46, -.34), (.22, -.62), (0, -.8)]
SHIELD = smooth(SHIELD + mirrored(SHIELD[1:-1]), 1)
ROCK = [(0, .44), (.26, .2), (.3, -.1), (.12, -.4), (-.1, -.44), (-.28, -.14), (-.24, .22)]
eyes = lambda a: [(x * 1.0 + .4 * math.cos(math.radians(a)), y + .4 * math.sin(math.radians(a))) for x, y in smooth([(-.27, 0), (-.1, .15), (.1, .15), (.27, 0), (.1, -.15), (-.1, -.15)], 2)]
pupil = lambda a: circle(.4 * math.cos(math.radians(a)), .4 * math.sin(math.radians(a)), .06, 16)

def star(points, outer, inner, a=90): return [(q * math.cos(math.radians(a + 180 * i / points)), q * math.sin(math.radians(a + 180 * i / points))) for i in range(points * 2) for q in [inner if i % 2 else outer]]
def both(half): return half + mirrored([p for p in half if abs(p[0]) > 1e-6])
def shut(shape): return shape + shape[:1]
def at(shape, x, y, s=1): return turned(shape, 0, x, y, s)
BOLT = [(.2, .82), (-.4, -.04), (-.06, -.04), (-.22, -.82), (.42, .16), (.06, .16), (.34, .82)]
BOOT = smooth([(-.34, .74), (.12, .74), (.14, .56), (.1, .1), (.24, -.14), (.6, -.26), (.72, -.44), (.7, -.6), (-.36, -.6), (-.38, -.3), (-.28, .1)], 1)
ANVIL = [(-.8, .3), (-.44, .38), (.62, .38), (.62, .14), (.24, .04), (.14, -.22), (.42, -.4), (.42, -.58), (-.42, -.58), (-.42, -.4), (-.14, -.22), (-.2, .0), (-.5, .08)]
NEEDLE = [(0, -.84), (.065, .3), (.075, .62), (0, .82), (-.075, .62), (-.065, .3)]
COLUMN = both([(0, .78), (.52, .78), (.52, .62), (.32, .5), (.26, -.5), (.44, -.6), (.44, -.76), (0, -.76)])
SOLE = smooth([(-.02, .42), (.15, .34), (.18, .1), (.1, -.1), (-.08, -.1), (-.17, .12), (-.15, .33)], 2)
HEEL = smooth([(-.09, -.2), (.1, -.2), (.1, -.4), (0, -.46), (-.1, -.4)], 2)
GOBLET = smooth(both([(0, .22), (.5, .22), (.48, -.04), (.3, -.26), (.09, -.34), (.07, -.56), (.34, -.68), (.34, -.78), (0, -.78)]), 1)
GLASS = both([(0, .76), (.5, .76), (.5, .64), (.42, .6), (.38, .34), (.07, .03), (.07, -.03), (.38, -.34), (.42, -.6), (.5, -.64), (.5, -.76), (0, -.76)])
BELL = smooth(both([(0, .6), (.14, .56), (.27, .34), (.31, -.06), (.44, -.34), (0, -.34)]), 1)
HEART = smooth([(0, -.8), (.36, -.46), (.6, -.1), (.52, .2), (.26, .26), (0, .06), (-.26, .26), (-.52, .2), (-.6, -.1), (-.36, -.46)], 2)
MASK = smooth(both([(0, .62), (.24, .6), (.34, .34), (.32, -.06), (.2, -.44), (0, -.6)]), 1)
SLIT = smooth([(.06, .1), (.14, .2), (.27, .2), (.22, .08)], 1)
HALF = [(-.04, .8), (-.24, .68), (-.58, .62), (-.6, .1), (-.46, -.34), (-.22, -.62), (-.08, -.72), (-.2, -.4), (.02, -.14), (-.18, .14), (.04, .42)]
LID = smooth([(-.8, 0), (-.4, .36), (0, .46), (.4, .36), (.8, 0), (.4, -.34), (0, -.42), (-.4, -.34)], 2)
PAN = lambda x, y: [(x - .27, y), (x + .27, y), (x + .17, y - .16), (x - .17, y - .16)]
pip = lambda x, y, r=.045: shut(circle(x, y, r, 12))

# name: colour, shapes (outline, holes), thin strokes
SIGNS = {
    "Malice": (EMBER, [(turned(BLADE, 38, .02, 0, .98), []), (turned(BLADE, -38, -.02, 0, .98), [])], [[(-.12, .74), (0, .6), (.12, .74)], [(-.12, -.74), (0, -.6), (.12, -.74)]]),
    "Fervour": (EMBER, [(turned(BLADE, -32, .04, .02, .98), [])], [circle(0, 0, q, 18, a, a + w) for q, a, w in ((.6, 100, 62), (.76, 112, 66), (.6, 280, 62), (.76, 292, 66))] + [[(-.42, .5), (-.28, .52), (-.32, .38)], [(.42, -.5), (.28, -.52), (.32, -.38)]]),
    "Road": (PALE, [(BOOT, [])] + [(feather((-.24, y), (-.86, y + h), -.16, .1), []) for y, h in ((-.02, .56), (-.16, .36), (-.3, .14))], [[(-.36, -.72), (.7, -.72)], [(-.3, .52), (.13, .52)], [(-.02, .3), (.1, .3)], [(-.04, .12), (.1, .12)], [(.0, -.06), (.18, -.08)]]),
    "Iron": (GOLD, [(ANVIL, [])], [[(.0, .54), (.0, .78)], [(-.18, .54), (-.32, .74)], [(.18, .54), (.32, .74)], [(-.32, .26), (.5, .26)], [(-.3, -.48), (.3, -.48)]]),
    "Fortune": (GOLD, [(circle(-.36, -.3, .36), [circle(-.36, -.3, .25)]), (circle(.38, -.3, .36), [circle(.38, -.3, .25)]), (circle(0, .36, .36), [circle(0, .36, .25)])],
                [shut([(x, y + .13), (x + .09, y), (x, y - .13), (x - .09, y)]) for x, y in ((-.36, -.3), (.38, -.3), (0, .36))]),
    "Needles": (PALE, [(turned(NEEDLE, a, x, -.02, .98), [turned(circle(0, .58, .028, 12), a, x, -.02, .98)]) for a, x in ((26, -.12), (0, 0), (-26, .12))], [circle(0, -.1, .74, 12, a, a + 34) for a in (163, -17)]),
    "Cruelty": (RED, [(star(4, .84, .2), [circle(0, 0, .1, 20)])], [shut(star(4, .5, .3, 45))]),
    "Reach": (EMBER, [(circle(0, 0, .2), [])] + [(turned([(0, .8), (.13, .56), (0, .62), (-.13, .56)], a), []) for a in range(0, 360, 45)], [shut(circle(0, 0, .36)), shut(circle(0, 0, .48))]),
    "Resolve": (GOLD, [(COLUMN, [])], [[(x, .48), (x * .82, -.5)] for x in (-.16, 0, .16)] + [[(-.42, .62), (.42, .62)], [(-.36, -.62), (.36, -.62)]]),
    "Hours": (GOLD, [(circle(0, 0, .56, 36, 50, 310) + list(reversed(circle(.2, 0, .43, 36, 68, 292))), []), (turned(star(4, .22, .07), 0, .22, 0), [])],
              [[(q * math.cos(math.radians(a)), q * math.sin(math.radians(a))) for q in (.68, .8 if a % 90 else .86)] for a in range(0, 360, 30)] + [circle(0, 0, .68, 60)]),
    "Wanderer": (PALE, [(turned(q, -14, -.3, -.3, 1), []) for q in (SOLE, HEEL)] + [(turned(mirrored(q), -14, .32, .3, 1), []) for q in (SOLE, HEEL)], [[(-.7, .02), (-.62, .28)], [(-.52, .5), (-.34, .68)], [(.7, -.1), (.64, -.36)], [(.5, -.56), (.3, -.7)]]),
    "Avarice": (GOLD, [(GOBLET, []), (circle(0, .5, .15, 24), []), (circle(-.32, .42, .12, 24), []), (circle(.32, .42, .12, 24), [])], [[(-.42, .08), (.42, .08)], [(0, .72), (0, .82)], [(-.4, .62), (-.46, .72)], [(.4, .62), (.46, .72)]]),
    "Thirst": (RED, [(turned(CLAW, 0, -.3, .16, .8), []), (mirrored(turned(CLAW, 0, -.3, .16, .8)), []), (drop(0, -.42, .19, .32), [])], [smooth([(-.78, .7), (-.3, .84), (0, .74), (.3, .84), (.78, .7)], 2, False)]),
    "Scythe": (RED, [(feather((.34, .62), (-.78, .02), -.3, .2), []), ([(.32, .74), (.42, .7), (.02, -.8), (-.08, -.76)], [])], [[(.14, .02), (.34, -.04)], [(.04, -.34), (.24, -.4)], smooth([(.5, .36), (.62, .0), (.52, -.34)], 2, False)]),
    "Unmaking": (EMBER, [(at(HALF, -.06, .02), []), (at([(.1, .72), (.24, .66), (.58, .6), (.6, .08), (.46, -.36), (.22, -.64), (.06, -.74), (-.04, -.42), (.18, -.16), (-.02, .12), (.2, .4)], .08, -.04), [])], [[(-.46, .4), (-.44, .1)], [(.5, .3), (.48, .0)]]),
    "Grudge": (RED, [(LID, [circle(0, .02, .27, 30)]), (smooth([(0, .24), (.07, .02), (0, -.2), (-.07, .02)], 1), [])], [[(.3, .78), (.18, .44)], [(-.08, -.46), (-.22, -.8)], [(.46, .7), (.38, .5)], [(-.26, -.46), (-.36, -.68)], smooth([(-.66, .4), (-.36, .6), (0, .66)], 2, False)]),
    "Hourglass": (GOLD, [(GLASS, []), (smooth([(-.24, -.56), (.24, -.56), (.1, -.38), (0, -.28), (-.1, -.38)], 1), [])], [[(-.4, .62), (.4, .62)], [(-.4, -.62), (.4, -.62)], [(-.24, .34), (.24, .34)], [(0, .0), (0, -.24)], [(-.6, .6), (-.6, -.6)], [(.6, .6), (.6, -.6)]]),
    "Pendulum": (PALE, [(circle(.42, -.36, .24, 32), [circle(.42, -.36, .11, 24)]), ([(-.04, .8), (.04, .8), (.37, -.13), (.3, -.1)], [])], [circle(0, .78, 1.36, 20, 236, 278), shut(circle(-.42, -.36, .16, 24)), [(-.03, .7), (-.36, -.2)], [(-.34, .82), (.34, .82)]]),
    "Die": (EMBER, [([(0, .8), (.66, .44), (0, .1), (-.66, .44)], []), ([(-.7, .34), (-.04, .0), (-.04, -.78), (-.7, -.42)], []), ([(.7, .34), (.04, .0), (.04, -.78), (.7, -.42)], [])],
            [pip(0, .45, .06)] + [pip(x, y) for x, y in ((-.56, .1), (-.37, -.22), (-.18, -.52))] + [pip(x, y) for x, y in ((.56, .12), (.56, -.12), (.56, -.36), (.18, -.1), (.18, -.34), (.18, -.58))]),
    "Debt": (GOLD, [([(-.05, .74), (.05, .74), (.05, -.62), (.3, -.68), (.3, -.78), (-.3, -.78), (-.3, -.68), (-.05, -.62)], []), (PAN(-.48, -.2), []), (PAN(.48, .14), [])], [[(-.56, .42), (.56, .66)], [(-.48, .44), (-.74, -.18)], [(-.48, .44), (-.22, -.18)], [(.48, .64), (.74, .16)], [(.48, .64), (.22, .16)], pip(0, .54, .07)]),
    "Twin": (EMBER, [(turned(MASK, 10, -.38, .06, .98), [turned(SLIT, 10, -.38, .06, .98), turned(mirrored(SLIT), 10, -.38, .06, .98)]), (turned(MASK, -10, .38, -.06, .98), [turned(SLIT, -10, .38, -.06, .98), turned(mirrored(SLIT), -10, .38, -.06, .98)])],
             [turned([(-.1, -.24), (0, -.28), (.1, -.24)], 10, -.38, .06), turned([(-.1, -.28), (0, -.22), (.1, -.28)], -10, .38, -.06)]),
    "Echo": (BONE, [(at(MASK, 0, 0, 1.05), [at(SLIT, 0, 0, 1.05), at(mirrored(SLIT), 0, 0, 1.05), circle(0, -.32, .1, 20)])], [circle(0, 0, q, 16, a - w, a + w) for q, w in ((.54, 36), (.67, 38), (.8, 40)) for a in (0, 180)]),
    "Breath": (BONE, [(HEART, [])], [smooth(q, 2, False) for q in ([(0, .2), (.16, .38), (-.12, .56), (.06, .82)], [(-.3, .4), (-.18, .52), (-.38, .66), (-.28, .8)], [(.32, .4), (.44, .52), (.24, .64), (.36, .78)])]
               + [[(.02, .06), (-.1, -.12), (.08, -.24), (-.06, -.4), (.03, -.54)], [(-.1, -.12), (-.24, -.18)], [(.08, -.24), (.24, -.26)]]),
    "Annihilation": (BONE, [(star(12, .84, .5), [circle(0, 0, .4, 48)])], [shut(circle(0, 0, .29, 40)), [(-.14, .14), (.14, -.14)], [(-.14, -.14), (.14, .14)]]),
    "Ruin": (EMBER, [(BLADE, [])], [[(.14, -.1), (.3, .02), (.4, -.06), (.66, .1)], [(.13, -.34), (.3, -.36), (.42, -.52), (.62, -.52)], [(-.14, -.1), (-.28, -.02), (-.42, -.12), (-.68, .04)],
                                 [(-.13, -.34), (-.27, -.42), (-.4, -.4), (-.6, -.6)], [(.3, .02), (.34, .16)], [(-.42, -.12), (-.5, -.26)], [(0, .2), (0, -.6)]]),
    "Slaughter": (RED, [(turned(CLAW, 0, -.36, .02, .94), []), (turned(CLAW, 0, .1, .04, 1.06), []), (turned(CLAW, 0, .54, .02, .94), [])], []),
    "Stone": (GOLD, [(SHIELD, [])], [[(x * .74, y * .76) for x, y in SHIELD + SHIELD[:1]], [(0, .3), (0, -.34)], [(-.24, .06), (.24, .06)]]),
    "Haste": (PALE, [(feather((-.62, -.6), (.74, .62), .24, .125), []), (feather((-.52, -.62), (.76, .2), .16, .105), []), (feather((-.4, -.68), (.6, -.2), .1, .085), [])], [[(-.76, .34), (-.4, .5)], [(-.8, .02), (-.52, .14)]]),
    "Blood": (RED, [(drop(0, -.08, .5, .74), []), (drop(.6, .44, .13, .22), []), (drop(-.58, .5, .11, .18), [])], [drop(0, -.24, .27, .4) + [drop(0, -.24, .27, .4)[0]]]),
    "Embers": (EMBER, [(FLAME, [])], [turned(FLAME, 0, .02, -.26, .48) + [turned(FLAME, 0, .02, -.26, .48)[0]], [(.58, .5), (.62, .62)], [(-.52, .62), (-.55, .73)], [(.4, .72), (.41, .8)]]),
    "Omen": (GOLD, [(eyes(a), []) for a in (90, 210, 330)], [circle(0, 0, .77, 24, a, a + 76) for a in (112, 232, 352)] + [pupil(a) + [pupil(a)[0]] for a in (90, 210, 330)]),
    "Skull": (RED, [(SKULL, [EYE, mirrored(EYE), NOSE])], [[(x, -.5), (x, -.7)] for x in (-.12, 0, .12)]),
}

# The Faces of the builds. Their colour is their rarity's: pale for Faint, gold for Bright, ember for Radiant, the cold light for Hollow.
ARROW = [(0, .86), (.15, .5), (.04, .56), (.04, -.5), (.15, -.62), (.15, -.84), (0, -.7), (-.15, -.84), (-.15, -.62), (-.04, -.5), (-.04, .56), (-.15, .5)]
def gear(teeth, r, deep, a=0): return [(q * math.cos(math.radians(a + 360 * (i + k) / teeth)), q * math.sin(math.radians(a + 360 * (i + k) / teeth))) for i in range(teeth) for q, k in ((r - deep, -.29), (r, -.17), (r, .17), (r - deep, .29))]
def oval(x, y, w, h, n=36, a=0, b=360): return [(x + w * px, y + h * py) for px, py in circle(0, 0, 1, n, a, b)]
def arc(x, y, r, a, b, n=20): return circle(x, y, r, n, a, b)
def link(shape, thick): return shape, [at(shape, 0, 0, thick)]
MAUL = both([(0, .8), (.1, .8), (.1, .68), (.46, .74), (.56, .62), (.56, .22), (.46, .1), (.1, .16), (.07, .1), (.07, -.66), (.12, -.72), (.1, -.84), (0, -.84)])
METEOR = smooth([(-.5, -.12), (-.18, .02), (.02, -.2), (.04, -.5), (-.16, -.76), (-.5, -.8), (-.76, -.58), (-.76, -.28)], 1)
HALBERD = [(-.05, -.86), (.05, -.86), (.05, .06), (.2, .1), (.5, -.06), (.62, .24), (.5, .56), (.2, .4), (.05, .44), (.1, .56), (0, .88), (-.1, .56), (-.05, .44), (-.16, .36), (-.42, .4), (-.2, .2), (-.05, .14)]
HORNED = smooth(both([(0, .3), (.2, .34), (.34, .3), (.52, .44), (.6, .82), (.8, .5), (.7, .14), (.44, .0), (.38, -.3), (.2, -.62), (0, -.74)]), 1)
TREE = smooth(both([(0, .1), (.05, .12), (.07, -.3), (.14, -.56), (.4, -.74), (.12, -.7), (0, -.78)]), 1)
LEAF = lambda a, x, y, s: turned([(0, 0), (.2, .22), (.2, .5), (0, .82), (-.2, .5), (-.2, .22)], a, x, y, s)
VESICA = smooth([(0, .84), (.24, .52), (.28, .24), (0, -.1), (-.28, .24), (-.24, .52)], 2)
TOWER = both([(0, .56), (.1, .56), (.1, .74), (.3, .74), (.3, .56), (.4, .56), (.4, .74), (.6, .74), (.6, .36), (.44, .22), (.44, -.5), (.62, -.66), (.62, -.8), (0, -.8)])
GATE = both([(0, -.2), (.1, -.24), (.16, -.38), (.16, -.8), (0, -.8)])
DEAD = smooth([(-.08, -.8), (.06, -.5), (.42, -.42), (.62, -.04), (.56, .42), (.3, .8), (-.1, .62), (-.46, .5), (-.6, .06), (-.42, -.36), (-.06, -.5)], 1)
FANG = lambda x, y, s, tall: [(x - .13 * s, y), (x + .13 * s, y), (x + .02, y - tall)]
MAN = smooth(both([(0, .0), (.2, -.02), (.4, -.14), (.46, -.42), (.46, -.72), (0, -.72)]), 1)
def sweep(line, widths):
    """A band along a line, as wide at each point as told."""
    a, b = [], []
    for i, ((x, y), w) in enumerate(zip(line, widths)):
        (px, py), (qx, qy) = line[max(0, i - 1)], line[min(len(line) - 1, i + 1)]; dx, dy = qx - px, qy - py; k = math.hypot(dx, dy); a.append((x - dy / k * w, y + dx / k * w)); b.append((x + dy / k * w, y - dx / k * w))
    return a + b[::-1]
def tilt(degrees, x, y, shapes, strokes): return [(turned(o, degrees, x, y), [turned(h, degrees, x, y) for h in holes]) for o, holes in shapes], [turned(q, degrees, x, y) for q in strokes]
_horn = [(-.02 + .62 * math.cos(math.radians(a)), .16 + .62 * math.sin(math.radians(a))) for a in range(172, 383, 10)]
HORN = sweep(_horn, [.045 + .2 * (i / 21) ** 1.5 for i in range(22)])
FLETCH = [(-.035, .2), (-.035, .5), (-.13, .58), (-.13, .86), (0, .78), (.13, .86), (.13, .58), (.035, .5), (.035, .2)]
COMET = smooth([(-.84, -.5), (-.72, -.78), (-.42, -.86), (-.12, -.74), (.02, -.46), (.16, -.2), (.56, .06), (.3, .08), (.44, .34), (.84, .84), (.3, .52), (.1, .4), (.14, .7), (-.16, .24), (-.44, -.02), (-.74, -.2)], 1)
FLAG = [(-.44, .52), (.44, .52), (.44, -.42), (.22, -.62), (.0, -.42), (-.22, -.62), (-.44, -.42)]
SHARD = lambda x, a, s: turned([(-.13, 0), (.13, 0), (.05, .3), (0, .52)], a, x, -.44, s)
SIGNS |= {
    # Caster
    "Incantation": (PALE, [(turned([(-.045, -.86), (.045, -.86), (.07, .24), (.13, .34), (-.13, .34), (-.07, .24)], -36, -.1, -.1, .9), []), (at(star(4, .36, .085), .2, .34), [])],
                    [arc(.2, .34, q, a, a + w) for q, a, w in ((.46, 62, 110), (.46, 250, 78), (.58, -20, 66))] + [shut(at(star(4, .11, .03), x, y)) for x, y in ((-.5, .34), (-.2, .72), (.6, -.3))]),
    "Current": (GOLD, [(turned(BOLT, -34, .1, .06, .98), [])], [[(-.82, .22), (-.42, .4)], [(-.86, -.1), (-.36, .12)], [(-.72, -.4), (-.38, -.24)], [(.5, .74), (.72, .56)], [(.1, -.72), (.3, -.62)]]),
    "Omens": (EMBER, [(circle(-.1, -.02, .72, 40, 48, 312) + list(reversed(circle(.16, -.02, .53, 40, 62, 298))), []), (at(star(4, .36, .08), .3, -.02), [])], [shut(at(star(4, .12, .035), x, y)) for x, y in ((.62, .52), (.66, -.46))] + [pip(.42, .72, .03), pip(.36, -.68, .03)]),
    "Quiver": (BONE, *tilt(-24, 0, -.02, [([(-.27, .16), (.27, .16), (.2, -.74), (.1, -.84), (-.1, -.84), (-.2, -.74)], []), (at(FLETCH, 0, .06), []), (turned(FLETCH, 12, -.13, .01), []), (turned(FLETCH, -12, .13, .01), [])],
               [[(-.25, .02), (.25, .02)], [(-.2, -.6), (.2, -.6)], shut(at(star(4, .22, .06), 0, -.29)), smooth([(.25, .02), (.56, -.2), (.54, -.62), (.16, -.74)], 2, False)])),
    # Bow
    "Lance": (PALE, [(turned(ARROW, -90, 0, 0, .98), [])], [oval(x, 0, .13, h, 26, a, a + 152) for x, h in ((-.36, .58), (.02, .58), (.4, .58)) for a in (14, 194)]),
    "Volley": (GOLD, [(turned(ARROW, -34, x, y, .84), []) for x, y in ((-.34, .24), (.02, .0), (.36, -.24))], [[(-.8, -.3), (-.68, -.12)], [(-.52, -.62), (-.4, -.44)][:0] or [(-.62, -.44), (-.5, -.26)], [(-.3, -.72), (-.18, -.54)]]),
    "Return": (EMBER, [(circle(0, 0, .66, 44, -30, 236) + list(reversed(circle(0, 0, .46, 44, -30, 236))), []), (turned([(0, .36), (.3, -.1), (-.3, -.1)], 153, .47, -.4, 1), []), (at(star(4, .2, .06), 0, 0), [])], [arc(0, 0, .8, 20, 84), arc(0, 0, .8, 130, 190)]),
    "Spellbow": (BONE, [(circle(-.86, 0, .98, 40, -56, 56) + list(reversed(circle(-.96, 0, .93, 40, -59, 59))), []), (turned(at(smooth([(0, .84), (.12, .5), (.27, .34), (.24, .04), (.1, -.12), (-.1, -.12), (-.24, .04), (-.22, .3), (-.1, .44)], 2), 0, 0, .82), -90, .16, 0, 1), []), ([(-.72, .035), (.02, .035), (.02, -.035), (-.72, -.035)], [])],
                 [[(-.36, .82), (-.62, .04)], [(-.62, -.04), (-.36, -.82)], [(-.72, .0), (-.84, .1)], [(-.72, .0), (-.84, -.1)], shut(at(star(4, .14, .04), .56, .5)), shut(at(star(4, .14, .04), .56, -.5)), shut(turned(drop(0, .1, .1, .17), -90, .16, 0))]),
    # Slam
    "Warhorn": (PALE, [(HORN, []), (turned(oval(0, 0, .3, .09), 24, .56, .42), [])], [turned([(0, -w), (0, w)], a, -.02 + .62 * math.cos(math.radians(a)), .16 + .62 * math.sin(math.radians(a))) for a, w in ()] + [[(-.02 + q * math.cos(math.radians(a)), .16 + q * math.sin(math.radians(a))) for q in (.62 - w, .62 + w)] for a, w in ((205, .065), (216, .075), (290, .15), (304, .165))]
                + [arc(.48, .58, q, 40, 118, 14) for q in (.2, .32)] + [smooth([(-.56, -.12), (-.3, -.72), (.24, -.8), (.36, -.34)], 2, False)]),
    "Exertion": (GOLD, [(turned(MAUL, -32, -.02, -.02, .98), [])], [[(.12, .74), (.02, .86)], [(.74, .16), (.86, .06)]] + [arc(-.1, -.12, q, 150, 205) for q in (.56, .72)] + [arc(-.1, -.12, q, -64, -14) for q in (.56, .72)]),
    "Quake": (EMBER, [(turned(MAUL, 180, 0, .14, .72), [])] + [(SHARD(x, a, s), []) for x, a, s in ((-.52, 26, .92), (-.76, 40, .62), (.52, -26, .92), (.76, -40, .62))], [[(-.86, -.5), (-.4, -.46), (-.2, -.56), (.04, -.48), (.24, -.58), (.44, -.46), (.86, -.5)], [(.04, -.48), (-.04, -.66), (.06, -.84)], [(-.2, -.56), (-.4, -.74)], [(.24, -.58), (.42, -.76)]]),
    "Meteor": (BONE, [(COMET, []), (smooth([(-.7, -.5), (-.56, -.3), (-.34, -.28), (-.16, -.44), (-.18, -.62), (-.38, -.76), (-.62, -.72)], 1), [])], [[(-.5, -.32), (-.44, -.5), (-.56, -.62)], [(-.44, -.5), (-.24, -.52)], smooth([(-.18, -.18), (.1, .1), (.42, .4)], 2, False), smooth([(.02, -.26), (.14, -.08), (.3, .02)], 2, False), [(.5, -.3), (.74, -.06)], [(-.6, .3), (-.36, .54)], [(.2, -.72), (.36, -.56)]]),
    # Strike
    "Longarm": (PALE, [(turned(HALBERD, -38, -.02, -.04, .98), [])], [arc(-.5, -.62, q, a, b) for q, a, b in ((.98, 66, 100), (1.16, 70, 96), (.98, -8, 20), (1.16, -4, 16))]),
    "Ripple": (GOLD, [(turned(BLADE, 0, 0, .2, .74), [])], [oval(0, -.46, w, h, 40, a, b) for w, h in ((.34, .12), (.58, .22), (.82, .34)) for a, b in ((100, 440 - 0),)][:0] + [oval(0, -.42, w, h, 40, 108, 432) for w, h in ((.34, .13), (.58, .24), (.82, .36))]),
    "Rage": (EMBER, [(HORNED, [at(SLIT, -.03, -.1, 1.1), at(mirrored(SLIT), .03, -.1, 1.1), smooth([(-.17, -.36), (0, -.28), (.17, -.36), (.1, -.5), (0, -.46), (-.1, -.5)], 1)])], [[(0, .24), (0, -.02)], [(-.12, .52), (-.06, .74)], [(.12, .52), (.06, .74)], [(0, .56), (0, .84)]]),
    "Phantoms": (BONE, [(BLADE, [])], [shut(turned(BLADE, a, x, -.03, .86)) for a, x in ((24, -.3), (-24, .3))] + [arc(0, -.5, 1.24, 62, 76), arc(0, -.5, 1.24, 104, 118)]),
    # Attributes
    "Talent": (PALE, [(TREE, [])] + [(LEAF(a, x, y, s), []) for a, x, y, s in ((0, 0, .1, .86), (58, -.06, -.02, .84), (-58, .06, -.02, .84))], [[(0, .2), (0, .58)], [(-.2, .1), (-.54, .32)], [(.2, .1), (.54, .32)]]),
    "Discipline": (GOLD, [(at([(0, .3), (.62, -.12), (.62, .1), (0, .54), (-.62, .1), (-.62, -.12)], 0, y), []) for y in (.28, -.12, -.52)], []),
    "Precision": (EMBER, [(circle(0, 0, .6, 48), [circle(0, 0, .46, 48)]), (at(star(4, .34, .07), 0, 0), [])], [[(.4 * x, .4 * y), (.84 * x, .84 * y)] for x, y in ((1, 0), (-1, 0), (0, 1), (0, -1))] + [arc(0, 0, .74, a + 18, a + 72) for a in range(0, 360, 90)]),
    "Balance": (BONE, [(turned(VESICA, a), []) for a in (0, 120, 240)], [shut(circle(0, 0, .56, 60))] + [pip(.76 * math.cos(math.radians(a)), .76 * math.sin(math.radians(a)), .06) for a in (30, 150, 270)]),
    # Pools
    "Wellspring": (PALE, [(drop(0, .3, .27, .48), []), (smooth([(-.74, -.22), (.74, -.22), (.56, -.58), (.2, -.7), (.2, -.8), (-.2, -.8), (-.2, -.7), (-.56, -.58)], 1), [])], [smooth([(-.56, -.38), (-.28, -.32), (0, -.42), (.28, -.32), (.56, -.38)], 2, False), arc(-.36, -.1, .22, 60, 150), arc(.36, -.1, .22, 30, 120), [(-.46, .34), (-.4, .52)], [(.46, .34), (.4, .52)]]),
    "Abundance": (GOLD, [(LEAF(0, 0, .3, .66), [])] + [(LEAF(a, x, y, .56), []) for y in (.18, -.1, -.38) for a, x in ((38, -.05), (-38, .05))], [[(0, .3), (0, -.84)], smooth([(-.3, -.62), (0, -.72), (.3, -.62)], 2, False)]),
    "Bulwark": (EMBER, [(TOWER, [GATE])], [[(-.42, .3), (.42, .3)], [(-.4, .06), (-.1, .06)], [(.1, .06), (.4, .06)], [(-.4, -.24), (-.22, -.24)], [(.22, -.24), (.4, -.24)], [(-.4, -.52), (-.22, -.52)], [(.22, -.52), (.4, -.52)], [(-.2, .3), (-.2, .06)], [(.2, .3), (.2, .06)]]),
    "Mindforce": (BONE, [(drop(0, -.06, .34, .54), [])] + [(turned([(0, .86), (.09, .6), (0, .66), (-.09, .6)], a), []) for a in (52, 84, 116, 148, 180, 212, 244, 276, 308)], [shut(drop(0, -.2, .17, .28)), arc(0, -.12, .52, 205, 335), arc(0, -.12, .52, 150, 185), arc(0, -.12, .52, -5, 30)]),
    # Ailments
    "Rot": (PALE, [(DEAD, [smooth(circle(.2, .3, .1, 9), 1), smooth(circle(-.24, .12, .13, 8), 1), smooth(circle(.26, -.14, .075, 8), 1)])], [smooth([(-.02, -.5), (.02, -.1), (.02, .3), (.22, .66)], 2, False), [(.02, .06), (.44, .12)], [(0, -.2), (-.34, -.16)]]),
    "Fever": (GOLD, [(turned(feather((.06, .1), (.62, .5), -.34, .2), a), []) for a in range(0, 360, 72)], [shut(circle(0, 0, .13, 24))]),
    "Plague": (EMBER, [(at(SKULL, 0, .12, .84), [at(EYE, 0, .12, .84), at(mirrored(EYE), 0, .12, .84), at(NOSE, 0, .12, .84)])], [[(x, -.3), (x, -.46)] for x in (-.1, 0, .1)] + [smooth(q, 2, False) for q in ([(-.8, -.5), (-.5, -.66), (-.2, -.6), (0, -.7), (.2, -.6), (.5, -.66), (.8, -.5)], [(-.6, -.74), (-.3, -.82), (0, -.8), (.3, -.82), (.6, -.74)], [(-.66, .5), (-.8, .2), (-.66, -.1)], [(.66, .5), (.8, .2), (.66, -.1)])]),
    "Contagion": (BONE, [(gear(9, .36, .1, 10), [circle(0, 0, .12, 20)])] + [(circle(.64 * math.cos(math.radians(a)), .64 * math.sin(math.radians(a)), r, 22), []) for a, r in ((90, .17), (210, .17), (330, .17), (30, .1), (150, .1), (270, .1))],
                  [[(q * math.cos(math.radians(a)), q * math.sin(math.radians(a))) for q in (.4, e)] for a, e in ((90, .46), (210, .46), (330, .46), (30, .53), (150, .53), (270, .53))] + [arc(0, 0, .64, a + 14, a + 44) for a in range(0, 360, 60)][:0]),
    # Minions
    "Herd": (PALE, [(smooth([(0, .06), (.3, -.1), (.5, -.44), (.36, -.68), (.12, -.6), (-.12, -.6), (-.36, -.68), (-.5, -.44), (-.3, -.1)], 2), [])] + [(turned(oval(0, 0, .15, .25), a, x, y, 1), []) for a, x, y in ((28, -.62, .12), (9, -.25, .48), (-9, .25, .48), (-28, .62, .12))], [[(x, y), (x * 1.06, y + .14)] for x, y in ((-.72, .4), (-.29, .75), (.29, .75), (.72, .4))]),
    "Frenzy": (GOLD, [(smooth(circle(0, .04, .82, 24, 22, 158), 0) + list(reversed([(-.7, .2), (-.42, -.12), (-.32, .32), (-.14, .02), (0, .38), (.14, .02), (.32, .32), (.42, -.12), (.7, .2)])), []), (circle(0, -.04, .82, 24, 202, 338) + [(.62, -.28), (.4, .0), (.28, -.4), (.12, -.14), (0, -.46), (-.12, -.14), (-.28, -.4), (-.4, .0), (-.62, -.28)], [])], []),
    "Legion": (EMBER, [(FLAG, [at(EYE, 0, .04, .5), at(mirrored(EYE), 0, .04, .5)]), ([(-.58, .52), (.58, .52), (.58, .62), (-.58, .62)], []), ([(0, .88), (.08, .74), (0, .62), (-.08, .74)], [])], [shut(at(SKULL, 0, .04, .5)), [(0, -.44), (0, -.86)], [(-.58, .52), (-.58, .3)], [(.58, .52), (.58, .3)], [(-.72, -.84), (-.72, .1), (-.66, -.06)], [(-.72, .1), (-.78, -.06)], [(.72, -.84), (.72, .1), (.66, -.06)], [(.72, .1), (.78, -.06)]]),
    "Kinship": (BONE, [(turned(circle(0, 0, .42, 40), 0, -.27, .14), [circle(-.27, .14, .26, 36)]), (circle(.27, -.14, .42, 40), [circle(.27, -.14, .26, 36)])], [arc(0, 0, .82, a, a + 50) for a in (20, 200)] + [shut(at(star(4, .13, .04), x, y)) for x, y in ((-.27, .14), (.27, -.14))]),
    # Totems, Traps and Mines
    "Tinker": (PALE, [(gear(10, .76, .17), [circle(0, 0, .3, 32)])], [shut(circle(0, 0, .46, 40)), shut(at(star(4, .2, .06), 0, 0))]),
    "Blast": (GOLD, [(circle(-.1, -.2, .54, 44), []), (turned([(-.15, 0), (.15, 0), (.13, .2), (-.13, .2)], -38, .2, .18, 1), []), (at(star(8, .24, .09), .62, .62), [])], [smooth([(.32, .34), (.36, .56), (.5, .46), (.56, .56)], 2, False), arc(-.1, -.2, .38, 110, 175), arc(-.1, -.2, .38, 188, 204)]),
    "Workshop": (EMBER, [(at(both([(0, .3), (.3, .26), (.36, .0), (.3, -.24), (0, -.28)]), 0, y), [at([(.07, .02), (.12, .14), (.26, .12), (.24, .0)], 0, y), at(mirrored([(.07, .02), (.12, .14), (.26, .12), (.24, .0)]), 0, y), at([(-.16, -.1), (.16, -.1), (.1, -.19), (-.1, -.19)], 0, y)]) for y in (.52, -.06, -.62 + .02)] + [(feather((.38, .5), (.8, .74), .1, .1), []), (mirrored(feather((.38, .5), (.8, .74), .1, .1)), [])], [[(.42, -.02), (.66, .04)], [(-.42, -.02), (-.66, .04)], [(.42, -.6), (.6, -.6)], [(-.42, -.6), (-.6, -.6)]]),
    "Clockwork": (BONE, [(at(gear(10, .5, .12), -.24, .24), [circle(-.24, .24, .22, 28)]), (at(gear(8, .4, .11, 22), .42, -.38), [circle(.42, -.38, .15, 24)])], [shut(circle(-.24, .24, .08, 16)), pip(.42, -.38, .05), arc(-.24, .24, .62, 100, 165), arc(.42, -.38, .5, 285, 350), [(-.24, .32), (-.24, .42)], [(-.16, .24), (-.06, .24)]]),
}

bpy.ops.wm.read_factory_settings(use_empty=True)


def material(name):
    m = bpy.data.materials.new(name); m.use_nodes = True
    return m, m.node_tree.nodes, m.node_tree.links, next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")


stone, nodes, links, s = material("stone")
s.inputs["Roughness"].default_value = 0.62; s.inputs["Base Color"].default_value = (0.03, 0.027, 0.026, 1)
where = nodes.new("ShaderNodeTexCoord"); heights = []
for scale, detail, strength in ((2.6, 8, 1.0), (11, 6, 0.35)):
    n = nodes.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value, n.inputs["Detail"].default_value = scale, detail
    links.new(where.outputs["Object"], n.inputs["Vector"]); heights.append((n, strength))
crack = nodes.new("ShaderNodeTexVoronoi"); crack.feature = "DISTANCE_TO_EDGE"; crack.inputs["Scale"].default_value = 1.7
links.new(where.outputs["Object"], crack.inputs["Vector"])
narrow = nodes.new("ShaderNodeMapRange"); narrow.inputs["From Max"].default_value = 0.035; links.new(crack.outputs["Distance"], narrow.inputs["Value"])
last = None
for node, strength, socket in [(n, st, "Fac") for n, st in heights] + [(narrow, 0.8, "Result")]:
    b = nodes.new("ShaderNodeBump"); b.inputs["Strength"].default_value = strength; b.inputs["Distance"].default_value = 0.06
    links.new(node.outputs[socket], b.inputs["Height"])
    if last: links.new(last.outputs["Normal"], b.inputs["Normal"])
    last = b
links.new(last.outputs["Normal"], s.inputs["Normal"])
ramp = nodes.new("ShaderNodeValToRGB"); ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = (0.012, 0.011, 0.012, 1), (0.075, 0.064, 0.056, 1)
ramp.color_ramp.elements[0].position, ramp.color_ramp.elements[1].position = 0.3, 0.72
links.new(heights[0][0].outputs["Fac"], ramp.inputs["Fac"]); links.new(ramp.outputs["Color"], s.inputs["Base Color"])

gold, nodes, links, s = material("gold")
s.inputs["Base Color"].default_value, s.inputs["Metallic"].default_value, s.inputs["Roughness"].default_value = (0.5, 0.27, 0.085, 1), 1, 0.33
n = nodes.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = 9; b = nodes.new("ShaderNodeBump"); b.inputs["Strength"].default_value = 0.4; b.inputs["Distance"].default_value = 0.04
links.new(n.outputs["Fac"], b.inputs["Height"]); links.new(b.outputs["Normal"], s.inputs["Normal"])

def coal():
    """Inside a sign: charred stone with the ember showing through its cracks."""
    m, nodes, links, s = material("coal")
    s.inputs["Base Color"].default_value = (0.012, 0.008, 0.007, 1); s.inputs["Roughness"].default_value = 0.7
    c = nodes.new("ShaderNodeTexCoord"); warp = nodes.new("ShaderNodeTexNoise"); warp.inputs["Scale"].default_value = 4; links.new(c.outputs["Object"], warp.inputs["Vector"])
    mix = nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.inputs["Factor"].default_value = 0.16; links.new(c.outputs["Object"], mix.inputs[6]); links.new(warp.outputs["Color"], mix.inputs[7])
    v = nodes.new("ShaderNodeTexVoronoi"); v.feature = "DISTANCE_TO_EDGE"; v.inputs["Scale"].default_value = 4.6; links.new(mix.outputs[2], v.inputs["Vector"])
    n = nodes.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value, n.inputs["Detail"].default_value = 2.4, 3; links.new(c.outputs["Object"], n.inputs["Vector"])
    ramp = nodes.new("ShaderNodeValToRGB"); links.new(v.outputs["Distance"], ramp.inputs["Fac"]); links.new(ramp.outputs["Color"], s.inputs["Emission Color"])
    power = nodes.new("ShaderNodeMapRange"); power.inputs["From Min"].default_value, power.inputs["From Max"].default_value, power.inputs["To Min"].default_value, power.inputs["To Max"].default_value = 0.38, 0.68, 0.12, 1.5
    links.new(n.outputs["Fac"], power.inputs["Value"]); links.new(power.outputs["Result"], s.inputs["Emission Strength"])
    b = nodes.new("ShaderNodeBump"); b.inputs["Strength"].default_value = 0.6; b.inputs["Distance"].default_value = 0.05; links.new(v.outputs["Distance"], b.inputs["Height"]); links.new(b.outputs["Normal"], s.inputs["Normal"])
    return m, ramp.color_ramp


def hot():
    """The line of a sign: nearly white where it is hottest, never even."""
    m, nodes, links, s = material("hot"); s.inputs["Base Color"].default_value = (0, 0, 0, 1)
    c = nodes.new("ShaderNodeTexCoord"); n = nodes.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value, n.inputs["Detail"].default_value = 5.5, 4; links.new(c.outputs["Object"], n.inputs["Vector"])
    ramp = nodes.new("ShaderNodeValToRGB"); links.new(n.outputs["Fac"], ramp.inputs["Fac"]); links.new(ramp.outputs["Color"], s.inputs["Emission Color"]); s.inputs["Emission Strength"].default_value = 2.3
    return m, ramp.color_ramp


(coal, coal_ramp), (line, line_ramp) = coal(), hot()


def curve(name, outlines, z, depth, bevel, mat, tube=False, closed=True):
    data = bpy.data.curves.new(name, "CURVE"); data.dimensions = "3D" if tube else "2D"; data.fill_mode = "FULL" if tube else "BOTH"; data.extrude, data.bevel_depth, data.bevel_resolution = depth, bevel, 3
    for shape in outlines:
        spline = data.splines.new("POLY"); spline.points.add(len(shape) - 1); spline.use_cyclic_u = closed
        for p, (x, y) in zip(spline.points, shape): p.co = (x, y, 0, 1)
    o = bpy.data.objects.new(name, data); bpy.context.collection.objects.link(o); o.location.z = z; data.materials.append(mat)
    return o


FRONT = 0.0
# The toothed gold ring of the Reliquary's openings, cut by the edge of the picture as in the game's own icons.
teeth = []
for i in range(48 * 4):
    a = math.tau * i / (48 * 4); r = 1.0 if i % 4 < 2 else 0.955
    teeth.append((r * math.cos(a), r * math.sin(a)))
curve("ring", [circle(0, 0, 1.075, 96), teeth], FRONT + 0.03, 0.03, 0.016, gold)
square = [(-1.4, -1.4), (1.4, -1.4), (1.4, 1.4), (-1.4, 1.4)]
curve("slab", [square], -0.1, 0.06, 0.0, stone)

world = bpy.data.worlds.new("w"); scene = bpy.context.scene; scene.world = world; world.use_nodes = True
next(n for n in world.node_tree.nodes if n.type == "BACKGROUND").inputs["Color"].default_value = (0.02, 0.021, 0.025, 1)


def light(where, energy, colour, wide):
    data = bpy.data.lights.new("l", "AREA"); data.energy, data.color, data.size = energy, colour, wide
    o = bpy.data.objects.new("l", data); bpy.context.collection.objects.link(o); o.location = where; o.rotation_euler = (-Vector(where)).to_track_quat("-Z", "Y").to_euler()
    return data


light((-2.4, 2.6, 2.2), 95, (1, 0.84, 0.66), 0.8); light((2.8, -2.2, 1.6), 26, (0.6, 0.7, 1), 1)
inner = bpy.data.lights.new("in", "POINT"); inner.shadow_soft_size = 0.5
o = bpy.data.objects.new("in", inner); bpy.context.collection.objects.link(o); o.location = (0, 0, 0.75)
camera = bpy.data.cameras.new("c"); camera.type = "ORTHO"; camera.ortho_scale = 2.0
eye = bpy.data.objects.new("c", camera); bpy.context.collection.objects.link(eye); eye.location = (0, 0, 6); scene.camera = eye
scene.render.engine = "CYCLES"; scene.cycles.device = "CPU"; scene.cycles.samples = samples; scene.cycles.use_denoising = True
scene.render.threads_mode = "FIXED"; scene.render.threads = 4
scene.render.resolution_x = scene.render.resolution_y = size
scene.view_settings.view_transform = "Standard"; scene.render.image_settings.file_format = "PNG"
os.makedirs(out, exist_ok=True)
for name, (colour, shapes, strokes) in SIGNS.items():
    if only and name not in only: continue
    parts = [curve("coal", [outline] + holes, -0.02 + 0.004 * i, 0.012, 0, coal) for i, (outline, holes) in enumerate(shapes)]
    parts.append(curve("line", [s for outline, holes in shapes for s in [outline] + holes], 0.01, 0, 0.019, line, tube=True))
    if strokes: parts.append(curve("thin", strokes, 0.012, 0, 0.0135, line, tube=True, closed=False))
    mild = [v * 0.75 for v in colour]
    e = coal_ramp.elements; e[0].position, e[1].position = 0.0, 0.11; e[0].color, e[1].color = (*[v * 1.3 for v in colour], 1), (*[v * 0.05 for v in colour], 1)
    e = line_ramp.elements; e[0].position, e[1].position = 0.4, 0.68; e[0].color, e[1].color = (*mild, 1), (*[min(1.0, v + k) for v, k in zip(colour, (0.1, 0.24, 0.07))], 1)
    inner.color, inner.energy = colour, 5
    scene.render.filepath = os.path.join(out, name + ".png"); bpy.ops.render.render(write_still=True)
    for p in parts: bpy.data.objects.remove(p)
