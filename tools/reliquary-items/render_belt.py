"""The belt's picture: eight small Reliquaries on a gold ring, the largest one in front awake. Rendered on the processor.
Run: blender -b --factory-startup -P tools/reliquary-items/render_belt.py -- <folder with reliquary.glb and its maps> <out.png> [scale] [samples]"""
import bpy, math, os, sys
from mathutils import Matrix, Vector

src, out, *more = sys.argv[sys.argv.index("--") + 1:]
scale, samples = float(more[0]) if more else 6, int(more[1]) if len(more) > 1 else 96
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(src, "reliquary.glb"))
model = bpy.data.objects["Reliquary"]
# Only the stone of the eight blocks, at rest: the closed cube.
mesh = model.data
blocks = {g.index for g in model.vertex_groups if g.name.startswith("block")}
stone = mesh.materials.find("stone")
inside = [any(g.group in blocks and g.weight > 0.5 for g in v.groups) for v in mesh.vertices]
faces = [p for p in mesh.polygons if p.material_index == stone and all(inside[v] for v in p.vertices)]
used = sorted({v for p in faces for v in p.vertices}); at = {v: i for i, v in enumerate(used)}
cube = bpy.data.meshes.new("cube")
points = [mesh.vertices[v].co.copy() for v in used]
low, high = Vector([min(p[i] for p in points) for i in range(3)]), Vector([max(p[i] for p in points) for i in range(3)])
middle, size = (low + high) / 2, max(high - low)
cube.from_pydata([(p - middle) / size for p in points], [], [[at[v] for v in p.vertices] for p in faces])
uv, old = cube.uv_layers.new(name="uv"), mesh.uv_layers[0]
for new, p in zip(cube.polygons, faces):
    new.use_smooth = p.use_smooth
    for a, b in zip(new.loop_indices, p.loop_indices): uv.data[a].uv = old.data[b].uv
print("cube", len(points), "points, size", size, tuple(high - low))
for o in list(bpy.data.objects): bpy.data.objects.remove(o)


def material(name, glow):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nodes, links = m.node_tree.nodes, m.node_tree.links
    shader = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    def image(file, colour):
        n = nodes.new("ShaderNodeTexImage"); n.image = bpy.data.images.load(os.path.join(src, file + ".png"))
        n.image.colorspace_settings.name = "sRGB" if colour else "Non-Color"
        return n
    albedo, metal, normal, ember = image("albedo", True), image("metal", False), image("normal", False), image("ember", False)
    # Darker stone and warmer gold than in the world: at 78 pixels a cell the picture lives by its contrast.
    curve = nodes.new("ShaderNodeBrightContrast"); curve.inputs["Contrast"].default_value = 0.34; curve.inputs["Bright"].default_value = 0.0
    links.new(albedo.outputs["Color"], curve.inputs["Color"]); links.new(curve.outputs["Color"], shader.inputs["Base Color"])
    links.new(metal.outputs["Color"], shader.inputs["Metallic"])
    shader.inputs["Roughness"].default_value = 0.42
    bump = nodes.new("ShaderNodeNormalMap"); bump.inputs["Strength"].default_value = 1
    split, join = nodes.new("ShaderNodeSeparateColor"), nodes.new("ShaderNodeCombineColor"); join.inputs["Blue"].default_value = 1
    links.new(normal.outputs["Color"], split.inputs["Color"]); links.new(split.outputs["Red"], join.inputs["Red"]); links.new(split.outputs["Green"], join.inputs["Green"])
    links.new(join.outputs["Color"], bump.inputs["Color"]); links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    tint = nodes.new("ShaderNodeMix"); tint.data_type = "RGBA"; tint.blend_type = "MULTIPLY"; tint.inputs["Factor"].default_value = 1
    links.new(ember.outputs["Color"], tint.inputs[6]); tint.inputs[7].default_value = (1, 0.30, 0.055, 1)
    links.new(tint.outputs[2], shader.inputs["Emission Color"]); shader.inputs["Emission Strength"].default_value = glow
    return m


def gold():
    m = bpy.data.materials.new("gold"); m.use_nodes = True
    s = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    s.inputs["Base Color"].default_value, s.inputs["Metallic"].default_value, s.inputs["Roughness"].default_value = (0.42, 0.235, 0.075, 1), 1, 0.36
    noise = m.node_tree.nodes.new("ShaderNodeTexNoise"); noise.inputs["Scale"].default_value = 14
    b = m.node_tree.nodes.new("ShaderNodeBump"); b.inputs["Strength"].default_value = 0.35; b.inputs["Distance"].default_value = 0.03
    m.node_tree.links.new(noise.outputs["Fac"], b.inputs["Height"]); m.node_tree.links.new(b.outputs["Normal"], s.inputs["Normal"])
    return m


