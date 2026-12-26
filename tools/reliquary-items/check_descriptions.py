"""Compares our stat descriptions with the game's: one that overrides must describe exactly the same stats, or the client crashes.
Usage: check_descriptions.py <the game's stat_descriptions.txt as utf-8> <our .txt files>"""
import re, sys

BLOCK = re.compile(r"^\s*description[^\n]*\n\s*(\d+)\s+([^\n]+)\n\s*(\d+)[ \t]*\n((?:[ \t]*[^\n]*\"[^\n]*\n)*)", re.M)
stock = {}
for n, stats, _, _ in BLOCK.findall(open(sys.argv[1], encoding="utf-8", errors="replace").read().replace("\r", "")):
    for s in stats.split(): stock.setdefault(s, set()).add(tuple(stats.split()))
bad = 0
for path in sys.argv[2:]:
    blocks = BLOCK.findall(open(path, encoding="utf-16").read().replace("\r", "") + "\n")
    for n, stats, count, texts in blocks:
        ids = tuple(stats.split()); rows = texts.strip().split("\n")
        if len(ids) != int(n) or len(rows) != int(count): bad += 1; print("wrong count:", stats, count, len(rows))
        for s in ids:
            if stock.get(s, {ids}) != {ids}: bad += 1; print("inconsistent override:", stats, "of", stock[s])
    print(f"{path.split('/')[-1]}: {len(blocks)} descriptions")
print("OK" if not bad else f"{bad} wrong"); sys.exit(bad > 0)
