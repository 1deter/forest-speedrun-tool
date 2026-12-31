import re
lines = g.run("type MeshFilter 6 all max=900", errors_ok=True)[0].lines
mine = [l for l in lines if "player/" not in l]
show(len(lines), len(mine))
for l in mine:
    if re.search(r"skull|head|C1_PROPS|polySurface|stake|effig", l, re.I): show(l[:300])
h = next((re.search(r"#-?\d+", l).group(0) for l in mine if re.search("Head03", l)), None)
if h:
    for up in ("gameObject", "parent.gameObject", "parent.parent.gameObject", "parent.parent.parent.gameObject"):
        out = g.run("get %s Transform.%s" % (h, up), errors_ok=True)[0].lines
        show(up, "|".join(out)[:200])
        k = re.search(r"#-?\d+", " ".join(out))
        if k: b("inspect %s" % k.group(0))
