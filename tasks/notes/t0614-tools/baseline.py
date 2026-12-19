import hashlib, os, sys, json
G = r"C:\Program Files (x86)\Steam\steamapps\common\The Forest"
SAVES = os.path.join(os.path.expanduser("~"), "AppData", "LocalLow", "SKS", "TheForest")
def sha(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""): h.update(b)
    return h.hexdigest()
def tree(base):
    out = {}
    for d, _dirs, files in os.walk(base):
        for n in files:
            p = os.path.join(d, n)
            try: out[os.path.relpath(p, base).replace("\\", "/")] = [os.path.getsize(p), sha(p)]
            except OSError as e: out[os.path.relpath(p, base)] = ["err", str(e)]
    return out
snap = {"config": tree(os.path.join(G, "BepInEx", "config")), "plugins": tree(os.path.join(G, "BepInEx", "plugins")),
        "patchers": tree(os.path.join(G, "BepInEx", "patchers")), "saves": tree(SAVES),
        "root": sorted(os.listdir(G)), "bepinex": sorted(os.listdir(os.path.join(G, "BepInEx")))}
out = sys.argv[1]
if len(sys.argv) > 2:
    old = json.load(open(sys.argv[2]))
    for k in ("config", "plugins", "patchers", "saves"):
        a, b = old[k], snap[k]
        gone = sorted(set(a) - set(b)); new = sorted(set(b) - set(a)); chg = sorted(x for x in a if x in b and a[x] != b[x])
        print(k, "files", len(a), "->", len(b), "gone", len(gone), "new", len(new), "changed", len(chg))
        for x in gone[:40]: print("   gone", x)
        for x in new[:40]: print("   new ", x)
        for x in chg[:40]: print("   chg ", x)
    for k in ("root", "bepinex"):
        print(k, "new", sorted(set(snap[k]) - set(old[k])), "gone", sorted(set(old[k]) - set(snap[k])))
json.dump(snap, open(out, "w"))
print({k: len(v) for k, v in snap.items()})
