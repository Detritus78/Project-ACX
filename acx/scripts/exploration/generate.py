#!/usr/bin/env python3
"""Project ACX: dungeon exploration markers from a marker plan.

/acxmarkerplan (on Preview, with the dungeon meshes built) writes <instance data>/Pathfinding/marker-plan.json:
each dungeon's walkable spot farthest from its entrance. This turns the plan into
  acx/Content/exploration/markers.json          each dungeon's name, level, marker distance, entrance and its common
                                                monsters, for the server (Managers/AcxExploration.cs, AcxContracts.cs)
  acx/Content/exploration/10-dungeon-markers.sql the marker weenie (900500) and one marker per dungeon
Run: python3 acx/scripts/exploration/generate.py ~/acx-data/preview/Pathfinding/marker-plan.json
     python3 acx/scripts/exploration/generate.py --monsters-only   (refresh only markers.json's levels and monster lists)

2026-12-06 (JJ: "lvl 80 contract in a lvl 200+ dungeon"; audit in ~/Work/ac/notes/contract-dungeon-audit-2026-12-06.md):
the level is worked out here from what really spawns, no longer copied from marker-input.json. Both used to follow a
chest's treasure profile (where_Create 72: its id is a treasure table, not a weenie) as if it were a generator, and
the Legendary chests' tables 2002-2004 are also the High North Mountains outdoor generators' wcids, so 18 dungeons of
level 200-300 read as 100 with outdoor kill targets that never spawn there.
"""
import collections, json, os, statistics, subprocess, sys

root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
MONSTERS_ONLY = sys.argv[1] == "--monsters-only"
plan = [] if MONSTERS_ONLY else [{k.lower(): v for k, v in d.items()} for d in json.load(open(os.path.expanduser(sys.argv[1])))]
MIN_DISTANCE = 30   # metres: a closer "farthest point" means the dungeon goes on through an inner portal into another landblock
ok = [d for d in plan if d.get("status") == "ok" and d["distance"] >= MIN_DISTANCE]
short = sum(1 for d in plan if d.get("status") == "ok" and d["distance"] < MIN_DISTANCE)

out_dir = os.path.join(root, "Content", "exploration")
os.makedirs(out_dir, exist_ok=True)

def query(sql):
    r = subprocess.run(["docker", "exec", "-i", "acx-preview-db-1", "sh", "-c", 'exec mysql -N -B -uroot -p"$MYSQL_ROOT_PASSWORD" ace_world 2>/dev/null'],
                       input=sql, capture_output=True, text=True, check=True)
    return [l.split("\t") for l in r.stdout.splitlines() if l]

# the monsters each dungeon spawns (placed, or through generators), for kill contracts
weenies = {int(w): (int(t), n, int(lv)) for w, t, n, lv in query(
    "SELECT w.class_Id, w.type, IFNULL(n.value,''), IFNULL(l.value,0) FROM weenie w LEFT JOIN weenie_properties_string n ON n.object_Id=w.class_Id AND n.type=1 "
    "LEFT JOIN weenie_properties_int l ON l.object_Id=w.class_Id AND l.type=25;")}
unattackable = {int(r[0]) for r in query("SELECT object_Id FROM weenie_properties_bool WHERE type=19 AND value=0;")}
# each generator's profiles in order: (wcid, how many it keeps out). Contain/Wield/Shop/Treasure profiles (where_Create
# & 0x78) put items in or on the generator; their id isn't a weenie. RNG profiles (probability != -1) share the
# generator's MaxGeneratedObjects (int 81) by ACE's adjusted chance (WorldObject_Generators.GetTotalProbability): a slot
# with the same cumulative value as the one before it never spawns.
gen_max = {int(o): int(v) for o, v in query("SELECT object_Id, value FROM weenie_properties_int WHERE type=81;")}
raw = collections.defaultdict(list)
for o, w, pr, mx, ini, wh in query("SELECT object_Id, weenie_Class_Id, probability, max_Create, init_Create, where_Create FROM weenie_properties_generator ORDER BY object_Id, id;"):
    raw[int(o)].append((int(w), float(pr), int(mx), int(ini), int(wh)))
generators = {}
for o, profs in raw.items():
    rng = [(w, pr, wh) for w, pr, mx, ini, wh in profs if pr != -1]
    total, last, deltas = 0.0, 0.0, []
    for w, pr, wh in rng:
        if last > pr:
            last = 0.0
        deltas.append(pr - last)
        total += pr - last
        last = pr
    out, k = [], 0
    for w, pr, mx, ini, wh in profs:
        if pr == -1:
            n = mx if mx > 0 else max(ini, 1)
        else:
            n = gen_max.get(o, 1) * (deltas[k] / total if total > 0 else 0.0)
            k += 1
        if wh & 0x78 or n <= 0:
            continue
        out.append((w, n))
    generators[o] = out
