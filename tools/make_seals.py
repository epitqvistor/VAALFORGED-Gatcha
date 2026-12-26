"""Makes the Pact Seals' data for both halves of the test mod from one list, so that they cannot differ:
client-assets (table rows, item files, texts), Server/SealRows.cs and the seal entries of mod.json.
Run: python tools/make_seals.py <client.db, only read>"""
import json, os, re, sqlite3, struct, sys

import make_reliquary

MOD = "vaalforged-pet-shop-test"
ROOT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "mods", MOD)
ASSETS = os.path.join(ROOT, "client-assets")
CLASS_ROW, CLASS = 62, "DONOTUSE1"  # an item class of the game that nothing uses: not marked Unmodifiable, as the Idols' is
DOMAIN = 37
ITEMS, ART, STATS = f"Metadata/Items/Seals/Mods/{MOD}", f"Art/2DItems/Seals/Mods/{MOD}", f"Metadata/StatDescriptions/Mods/{MOD}"

BASES = [  # key, name, tag, what the tooltip says at the bottom
    ("LesserDrakeSeal", "Lesser Drake Seal", "pact_seal_lesser_drake", "Place on a small passive of the Pact Page. It replaces that passive."),
    ("GreaterTortoiseSeal", "Greater Tortoise Seal", "pact_seal_greater_tortoise", "Place on a notable passive of the Pact Page. It replaces that passive."),
    ("Codicil", "Codicil", "pact_seal_codicil", "Place in the Codicil Slot beside a Battle Pet's Main Buff. Its slots do not count towards your Seal limits."),
    ("MythicSeal", "Mythic Seal", "pact_seal_mythic", "Place on a notable passive of the Pact Page. It replaces that passive."),
]
# Affixes of the Lesser Drake Seal: key, stat row, stock mod whose family, type and tags it takes, prefix?, the game's own text, (name, min, max) by tier.
POOL = [
    ("ChaosDamage", 63, "IncreasedChaosDamageEssence5", True, "{0}% increased Chaos Damage", [("Tainted", 4, 5), ("Blighting", 6, 7), ("Abyssal", 8, 10)]),
    ("ChaosDamageOverTime", 14118, "PoisonDamagePrefixInfluence1__", True, "{0}% increased Chaos Damage over Time", [("Festering", 5, 6), ("Rotting", 7, 8), ("Withering", 9, 11)]),
    ("Life", 125, "PercentIncreasedLifeJewel", True, "{0}% increased maximum Life", [("Hale", 2, 2), ("Vital", 3, 3), ("Vivid", 4, 5)]),
    ("ChaosResistance", 152, "ChaosResist1", False, "+{0}% to Chaos Resistance", [("of the Lost", 2, 2), ("of Banishment", 3, 4), ("of Exile", 5, 7)]),
    ("EffectDuration", 217, None, False, "{0}% increased Skill Effect Duration", [("of Lingering", 2, 2), ("of Endurance", 3, 4), ("of the Long Vow", 5, 7)]),
    ("Poison", 3425, "NecropolisCraftingPoisonOnHit", False, "{0}% chance to Poison on Hit", [("of Venom", 2, 2), ("of the Viper", 3, 3), ("of the Black Tongue", 4, 5)]),
]
TIERS = [(1, 1000), (50, 600), (75, 300)]  # item level, weight
GATE, GREATER, LESSER, CROWN = 1913, 1914, 2622, 2744  # stat rows the game no longer uses: they only carry our own lines
DEAD = [("pact_gate_line", GATE), ("codicil_greater_slots", GREATER), ("codicil_lesser_slots", LESSER), ("pact_crown_line", CROWN)]
IMMUNE, CHAOS_RES = 14098, 152
UNIQUES = [("The Sunken Gate", "Twin Oath: The Sunken Gate", "GreaterTortoiseSeal", "SunkenGate"), ("UnwrittenClause", "Unwritten Clause", "Codicil", "CodicilSlots"),
           ("TheStolenCrown", "Triune Oath: The Stolen Crown", "MythicSeal", "StolenCrown")]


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
    if encoding == "utf-16": data = b"\xff\xfe" + text.replace("\n", "\r\n").encode("utf-16-le")
    else: data = text.encode(encoding)
    with open(path, "wb") as f: f.write(data)


db = sqlite3.connect(f"file:{sys.argv[1]}?mode=ro", uri=True)
db.row_factory = sqlite3.Row
stock = {t: {r[0] & 0xFFFF for r in db.execute(f"select HASH16 from {t}")} for t in ("Mods", "ItemVisualIdentity")}
families = {r["Id"]: r for r in db.execute("select * from Mods")}


