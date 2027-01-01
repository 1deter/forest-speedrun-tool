# T-2857 step 1 (and 3 with it): a lit fire broken, RecordBuildings off ("bare"), then on ("full")
F=r.shared("33_fires_food"); A=F.A
def fire(sid,on):
    BB.clean(r); r.set("runtimer","_recordBuildings",on)
    acts=[(1.5,lambda r,out:g.run(*BB.look_at(*A)),None),(0,("wait 0.5",),"burns"),(0,lambda r,out:(out.__setitem__("b",BB.smash(r,*A)),g.run("wait 0.2")),"b0"),(0,("wait 0.3",),"b1"),(0,("wait 0.7",),"b2"),(0,("wait 8",),"gone")]
    try: out=S.film(r,sid,acts,state={"hands":True,"prepare":F.before("Fire")})
    finally: r.set("runtimer","_recordBuildings","true")
    show(sid,"broken",out.get("b"),[(n,round(a["t"],2)) for n,a in out["at"].items()]); mk=S.show(r,sid)
    S.beside(r,out,("burns","b0","b1","b2","gone"),"the fire breaks",tag=sid[-4:]); S.over(r,mk); show(errs(mk))
r.step="1a"; fire("e2e-547-bare","false")
r.step="1b"; fire("e2e-547-full","true")
