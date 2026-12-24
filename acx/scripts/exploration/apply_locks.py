#!/usr/bin/env python3
# Applies Content/exploration/locks.json to a markers.json dungeon list (generate.py calls apply(); run alone, it updates
# Content/exploration/markers.json in place): a goal behind pickable locks gets "lockpick": N (the dungeon's for its
# marker, a monster's for its kill contract); a marker only a quest key reaches gets "noExplore": true; kill targets
# behind a quest key or in another wing are taken off the list.
import json, os

HERE = os.path.dirname(os.path.abspath(__file__))
CONTENT = os.path.join(HERE, "..", "..", "Content", "exploration")


def apply(dungeons, locks_path=os.path.join(CONTENT, "locks.json")):
    locks = json.load(open(locks_path))["dungeons"]
    for d in dungeons:
        d.pop("lockpick", None); d.pop("noExplore", None)
        for m in d.get("monsters", []):
            m.pop("lockpick", None)
        e = locks.get(d["landblock"].upper())
        if not e:
            continue
        need = e.get("marker")
        if isinstance(need, int):
            d["lockpick"] = need
        elif need is not None:
            d["noExplore"] = True
        kept = []
        for m in d.get("monsters", []):
            mneed = e.get("monsters", {}).get(str(m["wcid"]), {}).get("need")
            if isinstance(mneed, int):
                m["lockpick"] = mneed
            elif mneed is not None:
                continue
            kept.append(m)
        d["monsters"] = kept
    return dungeons


if __name__ == "__main__":
    path = os.path.join(CONTENT, "markers.json")
    dungeons = apply(json.load(open(path)))
    json.dump(dungeons, open(path, "w"), indent=1)
    print(f"{sum(1 for d in dungeons if 'lockpick' in d)} markers need Lockpick, {sum(1 for d in dungeons if d.get('noExplore'))} markers behind a quest key, "
          f"{sum(1 for d in dungeons for m in d['monsters'] if 'lockpick' in m)} kill targets need Lockpick")
