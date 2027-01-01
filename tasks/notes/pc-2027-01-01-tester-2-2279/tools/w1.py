SA="e2e-t2278-awake"; AT=(545.0,55.0,-13.0); WS=[(566,57,-15),(563,57,3),(549,57,13),(556,57,-34)]
g.run("release all"); f.move(g) if f.holding(g) else None
R_={m_.group(2):m_.group(1) for l in g.run("type mutantFollowerFunctions all max=40")[0].lines if "inactive" not in l for m_ in [re.match(r"\s*(#-?\d+)\s+(\S+)",l)] if m_}
aw=[e for e in enemies(5000) if e[1] in R_ and e2e.dist(e[2],AT)>90 and "creepy" not in e[1]][:4]; show("to come",[(e[1],[round(c) for c in e[2]]) for e in aw]); 
REC=[]; run0=g.run
def rec(*a,**k): x_=run0(*a,**k); REC.append(x_); return x_
TL=[l for e in aw for l in ("get %s Transform.eulerAngles"%e[0],"get %s Transform.position"%e[0])]
def prep(r):
    run0("tp 545 56 -13 90","wait 1.5",*S.tilt(5),"wait 0.5"); run0(*["set %s Transform.position %.1f,%.1f,%.1f"%((R_[e[1]],)+q) for e,q in zip(aw,WS)],"wait 2",errors_ok=True); show("here",quick(enemies(60))); pic("w-before"); return ["tp 545 55 -13 90"]+TL
g.run=rec
try: C5.make_state(r,SA,AT,prepare=prep,narrow=True)
finally: g.run=run0
for q in REC:
    i=[k for k,z in enumerate(q) if z.cmd in TL]
    if i: show("frame of the capture",[(aw[j][1],[round(v,1) for v in nums(q[i[2*j]])],[round(v,1) for v in nums(q[i[2*j+1]])]) for j in range(len(aw))])
d=(e2e.CONFIG/"savestates"/"segments"/(SA+".fosave")).read_bytes().decode("utf-8","replace").split("\n")[:40]
ens=[l for l in d if l.startswith("enemies")][0][10:].split(";"); tu=[l for l in d if l.startswith("turns")][0]; show(tu)
for i,e in enumerate(ens):
    p_=[float(v) for v in e.split("@")[1].split("/")[0].split(",")]
    if e2e.dist(p_,AT)<60: show("file",i,e,re.findall(r"[=;]\s*%d=([-\d.]+)"%i,tu))
pic("w-captured")
