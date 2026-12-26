"""Makes the league items' data for both halves of the mod from one list, so that they cannot differ:
client-assets (table rows, item file, texts), Server/ItemRows.cs and the lists of mod.json.
Run: python tools/reliquary-items/make_items.py <client.db, only read>"""
import textwrap, json, os, sqlite3, struct, sys

MOD = "vaalforged-reliquary-items"
ROOT = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "mods", MOD)
ASSETS = os.path.join(ROOT, "client-assets")
ITEM, ART = f"Metadata/Items/Belts/Mods/{MOD}/EightFacesBelt", f"Art/2DItems/Belts/Mods/{MOD}/GirdleOfTheEightFaces.dds"
ICONS, STATS = f"Art/2DArt/BuffIcons/Mods/{MOD}", f"Metadata/StatDescriptions/Mods/{MOD}"
NAME, FLAVOUR = "Girdle of the Eight Faces", "It does not choose.\r\nIt only stops turning."
EVERY, LENGTH = 16, 8  # seconds: from one waking to the next, and how long the Faces look
MOST = 3  # Faces of a belt
LEVEL = 80  # of the modifier: what the level requirement is made from
# Stat rows the game no longer uses: they carry our own lines, and the server knows the belt by the first of them.
DEAD = [("eight_faces_every_ms", 2139), ("eight_faces_length_ms", 2174)]
# One line per Face of a belt: the value is the Face's number, from 1. Only the first MOST are used. The others, are on
# belts of version 0.2.0, and a character with an item whose modifier is gone does not load: they must stay.
SLOTS = [("eight_faces_slot_1", 2176), ("eight_faces_slot_2", 2177), ("eight_faces_slot_3", 2182), ("eight_faces_slot_4", 2193), ("eight_faces_slot_5", 2254), ("eight_faces_slot_6", 2427)]
WEIGHTS = {"Faint": 100, "Bright": 45, "Radiant": 16, "Hollow": 5}  # of each single Face

PEN = [f"base_reduce_enemy_{e}_resistance_%" for e in ("fire", "cold", "lightning")]
# key, name, rarity, what it does (on the belt and in its icon's text), stats. Those without stats have a rule of their own in Server/OwnFaces.cs.
# Never renumber: a belt keeps the numbers. New Faces go to the end.
FACES = [
    ("Malice", "Face of Malice", "Faint", "40% increased Damage", [("damage_+%", 40)]),
    ("Fervour", "Face of Fervour", "Faint", "15% increased Attack and Cast Speed", [("attack_and_cast_speed_+%", 15)]),
    ("Road", "Face of the Road", "Faint", "20% increased Movement Speed", [("base_movement_velocity_+%", 20)]),
    ("Iron", "Face of Iron", "Faint", "10% additional Physical Damage Reduction", [("base_additional_physical_damage_reduction_%", 10)]),
    ("Fortune", "Face of Fortune", "Faint", "30% increased Rarity of Items found", [("base_item_found_rarity_+%", 30)]),
    ("Needles", "Face of Needles", "Faint", "60% increased Critical Strike Chance", [("critical_strike_chance_+%", 60)]),
    ("Cruelty", "Face of Cruelty", "Faint", "+30% to Critical Strike Multiplier", [("base_critical_strike_multiplier_+", 30)]),
    ("Reach", "Face of Reach", "Faint", "20% increased Area of Effect", [("base_skill_area_of_effect_+%", 20)]),
    ("Resolve", "Face of Resolve", "Faint", "You cannot be Stunned", [("base_cannot_be_stunned", 1)]),
    ("Hours", "Face of Hours", "Faint", "25% increased Cooldown Recovery Rate", [("base_cooldown_speed_+%", 25)]),
    ("Wanderer", "The Wanderer", "Faint", "Your next Hit deals 1% more Damage for each step you took, up to 100%", []),
    ("Avarice", "Avarice", "Faint", "10% increased Rarity of Items found for each Kill, up to 300%. Lost when you are Hit", []),
    ("Slaughter", "Face of Slaughter", "Bright", "15% chance to deal Triple Damage", [("base_chance_to_deal_triple_damage_%", 15)]),
    ("Haste", "Face of Haste", "Bright", "30% increased Action Speed", [("action_speed_-%", -30)]),
    ("Blood", "Face of Blood", "Bright", "Regenerate 10% of Life per second", [("life_regeneration_rate_per_minute_%", 10 * 60)]),
    ("Thirst", "Face of Thirst", "Bright", "2% of Damage Leeched as Life", [("life_leech_from_any_damage_permyriad", 200)]),
    ("Scythe", "The Scythe", "Bright", "Your Hits Kill Enemies that are left below 10% Life", [("kill_enemy_on_hit_if_under_10%_life", 1)]),
    ("Unmaking", "Face of Unmaking", "Bright", "Damage Penetrates 20% Elemental Resistances", [(s, 20) for s in PEN]),
    ("Grudge", "The Grudge", "Bright", "Your Hits deal 120% more Damage to the Enemy that Hit you last, and 20% less to others", []),
    ("Hourglass", "The Hourglass", "Bright", "3% more Damage for each Kill, up to 60%. Each Kill also holds all your Faces for 1 second longer, up to 20 seconds", []),
    ("Pendulum", "The Pendulum", "Bright", "Each second swings between 80% more Damage and 50% less Damage taken", []),
    ("Ruin", "Face of Ruin", "Radiant", "60% more Damage", [("weapon_tree_damage_+%_final_in_main_hand", 60)]),
    ("Stone", "Face of Stone", "Radiant", "40% less Damage taken", [("damage_taken_+%_final", -40)]),
    ("Embers", "Face of Embers", "Radiant", "Enemies you Kill Explode, dealing 20% of their Life as Physical Damage", [("enemies_explode_for_%_life_as_physical_damage", 20)]),
    ("Die", "The Die", "Radiant", "Each Hit rolls a die: a one deals no Damage, a six deals six times the Damage", []),
    ("Debt", "The Debt", "Radiant", "Hits of Monsters deal no Damage to you. When it turns away you lose half of that as Life, but never your last. Each Kill forgives a tenth", []),
    ("Twin", "The Twin", "Radiant", "Every second Hit deals 150% more Damage", []),
    ("Echo", "The Echo", "Hollow", "Remembers the Damage you deal with Hits. When it turns away, your next Hit repeats 30% of it, up to ten times that Hit", []),
    ("Breath", "The Last Breath", "Hollow", "A Monster's Hit that would Kill you restores all your Life instead. Once each minute", []),
    ("Annihilation", "Face of Annihilation", "Hollow", "Your Hits are always Critical Strikes and deal Double Damage", [("always_crit", 1), ("chance_to_deal_double_damage_%", 100)]),
]


