import json as js_
F1=js_.load(open("C:/ForestCopies/s26-f1.json")); A=js_.load(open(str(r.folder/"e2e-s26-water.json")))["at"] if (r.folder/"e2e-s26-water.json").exists() else {}
show("moments",len(A)); show([l[:90] for l in g.run("members Fish")[0].lines if "ender" in l or "esh" in l or "arp" in l or "od" in l][:10])
mk=S.show(r,"e2e-s26-water"); S.view(r,"FirstPerson")
def cop():
    o=[]
    for l in g.run("find ForestOverlay_Actor_animal",errors_ok=True)[0].lines:
        h=re.match(r"\s*(#-?\d+)",l)
        if h and "[inactive]" not in l: o.append((h.group(1),re.search(r"animal:([\w ]+)",l).group(1),S.PLACE.search(l).groups() if S.PLACE.search(l) else None))
    return o
W1={}
for n in A:
    g.run(*S.stand(r,A[n]["t"])); g.run("wait 0.3"); r.shot("w1-"+n); W1[n]=cop(); show(n,round(A[n]["t"],2),W1[n])
h=W1["fishes"][0][0]; show([l[:130] for l in g.run("inspect %s"%h)[0].lines][:40])
