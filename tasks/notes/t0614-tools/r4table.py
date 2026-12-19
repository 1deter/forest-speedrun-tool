import json, sys, os, glob, statistics as st, random, itertools
R4 = os.path.expandvars(r"%LOCALAPPDATA%\Temp\claude\s\655164671036\scratchpad\r4")
def load(f): return [json.loads(l) for l in open(f, encoding="utf-8")]
def name(f): return os.path.basename(f).split("-", 2)[2].replace(".jsonl", "")
rows = []
for side in ("vanilla", "tool"):
    for f in sorted(glob.glob(os.path.join(R4, side, "*.jsonl"))):
        n = name(f); path = n.split("-")[0]
        if path.startswith(("P6", "P8")): continue
        recs = load(f); h = recs[0]
        ev = [r for r in recs if r["type"] == "event" and r["what"] == "scene_loaded" and "ForestMain" in (r["detail"] or "") and r["game_time"] <= h["game_time"]]
        if not ev: continue
        g0 = ev[-1]["game_time"]
        lights = [r for r in recs if r["type"] == "light"]; hv = [r for r in recs if r["type"] == "heavy"]
        if len(lights) < 6 or not hv: continue
        bt = hv[0]["census"]["by_type"]
        g = lambda k: sum(v for x, v in bt.items() if x.split(".")[-1] == k)
        rows.append(dict(side=side, path=path, load=h["load_index"], a=h["game_time"] - g0, can4=lights[4]["enemies"]["cannibals"],
                         final=lights[10]["enemies"]["cannibals"], hit=g("mutantHitReceiver"), afs=g("AfsDisplacementRenderer"), go=hv[0]["census"]["gameobjects"], load_s=h["load_s"]))
def perm_p(a, b, rounds=20000, seed=1):
    rnd = random.Random(seed); obs = abs(st.mean(a) - st.mean(b)); pool = a + b; hit = 0
    for _ in range(rounds):
        rnd.shuffle(pool)
        if abs(st.mean(pool[:len(a)]) - st.mean(pool[len(a):])) >= obs - 1e-12: hit += 1
    return hit / rounds
def grp(rs, label):
    print("%-34s n %3d  anchor tsl %.3f (%.3f-%.3f)  can@+4 %.2f  final %.2f  hitRecv@+5 %.2f  afs %.2f  GO %.0f  load_s %.2f" % (label, len(rs), st.mean(r["a"] for r in rs), min(r["a"] for r in rs), max(r["a"] for r in rs),
          st.mean(r["can4"] for r in rs), st.mean(r["final"] for r in rs), st.mean(r["hit"] for r in rs), st.mean(r["afs"] for r in rs), st.mean(r["go"] for r in rs), st.mean(r["load_s"] for r in rs)))
for side in ("vanilla", "tool"):
    for ld in (1, 2):
        grp([r for r in rows if r["side"] == side and r["load"] == ld], "%s load %d (all paths)" % (side, ld))
    for p in ("P1", "P2", "P4", "P5"):
        rs = [r for r in rows if r["side"] == side and r["path"] == p]
        if rs: grp(rs, "  %s %s" % (side, p))
v1 = [r for r in rows if r["side"] == "vanilla" and r["load"] == 1]; v2 = [r for r in rows if r["side"] == "vanilla" and r["load"] == 2]
t1 = [r for r in rows if r["side"] == "tool" and r["load"] == 1]; t2 = [r for r in rows if r["side"] == "tool" and r["load"] == 2]
for k in ("can4", "hit", "afs", "go", "final"):
    print(k, "V1 vs V2 p %.4f" % perm_p([r[k] for r in v1], [r[k] for r in v2]), "| T1 vs T2 p %.4f" % perm_p([r[k] for r in t1], [r[k] for r in t2]),
          "| T2 vs V2 p %.4f" % perm_p([r[k] for r in t2], [r[k] for r in v2]), "| T(all) vs V1 p %.4f" % perm_p([r[k] for r in t1 + t2], [r[k] for r in v1]))
print("bins by anchor tsl (both sides):")
bins = [(1.22, 1.26), (1.26, 1.30), (1.30, 1.345), (1.345, 1.5)]
for lo, hi in bins:
    rs = [r for r in rows if lo <= r["a"] < hi]
    if rs: print("  anchor %.3f-%.3f: n %d (V %d, T %d) can@+4 %.2f hitRecv %.2f afs %.2f GO %.0f" % (lo, hi, len(rs), sum(r["side"] == "vanilla" for r in rs), sum(r["side"] == "tool" for r in rs), st.mean(r["can4"] for r in rs), st.mean(r["hit"] for r in rs), st.mean(r["afs"] for r in rs), st.mean(r["go"] for r in rs)))
# vanilla alone: correlation
import math
def corr(x, y):
    mx, my = st.mean(x), st.mean(y); sx = math.sqrt(sum((a - mx) ** 2 for a in x)); sy = math.sqrt(sum((b - my) ** 2 for b in y))
    return sum((a - mx) * (b - my) for a, b in zip(x, y)) / (sx * sy)
vs = [r for r in rows if r["side"] == "vanilla"]
print("vanilla alone (n %d): r(anchor, can@+4) %.2f  r(anchor, hitRecv) %.2f  r(anchor, GO) %.2f" % (len(vs), corr([r["a"] for r in vs], [r["can4"] for r in vs]), corr([r["a"] for r in vs], [r["hit"] for r in vs]), corr([r["a"] for r in vs], [r["go"] for r in vs])))
print("GO vs hit corr all: %.2f" % corr([r["hit"] for r in rows], [r["go"] for r in rows]))
