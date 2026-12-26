"""The Hollow Reliquary as an object of the world: puts the converted model, its textures, materials, sound and object files into client-assets.
Run: python tools/make_reliquary.py <folder with conv/, dds/ and reliquary_emerge.ogg>, then tools/make_seals.py, which lists the files and adds the rows."""
import json, os, re, shutil, sys

MOD = "vaalforged-pet-shop-test"
ASSETS = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "mods", MOD, "client-assets")
NAME, MODELS, META = "HollowReliquary", f"Art/Models/Mods/{MOD}", f"Metadata/MiscellaneousObjects/Mods/{MOD}"
TEXTURES, SOUND, LABEL = f"{MODELS}/textures", f"Audio/Mods/{MOD}/reliquary_emerge.ogg", "ObjectDisplayTextPetShopTestHollowReliquary"
# The Reliquary as a decoration of the hideout: its item, and the picture in the list of decorations.
DECORATION, ICON = f"Metadata/Items/Hideout/Mods/{MOD}/HollowReliquary", f"Art/2DItems/Hideout/Mods/{MOD}/HollowReliquary.dds"
MAPS = ("albedo", "normal", "metal", "ember", "fxmask")
FILES = ([f"{MODELS}/{NAME}.{e}" for e in ("smd", "smd.header", "sm", "amd", "ast")] + [f"{TEXTURES}/{NAME}_{m}.mat" for m in ("stone", "glow", "ground")]
         + [f"{TEXTURES}/reliquary_{m}.dds{e}" for m in MAPS for e in ("", ".header")] + [f"{META}/{NAME}.{e}" for e in ("ao", "ot")] + [f"{META}/{NAME}Decoration.ao"] + [f"{ICON}{e}" for e in ("", ".header")])
# The rows: the type of the object (cloned from the stock one it takes the place of) and the name over it.
TABLES = {"MiscObjects": [dict(key="hollow_reliquary", cloneFromId="PuzzleCubeMapDeviceButtonMagma", fields={"Id": "VaalforgedPetShopTestHollowReliquary", "EffectVirtualPath": f"{META}/{NAME}"})],
          "ClientStrings": [dict(key="text_hollow_reliquary", cloneFromId="ObjectDisplayTextMapDevice", fields={"Id": LABEL, "Text": "The Hollow Reliquary", "XBoxText": "The Hollow Reliquary"})],
          # The decoration: the stock Karui Well's rows, of which the type (InheritsFrom) stays, because it is one that can be used outside the edit mode.
          "MtxTypes": [dict(key="decoration", cloneFromId="Metadata/Items/Hideout/HideoutKaruiWellDecoration", fields={"Id": DECORATION, "Name": "The Hollow Reliquary", "__col18": "VaalforgedPetShopTestHollowReliquary"})],
          "MtxTypeGameSpecific": [dict(key="decoration", cloneFromRow=7175, fields={"Type": "$ref:MtxTypes:decoration", "DDSFile": ICON})],
          "HideoutDoodads": [dict(key="decoration", cloneFromRow=1565, fields={"MtxTypeGameSpecific": "$ref:MtxTypeGameSpecific:decoration", "Variation_AOFiles": [f"{META}/{NAME}Decoration.ao"]})]}


def texture(name, file, srgb=False): return {"name": name, "parameters": [{"path": f"{TEXTURES}/reliquary_{file}.dds", "srgb": srgb}]}
def graph(path, *parameters): return {"parent": f"Metadata/{path}.fxgraph", **({"custom_parameters": list(parameters)} if parameters else {})}
def value(name, v): return {"name": name, "parameters": [{"value": v}]}


EMISSIVE = "Effects/Graphs/General/ColorCorrection/EmissiveAdd_Tex"
STONE = [graph("Materials/MetalRoughBN", texture("AlbedoTransparency_TEX", "albedo", True), texture("Metal_TEX", "metal"), texture("NormalGlossAO_TEX", "normal")),
         graph(EMISSIVE, texture("00. Luma Tex", "ember"), value("03. Color Multi", [1.0, 0.36, 0.085, 4.5])), graph("Effects/Graphs/General/HDR")]
