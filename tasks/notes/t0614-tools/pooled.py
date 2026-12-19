import json, sys, os, glob, statistics as st, random
OUT = os.path.expandvars(r"%LOCALAPPDATA%\ForestOverlay\parity-t0614")
def sample(f):
    recs = [json.loads(l) for l in open(f, encoding="utf-8")]; h = recs[0]
    lights = [r for r in recs if r["type"] == "light"]; hv = [r for r in recs if r["type"] == "heavy"]
    if not hv: return None
    bt = hv[0]["census"]["by_type"]; g = lambda k: sum(v for x, v in bt.items() if x.split(".")[-1] == k)
    l4 = next((r for r in lights if abs(r["since_load"] - 4) < 0.3), None)
    steam = None
    for r in recs:
        if r["type"] == "statics" and r.get("asm") == "Assembly-CSharp-firstpass":
            steam = r["values"].get("Steamworks.SteamAPI", {}).get("_initialized"); break
    return dict(load=h["load_index"], can4=l4["enemies"]["cannibals"], hit=g("mutantHitReceiver"), afs=g("AfsDisplacementRenderer"), arrow=g("arrowStickToTarget"),
                blood=g("mutantSyncBlood"), go=hv[0]["census"]["gameobjects"], mono=hv[0]["census"]["monobehaviours"], n=g("mutantAI"), steam=steam,
                fps=1000.0 / st.mean(r["frames"]["mean_ms"] for r in lights[1:4]), load_s=h["load_s"])
data = {}
for c in ("a133", "fgl", "a1245"):
    for side in ("vanilla", "tool"):
        for f in sorted(glob.glob(os.path.join(OUT, c, side, "*.jsonl"))):
            s = sample(f)
            if s: data.setdefault((c, s["load"], side), []).append(s)
def blocked(keys, k, rounds=20000, seed=7):
    rnd = random.Random(seed)
    blocks = [([s[k] for s in data[(c, l, "vanilla")]], [s[k] for s in data[(c, l, "tool")]]) for c, l in keys]
    stat = lambda bl: st.mean(st.mean(t) - st.mean(v) for v, t in bl)
    obs = stat(blocks); hit = 0
    for _ in range(rounds):
        sh = []
        for v, t in blocks:
            pool = v + t; rnd.shuffle(pool); sh.append((pool[:len(v)], pool[len(v):]))
        if abs(stat(sh)) >= abs(obs) - 1e-12: hit += 1
    # bootstrap CI
    bs = []
    for _ in range(4000):
        bs.append(stat([([rnd.choice(v) for _ in v], [rnd.choice(t) for _ in t]) for v, t in blocks]))
    bs.sort()
    vm = st.mean(st.mean(v) for v, t in blocks)
    return obs, hit / rounds, bs[int(0.05 * len(bs))], bs[int(0.95 * len(bs))], vm
anch = [("a133", 1), ("a133", 2), ("a1245", 1), ("a1245", 2)]
print("steam", {k: set(s["steam"] for s in v) for k, v in data.items() if k[1] == 2})
print("fps  ", {k: round(st.mean(s["fps"] for s in v)) for k, v in data.items()})
print("load_s", {k: round(st.mean(s["load_s"] for s in v), 2) for k, v in data.items()})
for k in ("can4", "hit", "afs", "arrow", "blood", "go", "n"):
    o, p, lo, hi, vm = blocked(anch, k)
    o2, p2, lo2, hi2, vm2 = blocked([("fgl", 2)], k)
    o1, p1, lo1, hi1, vm1 = blocked([("fgl", 1)], k)
    print("%-6s anchored (4 blocks, n 32/32): T-V %+.3f p %.4f CI90 [%+.2f, %+.2f] V mean %.2f (10%% = %.2f) | default L2: T-V %+.3f p %.4f | default L1: T-V %+.3f p %.4f" % (k, o, p, lo, hi, vm, 0.1 * vm, o2, p2, o1, p1))
# vanilla alone: anchor 1.245 vs 1.33
def two(a, b, rounds=20000, seed=3):
    rnd = random.Random(seed); obs = abs(st.mean(a) - st.mean(b)); pool = a + b; hit = 0
    for _ in range(rounds):
        rnd.shuffle(pool)
        if abs(st.mean(pool[:len(a)]) - st.mean(pool[len(a):])) >= obs - 1e-12: hit += 1
    return hit / rounds
for side in ("vanilla", "tool"):
    for k in ("can4", "hit", "afs", "arrow", "blood", "go"):
        a = [s[k] for l in (1, 2) for s in data[("a1245", l, side)]]; b = [s[k] for l in (1, 2) for s in data[("a133", l, side)]]
        print("%s alone, anchor 1.245 vs 1.33 (n 16/16): %-5s %.2f vs %.2f p %.4f" % (side, k, st.mean(a), st.mean(b), two(a, b)))
for c in ("a133", "a1245", "fgl"):
    for l in (1, 2):
        print(c, l, "arrow V", sorted(s["arrow"] for s in data[(c, l, "vanilla")]), "T", sorted(s["arrow"] for s in data[(c, l, "tool")]), "| n V", sorted(s["n"] for s in data[(c, l, "vanilla")]), "T", sorted(s["n"] for s in data[(c, l, "tool")]))