# 2026-11-18: a generator tied to a game event (GeneratorEvent, string 34) only spawns while that event is on; 452 such
# events are off (springbabies among them), so their monsters never appear: Shreth Hive's contracts asked for Carrion
# Shrethlets (JJ's buddy: they only spawn in a certain season). Skip those generators.
event_off = {int(o) for (o,) in query(
    "SELECT s.object_Id FROM weenie_properties_string s LEFT JOIN event e ON e.name = s.value WHERE s.type = 34 AND IFNULL(e.state, 0) <> 4;")}
if MONSTERS_ONLY:
    ok = json.load(open(os.path.join(out_dir, "markers.json")))
lbs = ",".join(str(int(d["landblock"], 16)) for d in ok)
placed = collections.defaultdict(list)
for w, c in query(f"SELECT weenie_Class_Id, obj_Cell_Id >> 16 FROM landblock_instance WHERE (obj_Cell_Id >> 16) IN ({lbs});"):
    placed[int(c)].append(int(w))

def hostile(wcid):
    t = weenies.get(wcid)
    return t and t[0] == 10 and 0 < t[2] < 999 and wcid not in unattackable and "Target Drudge" not in t[1]

def spawns(wcid, weight=1.0, depth=0):
    """(monster, expected number out) for one placed object and everything its generators keep out"""
    if wcid not in weenies or depth > 5:
        return []
    out = [(wcid, weight)] if hostile(wcid) else []
    if wcid in event_off:
        return out
    for g, n in generators.get(wcid, []):
        out += spawns(g, weight * n, depth + 1)
    return out

def counts_of(lb):
    c = collections.Counter()
    for w in placed[lb]:
        for m, n in spawns(w):
            c[m] += n
    return c

# the lowest MinLevel (int 86) of the outdoor portals into each landblock (0 when one has none): a dungeon's level never
# reads below it (the contract gem skips the portal's own check)
portal_min = {}
for dest, mn in query("SELECT p.obj_Cell_Id >> 16, IFNULL(m.value,0) FROM weenie_properties_position p JOIN weenie w ON w.class_Id=p.object_Id AND w.type=7 "
                      "JOIN landblock_instance l ON l.weenie_Class_Id=p.object_Id AND (l.obj_Cell_Id >> 16) <> (p.obj_Cell_Id >> 16) "
                      "LEFT JOIN weenie_properties_int m ON m.object_Id=p.object_Id AND m.type=86 WHERE p.position_Type=2;"):
    dest, mn = int(dest), int(mn)
    portal_min[dest] = min(portal_min.get(dest, mn), mn)

# kill targets that aren't on the way from the contract gem's drop point: behind quest/level-gated inner portals, or in
# another wing of a shared landblock with its own outdoor portal (audit 2026-12-06). Where some are, only those listed
# here are kill targets (the audit had no way-in check for other monsters there); [] = exploration only.
ONLY_TARGETS = {
    "0045": [], "0195": [], "594E": [], "0075": [],            # Stirring Shadow, Xi Ru's Chapel, Deep Caves, Grael's Chamber
    "536D": [], "004E": [],                                    # Nuhmudira's Dungeon, Vault of Eternal Slumber (8% reachable)
    "007B": ["Acolyte of Storms"],                             # Tanada House of Storms (Breath and Wind are behind a quest)
    "006E": ["Void Knight", "Twisted Shadow", "Wretched"],     # Empyrean Workshop (Incendiary Knight is behind a quest)
    "6449": ["Dark Revenant"],                                 # Dragon's Power (the rest live in other wings)
    "0033": ["Miasma"],                                        # Icy Hideout (the golems live in the Coral Caves wing)
    "0048": ["Abhorrent Eater", "Viamontian Tribune", "Adept of Acid"],   # Viamontian Direlands Mine
    "00EE": ["Drudge Mystic", "Drudge Bloodletter"],           # Cave (Peerless/Ascendant are in Under Drudge Fort)
    "0087": ["Faisi Sclavus Lord", "Sata Sclavus Lord"],       # Ikzisik Tika Ri Zikma
}
# levels set by hand where the landblock's whole population misleads (the part you reach is another level)
LEVEL_FIXED = {"536D": 25,    # Nuhmudira's Dungeon: 15-30 before the level-120 bookcase
               "0193": 15}    # Knath Lair: its 80-100 K'naths are behind locked (Lockpick 300) doors

