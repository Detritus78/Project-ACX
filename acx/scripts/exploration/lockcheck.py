#!/usr/bin/env python3
# Contract dungeons: what Lockpick (if any) each contract's goal needs from the gem drop.
# Goals: the exploration marker (marker-plan.json) and each kill target's spawn points (placed instances and
# generator positions). Doors: locked doors (weenie Locked) with ResistLockpick are pickable; a locked door with no
# ResistLockpick needs a key; doors a lever/switch opens (instance link from a non-generator) count as open.
# Path check: havencells markergate3 (a locked door blocks only from its front).
# Run: python3 lockcheck.py > lock-report.txt (then rebuild Content/exploration/locks.json from the report). Reads Live's
# world DB over ssh (acx-live) and the dats with ~/Work/ac/tools/havencells (build it in Release first).
import json, subprocess, collections, sys, os, tempfile
D = tempfile.mkdtemp(prefix="acx-lockcheck-")
DB = "docker exec -i acx-live-db-1 sh -c 'exec mysql -B -N -uroot -p\"$MYSQL_ROOT_PASSWORD\" ace_world 2>/dev/null'"
def q(sql):
    out = subprocess.run(["ssh", "-o", "ConnectTimeout=8", "acx-live", DB], input=sql, capture_output=True, text=True).stdout
    return [l.split("\t") for l in out.splitlines() if l]

markers = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Content", "exploration", "markers.json")))
plan = {x["Landblock"]: x for x in json.load(open("/home/jj/acx-data/preview/Pathfinding/marker-plan.json")) if x.get("Status") == "ok"}
lbs = sorted({int(m["landblock"], 16) for m in markers})
inl = ",".join(str(x) for x in lbs)

# generator trees (monsters and items), skipping treasure/contain/shop profiles for monster spawns
gen = collections.defaultdict(list)
for gid, child, wc in q("select object_Id, weenie_Class_Id, where_Create from weenie_properties_generator;"):
    gen[int(gid)].append((int(child), int(wc)))
def tree(w, d=0, acc=None, items=False):
    acc = set() if acc is None else acc
    for c, wc in gen.get(w, []):
        if (wc & 0x78) and not items: continue
        if c not in acc:
            acc.add(c)
            if d < 4: tree(c, d + 1, acc, items)
    return acc
# what each landblock spawns or holds: monsters (generator trees and placed), placed objects
inst = collections.defaultdict(list)
for wcid, lb, cell, x, y, z in q(f"select weenie_Class_Id, landblock, obj_Cell_Id, origin_X, origin_Y, origin_Z from landblock_instance where landblock in ({inl});"):
    inst[int(lb)].append((int(wcid), int(cell), x, y, z))
inside = {lb: set(w for w, *_ in rows) | set().union(*[tree(w, items=True) for w, *_ in rows]) for lb, rows in inst.items()}
# keys: lockcode -> key wcids; what drops or holds each key
keys = collections.defaultdict(set)
for oid, code in q("select object_Id, value from weenie_properties_string where type=13;"):
    keys[code.lower()].add(int(oid))
holders = collections.defaultdict(set)   # key wcid -> objects whose death/inventory/contents give it
for oid, kw, dt in q("select object_Id, weenie_Class_Id, destination_Type from weenie_properties_create_list where (destination_Type & 9) != 0;"):
    holders[int(kw)].add(int(oid))
for gid, kids in gen.items():
    for c, wc in kids: holders[c].add(gid)
def key_inside(lb, code):
    have = inside.get(lb, set())
    return any(k in have or holders[k] & have for k in keys.get(code.lower(), ()))
# doors
doors = collections.defaultdict(list)   # lb -> [(cell, x,y,z, w,qx,qy,qz, kind, resist)]
lever_doors = {int(g) for (g,) in q(f"""select distinct l.parent_GUID from landblock_instance_link l
  join landblock_instance p on p.guid=l.parent_GUID join weenie pw on pw.class_Id=p.weenie_Class_Id
  where pw.type=19 and p.landblock in ({inl});""")}
