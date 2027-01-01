own(); g.run("tab close","set static:Cheats GodMode true","tp 456.7 77.2 109.6 270","wait 4",errors_ok=True)
SIDP="e2e-2859-sap"
def walk(r,out): g.run("axis Vertical 1 0.9","wait 1.0","release all")
def stood(r,out): g.run("wait 1.5"); S.moment(r,out,"stood"); bends("sapling, run"); pic("sap-run"); g.run("wait 1")
out=S.film(r,SIDP,[(0.6,walk,"walked"),(0,stood,None)],at=AT); show({k:round(v["t"],2) for k,v in out["at"].items()})
