from br import *
r=G.run("type HomeIcon 5000 max=40",errors_ok=True)[0]
for l in r.lines[:40]:
    m=re.search(r"#-?\d+",l)
    if not m: continue
    q=G.run(*["get %s HomeIcon.%s"%(m.group(0),k) for k in("_color","_type","CurrentColor","enabled")],"get %s Transform.position"%m.group(0),errors_ok=True); print(l.strip()[:90],[(b.lines or [b.error])[0].split(" = ")[-1][:44] for b in q])
