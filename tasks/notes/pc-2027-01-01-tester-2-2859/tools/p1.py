g.run("tab close","release all"); f.move(g) if f.holding(g) else None
g.run("tp 456.7 77.2 109.6 270","wait 6")
SIDP="e2e-2859-sap"
def armed(r,out): time.sleep(3); bends("before the run")
def walk(r,out): g.run("axis Vertical 1 0.9","wait 1.0","release all")
def stood(r,out): g.run("wait 1.5"); S.moment(r,out,"stood"); out["fps"]=fps(); out["b"]=bends("run, standing"); g.run("wait 1")
out=S.film(r,SIDP,[(0.6,walk,"walked"),(0,stood,None)],at=AT,armed=armed)
show({k:(round(v["t"],2),v["camera"]) for k,v in out["at"].items()},out["fps"]); pic("p-dummy")
