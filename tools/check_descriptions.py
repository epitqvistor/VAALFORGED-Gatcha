"""Checks the mod's stat descriptions as the game does when it reads them: a description that takes the place of an older one must have exactly its stats.
Run: python tools/check_descriptions.py <folder that holds the game's Metadata/StatDescriptions, only read>"""
import os, re, sys

ASSETS = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "mods", "vaalforged-pet-shop-test", "client-assets")
OURS = "Metadata/StatDescriptions/Mods/vaalforged-pet-shop-test"
bad = 0


def lines(path):
    for root in (ASSETS, sys.argv[1]):
        if os.path.exists(os.path.join(root, path)):
            data = open(os.path.join(root, path), "rb").read()
            return data.decode("utf-16" if data[:2] == b"\xff\xfe" else "utf-8-sig").splitlines()
    sys.exit(f"{path}: not found")


def read(path, owner):
    """owner: stat -> the stats of the description it is in. Follows the includes."""
    global bad
    text = lines(path)
    replaced = 0
    for n, line in enumerate(text):
        if m := re.match(r'include "(.+)"', line.strip()): read(m[1], owner)
        if not re.match(r"description\b", line.strip()): continue
        m = re.match(r"(\d+)\s+(.+)", text[n + 1].strip())
        stats = tuple(m[2].split())
        if len(stats) != int(m[1]): bad += 1; print(f"{path}:{n + 2}: {m[1]} stats announced, {len(stats)} named")
        for s in stats:
            if s in owner and owner[s] != stats: bad += 1; print(f"{path}:{n + 2}: overrides {owner[s]} with {stats}")
            replaced += s in owner
        for s in stats: owner[s] = stats
    print(f"{path}: {replaced} stats described anew")


for file in ("seals", "seals_advanced"): read(f"{OURS}/{file}.txt", {})
print("DESCRIPTIONS OK" if not bad else f"{bad} ERRORS")
sys.exit(bad > 0)
