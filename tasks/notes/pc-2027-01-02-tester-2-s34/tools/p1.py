# T-2893 step 1: carried for 60 s, placed, 5 s, finished, 2 s, end; step 4's readings while it stands unfinished
b.clean(r); MK=r.mark()
def wall1(r_,o): o["wall"]=up("WallDefensive",660.0,-712.0,half=3); g.run(P_("Stand",660,-716.5,0),"wait 1",*S.tilt(5)); o["t0"]=things()
def carry(r_,o):
    g.run(P_("Make",WDR),"wait 1"); spent(); z=time.time()
    while time.time()-z<56:
        g.run("axis Horizontal 1 1","wait 1.3","axis Horizontal -1 1","wait 1.3","axis Vertical -1 0.6","wait 1","axis Vertical 1 0.6","wait 1",timeout=30)
    g.run(P_("Stand",660,-716.5,0),"wait 1",*S.tilt(5)); o["t1"]=things(); o["sp1"]=spent()
def place(r_,o): o["p"]=ln("press Build 3","wait 1.2"); o["t2"]=things(); o["sp2"]=spent(); o["g"]=len(ghosts())
def script(r_,o):
    l=[q.split()[0] for q in [v.strip() for v in g.run("find Ghost_Ex_WallDefensiveChunkReinforcement",errors_ok=True)[0].lines] if q.startswith("#-")]; o["bp"]=l
    o["f"]=[v.strip()[:150] for h in l[:1] for v in g.run("fields %s WallDefensiveChunkReinforcement"%h,errors_ok=True)[0].lines][:60]
    g.run("wait 3")
def fin(r_,o): o["b"]=ln(P_("Build",660,-712,4),"wait 1.2"); o["t3"]=things(); o["sp3"]=spent()
A1="e2e-s34-wall%s"%time.strftime("%M%S")
OA=S.film(r,A1,[(1.2,wall1,None),(0,SN("bare",660,-712,5),None),(0,carry,None),(0,SN("carried",660,-712,5),None),(0,place,None),(0,SN("blue",660,-712,5),None),(0,script,None),(0,SN("blue5",660,-712,5),None),(0,fin,None),(0,SN("sticks",660,-712,5),None),(0,("wait 1",),"end")],state={"hands":True})
for k in ("wall","t0","t1","sp1","p","t2","sp2","g","bp","f","b","t3","sp3"): show(k,OA.get(k))
show({k:round(v["t"],2) for k,v in OA["lists"].items()}); show(OA["said"][:4],errs(MK)[:6])
