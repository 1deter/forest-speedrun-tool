def pl(h): return [float(v) for v in S.PLACE.search("\n".join(g.run("get %s Transform.position"%h)[0].lines)).groups()]
def yaw(p,q): return math.degrees(math.atan2(q[0]-p[0],q[2]-p[2]))%360
def look(p,q,pitch=None,w=0.3):
    d=math.hypot(q[0]-p[0],q[2]-p[2]); pt=math.degrees(math.atan2(p[1]+.7-q[1],d)) if pitch is None else pitch; g.run("tp %.2f %.2f %.2f %.0f"%(p[0],p[1],p[2],yaw(p,q)),*S.tilt(pt),"wait %g"%w)
def val(h,f): a=g.run("get %s %s"%(h,f),errors_ok=True)[0]; return a.error[:60] if a.error else " ".join(a.lines).split("=",1)[-1].strip()[:60]
# T-2891 step 3, begun at the lake 1100 m from the save's base: its nine, one of them (30 m off) broken
MIDB=(645,95.1,-703); DR={}
def drawn(tag,x,z,rad=5):
    f=str(r.folder/("dr-%s.txt"%tag)).replace("\\","/"); a=g.run(P_("Drawn",x,z,rad,f),errors_ok=True)[0]
    L_=[l.split("|") for l in open(f,encoding="utf-8",errors="replace") if l.count("|")>6]; c={}
    for l in L_:
        if l[0]=="mesh" and re.search("Log|default|Stick|Wall|Rope",l[1]): c[l[1]]=c.get(l[1],0)+1
    DR[tag]=c; return c
def base2(r_,out):
    q=lambda: [S.value(a) for a in g.run("get %s Things.Count"%SWW,"get %s _knownReach"%SWW,"get %s _met"%SWW)]
    B3["far"]=(me(),q()); g.run("tp %g %g %g 90"%MIDB,"wait 4"); B3["there"]=(me(),q()); B3["things"]=things()
    gate=[t for t in B3["things"] if "DefensiveGate" in t[0]][0]; h=re.search(r"#-?\d+",gate[0]).group(0); gx,gz=674.4,-697.0
    look(me(),(gx,94,gz)); S.moment(r,out,"g0"); drawn("run0",gx,gz); B3["comp"]=[l.strip()[:70] for l in g.run("inspect %s"%h)[0].lines if "Health" in l or "health" in l][:4]
    a=g.run("call %s BuildingHealth.Collapse %g,94,%g"%(h,gx,gz),errors_ok=True)[0]; B3["broke"]=(S.number(g.run(S.elapsed(r))[0]),a.error or a.lines[-1][:80]); g.run("wait 1"); S.moment(r,out,"g1"); g.run("wait 6"); S.moment(r,out,"g7"); drawn("run7",gx,gz)
g.run("release all","restart e2e-s29-far",timeout=200,errors_ok=True)
OO=S.film(r,"e2e-s29-far",[(1.0,base2,None),(0,("wait 1",),"end")],state={"hands":True},at=(642.0,61.0,402.7))
show(B3["far"],B3["there"],[q[0].split("'")[1] for q in B3["things"]]); show(B3["comp"],B3["broke"],DR,{k:v["t"] for k,v in OO["at"].items()})