asleep, awake, metal = material("asleep", 1.6), material("awake", 9), gold()
WIDE, DEEP = 2.55, 1.35


def place(angle): return Vector((math.sin(angle) * WIDE, -math.cos(angle) * DEEP, 0))


sizes = {}
for i in range(8):
    angle = i * math.tau / 8
    near = (math.cos(angle) + 1) / 2
    size = 1.46 if i == 0 else 0.78 + 0.26 * near
    body = cube.copy(); body.materials.clear(); body.materials.append(awake if i == 0 else asleep)
    o = bpy.data.objects.new(f"cube{i}", body); bpy.context.collection.objects.link(o)
    turn = Matrix.Rotation(angle + (math.radians(0) if i == 0 else 0), 4, "Z") @ Matrix.Rotation(math.radians([45, 12, -18, 25, 8, -25, 18, -12][i]), 4, "Z") @ Matrix.Rotation(math.radians([0, 9, -7, 5, 0, -5, 7, -9][i]), 4, "X")
    o.matrix_world = Matrix.Translation(place(angle) + Vector((0, 0, -0.16 if i == 0 else 0))) @ turn @ Matrix.Scale(size, 4)
    sizes[i] = size

# Two runs of oval links between neighbours.
for i in range(8):
    a, b = i * math.tau / 8, (i + 1) * math.tau / 8
    for run in (-0.2, 0.2):
        for n in range(1, 6):
            t = a + (b - a) * n / 6
            bpy.ops.mesh.primitive_torus_add(major_radius=0.155, minor_radius=0.047, major_segments=28, minor_segments=10)
            link = bpy.context.object; link.data.materials.append(metal); bpy.ops.object.shade_smooth()
            along = (place(t + 0.02) - place(t - 0.02)).normalized()
            link.matrix_world = Matrix.Translation(place(t) + Vector((0, 0, run))) @ along.to_track_quat("X", "Z").to_matrix().to_4x4() @ Matrix.Rotation(math.radians(90 * (n % 2) + 35), 4, "X") @ Matrix.Diagonal((1.5, 0.85, 1, 1))

world = bpy.data.worlds.new("w"); bpy.context.scene.world = world; world.use_nodes = True
next(n for n in world.node_tree.nodes if n.type == "BACKGROUND").inputs["Color"].default_value = (0.045, 0.05, 0.065, 1)


def light(kind, where, energy, colour, size):
    data = bpy.data.lights.new("l", kind); data.energy, data.color = energy, colour
    if kind == "AREA": data.size = size
    else: data.shadow_soft_size = size
    o = bpy.data.objects.new("l", data); bpy.context.collection.objects.link(o); o.location = where
    o.rotation_euler = (Vector((0, 0, 0)) - Vector(where)).to_track_quat("-Z", "Y").to_euler()


light("AREA", (-4.5, -5, 6), 900, (1, 0.86, 0.68), 2.2)      # the key, from the upper left as in the game's icons
light("AREA", (5, 3, 4), 520, (0.55, 0.68, 1), 2)             # a cool rim
light("AREA", (0, 5, 3), 260, (1, 0.6, 0.35), 3)
light("POINT", (0, -DEEP - 1.3, -0.5), 34, (1, 0.36, 0.09), 0.3)  # what the front one throws on its neighbours

camera = bpy.data.cameras.new("c"); camera.type = "ORTHO"; camera.ortho_scale = 6.5
eye = bpy.data.objects.new("c", camera); bpy.context.collection.objects.link(eye)
aim = Vector((0, 0, -0.3)); eye.location = aim + Vector((0, -math.cos(math.radians(33)), math.sin(math.radians(33)))) * 14
eye.rotation_euler = (aim - eye.location).to_track_quat("-Z", "Y").to_euler()

scene = bpy.context.scene; scene.camera = eye
scene.render.engine = "CYCLES"; scene.cycles.device = "CPU"; scene.cycles.samples = samples; scene.cycles.use_denoising = True
scene.render.threads_mode = "FIXED"; scene.render.threads = 8
scene.render.film_transparent = True
scene.render.resolution_x, scene.render.resolution_y = round(156 * scale), round(80 * scale)
scene.view_settings.view_transform = "Standard"; scene.view_settings.look = "None"
scene.render.image_settings.file_format, scene.render.image_settings.color_mode = "PNG", "RGBA"
scene.render.filepath = out
bpy.ops.render.render(write_still=True)