def free(table, key):
    """The first id made from the key whose hash the game does not use, and that hash: most of the 65,536 are taken."""
    for n in range(1, 100):
        id_ = key if n == 1 else f"{key}_{n}"
        h = hash16(id_)
        if h and h not in stock[table]:
            stock[table].add(h)
            return id_, h
    sys.exit(f"{table}: no free hash for {key}")


visuals, bases, strings, mods, rows, base_rows, ids = [], [], [], [], [], [], []
for key, name, tag, text in BASES:
    item = f"{ITEMS}/{key}"
    visual, h = free("ItemVisualIdentity", f"PetShopTest{key}")
    visuals.append(dict(key=f"visual_{key}", cloneFromRow=14995, fields={"Id": visual, "DDSFile": f"{ART}/{key}.dds", "HASH16": h}))
    bases.append(dict(key=f"base_{key}", cloneFromId="Metadata/Items/Relics/AtlasRelic1x1", fields={
        "Id": item, "Name": name, "ItemClassesKey": CLASS_ROW, "InheritsFrom": "Metadata/Items/Item", "DropLevel": 1, "ModDomain": DOMAIN,
        "ItemVisualIdentity": f"$ref:ItemVisualIdentity:visual_{key}", "Implicit_ModsKeys": [], "TagsKeys": [], "Unmodifiable": key == "Codicil"}))
    strings.append(dict(key=f"text_{key}", cloneFromId="ItemDescriptionPassiveJewel", fields={"Id": f"ItemDescription{visual}", "Text": text, "XBoxText": text}))
    base_rows.append(f'        new("{item}", "{name}", "{visual}", {h}, "{tag}", {"true" if key == "Codicil" else "false"}),')
    write(f"{ASSETS}/{item}.it", f'''version 3
extends "Metadata/Items/Item"

Base
{{
	x_size = 1
	y_size = 1
	description_text = "ItemDescription{visual}"
}}

LocalStats
{{
}}

Mods
{{
	stat_description_list = "{STATS}/seals.txt"
	mod_stat_description_list = "{STATS}/seals_advanced.txt"

	enable_rarity = "magic"
	enable_rarity = "rare"
	enable_rarity = "unique"

	no_level_requirement = true
}}
''', "utf-16")


def add_mod(id_, name, generation, level, stats, family, weights, text, like=None):
    """stats: (row, min, max); like: the stock mod whose type and tags the client shows."""
    id_, h = free("Mods", id_)
    source = families.get(like)
    fields = {"Id": id_, "Name": name, "Domain": DOMAIN, "GenerationType": generation, "Level": level, "Families": [family],
              "SpawnWeight_TagsKeys": [], "SpawnWeight_Values": [], "ImplicitTagsKeys": json.loads(source["ImplicitTagsKeys"]) if source else []}
    if source: fields["ModTypeKey"] = source["ModTypeKey"]
    dead = {row: k for k, row in DEAD}
    for n, (row, low, high) in enumerate(stats, 1):
        fields[f"StatsKey{n}"] = f"$ref:Stats:{dead[row]}" if row in dead else row
        fields[f"Stat{n}Min"], fields[f"Stat{n}Max"] = low, high
    mods.append(dict(key=id_, cloneFromId="ChaosResist1", fields=fields))
    names = {r["_row"]: r["Id"] for r in db.execute("select _row,Id from Stats where _row in (%s)" % ",".join(str(s[0]) for s in stats))}
    listed = ", ".join(f'("{names[row]}", {low}, {high})' for row, low, high in stats)
    ids.append(id_)
    rows.append(f'        new("{id_}", {h}, "{name}", {generation}, {level}, {family}, {weights}, "{text}", [{listed}]),')


taken = set()
for key, row, like, prefix, text, tiers in POOL:
    family = json.loads(families[like]["Families"])[0] if like else json.loads(next(iter(db.execute("select Families from Mods where StatsKey1=? limit 1", (row,))))[0])[0]
    if family in taken: sys.exit(f"{key}: its family is taken")
    taken.add(family)
    for tier, ((name, low, high), (level, weight)) in enumerate(zip(tiers, TIERS), 1):
        add_mod(f"PetShopTestSeal{key}{tier}", name, 1 if prefix else 2, level, [(row, low, high)], family, weight, text, like)