def glow(*more): return [graph("Effects/Graphs/General/PBR_Utility/FXLit_Init", *({"name": n, "parameters": [{}]} for n in ("Albedo Color Override", "Subsurface Color Override", "Subsurface RGB Translucency"))),
        graph("Effects/Graphs/General/ForceAdditive"), graph("Effects/Graphs/General/DisableZWrites"), *more,
        graph(EMISSIVE, texture("00. Luma Tex", "fxmask"), value("03. Color Multi", [1.0, 0.42, 0.12, 3.0])), graph("Effects/Graphs/General/HDR")]
# What lies on the ground follows the terrain, a little above it.
GROUND = graph("Effects/Graphs/General/HeightTerrainProject", value("Offset", 4.0))


# No SoundEvents: the game plays only its own sounds from there. The client half plays reliquary_emerge.ogg (HollowCounter.cs).
def events(kind, clips):
    return json.dumps([{"name": n, "events": [{"type": kind, **e} for e in es]} for n, es in clips.items()], indent=1)


DUST = "Metadata/Particles/lesser_shrine_disappear/plop.pet"
AO = f'''version 3
extends "Metadata/Parent"

AnimationController
{{
	metadata = "{MODELS}/{NAME}.amd"
	default_animation = "emerge"
}}

client
{{
	ClientAnimationController
	{{
		skeleton = "{MODELS}/{NAME}.ast"
	}}

	SkinMesh
	{{
		skin = "{MODELS}/{NAME}.sm"
	}}

	BoneGroups
	{{
		bone_group = "ground false seal swirl"
	}}

	ParticleEffects
	{{
		animations = '{events("ParticleEffectEventType", {"emerge": [dict(time=t, filename=DUST, bone_group="ground") for t in (0.34, 2.92)]})}'
	}}

	Lights
	{{
		light = "point_light"
			state = "on"
				default_state = true
				colour = "0.9 0.33 0.09"
				position = "0 0 -75"
				radius = 420
				penumbra_dist = 0.5
				penumbra_radius = 0.01
	}}
}}
'''
OT = f'''version 3
extends "nothing"

Positioned
{{
	object_size = 4
	blocking = false
	serialise_position = true
}}

BaseEvents
{{
	server_only = true
}}

Animated
{{
	animated_object = "{META}/{NAME}.ao"
	turn_duration = 0.001
}}

InteractionAction
{{
}}

client
{{
	Animated
	{{
		on_end_emerge = {{ PlayAnimationByName( idle ); }}
	}}

	Render
	{{
		display_text = "{LABEL}"
		selection_size_override = "150,150,240"
	}}

	Targetable
	{{
	}}
}}
'''


def write(path, text, bom):
    path = os.path.join(ASSETS, path); os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f: f.write((b"\xff\xfe" if bom else b"") + text.replace("\n", "\r\n").encode("utf-16-le"))


if __name__ == "__main__":
    work = sys.argv[1]
    for file in FILES:
        source = next((p for p in (os.path.join(work, "conv", file), os.path.join(work, "dds", file), os.path.join(ASSETS, file)) if os.path.exists(p)), None)
        if file.endswith((".mat", ".ao", ".ot")): continue
        if source == os.path.join(ASSETS, file): continue
        os.makedirs(os.path.dirname(os.path.join(ASSETS, file)), exist_ok=True); shutil.copyfile(source, os.path.join(ASSETS, file))
    for name, graphs in (("stone", STONE), ("glow", glow()), ("ground", glow(GROUND))): write(f"{TEXTURES}/{NAME}_{name}.mat", json.dumps({"version": 4, "graphinstances": graphs}, indent=1), False)
    # As a decoration it does not rise out of the ground each time the hideout is entered.
    write(f"{META}/{NAME}Decoration.ao", re.sub(r"\n\tParticleEffects\n\t\{.*?\n\t\}\n", "", AO.replace('default_animation = "emerge"', 'default_animation = "idle"'), flags=re.S), True)
    write(f"{META}/{NAME}.ao", AO, True); write(f"{META}/{NAME}.ot", OT, True)
    shutil.copyfile(os.path.join(work, "reliquary_emerge.ogg"), os.path.join(ASSETS, SOUND))
    print(f"{len(FILES)} files, {sum(os.path.getsize(os.path.join(ASSETS, f)) for f in FILES) / 1e6:.1f} MB")
