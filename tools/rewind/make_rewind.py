#!/usr/bin/env python3
"""Builds data/formats/rewind-v1.json (Standard rewind points) and tools/rewind/rewind-v1-report.txt.

Inputs, all in the repository:
  tools/rewind/standard-history.json  Standard history research (hearthstone.wiki.gg, compiled 2026-12-18)
  tools/rewind/core-lists.txt         Core set card lists 2021-2025 (hearthstone.wiki.gg Core/<Year> pages)
  facts/violet-hold-2026-09.json      the engine's card facts (names, sets, numbers)

Run from the repository root: python3 -I tools/rewind/make_rewind.py
The output is deterministic; run it twice and compare when you change it. Never hand-edit the outputs.
"""
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
HERE = os.path.join(ROOT, "tools", "rewind")
HISTORY = os.path.join(HERE, "standard-history.json")
CORE_LISTS = os.path.join(HERE, "core-lists.txt")
FACTS = os.path.join(ROOT, "facts", "violet-hold-2026-09.json")
OUT = os.path.join(ROOT, "data", "formats", "rewind-v1.json")
REPORT = os.path.join(HERE, "rewind-v1-report.txt")

# The research file's set codes (guesses) mapped to the engine's set ids (facts tag 183), checked against the card id
# prefixes of each set in the facts file. CORE is not a set here: the core part of a point is defined separately.
SET_IDS = {
    "BASIC": 2, "EXPERT1": 3, "BRM": 14, "TGT": 15, "LOE": 20, "OG": 21, "KARA": 23, "GANGS": 25, "UNGORO": 27,
    "ICECROWN": 1001, "LOOTAPALOOZA": 1004, "GILNEAS": 1125, "BOOMSDAY": 1127, "TROLL": 1129, "DALARAN": 1130,
    "ULDUM": 1158, "DRAGONS": 1347, "YEAR_OF_THE_DRAGON": 1403, "BLACK_TEMPLE": 1414, "SCHOLOMANCE": 1443,
    "DEMON_HUNTER_INITIATE": 1463, "DARKMOON_FAIRE": 1466, "THE_BARRENS": 1525, "STORMWIND": 1578,
    "ALTERAC_VALLEY": 1626, "THE_SUNKEN_CITY": 1658, "REVENDRETH": 1691, "RETURN_OF_THE_LICH_KING": 1776,
    "BATTLE_OF_THE_BANDS": 1809, "TITANS": 1858, "PATH_OF_ARTHAS": 1869, "WILD_WEST": 1892,
    "WHIZBANGS_WORKSHOP": 1897, "ISLAND_VACATION": 1905, "SPACE": 1935, "EMERALD_DREAM": 1946,
    "THE_LOST_CITY": 1952, "TIME_TRAVEL": 1957, "CATACLYSM": 1980, "VIOLET_HOLD": 1988, "BLACK_EMPIRE": 1994,
}
# Engine sets that are not card sets of a point: Classic-format copies, hidden Core copies, Legacy, Hall of Fame.
VANILLA, CORE_HIDDEN, CORE_MODERN, HOF, LEGACY, EVENT = 1646, 1810, 1637, 4, 1635, 1941
CLASSIC_CORE_SETS = [2, 3]
CORE_YEARS = [  # (first date, core list key); before 2021-03-30 the core is Basic + Classic
    ("2021-03-30", "2021-gryphon"), ("2022-04-12", "2022-hydra"), ("2023-04-11", "2023-wolf"),
    ("2024-03-19", "2024-pegasus"), ("2025-03-25", "2025-raptor"), ("2026-03-17", "current"),
]
CORE_START = "2021-03-30"
DEATH_KNIGHT_FROM = "2022-12-06"
MINI_SET_TAG = 1824
TAGS = {"cost": 48, "attack": 47, "health": 45, "durability": 187}


def norm(name):
    name = name.replace("\u2019", "'").replace("\u2018", "'").strip()
    name = re.sub(r"\s*\((Core|Reward|Promo|Witchwood|Basic)\)\s*$", "", name)
    return name.lower()


def load_facts():
    data = json.load(open(FACTS, encoding="utf-8"))
    rows = {}
    for row in data["cards"] + data["overlay"]["cards"]:
        rows.setdefault(row["id"], row)
    cards = {}
    for cid, row in rows.items():
        tags = dict((int(k), int(v)) for k, v in row["tags"])
        cards[cid] = {"id": cid, "name": row.get("name") or "", "tags": tags, "set": tags.get(183, 0)}
    return cards


def collectible_by_name(cards):
    by = {}
    for c in cards.values():
        t = c["tags"]
        if t.get(321) != 1 or c["set"] in (VANILLA, 17) or c["id"].startswith("VAN_") or not c["name"]:
            continue
        if t.get(202) == 3:  # hero portraits
            continue
        by.setdefault(norm(c["name"]), []).append(c)
    return by