# 2026-12-19 (JJ: Sclavus Keep was a level 20 contract with five level 60s in it; "if they can't do it then they have to
# abandon and they lose that contract for the day"): the middle monster's level says nothing about a strong minority. Where
# the strongest group (at least 3 monsters and 5% of the dungeon) is 25 or more levels over it, the dungeon's level is 20
# under that group, so nobody is sent there more than about 25 levels short of it. Not for the dungeons above: their
# strong monsters are known to be out of the way (locked doors, quest gates, other wings).
STRONG_GAP, STRONG_UNDER = 25, 20
strong = {}   # landblock -> the strongest group's level, where it set the level

def strong_level(c, total):
    """the highest level that at least 3 monsters and 5% of them reach"""
    acc = 0.0
    for m in sorted(c, key=lambda m: -weenies[m][2]):
        acc += c[m]
        if acc >= 3 and acc >= total * 0.05:
            return weenies[m][2]
    return 0

def level_of(lb_hex, old):
    lb = int(lb_hex, 16)
    if lb_hex.upper() in LEVEL_FIXED:
        return LEVEL_FIXED[lb_hex.upper()]
    c = counts_of(lb)
    total = sum(c.values())
    if total >= 1:
        acc, med = 0.0, 0
        for m in sorted(c, key=lambda m: weenies[m][2]):
            acc += c[m]
            if acc >= total / 2:
                med = weenies[m][2]
                break
        top = strong_level(c, total)
        if lb_hex.upper() not in ONLY_TARGETS and top >= med + STRONG_GAP:
            med = top - STRONG_UNDER
            strong[lb_hex.upper()] = top
    else:
        med = min(old, 275)   # no monsters: exploration only
    return max(med, portal_min.get(lb, 0))

def monsters(lb_hex, level):
    lb = int(lb_hex, 16)
    only = ONLY_TARGETS.get(lb_hex.upper())
    c = counts_of(lb)
    most = level + 10 if lb_hex.upper() in strong else level * 1.6 + 10   # the strong group itself is never the target
    picks = [(w, n) for w, n in c.items() if n >= 5 and (only is None or weenies[w][1] in only) and level * 0.6 <= weenies[w][2] <= most]
    return [{"wcid": w, "name": weenies[w][1], "count": round(n)} for w, n in sorted(picks, key=lambda x: -x[1])[:4]]

if MONSTERS_ONLY:
    changed, relevel = 0, []
    for d in ok:
        lv = level_of(d["landblock"], d["level"])
        if lv != d["level"]:
            relevel.append((d["name"], d["level"], lv))
        d["level"] = lv
        new = monsters(d["landblock"], lv)
        if [m["wcid"] for m in new] != [m["wcid"] for m in d["monsters"]]:
            changed += 1
        d["monsters"] = new
    json.dump(ok, open(os.path.join(out_dir, "markers.json"), "w"), indent=1)
    for n, a, b in sorted(relevel, key=lambda x: -abs(x[2] - x[1])):
        print(f"  level {a:>4} -> {b:>4}  {n}")
    print(f"refreshed: {len(relevel)} levels and {changed} monster lists changed of {len(ok)} dungeons, {sum(1 for d in ok if not d['monsters'])} with no kill targets (exploration-only)")
    sys.exit(0)

entrances = {e["landblock"]: e for e in json.load(open(os.path.join(os.path.dirname(os.path.expanduser(sys.argv[1])), "marker-input.json")))}
# a dungeon already in markers.json keeps its entrance: its drop cell may have been corrected there since the plan's
# input was made (2026-11-18 portal drop cells, acx/Content/exploration/30-portal-drop-cells.sql)
try:
    kept = {d["landblock"]: d["entrance"] for d in json.load(open(os.path.join(out_dir, "markers.json")))}
except FileNotFoundError:
    kept = {}
dungeons = []
for d in ok:
    e = entrances[d["landblock"]]
    d["level"] = level_of(d["landblock"], d["level"])
    dungeons.append({"landblock": d["landblock"], "name": d["name"], "level": d["level"], "distance": round(d["distance"]),
                     "entrance": kept.get(d["landblock"]) or {"cell": e["cell"], "x": e["x"], "y": e["y"], "z": e["z"]},
                     "monsters": monsters(d["landblock"], d["level"])})
# goals behind locked doors: Lockpick labels, quest-key and other-wing goals taken out (locks.json, 2026-12-24)
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import apply_locks
dungeons = apply_locks.apply(dungeons)
json.dump(dungeons, open(os.path.join(out_dir, "markers.json"), "w"), indent=1)

