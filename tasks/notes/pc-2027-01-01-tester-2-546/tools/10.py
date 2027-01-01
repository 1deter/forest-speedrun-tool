def cave(r,out): g.run("tp 1283.92 -70.59 612.88","wait 6"); show("run in",feet())
def back(r,out): g.run("wait 3","tp 1047 51.3 522.6 270","wait 3")
def before(r,out): g.run("tp 650 95.25 -693 270","wait 2")
m=r.mark(); out=s.film(r,"e2e-t545-c",[(1.5,before,"before"),(0.5,cave,"cave"),(1,back,"back"),(0,("wait 1",),"end")]); show({k:round(v["t"],2) for k,v in out["at"].items()}); show(errs(m))
