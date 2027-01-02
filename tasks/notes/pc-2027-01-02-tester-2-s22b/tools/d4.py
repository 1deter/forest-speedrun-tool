# the same in the replay: pictures, and when the copies' flames end by the replay's clock
mk=S.show(r,"e2e-s22-fire3"); S.view(r,"FirstPerson")
def flames():
    """{copy's name line: [its flame objects]}"""
    o={}
    for l in g.run("find Fire 200 max=300",errors_ok=True)[0].lines:
        if "ForestOverlay_Actor" in l and "[inactive]" not in l: o.setdefault(l.split("/")[0].strip()[-45:],[]).append(l.strip()[:150])
    return o
for tag in ("one","two"):
    S.played(r,ob["at"][tag+"-burn"]["t"],1.5); r.shot("fr-"+tag); show(tag,flames())
g.run(*S.stand(r,1.0)); show("before any fire",flames()); g.run(*S.stand(r,ob["at"]["one-burn"]["t"])); r.shot("fr-jump"); show("paused jump into it",{k:len(v) for k,v in flames().items()}); pr=[]
for n,q in (("run-one-burn","a"),("fr-one","b"),("fr-jump","c"),("run-two-burn","d"),("fr-two","e")): small(n,"q"+q,(int(W_*.25),int(H_*.25),int(W_*.75),int(H_*.85)),460); Image.open("C:/ForestCopies/s22-q%s.jpg"%q).save(r.folder/("q"+q+".jpg")); pr.append("q"+q)
sheet("fire",pr,3); Image.open(r.folder/"fire.jpg").save("C:/ForestCopies/s22-fire.jpg")
