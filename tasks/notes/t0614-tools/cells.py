import json, sys, os, glob, statistics as st, random
OUT = os.path.expandvars(r"%LOCALAPPDATA%\ForestOverlay\parity-t0614")
def load(f): return [json.loads(l) for l in open(f, encoding="utf-8")]
def perm_p(a, b, rounds=20000, seed=1):
    if len(a) < 2 or len(b) < 2: return float("nan")
    rnd = random.Random(seed); obs = abs(st.mean(a) - st.mean(b)); pool = list(a) + list(b); hit = 0
    for _ in range(rounds):
        rnd.shuffle(pool)
        if abs(st.mean(pool[:len(a)]) - st.mean(pool[len(a):])) >= obs - 1e-12: hit += 1
    return hit / rounds
def sample(f):
    recs = load(f); h = recs[0]
    lights = [r for r in recs if r["type"] == "light"]; hv = [r for r in recs if r["type"] == "heavy"]
    sp = []
    for r in recs:
        if r["type"] == "event" and r["what"] == "spawn":
            d = dict(p.split("=") for p in r["detail"].split())
            if int(d["cannibals"]) >= 0: sp.append((r["tsl"], int(d["cannibals"]), int(d["skinny_spawns"]), r["frame"]))
    def can_at(t):
        v = [s[1] for s in sp if s[0] <= t]
        return v[-1] if v else None
    def first(pred):
        return next((s[0] for s in sp if pred(s)), None)
    o = dict(file=os.path.basename(f), side=h["side"], path=h["path"], load=h["load_index"], anchor=h.get("anchor_tsl"), fgl=h["tsl"], load_s=h["load_s"],
             spawner1=first(lambda s: s[2] >= 1), spawner6=first(lambda s: s[2] >= 6), can1=first(lambda s: s[1] >= 1), full=sp[-1][0] if sp else None, final=sp[-1][1] if sp else None,
             fr_spawn=(next((s[3] for s in sp if s[2] >= 6), 0) - next((s[3] for s in sp if s[2] >= 1), 0)),
             can_at=can_at)
    l4 = next((r for r in lights if abs(r["since_load"] - 4) < 0.3), None)
    o["l4"] = l4["enemies"]["cannibals"] if l4 else None; o["l4tsl"] = l4["tsl"] if l4 else None
    if hv:
        bt = hv[0]["census"]["by_type"]; g = lambda k: sum(v for x, v in bt.items() if x.split(".")[-1] == k)
        o.update(hit=g("mutantHitReceiver"), coll=g("mutantCollisionDetect"), snd=g("mutantSoundDetect"), tgt=g("mutantTargetSwitching"), afs=g("AfsDisplacementRenderer"), go=hv[0]["census"]["gameobjects"], htsl=hv[0]["tsl"], hsl=hv[0]["since_load"], screen=hv[0]["engine"]["screen"], cann=g("mutantAI"))
    # frames a game second in the spawn window
    o["old4"] = can_at(h["tsl"] + 4.0)   # what the FinishGameLoad anchor's light@4 would read
    return o
def m(xs, fmt="%.3f"):
    xs = [x for x in xs if x is not None]
    return (fmt % st.mean(xs)) if xs else "-"
def rng(xs):
    xs = [x for x in xs if x is not None]
    return "%.3f-%.3f" % (min(xs), max(xs)) if xs else "-"
cells = sys.argv[1:] or ["a133", "fgl", "a1245"]
data = {}
for c in cells:
    for side in ("vanilla", "tool"):
        ss = [sample(f) for f in sorted(glob.glob(os.path.join(OUT, c, side, "*.jsonl")))]
        for ld in (1, 2):
            rs = [s for s in ss if s["load"] == ld and "hit" in s]
            data[(c, side, ld)] = rs
            if not rs: continue
            print("%-6s %-7s L%d n %2d | FGL tsl %s (%s) | spawner1 %s spawner6 %s can1 %s full %s | light@4 tsl %s can %s | heavy tsl %s hitRecv %s afs %s GO %s | final %s | old-anchor can@4 %s | screen %s" % (
                c, side, ld, len(rs), m(s["fgl"] for s in rs), rng(s["fgl"] for s in rs), m(s["spawner1"] for s in rs), m(s["spawner6"] for s in rs), m(s["can1"] for s in rs), m(s["full"] for s in rs),
                m(s["l4tsl"] for s in rs), m((s["l4"] for s in rs), "%.2f"), m(s["htsl"] for s in rs), m((s["hit"] for s in rs), "%.2f"), m((s["afs"] for s in rs), "%.2f"), m((s["go"] for s in rs), "%.0f"), m((s["final"] for s in rs), "%.2f"), m((s["old4"] for s in rs), "%.2f"), rs[0]["screen"]))
print()
for c in cells:
    for ld in (1, 2):
        v, t = data.get((c, "vanilla", ld)) or [], data.get((c, "tool", ld)) or []
        if not v or not t: continue
        line = "%-6s L%d T vs V (n %d / %d):" % (c, ld, len(t), len(v))
        for k in ("fgl", "spawner1", "spawner6", "can1", "l4", "hit", "afs", "go", "old4", "final"):
            a = [s[k] for s in v if s.get(k) is not None]; b = [s[k] for s in t if s.get(k) is not None]
            if a and b: line += "  %s V %.3f T %.3f p %.4f" % (k, st.mean(a), st.mean(b), perm_p(a, b))
        print(line)
if "--raw" in sys.argv:
    pass