for guid, lb, cell, x, y, z, w, ax, ay, az, locked, resist, code in q(f"""select li.guid, li.landblock, li.obj_Cell_Id, li.origin_X, li.origin_Y, li.origin_Z, li.angles_W, li.angles_X, li.angles_Y, li.angles_Z,
  (select hex(value) from weenie_properties_bool b where b.object_Id=li.weenie_Class_Id and b.type=3),
  (select value from weenie_properties_int i where i.object_Id=li.weenie_Class_Id and i.type=38),
  (select value from weenie_properties_string k where k.object_Id=li.weenie_Class_Id and k.type=12)
  from landblock_instance li join weenie w on w.class_Id=li.weenie_Class_Id and w.type=19 where li.landblock in ({inl});"""):
    lb = int(lb)
    if locked != "1" or int(guid) in lever_doors: continue
    if code != "NULL" and key_inside(lb, code): continue          # its key drops or lies in this dungeon
    r = int(resist) if resist not in ("NULL",) else 0
    kind = "pick" if 0 < r < 999 else "shut"                      # shut: a quest key, or none at all
    doors[lb].append((int(cell) & 0xFFFF, x, y, z, w, ax, ay, az, kind, r))

# spawn points per (lb, wcid)
want = {(int(m["landblock"], 16), mo["wcid"]) for m in markers for mo in m.get("monsters", [])}
spawns = collections.defaultdict(list)
for lb, rows in inst.items():
  for wcid, cell, x, y, z in rows:
    if cell & 0xFFFF < 0x100: continue
    hits = {wcid} | (tree(wcid) if wcid in gen else set())
    for (l2, t) in want:
        if l2 == lb and t in hits: spawns[(lb, t)].append((x, y, z))

def door_field(ds):
    return ";".join(f"{c:04X}:{x}:{y}:{z}:{w}:{ax}:{ay}:{az}" for c, x, y, z, w, ax, ay, az, k, r in ds) or "-"

# jobs: (dungeon name, goal, lb, entrance, point) x thresholds
jobs, lines = [], []
for m in markers:
    lb = int(m["landblock"], 16); e = m["entrance"]
    ds = doors.get(lb, [])
    picks = sorted({r for *_, k, r in ds if k == "pick"})
    goals = []
    p = plan.get(m["landblock"])
    if p: goals.append(("marker", [(p["X"], p["Y"], p["Z"])]))
    for mo in m.get("monsters", []):
        pts = spawns.get((lb, mo["wcid"]), [])
        if pts: goals.append((f"kill {mo['name']}", pts))
    for goal, pts in goals:
        for pi, (x, y, z) in enumerate(pts):
            for thr in [-1] + picks + [10**9, 2 * 10**9]:   # -1: all shut; 1e9: only quest-key doors shut; 2e9: all open
                locked = [] if thr == 2 * 10**9 else [d for d in ds if d[8] == "shut" or (d[8] == "pick" and d[9] > thr)]
                jobs.append((m["name"], m["landblock"], goal, pi, thr))
                lines.append(f"{m['landblock']} {e['cell'] & 0xFFFF:04X} {x} {y} {z} {door_field(locked)}")
open(f"{D}/lock-in.txt", "w").write("\n".join(lines) + "\n")
dll = "/home/jj/Work/ac/tools/havencells/bin/Release/net10.0/havencells.dll"
out = subprocess.run(["dotnet", dll, "/mnt/games/AC-Data/", "markergate2", f"{D}/lock-in.txt"], capture_output=True, text=True).stdout.splitlines()
assert len(out) == len(jobs), (len(out), len(jobs))
res = collections.defaultdict(dict)   # (name, lb, goal) -> point -> needed threshold (None = never)
for (name, lb, goal, pi, thr), o in zip(jobs, out):
    ok = o.split()[-2] == "open" if "doorways=" in o else None
    cur = res[(name, lb, goal)].setdefault(pi, "unset")
    if ok and cur == "unset": res[(name, lb, goal)][pi] = thr
    if ok is None: res[(name, lb, goal)][pi] = "nocell"
report = []
for (name, lb, goal), pts in res.items():
    vals = list(pts.values())
    if goal == "marker":
        v = vals[0]
    else:   # kill: what reaches at least half the spawn points
        nums = sorted((x if isinstance(x, int) else 10**10) for x in vals if x != "nocell")
        v = nums[(len(nums) - 1) // 2] if nums else "nocell"
    if v == -1: continue
    label = ("Lockpick " + str(v)) if isinstance(v, int) and 0 <= v < 10**9 else ("QUEST KEY" if v == 2 * 10**9 else "OTHER WING" if v in ("unset", 10**10) else str(v))
    report.append((name, lb, goal, label))
for r in sorted(report): print("\t".join(r))
json.dump(report, open(f"{D}/lock-report.json", "w"))