# markers the plan put past a dungeon's exit portal (the dead end behind it), so walking to them ports you out: moved
# in front of the portal by hand (cells from ~/Work/ac/tools/havencells `locate`)
MOVED = {
    "6149": (0x61490119, 132.0, -170.0, -53.9),   # Crystal Mine: was 7 m behind the exit portal (JJ 2026-11-20)
}
for d in ok:
    if d["landblock"].upper() in MOVED:
        d["cell"], d["x"], d["y"], d["z"] = MOVED[d["landblock"].upper()]

rows = []
for d in ok:
    lb = int(d["landblock"], 16)
    guid = 0x70000000 | (lb << 12) | 0xF30
    rows.append(f"    (0x{guid:08X}, 900500, 0x{d['cell']:08X}, {d['x']:.3f}, {d['y']:.3f}, {d['z'] + 0.05:.3f}, 1, 0, 0, 0, 0)"
                f",   -- {d['name']} (level {d['level']}, {d['distance']:.0f} m in)")
rows[-1] = rows[-1].replace(",   --", ";   --", 1)

sql = f"""-- Project ACX: dungeon exploration markers (Managers/AcxExploration.cs, JJ 2026-11-12). GENERATED by
-- acx/scripts/exploration/generate.py from a /acxmarkerplan run: do not edit by hand, re-plan and regenerate.
-- One marker per dungeon with an entrance from the outside world ({len(ok)} dungeons), at the walkable spot farthest from
-- its entrance (dungeons whose farthest spot is under 30 m are left out: they go on through inner portals). The first use per character pays experience scaled to the dungeon's level (markers.json).
--   900500  Exploration Marker: a copy of retail's (39748) without its emotes, AcxExplorationMarker (bool 30006)
--   guids 0x7LLLLF30, one per dungeon landblock LLLL
-- Re-runnable. Restart the server after applying.

DELETE FROM landblock_instance WHERE weenie_Class_Id = 900500;
DELETE FROM weenie WHERE class_Id = 900500;

INSERT INTO weenie (class_Id, class_Name, type, last_Modified) SELECT 900500, 'acx-exploration-marker', type, NOW() FROM weenie WHERE class_Id = 39748;
INSERT INTO weenie_properties_int (object_Id, type, value) SELECT 900500, type, value FROM weenie_properties_int WHERE object_Id = 39748;
INSERT INTO weenie_properties_int64 (object_Id, type, value) SELECT 900500, type, value FROM weenie_properties_int64 WHERE object_Id = 39748;
INSERT INTO weenie_properties_float (object_Id, type, value) SELECT 900500, type, value FROM weenie_properties_float WHERE object_Id = 39748;
INSERT INTO weenie_properties_bool (object_Id, type, value) SELECT 900500, type, value FROM weenie_properties_bool WHERE object_Id = 39748;
INSERT INTO weenie_properties_string (object_Id, type, value) SELECT 900500, type, value FROM weenie_properties_string WHERE object_Id = 39748;
INSERT INTO weenie_properties_d_i_d (object_Id, type, value) SELECT 900500, type, value FROM weenie_properties_d_i_d WHERE object_Id = 39748;
INSERT INTO weenie_properties_i_i_d (object_Id, type, value) SELECT 900500, type, value FROM weenie_properties_i_i_d WHERE object_Id = 39748;
INSERT INTO weenie_properties_attribute (object_Id, `type`, `init_Level`, `level_From_C_P`, `c_P_Spent`) SELECT 900500, `type`, `init_Level`, `level_From_C_P`, `c_P_Spent` FROM weenie_properties_attribute WHERE object_Id = 39748;
INSERT INTO weenie_properties_attribute_2nd (object_Id, `type`, `init_Level`, `level_From_C_P`, `c_P_Spent`, `current_Level`) SELECT 900500, `type`, `init_Level`, `level_From_C_P`, `c_P_Spent`, `current_Level` FROM weenie_properties_attribute_2nd WHERE object_Id = 39748;
INSERT INTO weenie_properties_bool (object_Id, type, value) VALUES (900500, 30006, 1);   -- AcxExplorationMarker

INSERT INTO landblock_instance (guid, weenie_Class_Id, obj_Cell_Id, origin_X, origin_Y, origin_Z, angles_W, angles_X, angles_Y, angles_Z, is_Link_Child) VALUES
""" + "\n".join(rows) + "\n"
open(os.path.join(out_dir, "10-dungeon-markers.sql"), "w").write(sql)
print(f"{len(ok)} of {len(plan)} dungeons placed ({short} under {MIN_DISTANCE} m left out); skipped: " +
      ", ".join(sorted({d.get('status', '?') for d in plan if d.get('status') != 'ok'})))