def murmur(data, seed):
    m, mask, h, i = 0x5BD1E995, 0xFFFFFFFF, (seed ^ len(data)) & 0xFFFFFFFF, 0
    while len(data) - i >= 4:
        k = struct.unpack_from("<I", data, i)[0] * m & mask
        h = h * m & mask ^ ((k ^ k >> 24) * m & mask)
        i += 4
    rest = data[i:]
    for n in range(len(rest) - 1, -1, -1): h ^= rest[n] << 8 * n
    if rest: h = h * m & mask
    h = (h ^ h >> 13) * m & mask
    return h ^ h >> 15


def hash16(text):
    h = murmur(text.encode(), 0xC58F1A7B)
    return h >> 16 ^ h & 0xFFFF


def write(path, text, encoding="utf-8"):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    data = b"\xff\xfe" + text.replace("\n", "\r\n").encode("utf-16-le") if encoding == "utf-16" else text.encode(encoding)
    with open(path, "wb") as f: f.write(data)


db = sqlite3.connect(f"file:{sys.argv[1]}?mode=ro", uri=True)
db.row_factory = sqlite3.Row
one = lambda sql, *a: db.execute(sql, a).fetchone()
stat_row = lambda name: one("select _row from Stats where Id=?", name)[0]
COLUMN = {"Mods": "HASH16", "ItemVisualIdentity": "HASH16", "FlavourText": "__col1"}
used = {t: {r[0] & 0xFFFF for r in db.execute(f"select {c} from {t}")} for t, c in COLUMN.items()}


def free(table, key):
    """The first id made from the key whose hash the game does not use, and that hash."""
    for n in range(1, 100):
        id_ = key if n == 1 else f"{key}_{n}"
        h = hash16(id_)
        if h and h not in used[table]:
            used[table].add(h)
            return id_, h
    sys.exit(f"{table}: no free hash for {key}")


# The flavour text's Id is that of the item's picture, so both hashes must be free.
for n in range(1, 100):
    visual = "ReliquaryItemsEightFaces" + (f"_{n}" if n > 1 else "")
    visual_hash = hash16(visual)
    if visual_hash and visual_hash not in used["ItemVisualIdentity"] and visual_hash not in used["FlavourText"]: break
row = one("select Id, __col1 from FlavourText limit 1")
if hash16(row[0]) != row[1]: sys.exit("FlavourText.__col1 is not the hash of the Id")

