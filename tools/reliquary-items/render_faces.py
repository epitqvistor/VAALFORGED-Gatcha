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
