import json, os, glob, statistics as st
OUT = os.path.expandvars(r"%LOCALAPPDATA%\ForestOverlay\parity-t0614")
rows = {}
for c in ("a133", "fgl", "a1245"):
    for side in ("vanilla", "tool"):
        for f in sorted(glob.glob(os.path.join(OUT, c, side, "*.jsonl"))):
            recs = [json.loads(l) for l in open(f, encoding="utf-8")]; h = recs[0]
            ev = [r for r in recs if r["type"] == "event"]
            pre = [r for r in ev if r["t"] <= h["t"]]
            fm = [r for r in pre if r["what"] == "scene_loaded" and "ForestMain" in r["detail"]][-1]
            gr = [r for r in pre if r["what"] == "scene_loaded" and "MainSceneGreebles" in r["detail"]][-1]
            ws = [r for r in pre if r["what"] == "scene_loaded" and "WorldStorySpots" in r["detail"]][-1]
            sp = []
            for r in ev:
                if r["what"] == "spawn":
                    d = dict(p.split("=") for p in r["detail"].split()); sp.append((r["tsl"], int(d["cannibals"]), int(d["skinny_spawns"]), int(d["world_spawns"]), r["frame"]))
            f1 = lambda pred: next((s for s in sp if pred(s)), None)
            s1, s6, w7 = f1(lambda s: s[2] >= 1), f1(lambda s: s[2] >= 6), f1(lambda s: s[3] >= 7)
            lastcan = max((s for s in sp), key=lambda s: (s[1], -s[0]))
            firstfull = next(s for s in sp if s[1] == lastcan[1])
            rows.setdefault((side, h["load_index"]), []).append(dict(
                fgl=h["tsl"], gr=gr["tsl"], ws=ws["tsl"], real_fm_fgl=h["t"] - fm["t"], real_gr=gr["t"] - fm["t"], frames=h["frame"] - fm["frame"],
                s1=s1[0], s6=s6[0], w7=w7[0] if w7 else None, canfull=firstfull[0], final=lastcan[1], sframes=s6[4] - s1[4], gap=(s6[0] - s1[0]) / 5))
def mr(xs, f="%.3f"):
    xs = [x for x in xs if x is not None]
    return (f + " (" + f + "-" + f + ")") % (st.mean(xs), min(xs), max(xs)) + (" n%d" % len(xs))
for k in sorted(rows):
    rs = rows[k]
    print(k, "n", len(rs))
    print("   load: greebles scene tsl", mr(r["gr"] for r in rs), "| FGL tsl", mr(r["fgl"] for r in rs), "| real s level->FGL", mr((r["real_fm_fgl"] for r in rs), "%.2f"), "| real s level->greebles", mr((r["real_gr"] for r in rs), "%.2f"), "| frames", mr((r["frames"] for r in rs), "%.0f"))
    print("   spawn: first spawner", mr(r["s1"] for r in rs), "| sixth", mr(r["s6"] for r in rs), "| 7th world spawn", mr(r["w7"] for r in rs), "| last cannibal", mr(r["canfull"] for r in rs), "| gap/spawner", mr(r["gap"] for r in rs), "| frames 1st->6th", mr((r["sframes"] for r in rs), "%.0f"), "| final", mr((r["final"] for r in rs), "%.2f"))