heavy = one("select * from BaseItemTypes where Id='Metadata/Items/Belts/Belt4'")
implicit = one("select * from Mods where _row=?", json.loads(heavy["Implicit_ModsKeys"])[0])
mods, listed = [], []


def add_mod(key, like, level, stats):
    """stats: (row or key of a dead stat, its name for the server, min, max)"""
    id_, h = free("Mods", key)
    source = one("select * from Mods where Id=?", like)
    fields = {"Id": id_, "Name": "", "Level": level}
    for n, (at, _, low, high) in enumerate(stats, 1):
        fields[f"StatsKey{n}"], fields[f"Stat{n}Min"], fields[f"Stat{n}Max"] = at, low, high
    mods.append(dict(key=id_, cloneFromId=like, fields=fields))
    listed.append(f'        new("{id_}", {h}, {level}, {json.loads(source["Families"])[0]}, [{", ".join(f"""("{name}", {low}, {high})""" for _, name, low, high in stats)}]),')


dead = {k: one("select Id from Stats where _row=?", r)[0] for k, r in DEAD + SLOTS}
add_mod("ReliquaryItemsEightFacesLife", "IncreasedLifeUnique__34", 1, [(stat_row("base_maximum_life"), "base_maximum_life", 80, 80)])
add_mod("ReliquaryItemsEightFacesResistances", "AllResistancesUnique__1", 1, [(stat_row("base_resist_all_elements_%"), "base_resist_all_elements_%", 30, 30)])
add_mod("ReliquaryItemsEightFacesTurning", "IncreasedLifeUnique__34", LEVEL,
        [(f"$ref:Stats:{k}", dead[k], v, v) for (k, _), v in zip(DEAD, (EVERY * 1000, LENGTH * 1000))])
mods[-1]["fields"]["ImplicitTagsKeys"] = []  # not a life modifier
for n, (k, _) in enumerate(SLOTS, 1):
    add_mod(f"ReliquaryItemsEightFacesSlot{n}", "IncreasedLifeUnique__34", 1, [(f"$ref:Stats:{k}", dead[k], 1, len(FACES))])
    mods[-1]["fields"]["ImplicitTagsKeys"] = []

tables = {
    "ItemVisualIdentity": [dict(key="visual_belt", cloneFromId="UniqueBelt56", fields={"Id": visual, "DDSFile": ART, "HASH16": visual_hash})],
    # The Heavy Belt under a name of its own, only because the item file decides where our lines come from. Drop level 0: it is in no drop pool.
    "BaseItemTypes": [dict(key="base_belt", cloneFromId="Metadata/Items/Belts/Belt4", fields={"Id": ITEM, "DropLevel": 0})],
    "FlavourText": [dict(key="flavour_belt", cloneFromId="UniqueTwoHandAxe1", fields={"Id": visual, "__col1": visual_hash, "Text": FLAVOUR})],
    "Words": [dict(key="name_belt", cloneFromRow=1584, fields={"Text": NAME, "Text2": NAME})],
    "Mods": mods,
    "BuffVisuals": [dict(key=f"icon_{k}", cloneFromId="shrine_massive", fields={"Id": f"reliquary_items_{k.lower()}", "BuffDDSFile": f"{ICONS}/{k}.dds", "BuffVisualOrbs": []}) for k, *_ in FACES],
    "BuffDefinitions": [dict(key=f"buff_{k}", cloneFromId="adrenaline", fields={"Id": f"reliquary_items_{k.lower()}", "Name": name, "Description": text + "." * (not text.endswith(".")), "StatsKeys": [], "GrantedStats": [],
                                                                               "BuffVisualsKey": f"$ref:BuffVisuals:icon_{k}"}) for k, name, _, text, _ in FACES],
}
patch = {"schemaVersion": 1, "modId": MOD, "allocateDeadStat": [dict(key=k, preferredSlot=r) for k, r in DEAD + SLOTS], "tables": {t: {"append": a} for t, a in tables.items()}}
write(f"{ASSETS}/patches/{MOD}.datpatch.json", json.dumps(patch, indent=2) + "\n")

