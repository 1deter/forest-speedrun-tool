# the goose far off that the replay lacks: each goose's distance in the run, which have a copy
def act8(r,out):
    at,eye,o=gees(); out["o"]=[(round(v[0],1),tuple(round(c,1) for c in v[1])) for v in o]; S.moment(r,out,"g")
    at,eye,o=gees(); out["o2"]=[(round(v[0],1),tuple(round(c,1) for c in v[1])) for v in o]
o8=S.film(r,"e2e-s22-goose8",[(3.0,act8,None),(0,("wait 0.5",),"end")],state={"hands":True},at=(642,61.2,402.7)); mk=S.show(r,"e2e-s22-goose8"); S.view(r,"FirstPerson"); g.run(*S.stand(r,o8["at"]["g"]["t"]))
cp=[]
for l in g.run("find gooseGo 400 max=80",errors_ok=True)[0].lines:
    if "ForestOverlay_Actor" in l and "gooseGo(Clone)" in l and "[inactive]" not in l:
        h_=re.search(r"#-?\d+",l).group(0); a=S.PLACE.search(l); cp.append(tuple(float(v) for v in a.groups()))
import math
for a_,b_ in zip(o8["o"],o8["o2"]): print(a_[0],a_[1],"moved to",b_[1],"nearest copy",round(min([math.dist(a_[1],c) for c in cp] or [99]),1))
print("copies",len(cp)); x.leave(r); show(errs(mk)[:2])