own = json.loads(families["MapRelicAbyssSpireAdditionalItemLevel1"]["Families"])[0]
add_mod("PetShopTestSealSunkenGate", "", 3, 1, [(GATE, 1, 1), (IMMUNE, 1, 1), (CHAOS_RES, -20, -20)], own, 0, "")
add_mod("PetShopTestSealCodicilSlots", "", 3, 1, [(GREATER, 0, 5), (LESSER, 0, 5)], own, 0, "")
add_mod("PetShopTestSealStolenCrown", "", 3, 1, [(CROWN, 1, 1)], own, 0, "")  # the server gives Headhunter's stat when three work
words = [dict(key=k.replace(" ", ""), cloneFromRow=1584, fields={"Text": name, "Text2": name}) for k, name, _, _ in UNIQUES]

lines = '''
description
	1 {gate}
	1
		# "While two of this Seal are on your Pact Page:\\nImmune to Elemental Ailments"

description
	1 {crown}
	1
		# "While three of this Seal are on your Pact Page:\\nWhen you Kill a Rare monster, you gain its Modifiers for 60 seconds"

description
	1 {greater}
	2
		1 "Adds 1 Greater Seal Slot"
		2|# "Adds {{0}} Greater Seal Slots"

description
	1 {lesser}
	2
		1 "Adds 1 Lesser Seal Slot"
		2|# "Adds {{0}} Lesser Seal Slots"
'''.format(**{n: next(iter(db.execute("select Id from Stats where _row=?", (r,))))[0] for n, r in (("gate", GATE), ("greater", GREATER), ("lesser", LESSER), ("crown", CROWN))})
for file, base in (("seals", "stat_descriptions"), ("seals_advanced", "advanced_mod_stat_descriptions")):
    write(f"{ASSETS}/{STATS}/{file}.txt", f'include "Metadata/StatDescriptions/{base}.txt"\n' + lines, "utf-16")

tables = {"ItemVisualIdentity": visuals, "BaseItemTypes": bases, "ClientStrings": strings, "Words": words, "Mods": mods}
for table, more in make_reliquary.TABLES.items(): tables.setdefault(table, []).extend(more)
patch = {"schemaVersion": 1, "modId": MOD, "allocateDeadStat": [dict(key=k, preferredSlot=r) for k, r in DEAD],
         "tables": {t: {"append": a} for t, a in tables.items()}}
write(f"{ASSETS}/patches/{MOD}.datpatch.json", json.dumps(patch, indent=2) + "\n")

write(f"{ROOT}/Server/SealRows.cs", '''// Made by tools/make_seals.py: do not edit. The client's rows are made from the same list.
namespace Vaalytics.Mods.PetShopTest;

internal static class SealRows
{
    internal sealed record Base(string Id, string Name, string Visual, ushort VisualHash, string Tag, bool Unmodifiable);
    /// <summary>GenerationType 1 is a prefix, 2 a suffix, 3 a unique's own.</summary>
    internal sealed record Affix(string Id, ushort Hash, string Name, int Generation, int Level, int Family, int Weight, string Text, (string Stat, int Min, int Max)[] Stats);

    internal const string Class = "%s", Gate = "%s", Slots = "%s", Crown = "%s";
    internal const string GateName = "%s", CodicilName = "%s", CrownName = "%s";
    internal const int ClassRow = %d, Domain = %d;

    /// <summary>The Lesser Drake Seal, the Greater Tortoise Seal, the Codicil, the Mythic Seal.</summary>
    internal static readonly Base[] Bases =
    [
%s
    ];

    internal static readonly Affix[] Affixes =
    [
%s
    ];
}
''' % (CLASS, *ids[-3:], *(u[1] for u in UNIQUES), CLASS_ROW, DOMAIN, "\n".join(base_rows), "\n".join(rows)))

path = f"{ROOT}/mod.json"
manifest = json.load(open(path, encoding="utf-8"))
native = manifest["nativeClient"]
native["overlays"] = [f"{ITEMS}/{b[0]}.it" for b in BASES] + [f"{ART}/{b[0]}.dds{e}" for b in BASES for e in ("", ".header")] + [f"{STATS}/{f}.txt" for f in ("seals", "seals_advanced")] + make_reliquary.FILES
native["datPatches"] = [f"patches/{MOD}.datpatch.json"]
native["contentRegistries"] = [dict(table=t, entryId=e["fields"].get("Id", e["fields"].get("Text", make_reliquary.DECORATION)), mode="append") for t, a in tables.items() for e in a]
write(path, json.dumps(manifest, indent=2, ensure_ascii=False) + "\n")
print(f"{len(mods)} modifiers, {len(bases)} bases, {len(words)} names")