write(f"{ASSETS}/{ITEM}.it", f'''version 3
extends "Metadata/Items/Belts/AbstractBelt"

Base
{{
}}

Mods
{{
	stat_description_list = "{STATS}/items.txt"
	mod_stat_description_list = "{STATS}/items_advanced.txt"
}}
''', "utf-16")
# One stat in each description, always: these dead stats have descriptions of the game's own, and one that takes the place of another must describe
# the same stats, or the game crashes as it shows the item. Each needs one of ours, or the game's own line is shown. The first lines are for
# belts of version 0.2.0.
lines = f'''
description
	1 {dead["eight_faces_every_ms"]}
	2
		8000 "This belt is of a test version"
		# "Every {{0}} seconds, all its Faces look upon you" milliseconds_to_seconds 1

description
	1 {dead["eight_faces_length_ms"]}
	2
		1 "Its Faces sleep"
		# "They look for {{0}} seconds, then they rest" milliseconds_to_seconds 1
'''
def wrap(line):
    """The game widens an item's window to its longest line, so long ones are broken in even parts, with the \\n of its own descriptions."""
    return "\\n".join(textwrap.wrap(line, 72 if len(line) <= 72 else max(48, len(line) // (len(line) // 72 + 1) + 6)))
for slot, _ in SLOTS:
    lines += f"\ndescription\n\t1 {dead[slot]}\n\t{len(FACES)}\n" + "".join(f'\t\t{i} "{wrap(f"({tier}): {text}")}"\n' for i, (_, name, tier, text, _) in enumerate(FACES, 1))
for file, base in (("items", "stat_descriptions"), ("items_advanced", "advanced_mod_stat_descriptions")):
    write(f"{ASSETS}/{STATS}/{file}.txt", f'include "Metadata/StatDescriptions/{base}.txt"\n' + lines, "utf-16")

faces = "\n".join(f'        new("{k}", "{name}", "reliquary_items_{k.lower()}", "{tier}", {WEIGHTS.get(tier, 0)}, "{text}", [{", ".join(f"""("{s}", {v})""" for s, v in stats)}]),' for k, name, tier, text, stats in FACES)
keys = "\n".join(f"    internal const int {k} = {i};" for i, (k, *_) in enumerate(FACES))
write(f"{ROOT}/Server/ItemRows.cs", f'''// Made by tools/reliquary-items/make_items.py: do not edit. The client's rows are made from the same list.
namespace Vaalytics.Mods.ReliquaryItems;

internal static class ItemRows
{{
    internal sealed record Line(string Id, ushort Hash, int Level, int Family, (string Stat, int Min, int Max)[] Stats);
    /// <summary>A Face as a buff: its row's Id in BuffDefinitions and the stats it gives.</summary>
    internal sealed record Face(string Key, string Name, string Buff, string Rarity, int Weight, string Text, (string Stat, int Value)[] Stats);

    internal const string Name = "{NAME}", Base = "{ITEM}", BaseName = "{heavy["Name"]}", Class = "Belt", Visual = "{visual}";
    internal const string Implicit = "{implicit["Id"]}", Every = "{dead["eight_faces_every_ms"]}", Length = "{dead["eight_faces_length_ms"]}";
    /// <summary>The stats that say which Faces a belt has, counted from 1, and their modifiers.</summary>
    internal static readonly string[] Slots = [{", ".join(f'"{dead[k]}"' for k, _ in SLOTS)}];
    internal const int FaceCount = {len(FACES)}, MostFaces = {MOST};
    internal const int ClassRow = {heavy["ItemClassesKey"]};
    internal const ushort VisualHash = {visual_hash};

    internal static readonly Line[] Lines =
    [
{chr(10).join(listed)}
    ];

    /// <summary>All Faces a belt can have.</summary>
    internal static readonly Face[] Faces =
    [
{faces}
    ];
}}

/// <summary>The Faces' numbers in ItemRows.Faces.</summary>
internal static class FaceId
{{
{keys}
}}
''')

for k, *_ in FACES:
    for s in _[3]:
        if one("select 1 from Stats where Id=?", s[0]) is None: sys.exit(f"{s[0]}: no such stat")
path = f"{ROOT}/mod.json"
manifest = json.load(open(path, encoding="utf-8"))
native = manifest["nativeClient"]
native["overlays"] = [f"{ITEM}.it"] + [f"{STATS}/{f}.txt" for f in ("items", "items_advanced")] + [a + e for a in [ART] + [f"{ICONS}/{k}.dds" for k, *_ in FACES] for e in ("", ".header")]
native["datPatches"] = [f"patches/{MOD}.datpatch.json"]
native["contentRegistries"] = [dict(table=t, entryId=e["fields"].get("Id", e["fields"].get("Text")), mode="append") for t, a in tables.items() for e in a]
native["serverHalf"]["minVersion"] = manifest["version"]
write(path, json.dumps(manifest, indent=2, ensure_ascii=False) + "\n")
print(f"{len(mods)} modifiers, {len(FACES)} buffs, picture {visual} {visual_hash}")
