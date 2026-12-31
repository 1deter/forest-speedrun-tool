root=keep()["p4r"]; q=g.run("inspect %s"%root)[0]; i=[re.match(r"\s*(#-?\d+)",l).group(1) for l in q.lines if re.search(r"#-?\d+ Interior",l)][0]
for l in g.run("inspect %s"%i)[0].lines:
    z=re.match(r"\s*(#-?\d+) (WearClothing|Pants)",l)
    if z:
        show(l.strip()[:120])
        for k in g.run("inspect %s"%z.group(1))[0].lines[1:]: show("    ",k.strip()[:120])
show([l.strip()[:140] for l in g.run("help",errors_ok=True)[0].lines if re.search(r"press|hold",l)][:5])