def rank(card):
    # Preference for a core list name: the current Core copy, a hidden Core copy, then the original printing.
    return ({CORE_MODERN: 0, CORE_HIDDEN: 1}.get(card["set"], 2), card["id"])


def read_core_lists():
    lists, key = {}, None
    for line in open(CORE_LISTS, encoding="utf-8"):
        line = line.rstrip("\n")
        if line.startswith("## "):
            parts = line[3:].split()
            key = parts[0] + "-" + parts[1].lower()
            lists[key] = {"source": parts[2], "names": []}
        elif key and ":" in line and not line.startswith("#"):
            cls, names = line.split(":", 1)
            lists[key]["names"] += [(cls.strip(), n.strip()) for n in names.split("|") if n.strip()]
    return lists


def strip_name(entry):
    return re.sub(r"\s*\([^)]*\)\s*$", "", entry).strip()


def main():
    history = json.load(open(HISTORY, encoding="utf-8"))
    cards = load_facts()
    by_name = collectible_by_name(cards)
    report = []

    def resolve(name):
        return sorted(by_name.get(norm(strip_name(name)), []), key=rank)

    mini_parent = {}
    for m in history["mini_sets"]:
        parent = m["parent_set"] or ("SPACE" if m["code"] == "HEROES_OF_STARCRAFT" else None)
        mini_parent[m["code"]] = SET_IDS[parent]
    set_names = {s["code"]: s["name"].split(" (")[0] for s in history["set_table"]}
    mini_names = {m["code"]: m["name"].split(" (")[0] for m in history["mini_sets"]}
    rotation = {SET_IDS[s["code"]]: s["standard_until_exclusive"] for s in history["set_table"] if s["standard_until_exclusive"]}

    # Classic core (before 2021): Hall of Fame removals and additions, by date.
    hall_of_fame, classic_added, unmapped_hof = {}, {}, []
    for r in history["releases"]:
        if r["date"] >= CORE_START:
            continue
        for entry in r["hall_of_fame_out"]:
            moved = "->" in entry  # Vanish, Mind Blast: the engine has them in Hall of Fame (set 4)
            found = resolve(entry)
            if not found:
                unmapped_hof.append(r["date"] + " out: " + entry)
            for c in found:
                if c["set"] == HOF or not moved and (c["set"] in (2, 3) or c["id"].startswith("GIL_")):
                    hall_of_fame.setdefault(c["id"], r["date"])
        for entry in r["hall_of_fame_in"]:
            found = [c for c in resolve(entry) if c["set"] in (2, 3, LEGACY, HOF)]
            if not found:
                unmapped_hof.append(r["date"] + " in: " + entry)
            for c in found:
                classic_added.setdefault(c["id"], r["date"])
    hof_rows = []
    for c in sorted((c for c in cards.values() if c["set"] == HOF and c["tags"].get(321) == 1), key=lambda c: c["id"]):
        date = hall_of_fame.get(c["id"])
        if date is None:
            report.append("hall of fame card without a date (never legal at a point): " + c["id"] + " " + c["name"])
            continue
        home = 1125 if c["id"].startswith("GIL_") else 0
        hof_rows.append({"id": c["id"], "date": date, "home": home})
    removed_rows = [{"id": cid, "date": d} for cid, d in sorted(hall_of_fame.items()) if cards[cid]["set"] in (2, 3)]
    added_rows = [{"id": cid, "date": d} for cid, d in sorted(classic_added.items())]

    # Core lists from 2021.
    core_lists = read_core_lists()
    mid_year = {}  # core key -> [(date, out names, in names)]
    for r in history["releases"]:
        if r["event"] == "core_refresh" and r["date"] > CORE_START:
            key = [k for d, k in CORE_YEARS if d <= r["date"]][-1]
            mid_year.setdefault(key, []).append((r["date"], r["hall_of_fame_out"], r["hall_of_fame_in"]))
    core_out = []
    for key in [k for _, k in CORE_YEARS if k != "current"]:
        src = core_lists.get(key)
        row = {"id": key, "source": src["source"] if src else "none", "flags": [], "cards": [], "unmapped": [], "changes": []}
        if not src:
            row["flags"].append("list not found: uses the current Core")
        else:
            seen = set()
            for cls, name in src["names"]:
                found = resolve(name)
                if not found:
                    row["unmapped"].append(name)
                    continue
                ids = [c["id"] for c in found]
                if ids[0] in seen:
                    continue
                seen.add(ids[0])
                row["cards"].append(ids)
            if row["unmapped"]:
                row["flags"].append("%d names not mapped" % len(row["unmapped"]))
        for date, outs, ins in mid_year.get(key, []):
            change = {"date": date, "remove": [], "add": []}
            for name in outs:
                change["remove"] += [c["id"] for c in resolve(name)]
            for name in ins:
                found = resolve(name)
                if found:
                    change["add"].append([c["id"] for c in found])
                else:
                    row["unmapped"].append(date + " add: " + name)
            row["changes"].append(change)
        core_out.append(row)
        report.append("core %s: %d cards, unmapped %s" % (key, len(row["cards"]), row["unmapped"] or "none"))
    report.append("hall of fame names not mapped: %s" % (unmapped_hof or "none"))

    # Points: one per release row that changes Standard.
    points, last = [], None
    for r in history["releases"]:
        state = (tuple(r["standard_sets_after"]), tuple(r["standard_mini_sets_after"]),
                 tuple(r["hall_of_fame_out"]), tuple(r["hall_of_fame_in"]))
        if last is not None and state[:2] == last[:2] and not state[2] and not state[3]:
            continue
        last = state
        date = r["date"]
        sets = sorted(SET_IDS[s] for s in r["standard_sets_after"] if s not in ("CORE", "BASIC", "EXPERT1"))
        minis = sorted(mini_parent[m] for m in r["standard_mini_sets_after"])
        core = "classic" if date < CORE_START else [k for d, k in CORE_YEARS if d <= date][-1]
        year = [y["name"] for y in history["years"] if y["start"] <= date][-1]
        if r["event"] in ("rotation", "expansion", "adventure"):
            what = set_names.get(r["set_code"], r["set_code"])
        elif r["event"] == "mini-set":
            code = [m for m in r["standard_mini_sets_after"] if m not in (points[-1]["_minis"] if points else [])]
            what = (mini_names.get(code[-1], code[-1]) if code else set_names.get(r["set_code"], r["set_code"])) + " (mini-set)"
        elif r["event"] == "hall_of_fame":
            what = "Hall of Fame change"
        else:
            what = "Core change" if date >= CORE_START else "Basic and Classic change"
        label = date[:4] + " " + what
        hof_out = sorted({c["id"] for e in r["hall_of_fame_out"] if "->" not in e for c in resolve(e)})
        hof_in = sorted({c["id"] for e in r["hall_of_fame_in"] for c in resolve(e)})
        flags = []
        if core != "classic" and core != "current" and not core_lists.get(core):
            flags.append("core list missing: current Core used")
        points.append({"id": date, "label": label, "date": date, "year": year, "event": r["event"], "sets": sets,
                       "miniSets": minis, "core": core, "hallOfFameOut": hof_out, "hallOfFameIn": hof_in,
                       "flags": flags, "_minis": list(r["standard_mini_sets_after"])})
    for p in points:
        del p["_minis"]

    # Era stats: numbers-only balance changes resolved by name.
    single = {"cost": r"^(\d+) mana$", "stats": r"^(\d+)/(\d+)$", "both": r"^(\d+) mana,? (\d+)/(\d+)$",
              "attack": r"^(\d+) attack$", "health": r"^(\d+) health$", "durability": r"^(\d+) durability$"}

    def parse(text):
        text = text.strip()
        for kind, pat in single.items():
            m = re.match(pat, text, re.I)
            if not m:
                continue
            g = [int(x) for x in m.groups()]
            if kind == "cost": return {"cost": g[0]}
            if kind == "stats": return {"attack": g[0], "health": g[1]}
            if kind == "both": return {"cost": g[0], "attack": g[1], "health": g[2]}
            return {kind: g[0]}
        return None

    raw, dropped_text, dropped_name = [], [], []
    for row in history["balance_changes"]:
        before, after = parse(row["before"]), parse(row["after"])
        desc = "%s %s: %s => %s" % (row["date"], row["card"], row["before"], row["after"])
        if before is None or after is None:
            dropped_text.append(desc)
            continue
        found = resolve(row["card"])
        if not found:
            dropped_name.append(desc)
            continue
        for c in found:
            weapon = c["tags"].get(202) == 7
            for key in set(before) & set(after):
                if before[key] == after[key]:
                    continue
                tag = TAGS["durability" if weapon and key == "health" else key]
                raw.append((c["id"], tag, row["date"], before[key], after[key], row["format"], desc))
    # Same card, tag and date twice (a Standard and a Wild row): the Standard row wins.
    best = {}
    for e in raw:
        k = e[:3]
        if k not in best or (e[5] == "standard" and best[k][5] != "standard"):
            best[k] = e
    groups = {}
    for e in best.values():
        groups.setdefault(e[:2], []).append(e)
    era, mismatched = [], []
    for (cid, tag), rows in sorted(groups.items()):
        rows.sort(key=lambda e: e[2])
        current = cards[cid]["tags"].get(tag, 0)
        if rows[-1][4] != current and rows[0][3] == current and cards[cid]["set"] in rotation:
            # Reverted when its set left Standard (retail reverted many rotating cards): an implicit change on the rotation date.
            revert = rotation[cards[cid]["set"]]
            if revert > rows[-1][2]:
                rows.append((cid, tag, revert, rows[-1][4], current, "wild", "revert on rotation"))
                report.append("implicit revert at rotation %s %s tag %d to %d" % (revert, cid, tag, current))
        if rows[-1][4] != current:
            mismatched.append("%s tag %d: last change %s ends at %d, the 37.0 data has %d" % (cid, tag, rows[-1][2], rows[-1][4], current))
            continue
        for a, b in zip(rows, rows[1:]):
            if a[4] != b[3]:
                report.append("chain gap (kept) %s tag %d: %s after %d, %s before %d" % (cid, tag, a[2], a[4], b[2], b[3]))
        era += [{"id": cid, "tag": tag, "date": e[2], "before": e[3], "after": e[4]} for e in rows]

    years = {}
    for e in era:
        years[e["date"][:4]] = years.get(e["date"][:4], 0) + 1
    report.append("era stat entries by year: " + ", ".join("%s %d" % kv for kv in sorted(years.items())))
    report.append("balance rows dropped as text or effect changes: %d" % len(dropped_text))
    report.append("balance rows dropped, name not resolved: %d" % len(dropped_name))
    report.append("card/tag groups dropped, numbers do not end at the 37.0 value: %d" % len(mismatched))

    # Event cards (set 1941, free event rewards) are Standard-legal while the set their id prefix belongs to is.
    prefix_sets = {}
    for c in cards.values():
        if c["tags"].get(321) == 1 and c["set"] in SET_IDS.values():
            prefix_sets.setdefault(c["id"].split("_")[0], {}).setdefault(c["set"], 0)
            prefix_sets[c["id"].split("_")[0]][c["set"]] += 1
    events = []
    for c in sorted((c for c in cards.values() if c["set"] == EVENT and c["tags"].get(321) == 1), key=lambda c: c["id"]):
        counts = prefix_sets.get(c["id"].split("_")[0])
        if not counts:
            report.append("event card without a home set (never legal): " + c["id"])
            continue
        events.append({"id": c["id"], "home": max(sorted(counts), key=lambda k: counts[k])})

    doc = {
        "schemaVersion": 1,
        "sources": [s["url"] for s in history["sources"]] + sorted({v["source"] for v in core_lists.values()}),
        "generatedFrom": ["tools/rewind/standard-history.json", "tools/rewind/core-lists.txt", "facts/violet-hold-2026-09.json"],
        "miniSetTag": MINI_SET_TAG,
        "deathKnightFrom": DEATH_KNIGHT_FROM,
        "classicCore": {"sets": CLASSIC_CORE_SETS, "hallOfFame": hof_rows, "removed": removed_rows, "added": added_rows},
        "eventCards": events,
        "coreLists": core_out,
        "points": points,
        "eraStats": era,
    }
    text = to_json(doc)
    open(OUT, "w", encoding="utf-8", newline="\n").write(text)
    lines = ["# Generated by tools/rewind/make_rewind.py. Do not edit.", ""] + report + ["", "## Text or effect changes (not rewound)"]
    lines += dropped_text + ["", "## Names not resolved to an engine card"] + dropped_name
    lines += ["", "## Number chains that do not end at the 37.0 value (dropped)"] + mismatched
    open(REPORT, "w", encoding="utf-8", newline="\n").write("\n".join(lines) + "\n")
    print("points %d, era entries %d, core lists %d" % (len(points), len(era), len(core_out)))


def to_json(value, indent=0):
    # The engine's reader takes strings with \" and \\ escapes only, integers, true/false/null, arrays and objects.
    pad = "\n" + " " * (indent + 1)
    if isinstance(value, dict):
        if not value:
            return "{}"
        return "{" + ",".join(pad + enc(k) + ":" + to_json(v, indent + 1) for k, v in value.items()) + "\n" + " " * indent + "}"
    if isinstance(value, list):
        if all(not isinstance(v, (dict, list)) for v in value):
            return "[" + ",".join(to_json(v) for v in value) + "]"
        return "[" + ",".join(pad + to_json(v, indent + 1) for v in value) + "\n" + " " * indent + "]"
    if isinstance(value, bool):
        return "true" if value else "false"
    if isinstance(value, int):
        return str(value)
    if value is None:
        return "null"
    return enc(value)


def enc(text):
    if any(ord(ch) < 32 for ch in text):
        raise ValueError("control character in " + repr(text))
    return '"' + text.replace("\\", "\\\\").replace('"', '\\"') + '"'


if __name__ == "__main__":
    sys.exit(main())
